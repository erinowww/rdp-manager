using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using RdpManager.Models;
using RdpManager.Services;

namespace RdpManager.Views;

public partial class MainWindow : Window
{
    private readonly ConnectionStore _store = new();
    private readonly List<RdpConnection> _all;
    private readonly ObservableCollection<RdpConnection> _visible = new();
    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(6) };

    public MainWindow()
    {
        InitializeComponent();
        _all = _store.Load();
        ConnectionList.ItemsSource = _visible;
        ApplyViewMode(AppSettings.Current.TileView);
        _toastTimer.Tick += (_, _) => { _toastTimer.Stop(); Toast.IsVisible = false; };
        BuildNativeMenu();
        VersionText.Text = $"RDP Manager {App.Version}";
        NavList.SelectedIndex = 0;
        Refresh();
        Logger.Info($"{_all.Count} kayıtlı bağlantı yüklendi.");

        OpenList.ItemsSource = _open;
        _groups = GroupStore.Load(_all);
        _hiddenGroups = GroupStore.LoadHidden();
        GroupList.ItemsSource = _groupItems;
        GroupList.AddHandler(DragDrop.DragOverEvent, GroupList_DragOver);
        GroupList.AddHandler(DragDrop.DropEvent, GroupList_Drop);
        RefreshGroups();
        FloatTabs.ItemsSource = _open;
        _floatHideTimer.Tick += (_, _) => { _floatHideTimer.Stop(); HideFloatBar(); };
        Activated += async (_, _) => await PushLocalClipboardAsync();
        AddHandler(PointerPressedEvent, TitleBar_PointerPressed, RoutingStrategies.Bubble);
        MacText.Changed += OnLanguageChanged;
        Closed += (_, _) => MacText.Changed -= OnLanguageChanged;
        KeyDown += Window_KeyDown;
    }

    private void OnLanguageChanged()
    {
        foreach (var c in _all) c.RefreshTexts();
        BuildNativeMenu();
        Refresh();
    }

    // ----- List -----

    private string Section => GroupList.SelectedItem is GroupItem g ? "group"
        : (NavList.SelectedItem as ListBoxItem)?.Tag as string ?? "all";

    private string? SelectedGroup => (GroupList.SelectedItem as GroupItem)?.Name;

    // ----- Groups -----

    private List<string> _groups = new();
    private HashSet<string> _hiddenGroups = new(StringComparer.CurrentCultureIgnoreCase);
    private readonly ObservableCollection<GroupItem> _groupItems = new();
    private bool _refreshingGroups;

    private void RefreshGroups()
    {
        if (_refreshingGroups) return;
        _refreshingGroups = true;
        var selected = SelectedGroup;
        // Update in place: rebuilding the list while its selection is changing breaks the ListBox.
        var fresh = _groups.Select(name => new GroupItem(name, _all.Count(c => c.InGroup(name)), _hiddenGroups.Contains(name))).ToList();
        for (int i = 0; i < fresh.Count; i++)
        {
            if (i >= _groupItems.Count) _groupItems.Add(fresh[i]);
            else if (_groupItems[i] != fresh[i]) _groupItems[i] = fresh[i];
        }
        while (_groupItems.Count > fresh.Count) _groupItems.RemoveAt(_groupItems.Count - 1);
        var want = selected is null ? null : _groupItems.FirstOrDefault(g => g.Name == selected);
        if (!Equals(GroupList.SelectedItem, want)) GroupList.SelectedItem = want;
        GroupsHint.IsVisible = _groups.Count == 0;
        _refreshingGroups = false;
    }

    private void GroupList_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_refreshingGroups || _suppressNav || GroupList.SelectedItem is null) return;
        _suppressNav = true;
        NavList.SelectedItem = null;
        _suppressNav = false;
        if (SessionHost.IsVisible) ShowHome(); else Refresh();
    }

    private async void NewGroup_Click(object? sender, RoutedEventArgs e) => await NewGroupAsync(null);

    private async Task<string?> NewGroupAsync(RdpConnection? addThis)
    {
        var name = GroupStore.Clean(await Dialogs.InputAsync(this, MacText.T("Mac.NewGroup"), MacText.T("Mac.GroupNameLabel"), "", MacText.T("Common.Save")));
        if (name.Length == 0) return null;
        if (!_groups.Contains(name, StringComparer.CurrentCultureIgnoreCase)) _groups.Add(name);
        else name = _groups.First(g => string.Equals(g, name, StringComparison.CurrentCultureIgnoreCase));
        GroupStore.Save(_groups);
        if (addThis is not null) GroupStore.AddTo(addThis, name);
        Logger.Info($"Grup oluşturuldu: {name}");
        Persist();
        return name;
    }

    private void Group_ContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (sender is not Control { DataContext: GroupItem g } row) return;
        e.Handled = true;
        var menu = new ContextMenu();
        menu.Items.Add(Item(MacText.T(g.Hidden ? "Mac.GroupShowInAll" : "Mac.GroupHideFromAll"), () => ToggleHidden(g.Name)));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item(MacText.T("Mac.GroupRename"), async () => await RenameGroupAsync(g.Name)));
        menu.Items.Add(Item(MacText.T("Mac.GroupDelete"), async () => await DeleteGroupAsync(g.Name)));
        menu.Open(row);
    }

    private void ToggleHidden(string name)
    {
        var hide = !_hiddenGroups.Contains(name);
        if (hide) _hiddenGroups.Add(name); else _hiddenGroups.Remove(name);
        GroupStore.Save(_groups, _hiddenGroups);
        Logger.Info($"Grup {(hide ? "Tüm bağlantılar'da gizlendi" : "Tüm bağlantılar'da gösteriliyor")}: {name}");
        Refresh();
        ShowToast(MacText.T(hide ? "Mac.GroupHidden" : "Mac.GroupShown", name));
    }

    private async Task RenameGroupAsync(string old)
    {
        var name = GroupStore.Clean(await Dialogs.InputAsync(this, MacText.T("Mac.GroupRename"), MacText.T("Mac.GroupNameLabel"), old, MacText.T("Common.Save")));
        if (name.Length == 0 || name == old) return;
        if (_groups.Any(g => g != old && string.Equals(g, name, StringComparison.CurrentCultureIgnoreCase))) return;
        _groups[_groups.IndexOf(old)] = name;
        foreach (var c in _all.Where(c => c.InGroup(old))) { GroupStore.RemoveFrom(c, old); GroupStore.AddTo(c, name); }
        if (_hiddenGroups.Remove(old)) _hiddenGroups.Add(name);
        GroupStore.Save(_groups, _hiddenGroups);
        Persist();
        GroupList.SelectedItem = _groupItems.FirstOrDefault(i => i.Name == name);
    }

    private async Task DeleteGroupAsync(string name)
    {
        if (!await Dialogs.ConfirmAsync(this, MacText.T("Mac.GroupDelete"), MacText.T("Mac.GroupDeleteConfirm", name))) return;
        _groups.Remove(name);
        foreach (var c in _all) GroupStore.RemoveFrom(c, name);
        _hiddenGroups.Remove(name);
        GroupStore.Save(_groups, _hiddenGroups);
        if (SelectedGroup == name) { GroupList.SelectedItem = null; NavList.SelectedIndex = 0; }
        Persist();
        Logger.Info($"Grup silindi: {name}");
    }

    // "Groups" submenu of a connection: tick to add or remove, or make a new group with it.
    private MenuItem GroupsMenu(RdpConnection c)
    {
        var root = new MenuItem { Header = MacText.T("Mac.Groups") };
        foreach (var name in _groups)
        {
            var group = name;
            var item = new MenuItem { Header = group, Icon = c.InGroup(group) ? new TextBlock { Text = "✓" } : null };
            item.Click += (_, _) =>
            {
                if (c.InGroup(group)) GroupStore.RemoveFrom(c, group); else GroupStore.AddTo(c, group);
                Persist();
            };
            root.Items.Add(item);
        }
        if (_groups.Count > 0) root.Items.Add(new Separator());
        root.Items.Add(Item(MacText.T("Mac.NewGroupWith"), async () => await NewGroupAsync(c)));
        return root;
    }

    // Dragging a connection onto a group adds it there.
    private const string DragFormat = "application/x-rdpmanager-connection";
    private Avalonia.Point? _dragStart;
    private RdpConnection? _dragItem;

    private void Tile_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Control { DataContext: RdpConnection c } && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _dragStart = e.GetPosition(this);
            _dragItem = c;
        }
    }

    private async void Tile_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (_dragStart is not { } start || _dragItem is not { } c || _groups.Count == 0) return;
        var p = e.GetPosition(this);
        if (Math.Abs(p.X - start.X) + Math.Abs(p.Y - start.Y) < 8) return;
        _dragStart = null;
        _dragItem = null;
