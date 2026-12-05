using System;
using System.Collections.Generic;
using DiscordRPC;

namespace CustomRPC.Core
{
    /// <summary>
    /// Assembles the RichPresence from a Preset, extracted from MainForm.SetPresence (batch 5b).
    /// UI-free like PresenceHelpers: no settings writes, no message boxes, no resource strings,
    /// no client calls, no timers. The shell keeps every try/catch, MessageBox and SaveSettings;
    /// this class throws the same exceptions the original code threw, stamped (via Exception.Data)
    /// with the SetPresence phase they came from, so the shell can route them to the same error
    /// message boxes the original per-phase catch blocks showed. (The phases cannot be told apart
    /// by exception type alone: the same DiscordRPC setter exceptions - e.g. ArgumentException
    /// "Url must be a valid URI" - can come from the details/state URLs, the assets URLs and the
    /// button URLs, and the original shell showed a different box for each phase.)
    /// </summary>
    public static class PresenceBuilder
    {
        /// <summary>
        /// The SetPresence phase an exception thrown by <see cref="BuildRichPresence"/> came from.
        /// </summary>
        public enum FailurePhase
        {
            /// <summary>
            /// The rp.DetailsUrl/rp.StateUrl assignment (the original first try block;
            /// the shell shows the plain error box).
            /// </summary>
            DetailsStateUrls,

            /// <summary>
            /// The mp:external checks and the Assets assembly (the original second try block;
            /// the shell shows the image-URL error box for ArgumentExceptions and the plain one
            /// otherwise, and saves the settings afterwards like the original finally did).
            /// </summary>
            Assets,

            /// <summary>
            /// The buttons building (the original third try block; the shell shows the
            /// invalid-URL error box).
            /// </summary>
            Buttons
        }

        /// <summary>
        /// The Exception.Data key under which <see cref="BuildRichPresence"/> stamps the <see cref="FailurePhase"/>.
        /// </summary>
        const string PhaseDataKey = "CustomRPC.Core.PresenceBuilder.FailurePhase";

        /// <summary>
        /// Returns the phase an exception thrown by <see cref="BuildRichPresence"/> was stamped with,
        /// or null if the exception did not come from the builder. Unstamped exceptions (e.g. a null
        /// settings string hitting the Trim() calls) must not be handled by the shell's presence
        /// error boxes - the original code did not catch them either.
        /// </summary>
        public static FailurePhase? PhaseOf(Exception exception)
        {
            if (exception != null && exception.Data != null && exception.Data.Contains(PhaseDataKey))
                return (FailurePhase)exception.Data[PhaseDataKey];

            return null;
        }

