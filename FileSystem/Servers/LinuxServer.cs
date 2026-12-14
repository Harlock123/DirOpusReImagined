using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace DirOpusReImagined.FileSystem.Servers;

/// <summary>
/// A Linux (or any SSH) server from the &lt;Servers&gt; section of Configuration.xml, opened in a panel as
/// sftp://Name/path. Password is the password itself, <see cref="Ask"/> to ask for it each session, or empty
/// to log in with KeyFile or a running ssh-agent.
/// </summary>
public sealed record LinuxServer(
    string Name,
    string Host,
    int Port,
    string User,
    string Password,
    string KeyFile,
    string StartPath,
    string KnownHostsFile)
{
    /// <summary>The Password value that means "ask me when I connect, and never store it".</summary>
    public const string Ask = "{ASK}";

    public bool AsksForPassword => string.Equals(Password.Trim(), Ask, StringComparison.OrdinalIgnoreCase);
    public bool HasStoredPassword => !AsksForPassword && Password.Length > 0;

    /// <summary>The panel path a server opens at: its StartPath, or the server's root.</summary>
    public string StartUri => $"sftp://{Name}/{StartPath.Trim().Trim('/')}";

    /// <summary>"user@host:port", for titles and prompts.</summary>
    public string Display => $"{(User.Length > 0 ? User + "@" : "")}{Host}{(Port != 22 ? ":" + Port : "")}";

    /// <summary>
    /// A name is used in sftp:// paths, so it may not hold '/', ':', whitespace or the like. Null when
    /// fine, else what's wrong with it.
    /// </summary>
    public static string? CheckName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "A server needs a name.";
        foreach (var c in name)
            if (!(char.IsLetterOrDigit(c) || c is '-' or '_' or '.'))
                return $"\"{name}\": a name may hold only letters, digits, '-', '_' and '.'.";
        return null;
    }

    public static LinuxServer FromXml(XElement e)
    {
        string Get(string n) => (e.Element(n)?.Value ?? "").Trim();
        var host = Get("Host");
        var name = Get("Name");
        if (name.Length == 0) name = host;
        int port = int.TryParse(Get("Port"), out var p) && p is > 0 and < 65536 ? p : 22;
        // The password is kept exactly as written (spaces may be part of it).
        var pass = e.Element("Password")?.Value ?? "";
        return new LinuxServer(name, host, port, Get("User"), pass, Get("KeyFile"), Get("StartPath"),
            Get("KnownHostsFile"));
    }

    public XElement ToXml()
    {
        var e = new XElement("Server",
            new XElement("Name", Name),
            new XElement("Host", Host),
            new XElement("Port", Port),
            new XElement("User", User),
            new XElement("Password", Password));
        if (KeyFile.Length > 0) e.Add(new XElement("KeyFile", KeyFile));
        if (StartPath.Length > 0) e.Add(new XElement("StartPath", StartPath));
        if (KnownHostsFile.Length > 0) e.Add(new XElement("KnownHostsFile", KnownHostsFile));
        return e;
    }
}

/// <summary>
/// Reads and writes the &lt;Servers&gt; section of Configuration.xml. The list is read once and kept; the
/// Servers dialog saves through <see cref="Save"/>, which writes the file and replaces the kept list.
/// </summary>
public static class ServerStore
{
    private static readonly object Gate = new();
    private static IReadOnlyList<LinuxServer>? _servers;

    /// <summary>The config file to use. MainWindow sets it to the file it loaded.</summary>
    public static string? ConfigPath { get; set; }

    private static string PathToUse => ConfigPath ?? ConfigFile.Resolve();

    public static IReadOnlyList<LinuxServer> All
    {
        get
        {
            lock (Gate) return _servers ??= Load(PathToUse);
        }
    }

    public static LinuxServer? Find(string name)
        => All.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Forgets the kept list so the next use reads the file again.</summary>
    public static void Reload()
    {
        lock (Gate) _servers = null;
    }

    public static IReadOnlyList<LinuxServer> Load(string path)
    {
        try
        {
            if (!File.Exists(path)) return Array.Empty<LinuxServer>();
            var doc = XDocument.Load(path);
            var list = doc.Root?.Element("Servers")?.Elements("Server")
                .Select(LinuxServer.FromXml)
                .Where(s => s.Host.Length > 0 && LinuxServer.CheckName(s.Name) is null)
                .GroupBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();
            return (IReadOnlyList<LinuxServer>?)list ?? Array.Empty<LinuxServer>();
        }
        catch
        {
            return Array.Empty<LinuxServer>();
        }
    }

    /// <summary>Replaces the &lt;Servers&gt; section with <paramref name="servers"/>, leaving the rest alone.</summary>
    public static void Save(IEnumerable<LinuxServer> servers)
    {
        var path = PathToUse;
        var list = servers.ToList();
        lock (Gate)
        {
            XDocument doc = File.Exists(path) ? XDocument.Load(path) : new XDocument(new XElement("Settings"));
            if (doc.Root == null) doc.Add(new XElement("Settings"));
            var root = doc.Root!;
            var section = root.Element("Servers");
            if (section == null)
            {
                section = new XElement("Servers");
                root.Add(section);
            }
            section.Elements("Server").Remove();
            foreach (var s in list) section.Add(s.ToXml());
            ConfigFile.EnsureDirectory(path);
            doc.Save(path);
            _servers = list;
        }
    }
}
