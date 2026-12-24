using System.Windows;

namespace Ebandeli.Helpers;

// Les calculs de position des fenêtres, séparés des fenêtres pour être testés sans écran.
internal static class Placement
{
    // Marges de la pastille par rapport au coin bas gauche de la zone de travail.
    public const double BandaMarginLeft = 12;
    public const double BandaMarginBottom = 8;

    // Une position enregistrée hors de ces bornes vient d'un écran débranché ou d'un fichier abîmé.
    private const double MinCoordinate = -400;
    private const double MaxLeft = 12000;
    private const double MaxTop = 8000;

    // La pastille reprend sa position enregistrée si elle est vraisemblable ;
    // sinon elle se place en bas à gauche de la zone de travail, au-dessus de la barre des tâches.
    public static Point BandaPosition(double? savedLeft, double? savedTop, Rect work, double size)
    {
        if (IsPlausible(savedLeft, savedTop))
            return new Point(savedLeft!.Value, savedTop!.Value);
        return new Point(work.Left + BandaMarginLeft, work.Bottom - size - BandaMarginBottom);
    }

    public static bool IsPlausible(double? left, double? top) =>
        left is double x && top is double y
        && double.IsFinite(x) && double.IsFinite(y)
        && x > MinCoordinate && y > MinCoordinate && x < MaxLeft && y < MaxTop;

    // Écart minimal entre le menu et les bords de la zone de travail.
    public const double MenuMargin = 4;
    public const double MenuMinHeight = 480;

    // Le menu s'ouvre au-dessus de la pastille, sans sortir de la zone de travail.
    // Sur un petit écran, il raccourcit, sans descendre sous 480 unités.
    public static Rect MenuBounds(Point banda, Size design, Rect work)
    {
        var height = design.Height;
        var available = work.Height - 24;
        if (available < height)
            height = Math.Max(MenuMinHeight, available);

        var left = banda.X - 10;
        var top = banda.Y - height + 24;
        if (left < work.Left + MenuMargin)
            left = work.Left + MenuMargin;
        if (left + design.Width > work.Right - MenuMargin)
            left = work.Right - design.Width - MenuMargin;
        if (top < work.Top + MenuMargin)
            top = work.Top + MenuMargin;
        if (top + height > work.Bottom - MenuMargin)
            top = Math.Max(work.Top + MenuMargin, work.Bottom - height - MenuMargin);
        return new Rect(left, top, design.Width, height);
    }
}