        /// <summary>
        /// Builds the RichPresence from a preset, faithfully to MainForm.SetPresence: the URL-ish
        /// fields are trimmed, the RichPresence is assembled (the Party ID is "CustomRP" only when
        /// both party values are positive), the details/state URLs are processed and assigned, the
        /// image keys go through the mp:external 256-character limit check and the Discord CDN
        /// proxy, and the buttons are added when both their text and URL are non-empty.
        /// Timestamps are intentionally NOT built here: they need live shell state (the pickers,
        /// the connection/startup moments), so the shell assigns rp.Timestamps via
        /// PresenceHelpers.BuildTimestamps after this call, exactly as before.
        /// </summary>
        /// <param name="input">The preset to build from; it is left untouched.</param>
        /// <param name="detailsURLMax">Maximum length of the details URL (the shell passes textBoxDetailsURL.MaxLength).</param>
        /// <param name="stateURLMax">Maximum length of the state URL (the shell passes textBoxStateURL.MaxLength).</param>
        /// <param name="largeURLMax">Maximum length of the large image URL (the shell passes textBoxLargeURL.MaxLength).</param>
        /// <param name="smallURLMax">Maximum length of the small image URL (the shell passes textBoxSmallURL.MaxLength).</param>
        /// <param name="button1URLMax">Maximum length of the first button URL (the shell passes textBoxButton1URL.MaxLength).</param>
        /// <param name="button2URLMax">Maximum length of the second button URL (the shell passes textBoxButton2URL.MaxLength).</param>
        /// <returns>The assembled RichPresence and the normalized preset carrying the same fields
        /// SetPresence used to write back into the settings (the URL-ish fields trimmed and
        /// processed); the shell writes them back and saves.</returns>
        public static (RichPresence rp, Preset normalized) BuildRichPresence(Preset input,
            int detailsURLMax, int stateURLMax, int largeURLMax, int smallURLMax, int button1URLMax, int button2URLMax)
        {
            Preset p = input;

            p.DetailsURL = p.DetailsURL.Trim();
            p.StateURL = p.StateURL.Trim();
            p.LargeKey = p.LargeKey.Trim();
            p.LargeURL = p.LargeURL.Trim();
            p.SmallKey = p.SmallKey.Trim();
            p.SmallURL = p.SmallURL.Trim();
            p.Button1URL = p.Button1URL.Trim();
            p.Button2URL = p.Button2URL.Trim();

            var rp = new RichPresence()
            {
                Name = p.Name,
                Type = (ActivityType)p.Type,
                StatusDisplay = (StatusDisplayType)p.Display,
                Details = p.Details,
                State = p.State,
                Party = new Party()
                {
                    ID = (p.PartySize > 0 && p.PartyMax > 0) ? "CustomRP" : "",
                    Size = p.PartySize,
                    Max = p.PartyMax
                },
            };

            p.DetailsURL = PresenceHelpers.ProcessURL(p.DetailsURL, detailsURLMax);
            p.StateURL = PresenceHelpers.ProcessURL(p.StateURL, stateURLMax);

            try
            {
                rp.DetailsUrl = p.DetailsURL;
                rp.StateUrl = p.StateURL;
            }
            catch (Exception e)
            {
                e.Data[PhaseDataKey] = FailurePhase.DetailsStateUrls; // The shell shows the plain error box for this phase
                throw;
            }

            Uri tempUri;

            try
            {
                if (Uri.TryCreate(p.SmallKey, UriKind.Absolute, out tempUri))
                {
                    if (PresenceHelpers.IsMpExternalStringOverLimit(tempUri))
                        throw new ArgumentException("Small");

                    p.SmallKey = tempUri.AbsoluteUri.Replace(tempUri.Host, tempUri.IdnHost);
                }

                if (Uri.TryCreate(p.LargeKey, UriKind.Absolute, out tempUri))
                {
                    if (PresenceHelpers.IsMpExternalStringOverLimit(tempUri))
                        throw new ArgumentException("Large");

                    p.LargeKey = tempUri.AbsoluteUri.Replace(tempUri.Host, tempUri.IdnHost);
                }

                p.LargeURL = PresenceHelpers.ProcessURL(p.LargeURL, largeURLMax);
                p.SmallURL = PresenceHelpers.ProcessURL(p.SmallURL, smallURLMax);

                rp.Assets = new Assets()
                {
                    LargeImageKey = PresenceHelpers.Proxify(p.LargeKey),
                    LargeImageText = p.LargeText,
                    LargeImageUrl = p.LargeURL,
                    SmallImageKey = PresenceHelpers.Proxify(p.SmallKey),
                    SmallImageText = p.SmallText,
                    SmallImageUrl = p.SmallURL,
                };
            }
            catch (Exception e)
            {
                e.Data[PhaseDataKey] = FailurePhase.Assets; // The shell shows the image-URL error box for ArgumentExceptions, the plain one otherwise
                throw;
            }

            p.Button1URL = PresenceHelpers.ProcessURL(p.Button1URL, button1URLMax);
            p.Button2URL = PresenceHelpers.ProcessURL(p.Button2URL, button2URLMax);

            var buttons = new List<Button>();

            // This try block technically isn't necessary, except if you screw up URL field processing (ask me how I know)
            try
            {
                if (p.Button1Text != "" && p.Button1URL != "")
                    buttons.Add(new Button()
                    {
                        Label = p.Button1Text,
                        Url = p.Button1URL
                    });

                if (p.Button2Text != "" && p.Button2URL != "")
                    buttons.Add(new Button()
                    {
                        Label = p.Button2Text,
                        Url = p.Button2URL
                    });
            }
            catch (Exception e)
            {
                e.Data[PhaseDataKey] = FailurePhase.Buttons; // The shell shows the invalid-URL error box for this phase
                throw;
            }

            rp.Buttons = buttons.ToArray();

            return (rp, p);
        }
    }
}
