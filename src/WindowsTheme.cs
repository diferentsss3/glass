using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace GlassStudio;

/// <summary>Меняет только настройки текущего пользователя. Без прав администратора и фоновых служб.</summary>
static class WindowsTheme
{
    const string Personalize = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    const string Dwm = @"Software\Microsoft\Windows\DWM";
    const string Accent = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent";
    const string Advanced = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    const string Desktop = @"Control Panel\Desktop";
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";

    static readonly (string Key, string Name)[] Touched =
    {
        (Personalize, "AppsUseLightTheme"), (Personalize, "SystemUsesLightTheme"),
        (Personalize, "EnableTransparency"), (Personalize, "ColorPrevalence"),
        (Dwm, "AccentColor"), (Dwm, "ColorizationColor"), (Dwm, "ColorizationAfterglow"), (Dwm, "ColorPrevalence"),
        (Accent, "AccentColorMenu"), (Accent, "StartColorMenu"), (Accent, "AccentPalette"),
        (Advanced, "TaskbarAl"),
        (Desktop, "Wallpaper"), (Desktop, "WallpaperStyle"), (Desktop, "TileWallpaper"), (Desktop, "AutoColorization"),
    };

    record Saved(string Key, string Name, RegistryValueKind? Kind, string? Data);

    static string BackupPath => Path.Combine(Settings.Folder, "backup.json");
    public static bool HasBackup => File.Exists(BackupPath);

    /// <summary>Сохраняет исходные значения один раз, перед самым первым изменением.</summary>
    public static void Backup()
    {
        if (HasBackup) return;
        var list = new List<Saved>();
        foreach (var (key, name) in Touched)
        {
            using var k = Registry.CurrentUser.OpenSubKey(key);
            var value = k?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (value is null) { list.Add(new(key, name, null, null)); continue; }
            var data = value is byte[] bytes ? Convert.ToBase64String(bytes) : value.ToString();
            list.Add(new(key, name, k!.GetValueKind(name), data));
        }
        Directory.CreateDirectory(Settings.Folder);
        File.WriteAllText(BackupPath, JsonSerializer.Serialize(list));
    }

    public static void Restore()
    {
        DockWindow.Stop();
        SetDockAutostart(false);
        var settings = Settings.Load();
        settings.DockEnabled = false;
        settings.Save();
        if (!HasBackup) return;

        var list = JsonSerializer.Deserialize<List<Saved>>(File.ReadAllText(BackupPath))!;
        foreach (var s in list)
        {
            using var k = Registry.CurrentUser.CreateSubKey(s.Key);
            if (s.Kind is not { } kind) { k.DeleteValue(s.Name, false); continue; }
            object data = kind switch
            {
                RegistryValueKind.DWord => int.Parse(s.Data!),
                RegistryValueKind.QWord => long.Parse(s.Data!),
                RegistryValueKind.Binary => Convert.FromBase64String(s.Data!),
                _ => s.Data!,
            };
            k.SetValue(s.Name, data, kind);
        }
        var wallpaper = list.FirstOrDefault(s => s.Name == "Wallpaper")?.Data ?? "";
        Native.SystemParametersInfo(0x14, 0, wallpaper, 3);
        Broadcast();
        File.Delete(BackupPath);
    }

    public static void Apply(Theme theme, Settings s)
    {
        Backup();
        ApplyOptions(s);
        ApplyAccent(theme.Accent);
        SetWallpaper(RenderWallpaper(theme));
        Broadcast();
    }

    public static void ApplyOptions(Settings s)
    {
        Backup();
        Set(Personalize, "AppsUseLightTheme", s.DarkMode ? 0 : 1);
        Set(Personalize, "SystemUsesLightTheme", s.DarkMode ? 0 : 1);
        Set(Personalize, "EnableTransparency", s.Transparency ? 1 : 0);
        Set(Personalize, "ColorPrevalence", s.AccentOnTaskbar && s.DarkMode ? 1 : 0);
        Set(Advanced, "TaskbarAl", s.CenterTaskbar ? 1 : 0);
        Broadcast();
    }

