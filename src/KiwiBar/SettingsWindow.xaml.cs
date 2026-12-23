using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using KiwiBar.Shell;

namespace KiwiBar;

/// <summary>Changes apply and save as soon as you pick them, like on the mac.</summary>
public partial class SettingsWindow : Window
{
    private static SettingsWindow? _open;

    private static readonly (CornerAction Action, string Label)[] Choices =
    [
        (CornerAction.None, "Nothing"),
        (CornerAction.TaskView, "Task view"),
        (CornerAction.ShowDesktop, "Show desktop"),
        (CornerAction.StartMenu, "Start menu"),
        (CornerAction.Notifications, "Notifications"),
        (CornerAction.QuickSettings, "Quick settings"),
        (CornerAction.Lock, "Lock"),
    ];

    private SettingsWindow()
    {
        InitializeComponent();
        var settings = Settings.Current;
        foreach (var look in Enum.GetValues<Look>()) Cards.Children.Add(MakeCard(look));
        AppearanceTab.Checked += (_, _) => ShowPane(AppearancePane);
        DockTab.Checked += (_, _) => ShowPane(DockPane);
        CornersTab.Checked += (_, _) => ShowPane(CornersPane);
        HideDock.IsChecked = settings.HideDock;
        HideDock.Click += (_, _) => SetDockHiding(HideDock.IsChecked == true);
        Bind(TopLeft, settings.TopLeft, a => settings.TopLeft = a);
        Bind(TopRight, settings.TopRight, a => settings.TopRight = a);
        Bind(BottomLeft, settings.BottomLeft, a => settings.BottomLeft = a);
        Bind(BottomRight, settings.BottomRight, a => settings.BottomRight = a);
    }

    /// <summary>Only ever one of these windows.</summary>
    public static void Open()
    {
        if (_open is null)
        {
            _open = new SettingsWindow();
            _open.Closed += (_, _) => _open = null;
            _open.Show();
        }
        _open.Activate();
    }

    private void ShowPane(UIElement pane)
    {
        AppearancePane.Visibility = pane == AppearancePane ? Visibility.Visible : Visibility.Collapsed;
        DockPane.Visibility = pane == DockPane ? Visibility.Visible : Visibility.Collapsed;
        CornersPane.Visibility = pane == CornersPane ? Visibility.Visible : Visibility.Collapsed;
    }

    private static void SetDockHiding(bool hide)
    {
        Settings.Current.HideDock = hide;
        Settings.Current.Save();
        ((App)Application.Current).ReloadBars();
    }

    /// <summary>A tiny bar and dock. Giving it that look's theme file colours it for free.</summary>
    private RadioButton MakeCard(Look look)
    {
        var icons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var colour in new[] { "#D97757", "#5865F2", "#2C9CF0" })
            icons.Children.Add(new Border
            {
                Width = 14, Height = 14, Margin = new Thickness(2), CornerRadius = new CornerRadius(4),
                Background = (Brush)new BrushConverter().ConvertFromString(colour)!,
            });

        var dock = new Border
        {
            Child = icons, Padding = new Thickness(3), CornerRadius = new CornerRadius(7),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 8),
        };
        dock.SetResourceReference(Border.BackgroundProperty, "DockBackground");

        var bar = new Border { Height = 10, VerticalAlignment = VerticalAlignment.Top, CornerRadius = new CornerRadius(10, 10, 0, 0) };
        bar.SetResourceReference(Border.BackgroundProperty, "BarBackground");

        var preview = new Grid { Width = 114, Height = 96 };
        preview.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"Themes/{look}.xaml", UriKind.Relative) });
        preview.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(10),
            Background = new LinearGradientBrush(Color.FromRgb(0x5B, 0x8D, 0xD9), Color.FromRgb(0x2B, 0x3A, 0x7A), 45),
        });
        preview.Children.Add(bar);
        preview.Children.Add(dock);

        var card = new RadioButton
        {
            Style = (Style)FindResource("LookCard"), Content = preview, Tag = look.ToString(),
            IsChecked = Settings.Current.Look == look,
        };
        // applies on click, no Apply button
        card.Checked += (_, _) =>
        {
            Settings.Current.Look = look;
            Settings.Current.Save();
            ((App)Application.Current).ReloadBars();
        };
        return card;
    }

    private void OnDrag(object sender, MouseButtonEventArgs e) => DragMove();

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private static void Bind(ComboBox box, CornerAction current, Action<CornerAction> set)
    {
        box.ItemsSource = Choices.Select(c => c.Label).ToList();
        box.SelectedIndex = Math.Max(0, Array.FindIndex(Choices, c => c.Action == current));
        box.SelectionChanged += (_, _) =>
        {
            set(Choices[box.SelectedIndex].Action);
            Settings.Current.Save();
        };
    }
}
