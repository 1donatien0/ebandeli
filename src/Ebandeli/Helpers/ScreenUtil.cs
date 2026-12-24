using System.Windows;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace Ebandeli.Helpers;

// La zone de travail (sans la barre des tâches) et les limites de l'écran d'une fenêtre.
internal readonly record struct MonitorArea(Rect Work, Rect Bounds);

internal static class ScreenUtil
{
    // Les écrans sont mesurés en pixels ; WPF place les fenêtres en unités indépendantes de la résolution.
    public static MonitorArea Of(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        var screen = hwnd == IntPtr.Zero ? Forms.Screen.PrimaryScreen : Forms.Screen.FromHandle(hwnd);
        screen ??= Forms.Screen.PrimaryScreen ?? Forms.Screen.AllScreens[0];
        var source = PresentationSource.FromVisual(window);
        if (source?.CompositionTarget == null)
        {
            var area = SystemParameters.WorkArea;
            return new MonitorArea(area, area);
        }

        var matrix = source.CompositionTarget.TransformFromDevice;
        return new MonitorArea(ToDip(matrix, screen.WorkingArea), ToDip(matrix, screen.Bounds));
    }

    private static Rect ToDip(System.Windows.Media.Matrix matrix, System.Drawing.Rectangle rect)
    {
        var topLeft = matrix.Transform(new Point(rect.Left, rect.Top));
        var bottomRight = matrix.Transform(new Point(rect.Right, rect.Bottom));
        return new Rect(topLeft, bottomRight);
    }
}
