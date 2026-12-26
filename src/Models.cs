using System.IO;
using System.Text.Json;
using System.Windows.Media;

namespace GlassStudio;

public record Theme(string Name, string Description, Color Accent, Color Top, Color Middle, Color Bottom)
{
    static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    public static readonly Theme[] All =
    {
        new("Sage Glass", "Тёмное зеленоватое стекло", C("#4F8C76"), C("#8AA094"), C("#3D524A"), C("#111A17")),
        new("Graphite", "Нейтральный графит", C("#6E6E73"), C("#8E8E93"), C("#48484A"), C("#141416")),
        new("Midnight", "Глубокий синий", C("#3A6FC4"), C("#5E86C9"), C("#27406E"), C("#0B1020")),
        new("Sunset", "Тёплый закат", C("#B85C6E"), C("#F0A077"), C("#8E4A5C"), C("#1E1220")),
    };
}

public class Settings
{
    public bool Transparency { get; set; } = true;
    public bool DarkMode { get; set; } = true;
    public bool CenterTaskbar { get; set; } = true;
    public bool AccentOnTaskbar { get; set; } = false;
    public bool DockEnabled { get; set; } = false;
    public bool DockTopmost { get; set; } = false;
    public double DockOpacity { get; set; } = 60;
    public double DockRadius { get; set; } = 18;

    public static string Folder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GlassStudio");
    static string FilePath => Path.Combine(Folder, "settings.json");

    public static Settings Load()
    {
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new(); }
        catch (Exception e) when (e is IOException or JsonException) { return new(); }
    }

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
    }
}
