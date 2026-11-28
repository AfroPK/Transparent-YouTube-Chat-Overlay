using System.Text;
using System.Text.Json;

namespace TransparentYouTubeChatOverlay;

public static class ChatStyleBuilder
{
    public static string BuildCss(AppSettings settings, bool isLocked)
    {
        var sb = new StringBuilder();

        // Core transparency & layout cleanup for YouTube Live Chat
        sb.AppendLine("""
            html, body,
            yt-live-chat-app,
            yt-live-chat-renderer,
            yt-live-chat-item-list-renderer,
            #contents,
            #chat,
            #items,
            #item-scroller,
            #item-offset,
            #chat-messages,
            tp-yt-iron-pages {
                background: transparent !important;
                background-color: transparent !important;
                overflow-x: hidden !important;
            }

            /* Hide scrollbars cleanly */
            ::-webkit-scrollbar {
                display: none !important;
                width: 0 !important;
                height: 0 !important;
            }

            /* Hide top header ("Top chat" selector) & action menus */
            yt-live-chat-header-renderer,
            yt-live-chat-viewer-engagement-message-renderer,
            #menu,
            #menu-button,
            #show-more,
            #action-panel,
            yt-live-chat-docked-message-renderer,
            yt-live-chat-banner-manager {
                display: none !important;
            }

            /* Clean message spacing */
            yt-live-chat-text-message-renderer {
                background: transparent !important;
                padding: 4px 10px !important;
                font-size: 14px !important;
                line-height: 1.35 !important;
            }

            /* Keep message text crisp white */
            yt-live-chat-text-message-renderer #message {
                color: #ffffff !important;
            }

            /* Make author names clearly visible over games */
            yt-live-chat-author-chip #author-name {
                font-weight: 700 !important;
            }
            yt-live-chat-author-chip #author-name:not(.owner):not(.moderator):not(.member) {
                color: #d4d4d8 !important;
            }

            /* Fade transition support */
            yt-live-chat-text-message-renderer.tyco-fading,
            yt-live-chat-paid-message-renderer.tyco-fading,
            yt-live-chat-paid-sticker-renderer.tyco-fading,
            yt-live-chat-membership-item-renderer.tyco-fading {
                opacity: 0 !important;
                transition: opacity 0.6s ease-out !important;
            }
            """);

        // Chat input panel visibility
        bool showInput = settings.ShowChatInputWhenUnlocked && !isLocked;
        if (!showInput)
        {
            sb.AppendLine("""
                #input-panel,
                yt-live-chat-message-input-renderer,
                #panel-pages,
                #separator {
                    display: none !important;
                }
                """);
        }
        else
        {
            sb.AppendLine("""
                #input-panel,
                yt-live-chat-message-input-renderer {
                    background: rgba(18, 18, 22, 0.85) !important;
                    border-top: 1px solid rgba(255, 255, 255, 0.12) !important;
                }
                """);
        }

        // Super Chat ticker
        if (!settings.ShowSuperChatTicker)
        {
            sb.AppendLine("""
                #ticker,
                yt-live-chat-ticker-renderer {
                    display: none !important;
                }
                """);
        }

        // Pinned message banner
        if (settings.ShowPinnedMessage)
        {
            sb.AppendLine("""
                yt-live-chat-banner-manager {
                    display: block !important;
                }
                """);
        }

        // Text outline / drop-shadow for readability over bright gameplay
        if (settings.TextShadow)
        {
            sb.AppendLine("""
                yt-live-chat-text-message-renderer #message,
                yt-live-chat-text-message-renderer #author-name,
                yt-live-chat-text-message-renderer #timestamp {
                    text-shadow:
                        -1px -1px 1px rgba(0, 0, 0, 0.95),
                         1px -1px 1px rgba(0, 0, 0, 0.95),
                        -1px  1px 1px rgba(0, 0, 0, 0.95),
                         1px  1px 1px rgba(0, 0, 0, 0.95),
                         0px  1px 3px rgba(0, 0, 0, 0.9) !important;
                }
                """);
        }

        // Avatars
        if (!settings.ShowAvatars)
        {
            sb.AppendLine("""
                yt-live-chat-text-message-renderer #author-photo {
                    display: none !important;
                }
                """);
        }

        // Timestamps
        if (!settings.ShowTimestamps)
        {
            sb.AppendLine("""
                yt-live-chat-text-message-renderer #timestamp {
                    display: none !important;
                }
                """);
        }
        else
        {
            sb.AppendLine("""
                yt-live-chat-text-message-renderer #timestamp {
                    display: inline !important;
                    color: rgba(255, 255, 255, 0.65) !important;
                }
                """);
        }

        // Badges
        if (!settings.ShowBadges)
        {
            sb.AppendLine("""
                #chat-badges {
                    display: none !important;
                }
                """);
        }

        // User Custom CSS
        if (!string.IsNullOrWhiteSpace(settings.CustomCss))
        {
            sb.AppendLine("/* Custom User CSS */");
            sb.AppendLine(settings.CustomCss);
        }

        return sb.ToString();
    }

    public static string BuildInjectionScript(AppSettings settings, bool isLocked)
    {
        string cssJson = JsonSerializer.Serialize(BuildCss(settings, isLocked));
        int fadeSeconds = Math.Max(0, settings.FadeAfterSeconds);

        return $$"""
            (function() {
                const STYLE_ID = 'tyco-overlay-style';
                const cssText = {{cssJson}};

                let styleEl = document.getElementById(STYLE_ID);
                if (!styleEl) {
                    styleEl = document.createElement('style');
                    styleEl.id = STYLE_ID;
                    (document.head || document.documentElement).appendChild(styleEl);
                }
                styleEl.textContent = cssText;

                // Configure message auto-fade
                window.__tycoFadeSeconds = {{fadeSeconds}};

                function scheduleFade(node) {
                    if (!node || node.nodeType !== 1) return;
                    if (node.dataset && node.dataset.tycoFadeScheduled) return;
                    const secs = window.__tycoFadeSeconds || 0;
                    if (secs <= 0) return;
                    if (node.dataset) node.dataset.tycoFadeScheduled = '1';
                    setTimeout(() => {
                        if (window.__tycoFadeSeconds > 0 && node.isConnected) {
                            node.classList.add('tyco-fading');
                        }
                    }, secs * 1000);
                }

                if (!window.__tycoObserverInstalled) {
                    window.__tycoObserverInstalled = true;
                    const attachObserver = () => {
                        const items = document.querySelector('yt-live-chat-item-list-renderer #items');
                        if (!items) {
                            setTimeout(attachObserver, 500);
                            return;
                        }
                        const observer = new MutationObserver((mutations) => {
                            for (const m of mutations) {
                                for (const node of m.addedNodes) {
                                    scheduleFade(node);
                                }
                            }
                        });
                        observer.observe(items, { childList: true });
                    };
                    attachObserver();
                }

                // If fade was turned off, un-fade existing messages
                if (fadeSeconds === 0) {
                    document.querySelectorAll('.tyco-fading').forEach(el => {
                        el.classList.remove('tyco-fading');
                        delete el.dataset.tycoFadeScheduled;
                    });
                }
            })();
            """;
    }
}
