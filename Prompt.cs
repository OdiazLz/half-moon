namespace HalfMoon;

static class Prompt
{
    public static string Ask(string title, string value)
    {
        var box = new TextBox { Text = value, MinWidth = 300, Margin = new Thickness(0, 0, 0, 14) };
        var ok = new Button { Content = Lang.T("Guardar", "Save"), IsDefault = true, MinWidth = 90, Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = Lang.T("Cancelar", "Cancel"), IsCancel = true, MinWidth = 90 };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(box);
        panel.Children.Add(buttons);
        var window = new Window
        {
            Title = title,
            ThemeMode = ThemeMode.Dark,
            Content = panel,
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Topmost = true
        };
        ok.Click += (_, _) => window.DialogResult = true;
        window.Loaded += (_, _) => { window.Activate(); box.Focus(); box.SelectAll(); };
        return window.ShowDialog() == true ? box.Text : null;
    }
}
