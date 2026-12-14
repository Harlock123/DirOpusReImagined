using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using DirOpusReImagined.FileSystem.Rclone;
using DirOpusReImagined.FileSystem.Servers;

namespace DirOpusReImagined;

/// <summary>
/// Adds, edits, tests and removes the Linux servers in Configuration.xml's &lt;Servers&gt; section, and opens
/// one in either panel. Changes stay in the dialog until Save.
/// </summary>
public partial class ServersDialog : Window
{
    private readonly List<LinuxServer> _servers;
    private readonly Action<string, string>? _open;
    private int _current = -1;
    private bool _loading;
    private bool _dirty;

    public ServersDialog() : this(null) { }

    /// <param name="open">Opens a path in a panel: ("LP" or "RP", sftp://…).</param>
    public ServersDialog(Action<string, string>? open)
    {
        InitializeComponent();
        _open = open;
        ServerStore.Reload();
        _servers = ServerStore.All.ToList();

        ServerList.SelectionChanged += (_, _) => Select(ServerList.SelectedIndex);
        NewButton.Click += (_, _) => AddNew();
        DeleteButton.Click += (_, _) => DeleteCurrent();
        SaveButton.Click += (_, _) => Save();
        CloseButton.Click += (_, _) => Close();
        TestButton.Click += async (_, _) => await TestAsync();
        OpenLeftButton.Click += (_, _) => OpenIn("LP");
        OpenRightButton.Click += (_, _) => OpenIn("RP");
        KeyBrowseButton.Click += async (_, _) => await BrowseAsync(KeyFileBox, "Choose the private key");
        KnownHostsBrowseButton.Click += async (_, _) => await BrowseAsync(KnownHostsBox, "Choose the known_hosts file");
        AskBox.IsCheckedChanged += (_, _) => { UpdatePasswordState(); Changed(); };

        foreach (var box in new[] { NameBox, HostBox, PortBox, UserBox, PasswordBox, KeyFileBox, StartPathBox, KnownHostsBox })
            box.TextChanged += (_, _) => Changed();
        NameBox.TextChanged += (_, _) => RefreshListText();

        Closing += async (s, e) =>
        {
            if (!_dirty) return;
            e.Cancel = true;
            bool discard = await new MessageBox("Close without saving your changes to the servers?",
                showCancel: true, okText: "Discard", title: "Unsaved changes").ShowDialog<bool>(this);
            if (discard)
            {
                _dirty = false;
                Close();
            }
        };

        RefreshList();
        if (_servers.Count > 0) ServerList.SelectedIndex = 0;
        else AddNew();
        _dirty = false;
        Status($"Kept in {ConfigShown}", error: false);
    }

    /// <summary>The config file's path, with the home folder shown as "~".</summary>
    private static string ConfigShown
    {
        get
        {
            var path = ServerStore.ConfigPath ?? ConfigFile.Resolve();
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return home.Length > 1 && path.StartsWith(home + System.IO.Path.DirectorySeparatorChar, StringComparison.Ordinal)
                ? "~" + path.Substring(home.Length)
                : path;
        }
    }

    private void Changed()
    {
        if (_loading) return;
        _dirty = true;
        UpdateHint();
    }

    private void RefreshList()
    {
        _loading = true;
        ServerList.ItemsSource = _servers.Select(s => s.Name.Length > 0 ? s.Name : "(new server)").ToList();
        ServerList.SelectedIndex = _current;
        _loading = false;
    }

    // The list shows names; keep the selected row's text in step while its name is typed.
    private void RefreshListText()
    {
        if (_loading || _current < 0) return;
        Commit();
        RefreshList();
    }

    private void Select(int index)
    {
        if (_loading || index == _current) return;
        Commit();
        _current = index;
        Load();
    }

    private void Load()
    {
        _loading = true;
        bool has = _current >= 0 && _current < _servers.Count;
        Form.IsEnabled = has;
        DeleteButton.IsEnabled = has;
        var s = has ? _servers[_current] : new LinuxServer("", "", 22, "", LinuxServer.Ask, "", "", "");
        NameBox.Text = s.Name;
        HostBox.Text = s.Host;
        PortBox.Text = s.Port.ToString();
        UserBox.Text = s.User;
        AskBox.IsChecked = s.AsksForPassword;
        PasswordBox.Text = s.AsksForPassword ? "" : s.Password;
        KeyFileBox.Text = s.KeyFile;
        StartPathBox.Text = s.StartPath;
        KnownHostsBox.Text = s.KnownHostsFile;
        UpdatePasswordState();
        _loading = false;
        UpdateHint();
    }

