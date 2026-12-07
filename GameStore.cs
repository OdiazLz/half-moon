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

    public static void Run(Game g, bool admin = false)
    {
        var info = new ProcessStartInfo(g.FilePath) { UseShellExecute = true, WorkingDirectory = Config.Games };
        if (admin) info.Verb = "runas";
        Start(info);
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

    public static void Browse()
    {
        var dialog = new OpenFileDialog
        {
            Title = Lang.T("Elige juegos o accesos directos", "Choose games or shortcuts"),
            Filter = Lang.T("Juegos y accesos directos", "Games and shortcuts") + "|*.lnk;*.url;*.exe;*.bat",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            DereferenceLinks = false,
            Multiselect = true
        };
        if (dialog.ShowDialog() == true) Add(dialog.FileNames);
    }

    public static void Add(IEnumerable<string> files)
    {
        foreach (string f in files)
        {
            string ext = Path.GetExtension(f).ToLowerInvariant();
            if (!Launchers.Contains(ext)) continue;
            if (ext is ".exe" or ".bat")
                Shortcut.Create(Unique(Path.GetFileNameWithoutExtension(f), ".lnk"), f);
            else if (!string.Equals(Path.GetDirectoryName(f), Config.Games, StringComparison.OrdinalIgnoreCase))
                File.Copy(f, Unique(Path.GetFileNameWithoutExtension(f), ext));
        }
        Config.Save();
    }

    static string Unique(string name, string ext)
    {
        string path = Path.Combine(Config.Games, name + ext);
        for (int i = 2; File.Exists(path); i++) path = Path.Combine(Config.Games, $"{name} ({i}){ext}");
        return path;
    }

    public static void ChooseImage(Game g)
    {
        var dialog = new OpenFileDialog { Filter = Lang.T("Imágenes", "Images") + "|*.png;*.jpg;*.jpeg" };
        if (dialog.ShowDialog() != true) return;
        string dest = Path.Combine(Config.Games, g.Name + Path.GetExtension(dialog.FileName).ToLowerInvariant());
        if (string.Equals(dest, dialog.FileName, StringComparison.OrdinalIgnoreCase)) return;
        string temp = dest + ".tmp";
        File.Copy(dialog.FileName, temp, true);
        while (g.Cover is { } old) Recycle(old);
        File.Move(temp, dest, true);
        Config.Save();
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
        while (g.Cover is { } c) Recycle(c);
        Recycle(g.FilePath);
        Config.Save();
    }

    static void Recycle(string path) =>
        FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
}
