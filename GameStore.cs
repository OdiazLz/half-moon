using System.Diagnostics;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Win32;

namespace HalfMoon;

class Game(string path)
{
    static readonly string[] Images = [".png", ".jpg", ".jpeg"];

    public string FilePath { get; } = path;
    public string FileName => Path.GetFileName(FilePath);
    public string Name => Path.GetFileNameWithoutExtension(FilePath);
    public string Cover => Images.Select(x => Path.Combine(Config.Games, Name + x)).FirstOrDefault(File.Exists);
    public ImageSource Image => (Cover is { } c ? Icons.FromFile(c) : null) ?? Icons.FromShell(FilePath);
}

static class GameStore
{
    static readonly string[] Launchers = [".lnk", ".url", ".exe", ".bat"];

    public static List<Game> All()
    {
        var order = Config.Current.Order;
        return Directory.GetFiles(Config.Games)
            .Where(f => Launchers.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .Select(f => new Game(f))
            .OrderBy(g => order.IndexOf(g.FileName) is var i && i < 0 ? int.MaxValue : i)
            .ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public static bool IsBroken(Game g)
    {
        string ext = Path.GetExtension(g.FilePath).ToLowerInvariant();
        if (!File.Exists(g.FilePath)) return true;
        if (ext == ".url") return IsBrokenUrl(g.FilePath);
        if (ext != ".lnk") return false;
        try
        {
            string target = Shortcut.Target(g.FilePath);
            if (string.IsNullOrEmpty(target) || !Path.IsPathRooted(target) || target.StartsWith(@"\\")) return false;
            return Directory.Exists(Path.GetPathRoot(target)) && !File.Exists(target) && !Directory.Exists(target);
        }
        catch (Exception) { return false; }
    }

    static bool IsBrokenUrl(string file)
    {
        try
        {
            string line = File.ReadLines(file).FirstOrDefault(l => l.StartsWith("URL=", StringComparison.OrdinalIgnoreCase));
            if (line == null || !Uri.TryCreate(line[4..].Trim(), UriKind.Absolute, out var uri)) return false;
            if (uri.IsFile) return !uri.IsUnc && Directory.Exists(Path.GetPathRoot(uri.LocalPath)) && !File.Exists(uri.LocalPath) && !Directory.Exists(uri.LocalPath);
            if (uri.Scheme is "http" or "https") return false;
            using var key = Registry.ClassesRoot.OpenSubKey(uri.Scheme);
            if (key == null) return true;
            using var command = key.OpenSubKey(@"shell\open\command");
            string exe = ExecutableOf(command?.GetValue(null) as string);
            return exe != null && Path.IsPathRooted(exe) && !File.Exists(exe);
        }
        catch (Exception) { return false; }
    }

    static string ExecutableOf(string command)
    {
        if (string.IsNullOrWhiteSpace(command)) return null;
        command = Environment.ExpandEnvironmentVariables(command.Trim());
        if (command[0] == '"') return command.Split('"')[1];
        int i = command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        return i < 0 ? null : command[..(i + 4)];
    }

    public static void Run(Game g, bool admin = false)
    {
        if (IsBroken(g))
        {
            OfferRemoval(g, Lang.T("El acceso directo apunta a algo que ya no existe.", "The shortcut points to something that no longer exists."));
            return;
        }
        var info = new ProcessStartInfo(g.FilePath) { UseShellExecute = true, WorkingDirectory = Config.Games };
        if (admin) info.Verb = "runas";
        try { Process.Start(info); }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223) { }
        catch (System.ComponentModel.Win32Exception ex) { OfferRemoval(g, new System.ComponentModel.Win32Exception(ex.NativeErrorCode).Message); }
        catch (Exception ex) { OfferRemoval(g, ex.Message); }
    }

    static void Start(ProcessStartInfo info)
    {
        try { Process.Start(info); }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223) { }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Half Moon"); }
    }

    public static void OpenFolder() => Start(new ProcessStartInfo(Config.Games) { UseShellExecute = true });

