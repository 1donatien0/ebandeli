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
    private readonly Action _pause;
    private readonly bool _canSave = true;

    public SettingsStore(string? directory = null, Action? pause = null)
    {
        _pause = pause ?? (() => Thread.Sleep(100));
        var dir = directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ebandeli");
        Directory.CreateDirectory(dir);
        _path = Path.Combine(dir, "settings.json");
        try
        {
            _model = Load();
        }
        catch (Exception ex)
        {
            // Le fichier existe mais reste occupé : l'écraser ferait perdre les vrais réglages.
            Log.Error(ex);
            _model = new SettingsModel();
            _canSave = false;
        }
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

    // La version du Microsoft Store demande l'accord de l'utilisateur, une seule fois, avant d'intercepter la touche.
    public bool WindowsKeyAsked => _model.WindowsKeyAsked;

    public void AnswerWindowsKey(bool accepted)
    {
        _model.WindowsKeyAsked = true;
        _model.InterceptWindowsKey = accepted;
        Save();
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
        if (!File.Exists(_path))
            return new SettingsModel();

        var json = ReadWhenAvailable();
        try
        {
            return Complete(JsonSerializer.Deserialize<SettingsModel>(json, JsonOpts) ?? new SettingsModel());
        }
        catch (JsonException ex)
        {
            Log.Error(ex);
            KeepUnreadableFile();
            return new SettingsModel();
        }
    }

    // Un antivirus ou une synchronisation peut occuper le fichier un court instant.
    private string ReadWhenAvailable()
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return File.ReadAllText(_path);
            }
            catch (IOException) when (attempt < 10)
            {
                _pause();
            }
        }
    }

    // Un fichier modifié à la main peut contenir des listes ou des éléments nuls.
    private static SettingsModel Complete(SettingsModel model)
    {
        model.Pins ??= [];
        model.Pins.RemoveAll(string.IsNullOrEmpty);
        model.Recent ??= [];
        model.Recent.RemoveAll(r => string.IsNullOrEmpty(r?.Key));
        return model;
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
        if (!_canSave)
            return;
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
