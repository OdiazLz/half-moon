using System.Windows.Threading;

namespace HalfMoon;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, "HalfMoon_Icon", out bool first);
        if (!first) return;

        Config.Load();
        Startup.MigrateOldShortcut();

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.DispatcherUnhandledException += OnError;
        var icon = new DesktopIcon();
        icon.Show();
        if (Config.FirstRun) icon.OpenSettings();
        app.Run();
    }

    static void OnError(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        try { File.AppendAllText(Path.Combine(Config.Folder, "error.log"), $"{DateTime.Now:s} {e.Exception}\n"); }
        catch (IOException) { }
        MessageBox.Show(e.Exception.Message, "Half Moon", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
