using System;
using CustomRPC.Core;
using DiscordRPC;
using Xunit;

namespace CustomRPC.Core.Tests
{
    /// <summary>
    /// Behavior pins for the presence helpers extracted verbatim from MainForm.SetPresence
    /// (batch 5a): URL fixing, the Discord proxy rewrite, the mp:external 256-character
    /// limit, the ZWS no-break-space rule, the party clamp and the live timestamp switch.
    /// The disabled 2002-bump block inside the original Custom timestamp case is
    /// commented-out dead code and is deliberately NOT pinned (live paths only).
    /// </summary>
    public class PresenceHelpersTests
    {
        // --- ProcessURL ---

        [Theory]
        [InlineData("example.com/x", "https://example.com/x")]              // no scheme -> https prefix
        [InlineData("customrp.xyz", "https://customrp.xyz/")]               // bare host: Uri adds the trailing slash
        [InlineData("ftp://example.com/x", "ftp://example.com/x")]          // scheme already present - kept
        public void ProcessURL_NoScheme_GetsHttpsPrefix(string input, string expected)
        {
            Assert.Equal(expected, PresenceHelpers.ProcessURL(input, 128));
        }

        [Fact]
        public void ProcessURL_ClampsToMaxLengthExactly()
        {
            var url = "https://example.com/abcdefghijklmnopqrstuvwxyz";

            Assert.Equal("https://example.com/abcdefghij", PresenceHelpers.ProcessURL(url, 30)); // first 30 chars
            Assert.Equal("https://ex", PresenceHelpers.ProcessURL(url, 10));                     // first 10 chars
            Assert.Equal(url, PresenceHelpers.ProcessURL(url, url.Length));                      // exactly fitting
        }

        [Fact]
        public void ProcessURL_ReplacesHostWithIdnHost()
        {
            // Host is the Unicode form, IdnHost the punycode one; AbsoluteUri already carries
            // punycode, so the verbatim Replace(Host, IdnHost) is a no-op here - the output
            // stays the DNS-safe punycode form either way.
            Assert.Equal("https://xn--rksmrgs-5wao1o.jp/p", PresenceHelpers.ProcessURL("https://r\u00E4ksm\u00F6rg\u00E5s.jp/p", 128));
        }

        [Fact]
        public void ProcessURL_EmptyOrNull_ReturnsInputUnchanged()
        {
            Assert.Equal("", PresenceHelpers.ProcessURL("", 128));
            Assert.Null(PresenceHelpers.ProcessURL(null, 128));
        }

        [Fact]
        public void ProcessURL_InvalidUri_TryCreateFalse_PassesThroughClamped()
        {
            // "http://" alone fails Uri.TryCreate(UriKind.Absolute), so the original string is
            // returned as-is - still clamped by the final Substring, mirroring the code path.
            Assert.Equal("http://", PresenceHelpers.ProcessURL("http://", 128));
            Assert.Equal("htt", PresenceHelpers.ProcessURL("http://", 3));
        }

        [Fact]
        public void ProcessURL_ParsableSingleLabelHost_AbsoluteUriNormalizationAddsTrailingSlash()
        {
            var url = "http://" + new string('a', 32); // parses fine (single-label host)

            Assert.Equal(url + "/", PresenceHelpers.ProcessURL(url, 128));
        }

        // --- Proxify ---

        [Theory]
        [InlineData("https://cdn.discordapp.com/attachments/1/a.png", "https://customrp.xyz/proxy/attachments/1/a.png")]
        [InlineData("https://cdn.discordapp.net/attachments/1/b.png", "https://customrp.xyz/proxy/attachments/1/b.png")]
        [InlineData("https://media.discordapp.com/attachments/1/c.png", "https://customrp.xyz/proxy/attachments/1/c.png")]
        [InlineData("https://media.discordapp.net/attachments/1/d.png", "https://customrp.xyz/proxy/attachments/1/d.png")]
        public void Proxify_DiscordCdnAndMediaUrls_GoThroughProxy(string input, string expected)
        {
            Assert.Equal(expected, PresenceHelpers.Proxify(input));
        }

        [Theory]
        [InlineData("an_image_key")]                        // plain key - untouched
        [InlineData("https://example.com/x.png")]           // non-discord host - untouched
        [InlineData("https://cdn.discordapp.org/x.png")]    // .org is not covered by the regex
        public void Proxify_NonMatchingKeys_Untouched(string input)
        {
            Assert.Equal(input, PresenceHelpers.Proxify(input));
        }

        [Fact]
        public void Proxify_Null_ReturnsNull()
        {
            Assert.Null(PresenceHelpers.Proxify(null));
        }

