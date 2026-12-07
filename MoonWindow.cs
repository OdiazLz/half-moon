using System.Diagnostics;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace HalfMoon;

class MoonWindow : Window
{
    sealed record Tile(Border Box, TranslateTransform Move);

    readonly DesktopIcon icon;
    readonly Canvas canvas = new();
    readonly TextBlock label = new();
    readonly DispatcherTimer watch = new() { Interval = TimeSpan.FromMilliseconds(60) };
    readonly DispatcherTimer snap = new() { Interval = TimeSpan.FromMilliseconds(250) };
    readonly Stopwatch clock = new();
    readonly List<Game> games = GameStore.All();
    readonly List<Tile> tiles = [];
    readonly Settings cfg = Config.Current;
    readonly double scale, baseLeft, baseTop, areaW, areaH, pad;
    readonly Point origin;
    Point anchor, moonCenter;
    double radius, moonReach, moonDir, span = 180, position, target, lastFrame;
    int outside, pins;
    bool closing;

    public MoonWindow(DesktopIcon icon, Point center, bool preview)
    {
        this.icon = icon;
        Title = "Half Moon";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        AllowDrop = true;
        Background = Brushes.Transparent;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Content = canvas;

        scale = Native.ScreenScale();
        var area = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)(center.X * scale), (int)(center.Y * scale))).WorkingArea;
        baseLeft = area.Left / scale;
        baseTop = area.Top / scale;
        areaW = area.Width / scale;
        areaH = area.Height / scale;
        origin = new Point(center.X - baseLeft, center.Y - baseTop);
        anchor = origin;
        pad = Math.Max(cfg.TileSize / 2.0 + 18, cfg.IconSize / 2.0 + 10);
        Arrange();

        if (preview) Hold(5);
        MouseWheel += (_, e) => Scroll(e.Delta / 120.0);
        snap.Tick += (_, _) => { snap.Stop(); target = Math.Round(target); };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Finish(); };
        Drop += (_, e) =>
        {
            if (e.Data.GetData(DataFormats.FileDrop) is not string[] files) return;
            GameStore.Add(files);
            Finish();
        };
        Closing += (_, _) => { closing = true; watch.Stop(); };
        Closed += (_, _) => CompositionTarget.Rendering -= OnFrame;
        watch.Tick += (_, _) => CheckMouse();
        Loaded += (_, _) => { Build(); watch.Start(); };
    }

    void Hold(int seconds)
    {
        pins++;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
        timer.Tick += (_, _) => { timer.Stop(); pins--; };
        timer.Start();
    }

    void Scroll(double steps)
    {
        if (tiles.Count <= cfg.VisibleItems) return;
        target -= steps;
        snap.Stop();
        snap.Start();
    }

    void CheckMouse()
    {
        if (pins > 0 || !Native.GetCursorPos(out var p))
        {
            outside = 0;
            return;
        }
        var m = new Point(p.X / scale - baseLeft, p.Y / scale - baseTop);
        var d = m - moonCenter;
        double a = Rad(moonDir);
        double forward = d.X * Math.Cos(a) + d.Y * Math.Sin(a);
        bool inside = (d.Length < moonReach + 40 && forward > -80) || (m - origin).Length < cfg.IconSize / 2.0 + 40;
        outside = inside ? 0 : outside + 1;
        if (outside > 5) Finish();
    }

    void Finish()
    {
        if (closing) return;
        closing = true;
        watch.Stop();
        canvas.IsHitTestVisible = false;
        var fade = new DoubleAnimation(0, Ms(260)) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
        fade.Completed += (_, _) => Close();
        canvas.BeginAnimation(OpacityProperty, fade);
    }

    static double Rad(double degrees) => degrees * Math.PI / 180;

    TimeSpan Ms(double ms) => TimeSpan.FromMilliseconds(ms / cfg.AnimationSpeed);

    void Arrange()
    {
        double s = cfg.TileSize, gaps = cfg.VisibleItems - 1;
        double tall = games.Any(g => g.Cover != null) ? s * 1.24 : s;
        radius = Math.Max(s + cfg.IconSize / 2.0 + 60, gaps * (tall + 26) / Math.PI);
        double reach = radius + s / 2 + 36;
        double dx = Math.Min(anchor.X, areaW - anchor.X), dy = Math.Min(anchor.Y, areaH - anchor.Y);
        if (dx < reach && dy < reach)
        {
            span = 90;
            radius = Math.Max(radius, gaps * (tall + 22) / (Math.PI / 2));
            reach = radius + s / 2 + 36;
            bool onLeft = anchor.X < areaW / 2, onTop = anchor.Y < areaH / 2;
            moonDir = onTop ? (onLeft ? 45 : 135) : (onLeft ? 315 : 225);
        }
        else moonDir = Direction();

        double cos = Math.Cos(Rad(moonDir)), sin = Math.Sin(Rad(moonDir));
        int sx = Math.Abs(cos) < 0.1 ? 0 : Math.Sign(cos), sy = Math.Abs(sin) < 0.1 ? 0 : Math.Sign(sin);
        anchor = new Point(
            Limit(anchor.X, sx > 0 ? pad : reach, areaW - (sx < 0 ? pad : reach)),
            Limit(anchor.Y, sy > 0 ? pad : reach, areaH - (sy < 0 ? pad : reach)));
        moonCenter = new Point(anchor.X - sx * pad, anchor.Y - sy * pad);
        moonReach = radius + tall / 2 + 14 + pad * (span == 90 ? 1.42 : 1);

        double m = moonReach + 60, back = pad + 60;
        double x0 = Math.Max(0, anchor.X - (sx > 0 ? back : m)), x1 = Math.Min(areaW, anchor.X + (sx < 0 ? back : m));
        double y0 = Math.Max(0, anchor.Y - (sy > 0 ? back : m)), y1 = Math.Min(areaH, anchor.Y + (sy < 0 ? back : m));
        Left = baseLeft + x0;
        Top = baseTop + y0;
        Width = x1 - x0;
        Height = y1 - y0;
        canvas.RenderTransform = new TranslateTransform(-x0, -y0);
    }

    double Direction()
    {
        double l = anchor.X, r = areaW - anchor.X, t = anchor.Y, b = areaH - anchor.Y;
        double min = Math.Min(Math.Min(l, r), Math.Min(t, b));
        return min == l ? 0 : min == r ? 180 : min == t ? 90 : 270;
    }

    static double Limit(double v, double lo, double hi) => lo > hi ? (lo + hi) / 2 : Math.Clamp(v, lo, hi);

    void Build()
    {
        DrawMoon();
        for (int i = 0; i < games.Count; i++) AddGame(games[i], i);
        AddCenter();
        clock.Start();
        CompositionTarget.Rendering += OnFrame;
        OnFrame(null, EventArgs.Empty);
    }

    void OnFrame(object sender, EventArgs e)
    {
        double now = clock.Elapsed.TotalSeconds * cfg.AnimationSpeed;
        position += (target - position) * (1 - Math.Exp(-(now - lastFrame) * 9));
        lastFrame = now;

        int n = tiles.Count, shown = Math.Min(n, cfg.VisibleItems);
        for (int i = 0; i < n; i++)
        {
            double slot = i;
            if (n > shown)
            {
                slot = (i - position) % n;
                if (slot < 0) slot += n;
                if (slot >= n - 1) slot -= n;
            }

            var box = tiles[i].Box;
            double alpha = slot < 0 ? 1 + slot : slot > shown - 1 ? shown - slot : 1;
            if (alpha <= 0.02)
            {
                box.Visibility = Visibility.Hidden;
                continue;
            }

            double k = Math.Clamp((now - 0.06 - 0.05 * Math.Max(0, slot)) / 0.65, 0, 1);
            k = 1 - Math.Pow(1 - k, 4);
            double t = shown == 1 ? 0.5 : slot / (shown - 1);
            double a = Rad(moonDir + span * (t - 0.5)), dist = radius * (0.55 + 0.45 * k);
            tiles[i].Move.X = dist * Math.Cos(a);
            tiles[i].Move.Y = dist * Math.Sin(a);
            box.Opacity = alpha * k;
            box.IsHitTestVisible = alpha > 0.6;
            box.Visibility = Visibility.Visible;
        }
    }

    void DrawMoon()
    {
        Point Edge(double degrees) => moonCenter + new Vector(Math.Cos(Rad(degrees)), Math.Sin(Rad(degrees))) * moonReach;
        var figure = new PathFigure { StartPoint = moonCenter, IsClosed = true };
        figure.Segments.Add(new LineSegment(Edge(moonDir - span / 2), true));
        figure.Segments.Add(new ArcSegment(Edge(moonDir + span / 2), new Size(moonReach, moonReach), 0, false, SweepDirection.Clockwise, true));
        var zoom = new ScaleTransform(0.82, 0.82, moonCenter.X, moonCenter.Y);
        var moon = new System.Windows.Shapes.Path
        {
            Data = new PathGeometry([figure]),
            Fill = new RadialGradientBrush(Theme.Alpha(Theme.Inner, cfg.MoonOpacity), Theme.Alpha(Theme.Outer, cfg.MoonOpacity * 0.92))
            {
                MappingMode = BrushMappingMode.Absolute,
                Center = moonCenter,
                GradientOrigin = moonCenter,
                RadiusX = moonReach,
                RadiusY = moonReach
            },
            Stroke = Theme.Brush(Theme.Alpha(Theme.Accent, 0.43)),
            StrokeThickness = 1.5,
            RenderTransform = zoom
        };
        Zoom(zoom, 1, 520, 0);
        FadeIn(moon, 380);
        canvas.Children.Add(moon);
    }

    void Zoom(ScaleTransform t, double to, int ms, int delay)
    {
        var anim = new DoubleAnimation(to, Ms(ms)) { BeginTime = Ms(delay), EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut } };
        t.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
        t.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
    }

    void FadeIn(UIElement e, int ms)
    {
        e.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Ms(ms)) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut } });
    }

    void AddGame(Game game, int index)
    {
        bool hasCover = game.Cover != null;
        var image = game.Image;
        double s = cfg.TileSize, w = hasCover ? s * 0.92 : s, h = hasCover ? s * 1.24 : s;
        var zoom = new ScaleTransform(0.6, 0.6);
        var move = new TranslateTransform();
        var box = new Border
        {
            Width = w,
            Height = h,
            CornerRadius = new CornerRadius(12),
            Cursor = Cursors.Hand,
            Background = Brushes.Transparent,
            CacheMode = new BitmapCache(1.5),
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new TransformGroup { Children = { zoom, move } }
        };
        if (image == null)
            box.Child = new TextBlock
            {
                Text = game.Name[..1].ToUpper(),
                FontSize = s * 0.48,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        else if (hasCover) box.Background = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
        else box.Child = new Image { Source = image, Margin = new Thickness(4) };

        Canvas.SetLeft(box, anchor.X - w / 2);
        Canvas.SetTop(box, anchor.Y - h / 2);
        Zoom(zoom, 1, 650, 60 + Math.Min(index, cfg.VisibleItems - 1) * 50);

        box.MouseEnter += (_, _) =>
        {
            Panel.SetZIndex(box, 10);
            Zoom(zoom, 1.16, 320, 0);
            if (!cfg.ShowNames) return;
            label.Text = game.Name;
            FadeIn(label, 220);
        };
        box.MouseLeave += (_, _) =>
        {
            Panel.SetZIndex(box, 0);
            Zoom(zoom, 1, 420, 0);
            label.Text = "";
        };
        box.MouseLeftButtonUp += (_, _) => { Finish(); GameStore.Run(game); };
        box.MouseRightButtonUp += (_, e) => { e.Handled = true; ShowGameMenu(box, game, index); };
        canvas.Children.Add(box);
        tiles.Add(new Tile(box, move));
    }

    void ShowGameMenu(UIElement box, Game game, int index)
    {
        Action Then(Action a) => () =>
        {
            Finish();
            icon.Dispatcher.BeginInvoke(a, DispatcherPriority.Background);
        };

        var menu = Menus.Create()
            .Add("", Lang.T("Jugar", "Play"), Then(() => GameStore.Run(game)))
            .Add("", Lang.T("Ejecutar como administrador", "Run as administrator"), Then(() => GameStore.Run(game, true)),
                !game.FileName.EndsWith(".url", StringComparison.OrdinalIgnoreCase))
            .Add("", Lang.T("Abrir ubicación", "Open file location"), Then(() => GameStore.Reveal(game)))
            .Line()
            .Add("", Lang.T("Cambiar imagen…", "Change image…"), Then(() => GameStore.ChooseImage(game)));
        if (game.Cover != null)
            menu.Add("", Lang.T("Volver al ícono original", "Restore original icon"), Then(() => GameStore.ClearImage(game)));
        menu.Add("", Lang.T("Cambiar nombre…", "Rename…"), Then(() => GameStore.Rename(game)))
            .Add("", Lang.T("Mover antes", "Move earlier"), Then(() => GameStore.Move(game, -1)), index > 0)
            .Add("", Lang.T("Mover después", "Move later"), Then(() => GameStore.Move(game, 1)), index < games.Count - 1)
            .Line()
            .Add("", Lang.T("Quitar del menú…", "Remove from menu…"), Then(() => GameStore.Remove(game)));
        menu.PlacementTarget = box;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
        Pin(menu);
        menu.IsOpen = true;
    }

    void Pin(ContextMenu menu)
    {
        pins++;
        menu.Closed += (_, _) => pins--;
    }

    void AddCenter()
    {
        double s = cfg.IconSize;
        var plus = new Border
        {
            Width = s,
            Height = s,
            CornerRadius = new CornerRadius(s / 2),
            Cursor = Cursors.Hand,
            Background = Theme.Brush(Theme.Accent),
            Child = new TextBlock
            {
                Text = "",
                FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
                FontSize = s * 0.32,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        Canvas.SetLeft(plus, anchor.X - s / 2);
        Canvas.SetTop(plus, anchor.Y - s / 2);
        plus.MouseLeftButtonUp += (_, _) =>
        {
            Finish();
            icon.Dispatcher.BeginInvoke(GameStore.Browse, DispatcherPriority.Background);
        };
        FadeIn(plus, 380);
        canvas.Children.Add(plus);
        MouseRightButtonUp += (_, e) => { if (!e.Handled && !closing) Pin(icon.ShowMenu(plus, Finish)); };

        label.Width = 180;
        label.TextAlignment = TextAlignment.Center;
        label.TextWrapping = TextWrapping.Wrap;
        label.FontSize = 14;
        label.FontWeight = FontWeights.SemiBold;
        label.Foreground = Brushes.White;
        label.IsHitTestVisible = false;
        label.Effect = new DropShadowEffect { BlurRadius = 6, ShadowDepth = 0 };
        label.Text = games.Count == 0 ? Lang.T("Pulsa + o arrastra aquí tus juegos", "Press + or drop your games here") : "";
        Canvas.SetLeft(label, Limit(anchor.X - 90, 4, areaW - 184));
        Canvas.SetTop(label, anchor.Y > areaH - 100 ? anchor.Y - s / 2 - 44 : anchor.Y + s / 2 + 4);
        Panel.SetZIndex(label, 20);
        canvas.Children.Add(label);
    }
}
