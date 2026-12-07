using Microsoft.Win32;

namespace HalfMoon;

class SettingsWindow : Window
{
    readonly DesktopIcon icon;
    readonly TabControl tabs = new() { Margin = new Thickness(12) };
    ListBox list;

    static Settings S => Config.Current;

    public SettingsWindow(DesktopIcon icon)
    {
        this.icon = icon;
        ThemeMode = ThemeMode.Dark;
        Title = Lang.T("Half Moon: Personalizar", "Half Moon: Customize");
        Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/luna.ico"));
        Width = 560;
        Height = 660;
        MinWidth = 480;
        MinHeight = 480;
        FontSize = 14;
        ApplyAccent();
        Config.Changed += ApplyAccent;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        AllowDrop = true;

        var footer = Row(
            Button(Lang.T("Ver cómo queda", "Preview"), () => icon.OpenMoon(true)),
            Button(Lang.T("Restablecer", "Reset"), ResetAll),
            Button(Lang.T("Cerrar", "Close"), Close));
        footer.HorizontalAlignment = HorizontalAlignment.Right;
        footer.Margin = new Thickness(12, 0, 12, 12);
        var dock = new DockPanel();
        DockPanel.SetDock(footer, Dock.Bottom);
        dock.Children.Add(footer);
        dock.Children.Add(tabs);
        Content = dock;
        Build();

        Drop += (_, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] files) GameStore.Add(files); };
        Config.Changed += FillGames;
        Closed += (_, _) =>
        {
            Config.Changed -= FillGames;
            Config.Changed -= ApplyAccent;
        };
    }

    void Build()
    {
        int selected = Math.Max(0, tabs.SelectedIndex);
        tabs.Items.Clear();
        tabs.Items.Add(Tab(Lang.T("Apariencia", "Appearance"), Appearance()));
        tabs.Items.Add(Tab(Lang.T("Comportamiento", "Behavior"), Behavior()));
        tabs.Items.Add(new TabItem { Header = Lang.T("Juegos", "Games"), Content = Games() });
        tabs.SelectedIndex = selected;
        FillGames();
    }

    void ApplyAccent()
    {
        var c = Theme.Accent;
        Resources["AccentFillColorDefaultBrush"] = Theme.Brush(c);
        Resources["AccentFillColorSecondaryBrush"] = Theme.Brush(Theme.Alpha(c, 0.9));
        Resources["AccentFillColorTertiaryBrush"] = Theme.Brush(Theme.Alpha(c, 0.8));
        foreach (string key in new[] { "SliderTrackValueFill", "SliderTrackValueFillPointerOver", "SliderThumbBackground", "SliderThumbBackgroundPointerOver", "CheckBoxCheckBackgroundFillChecked", "CheckBoxCheckBackgroundFillCheckedPointerOver" })
            Resources[key] = Theme.Brush(c);
    }

    void ResetAll()
    {
        string text = Lang.T("¿Volver a los valores originales? Tus juegos no se borran.", "Restore defaults? Your games will be kept.");
        if (MessageBox.Show(this, text, "Half Moon", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        Config.Reset();
        Build();
    }

    static TabItem Tab(string header, UIElement content) => new()
    {
        Header = header,
        Content = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(8) }
    };

    static StackPanel Row(params UIElement[] items)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var i in items) row.Children.Add(i);
        return row;
    }

    static Button Button(string text, Action action)
    {
        var b = new Button { Content = text, Margin = new Thickness(0, 0, 8, 8) };
        b.Click += (_, _) => action();
        return b;
    }

    static TextBlock Heading(string text) => new() { Text = text, FontWeight = FontWeights.SemiBold, FontSize = 15, Margin = new Thickness(0, 14, 0, 8) };

    static UIElement Slider(string text, double min, double max, double step, double value, Func<double, string> format, Action<double> set)
    {
        var caption = new TextBlock();
        void Show(double v) => caption.Text = $"{text}: {format(v)}";
        Show(value);
        var slider = new Slider { Minimum = min, Maximum = max, TickFrequency = step, IsSnapToTickEnabled = true, SmallChange = step, LargeChange = step, Value = value };
        slider.ValueChanged += (_, e) =>
        {
            Show(e.NewValue);
            set(e.NewValue);
            Config.Save();
        };
        var panel = new StackPanel { Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(caption);
        panel.Children.Add(slider);
        return panel;
    }

    static CheckBox Check(string text, bool value, Action<bool> set)
    {
        var box = new CheckBox { Content = text, IsChecked = value, Margin = new Thickness(0, 4, 0, 4) };
        box.Click += (_, _) =>
        {
            try { set(box.IsChecked == true); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Half Moon"); }
            Config.Save();
        };
        return box;
    }

    StackPanel Appearance()
    {
        var p = new StackPanel();
        p.Children.Add(Heading("Color"));
        p.Children.Add(Colors());
        p.Children.Add(Heading(Lang.T("Media luna", "Moon")));
        p.Children.Add(Slider(Lang.T("Opacidad del fondo", "Background opacity"), 0.2, 1, 0.05, S.MoonOpacity, v => $"{v:P0}", v => S.MoonOpacity = v));
        p.Children.Add(Slider(Lang.T("Tamaño de los juegos", "Game size"), 44, 110, 2, S.TileSize, v => $"{v:0} px", v => S.TileSize = (int)v));
        p.Children.Add(Slider(Lang.T("Juegos a la vista", "Visible games"), 3, 9, 1, S.VisibleItems, v => $"{v:0}", v => S.VisibleItems = (int)v));
        p.Children.Add(Check(Lang.T("Mostrar el nombre del juego", "Show game name"), S.ShowNames, v => S.ShowNames = v));
        p.Children.Add(Heading(Lang.T("Ícono del escritorio", "Desktop icon")));
        p.Children.Add(Slider(Lang.T("Tamaño", "Size"), 40, 110, 2, S.IconSize, v => $"{v:0} px", v => S.IconSize = (int)v));
        p.Children.Add(Row(
            Button(Lang.T("Usar mi imagen…", "Use my image…"), PickIcon),
            Button(Lang.T("Quitar imagen", "Remove image"), () => { S.IconImage = ""; Config.Save(); }),
            Button(Lang.T("Mover ícono", "Move icon"), icon.StartMove)));
        return p;
    }

    WrapPanel Colors()
    {
        var wrap = new WrapPanel();
        void Refresh()
        {
            wrap.Children.Clear();
            bool custom = !Theme.Presets.Contains(S.Accent);
            foreach (string hex in custom ? [.. Theme.Presets, S.Accent] : Theme.Presets)
            {
                var dot = new Border
                {
                    Width = 36,
                    Height = 36,
                    CornerRadius = new CornerRadius(18),
                    Margin = new Thickness(0, 0, 8, 8),
                    Cursor = Cursors.Hand,
                    Background = Theme.Brush((Color)ColorConverter.ConvertFromString(hex)),
                    BorderBrush = Brushes.White,
                    BorderThickness = new Thickness(hex == S.Accent ? 3 : 0)
                };
                dot.MouseLeftButtonUp += (_, _) => Pick(hex);
                wrap.Children.Add(dot);
            }
            wrap.Children.Add(Button(Lang.T("Otro…", "Other…"), PickCustom));
        }
        void Pick(string hex)
        {
            S.Accent = hex;
            Config.Save();
            Refresh();
        }
        void PickCustom()
        {
            var c = Theme.Accent;
            using var dialog = new System.Windows.Forms.ColorDialog { FullOpen = true, Color = System.Drawing.Color.FromArgb(c.R, c.G, c.B) };
            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                Pick($"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}");
        }
        Refresh();
        return wrap;
    }

    void PickIcon()
    {
        var dialog = new OpenFileDialog { Filter = Lang.T("Imágenes", "Images") + "|*.png;*.jpg;*.jpeg" };
        if (dialog.ShowDialog(this) != true) return;
        string dest = Path.Combine(Config.Folder, "icono" + Path.GetExtension(dialog.FileName).ToLowerInvariant());
        if (!string.Equals(dest, dialog.FileName, StringComparison.OrdinalIgnoreCase)) File.Copy(dialog.FileName, dest, true);
        S.IconImage = dest;
        Config.Save();
    }

    StackPanel Behavior()
    {
        var p = new StackPanel();
        p.Children.Add(Heading(Lang.T("Abrir y cerrar", "Open and close")));
        p.Children.Add(Check(Lang.T("Abrir al pasar el mouse (si no, con clic)", "Open on hover (otherwise on click)"), S.OpenOnHover, v => S.OpenOnHover = v));
        p.Children.Add(Slider(Lang.T("Espera antes de abrir", "Delay before opening"), 0, 1000, 20, S.HoverDelay, v => $"{v:0} ms", v => S.HoverDelay = (int)v));
        p.Children.Add(Slider(Lang.T("Velocidad de la animación", "Animation speed"), 0.5, 3, 0.1, S.AnimationSpeed, v => $"{v:0.0}x", v => S.AnimationSpeed = v));
        p.Children.Add(Heading("Windows"));
        p.Children.Add(Check(Lang.T("Iniciar con Windows", "Start with Windows"), Startup.Enabled, v => Startup.Enabled = v));
        p.Children.Add(Heading(Lang.T("Idioma", "Language")));
        string[] codes = ["", "es", "en"];
        var combo = new ComboBox { Width = 200, HorizontalAlignment = HorizontalAlignment.Left, ItemsSource = new[] { Lang.T("Automático", "Automatic"), "Español", "English" } };
        combo.SelectedIndex = Math.Max(0, Array.IndexOf(codes, S.Language));
        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedIndex < 0) return;
            S.Language = codes[combo.SelectedIndex];
            Config.Save();
            Dispatcher.BeginInvoke(() =>
            {
                Close();
                icon.OpenSettings();
            });
        };
        p.Children.Add(combo);
        return p;
    }

    DockPanel Games()
    {
        list = new ListBox { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        list.MouseDoubleClick += (_, _) => With(g => GameStore.Rename(g));
        var buttons = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        buttons.Children.Add(Button(Lang.T("Agregar…", "Add…"), GameStore.Browse));
        buttons.Children.Add(Button(Lang.T("Subir", "Up"), () => With(g => GameStore.Move(g, -1))));
        buttons.Children.Add(Button(Lang.T("Bajar", "Down"), () => With(g => GameStore.Move(g, 1))));
        buttons.Children.Add(Button(Lang.T("Imagen…", "Image…"), () => With(GameStore.ChooseImage)));
        buttons.Children.Add(Button(Lang.T("Nombre…", "Rename…"), () => With(GameStore.Rename)));
        buttons.Children.Add(Button(Lang.T("Quitar", "Remove"), () => With(GameStore.Remove)));
        var dock = new DockPanel { Margin = new Thickness(8) };
        var hint = new TextBlock
        {
            Text = Lang.T("También puedes arrastrar aquí tus juegos o accesos directos.", "You can also drop games or shortcuts here."),
            Margin = new Thickness(0, 6, 0, 10),
            Opacity = 0.7
        };
        DockPanel.SetDock(hint, Dock.Top);
        DockPanel.SetDock(buttons, Dock.Bottom);
        dock.Children.Add(hint);
        dock.Children.Add(buttons);
        dock.Children.Add(list);
        return dock;
    }

    void With(Action<Game> action)
    {
        if (list.SelectedItem is ListBoxItem { Tag: Game g }) action(g);
    }

    string shownKey;

    void FillGames()
    {
        var games = GameStore.All();
        string key = string.Join("|", games.Select(g => g.FileName + (g.Cover is { } c ? File.GetLastWriteTimeUtc(c).Ticks : 0)));
        if (key == shownKey && list.Items.Count == games.Count) return;
        shownKey = key;
        string selected = ((list.SelectedItem as ListBoxItem)?.Tag as Game)?.FileName;
        list.Items.Clear();
        foreach (var g in games)
        {
            var row = Row(
                new Image { Source = g.Image, Width = 32, Height = 32, Margin = new Thickness(0, 0, 12, 0) },
                new TextBlock { Text = g.Name, VerticalAlignment = VerticalAlignment.Center });
            var item = new ListBoxItem { Content = row, Tag = g };
            list.Items.Add(item);
            if (g.FileName == selected) list.SelectedItem = item;
        }
    }
}
