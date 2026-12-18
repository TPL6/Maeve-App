using System.IO;
using System.Text.Json;
using MaeveBattleSymphony.Data;
using MaeveBattleSymphony.Models;

namespace MaeveBattleSymphony.Services;

public sealed class SymphonyLibraryService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _filePath;

    public SymphonyLibraryService(string? customPath = null)
    {
        _filePath = string.IsNullOrWhiteSpace(customPath)
            ? Path.Combine(AppContext.BaseDirectory, "maeve_symphony.json")
            : customPath;
    }

    public string StoragePath => _filePath;

    public List<SymphonySpell> LoadOrCreateDefaults()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                string json = File.ReadAllText(_filePath);
                var loaded = JsonSerializer.Deserialize<List<SymphonySpell>>(json, JsonOptions);
                if (loaded is { Count: > 0 })
                {
                    foreach (var sp in loaded)
                    {
                        sp.Tier = Math.Clamp(sp.Tier, 1, 5);
                        if (string.IsNullOrWhiteSpace(sp.TierTitle))
                            sp.TierTitle = SymphonySpell.GetTierTitle(sp.Tier);
                    }
                    return loaded;
                }
            }
        }
        catch
        {
            // Fall back cleanly
        }

        var defaults = BattleSymphonyCatalog.CreateDefaults();
        Save(defaults);
        return defaults;
    }

    public void Save(IEnumerable<SymphonySpell> spells)
    {
        try
        {
            string? dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(_filePath, JsonSerializer.Serialize(spells.ToList(), JsonOptions));
        }
        catch
        {
            // Stay resilient in read-only dirs
        }
    }
}
