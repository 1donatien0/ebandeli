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
    private const string DefaultGhost = "Rechercher des programmes et des fichiers";

    private readonly SolidColorBrush _ghostBrush = new(Color.FromRgb(0x8A, 0xA0, 0xB0));
    private readonly SolidColorBrush _noteBrush = new(Color.FromRgb(0xF0, 0xC0, 0x90));
    private readonly ILauncherHost _host;
    private readonly Size _design;
    private readonly DispatcherTimer _noteTimer;
    private Mode _mode = Mode.Home;
    private Column _column = Column.Programs;
    private AppEntry? _folder;
    private bool _resetting;
    private List<AppEntry> _files = [];
    private bool _filesReady;
    private CancellationTokenSource? _filesCts;
    private int _openGen;
    private int _menuGuard;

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
            if (string.IsNullOrEmpty(SearchBox.Text))
                ShowGhost(DefaultGhost, _ghostBrush);
        };

        ProgramList.AddHandler(Button.ClickEvent, new RoutedEventHandler(Pin_Click));
        var name = UserIdentity.DisplayName();
        UserNameText.Text = name;
        AvatarBrush.ImageSource = PlaceholderIcons.Avatar(UserIdentity.Initials(name));
        BuildPlaces();
        Rebuild();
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
    public void RefreshView() => Rebuild();

    public void OpenMenu()
    {
        var generation = ++_openGen;
        DismissFlyouts();
        ResetToHome();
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
        SearchBox.Focus();
        Keyboard.Focus(SearchBox);
    }

    public void HideMenu()
    {
        _openGen++;
        _filesCts?.Cancel();
        DismissFlyouts();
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
            if (_menuGuard > 0 || !IsVisible)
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
        var bounds = Placement.MenuBounds(banda, _design, ScreenUtil.Of(this).Work, _host.Banda.Height);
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

    internal bool IsBrowsing => _mode == Mode.Browse;

    internal bool IsSearching => _mode == Mode.Search;

    internal AppEntry? CurrentFolder => _folder;

    // « Tous les programmes » : la racine du catalogue.
    internal void ShowAllPrograms()
    {
        CancelFileSearch();
        _resetting = true;
        SearchBox.Text = "";
        _resetting = false;
        ShowGhost(DefaultGhost, _ghostBrush);
        _mode = Mode.Browse;
        _folder = null;
        _column = Column.Programs;
        Rebuild();
    }

    // Remonte d'un dossier ; depuis la racine de « Tous les programmes », revient à l'accueil.
    internal void GoBack()
    {
        if (_mode != Mode.Browse)
            return;
        SearchBox.Focus();
        if (_folder == null)
            _mode = Mode.Home;
        else
            _folder = _folder.Parent;
        Rebuild();
    }

    internal void TogglePin(AppEntry app)
    {
        _host.Settings.TogglePin(app.Key);
        Rebuild();
    }

    // Un dossier s'ouvre dans la liste ; un programme ou un emplacement se lance.
    internal void Open(Row row)
    {
        if (row.App is not { } entry)
            return;
        if (entry.IsFolder)
        {
            _mode = Mode.Browse;
            _folder = entry;
            _column = Column.Programs;
            Rebuild();
            return;
        }
        if (entry.Kind == EntryKind.Command)
            Run(() => Actions.RunCommand(entry.TargetPath ?? ""), "Impossible d'ouvrir cet élément.");
        else
            Launch(entry);
    }

    private void ResetToHome()
    {
        CancelFileSearch();
        _mode = Mode.Home;
        _folder = null;
        _column = Column.Programs;
        _resetting = true;
        SearchBox.Text = "";
        _resetting = false;
        ShowGhost(DefaultGhost, _ghostBrush);
        Rebuild();
    }

    private void Rebuild()
    {
        var rows = _mode switch
        {
            Mode.Browse => BrowseRows.Build(_folder, _host.Catalog, _host.Settings),
            Mode.Search => SearchRows.Build(SearchBox.Text, _host.Catalog, _host.Settings, _files, _filesReady),
            _ => HomeRows.Build(_host.Settings, _host.Catalog)
        };
        Programs.Clear();
        foreach (var row in rows)
        {
            if (row.App is { Icon: null } entry)
                _host.Icons.Request(entry, entry.IconPath);
            Programs.Add(row);
        }
        PlaceList.SelectedIndex = -1;
        if (_mode == Mode.Search)
        {
            // Entrée lance le premier résultat.
            _column = Column.Programs;
            Select(ProgramList, RowCursor.First(Programs));
        }
        else
        {
            ProgramList.SelectedIndex = -1;
            if (Programs.Count > 0)
                ProgramList.ScrollIntoView(Programs[0]);
        }

        var browsing = _mode == Mode.Browse;
        AllLabel.Text = browsing ? "Retour" : "Tous les programmes";
        AllChevron.Text = browsing ? "\uE76B" : "\uE76C";
        PinHint.Visibility = _mode == Mode.Home && _host.Settings.Pins.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    // Un programme lancé rejoint les récents.
    // Le menu reste ouvert tant que Windows demande une autorisation.
    private void Launch(AppEntry entry)
    {
        _menuGuard++;
        try
        {
            Actions.Launch(entry);
            if (entry.Kind == EntryKind.App)
                _host.Settings.Remember(entry.Key);
            HideMenu();
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            Report("Ouverture annulée.");
        }
        catch (Exception ex)
        {
            Log.Error(ex);
            Report("Impossible d'ouvrir cet élément.");
        }
        finally
        {
            _menuGuard = Math.Max(0, _menuGuard - 1);
        }
    }

    // Un message ne se voit que si le menu est ouvert : il revient s'il s'était fermé.
    // Après une demande d'autorisation, Windows rend le clavier à une autre fenêtre : le menu le reprend.
    private void Report(string text)
    {
        if (!IsVisible)
            OpenMenu();
        Native.TakeForeground(new WindowInteropHelper(this).Handle);
        SearchBox.Focus();
        Note(text);
    }

    // Un message bref à la place de l'invite de recherche, effacé après quelques secondes.
    private void Note(string text)
    {
        if (!string.IsNullOrEmpty(SearchBox.Text))
        {
            _resetting = true;
            SearchBox.Clear();
            _resetting = false;
        }
        CancelFileSearch();
        _mode = Mode.Home;
        Rebuild();
        ShowGhost(text, _noteBrush);
        _noteTimer.Stop();
        _noteTimer.Start();
    }

    private void ShowGhost(string text, Brush brush)
    {
        Ghost.Text = text;
        Ghost.Foreground = brush;
        Ghost.Visibility = Visibility.Visible;
    }

    // Chaque frappe relance la recherche ; les fichiers arrivent ensuite, une fois trouvés.
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_resetting)
            return;
        if (string.IsNullOrWhiteSpace(SearchBox.Text))
        {
            CancelFileSearch();
            _mode = Mode.Home;
            _folder = null;
            ShowGhost(DefaultGhost, _ghostBrush);
            Rebuild();
            return;
        }

        Ghost.Visibility = Visibility.Collapsed;
        _mode = Mode.Search;
        StartFileSearch(SearchBox.Text.Trim());
        Rebuild();
    }

    private void StartFileSearch(string query)
    {
        CancelFileSearch();
        _filesCts = new CancellationTokenSource();
        var token = _filesCts.Token;
        Task.Run(() => FileSearch.Find(query, token), token).ContinueWith(task =>
        {
            if (!task.IsCompletedSuccessfully || token.IsCancellationRequested)
                return;
            Dispatcher.BeginInvoke(() =>
            {
                // Une réponse arrivée après une nouvelle frappe est ignorée.
                if (token.IsCancellationRequested || !string.Equals(SearchBox.Text.Trim(), query, StringComparison.Ordinal))
                    return;
                _files = task.Result;
                _filesReady = true;
                if (_mode == Mode.Search)
                    Rebuild();
            });
        }, TaskScheduler.Default);
    }

    private void CancelFileSearch()
    {
        _filesCts?.Cancel();
        _files = [];
        _filesReady = false;
    }

    private void List_PreviewMouseDown(object sender, MouseButtonEventArgs e) => SearchBox.Focus();

    internal bool IsPowerOpen => PowerFlyout.Visibility == Visibility.Visible;

    internal bool IsGearOpen => GearFlyout.Visibility == Visibility.Visible;

    internal void TogglePower()
    {
        var open = IsPowerOpen;
        DismissFlyouts();
        if (!open)
            BuildPowerItems();
        PowerFlyout.Visibility = open ? Visibility.Collapsed : Visibility.Visible;
    }

    internal void ToggleGear()
    {
        var open = IsGearOpen;
        DismissFlyouts();
        if (!open)
            RefreshGearLabels();
        GearFlyout.Visibility = open ? Visibility.Collapsed : Visibility.Visible;
    }

    private void DismissFlyouts()
    {
        PowerFlyout.Visibility = Visibility.Collapsed;
        GearFlyout.Visibility = Visibility.Collapsed;
    }

    // Refait à chaque ouverture : la veille prolongée peut être activée ou désactivée entre-temps.
    private void BuildPowerItems()
    {
        PowerItems.Children.Clear();
        foreach (var command in PowerMenu.Available(Actions.CanHibernate))
        {
            if (command.Tag == PowerMenu.SessionStart)
                PowerItems.Children.Add(new Border { Height = 1, Margin = new Thickness(8, 4, 8, 4), Background = new SolidColorBrush(Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF)) });
            var button = new Button { Style = (Style)FindResource("FlyoutButton"), Content = command.Label, Tag = command.Tag };
            button.Click += (_, _) => RunPower(command.Run);
            PowerItems.Children.Add(button);
        }
    }

    // Le menu se ferme avant la commande ; en cas d'échec, il se rouvre avec un message.
    private void RunPower(Action command)
    {
        HideMenu();
        try
        {
            command();
        }
        catch (Exception ex)
        {
            Log.Error(ex);
            Report("Action impossible.");
        }
    }

    private void RefreshGearLabels()
    {
        InterceptItem.Content = PowerMenu.Check("Intercepter la touche Windows", _host.Settings.InterceptWindowsKey);
        StartupItem.Content = PowerMenu.Check("Lancer avec Windows", _host.Settings.LaunchAtStartup);
    }

    private void Intercept_Click(object sender, RoutedEventArgs e)
    {
        var next = !_host.Settings.InterceptWindowsKey;
        _host.Settings.InterceptWindowsKey = next;
        _host.Hotkeys.SetEnabled(next);
        RefreshGearLabels();
    }

    // Le vrai menu Démarrer reste accessible, sans qu'Ebandeli le referme aussitôt.
    private void WindowsStart_Click(object sender, RoutedEventArgs e)
    {
        _host.Hotkeys.CancelDismiss();
        HideMenu();
        Actions.OpenWindowsStart();
    }

    private void Power_Click(object sender, RoutedEventArgs e) => TogglePower();

    private void Gear_Click(object sender, RoutedEventArgs e) => ToggleGear();

    // Le réglage n'est retenu que si le raccourci du dossier Démarrage a pu être créé ou retiré.
    private void Startup_Click(object sender, RoutedEventArgs e)
    {
        var next = !_host.Settings.LaunchAtStartup;
        try
        {
            Actions.SetStartup(next);
            _host.Settings.LaunchAtStartup = next;
            RefreshGearLabels();
        }
        catch (Exception ex)
        {
            Log.Error(ex);
            DismissFlyouts();
            Note(ex.Message);
        }
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        DismissFlyouts();
        _ = _host.RescanAsync();
    }

    private void Quit_Click(object sender, RoutedEventArgs e) => _host.Quit();

    // Un clic hors d'un menu volant le referme.
    private void Root_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source)
            return;
        if (IsPowerOpen && !Inside(source, PowerFlyout) && !Inside(source, PowerButton))
            PowerFlyout.Visibility = Visibility.Collapsed;
        if (IsGearOpen && !Inside(source, GearFlyout) && !Inside(source, GearButton))
            GearFlyout.Visibility = Visibility.Collapsed;
    }

    private static bool Inside(DependencyObject? source, DependencyObject parent)
    {
        while (source != null)
        {
            if (ReferenceEquals(source, parent))
                return true;
            source = VisualTreeHelper.GetParent(source) ?? LogicalTreeHelper.GetParent(source);
        }
        return false;
    }

    // Le menu se commande aussi au clavier : flèches, Début, Fin, Entrée, Retour arrière et Échap.
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape when IsPowerOpen || IsGearOpen:
                DismissFlyouts();
                break;
            case Key.Escape when SearchBox.Text.Length > 0:
                SearchBox.Clear();
                break;
            case Key.Escape when _mode == Mode.Browse:
            case Key.Back when _mode == Mode.Browse && SearchBox.Text.Length == 0:
                GoBack();
                break;
            case Key.Escape:
                HideMenu();
                break;
            case Key.Down or Key.Up:
                Select(ActiveList(), RowCursor.Step(Rows(ActiveList()), ActiveList().SelectedIndex, e.Key == Key.Down ? 1 : -1));
                break;
            case Key.Home:
                Select(ActiveList(), RowCursor.First(Rows(ActiveList())));
                break;
            case Key.End:
                Select(ActiveList(), RowCursor.Last(Rows(ActiveList())));
                break;
            // Les flèches horizontales changent de colonne seulement aux bords du texte tapé.
            case Key.Right when SearchBox.SelectionLength == 0 && SearchBox.CaretIndex == SearchBox.Text.Length:
                UseColumn(Column.Places);
                break;
            case Key.Left when _column == Column.Places && SearchBox.SelectionLength == 0 && SearchBox.CaretIndex == 0:
                UseColumn(Column.Programs);
                break;
            case Key.Enter:
                LaunchSelected();
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private void AllPrograms_Click(object sender, RoutedEventArgs e)
    {
        if (_mode == Mode.Browse)
            GoBack();
        else
            ShowAllPrograms();
        SearchBox.Focus();
    }

    // Le bouton d'épingle, au bout d'une ligne.
    private void Pin_Click(object sender, RoutedEventArgs e)
    {
        if (Ancestor<Button>(e.OriginalSource as DependencyObject)?.DataContext is not Row { CanPin: true, App: { } app })
            return;
        e.Handled = true;
        TogglePin(app);
    }

    private void List_PreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not ListBox list || ItemAt(list, e.GetPosition(list)) is not Row { IsEntry: true, App: { Kind: EntryKind.App } app } row)
            return;
        e.Handled = true;
        list.SelectedItem = row;
        ShowAppMenu(app);
    }

    // Le menu du clic droit sur un programme.
    private void ShowAppMenu(AppEntry app)
    {
        var menu = new ContextMenu
        {
            Style = (Style)FindResource("ebandeliMenu"),
            Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint
        };
        menu.Items.Add(Item("Ouvrir", () => Launch(app)));
        menu.Items.Add(Item(_host.Settings.IsPinned(app.Key) ? "Retirer d'Ebandeli" : "Épingler à Ebandeli", () => TogglePin(app)));
        var canReveal = Actions.CanReveal(app);
        var canAdmin = Actions.CanAdmin(app);
        if (canReveal || canAdmin)
            menu.Items.Add(new Separator { Style = (Style)FindResource("MenuRule") });
        if (canReveal)
            menu.Items.Add(Item("Ouvrir l'emplacement du fichier", () => Run(() => Actions.Reveal(app), "Emplacement introuvable.")));
        if (canAdmin)
            menu.Items.Add(Item("Exécuter en tant qu'administrateur", () => Run(() => Actions.RunAsAdmin(app), "Impossible d'ouvrir cet élément.")));

        // Tant que le menu est ouvert, la fenêtre principale ne doit pas se refermer.
        menu.Opened += (_, _) => _menuGuard++;
        menu.Closed += (_, _) => _menuGuard = Math.Max(0, _menuGuard - 1);
        menu.IsOpen = true;
    }

    private MenuItem Item(string header, Action click)
    {
        var item = new MenuItem { Header = header, Style = (Style)FindResource("ebandeliMenuItem") };
        item.Click += (_, _) => click();
        return item;
    }

    internal void Run(Action action, string failure)
    {
        _menuGuard++;
        try
        {
            action();
            HideMenu();
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            Report("Ouverture annulée.");
        }
        catch (Exception ex)
        {
            Log.Error(ex);
            Report(failure);
        }
        finally
        {
            _menuGuard = Math.Max(0, _menuGuard - 1);
        }
    }

    private void LaunchSelected()
    {
        var list = ActiveList();
        if (list.SelectedItem is Row { IsEntry: true } row)
            Open(row);
        else if (RowCursor.First(Rows(list)) is var first and >= 0)
            Open(Rows(list)[first]);
    }

    private void UseColumn(Column column)
    {
        _column = column;
        (column == Column.Places ? ProgramList : PlaceList).SelectedItem = null;
        var list = ActiveList();
        if (list.SelectedIndex < 0)
            Select(list, RowCursor.First(Rows(list)));
    }

    private ListBox ActiveList() => _column == Column.Places ? PlaceList : ProgramList;

    private IReadOnlyList<Row> Rows(ListBox list) => list == PlaceList ? Places : Programs;

    private static void Select(ListBox list, int index)
    {
        list.SelectedIndex = index;
        if (index >= 0)
            list.ScrollIntoView(list.Items[index]);
    }

    private void List_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed || sender is not ListBox list)
            return;
        if (ItemAt(list, e.GetPosition(list)) is not Row { IsEntry: true } row)
            return;
        // Une seule ligne sélectionnée à la fois, dans l'une ou l'autre colonne.
        _column = list == PlaceList ? Column.Places : Column.Programs;
        (list == PlaceList ? ProgramList : PlaceList).SelectedItem = null;
        list.SelectedItem = row;
    }

    private void List_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not ListBox list || Ancestor<Button>(e.OriginalSource as DependencyObject) != null)
            return;
        if (ItemAt(list, e.GetPosition(list)) is not Row { IsEntry: true } row)
            return;
        e.Handled = true;
        Open(row);
    }

    private void ClipHost_SizeChanged(object sender, SizeChangedEventArgs e) =>
        ClipHost.Clip = new RectangleGeometry(new Rect(0, 0, e.NewSize.Width, e.NewSize.Height), 15, 15);

    // Entre deux lignes, ou sur une marge, le pointeur ne touche aucun élément : aucune ligne.
    internal static Row? ItemAt(ListBox list, Point position)
    {
        if (list.InputHitTest(position) is not DependencyObject hit)
            return null;
        var container = ItemsControl.ContainerFromElement(list, hit) as ListBoxItem;
        return container?.DataContext as Row;
    }

    private static T? Ancestor<T>(DependencyObject? source) where T : DependencyObject
    {
        while (source != null && source is not T)
            source = VisualTreeHelper.GetParent(source) ?? LogicalTreeHelper.GetParent(source);
        return source as T;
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

    private enum Mode { Home, Browse, Search }

    private enum Column { Programs, Places }
}
