using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Ebandeli.Helpers;
using Ebandeli.Models;

namespace Ebandeli.Tests;

public class ThemeListTests
{
    [Theory]
    [InlineData("BareList", typeof(ListBox))]
    [InlineData("PaperRow", typeof(ListBoxItem))]
    [InlineData("LacquerRow", typeof(ListBoxItem))]
    [InlineData("ebandeliMenu", typeof(ContextMenu))]
    [InlineData("ebandeliMenuItem", typeof(MenuItem))]
    [InlineData("MenuRule", typeof(Separator))]
    public void Chaque_style_vise_le_bon_controle(string key, Type target) => Sta.Run(() =>
        Assert.Equal(target, Assert.IsType<Style>(Theme.Load()[key]).TargetType));

    [Fact]
    public void Le_modele_de_ligne_et_son_convertisseur_sont_definis() => Sta.Run(() =>
    {
        var theme = Theme.Load();

        Assert.IsType<DataTemplate>(theme["EntryTemplate"]);
        Assert.IsType<BoolVisConverter>(theme["Vis"]);
    });

    [Fact]
    public void Les_listes_ont_une_barre_de_defilement_fine() => Sta.Run(() =>
    {
        var style = (Style)Theme.Load()["BareList"];

        var scrollBar = Assert.IsType<Style>(style.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]);
        Assert.Contains(scrollBar.Setters.OfType<Setter>(), s => s.Property == FrameworkElement.WidthProperty && Equals(s.Value, 10.0));
    });

    [Theory]
    [InlineData("PaperRow", "PaperText")]
    [InlineData("LacquerRow", "LacquerText")]
    public void Titres_lignes_et_separateurs_ont_chacun_leur_hauteur(string rowStyle, string textBrush) => Sta.Run(() =>
    {
        var theme = Theme.Load();
        var app = new AppEntry { Key = "app:essai", Name = "Bloc-notes", Kind = EntryKind.App };
        var list = new ListBox
        {
            Style = (Style)theme["BareList"],
            ItemContainerStyle = (Style)theme[rowStyle],
            ItemTemplate = (DataTemplate)theme["EntryTemplate"],
            ItemsSource = new[] { Row.Header("Épinglés"), Row.For(app, canPin: true, pinned: true), Row.Separator() }
        };
        list.Resources.MergedDictionaries.Add(theme);
        list.Measure(new Size(300, 400));
        list.Arrange(new Rect(0, 0, 300, 400));
        list.UpdateLayout();

        var header = Container(list, 0);
        var entry = Container(list, 1);
        var separator = Container(list, 2);

        Assert.Equal(24, header.MinHeight);
        Assert.False(header.IsHitTestVisible);
        Assert.Equal(36, entry.MinHeight);
        Assert.True(entry.IsHitTestVisible);
        Assert.Equal(12, separator.MinHeight);
        Assert.False(separator.IsHitTestVisible);
        Assert.Equal(((SolidColorBrush)theme[textBrush]).Color, ((SolidColorBrush)entry.Foreground).Color);
    });

    [Fact]
    public void Le_menu_du_clic_droit_est_sombre_et_arrondi() => Sta.Run(() =>
    {
        var theme = Theme.Load();
        var menu = new ContextMenu { Style = (Style)theme["ebandeliMenu"] };
        menu.ApplyTemplate();

        Assert.Equal((Color)ColorConverter.ConvertFromString("#F2142433"), ((SolidColorBrush)menu.Background).Color);
        var border = Assert.IsType<Border>(VisualTreeHelper.GetChild(menu, 0));
        Assert.Equal(new CornerRadius(10), border.CornerRadius);
    });

    [Fact]
    public void Un_choix_indisponible_du_menu_est_estompe() => Sta.Run(() =>
    {
        var style = (Style)Theme.Load()["ebandeliMenuItem"];
        var template = (ControlTemplate)style.Setters.OfType<Setter>().Single(s => s.Property == Control.TemplateProperty).Value;

        var disabled = template.Triggers.OfType<Trigger>().Single(t => t.Property == UIElement.IsEnabledProperty);
        Assert.Equal(false, disabled.Value);
        Assert.Contains(disabled.Setters.OfType<Setter>(), s => s.Property == UIElement.OpacityProperty && Equals(s.Value, 0.4));
    });

    private static ListBoxItem Container(ListBox list, int index) =>
        Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(index));
}
