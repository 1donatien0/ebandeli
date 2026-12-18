using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace Ebandeli.Models;

public sealed class AppEntry : INotifyPropertyChanged
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required EntryKind Kind { get; init; }
    public string? LinkPath { get; init; }
    public string? AppUserModelId { get; init; }
    public string? TargetPath { get; set; }
    public string? Arguments { get; set; }
    public string? WorkDir { get; set; }
    public string? IconPath { get; init; }
    public string? Subtitle { get; init; }
    public AppEntry? Parent { get; set; }
    public List<AppEntry> Children { get; } = [];

    private ImageSource? _icon;
    private bool _targetResolved;

    public ImageSource? Icon
    {
        get => _icon;
        set
        {
            if (ReferenceEquals(_icon, value))
                return;
            _icon = value;
            OnPropertyChanged();
        }
    }

    public bool IsFolder => Kind == EntryKind.Folder;

    public event PropertyChangedEventHandler? PropertyChanged;

    public void EnsureTarget()
    {
        if (_targetResolved || string.IsNullOrEmpty(LinkPath))
            return;
        _targetResolved = true;
        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null)
                return;
            dynamic shell = Activator.CreateInstance(type)!;
            dynamic shortcut = shell.CreateShortcut(LinkPath);
            TargetPath = (string?)shortcut.TargetPath;
            Arguments = (string?)shortcut.Arguments;
            WorkDir = (string?)shortcut.WorkingDirectory;
        }
        catch (Exception ex)
        {
            Log.Error(ex);
            TargetPath = "";
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
