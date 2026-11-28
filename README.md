<p align="center">
  <img src=".github/assets/header.png" alt="YT CHAT OVERLAY: youtube live chat · click-through" width="100%">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/%7B%20tool%20%7D-D6246E?style=for-the-badge&labelColor=0B0608" alt="{ tool }">
  <img src="https://img.shields.io/badge/.NET%208-0B0608?style=for-the-badge&labelColor=0B0608" alt=".NET 8">
  <img src="https://img.shields.io/badge/WPF%20%2B%20WebView2-0B0608?style=for-the-badge&labelColor=0B0608" alt="WPF + WebView2">
  <img src="https://img.shields.io/badge/Windows-0B0608?style=for-the-badge&labelColor=0B0608" alt="Windows">
  <img src="https://img.shields.io/badge/status-working-D6246E?style=for-the-badge&labelColor=0B0608" alt="status: working">
</p>

<p><img src=".github/assets/section-about.png" alt="01 About" width="100%"></p>

**`{ Transparent-YouTube-Chat-Overlay }`**: a transparent, click-through YouTube Live Chat overlay for Windows.

I wanted a YouTube version of `Transparent-Twitch-Chat-Overlay` so I can read live chat on top of windowed or borderless games on a single monitor. It loads YouTube's real live chat popout inside a transparent WebView2 window—no API keys, no quota limits, and native emotes, badges, and Super Chats work out of the box.

> [!NOTE]
> Windows 10/11 only · works over windowed and borderless-windowed games (not exclusive fullscreen).

<p><img src=".github/assets/section-features.png" alt="02 Features" width="100%"></p>

| | Feature | What it does |
|---|---|---|
| 📺 | **Smart YouTube resolver** | Paste a video URL, 11-char Video ID, or `@ChannelHandle` (auto-finds the live stream) |
| 🖱️ | **True click-through** | Lock the window (`[o]` or `Ctrl+Alt+L`) to hide borders and pass clicks straight to your game |
| 🎨 | **Chat styling & auto-fade** | Adjust backdrop opacity, zoom, drop-shadow, auto-fade timer, avatars/badges/timestamps, or custom CSS |
| 🧩 | **Custom widget URL** | Optionally load StreamElements, Streamlabs, Social Stream Ninja, or any browser widget |
| 📌 | **Tray & global hotkeys** | Always-on-top, system tray menu, optional hide from taskbar/Alt+Tab, `Ctrl+Alt+L` lock · `Ctrl+Alt+H` hide |

<p><img src=".github/assets/section-setup.png" alt="03 Setup" width="100%"></p>

**Download:** grab the single-file exe from **[Releases](https://github.com/AfroPK/Transparent-YouTube-Chat-Overlay/releases/latest)** — no .NET install needed. SmartScreen may warn: More info → Run anyway.

**Needs:** Windows 10/11 x64 · Microsoft Edge WebView2 Runtime (pre-installed on Windows 11)

Building from source:

```powershell
git clone https://github.com/AfroPK/Transparent-YouTube-Chat-Overlay.git
cd Transparent-YouTube-Chat-Overlay
dotnet build -c Release
.\bin\Release\net8.0-windows\TransparentYouTubeChatOverlay.exe
```

1. Click `⚙` (or **Open Settings**) and enter a YouTube stream URL, Video ID, or `@ChannelHandle`.
2. Drag the top bar to position the overlay and the bottom-right grip to resize it.
3. Click `[o]` or press `Ctrl+Alt+L` to hide borders and turn on click-through.
4. Press `Ctrl+Alt+H` anytime to show/hide the overlay, or double-click the tray icon to unlock it.

<p><img src=".github/assets/section-how-it-works.png" alt="04 How it works" width="100%"></p>

The app hosts a transparent WPF `Window` (`AllowsTransparency="True"`, `Topmost="True"`) with a `WebView2` control whose `DefaultBackgroundColor` is set to transparent. When you enter a `@ChannelHandle` or channel URL, `YouTubeResolver` checks `youtube.com/@handle/live` to grab the active `videoId` and opens `youtube.com/live_chat?is_popout=1&v=<id>&dark_theme=1`. On load, `ChatStyleBuilder` injects CSS to strip YouTube's background, header, scrollbars, and input bar, plus a lightweight `MutationObserver` when message auto-fade is enabled. Locking the window toggles Win32 `WS_EX_TRANSPARENT | WS_EX_LAYERED` so mouse input passes through to the game underneath.

<p><img src=".github/assets/section-notes.png" alt="05 Notes" width="100%"></p>

- Settings and WebView2 session data are saved in `%AppData%\TransparentYouTubeChatOverlay\`.
- Games running in exclusive fullscreen will sit above desktop overlays—switch the game to borderless windowed mode.
- Inspired by and modeled after [Transparent-Twitch-Chat-Overlay](https://github.com/baffler/Transparent-Twitch-Chat-Overlay) by [@baffler](https://github.com/baffler).

<p align="center">
  <img src=".github/assets/footer.png" alt="play games · make games" width="100%">
</p>