    static void ApplyAccent(Color c)
    {
        Set(Desktop, "AutoColorization", "0");
        Set(Dwm, "AccentColor", Abgr(c));
        var argb = unchecked((int)(0xC4000000u | (uint)c.R << 16 | (uint)c.G << 8 | c.B));
        Set(Dwm, "ColorizationColor", argb);
        Set(Dwm, "ColorizationAfterglow", argb);
        Set(Accent, "AccentColorMenu", Abgr(c));
        Set(Accent, "StartColorMenu", Abgr(Mix(c, Colors.Black, 0.25)));

        double[] steps = { 0.6, 0.4, 0.2, 0, -0.2, -0.4, -0.6, 0 };
        var palette = new byte[32];
        for (var i = 0; i < steps.Length; i++)
        {
            var p = Mix(c, steps[i] > 0 ? Colors.White : Colors.Black, Math.Abs(steps[i]));
            palette[i * 4] = p.R; palette[i * 4 + 1] = p.G; palette[i * 4 + 2] = p.B;
        }
        using var k = Registry.CurrentUser.CreateSubKey(Accent);
        k.SetValue("AccentPalette", palette, RegistryValueKind.Binary);
    }

    static Color Mix(Color a, Color b, double t) => Color.FromRgb(
        (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));

    static int Abgr(Color c) => unchecked((int)(0xFF000000u | (uint)c.B << 16 | (uint)c.G << 8 | c.R));

    static void Set(string key, string name, object value)
    {
        using var k = Registry.CurrentUser.CreateSubKey(key);
        k.SetValue(name, value);
    }

    static string RenderWallpaper(Theme t)
    {
        int w = Native.GetSystemMetrics(0), h = Native.GetSystemMetrics(1);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            var sky = new LinearGradientBrush { StartPoint = new(0.3, 0), EndPoint = new(0.7, 1) };
            sky.GradientStops.Add(new(t.Top, 0));
            sky.GradientStops.Add(new(t.Middle, 0.45));
            sky.GradientStops.Add(new(t.Bottom, 1));
            dc.DrawRectangle(sky, null, new Rect(0, 0, w, h));
            var glow = new RadialGradientBrush(Color.FromArgb(90, t.Top.R, t.Top.G, t.Top.B), Colors.Transparent);
            dc.DrawEllipse(glow, null, new Point(w * 0.75, h * 0.3), w * 0.35, h * 0.45);
            dc.DrawEllipse(glow, null, new Point(w * 0.15, h * 0.8), w * 0.3, h * 0.35);
        }
        var bitmap = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var folder = Path.Combine(Settings.Folder, "wallpapers");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, t.Name.Replace(' ', '_') + ".png");
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
        return path;
    }

    public static void SetWallpaper(string path)
    {
        Backup();
        Set(Desktop, "WallpaperStyle", "10");
        Set(Desktop, "TileWallpaper", "0");
        if (!Native.SystemParametersInfo(0x14, 0, path, 3))
            throw new InvalidOperationException("Windows не смогла установить обои.");
    }

    static void Broadcast() =>
        Native.SendMessageTimeout(new IntPtr(0xFFFF), 0x1A, IntPtr.Zero, "ImmersiveColorSet", 2, 2000, out _);

    public static void SetDockAutostart(bool on)
    {
        using var k = Registry.CurrentUser.CreateSubKey(Run);
        if (on) k.SetValue("GlassStudioDock", $"\"{Environment.ProcessPath}\" --dock");
        else k.DeleteValue("GlassStudioDock", false);
    }

    public static async Task RestartExplorer()
    {
        var session = Process.GetCurrentProcess().SessionId;
        foreach (var p in Process.GetProcessesByName("explorer"))
            if (p.SessionId == session) p.Kill();
        await Task.Delay(3000);
        if (!Process.GetProcessesByName("explorer").Any(p => p.SessionId == session))
            Process.Start("explorer.exe");
    }
}
