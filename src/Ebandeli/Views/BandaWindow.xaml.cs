using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Ebandeli.Views;

// La pastille Banda : toujours au premier plan, elle ne prend jamais le clavier.
public partial class BandaWindow : Window
{
    public const double OpenHalo = 0.95;
    public const double HoverScale = 1.06;
    public const double OpenScale = 0.94;

    private readonly double? _savedLeft;
    private readonly double? _savedTop;
    private readonly DragTracker _drag = new();
    private bool _open;

    public BandaWindow(double? savedLeft = null, double? savedTop = null)
    {
        _savedLeft = savedLeft;
        _savedTop = savedTop;
        InitializeComponent();
    }

    // Un clic gauche sur la pastille.
    public event Action? Clicked;

    // La pastille a été déplacée puis lâchée : sa nouvelle position, à enregistrer.
    public event Action<double, double>? Moved;

    // « Quitter Ebandeli » dans le menu du clic droit.
    public event Action? QuitRequested;

    // La fenêtre ne se ferme que lorsque l'application s'arrête.
    public bool AllowClose { get; set; }

    public bool IsOpen => _open;

    public void SetOpen(bool open)
    {
        _open = open;
        Halo.Opacity = open ? OpenHalo : 0;
        AnimateScale(open ? OpenScale : 1);
    }

    public void Raise() => Native.RaiseTopmost(new WindowInteropHelper(this).Handle);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        Native.AddExStyle(hwnd, Native.WsExToolWindow | Native.WsExNoActivate);
        HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
        var position = Placement.BandaPosition(_savedLeft, _savedTop, ScreenUtil.Of(this).Work, Height);
        Left = position.X;
        Top = position.Y;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!AllowClose)
            e.Cancel = true;
        base.OnClosing(e);
    }

    // Un clic sur la pastille ne doit pas retirer le clavier à la fenêtre active.
    private static IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Native.WmMouseActivate)
        {
            handled = true;
            return new IntPtr(Native.MaNoActivate);
        }
        return IntPtr.Zero;
    }

    private void Root_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _drag.Begin(PointToScreen(e.GetPosition(this)), Left, Top);
        // La souris est capturée par le dessin : capturée par la fenêtre, elle n'atteindrait plus ses gestionnaires.
        Root.CaptureMouse();
        e.Handled = true;
    }

    private void Root_MouseMove(object sender, MouseEventArgs e)
    {
        if (_drag.Move(PointToScreen(e.GetPosition(this)), VisualTreeHelper.GetDpi(this).DpiScaleX) is not { } position)
            return;
        Left = position.X;
        Top = position.Y;
    }

    private void Root_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_drag.IsActive)
            return;
        Root.ReleaseMouseCapture();
        if (_drag.End())
            Moved?.Invoke(Left, Top);
        else
            Clicked?.Invoke();
    }

    private void Quit_Click(object sender, RoutedEventArgs e) => QuitRequested?.Invoke();

    private void Root_MouseEnter(object sender, MouseEventArgs e)
    {
        if (!_open)
            AnimateScale(HoverScale);
    }

    private void Root_MouseLeave(object sender, MouseEventArgs e)
    {
        if (!_open && !_drag.IsActive)
            AnimateScale(1);
    }

    private void AnimateScale(double to)
    {
        var animation = new DoubleAnimation(to, TimeSpan.FromMilliseconds(140))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        BandaScale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        BandaScale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }
}
