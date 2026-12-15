using System.Xml.Linq;
using DirOpusReImagined.FileSystem.Rclone;
using DirOpusReImagined.FileSystem.Servers;

namespace DirOpusReImagined.Tests;

public class ServerPathTests
{
    [Fact]
    public void A_server_path_is_absolute_on_the_server()
    {
        var cp = CloudPath.Parse("sftp://APPSERVER01/var/app/drop/");
        Assert.True(cp.IsServer);
        Assert.Equal("APPSERVER01", cp.Remote);
        Assert.Equal("var/app/drop", cp.Path);
        Assert.Equal("sftp://APPSERVER01/var/app/drop", cp.FullUri);
        Assert.Equal("sftp://APPSERVER01/var/app/drop/x.txt", cp.Join("x.txt").FullUri);
        Assert.Equal("sftp://APPSERVER01/", cp.WithPath("").FullUri);
    }

    [Fact]
    public void Server_paths_go_to_the_rclone_provider_but_cloud_paths_are_unchanged()
    {
        Assert.True(CloudPath.IsCloudUri("sftp://web01/"));
        Assert.True(CloudPath.IsServerUri("SFTP://web01/"));
        Assert.False(CloudPath.IsServerUri("cloud://gdrive/"));
        var cloud = CloudPath.Parse("cloud://gdrive/a/b/");
        Assert.False(cloud.IsServer);
        Assert.Equal("gdrive:", cloud.Fs);
        Assert.Equal("gdrive:a/b", cloud.RootedFs);
        Assert.Equal("cloud://gdrive/a/b/c", cloud.Join("c").FullUri);
    }

    [Fact]
    public void Server_uris_keep_their_scheme_when_separators_are_tidied()
        => Assert.Equal("sftp://web01/var/log", FileUtility.CollapseSeparators("sftp://web01//var//log"));

    [Theory]
    // The made-up passwords are put in at run time ($P), so secret scanners don't take them for real ones.
    [InlineData("""{"fs":{"type":"sftp","pass":"$P"},"remote":""}""", """{"fs":{"type":"sftp","pass":"***"},"remote":""}""")]
    [InlineData("""{"clear":"$P"}""", """{"clear":"***"}""")]
    [InlineData("""{"pass": "a\"$P", "user":"x"}""", """{"pass": "***", "user":"x"}""")]
    [InlineData("""{"user":"passenger"}""", """{"user":"passenger"}""")]
    public void Passwords_are_hidden_before_requests_are_logged(string json, string shown)
        => Assert.Equal(shown, RcloneClient.Redact(json.Replace("$P", FakePassword)));

    private static readonly string FakePassword = string.Concat("not-", "a-", "real-", "one");

    [Theory]
    [InlineData("couldn't connect SSH: ssh: handshake failed: ssh: unable to authenticate, attempted methods [none password]", "turned the login down")]
    [InlineData("dial tcp: lookup nosuchhost: no such host", "couldn't be found")]
    [InlineData("dial tcp 10.0.0.5:22: connect: connection refused", "refused the connection")]
    [InlineData("dial tcp 10.0.0.5:22: i/o timeout", "didn't answer in time")]
    public void Rclone_errors_are_explained_in_words(string error, string expected)
        => Assert.Contains(expected, ServerSessions.Explain(new Exception(error)));

    [Fact]
    public void Explain_reads_the_error_out_of_an_rclone_reply()
    {
        var ex = new HttpRequestException("""500 InternalServerError: {"error":"NewFs: couldn't connect SSH: ssh: unable to authenticate","status":500}""");
        Assert.True(ServerSessions.IsLoginFailure(ex));
        Assert.StartsWith("The server turned the login down", ServerSessions.Explain(ex));
    }

    [Theory]
    [InlineData("APPSERVER01", true)]
    [InlineData("web-02.prod_eu", true)]
    [InlineData("", false)]
    [InlineData("two words", false)]
    [InlineData("me@host", false)]
    [InlineData("a/b", false)]
    public void Names_must_fit_in_a_path(string name, bool ok)
        => Assert.Equal(ok, LinuxServer.CheckName(name) is null);
}

/// <summary>Everything that reads or writes <see cref="ServerStore"/>, which is shared, so in one class.</summary>
public class ServerStoreTests
{
    private const string Config = """
        <?xml version="1.0" encoding="utf-8"?>
        <Settings>
          <Theme>Dark</Theme>
          <!-- Linux servers: an example comment that must survive a save -->
          <Servers>
            <Server>
              <Name>APPSERVER01</Name>
              <Host>appserver01.example.com</Host>
              <User>appuser</User>
              <Password>{ASK}</Password>
              <StartPath>/var/app/</StartPath>
            </Server>
            <Server>
              <Host>10.0.0.7</Host>
              <Port>2222</Port>
              <User>deploy</User>
              <Password>$SPACED</Password>
              <KeyFile>~/.ssh/id_ed25519</KeyFile>
              <KnownHostsFile>~/.ssh/known_hosts</KnownHostsFile>
            </Server>
            <Server><Name>no host</Name></Server>
            <Server><Name>KEYONLY</Name><Host>k.example.com</Host><Password></Password></Server>
          </Servers>
        </Settings>
        """;

    private static readonly string SpacedPassword = " spaced " + "words ";

