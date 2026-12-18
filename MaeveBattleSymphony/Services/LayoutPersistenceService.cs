using System.IO;
using System.Text.Json;
using MaeveBattleSymphony.Models;

namespace MaeveBattleSymphony.Services;

public sealed class LayoutPersistenceService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _filePath;

    public LayoutPersistenceService(string? customPath = null)
    {
        _filePath = string.IsNullOrWhiteSpace(customPath)
            ? Path.Combine(AppContext.BaseDirectory, "maeve_layout.json")
            : customPath;
    }

    public string StoragePath => _filePath;

    public LayoutConfig LoadOrCreateDefault()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                string json = File.ReadAllText(_filePath);
                var cfg = JsonSerializer.Deserialize<LayoutConfig>(json, JsonOptions);
                if (cfg != null)
                {
                    cfg.EnsureComplete();
                    return cfg;
                }
            }
        }
        catch
        {
            // Fall back to default cleanly
        }

        var def = new LayoutConfig();
        def.EnsureComplete();
        return def;
    }

    public void Save(LayoutConfig config)
    {
        try
        {
            config.EnsureComplete();
            string? dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(_filePath, JsonSerializer.Serialize(config, JsonOptions));
        }
        catch
        {
            // Stay resilient in read-only dirs
        }
    }
}
