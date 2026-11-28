using System.IO;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Forms = System.Windows.Forms;

namespace TransparentYouTubeChatOverlay;

public partial class MainWindow : Window
{
    private const int HotkeyToggleLockId = 9001;
    private const int HotkeyToggleVisibilityId = 9002;

    private AppSettings _settings;
    private bool _isLocked;
    private bool _isWebViewReady;
    private bool _isLoaded;
    private IntPtr _hwnd;
    private HwndSource? _hwndSource;
    private Forms.NotifyIcon? _trayIcon;
    private Forms.ToolStripMenuItem? _trayLockMenuItem;
    private Forms.ToolStripMenuItem? _trayVisibilityMenuItem;
    private string _currentChatUrl = string.Empty;

    public MainWindow()
    {
        InitializeComponent();
        _settings = AppSettings.Load();
        ApplySavedGeometry();
    }

    private void ApplySavedGeometry()
    {
        Left = _settings.WindowLeft;
        Top = _settings.WindowTop;
        Width = Math.Max(MinWidth, _settings.WindowWidth);
        Height = Math.Max(MinHeight, _settings.WindowHeight);
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        _hwndSource = HwndSource.FromHwnd(_hwnd);
        _hwndSource?.AddHook(WndProc);

        InitializeTrayIcon();
        ApplyWindowSettings();
        RegisterGlobalHotkeys();

        _isLoaded = true;

        await InitializeWebViewAsync();

        if (_settings.StartLocked)
        {
            SetLockedState(true);
        }

        await LoadConfiguredSourceAsync();
    }

    private async Task InitializeWebViewAsync()
    {
        try
        {
            string userDataFolder = Path.Combine(AppSettings.SettingsDirectory, "WebView2Data");
            Directory.CreateDirectory(userDataFolder);

            var env = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
            await ChatWebView.EnsureCoreWebView2Async(env);

            ChatWebView.DefaultBackgroundColor = System.Drawing.Color.Transparent;
            ChatWebView.ZoomFactor = Math.Clamp(_settings.ZoomFactor, 0.5, 2.0);

            var core = ChatWebView.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = true;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;

            core.NavigationCompleted += Core_NavigationCompleted;
            core.DOMContentLoaded += Core_DOMContentLoaded;

            _isWebViewReady = true;
        }
        catch (Exception ex)
        {
            ShowStatus($"WebView2 failed to initialize:\n{ex.Message}\n\nMake sure Microsoft Edge WebView2 Runtime is installed.");
        }
    }

    private async void Core_DOMContentLoaded(object? sender, CoreWebView2DOMContentLoadedEventArgs e)
    {
        await InjectChatStylesAsync();
    }

    private async void Core_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (!e.IsSuccess)
        {
            ShowStatus($"Failed to load chat page (error: {e.WebErrorStatus}).");
            return;
        }

