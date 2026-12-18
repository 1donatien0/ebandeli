namespace Ebandeli.Models;

public sealed class Row
{
    public bool IsHeader { get; init; }
    public bool IsSeparator { get; init; }
    public bool IsEntry => !IsHeader && !IsSeparator;
    public string Label { get; init; } = "";
    public string? Subtitle { get; init; }
    public bool HasSubtitle => !string.IsNullOrEmpty(Subtitle);
    public AppEntry? App { get; init; }
    public bool CanPin { get; init; }
    public bool IsPinned { get; init; }
    public string PinGlyph { get; init; } = "\uE718";
    public string PinTip { get; init; } = "Épingler à ebandeli";

    public static Row Header(string label) => new() { IsHeader = true, Label = label };

    public static Row Separator() => new() { IsSeparator = true };

    public static Row For(AppEntry app, bool canPin, bool pinned, string? subtitle = null) => new()
    {
        Label = app.Name,
        Subtitle = subtitle ?? app.Subtitle,
        App = app,
        CanPin = canPin,
        IsPinned = pinned,
        PinGlyph = pinned ? "\uE841" : "\uE718",
        PinTip = pinned ? "Retirer d'ebandeli" : "Épingler à ebandeli"
    };
}
