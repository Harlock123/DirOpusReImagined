using System;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Media;
using DirOpusReImagined.FileSystem.Servers;

namespace DirOpusReImagined;

/// <summary>
/// Asks for a server's password (Password is {ASK} in Configuration.xml) and tries it before closing, so a
/// mistyped password is caught here rather than as a failed listing. Closes with true once logged in.
/// </summary>
public partial class ServerPasswordDialog : Window
{
    private readonly LinuxServer _server;
    private CancellationTokenSource? _cts;

    public ServerPasswordDialog() : this(new LinuxServer("server", "host", 22, "", LinuxServer.Ask, "", "", "")) { }

    public ServerPasswordDialog(LinuxServer server)
    {
        InitializeComponent();
        _server = server;
        Title = $"Log in to {server.Name}";
        HeadingText.Text = $"Password for {server.Name}";
        AccountText.Text = server.User.Length > 0
            ? $"{server.User} on {server.Host}, port {server.Port}"
            : $"{server.Host}, port {server.Port} (no user name set: your own is used)";

        LoginButton.Click += async (_, _) => await LoginAsync();
        CancelButton.Click += (_, _) => Close(false);
        Opened += (_, _) => PasswordBox.Focus();
        Closing += (_, _) => _cts?.Cancel();
    }

    private async System.Threading.Tasks.Task LoginAsync()
    {
        var clear = PasswordBox.Text ?? "";
        if (clear.Length == 0)
        {
            Show("Type the password first.", error: true);
            return;
        }

        LoginButton.IsEnabled = false;
        PasswordBox.IsEnabled = false;
        Show($"Logging in to {_server.Host}…", error: false);
        _cts = new CancellationTokenSource();
        try
        {
            var obscured = await ServerSessions.ObscureAsync(clear, _cts.Token);
            var problem = await ServerSessions.TryConnectAsync(_server, obscured, _cts.Token);
            if (problem is null)
            {
                ServerSessions.SetPassword(_server.Name, obscured);
                PasswordBox.Text = "";
                Close(true);
                return;
            }
            Show(problem, error: true);
        }
        catch (OperationCanceledException) { return; }
        catch (Exception ex)
        {
            Show(ServerSessions.Explain(ex), error: true);
        }

        LoginButton.IsEnabled = true;
        PasswordBox.IsEnabled = true;
        PasswordBox.SelectAll();
        PasswordBox.Focus();
    }

    private void Show(string text, bool error)
    {
        StatusText.Text = text;
        if (error) StatusText.Foreground = Brushes.OrangeRed;
        else StatusText.ClearValue(TextBlock.ForegroundProperty);
    }
}
