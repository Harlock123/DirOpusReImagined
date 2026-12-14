using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using DirOpusReImagined.FileSystem.Rclone;

namespace DirOpusReImagined.FileSystem.Servers;

/// <summary>
/// Gets a server ready before a panel lists it: rclone present (offering to download it), and a password
/// for a server that needs one, asked for ({ASK}) or read from the config. Runs on the UI thread.
/// </summary>
public static class ServerLogin
{
    // Both panels can open the same server at once (two restored tabs): they share one login.
    private static readonly Dictionary<string, Task<bool>> Pending = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// True once <paramref name="name"/> can be listed; false if the person cancelled. <paramref name="owner"/>
    /// gives the window to show dialogs over; at start-up (a restored sftp:// tab) the main window isn't
    /// shown yet, so this waits for it.
    /// </summary>
    public static Task<bool> EnsureAsync(Func<Window?> owner, string name)
    {
        if (Pending.TryGetValue(name, out var running)) return running;
        var task = EnsureCoreAsync(owner, name);
        Pending[name] = task;
        _ = task.ContinueWith(_ => Pending.Remove(name), TaskScheduler.FromCurrentSynchronizationContext());
        return task;
    }

    private static async Task<Window?> OwnerAsync(Func<Window?> owner)
    {
        for (int i = 0; i < 300; i++) // up to 30 s
        {
            if (owner() is { IsVisible: true } w) return w;
            await Task.Delay(100);
        }
        return null;
    }

    private static async Task<bool> EnsureCoreAsync(Func<Window?> ownerOf, string name)
    {
        var server = ServerStore.Find(name);
        if (server is null) return true; // the listing says there's no such server
        bool asking = !RcloneService.IsInstalled() || server.AsksForPassword && !ServerSessions.HasPassword(server.Name);
        var owner = asking ? await OwnerAsync(ownerOf) : null;

        if (!RcloneService.IsInstalled())
        {
            if (owner is null) return false;
            bool install = await new MessageBox(
                "DORI reaches Linux servers over SFTP through rclone, which isn't installed yet.\n\n" +
                $"Download rclone {RcloneBinaryManager.PinnedVersion} from rclone.org now?",
                showCancel: true, okText: "Download", title: "rclone needed").ShowDialog<bool>(owner);
            if (!install) return false;
            await RcloneService.InstallAsync();
        }

        if (!ServerSessions.NeedsPassword(server)) return true;

        if (server.HasStoredPassword)
        {
            ServerSessions.SetPassword(server.Name, await ServerSessions.ObscureAsync(server.Password));
            return true;
        }

        if (owner is null) return false;
        return await new ServerPasswordDialog(server).ShowDialog<bool>(owner);
    }
}
