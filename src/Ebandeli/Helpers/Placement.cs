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
}
