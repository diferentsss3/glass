using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace GlassStudio;

public partial class MainWindow : Window
{
    readonly Settings _settings = Settings.Load();

    public MainWindow()
    {
        InitializeComponent();
        Load();
        foreach (var theme in Theme.All) ThemeCards.Children.Add(Card(theme));
        SourceInitialized += (_, _) => EnableGlass();
    }

    void EnableGlass()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(hwnd)!.CompositionTarget!.BackgroundColor = Colors.Transparent;
        var style = Native.GetWindowLongPtr(hwnd, -16).ToInt64() & ~0x80000L; // убрать системные кнопки
        Native.SetWindowLongPtr(hwnd, -16, new IntPtr(style));
        int dark = 1, round = 2, acrylic = 3;
        Native.DwmSetWindowAttribute(hwnd, 20, ref dark, 4);
        Native.DwmSetWindowAttribute(hwnd, 33, ref round, 4);
        if (Native.DwmSetWindowAttribute(hwnd, 38, ref acrylic, 4) != 0)
            Root.Background = new SolidColorBrush(Color.FromRgb(28, 36, 33)); // до Windows 11 22H2
    }

    Button Card(Theme theme)
    {
        var preview = new Border
        {
            Width = 310, Height = 130, CornerRadius = new CornerRadius(10),
            Background = new LinearGradientBrush(new GradientStopCollection
            {
                new(theme.Top, 0), new(theme.Middle, 0.45), new(theme.Bottom, 1),
            }, 80),
        };
        var stack = new StackPanel();
        stack.Children.Add(preview);
        stack.Children.Add(new TextBlock { Text = theme.Name, FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(4, 8, 0, 0) });
        stack.Children.Add(new TextBlock { Text = theme.Description, FontSize = 12, Margin = new Thickness(4, 2, 0, 0) });
        var button = new Button { Content = stack, Padding = new Thickness(8), Margin = new Thickness(0, 0, 14, 14) };
        System.Windows.Automation.AutomationProperties.SetName(button, "Применить тему " + theme.Name);
        button.Click += (_, _) =>
        {
            Read();
            WindowsTheme.Apply(theme, _settings);
            Status.Text = $"Тема «{theme.Name}» применена.";
        };
        return button;
    }

    void Load()
    {
        Transparency.IsChecked = _settings.Transparency;
        DarkMode.IsChecked = _settings.DarkMode;
        CenterTaskbar.IsChecked = _settings.CenterTaskbar;
        AccentOnTaskbar.IsChecked = _settings.AccentOnTaskbar;
        DockEnabled.IsChecked = _settings.DockEnabled;
        DockTopmost.IsChecked = _settings.DockTopmost;
        DockOpacity.Value = _settings.DockOpacity;
        DockRadius.Value = _settings.DockRadius;
    }

    void Read()
    {
        _settings.Transparency = Transparency.IsChecked == true;
        _settings.DarkMode = DarkMode.IsChecked == true;
        _settings.CenterTaskbar = CenterTaskbar.IsChecked == true;
        _settings.AccentOnTaskbar = AccentOnTaskbar.IsChecked == true;
        _settings.DockEnabled = DockEnabled.IsChecked == true;
        _settings.DockTopmost = DockTopmost.IsChecked == true;
        _settings.DockOpacity = DockOpacity.Value;
        _settings.DockRadius = DockRadius.Value;
        _settings.Save();
    }

    void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (Page3 is null) return; // XAML ещё загружается
        var index = int.Parse((string)((RadioButton)sender).Tag);
        var pages = new[] { Page0, Page1, Page2, Page3 };
        for (var i = 0; i < pages.Length; i++)
            pages[i].Visibility = i == index ? Visibility.Visible : Visibility.Collapsed;
        Status.Text = "";
    }

    void Options_Click(object sender, RoutedEventArgs e)
    {
        Read();
        WindowsTheme.ApplyOptions(_settings);
        Status.Text = "Настройки применены.";
    }

    void Dock_Click(object sender, RoutedEventArgs e)
    {
        Read();
        DockWindow.Stop();
        WindowsTheme.SetDockAutostart(_settings.DockEnabled);
        if (_settings.DockEnabled) Process.Start(Environment.ProcessPath!, "--dock");
        Status.Text = _settings.DockEnabled ? "Док запущен." : "Док выключен.";
    }

    void Wallpaper_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Картинки|*.jpg;*.jpeg;*.png;*.bmp" };
        if (dialog.ShowDialog(this) != true) return;
        WindowsTheme.SetWallpaper(dialog.FileName);
        Status.Text = "Обои установлены.";
    }

    async void Explorer_Click(object sender, RoutedEventArgs e)
    {
        Status.Text = "Перезапускаю проводник…";
        await WindowsTheme.RestartExplorer();
        Status.Text = "Проводник перезапущен.";
    }

    void Restore_Click(object sender, RoutedEventArgs e)
    {
        if (!WindowsTheme.HasBackup && !_settings.DockEnabled) { Status.Text = "Изменений ещё не было."; return; }
        WindowsTheme.Restore();
        _settings.DockEnabled = false;
        DockEnabled.IsChecked = false;
        Status.Text = "Прежние настройки возвращены.";
    }

    void Winget_Click(object sender, RoutedEventArgs e)
    {
        var id = (string)((Button)sender).Tag;
        if (MessageBox.Show(this, $"Установить {id} через winget?", "Glass Studio", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        Process.Start(new ProcessStartInfo("cmd.exe", $"/k winget install --id {id} -e") { UseShellExecute = true });
    }

    void Blur_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("https://github.com/Maplespe/ExplorerBlurMica") { UseShellExecute = true });

    void Close_Click(object sender, RoutedEventArgs e) => Close();
    void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
}
