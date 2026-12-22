namespace DirOpusReImagined.Tests;

/// <summary>The app icon, the Linux desktop entry, --version and the macOS app bundle's folders.</summary>
public class AppIconTests
{
    [Fact]
    public void Icon_is_built_into_the_program()
    {
        var assembly = typeof(DesktopIntegration).Assembly;
        using var png = assembly.GetManifestResourceStream("AppIcon.png");
        Assert.NotNull(png);
        var head = new byte[8];
        Assert.Equal(8, png!.Read(head, 0, 8));
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, head);
    }

    [Fact]
    public void Desktop_entry_matches_the_window_class_and_uses_the_icon()
    {
        string icon = DesktopIntegration.IconPath("/home/u/.local/share");
        Assert.Equal("/home/u/.local/share/icons/hicolor/512x512/apps/dori.png".Replace('/', Path.DirectorySeparatorChar), icon);

        string text = DesktopIntegration.DesktopEntry("/opt/dori/DirOpusReImagined", icon);
        Assert.Contains("Icon=" + icon + "\n", text);
        Assert.Contains("Exec=/opt/dori/DirOpusReImagined %U\n", text);
        // Avalonia's X11 WM_CLASS is the assembly's name: the entry must say the same, or docks show a second icon.
        Assert.Equal(DesktopIntegration.WindowClass, typeof(DesktopIntegration).Assembly.GetName().Name);
        Assert.Contains("StartupWMClass=" + DesktopIntegration.WindowClass + "\n", text);
    }

    [Theory]
    [InlineData(new[] { "install-desktop" }, true)]
    [InlineData(new[] { "Uninstall-Desktop" }, true)]
    [InlineData(new[] { "/home/u/install-desktop" }, false)]
    [InlineData(new string[0], false)]
    public void Desktop_commands_are_recognised(string[] args, bool expected)
        => Assert.Equal(expected, DesktopIntegration.IsCommand(args));

    [Fact]
    public void Version_has_three_parts()
        => Assert.Matches(@"^\d+\.\d+\.\d+$", Program.Version);

    [Fact]
    public void Bundle_resources_are_found_only_inside_an_app()
    {
        string sep = Path.DirectorySeparatorChar.ToString();
        string inApp = string.Join(sep, "", "Applications", "DirOpusReImagined.app", "Contents", "MacOS") + sep;
        Assert.Equal(string.Join(sep, "", "Applications", "DirOpusReImagined.app", "Contents", "Resources"),
                     AppBundle.ResourcesFolder(inApp));
        Assert.Null(AppBundle.ResourcesFolder(string.Join(sep, "", "opt", "dori") + sep));
        Assert.Null(AppBundle.ResourcesFolder(string.Join(sep, "", "opt", "Contents", "MacOS")));
    }

    [Fact]
    public void Seeding_copies_the_defaults_once_and_never_over_the_users_files()
    {
        using var dir = new TempDir();
        string resources = dir.Dir("app/Contents/Resources");
        dir.File("app/Contents/Resources/Configuration.xml", "<Settings>default</Settings>");
        dir.File("app/Contents/Resources/BOOKMARKS.MD", "- [Home](/home)");
        string user = dir.Combine("user/dori");

        Assert.Equal(2, AppBundle.Seed(resources, haveConfig: false, user));
        Assert.Equal("<Settings>default</Settings>", File.ReadAllText(Path.Combine(user, "Configuration.xml")));

        File.WriteAllText(Path.Combine(user, "BOOKMARKS.MD"), "mine");
        Assert.Equal(0, AppBundle.Seed(resources, haveConfig: false, user));
        Assert.Equal("mine", File.ReadAllText(Path.Combine(user, "BOOKMARKS.MD")));

        // A config found elsewhere (beside the program, say) means no default is copied.
        using var other = new TempDir();
        Assert.Equal(1, AppBundle.Seed(resources, haveConfig: true, other.Path));
        Assert.False(File.Exists(Path.Combine(other.Path, "Configuration.xml")));
    }
}
