using System.Windows;
using System.Windows.Media;

namespace TransparentYouTubeChatOverlay;

public partial class SettingsWindow : Window
{
    public AppSettings UpdatedSettings { get; }
    private bool _initializing = true;

    public SettingsWindow(AppSettings currentSettings)
    {
        InitializeComponent();
        UpdatedSettings = currentSettings;
        PopulateControls();
        _initializing = false;
        UpdateSliderLabels();
    }

    private void PopulateControls()
    {
        TxtYouTubeSource.Text = UpdatedSettings.YouTubeSource;
        ChkUseCustomUrl.IsChecked = UpdatedSettings.UseCustomUrl;
        TxtCustomUrl.Text = UpdatedSettings.CustomUrl;
        TxtCustomUrl.IsEnabled = UpdatedSettings.UseCustomUrl;

        SldBgOpacity.Value = UpdatedSettings.BackgroundOpacity;
        SldChatOpacity.Value = UpdatedSettings.ChatOpacity;
        SldZoom.Value = UpdatedSettings.ZoomFactor;
        SldFade.Value = UpdatedSettings.FadeAfterSeconds;

        ChkTextShadow.IsChecked = UpdatedSettings.TextShadow;
        ChkShowAvatars.IsChecked = UpdatedSettings.ShowAvatars;
        ChkShowBadges.IsChecked = UpdatedSettings.ShowBadges;
        ChkShowTimestamps.IsChecked = UpdatedSettings.ShowTimestamps;
        ChkShowSuperChatTicker.IsChecked = UpdatedSettings.ShowSuperChatTicker;
        ChkShowPinnedMessage.IsChecked = UpdatedSettings.ShowPinnedMessage;
        ChkShowInputUnlocked.IsChecked = UpdatedSettings.ShowChatInputWhenUnlocked;

        ChkAlwaysOnTop.IsChecked = UpdatedSettings.AlwaysOnTop;
        ChkStartLocked.IsChecked = UpdatedSettings.StartLocked;
        ChkHideFromTaskbar.IsChecked = UpdatedSettings.HideFromTaskbar;
        ChkEnableHotkeys.IsChecked = UpdatedSettings.EnableHotkeys;

        TxtCustomCss.Text = UpdatedSettings.CustomCss;
    }

    private void Sliders_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_initializing) return;
        UpdateSliderLabels();
    }

    private void UpdateSliderLabels()
    {
        LblBgOpacity.Text = $"{Math.Round(SldBgOpacity.Value * 100)}%";
        LblChatOpacity.Text = $"{Math.Round(SldChatOpacity.Value * 100)}%";
        LblZoom.Text = $"{Math.Round(SldZoom.Value * 100)}%";
        int fade = (int)Math.Round(SldFade.Value);
        LblFade.Text = fade == 0 ? "Off" : $"{fade}s";
    }

    private void ChkUseCustomUrl_Changed(object sender, RoutedEventArgs e)
    {
        TxtCustomUrl.IsEnabled = ChkUseCustomUrl.IsChecked == true;
    }

    private async void BtnTestResolve_Click(object sender, RoutedEventArgs e)
    {
        BtnTestResolve.IsEnabled = false;
        TxtTestResult.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(161, 161, 170));
        TxtTestResult.Text = "Checking YouTube...";

        var result = await YouTubeResolver.ResolveAsync(TxtYouTubeSource.Text);
        if (result.Success)
        {
            TxtTestResult.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 222, 128));
            TxtTestResult.Text = $"✓ {result.Message}";
        }
        else
        {
            TxtTestResult.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(248, 113, 113));
            TxtTestResult.Text = $"✕ {result.Message}";
        }

        BtnTestResolve.IsEnabled = true;
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        UpdatedSettings.YouTubeSource = TxtYouTubeSource.Text.Trim();
        UpdatedSettings.UseCustomUrl = ChkUseCustomUrl.IsChecked == true;
        UpdatedSettings.CustomUrl = TxtCustomUrl.Text.Trim();

        UpdatedSettings.BackgroundOpacity = SldBgOpacity.Value;
        UpdatedSettings.ChatOpacity = SldChatOpacity.Value;
        UpdatedSettings.ZoomFactor = SldZoom.Value;
        UpdatedSettings.FadeAfterSeconds = (int)Math.Round(SldFade.Value);

        UpdatedSettings.TextShadow = ChkTextShadow.IsChecked == true;
        UpdatedSettings.ShowAvatars = ChkShowAvatars.IsChecked == true;
        UpdatedSettings.ShowBadges = ChkShowBadges.IsChecked == true;
        UpdatedSettings.ShowTimestamps = ChkShowTimestamps.IsChecked == true;
        UpdatedSettings.ShowSuperChatTicker = ChkShowSuperChatTicker.IsChecked == true;
        UpdatedSettings.ShowPinnedMessage = ChkShowPinnedMessage.IsChecked == true;
        UpdatedSettings.ShowChatInputWhenUnlocked = ChkShowInputUnlocked.IsChecked == true;

        UpdatedSettings.AlwaysOnTop = ChkAlwaysOnTop.IsChecked == true;
        UpdatedSettings.StartLocked = ChkStartLocked.IsChecked == true;
        UpdatedSettings.HideFromTaskbar = ChkHideFromTaskbar.IsChecked == true;
        UpdatedSettings.EnableHotkeys = ChkEnableHotkeys.IsChecked == true;

        UpdatedSettings.CustomCss = TxtCustomCss.Text;

        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
