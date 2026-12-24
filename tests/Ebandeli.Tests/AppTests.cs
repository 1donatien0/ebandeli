namespace Ebandeli.Tests;

public class AppTests
{
    // L'application ne peut être créée qu'une fois par processus de test : ce test est le seul à le faire.
    [Fact]
    public void L_application_charge_le_theme() => Sta.Run(() =>
    {
        var app = new App();
        app.InitializeComponent();

        var theme = Assert.Single(app.Resources.MergedDictionaries);
        Assert.EndsWith("Themes/EbandeliTheme.xaml", theme.Source.OriginalString);
        Assert.NotNull(app.TryFindResource("AccentBrush"));
    });
}
