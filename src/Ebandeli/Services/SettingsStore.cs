using System.Text.Json;

namespace Ebandeli.Services;

internal sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _path;
    private readonly SettingsModel _model;

    public SettingsStore(string? directory = null)
    {
        var dir = directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ebandeli");
        Directory.CreateDirectory(dir);
        _path = Path.Combine(dir, "settings.json");
        _model = Load();
    }

    public bool InterceptWindowsKey
    {
        get => _model.InterceptWindowsKey;
        set
        {
            if (_model.InterceptWindowsKey == value)
                return;
            _model.InterceptWindowsKey = value;
            Save();
        }
    }

    public bool LaunchAtStartup
    {
        get => _model.LaunchAtStartup;
        set
        {
            if (_model.LaunchAtStartup == value)
                return;
            _model.LaunchAtStartup = value;
            Save();
        }
    }

    public double? BandaLeft => _model.BandaLeft;
    public double? BandaTop => _model.BandaTop;
    public IReadOnlyList<string> Pins => _model.Pins;
    public IReadOnlyList<RecentItem> Recent => _model.Recent;

    public bool IsPinned(string key) => _model.Pins.Contains(key, StringComparer.OrdinalIgnoreCase);

    public void TogglePin(string key)
    {
        var existing = _model.Pins.FindIndex(p => p.Equals(key, StringComparison.OrdinalIgnoreCase));
        if (existing >= 0)
            _model.Pins.RemoveAt(existing);
        else
            _model.Pins.Insert(0, key);
        Save();
    }

    public void Remember(string key)
    {
        _model.Recent.RemoveAll(r => r.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
        _model.Recent.Insert(0, new RecentItem
        {
            Key = key,
            At = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        });
        if (_model.Recent.Count > 8)
            _model.Recent.RemoveRange(8, _model.Recent.Count - 8);
        Save();
    }

    public void SaveBanda(double left, double top)
    {
        _model.BandaLeft = left;
        _model.BandaTop = top;
        Save();
    }

    public void PurgeUnknown(Func<string, bool> exists)
    {
        var pins = _model.Pins.Count;
        var recent = _model.Recent.Count;
        _model.Pins.RemoveAll(p => !exists(p));
        _model.Recent.RemoveAll(r => !exists(r.Key));
        if (pins != _model.Pins.Count || recent != _model.Recent.Count)
            Save();
    }

    private SettingsModel Load()
    {
        try
        {
            if (!File.Exists(_path))
                return new SettingsModel();
            return JsonSerializer.Deserialize<SettingsModel>(File.ReadAllText(_path), JsonOpts) ?? new SettingsModel();
        }
        catch (JsonException ex)
        {
            Log.Error(ex);
            KeepUnreadableFile();
            return new SettingsModel();
        }
        catch (Exception ex)
        {
            Log.Error(ex);
            return new SettingsModel();
        }
    }

    // Le prochain enregistrement écraserait le fichier : on le met de côté pour pouvoir le réparer.
    private void KeepUnreadableFile()
    {
        try
        {
            File.Move(_path, _path + ".bak", overwrite: true);
        }
        catch (Exception ex)
        {
            Log.Error(ex);
        }
    }

    private void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(_model, JsonOpts);
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, _path, overwrite: true);
        }
        catch (Exception ex)
        {
            Log.Error(ex);
        }
    }
}
