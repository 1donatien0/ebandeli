using System.Windows;

namespace Ebandeli.Helpers;

// Distingue un clic d'un glisser, et calcule la nouvelle position d'une fenêtre que l'on déplace.
internal sealed class DragTracker
{
    // En dessous de cette distance (somme des écarts), le geste reste un clic.
    public const double Threshold = 4;

    private Point _start;
    private Point _origin;

    public bool IsActive { get; private set; }

    public bool IsDragging { get; private set; }

    // screen : le pointeur en pixels d'écran ; left, top : la fenêtre en unités WPF.
    public void Begin(Point screen, double left, double top)
    {
        _start = screen;
        _origin = new Point(left, top);
        IsActive = true;
        IsDragging = false;
    }

    // Renvoie la nouvelle position de la fenêtre, ou null tant que le geste reste un clic.
    // scale : le facteur d'agrandissement de l'écran (1,5 pour 150 %).
    public Point? Move(Point screen, double scale)
    {
        if (!IsActive)
            return null;
        if (scale <= 0 || !double.IsFinite(scale))
            scale = 1;
        var dx = (screen.X - _start.X) / scale;
        var dy = (screen.Y - _start.Y) / scale;
        if (!IsDragging && Math.Abs(dx) + Math.Abs(dy) < Threshold)
            return null;
        IsDragging = true;
        return new Point(_origin.X + dx, _origin.Y + dy);
    }

    // Termine le geste et indique s'il s'agissait d'un glisser.
    public bool End()
    {
        var dragged = IsActive && IsDragging;
        IsActive = false;
        IsDragging = false;
        return dragged;
    }
}
