namespace Ebandeli.Models;

internal sealed class SettingsModel
{
    public int Version { get; set; } = 1;
    public bool InterceptWindowsKey { get; set; } = true;
    public bool WindowsKeyAsked { get; set; }
    public bool LaunchAtStartup { get; set; }
    public double? BandaLeft { get; set; }
    public double? BandaTop { get; set; }
    public List<string> Pins { get; set; } = [];
    public List<RecentItem> Recent { get; set; } = [];
}
