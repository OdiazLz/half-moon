using System.Text.Json;
using System.Text.Json.Serialization;

namespace HalfMoon;

class Settings
{
    public string Accent { get; set; } = "#C8324B";
    public double MoonOpacity { get; set; } = 0.9;
    public int TileSize { get; set; } = 68;
    public int VisibleItems { get; set; } = 5;
    public int IconSize { get; set; } = 64;
    public string IconImage { get; set; } = "";
    public double AnimationSpeed { get; set; } = 1;
    public bool OpenOnHover { get; set; } = true;
    public int HoverDelay { get; set; } = 180;
    public bool ShowNames { get; set; } = true;
    public string Language { get; set; } = "";
    public double? X { get; set; }
    public double? Y { get; set; }
    public List<string> Order { get; set; } = [];
}

static class Config
{
    public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HalfMoon");
    public static readonly string Games = Path.Combine(Folder, "Games");
    static readonly string FilePath = Path.Combine(Folder, "config.json");
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public static Settings Current { get; private set; } = new();
    public static bool FirstRun { get; private set; }
    public static event Action Changed;

    public static void Load()
    {
        ImportOldVersion();
        Directory.CreateDirectory(Games);
        FirstRun = !File.Exists(FilePath);
        try
        {
            if (!FirstRun) Current = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new();
        }
        catch (JsonException)
        {
            File.Copy(FilePath, FilePath + ".bak", true);
        }
        Normalize(Current);
        if (FirstRun) Write();
    }

    static void Normalize(Settings s)
    {
        s.Accent ??= "#C8324B";
        s.Order ??= [];
        s.IconImage ??= "";
        s.Language ??= "";
        s.MoonOpacity = Math.Clamp(s.MoonOpacity, 0.2, 1);
        s.TileSize = Math.Clamp(s.TileSize, 44, 110);
        s.VisibleItems = Math.Clamp(s.VisibleItems, 3, 9);
        s.IconSize = Math.Clamp(s.IconSize, 40, 110);
        s.AnimationSpeed = Math.Clamp(s.AnimationSpeed, 0.5, 3);
        s.HoverDelay = Math.Clamp(s.HoverDelay, 0, 1000);
    }

    static void ImportOldVersion()
    {
        string old = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MenuLuna");
        if (Directory.Exists(Games) || !Directory.Exists(old)) return;
        Directory.CreateDirectory(Games);
        string oldGames = Path.Combine(old, "Juegos");
        if (Directory.Exists(oldGames))
            foreach (string f in Directory.GetFiles(oldGames)) File.Copy(f, Path.Combine(Games, Path.GetFileName(f)), true);
        foreach (string f in Directory.GetFiles(old).Where(x => Path.GetFileName(x).StartsWith("icono."))) File.Copy(f, Path.Combine(Folder, Path.GetFileName(f)), true);
        string config = Path.Combine(old, "config.json");
        if (File.Exists(config)) File.WriteAllText(FilePath, File.ReadAllText(config).Replace(@"\\MenuLuna\\icono", @"\\HalfMoon\\icono"));
    }

    static void Write() => File.WriteAllText(FilePath, JsonSerializer.Serialize(Current, Options));

    public static void Save()
    {
        Write();
        Changed?.Invoke();
    }

    public static void Reset()
    {
        Current = new Settings
        {
            Order = Current.Order,
            X = Current.X,
            Y = Current.Y,
            Language = Current.Language
        };
        Save();
    }
}
