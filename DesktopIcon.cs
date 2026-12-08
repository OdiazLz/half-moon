using System.Windows.Interop;
using System.Windows.Threading;

namespace HalfMoon;

class DesktopIcon : Window
{
    readonly DispatcherTimer hover = new();
    readonly Border face = new() { BorderThickness = new Thickness(2) };
    MoonWindow moon;
    SettingsWindow settings;
    DateTime closedAt = DateTime.MinValue;
    bool moving;

    public DesktopIcon()
    {
        Title = "Half Moon";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        AllowDrop = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Content = face;
        Apply();
        PlaceOnScreen();

        hover.Tick += (_, _) => { hover.Stop(); OpenMoon(); };
        MouseEnter += (_, _) => { if (!moving && Config.Current.OpenOnHover) hover.Start(); };
        MouseLeave += (_, _) => hover.Stop();
        MouseLeftButtonDown += (_, _) => Press();
        MouseRightButtonDown += (_, _) => hover.Stop();
        MouseRightButtonUp += (_, _) => { if (!moving) ShowMenu(this); };
        Drop += (_, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] files) GameStore.Add(files); };
        SourceInitialized += (_, _) => SendToDesktop();
        Config.Changed += Apply;
        Closed += (_, _) =>
        {
            Config.Changed -= Apply;
            hover.Stop();
        };
    }

    void Apply()
    {
        var s = Config.Current;
        Width = Height = s.IconSize;
        hover.Interval = TimeSpan.FromMilliseconds(s.HoverDelay);
        face.CornerRadius = new CornerRadius(s.IconSize / 2.0);
        face.BorderBrush = Theme.Brush(Theme.Accent);
        var image = s.IconImage != "" && File.Exists(s.IconImage) ? Icons.FromFile(s.IconImage) : null;
        face.Background = image != null ? new ImageBrush(image) { Stretch = Stretch.UniformToFill } : Theme.Brush(Theme.Outer);
        face.Child = image != null ? null : new TextBlock
        {
            Text = "",
            FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
            FontSize = s.IconSize * 0.46,
            Foreground = Theme.Brush(Theme.Accent),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    void PlaceOnScreen()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Right - Width - 24;
        Top = area.Top + (area.Height - Height) / 2;
        if (Config.Current.X is not { } x || Config.Current.Y is not { } y) return;
        double k = Native.ScreenScale();
        var spot = new System.Drawing.Point((int)((x + Width / 2) * k), (int)((y + Height / 2) * k));
        if (!System.Windows.Forms.Screen.AllScreens.Any(s => s.Bounds.Contains(spot))) return;
        Left = x;
        Top = y;
    }

    void SendToDesktop()
    {
        IntPtr h = new WindowInteropHelper(this).Handle;
        Native.SetWindowLongPtr(h, -8, Native.FindWindow("Progman", null));
        long style = Native.GetWindowLongPtr(h, -20).ToInt64() | 0x08000000L | 0x80L;
        Native.SetWindowLongPtr(h, -20, new IntPtr(style));
        Native.SetWindowPos(h, new IntPtr(1), 0, 0, 0, 0, 0x13);
    }

    void Press()
    {
        if (!moving)
        {
            hover.Stop();
            OpenMoon();
            return;
        }
        DragMove();
        moving = false;
        Cursor = Cursors.Arrow;
        (Config.Current.X, Config.Current.Y) = (Left, Top);
        Config.Save();
    }

    public void OpenMoon(bool preview = false)
    {
        if (moving) return;
        if (preview && moon != null) moon.Close();
        if (moon != null || (!preview && (DateTime.Now - closedAt).TotalMilliseconds < 500)) return;
        var window = new MoonWindow(this, new Point(Left + Width / 2, Top + Height / 2), preview);
        moon = window;
        window.Closed += (_, _) =>
        {
            if (moon == window) moon = null;
            closedAt = DateTime.Now;
        };
        window.Show();
    }

    public void StartMove()
    {
        moving = true;
        face.BorderBrush = Brushes.White;
        Cursor = Cursors.SizeAll;
    }

    public void OpenSettings()
    {
        if (settings == null)
        {
            settings = new SettingsWindow(this);
            settings.Closed += (_, _) => settings = null;
            settings.Show();
        }
        if (settings.WindowState == WindowState.Minimized) settings.WindowState = WindowState.Normal;
        settings.Activate();
    }

    public ContextMenu ShowMenu(UIElement target, Action<Action> runner = null)
    {
        void Do(Action a)
        {
            if (runner != null) runner(a);
            else Dispatcher.BeginInvoke(a, DispatcherPriority.Background);
        }

        var menu = Menus.Create()
            .Add("", Lang.T("Agregar juegos…", "Add games…"), () => Do(GameStore.Browse))
            .Add("", Lang.T("Personalizar…", "Customize…"), () => Do(OpenSettings))
            .Line()
            .Add("", Lang.T("Mover ícono", "Move icon"), () => Do(StartMove))
            .Add("", Lang.T("Abrir carpeta de juegos", "Open games folder"), () => Do(GameStore.OpenFolder))
            .Line()
            .Add("", Lang.T("Salir", "Exit"), Program.Quit);
        menu.PlacementTarget = target;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
        menu.IsOpen = true;
        return menu;
    }
}