    public static void Reveal(Game g)
    {
        string path = g.FilePath;
        if (Path.GetExtension(path).Equals(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            string target = Shortcut.Target(path);
            if (File.Exists(target)) path = target;
        }
        Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\""));
    }

    static void OfferRemoval(Game g, string reason)
    {
        string text = Lang.T($"No se pudo abrir {g.Name}.\n{reason}\n\n¿Quitarlo del menú?", $"Could not open {g.Name}.\n{reason}\n\nRemove it from the menu?");
        if (MessageBox.Show(text, "Half Moon", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes) Delete(g);
    }

    static void Helper(params string[] args)
    {
        var info = new ProcessStartInfo(Environment.ProcessPath) { UseShellExecute = false };
        foreach (string a in args) info.ArgumentList.Add(a);
        try
        {
            var dispatcher = Application.Current.Dispatcher;
            var process = new Process { StartInfo = info, EnableRaisingEvents = true };
            process.Exited += (_, _) =>
            {
                process.Dispose();
                dispatcher.BeginInvoke(Config.Save);
            };
            process.Start();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Half Moon"); }
    }

    public static bool RunHelper(string[] args)
    {
        if (args.Length == 0) return false;
        switch (args[0])
        {
            case "--add":
                BrowseHere();
                return true;
            case "--image" when args.Length > 1:
                ChooseImageHere(new Game(args[1]));
                return true;
            default:
                return false;
        }
    }

    public static void Browse() => Helper("--add");

    public static void ChooseImage(Game g) => Helper("--image", g.FilePath);

    static void BrowseHere()
    {
        var dialog = new OpenFileDialog
        {
            Title = Lang.T("Elige juegos o accesos directos", "Choose games or shortcuts"),
            Filter = Lang.T("Juegos y accesos directos", "Games and shortcuts") + "|*.lnk;*.url;*.exe;*.bat",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            DereferenceLinks = false,
            Multiselect = true
        };
        if (dialog.ShowDialog() == true) Copy(dialog.FileNames);
    }

    public static void Add(IEnumerable<string> files)
    {
        Copy(files);
        Config.Save();
    }

    static void Copy(IEnumerable<string> files)
    {
        var failed = new List<string>();
        foreach (string f in files)
        {
            try { CopyOne(f); }
            catch (Exception) { failed.Add(Path.GetFileNameWithoutExtension(f)); }
        }
        if (failed.Count > 0)
            MessageBox.Show(Lang.T("No se pudo agregar: ", "Could not add: ") + string.Join(", ", failed), "Half Moon");
    }

    static void CopyOne(string f)
    {
        string ext = Path.GetExtension(f).ToLowerInvariant();
        if (!Launchers.Contains(ext)) return;
        if (ext is ".exe" or ".bat")
            Shortcut.Create(Unique(Path.GetFileNameWithoutExtension(f), ".lnk"), f);
        else if (!string.Equals(Path.GetDirectoryName(f), Config.Games, StringComparison.OrdinalIgnoreCase))
            File.Copy(f, Unique(Path.GetFileNameWithoutExtension(f), ext));
    }

    static string Unique(string name, string ext)
    {
        string path = Path.Combine(Config.Games, name + ext);
        for (int i = 2; File.Exists(path); i++) path = Path.Combine(Config.Games, $"{name} ({i}){ext}");
        return path;
    }

    static void ChooseImageHere(Game g)
    {
        var dialog = new OpenFileDialog { Filter = Lang.T("Imágenes", "Images") + "|*.png;*.jpg;*.jpeg" };
        if (dialog.ShowDialog() != true) return;
        string dest = Path.Combine(Config.Games, g.Name + Path.GetExtension(dialog.FileName).ToLowerInvariant());
        if (string.Equals(dest, dialog.FileName, StringComparison.OrdinalIgnoreCase)) return;
        string temp = dest + ".tmp";
        File.Copy(dialog.FileName, temp, true);
        while (g.Cover is { } old) Recycle(old);
        File.Move(temp, dest, true);
    }

    public static void ClearImage(Game g)
    {
        while (g.Cover is { } old) Recycle(old);
        Config.Save();
    }

    public static void Rename(Game g)
    {
        string name = Prompt.Ask(Lang.T("Nuevo nombre", "New name"), g.Name)?.Trim();
        if (string.IsNullOrEmpty(name) || name == g.Name) return;
        name = string.Concat(name.Split(Path.GetInvalidFileNameChars())).TrimEnd('.', ' ');
        if (name == "") return;
        string dest = Path.Combine(Config.Games, name + Path.GetExtension(g.FilePath));
        if (File.Exists(dest) && !string.Equals(dest, g.FilePath, StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(Lang.T("Ya hay un juego con ese nombre.", "A game with that name already exists."), "Half Moon");
            return;
        }
        SaveOrder(All().Select(x => x.FileName));
        string cover = g.Cover;
        File.Move(g.FilePath, dest);
        if (cover != null) File.Move(cover, Path.Combine(Config.Games, name + Path.GetExtension(cover)), true);
        int i = Config.Current.Order.IndexOf(g.FileName);
        if (i >= 0) Config.Current.Order[i] = Path.GetFileName(dest);
        Config.Save();
    }

    public static void Move(Game g, int step)
    {
        var names = All().Select(x => x.FileName).ToList();
        int i = names.IndexOf(g.FileName), j = i + step;
        if (i < 0 || j < 0 || j >= names.Count) return;
        (names[i], names[j]) = (names[j], names[i]);
        SaveOrder(names);
        Config.Save();
    }

    public static void SaveOrder(IEnumerable<string> names) => Config.Current.Order = names.ToList();

    public static void Remove(Game g)
    {
        string text = Lang.T($"¿Quitar {g.Name} del menú?\n\nEl juego no se desinstala.", $"Remove {g.Name} from the menu?\n\nThe game will not be uninstalled.");
        if (MessageBox.Show(text, "Half Moon", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        Delete(g);
    }

    static void Delete(Game g)
    {
        try
        {
            while (g.Cover is { } c) Recycle(c);
            if (File.Exists(g.FilePath)) Recycle(g.FilePath);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Half Moon"); }
        Config.Save();
    }

    static void Recycle(string path) =>
        FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
}
