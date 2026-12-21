using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ebandeli.Services;

// Icônes dessinées par Ebandeli, affichées tant que la vraie icône n'est pas chargée.
// Elles sont créées et gardées en mémoire sur le fil de l'interface.
internal sealed class PlaceholderIcons
{
    public const int TileSize = 64;
    public const int AvatarSize = 128;

    private static readonly Color Ink = Color.FromRgb(0x1B, 0x33, 0x44);
    private static readonly Color Copper = Color.FromRgb(0xE4, 0xA1, 0x5C);

    private readonly Dictionary<char, ImageSource> _monograms = [];
    private ImageSource? _gear;

    // Une tuile avec l'initiale du programme, partagée par tous les noms qui commencent pareil.
    public ImageSource Monogram(string name)
    {
        var letter = Letter(name);
        if (_monograms.TryGetValue(letter, out var cached))
            return cached;
        var image = DrawTile(letter.ToString(), new FontFamily("Segoe UI"), FontWeights.SemiBold, 28);
        _monograms[letter] = image;
        return image;
    }

    // L'engrenage des paramètres de Windows.
    public ImageSource Gear() => _gear ??= DrawTile("\uE713", new FontFamily("Segoe MDL2 Assets"), FontWeights.Normal, 22);

    // Un disque cuivré avec les initiales, quand le compte n'a pas de photo.
    public static ImageSource Avatar(string initials)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            var brush = new RadialGradientBrush(Color.FromRgb(0xF0, 0xC0, 0x8A), Color.FromRgb(0x8A, 0x4E, 0x2A))
            {
                GradientOrigin = new Point(0.35, 0.3),
                Center = new Point(0.45, 0.4)
            };
            const double half = AvatarSize / 2.0;
            dc.DrawEllipse(brush, null, new Point(half, half), half - 1, half - 1);
            var text = Text(initials, new FontFamily("Segoe UI"), FontWeights.SemiBold, initials.Length > 1 ? 42 : 52, Brushes.White);
            dc.DrawText(text, new Point((AvatarSize - text.Width) / 2, (AvatarSize - text.Height) / 2 - 2));
        }
        return Bitmap(visual, AvatarSize);
    }

    // Première lettre ou premier chiffre du nom, en majuscule.
    internal static char Letter(string name)
    {
        foreach (var c in name)
        {
            if (char.IsLetterOrDigit(c))
                return char.ToUpperInvariant(c);
        }
        return '•';
    }

    private static ImageSource DrawTile(string text, FontFamily font, FontWeight weight, double fontSize)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRoundedRectangle(new SolidColorBrush(Ink), null, new Rect(2, 2, TileSize - 4, TileSize - 4), 16, 16);
            var formatted = Text(text, font, weight, fontSize, new SolidColorBrush(Copper));
            dc.DrawText(formatted, new Point((TileSize - formatted.Width) / 2, (TileSize - formatted.Height) / 2 - 1));
        }
        return Bitmap(visual, TileSize);
    }

    private static FormattedText Text(string text, FontFamily font, FontWeight weight, double size, Brush brush) =>
        new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(font, FontStyles.Normal, weight, FontStretches.Normal), size, brush, 1);

    private static ImageSource Bitmap(DrawingVisual visual, int size)
    {
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }
}
