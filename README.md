# Transparent YouTube Chat Overlay

A lightweight .NET 8 WPF + WebView2 Windows desktop overlay that displays **YouTube Live Chat** transparently on top of windowed or borderless-windowed games—inspired by [baffler/Transparent-Twitch-Chat-Overlay](https://github.com/baffler/Transparent-Twitch-Chat-Overlay).

## Features

- **Zero API Key Required**: Uses YouTube's native live chat popout (`youtube.com/live_chat?is_popout=1`) with custom CSS/JS injection, so custom channel emotes, badges, Super Chats, and memberships work natively.
- **Smart Stream & Channel Resolution**: Paste a video URL (`youtube.com/watch?v=...`, `youtu.be/...`, `youtube.com/live/...`), raw 11-character Video ID, or a `@ChannelHandle` (auto-detects the channel's current live stream).
- **Custom Widget URL Support**: Optionally load any third-party chat widget (StreamElements, Streamlabs, Social Stream Ninja, etc.).
- **True Click-Through Mode**: Click `[o]` or press `Ctrl+Alt+L` to hide borders and pass all mouse clicks through to your game.
- **Always-on-Top & System Tray**: Stays above borderless games, minimizes cleanly to the system tray, and supports hiding from the taskbar / Alt+Tab.
- **Rich Appearance Controls**: Background tint opacity, overall opacity, chat zoom/scale, text outline/drop-shadow, auto-fade messages after N seconds, toggle avatars/badges/timestamps/Super Chat ticker/pinned banner/chat input, and Custom CSS injection.

## Hotkeys

| Shortcut | Action |
|---|---|
| `Ctrl + Alt + L` | Toggle Lock / Click-Through (Hide/Show Borders) |
| `Ctrl + Alt + H` | Show / Hide Overlay |
| Double-click Tray Icon | Toggle Lock / Borders |

## Build & Run

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) (pre-installed on Windows 11).

```powershell
dotnet build -c Release
.\bin\Release\net8.0-windows\TransparentYouTubeChatOverlay.exe
```

Settings and WebView2 session data are stored in `%AppData%\TransparentYouTubeChatOverlay\`.

## Credits

This project is a YouTube Live Chat implementation inspired by and modeled after [**Transparent-Twitch-Chat-Overlay**](https://github.com/baffler/Transparent-Twitch-Chat-Overlay) by [@baffler](https://github.com/baffler).

