using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ebandeli.Tests;

public class ThemeTests
{
    [Theory]
    [InlineData("AccentBrush", "#FFD4894A")]
    [InlineData("PaperText", "#FF1C2836")]
    [InlineData("LacquerText", "#FFF3F7FB")]
    public void Les_couleurs_d_ebandeli_sont_definies(string key, string color) => Sta.Run(() =>
    {
        var brush = Assert.IsType<SolidColorBrush>(Theme.Load()[key]);

        Assert.Equal((Color)ColorConverter.ConvertFromString(color), brush.Color);
    });

    [Theory]
    [InlineData("SearchBox", typeof(TextBox))]
    [InlineData("IconButton", typeof(Button))]
    [InlineData("PinButton", typeof(Button))]
    [InlineData("FlyoutButton", typeof(Button))]
    [InlineData("PowerButton", typeof(Button))]
    [InlineData("AllProgramsButton", typeof(Button))]
    public void Chaque_style_vise_le_bon_controle(string key, Type target) => Sta.Run(() =>
    {
        var style = Assert.IsType<Style>(Theme.Load()[key]);

        Assert.Equal(target, style.TargetType);
    });

    [Fact]
    public void Un_bouton_icone_est_rond_et_de_taille_fixe() => Sta.Run(() =>
    {
        var button = Theme.Styled<Button>(Theme.Load(), "IconButton");

        Assert.Equal(28, button.Width);
        Assert.Equal(28, button.Height);
        var border = Assert.IsType<Border>(button.Template.FindName("Bd", button));
        Assert.Equal(new CornerRadius(14), border.CornerRadius);
    });

    [Fact]
    public void Le_bouton_d_epingle_reste_cache_jusqu_au_survol() => Sta.Run(() =>
    {
        var theme = Theme.Load();
        var style = (Style)theme["PinButton"];
        var button = Theme.Styled<Button>(theme, "PinButton");

        Assert.Same(theme["IconButton"], style.BasedOn);
        Assert.Equal(0, button.Opacity);
        Assert.False(button.IsHitTestVisible);
        Assert.Equal(26, button.Width);
    });

    [Fact]
    public void La_zone_de_recherche_garde_son_texte_sans_cadre() => Sta.Run(() =>
    {
        var box = Theme.Styled<TextBox>(Theme.Load(), "SearchBox");

        Assert.IsType<ScrollViewer>(box.Template.FindName("PART_ContentHost", box));
        Assert.Equal(new Thickness(0), box.BorderThickness);
        Assert.Equal(14.5, box.FontSize);
    });

    [Theory]
    [InlineData("FlyoutButton")]
    [InlineData("PowerButton")]
    [InlineData("AllProgramsButton")]
    public void Les_boutons_de_menu_ont_un_fond_qui_reagit_au_survol(string key) => Sta.Run(() =>
    {
        var button = Theme.Styled<Button>(Theme.Load(), key);

        Assert.IsType<Border>(button.Template.FindName("Bd", button));
        Assert.Contains(button.Template.Triggers.OfType<Trigger>(), t => t.Property == UIElement.IsMouseOverProperty);
    });
}