        await InjectChatStylesAsync();
    }

    private async Task InjectChatStylesAsync()
    {
        if (!_isWebViewReady || ChatWebView.CoreWebView2 is null) return;
        if (_settings.UseCustomUrl) return; // Don't override styling on arbitrary third-party widget URLs unless desired

        try
        {
            string script = ChatStyleBuilder.BuildInjectionScript(_settings, _isLocked);
            await ChatWebView.CoreWebView2.ExecuteScriptAsync(script);
        }
        catch
        {
            // Ignore transient script injection failures during navigation
        }
    }

    private async Task LoadConfiguredSourceAsync()
    {
        if (!_isWebViewReady || ChatWebView.CoreWebView2 is null) return;

        if (_settings.UseCustomUrl)
        {
            string customUrl = _settings.CustomUrl.Trim();
            if (Uri.TryCreate(customUrl, UriKind.Absolute, out _))
            {
                _currentChatUrl = customUrl;
                TitleStatusText.Text = "Custom URL";
                HideStatus();
                ChatWebView.CoreWebView2.Navigate(customUrl);
            }
            else
            {
                ShowStatus("Enter a valid Custom URL in Settings.");
            }
            return;
        }

        if (string.IsNullOrWhiteSpace(_settings.YouTubeSource))
        {
            TitleStatusText.Text = "YouTube Chat Overlay";
            ShowStatus("Open Settings to enter a YouTube stream URL, Video ID, or @ChannelHandle.");
            return;
        }

        TitleStatusText.Text = "Connecting...";
        ShowStatus($"Resolving {_settings.YouTubeSource}...");

        var result = await YouTubeResolver.ResolveAsync(_settings.YouTubeSource);
        if (!result.Success)
        {
            TitleStatusText.Text = "Offline / Not Found";
            ShowStatus(result.Message);
            return;
        }

        _currentChatUrl = result.Url;
        TitleStatusText.Text = $"YouTube Live • {result.VideoId}";
        HideStatus();
        ChatWebView.CoreWebView2.Navigate(result.Url);
    }

    private void ShowStatus(string message)
    {
        StatusMessageText.Text = message;
        StatusOverlay.Visibility = Visibility.Visible;
        ChatWebView.Visibility = Visibility.Collapsed;
    }

    private void HideStatus()
    {
        StatusOverlay.Visibility = Visibility.Collapsed;
        ChatWebView.Visibility = Visibility.Visible;
    }

    private void ApplyWindowSettings()
    {
        Topmost = _settings.AlwaysOnTop;
        Opacity = Math.Clamp(_settings.ChatOpacity, 0.15, 1.0);
        ShowInTaskbar = !_settings.HideFromTaskbar;

        if (_hwnd != IntPtr.Zero)
        {
            Win32Utils.SetHideFromAltTab(_hwnd, _settings.HideFromTaskbar);
        }

        byte bgAlpha = (byte)Math.Round(Math.Clamp(_settings.BackgroundOpacity, 0.0, 0.95) * 255);
        ChatBackdrop.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(bgAlpha, 12, 12, 16));

        if (_isWebViewReady)
        {
            ChatWebView.ZoomFactor = Math.Clamp(_settings.ZoomFactor, 0.5, 2.0);
        }
    }

    private void SetLockedState(bool locked)
    {
        _isLocked = locked;

        if (locked)
        {
            TopBar.Visibility = Visibility.Collapsed;
            ResizeGrip.Visibility = Visibility.Collapsed;
            OuterFrame.BorderThickness = new Thickness(0);
            Win32Utils.SetClickThrough(_hwnd, true);
        }
        else
        {
            TopBar.Visibility = Visibility.Visible;
            ResizeGrip.Visibility = Visibility.Visible;
            OuterFrame.BorderThickness = new Thickness(1);
            Win32Utils.SetClickThrough(_hwnd, false);
        }

        if (_trayLockMenuItem is not null)
        {
            _trayLockMenuItem.Text = _isLocked
                ? "Unlock / Show Borders (Ctrl+Alt+L)"
                : "Lock / Hide Borders (Ctrl+Alt+L)";
        }

        _ = InjectChatStylesAsync();
    }

    private void ToggleVisibility()
    {
        if (Visibility == Visibility.Visible)
        {
            Hide();
            if (_trayVisibilityMenuItem is not null)
                _trayVisibilityMenuItem.Text = "Show Overlay (Ctrl+Alt+H)";
        }
        else
        {
            Show();
            if (_settings.AlwaysOnTop)
            {
                Topmost = true;
                Win32Utils.KeepTopmost(_hwnd);
            }
            if (_trayVisibilityMenuItem is not null)
                _trayVisibilityMenuItem.Text = "Hide Overlay (Ctrl+Alt+H)";
        }
    }

    private void InitializeTrayIcon()
    {
        var menu = new Forms.ContextMenuStrip();

        _trayLockMenuItem = new Forms.ToolStripMenuItem("Lock / Hide Borders (Ctrl+Alt+L)", null, (_, _) =>
            Dispatcher.Invoke(() => SetLockedState(!_isLocked)));

        _trayVisibilityMenuItem = new Forms.ToolStripMenuItem("Hide Overlay (Ctrl+Alt+H)", null, (_, _) =>
            Dispatcher.Invoke(ToggleVisibility));

        var settingsItem = new Forms.ToolStripMenuItem("Settings...", null, (_, _) =>
            Dispatcher.Invoke(OpenSettingsDialog));

        var reloadItem = new Forms.ToolStripMenuItem("Reload Chat", null, (_, _) =>
            Dispatcher.Invoke(() => _ = LoadConfiguredSourceAsync()));

        var resetPosItem = new Forms.ToolStripMenuItem("Reset Window Position", null, (_, _) =>
            Dispatcher.Invoke(ResetWindowPosition));

        var exitItem = new Forms.ToolStripMenuItem("Exit", null, (_, _) =>
            Dispatcher.Invoke(Close));

        menu.Items.Add(_trayLockMenuItem);
        menu.Items.Add(_trayVisibilityMenuItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(settingsItem);
        menu.Items.Add(reloadItem);
        menu.Items.Add(resetPosItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(exitItem);

        _trayIcon = new Forms.NotifyIcon
        {
            Icon = TrayIconHelper.CreateYouTubeChatIcon(),
            Text = "Transparent YouTube Chat Overlay",
            Visible = true,
            ContextMenuStrip = menu
        };

        _trayIcon.DoubleClick += (_, _) => Dispatcher.Invoke(() => SetLockedState(!_isLocked));
    }

    private void ResetWindowPosition()
    {
        Left = 80;
        Top = 80;
        Width = 420;
        Height = 620;
        SetLockedState(false);
        Show();
        SaveGeometry();
    }

    private void RegisterGlobalHotkeys()
    {
        UnregisterGlobalHotkeys();
        if (!_settings.EnableHotkeys || _hwnd == IntPtr.Zero) return;

        // Ctrl + Alt + L -> Toggle Lock / Click-through
        Win32Utils.RegisterHotKey(_hwnd, HotkeyToggleLockId, Win32Utils.MOD_CONTROL | Win32Utils.MOD_ALT | Win32Utils.MOD_NOREPEAT, 0x4C);
        // Ctrl + Alt + H -> Toggle Show/Hide
        Win32Utils.RegisterHotKey(_hwnd, HotkeyToggleVisibilityId, Win32Utils.MOD_CONTROL | Win32Utils.MOD_ALT | Win32Utils.MOD_NOREPEAT, 0x48);
    }

    private void UnregisterGlobalHotkeys()
    {
        if (_hwnd == IntPtr.Zero) return;
        Win32Utils.UnregisterHotKey(_hwnd, HotkeyToggleLockId);
        Win32Utils.UnregisterHotKey(_hwnd, HotkeyToggleVisibilityId);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32Utils.WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (id == HotkeyToggleLockId)
            {
                SetLockedState(!_isLocked);
                handled = true;
            }
            else if (id == HotkeyToggleVisibilityId)
            {
                ToggleVisibility();
                handled = true;
            }
        }

        return IntPtr.Zero;
    }

    private async void OpenSettingsDialog()
    {
        bool wasLocked = _isLocked;
        if (wasLocked) SetLockedState(false);

        var dialog = new SettingsWindow(_settings.Clone())
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true)
        {
            bool sourceChanged =
                _settings.YouTubeSource != dialog.UpdatedSettings.YouTubeSource ||
                _settings.UseCustomUrl != dialog.UpdatedSettings.UseCustomUrl ||
                _settings.CustomUrl != dialog.UpdatedSettings.CustomUrl;

            _settings = dialog.UpdatedSettings;
            SaveGeometry();
            _settings.Save();

            ApplyWindowSettings();
            RegisterGlobalHotkeys();

            if (sourceChanged || string.IsNullOrEmpty(_currentChatUrl))
            {
                await LoadConfiguredSourceAsync();
            }
            else
            {
                await InjectChatStylesAsync();
            }
        }

        if (wasLocked) SetLockedState(true);
    }

    private void SaveGeometry()
    {
        if (!_isLoaded || WindowState != WindowState.Normal) return;
        _settings.WindowLeft = Left;
        _settings.WindowTop = Top;
        _settings.WindowWidth = Width;
        _settings.WindowHeight = Height;
    }

    private void Window_LocationOrSizeChanged(object? sender, EventArgs e)
    {
        SaveGeometry();
    }

    private void Window_Deactivated(object? sender, EventArgs e)
    {
        if (_settings.AlwaysOnTop && Visibility == Visibility.Visible)
        {
            Topmost = true;
            Win32Utils.KeepTopmost(_hwnd);
        }
    }

    private void TopBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            DragMove();
            SaveGeometry();
            _settings.Save();
        }
    }

    private void ResizeGrip_DragDelta(object sender, DragDeltaEventArgs e)
    {
        Width = Math.Max(MinWidth, Width + e.HorizontalChange);
        Height = Math.Max(MinHeight, Height + e.VerticalChange);
        SaveGeometry();
    }

    private void BtnSettings_Click(object sender, RoutedEventArgs e) => OpenSettingsDialog();
    private void MenuSettings_Click(object sender, RoutedEventArgs e) => OpenSettingsDialog();
    private void BtnReload_Click(object sender, RoutedEventArgs e) => _ = LoadConfiguredSourceAsync();
    private void MenuReload_Click(object sender, RoutedEventArgs e) => _ = LoadConfiguredSourceAsync();
    private void BtnLock_Click(object sender, RoutedEventArgs e) => SetLockedState(!_isLocked);
    private void MenuToggleLock_Click(object sender, RoutedEventArgs e) => SetLockedState(!_isLocked);
    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
    private void MenuExit_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        SaveGeometry();
        _settings.Save();
        UnregisterGlobalHotkeys();
        _hwndSource?.RemoveHook(WndProc);

        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }
    }
}
