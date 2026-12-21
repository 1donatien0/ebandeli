using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ebandeli.Services;

namespace Ebandeli.Tests;

public class PlaceholderIconsTests
{
    [Theory]
    [InlineData("Word", 'W')]
    [InlineData("7-Zip", '7')]
    [InlineData("  éditeur", 'É')]
    [InlineData("(x86) Outils", 'X')]
    [InlineData("---", '•')]
    [InlineData("", '•')]
    public void Letter_prend_le_premier_caractere_significatif(string name, char expected) =>
        Assert.Equal(expected, PlaceholderIcons.Letter(name));

    [Fact]
    public void Une_tuile_est_dessinee_avec_le_fond_et_les_coins_arrondis() => Sta.Run(() =>
    {
        var tile = (BitmapSource)new PlaceholderIcons().Monogram("Word");

        Assert.Equal(PlaceholderIcons.TileSize, tile.PixelWidth);
        Assert.True(tile.IsFrozen);
        Assert.Equal(0, Pixel(tile, 0, 0).A);
        Assert.Equal(Color.FromRgb(0x1B, 0x33, 0x44), Pixel(tile, 8, 32));
    });

    [Fact]
    public void Les_noms_de_meme_initiale_partagent_la_meme_tuile() => Sta.Run(() =>
    {
        var icons = new PlaceholderIcons();

        Assert.Same(icons.Monogram("Word"), icons.Monogram("wordpad"));
        Assert.NotSame(icons.Monogram("Word"), icons.Monogram("Excel"));
    });

    [Fact]
    public void L_engrenage_est_dessine_une_seule_fois() => Sta.Run(() =>
    {
        var icons = new PlaceholderIcons();
        var gear = (BitmapSource)icons.Gear();

        Assert.Same(gear, icons.Gear());
        Assert.Equal(Color.FromRgb(0x1B, 0x33, 0x44), Pixel(gear, 8, 32));
    });

    [Theory]
    [InlineData("DB")]
    [InlineData("D")]
    public void L_avatar_est_un_disque(string initials) => Sta.Run(() =>
    {
        var avatar = (BitmapSource)PlaceholderIcons.Avatar(initials);

        Assert.Equal(PlaceholderIcons.AvatarSize, avatar.PixelWidth);
        Assert.True(avatar.IsFrozen);
        Assert.Equal(0, Pixel(avatar, 0, 0).A);
        Assert.Equal(255, Pixel(avatar, 64, 10).A);
    });

    private static Color Pixel(BitmapSource image, int x, int y)
    {
        var bgra = new byte[4];
        image.CopyPixels(new Int32Rect(x, y, 1, 1), bgra, 4, 0);
        return Color.FromArgb(bgra[3], bgra[2], bgra[1], bgra[0]);
    }
}