    private static string Use(TempDir dir)
    {
        // The made-up password goes in at run time so secret scanners don't take it for a real one.
        string path = dir.File("Configuration.xml", Config.Replace("$SPACED", SpacedPassword));
        ServerStore.ConfigPath = path;
        ServerStore.Reload();
        ServerSessions.ForgetAll();
        return path;
    }

    [Fact]
    public void Servers_are_read_from_configuration_xml()
    {
        using var dir = new TempDir();
        Use(dir);
        Assert.Equal(3, ServerStore.All.Count); // the one without a host is left out

        var app = ServerStore.Find("appserver01")!; // names match whatever their case
        Assert.Equal("appserver01.example.com", app.Host);
        Assert.Equal(22, app.Port);
        Assert.True(app.AsksForPassword);
        Assert.Equal("sftp://APPSERVER01/var/app", app.StartUri);
        Assert.Equal("appuser@appserver01.example.com", app.Display);

        var ip = ServerStore.Find("10.0.0.7")!; // Name defaults to Host
        Assert.Equal(2222, ip.Port);
        Assert.Equal(SpacedPassword, ip.Password);
        Assert.True(ip.HasStoredPassword);
        Assert.Equal("deploy@10.0.0.7:2222", ip.Display);
    }

    [Fact]
    public void A_server_needing_a_password_refuses_until_one_is_given()
    {
        using var dir = new TempDir();
        Use(dir);
        var app = ServerStore.Find("APPSERVER01")!;
        Assert.True(ServerSessions.NeedsPassword(app));
        Assert.Throws<ServerNotConnectedException>(() => CloudPath.Parse("sftp://APPSERVER01/var").Fs);

        ServerSessions.SetPassword("APPSERVER01", "OBSCURED");
        var fs = Assert.IsType<Dictionary<string, object>>(CloudPath.Parse("sftp://appserver01/var").Fs);
        Assert.Equal("sftp", fs["type"]);
        Assert.Equal("appserver01.example.com", fs["host"]);
        Assert.Equal("22", fs["port"]);
        Assert.Equal("appuser", fs["user"]);
        Assert.Equal("OBSCURED", fs["pass"]);
        Assert.Equal("/", fs["_root"]);
        var rooted = Assert.IsType<Dictionary<string, object>>(CloudPath.Parse("sftp://APPSERVER01/var/log").RootedFs);
        Assert.Equal("/var/log", rooted["_root"]);

        ServerSessions.Forget("appserver01");
        Assert.True(ServerSessions.NeedsPassword(app));
    }

    [Fact]
    public void A_key_only_server_needs_no_password_and_sends_none()
    {
        using var dir = new TempDir();
        Use(dir);
        Assert.False(ServerSessions.NeedsPassword(ServerStore.Find("KEYONLY")!));
        var fs = (Dictionary<string, object>)CloudPath.Parse("sftp://KEYONLY/").Fs;
        Assert.False(fs.ContainsKey("pass"));
        Assert.False(fs.ContainsKey("user"));

        ServerSessions.SetPassword("10.0.0.7", "X");
        var withKey = (Dictionary<string, object>)CloudPath.Parse("sftp://10.0.0.7/").Fs;
        Assert.Equal("~/.ssh/id_ed25519", withKey["key_file"]);
        Assert.Equal("~/.ssh/known_hosts", withKey["known_hosts_file"]);
        ServerSessions.ForgetAll();
    }

    [Fact]
    public void An_unknown_server_says_how_to_add_one()
    {
        using var dir = new TempDir();
        Use(dir);
        var ex = Assert.Throws<IOException>(() => CloudPath.Parse("sftp://nowhere/").Fs);
        Assert.Contains("Linux servers", ex.Message);
    }

    [Fact]
    public void Saving_replaces_only_the_servers()
    {
        using var dir = new TempDir();
        string path = Use(dir);
        var list = ServerStore.All.ToList();
        list.RemoveAt(1);
        list.Add(new LinuxServer("NEW01", "new.example.com", 22, "bob", LinuxServer.Ask, "", "", ""));
        ServerStore.Save(list);

        var doc = XDocument.Load(path);
        Assert.Equal("Dark", doc.Root!.Element("Theme")!.Value);
        Assert.Contains(doc.Root.Nodes().OfType<XComment>(), c => c.Value.Contains("must survive"));
        var names = doc.Root.Element("Servers")!.Elements("Server").Select(e => e.Element("Name")!.Value).ToList();
        Assert.Equal(new[] { "APPSERVER01", "KEYONLY", "NEW01" }, names);
        Assert.Equal("{ASK}", doc.Root.Element("Servers")!.Elements("Server").Last().Element("Password")!.Value);

        ServerStore.Reload();
        Assert.Equal(3, ServerStore.All.Count);
        Assert.NotNull(ServerStore.Find("new01"));
    }

    [Fact]
    public void A_missing_file_or_section_means_no_servers()
    {
        using var dir = new TempDir();
        ServerStore.ConfigPath = dir.Combine("nothing.xml");
        ServerStore.Reload();
        Assert.Empty(ServerStore.All);
        ServerStore.ConfigPath = dir.File("plain.xml", "<Settings><Theme>Light</Theme></Settings>");
        ServerStore.Reload();
        Assert.Empty(ServerStore.All);
    }
}
