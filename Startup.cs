namespace HalfMoon;

static class Startup
{
    static string Dir => Environment.GetFolderPath(Environment.SpecialFolder.Startup);
    static string Link => Path.Combine(Dir, "Half Moon.lnk");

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
        foreach (string name in new[] { "Mis Juegos.lnk", "MenuLuna.lnk" })
        {
            string old = Path.Combine(Dir, name);
            if (!File.Exists(old)) continue;
            try
            {
                Enabled = true;
                File.Delete(old);
            }
            catch (Exception) { }
        }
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
