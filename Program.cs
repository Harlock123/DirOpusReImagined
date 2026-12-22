using Avalonia;
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace DirOpusReImagined
{
    internal class Program
    {
        /// <summary>"0.3.0", from AssemblyVersion in the csproj.</summary>
        public static string Version =>
            typeof(Program).Assembly.GetName().Version is { } v ? $"{v.Major}.{v.Minor}.{v.Build}" : "?";

        // Initialization code. Don't use any Avalonia, third-party APIs or any
        // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
        // yet and stuff might break.
        [STAThread]
        public static int Main(string[] args)
        {
            // Lets a build check that a packed program starts (CI runs the Linux and macOS arm64 ones), without a window.
            if (args is ["--version" or "-v"])
            {
                if (OperatingSystem.IsWindows()) AttachConsole(-1);
                Console.WriteLine($"DirOpusReImagined {Version}");
                return 0;
            }

            // Linux: put DORI in the app launcher with its icon (or take it out again).
            if (DesktopIntegration.IsCommand(args))
                return DesktopCommand(args[0].ToLowerInvariant());

            // The macOS app bundle: the first start copies the default settings to the user's folder.
            AppBundle.SeedUserFiles();

            // Must run before any Avalonia API: the windowing platform reads its scale factor from
            // the environment exactly once, at initialisation. See DisplayScaling for the why.
            DisplayScaling.Bootstrap(args);

            // Folders named on the command line go to the DORI already running, if there is one.
            // So do scripts given with --cmd or --script.
            var paths = SingleInstance.PathsFrom(args);
            var scripts = SingleInstance.ScriptsFrom(args);
            var message = paths.Concat(scripts.Select(SingleInstance.EncodeScript)).ToList();
            if (message.Count > 0 && Array.IndexOf(args, SingleInstance.NewWindowSwitch) < 0 && SingleInstance.TrySend(message))
                return 0;
            SingleInstance.StartupPaths = paths;
            SingleInstance.StartupScripts = scripts;

            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
            return 0;
        }

        private static int DesktopCommand(string command)
        {
            // A GUI program: borrow the console it was started from.
            if (OperatingSystem.IsWindows()) AttachConsole(-1);

            if (!OperatingSystem.IsLinux())
            {
                Console.Error.WriteLine($"{command} is for Linux desktops; on Windows and macOS DORI has its icon already.");
                return 2;
            }

            try
            {
                if (command == DesktopIntegration.UninstallCommand)
                {
                    DesktopIntegration.Remove();
                    Console.WriteLine("DORI is out of the app launcher.");
                    return 0;
                }

                DesktopIntegration.Install(makeDefault: false);
                Console.WriteLine($"DORI is in the app launcher now ({Path.Combine(DesktopIntegration.ApplicationsFolder(), DesktopIntegration.DesktopFileName)}), " +
                                  "with its icon. If you move the program, run install-desktop again.");
                return 0;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                string verb = command == DesktopIntegration.UninstallCommand ? "remove" : "write";
                Console.Error.WriteLine($"Couldn't {verb} the desktop entry: {ex.Message}");
                return 1;
            }
        }

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AttachConsole(int processId);

        // Avalonia configuration, don't remove; also used by visual designer.
        public static AppBuilder BuildAvaloniaApp()
            => AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .LogToTrace();
    }
}