        // --- IsMpExternalStringOverLimit ---

        [Fact]
        public void IsMpExternalStringOverLimit_ShortUrl_IsNotOver()
        {
            Assert.False(PresenceHelpers.IsMpExternalStringOverLimit(new Uri("https://cdn.discordapp.com/attachments/1/2/3/a.png")));
        }

        [Fact]
        public void IsMpExternalStringOverLimit_LongEscapedQuery_IsOver()
        {
            // EscapeDataString escapes ?/= in the query, inflating the length well past the limit
            var uri = new Uri("https://media.discordapp.net/attachments/1/2/3/b.png?ex=123&is=456&hm=789&x=" + new string('a', 250));

            Assert.True(PresenceHelpers.IsMpExternalStringOverLimit(uri));
        }

        [Fact]
        public void IsMpExternalStringOverLimit_Exactly256Characters_IsNotOver()
        {
            // Only >256 counts: this string is exactly 256 characters long (44-char joke
            // placeholder included), so it passes.
            var uri = new Uri("https://cdn.discordapp.com/attachments/1/2/3/c.png?x=" + new string('a', 144));

            Assert.False(PresenceHelpers.IsMpExternalStringOverLimit(uri));
        }

        [Fact]
        public void IsMpExternalStringOverLimit_257Characters_IsOver()
        {
            var uri = new Uri("https://cdn.discordapp.com/attachments/1/2/3/c.png?x=" + new string('a', 145));

            Assert.True(PresenceHelpers.IsMpExternalStringOverLimit(uri));
        }

        [Fact]
        public void IsMpExternalStringOverLimit_MediaHostCountedAsCdn()
        {
            // media.discordapp.net is counted as cdn.discordapp.com (2 chars shorter): the string
            // is 255 chars (not over). Without the mapping it would be 257 (over) - so this also
            // pins the host mapping itself.
            var uri = new Uri("https://media.discordapp.net/attachments/1/2/3/d.png?x=" + new string('a', 143));

            Assert.False(PresenceHelpers.IsMpExternalStringOverLimit(uri));
        }

        // --- ApplyZwsRule ---

        [Fact]
        public void ApplyZwsRule_LeadingNbsp_WithRoomForOneMoreChar_PrependsZws()
        {
            // Verbatim rule: ZWS is inserted at index 0 - in front of the leading no-break space
            Assert.Equal("\u200B\u00A0hello", PresenceHelpers.ApplyZwsRule("\u00A0hello", 128));
        }

        [Fact]
        public void ApplyZwsRule_LeadingDoubleNbsp_AtMaxLength_ReplacesFirstNbsp()
        {
            // Length == maxLength: no room to insert, but the text starts with two NBSPs ->
            // the first one is replaced with the ZWS (length stays the same).
            var text = "\u00A0\u00A0" + new string('a', 126);   // 128 chars
            var expected = "\u200B\u00A0" + new string('a', 126);

            Assert.Equal(expected, PresenceHelpers.ApplyZwsRule(text, 128));
        }

        [Fact]
        public void ApplyZwsRule_PlainTextOrEmpty_Untouched()
        {
            Assert.Equal("hello", PresenceHelpers.ApplyZwsRule("hello", 128));
            Assert.Equal("", PresenceHelpers.ApplyZwsRule("", 128));
        }

        [Fact]
        public void ApplyZwsRule_SingleLeadingNbsp_OverLimit_Untouched()
        {
            // The replace branch needs TWO leading NBSPs; a single one stays as-is
            var text = "\u00A0" + new string('a', 200);

            Assert.Equal(text, PresenceHelpers.ApplyZwsRule(text, 128));
        }

        // --- ClampParty ---

        [Fact]
        public void ClampParty_RaisesMaxToSizeOnlyWhenSizeIsGreater()
        {
            Assert.Equal((5m, 5m), PresenceHelpers.ClampParty(5m, 3m)); // size > max -> max raised
            Assert.Equal((3m, 3m), PresenceHelpers.ClampParty(3m, 3m)); // equal -> untouched
            Assert.Equal((2m, 9m), PresenceHelpers.ClampParty(2m, 9m)); // size < max -> untouched
            Assert.Equal((0m, 0m), PresenceHelpers.ClampParty(0m, 0m));
        }

        // --- BuildTimestamps ---

        [Fact]
        public void BuildTimestamps_SinceLastConnection_UsesConnectedAt()
        {
            var connectedAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

            var ts = PresenceHelpers.BuildTimestamps(TimestampType.SinceLastConnection, connectedAt, null, default, default, false);

            Assert.Equal(connectedAt, ts.Start.Value);
            Assert.Null(ts.End);
        }

