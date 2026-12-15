using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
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
        Refresh();
        Logger.Info($"{_all.Count} kayıtlı bağlantı yüklendi.");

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

    private void Refresh()
    {
        var q = (SearchBox.Text ?? "").Trim();
        var selected = Selected;
        _visible.Clear();
        foreach (var c in _all
                     .Where(c => q.Length == 0
                                 || c.Name.Contains(q, StringComparison.CurrentCultureIgnoreCase)
                                 || c.Host.Contains(q, StringComparison.CurrentCultureIgnoreCase))
                     .OrderByDescending(c => c.IsFavorite)
                     .ThenByDescending(c => c.LastConnectedAt ?? DateTime.MinValue)
                     .ThenBy(c => c.Name))
        {
            c.DisplayUser = ProfileStore.Find(c.ProfileId)?.Name ?? c.Username;
            c.RefreshTexts();
            _visible.Add(c);
        }
        if (selected is not null && _visible.Contains(selected)) ConnectionList.SelectedItem = selected;

        EmptyPanel.IsVisible = _all.Count == 0;
        StatusText.Text = MacText.T("Main.Status", _all.Count, AppPaths.Root);
    }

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
        if (c.SavePassword) CredentialService.Delete(c.Host);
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

    // The app makes no network connections itself (no ping, no port check); Windows App connects.
    private async Task ConnectAsync(RdpConnection c)
    {
        try
        {
            MacLauncher.Launch(c);
        }
        catch (ClientMissingException)
        {
            if (await Dialogs.ShowAsync(this, MacText.T("Mac.ClientMissingTitle"), MacText.T("Mac.ClientMissingText"),
                    MacText.T("Mac.GetClient"), MacText.T("Common.Cancel")))
                MacLauncher.OpenUrl(MacLauncher.AppStoreUrl);
            return;
        }
        catch (Exception ex)
        {
            Logger.Error($"Bağlantı açılamadı: {c.Name}", ex);
            await Dialogs.InfoAsync(this, MacText.T("Common.Error"), MacText.T("Main.LaunchFailed", ex.Message));
            return;
        }

        c.LastConnectedAt = DateTime.Now;
        Persist();

        // Windows App asks for the password itself; a saved one is offered on the clipboard for a minute.
        var password = ProfileStore.PasswordFor(c);
        if (!string.IsNullOrEmpty(password) && Clipboard is { } clipboard)
        {
            await ClipboardGuard.CopyTemporarilyAsync(clipboard, password);
            ShowToast(MacText.T("Mac.PasswordCopied"));
        }
        else
        {
            ShowToast(MacText.T("Mac.Opening", c.Name));
        }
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
        menu.Items.Add(Item(MacText.T("Main.MenuProfiles"), async () => await OpenProfilesAsync()));
        menu.Items.Add(Item(MacText.T("Main.MenuSettings"), async () => await OpenSettingsAsync()));
        menu.Items.Add(new Separator());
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

    private void ShowToast(string text)
    {
        ToastText.Text = text;
        Toast.IsVisible = true;
        _toastTimer.Stop();
        _toastTimer.Start();
    }
}
