using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace GlassStudio;

/// <summary>Лёгкий док: отдельный процесс без таймеров и анимаций, в простое ничего не делает.</summary>
class DockWindow : Window
{
    const string MutexName = "GlassStudio.Dock";
    const string StopName = "GlassStudio.Dock.Stop";
    static Mutex? _mutex;
    static EventWaitHandle? _stop;

    public static bool TryStart()
    {
        _mutex = new Mutex(true, MutexName, out var first);
        if (!first) return false;
        _stop = new EventWaitHandle(false, EventResetMode.AutoReset, StopName);
        var dock = new DockWindow(Settings.Load());
        ThreadPool.RegisterWaitForSingleObject(_stop,
            (_, _) => dock.Dispatcher.Invoke(() => Application.Current.Shutdown()), null, -1, true);
        dock.Show();
        return true;
    }

    public static void Stop()
    {
        if (!EventWaitHandle.TryOpenExisting(StopName, out var handle)) return;
        using (handle) handle.Set();
        // ждём, пока старый док освободит мьютекс
        for (var i = 0; i < 40 && Mutex.TryOpenExisting(MutexName, out var m); i++)
        {
            m.Dispose();
            Thread.Sleep(50);
        }
    }

    DockWindow(Settings s)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = s.DockTopmost;
        SizeToContent = SizeToContent.WidthAndHeight;

        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        Add(panel, "\uE8B7", "Проводник", "explorer.exe", "#8FD3B6");
        Add(panel, "\uE774", "Браузер", "https://www.bing.com", "#8CC2FF");
        Add(panel, "\uE715", "Почта", "mailto:", "#F2A7A0");
        Add(panel, "\uE8EF", "Калькулятор", "calc.exe", "#F5C451");
        Add(panel, "\uE70F", "Блокнот", "notepad.exe", "#C3A6F5");
        Add(panel, "\uE713", "Параметры", "ms-settings:", "#D1D1D6");

        Content = new Border
        {
            Child = panel,
            Padding = new Thickness(12, 10, 2, 0),
            CornerRadius = new CornerRadius(s.DockRadius),
            Background = new SolidColorBrush(Color.FromArgb((byte)(255 * s.DockOpacity / 100), 30, 40, 36)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)),
            BorderThickness = new Thickness(1),
        };

        SizeChanged += (_, _) =>
        {
            var area = SystemParameters.WorkArea;
            Left = area.Left + (area.Width - ActualWidth) / 2;
            Top = area.Bottom - ActualHeight - 8;
        };
        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            var style = Native.GetWindowLongPtr(hwnd, -20).ToInt64() | 0x80; // не показывать в Alt+Tab
            Native.SetWindowLongPtr(hwnd, -20, new IntPtr(style));
        };
    }

    static void Add(Panel panel, string glyph, string tip, string target, string color)
    {
        var button = new Button
        {
            Content = new TextBlock
            {
                Text = glyph,
                FontFamily = new FontFamily("Segoe Fluent Icons"),
                FontSize = 22,
                Foreground = (Brush)new BrushConverter().ConvertFromString(color)!,
            },
            ToolTip = tip,
            Padding = new Thickness(10),
        };
        System.Windows.Automation.AutomationProperties.SetName(button, tip);
        button.Click += (_, _) => Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        panel.Children.Add(button);
    }
}
