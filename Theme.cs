namespace HalfMoon;

static class Theme
{
    public static readonly string[] Presets =
        ["#C8324B", "#E0703A", "#E0B23A", "#3FB96B", "#35B5C9", "#4A7DE8", "#8B5CF6", "#D655A8", "#8A93A3"];

    public static Color Accent
    {
        get
        {
            try { return (Color)ColorConverter.ConvertFromString(Config.Current.Accent); }
            catch (FormatException) { return Color.FromRgb(200, 50, 75); }
        }
    }

    public static Color Inner => Shade(0.29);
    public static Color Outer => Shade(0.1);

    static Color Shade(double k)
    {
        var c = Accent;
        return Color.FromRgb((byte)(c.R * k), (byte)(c.G * k), (byte)(c.B * k));
    }

    public static Color Alpha(Color c, double a) => Color.FromArgb((byte)(a * 255), c.R, c.G, c.B);

    public static SolidColorBrush Brush(Color c) => new(c);
}
