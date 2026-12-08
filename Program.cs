using System.Windows.Threading;

namespace HalfMoon;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length > 0)
        {
            Config.Load();
            if (GameStore.RunHelper(args)) return;
        }
        using var mutex = new Mutex(true, "HalfMoon_Icon", out bool first);
        if (!first) return;

        Config.Load();
        Startup.MigrateOldShortcut();

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.DispatcherUnhandledException += OnError;
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log(e.ExceptionObject);
        app.Exit += (_, _) => exiting = true;
        var icon = ShowIcon();
        if (Config.FirstRun) icon.OpenSettings();
        app.Run();
    }

    static bool exiting;

    public static void Quit()
    {
        exiting = true;
        Application.Current.Shutdown();
    }

    static DesktopIcon ShowIcon()
    {
        var icon = new DesktopIcon();
        icon.Closed += (_, _) =>
        {
            if (exiting) return;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                if (!exiting) ShowIcon();
            };
            timer.Start();
        };
        icon.Show();
        return icon;
    }

    static void Log(object error)
    {
        try { File.AppendAllText(Path.Combine(Config.Folder, "error.log"), $"{DateTime.Now:s} {error}\n"); }
        catch (IOException) { }
    }

    static void OnError(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        Log(e.Exception);
        MessageBox.Show(e.Exception.Message, "Half Moon", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
