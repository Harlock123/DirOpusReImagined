using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using DirOpusReImagined.FileSystem.Rclone;

namespace DirOpusReImagined.FileSystem.Servers;

/// <summary>Thrown when a server that needs a password is used before anyone has logged in to it.</summary>
public sealed class ServerNotConnectedException(string name)
    : IOException($"Not logged in to {name}. Open sftp://{name}/ in a panel to log in first.")
{
    public string ServerName { get; } = name;
}

/// <summary>
/// The passwords of this run, one per server, held in memory only and only in rclone's obscured form, and
/// the rclone "fs" descriptions built from them. Nothing here is ever written to disk: a server is described
/// to rclone afresh with every call (an "on the fly" remote), so rclone's own config never holds it either.
/// </summary>
public static class ServerSessions
{
    private static readonly ConcurrentDictionary<string, string> Obscured = new(StringComparer.OrdinalIgnoreCase);

    public static bool HasPassword(string name) => Obscured.ContainsKey(name);

    /// <summary>
    /// True when <paramref name="server"/> can't be reached until a password is given: it asks for one
    /// ({ASK}) or keeps one in the config that hasn't been obscured for rclone yet.
    /// </summary>
    public static bool NeedsPassword(LinuxServer server)
        => (server.AsksForPassword || server.HasStoredPassword) && !HasPassword(server.Name);

    public static void SetPassword(string name, string obscured) => Obscured[name] = obscured;

    /// <summary>Forgets a server's password; the next use asks again (or re-reads the config).</summary>
    public static void Forget(string name)
    {
        Obscured.TryRemove(name, out _);
        RcloneListCache.Clear();
    }

    public static void ForgetAll()
    {
        Obscured.Clear();
        RcloneListCache.Clear();
    }

    /// <summary>
    /// The rclone fs for <paramref name="name"/> rooted at <paramref name="root"/> (absolute on the server).
    /// Throws when the server isn't configured or still needs its password.
    /// </summary>
    public static Dictionary<string, object> FsSpec(string name, string root)
    {
        var server = ServerStore.Find(name)
            ?? throw new IOException($"There is no server named \"{name}\" in the <Servers> section of Configuration.xml. " +
                                      "Add it with ☁ → Linux servers…, or open a one-off address with ☁ → Connect to Server….");
        if (NeedsPassword(server)) throw new ServerNotConnectedException(server.Name);
        Obscured.TryGetValue(server.Name, out var pass);
        return Build(server, pass, root);
    }

    private static Dictionary<string, object> Build(LinuxServer server, string? obscuredPass, string root)
    {
        var fs = new Dictionary<string, object>
        {
            ["type"]  = "sftp",
            ["host"]  = server.Host,
            ["port"]  = server.Port.ToString(),
            ["_root"] = root.Length == 0 ? "/" : root,
        };
        if (server.User.Length > 0) fs["user"] = server.User;
        if (!string.IsNullOrEmpty(obscuredPass)) fs["pass"] = obscuredPass;
        if (server.KeyFile.Length > 0) fs["key_file"] = server.KeyFile;
        if (server.KnownHostsFile.Length > 0) fs["known_hosts_file"] = server.KnownHostsFile;
        return fs;
    }

    /// <summary>Obscures a password the way rclone expects it (rclone's core/obscure).</summary>
    public static async Task<string> ObscureAsync(string clear, CancellationToken ct = default)
    {
        var client = await RcloneService.GetClientAsync().ConfigureAwait(false);
        using var doc = await client.PostAsync("core/obscure",
            new Dictionary<string, object> { ["clear"] = clear }, ct).ConfigureAwait(false);
        return doc.RootElement.GetProperty("obscured").GetString()
               ?? throw new InvalidOperationException("rclone returned no obscured password");
    }

    /// <summary>
    /// Logs in to <paramref name="server"/> with <paramref name="obscuredPass"/> (null: key or agent) by
    /// listing its start folder. Null when that worked, else why not, in words for the person.
    /// </summary>
    public static async Task<string?> TryConnectAsync(LinuxServer server, string? obscuredPass,
                                                      CancellationToken ct = default)
    {
        try
        {
            var client = await RcloneService.GetClientAsync().ConfigureAwait(false);
            var start = "/" + server.StartPath.Trim().Trim('/');
            using var _ = await client.PostAsync("operations/list", new Dictionary<string, object>
            {
                ["fs"] = Build(server, obscuredPass, start),
                ["remote"] = "",
                ["opt"] = new Dictionary<string, object> { ["dirsOnly"] = true },
            }, ct).ConfigureAwait(false);
            return null;
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            return Explain(ex);
        }
    }

    /// <summary>True when an error says the server turned the login down (wrong password or key).</summary>
    public static bool IsLoginFailure(Exception ex)
    {
        for (var e = ex; e != null; e = e.InnerException)
            if (e.Message.Contains("unable to authenticate", StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    /// <summary>An rclone SFTP error in plain words.</summary>
    public static string Explain(Exception ex)
    {
        var raw = ex.Message;
        try
        {
            // rclone's errors come back as "500 InternalServerError: {json}": keep only its "error" text.
            var brace = raw.IndexOf('{');
            if (brace >= 0)
            {
                using var doc = JsonDocument.Parse(raw.Substring(brace));
                if (doc.RootElement.TryGetProperty("error", out var e) && e.GetString() is { } msg) raw = msg;
            }
        }
        catch { }

        if (IsLoginFailure(new Exception(raw)))
            return "The server turned the login down: the user name or password (or key) is wrong.";
        if (raw.Contains("no such host", StringComparison.OrdinalIgnoreCase)
            || raw.Contains("lookup", StringComparison.OrdinalIgnoreCase) && raw.Contains("dial tcp", StringComparison.OrdinalIgnoreCase))
            return "The server's name couldn't be found. Check Host (a DNS name or an IP address).";
        if (raw.Contains("connection refused", StringComparison.OrdinalIgnoreCase))
            return "The server refused the connection. Check Port, and that SSH is running there.";
        if (raw.Contains("i/o timeout", StringComparison.OrdinalIgnoreCase)
            || raw.Contains("timed out", StringComparison.OrdinalIgnoreCase))
            return "The server didn't answer in time. Check Host and Port, and any VPN or firewall.";
        if (raw.Contains("knownhosts", StringComparison.OrdinalIgnoreCase)
            || raw.Contains("host key", StringComparison.OrdinalIgnoreCase))
            return "The server's host key isn't in KnownHostsFile (or has changed): " + raw;
        if (raw.Contains("file does not exist", StringComparison.OrdinalIgnoreCase)
            || raw.Contains("directory not found", StringComparison.OrdinalIgnoreCase))
            return "Logged in, but StartPath doesn't exist on the server.";
        return raw;
    }
}
