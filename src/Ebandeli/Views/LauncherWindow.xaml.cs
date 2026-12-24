using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Ebandeli.Views;

// Le menu principal : il s'ouvre au-dessus de la pastille et se referme dès qu'on clique ailleurs.
public partial class LauncherWindow : Window
{
    private readonly ILauncherHost _host;
    private readonly Size _design;
    private readonly DispatcherTimer _noteTimer;
    private int _openGen;

    internal LauncherWindow(ILauncherHost host)
    {
        _host = host;
        InitializeComponent();
        // Les listes sont reliées ici plutôt que par une liaison XAML, résolue seulement au premier affichage.
        ProgramList.ItemsSource = Programs;
        PlaceList.ItemsSource = Places;
        _design = new Size(Width, Height);
        _noteTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.4) };
        _noteTimer.Tick += (_, _) =>
        {
            _noteTimer.Stop();
            NoteText.Text = "";
        };

        var name = UserIdentity.DisplayName();
        UserNameText.Text = name;
        AvatarBrush.ImageSource = PlaceholderIcons.Avatar(UserIdentity.Initials(name));
        BuildPlaces();
        RebuildHome();
        _ = LoadPhotoAsync();
    }

    public ObservableCollection<Row> Programs { get; } = [];
    public ObservableCollection<Row> Places { get; } = [];

    // La fenêtre ne se ferme que lorsque l'application s'arrête ; sinon elle se cache.
    public bool AllowClose { get; set; }

    public void Toggle()
    {
        if (IsVisible && Opacity > 0.35)
            HideMenu();
        else
            OpenMenu();
    }

    // Recharge la colonne de gauche, par exemple quand le catalogue s'est enrichi.
    public void RefreshView() => RebuildHome();

    public void OpenMenu()
    {
        var generation = ++_openGen;
        RebuildHome();
        Height = _design.Height;
        BeginAnimation(OpacityProperty, null);
        Opacity = 0;
        Show();
        Place();
        _host.Banda.SetOpen(true);
        _host.Banda.Raise();

        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(170))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        fade.Completed += (_, _) =>
        {
            if (generation != _openGen || !IsVisible)
                return;
            BeginAnimation(OpacityProperty, null);
            Opacity = 1;
        };
        BeginAnimation(OpacityProperty, fade);

        var slide = new TranslateTransform(0, 16);
        Card.RenderTransform = slide;
        slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(16, 0, TimeSpan.FromMilliseconds(230))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });

        Activate();
    }

    public void HideMenu()
    {
        _openGen++;
        BeginAnimation(OpacityProperty, null);
        Opacity = 0;
        if (IsVisible)
            Hide();
        _host.Banda.SetOpen(false);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        Native.AddExStyle(new WindowInteropHelper(this).Handle, Native.WsExToolWindow);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!AllowClose)
        {
            e.Cancel = true;
            HideMenu();
        }
        base.OnClosing(e);
    }

    // Un clic ailleurs referme le menu, sauf sur la pastille, qui s'en charge elle-même.
    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        Dispatcher.BeginInvoke(() =>
        {
            if (!IsVisible)
                return;
            var foreground = Native.GetForegroundWindow();
            var self = new WindowInteropHelper(this).Handle;
            var banda = new WindowInteropHelper(_host.Banda).Handle;
            if (foreground == self || foreground == banda)
                return;
            HideMenu();
        }, DispatcherPriority.ApplicationIdle);
    }

    private void Place()
    {
        var banda = new Point(_host.Banda.Left, _host.Banda.Top);
        var bounds = Placement.MenuBounds(banda, _design, ScreenUtil.Of(this).Work);
        Height = bounds.Height;
        Left = bounds.Left;
        Top = bounds.Top;
    }

    // Un séparateur précède les emplacements de Windows (Ordinateur, Réseau…), après les dossiers personnels.
    private void BuildPlaces()
    {
        Places.Clear();
        foreach (var place in _host.Catalog.Places)
        {
            if (place.Key == "place:pc")
                Places.Add(Row.Separator());
            Places.Add(Row.For(place, false, false));
            _host.Icons.Request(place, place.IconPath);
        }
    }

    private void RebuildHome()
    {
        Programs.Clear();
        foreach (var row in HomeRows.Build(_host.Settings, _host.Catalog))
            Programs.Add(row);
        ProgramList.SelectedIndex = -1;
        PlaceList.SelectedIndex = -1;
        if (Programs.Count > 0)
            ProgramList.ScrollIntoView(Programs[0]);
    }

    // Un programme lancé rejoint les récents.
    private void Launch(AppEntry entry)
    {
        try
        {
            Actions.Launch(entry);
            if (entry.Kind == EntryKind.App)
                _host.Settings.Remember(entry.Key);
            HideMenu();
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            Note("Ouverture annulée.");
        }
        catch (Exception ex)
        {
            Log.Error(ex);
            Note("Impossible d'ouvrir cet élément.");
        }
    }

    // Un message bref dans la barre du bas, effacé après quelques secondes.
    private void Note(string text)
    {
        NoteText.Text = text;
        _noteTimer.Stop();
        _noteTimer.Start();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            HideMenu();
            e.Handled = true;
        }
    }

    private void List_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed || sender is not ListBox list)
            return;
        if (ItemAt(list, e.GetPosition(list)) is not Row { IsEntry: true } row)
            return;
        // Une seule ligne sélectionnée à la fois, dans l'une ou l'autre colonne.
        (list == PlaceList ? ProgramList : PlaceList).SelectedItem = null;
        list.SelectedItem = row;
    }

    private void List_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not ListBox list || ItemAt(list, e.GetPosition(list)) is not Row { IsEntry: true, App: { } entry })
            return;
        e.Handled = true;
        Launch(entry);
    }

    private void ClipHost_SizeChanged(object sender, SizeChangedEventArgs e) =>
        ClipHost.Clip = new RectangleGeometry(new Rect(0, 0, e.NewSize.Width, e.NewSize.Height), 15, 15);

    private static Row? ItemAt(ListBox list, Point position)
    {
        var hit = list.InputHitTest(position) as DependencyObject;
        var container = ItemsControl.ContainerFromElement(list, hit) as ListBoxItem;
        return container?.DataContext as Row;
    }

    private async Task LoadPhotoAsync()
    {
        try
        {
            var bytes = await Task.Run(() => UserIdentity.ReadPhotoBytes()).ConfigureAwait(true);
            if (bytes != null && UserIdentity.Decode(bytes) is { } image)
                AvatarBrush.ImageSource = image;
        }
        catch (Exception ex)
        {
            Log.Error(ex);
        }
    }
}
