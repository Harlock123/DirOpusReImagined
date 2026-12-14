using System;
using DirOpusReImagined.FileSystem.Servers;

namespace DirOpusReImagined.FileSystem.Rclone;

/// <summary>
/// A location rclone reaches: <c>cloud://remote/path</c> (a remote in rclone's own config) or
/// <c>sftp://server/path</c> (a Linux server from DORI's Configuration.xml, reached over SFTP and never
/// written to rclone's config). A server's path is absolute on the server: <c>sftp://web01/var/log</c> is
/// <c>/var/log</c>.
/// </summary>
public readonly record struct CloudPath(string Remote, string Path, bool IsServer = false)
{
    public const string Scheme = "cloud://";
    public const string ServerScheme = "sftp://";

    /// <summary>This path's own scheme, <see cref="Scheme"/> or <see cref="ServerScheme"/>.</summary>
    public string UriScheme => IsServer ? ServerScheme : Scheme;

    /// <summary>
    /// The rclone "fs" to send with this path's "remote": "name:" for a cloud remote; for a server, a JSON
    /// description of the SFTP connection rooted at "/" (its password, obscured, comes from this session only).
    /// </summary>
    public object Fs => IsServer ? ServerSessions.FsSpec(Remote, "/") : Remote + ":";

    /// <summary>An rclone "fs" rooted at this path itself, for calls that take no "remote" (sync, size).</summary>
    public object RootedFs => IsServer ? ServerSessions.FsSpec(Remote, "/" + Path) : $"{Remote}:{Path}";

    public string FullUri => string.IsNullOrEmpty(Path)
        ? $"{UriScheme}{Remote}/"
        : $"{UriScheme}{Remote}/{Path}";

    public CloudPath WithPath(string newPath) => this with { Path = newPath };

    public CloudPath Join(string child)
    {
        var trimmed = child.TrimStart('/');
        var combined = string.IsNullOrEmpty(Path) ? trimmed : $"{Path.TrimEnd('/')}/{trimmed}";
        return this with { Path = combined };
    }

    /// <summary>True for cloud:// and sftp:// paths alike: the rclone provider handles both.</summary>
    public static bool IsCloudUri(string uri)
        => !string.IsNullOrEmpty(uri)
           && (uri.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase) || IsServerUri(uri));

    /// <summary>True for an sftp:// path to a server from Configuration.xml.</summary>
    public static bool IsServerUri(string uri)
        => !string.IsNullOrEmpty(uri) && uri.StartsWith(ServerScheme, StringComparison.OrdinalIgnoreCase);

    public static CloudPath Parse(string uri)
    {
        if (!IsCloudUri(uri))
            throw new ArgumentException($"Not a cloud or server URI: {uri}", nameof(uri));

        bool server = IsServerUri(uri);
        var rest = uri.Substring(server ? ServerScheme.Length : Scheme.Length);
        var slash = rest.IndexOf('/');
        if (slash < 0) return new CloudPath(rest, "", server);

        var remote = rest.Substring(0, slash);
        var path = server ? rest.Substring(slash + 1).Trim('/') : rest.Substring(slash + 1).TrimEnd('/');
        return new CloudPath(remote, path, server);
    }
}
