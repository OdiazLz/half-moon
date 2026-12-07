namespace MenuLuna;

static class Startup
{
    static string Dir => Environment.GetFolderPath(Environment.SpecialFolder.Startup);
    static string Link => Path.Combine(Dir, "MenuLuna.lnk");

    public static bool Enabled
    {
        get => File.Exists(Link);
        set
        {
            if (value) Shortcut.Create(Link, Environment.ProcessPath);
            else File.Delete(Link);
        }
    }

    public static void MigrateOldShortcut()
    {
        string old = Path.Combine(Dir, "Mis Juegos.lnk");
        if (!File.Exists(old)) return;
        try
        {
            Enabled = true;
            File.Delete(old);
        }
        catch (Exception) { }
    }
}

static class Shortcut
{
    public static void Create(string link, string target)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic s = shell.CreateShortcut(link);
        s.TargetPath = target;
        s.WorkingDirectory = Path.GetDirectoryName(target);
        s.Save();
    }

    public static string Target(string link)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        return shell.CreateShortcut(link).TargetPath;
    }
}