        [Fact]
        public void BuildTimestamps_SinceStartup_UsesStartedAt()
        {
            var startedAt = new DateTime(2026, 6, 7, 8, 9, 10, DateTimeKind.Utc);

            var ts = PresenceHelpers.BuildTimestamps(TimestampType.SinceStartup, null, startedAt, default, default, false);

            Assert.Equal(startedAt, ts.Start.Value);
            Assert.Null(ts.End);
        }

        [Fact]
        public void BuildTimestamps_SincePresenceUpdate_IsNow()
        {
            // Timestamps.Now reads the clock at call time, so exact equality is not possible -
            // pinned with a +/-5s window (the call takes milliseconds) and the UTC kind.
            var before = DateTime.UtcNow;
            var ts = PresenceHelpers.BuildTimestamps(TimestampType.SincePresenceUpdate, null, null, default, default, false);
            var after = DateTime.UtcNow;

            Assert.InRange(ts.Start.Value.Ticks, before.AddSeconds(-5).Ticks, after.AddSeconds(5).Ticks);
            Assert.Equal(DateTimeKind.Utc, ts.Start.Value.Kind);
            Assert.Null(ts.End);
        }

        [Fact]
        public void BuildTimestamps_LocalTime_IsUtcNowMinusLocalTimeOfDay()
        {
            // Timezone-dependent live expression (UtcNow - local H/M/S): pinned self-relative,
            // like the batch-2 Kind=Local round-trip test. Within one local day the value is
            // constant, so evaluating the same expression around the call gives a tight window;
            // the +/-2s slack absorbs the ms-level read drift (and a local-midnight straddle
            // just widens the [before, after] range, which the assertion tolerates).
            var before = DateTime.UtcNow.Subtract(new TimeSpan(DateTime.Now.Hour, DateTime.Now.Minute, DateTime.Now.Second));
            var ts = PresenceHelpers.BuildTimestamps(TimestampType.LocalTime, null, null, default, default, false);
            var after = DateTime.UtcNow.Subtract(new TimeSpan(DateTime.Now.Hour, DateTime.Now.Minute, DateTime.Now.Second));

            var min = before < after ? before : after;
            var max = before < after ? after : before;

            Assert.InRange(ts.Start.Value.Ticks, min.AddSeconds(-2).Ticks, max.AddSeconds(2).Ticks);
            Assert.Equal(DateTimeKind.Utc, ts.Start.Value.Kind);
            Assert.Null(ts.End);
        }

        [Fact]
        public void BuildTimestamps_Custom_WithEnd_ReturnsBoth()
        {
            // Kind=Utc inputs keep ToUniversalTime() a no-op, so the test stays TZ-independent
            var start = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            var end = new DateTime(2020, 1, 2, 4, 4, 5, DateTimeKind.Utc);

            var ts = PresenceHelpers.BuildTimestamps(TimestampType.Custom, null, null, start, end, true);

            Assert.Equal(start, ts.Start.Value);
            Assert.Equal(end, ts.End.Value);
        }

        [Fact]
        public void BuildTimestamps_Custom_NoEnd_PastStart_ReturnsStartOnly()
        {
            var start = new DateTime(2000, 1, 2, 3, 4, 5, DateTimeKind.Utc); // always in the past

            var ts = PresenceHelpers.BuildTimestamps(TimestampType.Custom, null, null, start, default, false);

            Assert.Equal(start, ts.Start.Value);
            Assert.Null(ts.End);
        }

        [Fact]
        public void BuildTimestamps_Custom_NoEnd_FutureStart_UsesNowAsStart()
        {
            // start >= UtcNow -> the live "until" form: Timestamps(now, start). The "now" part
            // is read at call time, so it gets the +/-5s window; the end part is exact.
            var start = DateTime.UtcNow.AddHours(1);
            var before = DateTime.UtcNow;

            var ts = PresenceHelpers.BuildTimestamps(TimestampType.Custom, null, null, start, default, false);

            Assert.InRange(ts.Start.Value.Ticks, before.AddSeconds(-5).Ticks, DateTime.UtcNow.AddSeconds(5).Ticks);
            Assert.Equal(DateTimeKind.Utc, ts.Start.Value.Kind);
            Assert.Equal(start, ts.End.Value);
        }

        [Fact]
        public void BuildTimestamps_UnknownType_ReturnsNull()
        {
            // The original switch has no default case: an unknown value left rp.Timestamps
            // unset (and it was null at that point), so the helper returns null.
            Assert.Null(PresenceHelpers.BuildTimestamps((TimestampType)999, null, null, default, default, false));
        }
    }
}
