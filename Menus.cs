using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Threading;

namespace HalfMoon;

static class Menus
{
    const string Xaml = """
        <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
          <Style x:Key="Menu" TargetType="ContextMenu">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="HasDropShadow" Value="False"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="ContextMenu">
                  <Border Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1" CornerRadius="12" Padding="6" Margin="8">
                    <ItemsPresenter/>
                  </Border>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>
          <Style x:Key="Item" TargetType="MenuItem">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="Foreground" Value="White"/>
            <Setter Property="FontSize" Value="14"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="MenuItem">
                  <Border x:Name="Row" Background="Transparent" CornerRadius="8" Padding="10,7,24,7" MinWidth="200">
                    <StackPanel Orientation="Horizontal">
                      <TextBlock Text="{TemplateBinding Tag}" FontFamily="Segoe Fluent Icons, Segoe MDL2 Assets" FontSize="15" Width="28" VerticalAlignment="Center" Foreground="{TemplateBinding BorderBrush}"/>
                      <ContentPresenter ContentSource="Header" VerticalAlignment="Center"/>
                    </StackPanel>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property="IsHighlighted" Value="True">
                      <Setter TargetName="Row" Property="Background" Value="{Binding Background, RelativeSource={RelativeSource TemplatedParent}}"/>
                    </Trigger>
                    <Trigger Property="IsEnabled" Value="False">
                      <Setter Property="Opacity" Value="0.4"/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>
          <Style x:Key="Line" TargetType="Separator">
            <Setter Property="OverridesDefaultStyle" Value="True"/>
            <Setter Property="Template">
              <Setter.Value>
                <ControlTemplate TargetType="Separator">
                  <Border Height="1" Margin="8,5" Background="#30FFFFFF"/>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>
        </ResourceDictionary>
        """;

    static readonly ResourceDictionary Styles = (ResourceDictionary)XamlReader.Parse(Xaml);

    static readonly int[] CloseKeys = [0x01, 0x02, 0x04, 0x1B];

    public static ContextMenu Create()
    {
        var menu = new ContextMenu
        {
            Style = (Style)Styles["Menu"],
            Background = Theme.Brush(Theme.Outer),
            BorderBrush = Theme.Brush(Theme.Alpha(Theme.Accent, 0.5))
        };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        timer.Tick += (_, _) =>
        {
            int pressed = 0;
            foreach (int key in CloseKeys)
                if (Native.GetAsyncKeyState(key) != 0) pressed = key;
            if (pressed == 0x1B || (pressed != 0 && !CursorOver(menu))) menu.IsOpen = false;
        };
        menu.Opened += (_, _) =>
        {
            foreach (int key in CloseKeys) Native.GetAsyncKeyState(key);
            timer.Start();
        };
        menu.Closed += (_, _) => timer.Stop();
        return menu;
    }

    static bool CursorOver(ContextMenu menu) =>
        PresentationSource.FromVisual(menu) is HwndSource source
        && Native.GetWindowRect(source.Handle, out var r)
        && Native.GetCursorPos(out var p)
        && p.X >= r.L && p.X < r.R && p.Y >= r.T && p.Y < r.B;

    public static ContextMenu Add(this ContextMenu menu, string glyph, string text, Action action, bool enabled = true)
    {
        var item = new MenuItem
        {
            Style = (Style)Styles["Item"],
            Header = text,
            Tag = glyph,
            IsEnabled = enabled,
            Background = Theme.Brush(Theme.Alpha(Theme.Accent, 0.35)),
            BorderBrush = Theme.Brush(Theme.Accent)
        };
        item.Click += (_, _) => action();
        menu.Items.Add(item);
        return menu;
    }

    public static ContextMenu Line(this ContextMenu menu)
    {
        menu.Items.Add(new Separator { Style = (Style)Styles["Line"] });
        return menu;
    }
}