#pragma warning disable CS0618 // DataObject is the drag API that works on every platform in 11.x
        var data = new DataObject();
        data.Set(DragFormat, c.Id.ToString());
        await DragDrop.DoDragDrop(e, data, DragDropEffects.Copy);
#pragma warning restore CS0618
    }

    private void Tile_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _dragStart = null;
        _dragItem = null;
    }

#pragma warning disable CS0618
    private void GroupList_DragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.Data.Contains(DragFormat) && GroupAt(e) is not null ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private void GroupList_Drop(object? sender, DragEventArgs e)
    {
        if (e.Data.Get(DragFormat) is not string id || GroupAt(e) is not { } group) return;
        if (_all.FirstOrDefault(c => c.Id.ToString() == id) is not { } c) return;
        GroupStore.AddTo(c, group.Name);
        Persist();
        ShowToast(MacText.T("Mac.AddedToGroup", c.Name, group.Name));
    }
#pragma warning restore CS0618

    private GroupItem? GroupAt(DragEventArgs e) =>
        (e.Source as Avalonia.Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext as GroupItem;

    private void NavList_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_suppressNav || ConnectionList is null) return;
        if (NavList.SelectedItem is not null && GroupList.SelectedItem is not null)
        {
            _refreshingGroups = true;
            GroupList.SelectedItem = null;
            _refreshingGroups = false;
        }
        if (NavList.SelectedItem is not null && SessionHost.IsVisible) ShowHome();
        else Refresh();
    }

    private void Refresh()
    {
        var q = (SearchBox.Text ?? "").Trim();
        var section = Section;
        var selected = Selected;
        _visible.Clear();
        IEnumerable<RdpConnection> items = _all.Where(c => q.Length == 0
            || c.Name.Contains(q, StringComparison.CurrentCultureIgnoreCase)
            || c.Host.Contains(q, StringComparison.CurrentCultureIgnoreCase));
        var group = SelectedGroup;
        items = section switch
        {
            "group" => items.Where(c => group is not null && c.InGroup(group)).OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase),
            "fav" => items.Where(c => c.IsFavorite).OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase),
            "recent" => items.Where(c => c.LastConnectedAt is not null).OrderByDescending(c => c.LastConnectedAt).Take(12),
            // Hidden groups stay out of "All connections" unless the user searches for them.
            _ => items.Where(c => q.Length > 0 || !GroupStore.IsHidden(c, _hiddenGroups))
                .OrderByDescending(c => c.IsFavorite)
                .ThenByDescending(c => c.LastConnectedAt ?? DateTime.MinValue)
                .ThenBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase),
        };
        foreach (var c in items)
        {
            c.DisplayUser = ProfileStore.Find(c.ProfileId)?.Name ?? c.Username;
            c.RefreshTexts();
            _visible.Add(c);
        }
        if (selected is not null && _visible.Contains(selected)) ConnectionList.SelectedItem = selected;

        SectionTitle.Text = section == "group" ? group ?? ""
            : MacText.T(section switch { "fav" => "Mac.NavFavorites", "recent" => "Mac.NavRecent", _ => "Mac.NavAll" });
        RefreshGroups();
        EmptyPanel.IsVisible = _visible.Count == 0;
        EmptyAddButton.IsVisible = _all.Count == 0;
        (EmptyTitle.Text, EmptyHint.Text) =
            _all.Count == 0 ? (MacText.T("Main.EmptyTitle"), MacText.T("Main.EmptyHint"))
            : q.Length > 0 ? (MacText.T("Mac.NoMatches"), "")
            : section == "fav" ? (MacText.T("Mac.NavFavorites"), MacText.T("Mac.EmptyFavorites"))
            : section == "group" ? (group ?? "", MacText.T("Mac.EmptyGroup"))
            : section == "all" ? (MacText.T("Mac.NavAll"), MacText.T("Mac.AllHidden"))
            : (MacText.T("Mac.NavRecent"), MacText.T("Mac.EmptyRecent"));
        EmptyHint.IsVisible = EmptyHint.Text.Length > 0;
        StatusText.Text = MacText.T("Main.Status", _all.Count, AppPaths.Root);
    }

    private async void Profiles_Click(object? sender, RoutedEventArgs e) => await OpenProfilesAsync();

    private async void Settings_Click(object? sender, RoutedEventArgs e) => await OpenSettingsAsync();

    private void Persist()
    {
        _store.Save(_all);
        Refresh();
    }

    private RdpConnection? Selected => ConnectionList.SelectedItem as RdpConnection;

    private void ApplyViewMode(bool tiles)
    {
        TileViewToggle.IsChecked = tiles;
        ListViewToggle.IsChecked = !tiles;
        ConnectionList.ItemTemplate = (IDataTemplate)Resources[tiles ? "TileTemplate" : "ListTemplate"]!;
        ConnectionList.ItemsPanel = tiles
            ? new FuncTemplate<Panel?>(() => new WrapPanel())
            : new FuncTemplate<Panel?>(() => new StackPanel());
    }

    private void SetViewMode(bool tiles)
    {
        ApplyViewMode(tiles);
        if (AppSettings.Current.TileView == tiles) return;
        AppSettings.Current.TileView = tiles;
        try { AppSettings.Current.Save(); }
        catch (Exception ex) { Logger.Warn($"Görünüm ayarı kaydedilemedi: {ex.Message}"); }
    }

    private void ListView_Click(object? sender, RoutedEventArgs e) => SetViewMode(false);

    private void TileView_Click(object? sender, RoutedEventArgs e) => SetViewMode(true);

    private void SearchBox_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (IsLoaded) Refresh();
    }

    // ----- Add / edit / delete -----

    private async void Add_Click(object? sender, RoutedEventArgs e) => await AddAsync();

    private async Task AddAsync()
    {
        var dlg = new ConnectionDialog();
        if (!await dlg.ShowDialog<bool>(this)) return;
        if (SelectedGroup is { } group) GroupStore.AddTo(dlg.Result, group); // added while a group is open
        _all.Add(dlg.Result);
        Persist();
        Logger.Info($"Bağlantı eklendi: {dlg.Result.Name} ({dlg.Result.Host}:{dlg.Result.Port})");
    }

    private async Task EditAsync(RdpConnection c)
    {
        if (!await new ConnectionDialog(c).ShowDialog<bool>(this)) return;
        Persist();
        Logger.Info($"Bağlantı güncellendi: {c.Name}");
    }

    private async Task DeleteAsync(RdpConnection c)
    {
        if (!await Dialogs.ConfirmAsync(this, MacText.T("Common.Delete"), MacText.T("Main.DeleteConfirm", c.Name)))
            return;
        CloseSession(c);
        if (c.SavePassword && !ConnectionStore.SharesSavedPassword(_all, c)) CredentialService.Delete(c.Host);
        _all.Remove(c);
        Persist();
        Logger.Info($"Bağlantı silindi: {c.Name}");
    }

    private void Favorite_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: RdpConnection c }) return;
        c.IsFavorite = !c.IsFavorite;
        Persist();
    }

    // ----- Connect -----

    private async void Connect_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: RdpConnection c }) await ConnectAsync(c);
    }

    // ----- Built-in sessions -----

    private readonly Dictionary<Guid, (RdpSession Session, SessionView View)> _sessions = new();
    private readonly ObservableCollection<RdpConnection> _open = new();
    private RdpConnection? _shown;
    private string? _clipboardSeen;
    private long? _pasteboardCount;

    private async Task ConnectAsync(RdpConnection c)
    {
        if (_sessions.ContainsKey(c.Id)) { ShowSession(c); return; }
        if (!RdpBridge.IsAvailable)
        {
            await Dialogs.InfoAsync(this, MacText.T("Common.Error"), MacText.T("Mac.EngineMissing"));
            return;
        }

        var username = ProfileStore.UsernameFor(c);
        var password = ProfileStore.PasswordFor(c);
        if (string.IsNullOrEmpty(password))
        {
            var prompt = new PasswordPrompt(c);
            if (!await prompt.ShowDialog<bool>(this)) return;
            username = prompt.Username;
            password = prompt.Password;
        }

        RdpSession session;
        try
        {
            session = new RdpSession(c);
        }
        catch (Exception ex)
        {
            Logger.Error($"Oturum oluşturulamadı: {c.Name}", ex);
            await Dialogs.InfoAsync(this, MacText.T("Common.Error"), MacText.T("Main.LaunchFailed", ex.Message));
            return;
        }

        var view = new SessionView(session) { BeforePaste = () => PushLocalClipboardAsync() };
        view.SwipeEnabled = () => WindowState == WindowState.FullScreen && _open.Count >= 2;
        view.SwipeRequested += step => SwipeStep(step, "iki parmak");
        view.ResizeSent += (w, h) => ResizeOthers(view, w, h);
        session.VerifyCertificate = AskCertificateAsync;
        session.Connected += () => { if (_shown == c) UpdateSessionBar(); };
        session.Ended += (error, message) => OnSessionEnded(c, error, message);
        session.RemoteClipboardText += OnRemoteClipboardText;
        session.RemoteClipboardFiles += OnRemoteClipboardFiles;
        _sessions[c.Id] = (session, view);
        _open.Add(c);
        SessionArea.Children.Add(view);
        ShowSession(c);
        if (c.FullScreen && WindowState != WindowState.FullScreen) SetFullScreen(true);

        // Let the view take its size first, then connect at exactly that resolution.
        await Task.Delay(50);
        var (w, h) = view.DesktopSize();
        view.ApplyScale();
        try
        {
            session.Connect(username, password, w, h, redirectClipboard: true);
            c.LastConnectedAt = DateTime.Now;
            Persist();
            await PushLocalClipboardAsync(force: true);
        }
        catch (Exception ex)
        {
            Logger.Error($"Bağlantı başlatılamadı: {c.Name}", ex);
            CloseSession(c);
            await Dialogs.InfoAsync(this, MacText.T("Common.Error"), MacText.T("Main.LaunchFailed", ex.Message));
        }
    }

    private async Task<int> AskCertificateAsync(string host, int port, string subject, string issuer, string fingerprint, bool changed)
    {
        var text = MacText.T(changed ? "Mac.CertChangedText" : "Mac.CertText", $"{host}:{port}", subject, issuer, fingerprint);
        var ok = await Dialogs.ShowAsync(this, MacText.T("Mac.CertTitle"), text, MacText.T("Mac.CertTrust"), MacText.T("Common.Cancel"));
        Logger.Info($"Sertifika {(ok ? "kabul edildi" : "reddedildi")}: {host}:{port} {fingerprint}");
        return ok ? RdpBridge.CertAccept : RdpBridge.CertReject;
    }

    private async void OnSessionEnded(RdpConnection c, uint error, string message)
    {
        var wasShown = _shown == c;
        CloseSession(c);
        if (error == 0)
        {
            ShowToast(MacText.T("Mac.SessionEnded", c.Name));
            return;
        }
        var text = RdpBridge.ErrorKey(error) is { } key ? MacText.T(key) : MacText.T("Mac.ErrOther", message);
        if (wasShown || IsActive)
            await Dialogs.InfoAsync(this, MacText.T("Mac.ConnectFailedTitle"), $"{c.Name}: {text}");
        else
            ShowToast($"{c.Name}: {text}");
    }

    private void CloseSession(RdpConnection c)
    {
        if (!_sessions.Remove(c.Id, out var entry)) return;
        SessionArea.Children.Remove(entry.View);
        _open.Remove(c);
        entry.Session.Disconnect();
        entry.Session.Dispose();
        if (_shown == c)
        {
            if (_open.Count > 0) ShowSession(_open[^1]);
            else ShowHome();
        }
        OpenPanel.IsVisible = _open.Count > 0;
    }

    // Switches to another open session, sliding it in from the side like Windows App.
    private void SwitchSession(RdpConnection target)
    {
        if (_shown is { } current && current != target && SessionHost.IsVisible
            && _sessions.TryGetValue(current.Id, out var from) && _sessions.ContainsKey(target.Id))
        {
            var direction = _open.IndexOf(target) > _open.IndexOf(current) ? 1 : -1;
            ShowSession(target, from.View, direction);
        }
        else ShowSession(target);
    }

    private int _slideId;

    // Moves the outgoing session out and the new one in, frame by frame with the screen refresh.
    private void Slide(SessionView outgoing, SessionView incoming, int direction)
    {
        var id = ++_slideId;
        foreach (var (_, v) in _sessions.Values) v.RenderTransform = null;
        var width = SessionArea.Bounds.Width;
        if (width <= 0) return;
        var outShift = new Avalonia.Media.TranslateTransform();
        var inShift = new Avalonia.Media.TranslateTransform(direction * width, 0);
        outgoing.RenderTransform = outShift;
        incoming.RenderTransform = inShift;
        outgoing.IsVisible = true;
        DateTime? started = null;
        const double duration = 280;

        void Finish()
        {
            outgoing.RenderTransform = null;
            incoming.RenderTransform = null;
            outgoing.IsVisible = _shown is not null && _sessions.TryGetValue(_shown.Id, out var e) && e.View == outgoing;
            incoming.InvalidateVisual();
        }

        void Frame(TimeSpan _)
        {
            if (id != _slideId) return; // a newer switch took over
            started ??= DateTime.UtcNow;
            var t = Math.Min(1.0, (DateTime.UtcNow - started.Value).TotalMilliseconds / duration);
            var eased = 1 - Math.Pow(1 - t, 3);
            outShift.X = -direction * width * eased;
            inShift.X = direction * width * (1 - eased);
            if (t < 1) RequestAnimationFrame(Frame);
            else Finish();
        }
        RequestAnimationFrame(Frame);
        // Safety net: never leave a session half way (e.g. if the window stops drawing).
        DispatcherTimer.RunOnce(() => { if (id == _slideId && incoming.RenderTransform is not null) { _slideId++; Finish(); } },
            TimeSpan.FromMilliseconds(duration + 400));
    }

    private void ShowSession(RdpConnection c, SessionView? slideFrom = null, int direction = 1)
    {
        if (!_sessions.TryGetValue(c.Id, out var entry)) return;
        _shown = c;
        foreach (var (s, v) in _sessions.Values) v.IsVisible = s == entry.Session;
        entry.View.InvalidateVisual();
        if (slideFrom is not null && slideFrom != entry.View) Slide(slideFrom, entry.View, direction);
        HomeView.IsVisible = false;
        SessionHost.IsVisible = true;
        OpenPanel.IsVisible = true;
        _suppressNav = true;
        NavList.SelectedItem = null;
        OpenList.SelectedItem = c;
        _suppressNav = false;
        // Clear the group too, so clicking it again goes back to it.
        _refreshingGroups = true;
        GroupList.SelectedItem = null;
        _refreshingGroups = false;
        UpdateSessionBar();
        UpdateFloatTabs();
        ApplyChrome();
        entry.View.Focus();
    }

    private void ShowHome()
    {
        _shown = null;
        SessionHost.IsVisible = false;
        ApplyChrome();
        HomeView.IsVisible = true;
        _suppressNav = true;
        OpenList.SelectedItem = null;
        if (NavList.SelectedItem is null && GroupList.SelectedItem is null) NavList.SelectedIndex = 0;
        _suppressNav = false;
        Refresh();
    }

    private bool _suppressNav;

    private void OpenList_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_suppressNav && OpenList.SelectedItem is RdpConnection c) SwitchSession(c);
    }

    private void UpdateSessionBar()
    {
        if (_shown is not { } c || !_sessions.TryGetValue(c.Id, out var entry)) return;
        SessionTitle.Text = c.Name;
        SessionStatus.Text = entry.Session.IsConnected ? c.Address : MacText.T("Mac.Connecting", c.Address);
        SessionDot.Background = entry.Session.IsConnected
            ? Avalonia.Media.Brushes.LimeGreen
            : this.TryFindResource("MutedBrush", ActualThemeVariant, out var muted) && muted is Avalonia.Media.IBrush b
                ? b : Avalonia.Media.Brushes.Gray;
    }

    private void CloseSession_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: RdpConnection c }) CloseSession(c);
        e.Handled = true;
    }

    private void Disconnect_Click(object? sender, RoutedEventArgs e)
    {
        if (_shown is { } c) CloseSession(c);
    }

    private void FullScreen_Click(object? sender, RoutedEventArgs e) => SetFullScreen(WindowState != WindowState.FullScreen);

    // Full screen: the remote desktop fills the whole screen; the bar at the top edge switches
    // sessions, ⌃⌘F brings the window back.
    private void SetFullScreen(bool on)
    {
        WindowState = on ? WindowState.FullScreen : WindowState.Normal;
        ApplyChrome();
        if (on && _shown is not null) ShowToast(MacText.T("Mac.ExitFullScreenHint"));
    }

    private bool IsSessionFullScreen => WindowState == WindowState.FullScreen && _shown is not null;

    // Sidebar and session bar follow the window state, however it changed (button, ⌃⌘F, green button, Esc).
    private void ApplyChrome()
    {
        var full = IsSessionFullScreen;
        Sidebar.IsVisible = !full;
        SessionBar.IsVisible = !full;
        RootGrid.ColumnDefinitions[0].Width = full ? new GridLength(0) : new GridLength(230);
        TopHotZone.IsVisible = full;
        if (!full) HideFloatBar(immediate: true);
    }

    protected override void OnPropertyChanged(Avalonia.AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty && Sidebar is not null) ApplyChrome();
    }

    // ----- Full-screen bar -----

    private readonly DispatcherTimer _floatHideTimer = new() { Interval = TimeSpan.FromMilliseconds(1200) };
    private bool _floatMenuOpen;
    private const double MenuBarHeight = 38; // macOS shows its menu bar over the top edge in full screen

    private Avalonia.Media.TranslateTransform FloatShift => (Avalonia.Media.TranslateTransform)FloatBar.RenderTransform!;

    private void TopHotZone_PointerEntered(object? sender, PointerEventArgs e) => ShowFloatBar();

    private void FloatBar_PointerEntered(object? sender, PointerEventArgs e) => _floatHideTimer.Stop();

    private void FloatBar_PointerExited(object? sender, PointerEventArgs e)
    {
        _floatHideTimer.Stop();
        _floatHideTimer.Start();
    }

    private void ShowFloatBar() => ShowFloatBar(fromSwitch: false);

    private void ShowFloatBar(bool fromSwitch)
    {
        if (!IsSessionFullScreen) return;
        _floatHideTimer.Stop();
        UpdateFloatTabs();
        // From the top edge, macOS shows its menu bar above ours; after a swipe it does not.
        FloatBar.Margin = new Avalonia.Thickness(0, fromSwitch ? 8 : MenuBarHeight, 0, 0);
        FloatBar.IsVisible = true;
        FloatBar.Opacity = 1;
        FloatShift.Y = 0;
        _floatHideTimer.Start(); // hides again unless the pointer goes onto the bar
    }

    private void HideFloatBar(bool immediate = false)
    {
        if (_floatMenuOpen && !immediate) return;
        _floatHideTimer.Stop();
        FloatBar.Opacity = 0;
        FloatShift.Y = -80 - MenuBarHeight;
        if (immediate) { FloatBar.IsVisible = false; return; }
        DispatcherTimer.RunOnce(() => { if (FloatBar.Opacity == 0) FloatBar.IsVisible = false; }, TimeSpan.FromMilliseconds(250));
        if (_shown is { } c && _sessions.TryGetValue(c.Id, out var e)) e.View.Focus();
    }

    private void UpdateFloatTabs()
    {
        foreach (var button in FloatTabs.GetVisualDescendants().OfType<Button>())
        {
            var current = button.Tag is RdpConnection c && c == _shown;
            button.Classes.Set("current", current);
            if (current) button.BringIntoView();
        }
    }

    private void FloatTab_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: RdpConnection c }) SwitchSession(c);
    }

    private void FloatConnections_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control anchor) return;
        var menu = new ContextMenu();
        menu.Items.Add(Item(MacText.T("Mac.Home"), ShowHome));
        menu.Items.Add(new Separator());
        static IEnumerable<RdpConnection> Sorted(IEnumerable<RdpConnection> list) =>
            list.OrderByDescending(x => x.IsFavorite).ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase);

        // Groups first, each opening its servers on hover; then the connections in no group.
        foreach (var group in _groups)
        {
            var members = Sorted(_all.Where(c => c.InGroup(group))).ToList();
            if (members.Count == 0) continue;
            var sub = new MenuItem
            {
                Header = $"{group}  ({members.Count})",
                Icon = new TextBlock { Text = members.Any(m => _sessions.ContainsKey(m.Id)) ? "📂" : "📁" },
            };
            foreach (var c in members) sub.Items.Add(ConnectionMenuItem(c));
            menu.Items.Add(sub);
        }
        var loose = Sorted(_all.Where(c => c.Groups is not { Count: > 0 })).ToList();
        if (loose.Count > 0 && menu.Items.Count > 2) menu.Items.Add(new Separator());
        foreach (var c in loose) menu.Items.Add(ConnectionMenuItem(c));
        OpenFloatMenu(menu, anchor);
    }

    // A saved connection in the full-screen menu: ● shown, ○ open in the background.
    private MenuItem ConnectionMenuItem(RdpConnection c)
    {
        var item = new MenuItem
        {
            Header = c.Name,
            Icon = _sessions.ContainsKey(c.Id) ? new TextBlock { Text = c == _shown ? "●" : "○" } : null,
        };
        item.Click += async (_, _) =>
        {
            if (_sessions.ContainsKey(c.Id)) SwitchSession(c);
            else await ConnectAsync(c);
        };
        return item;
    }

    private void OpenFloatMenu(ContextMenu menu, Control anchor)
    {
        _floatMenuOpen = true;
        _floatHideTimer.Stop();
        menu.Closed += (_, _) => { _floatMenuOpen = false; _floatHideTimer.Start(); };
        menu.Open(anchor);
    }

    private DateTime _lastSwipe;

    // One swipe can report more than once (momentum): act once.
    private void SwipeStep(int step, string source)
    {
        if (!SessionHost.IsVisible || _open.Count < 2) return;
        if ((DateTime.UtcNow - _lastSwipe).TotalMilliseconds < 250) return;
        _lastSwipe = DateTime.UtcNow;
        SwitchBy(step);
        Logger.Info($"Touchpad ({source}): {(step > 0 ? "sonraki" : "önceki")} oturum");
    }

    // All sessions share the same area: when the shown one changes size, the hidden ones follow at once,
    // so switching (or the slide) never shows an old-size picture that then jumps.
    private void ResizeOthers(SessionView from, int width, int height)
    {
        foreach (var (session, view) in _sessions.Values)
        {
            if (view == from || !session.IsConnected) continue;
            if (session.Frame is { } f && f.PixelSize.Width == width && f.PixelSize.Height == height) continue;
            if (session.Resize(width, height)) Logger.Info($"Arka plandaki oturum {width}x{height} boyutuna getirildi.");
        }
    }

    // No wrap-around: past the first or the last session the picture stretches a little and springs back.
    private void SwitchBy(int step)
    {
        if (_shown is not { } c || _open.Count < 1) return;
        var i = _open.IndexOf(c) + step;
        if (i < 0 || i >= _open.Count)
        {
            if (_sessions.TryGetValue(c.Id, out var entry)) Bounce(entry.View, step);
            ShowSwitchHud(c, MacText.T(step > 0 ? "Mac.LastSession" : "Mac.FirstSession"));
            return;
        }
        SwitchSession(_open[i]);
        ShowSwitchHud(_open[i]);
    }

    private int _hudId;

    // Name, "2 / 3" and a dot per open session, for a moment in the middle; the top bar comes down too.
    private void ShowSwitchHud(RdpConnection c, string? note = null)
    {
        var index = _open.IndexOf(c);
        HudName.Text = c.Name;
        HudInfo.Text = note ?? $"{index + 1} / {_open.Count}";
        HudDots.Children.Clear();
        for (var k = 0; k < _open.Count; k++)
            HudDots.Children.Add(new Border
            {
                Width = k == index ? 18 : 7, Height = 7, CornerRadius = new Avalonia.CornerRadius(4),
                Background = new Avalonia.Media.SolidColorBrush(k == index ? Avalonia.Media.Colors.White : Avalonia.Media.Color.Parse("#66FFFFFF")),
            });
        SwitchHud.IsVisible = true;
        SwitchHud.Opacity = 1;
        var id = ++_hudId;
        DispatcherTimer.RunOnce(() =>
        {
            if (id != _hudId) return;
            SwitchHud.Opacity = 0;
            DispatcherTimer.RunOnce(() => { if (id == _hudId) SwitchHud.IsVisible = false; }, TimeSpan.FromMilliseconds(200));
        }, TimeSpan.FromMilliseconds(1100));
        if (IsSessionFullScreen) ShowFloatBar(fromSwitch: true);
    }

    private void Bounce(SessionView view, int step)
    {
        var id = ++_slideId; // stops a slide still running
        foreach (var (_, v) in _sessions.Values) if (v != view) { v.RenderTransform = null; v.IsVisible = false; }
        var shift = new Avalonia.Media.TranslateTransform();
        view.RenderTransform = shift;
        DateTime? started = null;
        const double duration = 320, distance = 56;
        void Frame(TimeSpan _)
        {
            if (id != _slideId) return;
            started ??= DateTime.UtcNow;
            var t = Math.Min(1.0, (DateTime.UtcNow - started.Value).TotalMilliseconds / duration);
            // Out fast, back with a small overshoot.
            shift.X = -step * distance * Math.Sin(Math.PI * t) * (1 - t * 0.35);
            if (t < 1) RequestAnimationFrame(Frame);
            else view.RenderTransform = null;
        }
        RequestAnimationFrame(Frame);
        DispatcherTimer.RunOnce(() => { if (id == _slideId) view.RenderTransform = null; }, TimeSpan.FromMilliseconds(duration + 400));
    }

    // ----- Clipboard: both directions, text -----

    private async void OnRemoteClipboardText(string text)
    {
        if (Clipboard is not { } clipboard) return;
        _clipboardSeen = text;
        try
        {
            await clipboard.SetTextAsync(text);
            Logger.Info($"Sunucu panosu Mac'e alındı ({text.Length} karakter).");
        }
        catch (Exception ex) { Logger.Warn($"Pano yazılamadı: {ex.Message}"); }
    }

    // Files copied on the server have been copied to the Mac: offer them to Finder.
    private void OnRemoteClipboardFiles(string[] paths, string? error)
    {
        if (error is not null)
        {
            ShowToast(MacText.T(error == "too large" ? "Mac.FilesTooLarge" : "Mac.FilesFailed"));
            return;
        }
        if (paths.Length == 0) return;
        if (MacNative.SetPasteboardFiles(paths))
        {
            _pasteboardCount = MacNative.PasteboardChangeCount();
            _clipboardSeen = null;
            Logger.Info($"Sunucudan {paths.Length} öğe Mac panosuna kondu.");
            ShowToast(paths.Length == 1
                ? MacText.T("Mac.FileCopied", Path.GetFileName(paths[0]))
                : MacText.T("Mac.FilesCopied", paths.Length));
        }
    }

    // Text copied on the Mac is offered to every open session (they ask for it when pasting).
    // Runs when the window comes to the front and right before ⌘V; the clipboard is only read
    // when macOS says it changed.
    private async Task PushLocalClipboardAsync(bool force = false)
    {
        if (_sessions.Count == 0 || Clipboard is not { } clipboard) return;
        var count = MacNative.PasteboardChangeCount();
        if (!force && count is not null && count == _pasteboardCount) return;
        string? text;
        try { text = await clipboard.TryGetTextAsync(); }
        catch (Exception ex) { Logger.Warn($"Mac panosu okunamadı: {ex.Message}"); return; }
        _pasteboardCount = count;

        // Files copied in Finder go as files (Windows can paste them in Explorer).
        var files = MacNative.PasteboardFiles();
        if (files.Count > 0)
        {
            var key = "files:" + string.Join("|", files);
            if (!force && key == _clipboardSeen) return;
            _clipboardSeen = key;
            Logger.Info($"Mac'ten {files.Count} dosya/klasör sunuculara sunuldu.");
            foreach (var (session, _) in _sessions.Values) session.SetLocalClipboardFiles(files);
            return;
        }
        if (!force && text == _clipboardSeen) return;
        _clipboardSeen = text;
        Logger.Info($"Mac panosu sunuculara gönderildi ({text?.Length ?? 0} karakter).");
        foreach (var (session, _) in _sessions.Values) session.SetLocalClipboardText(text);
    }

    // The window has no system title bar (the content goes up to the top), so the top strip
    // moves the window by hand: drag to move (also to another screen), double-click to zoom.
    private const double TitleBarHeight = 52;

    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (WindowState == WindowState.FullScreen) return;
        var point = e.GetCurrentPoint(this);
        if (!point.Properties.IsLeftButtonPressed || point.Position.Y > TitleBarHeight) return;
        if (e.Source is Avalonia.Visual v && v.FindAncestorOfType<Button>(includeSelf: true) is not null) return;
        if (e.Source is Avalonia.Visual t && t.FindAncestorOfType<TextBox>(includeSelf: true) is not null) return;
        if (e.ClickCount == 2)
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        else
            BeginMoveDrag(e);
        e.Handled = true;
    }

    private void Display_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control anchor) return;
        var menu = new ContextMenu();
        var current = RemoteScale.Setting;
        foreach (var choice in RemoteScale.Choices)
        {
            var value = choice;
            var item = new MenuItem
            {
                Header = RemoteScale.Label(value),
                Icon = value == current ? new TextBlock { Text = "✓" } : null,
            };
            item.Click += (_, _) => RemoteScale.Setting = value;
            menu.Items.Add(item);
        }
        OpenFloatMenu(menu, anchor);
    }

    private async void ConnectionList_DoubleTapped(object? sender, TappedEventArgs e)
    {
        if (Selected is { } c) await ConnectAsync(c);
    }

    private async void ConnectionList_KeyDown(object? sender, KeyEventArgs e)
    {
        if (Selected is not { } c) return;
        if (e.Key == Key.Enter) { e.Handled = true; await ConnectAsync(c); }
        else if (e.Key == Key.Back && e.KeyModifiers == KeyModifiers.Meta) { e.Handled = true; await DeleteAsync(c); }
    }

    // ⌘N new connection, ⌘F search, ⌘, settings.
    private async void Window_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers == (KeyModifiers.Meta | KeyModifiers.Control) && e.Key == Key.F)
        {
            e.Handled = true;
            SetFullScreen(WindowState != WindowState.FullScreen);
            return;
        }
        if (e.KeyModifiers == (KeyModifiers.Meta | KeyModifiers.Control) && e.Key is Key.Left or Key.Right)
        {
            e.Handled = true;
            SwitchBy(e.Key == Key.Right ? 1 : -1);
            return;
        }
        if (_shown is not null) return; // keys belong to the remote desktop
        if (e.KeyModifiers != KeyModifiers.Meta) return;
        switch (e.Key)
        {
            case Key.N: e.Handled = true; await AddAsync(); break;
            case Key.F: e.Handled = true; SearchBox.Focus(); SearchBox.SelectAll(); break;
            case Key.OemComma: e.Handled = true; await OpenSettingsAsync(); break;
        }
    }

    // ----- Menus -----

    private ContextMenu BuildItemMenu(RdpConnection c)
    {
        ConnectionList.SelectedItem = c;
        var menu = new ContextMenu();
        menu.Items.Add(Item(MacText.T("Main.Connect"), async () => await ConnectAsync(c)));
        menu.Items.Add(Item(MacText.T(c.IsFavorite ? "Main.FavoriteRemove" : "Main.FavoriteAdd"), () =>
        {
            c.IsFavorite = !c.IsFavorite;
            Persist();
        }));
        menu.Items.Add(GroupsMenu(c));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item(MacText.T("Common.Edit"), async () => await EditAsync(c)));
        menu.Items.Add(Item(MacText.T("Common.Delete"), async () => await DeleteAsync(c)));
        return menu;
    }

    private static MenuItem Item(string header, Action onClick)
    {
        var item = new MenuItem { Header = header };
        item.Click += (_, _) => onClick();
        return item;
    }

    private void More_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: RdpConnection c } button) BuildItemMenu(c).Open(button);
    }

    private void Card_ContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (sender is Control { DataContext: RdpConnection c } card)
        {
            e.Handled = true;
            BuildItemMenu(c).Open(card);
        }
    }

    private void Menu_Click(object? sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu();
        menu.Items.Add(Item(MacText.T("Main.MenuImport"), async () => await ImportAsync()));
        menu.Items.Add(Item(MacText.T("Main.MenuDataFolder"), () => MacLauncher.OpenInFinder(AppPaths.Root)));
        menu.Items.Add(Item(MacText.T("Main.MenuLogs"), () => MacLauncher.OpenInFinder(AppPaths.LogsDir)));
        menu.Items.Add(new Separator());
        menu.Items.Add(new MenuItem { Header = MacText.T("Main.Version", App.Version), IsEnabled = false });
        menu.Open(MenuButton);
    }

    // The macOS menu bar: File menu next to the app menu.
    private void BuildNativeMenu()
    {
        NativeMenuItem Native(string header, string? gesture, Func<Task> onClick)
        {
            var item = new NativeMenuItem(header);
            if (gesture is not null) item.Gesture = KeyGesture.Parse(gesture);
            item.Click += async (_, _) => await onClick();
            return item;
        }

        var file = new NativeMenu();
        file.Add(Native(MacText.T("Main.Add"), "Meta+N", AddAsync));
        file.Add(Native(MacText.T("Main.MenuImport"), null, ImportAsync));
        file.Add(new NativeMenuItemSeparator());
        file.Add(Native(MacText.T("Main.MenuProfiles"), null, OpenProfilesAsync));
        file.Add(Native(MacText.T("Main.MenuSettings"), "Meta+OemComma", OpenSettingsAsync));

        var root = new NativeMenu();
        root.Add(new NativeMenuItem(MacText.T("Main.Connections")) { Menu = file });
        NativeMenu.SetMenu(this, root);
    }

    private async Task OpenProfilesAsync()
    {
        await new ProfilesWindow().ShowDialog(this);
        Refresh();
    }

    private async Task OpenSettingsAsync() => await new SettingsWindow().ShowDialog<bool>(this);

    private async Task ImportAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = MacText.T("Mac.ImportPick"),
            AllowMultiple = false,
            FileTypeFilter = new[] { new FilePickerFileType("connections.json") { Patterns = new[] { "*.json" } } },
        });
        if (files.Count == 0 || files[0].TryGetLocalPath() is not { } path) return;

        try
        {
            DataBackup.Create("before-import");
            var result = ImportService.Import(path, _all, ProfileStore.All);
            ProfileStore.Save();
            Persist();
            Logger.Info($"İçe aktarıldı: {result.Connections} bağlantı, {result.Profiles} profil, {result.Skipped} atlandı ({path})");
            await Dialogs.InfoAsync(this, MacText.T("Mac.ImportTitle"),
                MacText.T("Mac.ImportDone", result.Connections, result.Profiles, result.Skipped));
        }
        catch (Exception ex)
        {
            Logger.Error("İçe aktarma başarısız", ex);
            await Dialogs.InfoAsync(this, MacText.T("Common.Error"), MacText.T("Mac.ImportFailed", ex.Message));
        }
    }

    private bool _closeConfirmed;

    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        if (_sessions.Count > 0 && !_closeConfirmed && AppSettings.Current.ConfirmCloseWithOpenSessions)
        {
            e.Cancel = true;
            if (!await Dialogs.ConfirmAsync(this, "RDP Manager", MacText.T("Main.CloseConfirm", _sessions.Count))) return;
            _closeConfirmed = true;
            Close();
            return;
        }
        foreach (var c in _open.ToList()) CloseSession(c);
        base.OnClosing(e);
    }

    private void ShowToast(string text)
    {
        ToastText.Text = text;
        Toast.IsVisible = true;
        _toastTimer.Stop();
        _toastTimer.Start();
    }
}
