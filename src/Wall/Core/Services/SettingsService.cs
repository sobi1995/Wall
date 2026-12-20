using System.Text.Json;
using Wall.Core.Models;

namespace Wall.Core.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly LogService _log;
    private readonly object _gate = new();

    public AppSettings Current { get; private set; } = new();

    public event EventHandler? Changed;

    public SettingsService(LogService log)
    {
        _log = log;
        Load();
    }

    public void Load()
    {
        AppPaths.EnsureCreated();
        try
        {
            if (File.Exists(AppPaths.SettingsFile))
            {
                var json = File.ReadAllText(AppPaths.SettingsFile);
                Current = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
                using var doc = JsonDocument.Parse(json);
                if (!doc.RootElement.TryGetProperty("wikimediaEnabled", out _))
                    Current.WikimediaEnabled = true;
                if (!doc.RootElement.TryGetProperty("picsumEnabled", out _))
                    Current.PicsumEnabled = true;
            }
        }
        catch (Exception ex)
        {
            _log.Error("Failed to load settings", ex);
            Current = new AppSettings();
        }

        if (string.IsNullOrWhiteSpace(Current.DownloadFolder))
            Current.DownloadFolder = AppPaths.DefaultDownloadFolder;

        if (Current.SelectedCategoryIds.Count == 0)
            Current.SelectedCategoryIds = ["nature"];
    }

    public void Save()
    {
        lock (_gate)
        {
            try
            {
                AppPaths.EnsureCreated();
                var json = JsonSerializer.Serialize(Current, JsonOptions);
                var temp = AppPaths.SettingsFile + ".tmp";
                File.WriteAllText(temp, json);
                File.Copy(temp, AppPaths.SettingsFile, overwrite: true);
                File.Delete(temp);
            }
            catch (Exception ex)
            {
                _log.Error("Failed to save settings", ex);
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Update(Action<AppSettings> mutate)
    {
        mutate(Current);
        Save();
    }

    public string GetWallhavenApiKey() => SecretStore.Unprotect(Current.WallhavenApiKeyProtected);

    public void SetWallhavenApiKey(string? key)
    {
        Current.WallhavenApiKeyProtected = SecretStore.Protect(key);
        Save();
    }
}
