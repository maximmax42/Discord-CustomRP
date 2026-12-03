using System;
using System.Text.RegularExpressions;
using DiscordRPC;

namespace CustomRPC.Core
{
    /// <summary>
    /// Pure presence-building helpers extracted from MainForm.SetPresence (batch 5a).
    /// Everything here must stay UI-free: no controls, no timers, no message boxes -
    /// the WinForms shell reads the controls, applies the results to its settings and
    /// keeps all error reporting and side effects on its side.
    /// </summary>
    public static class PresenceHelpers
    {
        /// <summary>
        /// Unicode character "No-Break Space" (" ").
        /// </summary>
        const string U00A0 = "\u00A0";

        /// <summary>
        /// Unicode character "Zero-Width Space" (invisible).
        /// </summary>
        const string U200B = "\u200B";

        /// <summary>
        /// The ZWS no-break-space rule from the details/state textboxes: when the text starts
        /// with a no-break space and has room for one more character, a zero-width space is
        /// inserted at index 0 (in front of the no-break space); when it doesn't fit but starts
        /// with two no-break spaces, the first one is replaced with the zero-width space.
        /// </summary>
        /// <param name="text">The textbox text to transform.</param>
        /// <param name="maxLength">The textbox MaxLength the text must fit into.</param>
        /// <returns>The transformed text (the shell writes it back to the textbox).</returns>
        public static string ApplyZwsRule(string text, int maxLength)
        {
            // Add ZWS character if the text starts a no-break space character
            if (text.StartsWith(U00A0) && text.Length < maxLength)
                return text.Insert(0, U200B);
            // In case it doesn't fit but there's at least 2 space symbols, we can replace one of them with the zws
            else if (text.StartsWith(U00A0 + U00A0))
                return U200B + text.Substring(1);
            // In case it still doesn't fit, why would you even use spaces then, 128 characters is a long string

            return text;
        }

        /// <summary>
        /// Clamps the party size: if the size is greater than the max, the max is raised to
        /// the size. The pair is returned for the shell to write back to its settings.
        /// </summary>
        /// <param name="partySize">The party size value.</param>
        /// <param name="partyMax">The party max value.</param>
        /// <returns>The clamped (partySize, partyMax) pair.</returns>
        public static (decimal partySize, decimal partyMax) ClampParty(decimal partySize, decimal partyMax)
        {
            if (partySize > partyMax)
                partyMax = partySize;

            return (partySize, partyMax);
        }

        /// <summary>
        /// Fixes up a URL field: prefixes https:// when the scheme is missing, replaces the
        /// host with its IDN form (Host -> IdnHost) on parse success, and clamps the result
        /// to maxLength. Unparsable URLs pass through as-is (still clamped) - both the
        /// TryCreate false result and (per the original comment) its rare throw are swallowed.
        /// </summary>
        /// <param name="url">The URL to process (may be null or empty).</param>
        /// <param name="maxLength">Maximum length of the resulting URL.</param>
        /// <returns>The processed URL, clamped to <paramref name="maxLength"/>.</returns>
        public static string ProcessURL(string url, int maxLength)
        {
            if (string.IsNullOrEmpty(url))
                return url;

            if (!url.Contains("://"))
                url = "https://" + url;

            try
            {
                if (Uri.TryCreate(url, UriKind.Absolute, out Uri tempUri))
                    url = tempUri.AbsoluteUri.Replace(tempUri.Host, tempUri.IdnHost);
            }
            catch
            {
                // Sometimes TryCreate throws errors, even when it's not supposed to, so we can just let it fail quietly
            }

            return url.Substring(0, Math.Min(maxLength, url.Length));
        }

        /// <summary>
        /// Rewrites Discord CDN/media image URLs to go through the customrp.xyz proxy.
        /// Non-matching keys (plain image keys, other hosts, null) pass through untouched.
        /// </summary>
        /// <param name="key">The image key/URL to proxify (may be null).</param>
        /// <returns>The proxified key.</returns>
        public static string Proxify(string key)
        {
            if (key != null)
                return Regex.Replace(key, @"//((cdn)|(media))\.discordapp\.((com)|(net))/", "//customrp.xyz/proxy/");

            return key;
        }

        // Thank you Discord, very cool
        /// <summary>
        /// Checks whether the mp:external image URL string that would be sent to the RPC
        /// exceeds Discord's 256-character limit. media.discordapp.net hosts are counted
        /// as cdn.discordapp.com, and the escaped query inflates the length.
        /// </summary>
        /// <param name="uri">The absolute image URL as parsed by the shell.</param>
        /// <returns><see langword="True"/> if the string would be over the limit.</returns>
        public static bool IsMpExternalStringOverLimit(Uri uri)
        {
            return $"mp:external/43 characters that probably represent an id/{Uri.EscapeDataString(uri.Query)}/{uri.Scheme}/{(uri.IdnHost == "media.discordapp.net" ? "cdn.discordapp.com" : uri.IdnHost)}{uri.AbsolutePath}".Length > 256;
        }

        /// <summary>
        /// Builds the DiscordRPC Timestamps for the given timestamp type - the live switch
        /// logic from MainForm.SetPresence. The shell reads the controls (pickers, checkbox)
        /// and passes the values in; the localTimeTimer.Interval side effect stays in the
        /// shell, so this helper must never touch timers.
        /// </summary>
        /// <param name="type">The selected timestamp type.</param>
        /// <param name="connectedAt">The last connection timestamp (SinceLastConnection).</param>
        /// <param name="startedAt">The app startup timestamp (SinceStartup).</param>
        /// <param name="customStart">The raw start picker value; converted with ToUniversalTime() inside the Custom case, as in the original.</param>
        /// <param name="customEnd">The raw end picker value; converted with ToUniversalTime() inside the Custom case, as in the original.</param>
        /// <param name="endEnabled">The end-timestamp checkbox state (Custom).</param>
        /// <returns>The Timestamps to assign to rp.Timestamps, or null for an unknown type (the original switch left rp.Timestamps unset then).</returns>
        public static Timestamps BuildTimestamps(TimestampType type, DateTime? connectedAt, DateTime? startedAt, DateTime customStart, DateTime customEnd, bool endEnabled)
        {
            switch (type)
            {
                case TimestampType.SinceLastConnection: return new Timestamps(connectedAt.Value);
                case TimestampType.SinceStartup: return new Timestamps(startedAt.Value);
                case TimestampType.SincePresenceUpdate: return Timestamps.Now;
                case TimestampType.LocalTime:
                    return new Timestamps(DateTime.UtcNow.Subtract(new TimeSpan(DateTime.Now.Hour, DateTime.Now.Minute, DateTime.Now.Second)));
                case TimestampType.Custom:
                    DateTime customTimestampStart = customStart.ToUniversalTime();
                    DateTime customTimestampEnd = customEnd.ToUniversalTime();
                    if (endEnabled)
                        return new Timestamps(customTimestampStart, customTimestampEnd);
                    else
                        return customTimestampStart.CompareTo(DateTime.UtcNow) < 0
                            ? new Timestamps(customTimestampStart) : new Timestamps(DateTime.UtcNow, customTimestampStart);
            }

            return null;
        }
    }
}