    private LinuxServer FromForm()
    {
        int port = int.TryParse(PortBox.Text?.Trim(), out var p) && p is > 0 and < 65536 ? p : 22;
        bool ask = AskBox.IsChecked == true;
        return new LinuxServer(
            (NameBox.Text ?? "").Trim(),
            (HostBox.Text ?? "").Trim(),
            port,
            (UserBox.Text ?? "").Trim(),
            ask ? LinuxServer.Ask : PasswordBox.Text ?? "",
            (KeyFileBox.Text ?? "").Trim(),
            (StartPathBox.Text ?? "").Trim(),
            (KnownHostsBox.Text ?? "").Trim());
    }

    private void Commit()
    {
        if (_current >= 0 && _current < _servers.Count) _servers[_current] = FromForm();
    }

    private void UpdatePasswordState()
    {
        bool ask = AskBox.IsChecked == true;
        PasswordBox.IsEnabled = !ask;
        PasswordBox.Watermark = ask ? "asked for when you connect" : "leave empty to use the key file or ssh-agent";
        if (ask) PasswordBox.Text = "";
    }

    private void UpdateHint()
    {
        var s = FromForm();
        HintText.Text = s.AsksForPassword
            ? $"Opens as {s.StartUri}. You'll be asked for the password the first time it's opened in each run of DORI."
            : s.Password.Length > 0
                ? $"Opens as {s.StartUri}. The password is saved as plain text in Configuration.xml; asking each time is safer."
                : $"Opens as {s.StartUri}. With no password, the key file (or your ssh-agent) is used to log in.";
    }

    private void AddNew()
    {
        Commit();
        _servers.Add(new LinuxServer("", "", 22, "", LinuxServer.Ask, "", "", ""));
        _current = _servers.Count - 1;
        RefreshList();
        Load();
        _dirty = true;
        NameBox.Focus();
    }

    private void DeleteCurrent()
    {
        if (_current < 0 || _current >= _servers.Count) return;
        _servers.RemoveAt(_current);
        _current = Math.Min(_current, _servers.Count - 1);
        RefreshList();
        Load();
        _dirty = true;
    }

    /// <summary>Null when every server can be saved, else what to fix first (and selects that server).</summary>
    private string? Validate()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < _servers.Count; i++)
        {
            var s = _servers[i];
            string? problem = LinuxServer.CheckName(s.Name)
                ?? (s.Host.Length == 0 ? $"{s.Name}: Host is empty." : null)
                ?? (!seen.Add(s.Name) ? $"Two servers are named \"{s.Name}\"." : null);
            if (problem is null) continue;
            _current = i;
            RefreshList();
            Load();
            return problem;
        }
        return null;
    }

    private bool Save()
    {
        Commit();
        if (Validate() is { } problem)
        {
            Status(problem, error: true);
            return false;
        }
        try
        {
            ServerStore.Save(_servers);
            ServerSessions.ForgetAll(); // a changed host, user or password must log in afresh
            _dirty = false;
            Status($"Saved {_servers.Count} server(s) to {ConfigShown}", error: false);
            return true;
        }
        catch (Exception ex)
        {
            Status("Couldn't save: " + ex.Message, error: true);
            return false;
        }
    }

    private async Task TestAsync()
    {
        Commit();
        var s = FromForm();
        if (s.Host.Length == 0)
        {
            Status("Fill in Host first.", error: true);
            return;
        }
        if (!RcloneService.IsInstalled())
        {
            Status("rclone isn't installed: open a server in a panel and DORI offers to download it.", error: true);
            return;
        }

        TestButton.IsEnabled = false;
        try
        {
            if (s.AsksForPassword)
            {
                // The password dialog logs in itself and says what went wrong; nothing is kept from a test.
                bool ok = await new ServerPasswordDialog(s).ShowDialog<bool>(this);
                if (ok) ServerSessions.Forget(s.Name);
                Status(ok ? $"Logged in to {s.Display}." : "Test cancelled.", error: !ok);
                return;
            }

            Status($"Connecting to {s.Display}…", error: false);
            string? pass = s.Password.Length > 0 ? await ServerSessions.ObscureAsync(s.Password) : null;
            var problem = await ServerSessions.TryConnectAsync(s, pass);
            Status(problem ?? $"Logged in to {s.Display}.", error: problem is not null);
        }
        catch (Exception ex)
        {
            Status(ServerSessions.Explain(ex), error: true);
        }
        finally
        {
            TestButton.IsEnabled = true;
        }
    }

    private void OpenIn(string side)
    {
        if (_current < 0) return;
        if (_dirty && !Save()) return;
        var s = _servers[_current];
        _open?.Invoke(side, s.StartUri);
        Close();
    }

    private async Task BrowseAsync(TextBox target, string title)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
        });
        if (files.Count > 0 && files[0].TryGetLocalPath() is { } path) target.Text = path;
    }

    private void Status(string text, bool error)
    {
        StatusText.Text = text;
        if (error) StatusText.Foreground = Brushes.OrangeRed;
        else StatusText.ClearValue(TextBlock.ForegroundProperty);
    }
}
