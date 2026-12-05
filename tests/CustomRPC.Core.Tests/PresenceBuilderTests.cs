using System;
using CustomRPC.Core;
using DiscordRPC;
using DiscordRPC.Exceptions;
using Xunit;

namespace CustomRPC.Core.Tests
{
    /// <summary>
    /// Behavior pins for the RichPresence assembly extracted from MainForm.SetPresence
    /// (batch 5b): the Party ID rule, the URL normalization + assignment, the mp:external
    /// limit checks, the assets assembly and the buttons building. The default maxes used
    /// here (256 for the URL fields, 512 for the button URLs) mirror the shell's resx
    /// MaxLengths so the pins exercise the production lengths.
    /// Some pins encode the VENDORED DiscordRPC.dll's own setter behavior ("" -> null,
    /// string trimming, the 256/256/128/512/31 limits) rather than app logic — re-audit
    /// those against the NuGet package when the vendored-DLL swap (Task 5) happens,
    /// instead of treating a failure there as a bug in this suite.
    /// </summary>
    public class PresenceBuilderTests
    {
        /// <summary>A preset with every string field empty (like the app's first run) - builds without throwing.</summary>
        static Preset EmptyPreset()
        {
            return new Preset
            {
                ID = "",
                Name = "",
                Details = "",
                DetailsURL = "",
                State = "",
                StateURL = "",
                LargeKey = "",
                LargeText = "",
                LargeURL = "",
                SmallKey = "",
                SmallText = "",
                SmallURL = "",
                Button1Text = "",
                Button1URL = "",
                Button2Text = "",
                Button2URL = "",
            };
        }

        /// <summary>Builds with the production MaxLengths (URL fields 256, button URLs 512).</summary>
        static (RichPresence rp, Preset normalized) Build(Preset preset)
        {
            return PresenceBuilder.BuildRichPresence(preset, 256, 256, 256, 256, 512, 512);
        }

        // --- Party ID rule ---

        [Theory]
        [InlineData(5, 0, null)]
        [InlineData(0, 5, null)]
        [InlineData(5, 5, "CustomRP")]
        [InlineData(0, 0, null)]
        [InlineData(-3, 5, null)] // strictly greater than zero, not greater-or-equal
        public void Party_ID_IsCustomRP_OnlyWhenBothSizeAndMaxArePositive(int size, int max, string expectedID)
        {
            var preset = EmptyPreset();
            preset.PartySize = size;
            preset.PartyMax = max;

            var (rp, _) = Build(preset);

            // The builder assigns "CustomRP" or "" exactly like the original code; the DiscordRPC
            // Party.ID setter then normalizes the empty string to null (same as the shell saw)
            Assert.Equal(expectedID, rp.Party.ID);
            Assert.Equal(size, rp.Party.Size); // the ints pass through (the decimal->int cast happened in the shell's GetPreset)
            Assert.Equal(max, rp.Party.Max);
        }

        // --- Base fields ---

        [Fact]
        public void RichPresence_Fields_AreTakenFromThePreset()
        {
            var preset = EmptyPreset();
            preset.Name = "CustomRP";
            preset.Type = 0;    // ActivityType.Playing
            preset.Display = 1; // StatusDisplayType.State
            preset.Details = "details";
            preset.State = "state";

            var (rp, _) = Build(preset);

            Assert.Equal("CustomRP", rp.Name);
            Assert.Equal(ActivityType.Playing, rp.Type);
            Assert.Equal(StatusDisplayType.State, rp.StatusDisplay);
            Assert.Equal("details", rp.Details);
            Assert.Equal("state", rp.State);
        }

        // --- URL processing + assignment ---

        [Theory]
        [InlineData("example.com/x", "https://example.com/x")]        // no scheme -> https prefix
        [InlineData("customrp.xyz", "https://customrp.xyz/")]         // bare host: Uri adds the trailing slash
        [InlineData("https://example.com/d", "https://example.com/d")] // already a valid URL - unchanged
        public void DetailsURL_IsProcessed_AndTheProcessedValueIsAssigned(string input, string expected)
        {
            var preset = EmptyPreset();
            preset.DetailsURL = input;

            var (rp, normalized) = Build(preset);

            Assert.Equal(expected, normalized.DetailsURL);
            Assert.Equal(expected, rp.DetailsUrl);
        }

        [Fact]
        public void DetailsURL_HostIsReplacedWithIdnHost()
        {
            // Same net48/net10-safe domain as the PresenceHelpersTests ProcessURL pin
            var preset = EmptyPreset();
            preset.DetailsURL = "https://r\u00E4ksm\u00F6rg\u00E5s.jp/p";

            var (rp, normalized) = Build(preset);

            Assert.Equal("https://xn--rksmrgs-5wao1o.jp/p", normalized.DetailsURL);
            Assert.Equal(normalized.DetailsURL, rp.DetailsUrl);
        }

        [Fact]
        public void URL_Fields_AreClampedToTheirOwnPassedMaxLengths()
        {
            var preset = EmptyPreset();
            var longUrl = "https://" + new string('a', 60); // parses fine, 69 chars with the trailing slash
            preset.DetailsURL = longUrl;
            preset.StateURL = longUrl;
            preset.LargeURL = longUrl;
            preset.SmallURL = longUrl;
            preset.Button1Text = "b1"; // texts needed for the buttons to be built
            preset.Button2Text = "b2";
            preset.Button1URL = longUrl;
            preset.Button2URL = longUrl;

            var (rp, normalized) = PresenceBuilder.BuildRichPresence(preset, 30, 31, 32, 33, 34, 35);

            Assert.Equal(30, normalized.DetailsURL.Length);
            Assert.Equal(31, normalized.StateURL.Length);
            Assert.Equal(32, normalized.LargeURL.Length);
            Assert.Equal(33, normalized.SmallURL.Length);
            Assert.Equal(34, normalized.Button1URL.Length);
            Assert.Equal(35, normalized.Button2URL.Length);

            // The same processed values land on the presence
            Assert.Equal(normalized.DetailsURL, rp.DetailsUrl);
            Assert.Equal(normalized.StateURL, rp.StateUrl);
            Assert.Equal(normalized.LargeURL, rp.Assets.LargeImageUrl);
            Assert.Equal(normalized.SmallURL, rp.Assets.SmallImageUrl);
            Assert.Equal(normalized.Button1URL, rp.Buttons[0].Url);
            Assert.Equal(normalized.Button2URL, rp.Buttons[1].Url);
        }

        [Fact]
        public void URLish_Fields_AreTrimmed_TextFields_AreNot()
        {
            var preset = EmptyPreset();
            preset.DetailsURL = "  https://example.com  ";
            preset.StateURL = " customrp.xyz ";
            preset.LargeKey = " key ";
            preset.LargeURL = " https://example.com/l ";
            preset.SmallKey = " skey ";
            preset.SmallURL = " https://example.com/s ";
            preset.Button1Text = " one ";
            preset.Button1URL = " https://example.com/b1 ";
            preset.Button2Text = " two ";
            preset.Button2URL = " https://example.com/b2 ";
            preset.Name = "  name  ";
            preset.Details = "  details  ";
            preset.State = "  state  ";
            preset.LargeText = "  large  ";
            preset.SmallText = "  small  ";

            var (rp, normalized) = Build(preset);

            Assert.Equal("https://example.com/", normalized.DetailsURL);
            Assert.Equal("https://customrp.xyz/", normalized.StateURL);
            Assert.Equal("key", normalized.LargeKey);
            Assert.Equal("https://example.com/l", normalized.LargeURL);
            Assert.Equal("skey", normalized.SmallKey);
            Assert.Equal("https://example.com/s", normalized.SmallURL);
            Assert.Equal("https://example.com/b1", normalized.Button1URL);
            Assert.Equal("https://example.com/b2", normalized.Button2URL);

            // Only the URL-ish fields are trimmed - the text fields keep their spaces,
            // on the normalized preset and on the presence alike
            Assert.Equal("  name  ", normalized.Name);
            Assert.Equal("  details  ", normalized.Details);
            Assert.Equal("  state  ", normalized.State);
            Assert.Equal("  large  ", normalized.LargeText);
            Assert.Equal("  small  ", normalized.SmallText);
            Assert.Equal(" one ", normalized.Button1Text);
            Assert.Equal(" two ", normalized.Button2Text);

            // The DiscordRPC setters trim every string they are given (Name, Details, State,
            // asset texts/keys, button labels) - the original code saw the same trimmed values;
            // the normalized Preset above keeps them raw, which is the write-back contract
            Assert.Equal("name", rp.Name);
            Assert.Equal("details", rp.Details);
            Assert.Equal("state", rp.State);
            Assert.Equal("large", rp.Assets.LargeImageText);
            Assert.Equal("small", rp.Assets.SmallImageText);
            Assert.Equal("one", rp.Buttons[0].Label);
            Assert.Equal("two", rp.Buttons[1].Label);
        }

        [Fact]
        public void EmptyPreset_BuildsClean_AndEmptyFieldsStayEmpty()
        {
            var (rp, normalized) = Build(EmptyPreset());

            Assert.Equal("", normalized.DetailsURL);
            // The DiscordRPC setters normalize an assigned "" to null - the original code produced
            // the same nulls (it made the same assignments), so that is the faithful expectation
            Assert.Null(rp.DetailsUrl);
            Assert.Null(rp.StateUrl);
            Assert.Null(rp.Assets.LargeImageKey);
            Assert.Null(rp.Assets.LargeImageUrl);
            Assert.Null(rp.Assets.SmallImageKey);
            Assert.Null(rp.Assets.SmallImageUrl);
            Assert.Empty(rp.Buttons);
            Assert.Null(rp.Timestamps); // timestamps are built by the shell, never by the builder
        }

        // --- mp:external checks ---

        [Fact]
        public void SmallKey_MpExternalOverLimit_ThrowsArgumentExceptionNamedSmall()
        {
            var preset = EmptyPreset();
            preset.SmallKey = "https://media.discordapp.net/attachments/1/2/3/b.png?ex=123&is=456&hm=789&x=" + new string('a', 250);

            var ex = Assert.Throws<ArgumentException>(() => Build(preset));

            Assert.Equal("Small", ex.Message);
            Assert.Equal(PresenceBuilder.FailurePhase.Assets, PresenceBuilder.PhaseOf(ex));
        }

        [Fact]
        public void LargeKey_MpExternalOverLimit_ThrowsArgumentExceptionNamedLarge()
        {
            var preset = EmptyPreset();
            preset.LargeKey = "https://media.discordapp.net/attachments/1/2/3/b.png?ex=123&is=456&hm=789&x=" + new string('a', 250);

            var ex = Assert.Throws<ArgumentException>(() => Build(preset));

            Assert.Equal("Large", ex.Message);
            Assert.Equal(PresenceBuilder.FailurePhase.Assets, PresenceBuilder.PhaseOf(ex));
        }

        // --- Assets ---

        [Fact]
        public void Assets_KeysProxified_TextsAndUrlsAsGiven()
        {
            var preset = EmptyPreset();
            preset.LargeKey = "https://media.discordapp.net/attachments/1/m.png"; // media.discordapp.net is proxified too
            preset.LargeText = "Large";
            preset.LargeURL = "example.com/l"; // no scheme yet - ProcessURL adds it
            preset.SmallKey = "small_key";     // plain key - untouched by the mp: check and by Proxify
            preset.SmallText = "Small";
            preset.SmallURL = "https://example.com/s";

            var (rp, _) = Build(preset);

            Assert.Equal("https://customrp.xyz/proxy/attachments/1/m.png", rp.Assets.LargeImageKey);
            Assert.Equal("Large", rp.Assets.LargeImageText);
            Assert.Equal("https://example.com/l", rp.Assets.LargeImageUrl);
            Assert.Equal("small_key", rp.Assets.SmallImageKey);
            Assert.Equal("Small", rp.Assets.SmallImageText);
            Assert.Equal("https://example.com/s", rp.Assets.SmallImageUrl);
        }

        [Fact]
        public void KeyURLs_AreIdnNormalized_BeforeProxify()
        {
            // An absolute-URI key gets the Host -> IdnHost replacement (not over the mp: limit),
            // then Proxify - non-discord hosts pass through unchanged
            var preset = EmptyPreset();
            preset.LargeKey = "https://r\u00E4ksm\u00F6rg\u00E5s.jp/p.png";

            var (rp, normalized) = Build(preset);

            Assert.Equal("https://xn--rksmrgs-5wao1o.jp/p.png", normalized.LargeKey);
            Assert.Equal("https://xn--rksmrgs-5wao1o.jp/p.png", rp.Assets.LargeImageKey);
        }

        [Fact]
        public void DiscordCdnKey_IsProxified_PlainKeyUntouched()
        {
            var preset = EmptyPreset();
            preset.LargeKey = "https://cdn.discordapp.com/attachments/1/a.png";
            preset.SmallKey = "plain_key";

            var (rp, normalized) = Build(preset);

            Assert.Equal("https://cdn.discordapp.com/attachments/1/a.png", normalized.LargeKey); // under the mp: limit - unchanged
            Assert.Equal("https://customrp.xyz/proxy/attachments/1/a.png", rp.Assets.LargeImageKey);
            Assert.Equal("plain_key", normalized.SmallKey);
            Assert.Equal("plain_key", rp.Assets.SmallImageKey);
        }

        // --- Buttons ---

        [Fact]
        public void Buttons_BothAdded_InOrder_WhenTextAndUrlNonEmpty()
        {
            var preset = EmptyPreset();
            preset.Button1Text = "One";
            preset.Button1URL = "https://example.com/1";
            preset.Button2Text = "Two";
            preset.Button2URL = "https://example.com/2";

            var (rp, _) = Build(preset);

            Assert.Equal(2, rp.Buttons.Length);
            Assert.Equal("One", rp.Buttons[0].Label);
            Assert.Equal("https://example.com/1", rp.Buttons[0].Url);
            Assert.Equal("Two", rp.Buttons[1].Label);
            Assert.Equal("https://example.com/2", rp.Buttons[1].Url);
        }

        [Fact]
        public void Buttons_MissingTextOrUrl_NotAdded()
        {
            var preset = EmptyPreset();
            preset.Button1Text = "One";                  // no URL -> skipped
            preset.Button2URL = "https://example.com/2"; // no text -> skipped

            var (rp, _) = Build(preset);

            Assert.Empty(rp.Buttons);
        }

        [Fact]
        public void Buttons_OnlyTheCompleteOneIsAdded_ButItsUrlIsStillProcessed()
        {
            var preset = EmptyPreset();
            preset.Button1Text = "";                     // button 1 skipped (empty text)...
            preset.Button1URL = " example.com/b1 ";      // ...but its URL is still processed and normalized
            preset.Button2Text = "Two";
            preset.Button2URL = "https://example.com/2";

            var (rp, normalized) = Build(preset);

            Assert.Single(rp.Buttons);
            Assert.Equal("Two", rp.Buttons[0].Label);
            Assert.Equal("https://example.com/b1", normalized.Button1URL);
        }

        // --- Exceptions propagate with the original types/messages, stamped with the phase ---

        [Fact]
        public void InvalidDetailsURL_ThrowsTheVerbatimSetterException_ForTheDetailsStatePhase()
        {
            // "http://" alone fails Uri.TryCreate inside ProcessURL and passes through clamped,
            // then the RichPresence.DetailsUrl setter rejects it - this is why the original
            // code wrapped the assignment in a try/catch
            var preset = EmptyPreset();
            preset.DetailsURL = "http://";

            var ex = Assert.Throws<ArgumentException>(() => Build(preset));

            Assert.Equal("Url must be a valid URI", ex.Message);
            Assert.Equal(PresenceBuilder.FailurePhase.DetailsStateUrls, PresenceBuilder.PhaseOf(ex));
        }

        [Fact]
        public void InvalidStateURL_ThrowsTheVerbatimSetterException_ForTheDetailsStatePhase()
        {
            var preset = EmptyPreset();
            preset.StateURL = "http://";

            var ex = Assert.Throws<ArgumentException>(() => Build(preset));

            Assert.Equal("Url must be a valid URI", ex.Message);
            Assert.Equal(PresenceBuilder.FailurePhase.DetailsStateUrls, PresenceBuilder.PhaseOf(ex));
        }

        [Fact]
        public void InvalidLargeURL_ThrowsFromTheAssetsPhase()
        {
            // Same ArgumentException type/message as the details/state phase - which is exactly
            // why the builder stamps the phase for the shell's per-phase catch blocks
            var preset = EmptyPreset();
            preset.LargeURL = "http://";

            var ex = Assert.Throws<ArgumentException>(() => Build(preset));

            Assert.Equal("Url must be a valid URI", ex.Message);
            Assert.Equal(PresenceBuilder.FailurePhase.Assets, PresenceBuilder.PhaseOf(ex));
        }

        [Fact]
        public void OversizedLargeText_ThrowsStringOutOfRangeException_FromTheAssetsPhase()
        {
            // Not an ArgumentException - the shell routes it to the plain error box, like the
            // original catch's else branch. Reachable via preset import: programmatic Text
            // assignment ignores the textbox MaxLength of 128.
            var preset = EmptyPreset();
            preset.LargeText = new string('a', 129);

            var ex = Assert.Throws<StringOutOfRangeException>(() => Build(preset));

            Assert.Equal(PresenceBuilder.FailurePhase.Assets, PresenceBuilder.PhaseOf(ex));
        }

        [Fact]
        public void OversizedButtonLabel_ThrowsStringOutOfRangeException_FromTheButtonsPhase()
        {
            // The DiscordRPC Button.Label limit is 31; the shell's textbox MaxLength is also 31,
            // but a preset import can put a longer text into the settings
            var preset = EmptyPreset();
            preset.Button1Text = new string('a', 32);
            preset.Button1URL = "https://example.com/1";

            var ex = Assert.Throws<StringOutOfRangeException>(() => Build(preset));

            Assert.Equal(PresenceBuilder.FailurePhase.Buttons, PresenceBuilder.PhaseOf(ex));
        }

        [Fact]
        public void InvalidButtonURL_ThrowsFromTheButtonsPhase()
        {
            var preset = EmptyPreset();
            preset.Button1Text = "One";     // the button is only built when the text is non-empty
            preset.Button1URL = "http://";

            var ex = Assert.Throws<ArgumentException>(() => Build(preset));

            Assert.Equal("Url must be a valid URI", ex.Message);
            Assert.Equal(PresenceBuilder.FailurePhase.Buttons, PresenceBuilder.PhaseOf(ex));
        }

        [Fact]
        public void NullURLField_ThrowsUnstamped_FromTheTrim()
        {
            // The shell's settings strings are never null in practice (Designer defaults; preset
            // loading maps nulls to empty), pinned verbatim: the Trim() calls sit outside every
            // try block, so this propagates unstamped and the shell's phase filters must not
            // swallow it (the original code did not catch it either).
            var preset = EmptyPreset();
            preset.DetailsURL = null;

            var ex = Assert.Throws<NullReferenceException>(() => Build(preset));

            Assert.Null(PresenceBuilder.PhaseOf(ex));
        }

        // --- Copy-in/copy-out contract ---

        [Fact]
        public void Input_Preset_IsNotMutated_NormalizedCopyCarriesTheTrims()
        {
            var preset = EmptyPreset();
            preset.DetailsURL = "  example.com  ";
            preset.LargeKey = " key ";
            preset.Button1Text = "One";
            preset.Button1URL = " example.com/b1 ";

            var (rp, normalized) = Build(preset);

            Assert.Equal("  example.com  ", preset.DetailsURL);
            Assert.Equal(" key ", preset.LargeKey);
            Assert.Equal(" example.com/b1 ", preset.Button1URL);

            Assert.Equal("https://example.com/", normalized.DetailsURL);
            Assert.Equal("key", normalized.LargeKey);
            Assert.Equal("https://example.com/b1", normalized.Button1URL);
            Assert.Equal("One", normalized.Button1Text);
            Assert.Equal("https://example.com/b1", rp.Buttons[0].Url);
        }

        [Fact]
        public void FullyPopulatedPreset_RoundTrips_MatchingHandBuiltExpectations()
        {
            var preset = new Preset
            {
                ID = "123456789012345678",
                Type = 0,
                Display = 1,
                Name = "CustomRP",
                Details = "details",
                DetailsURL = "https://example.com/d",
                State = "state",
                StateURL = "https://example.com/s",
                PartySize = 3,
                PartyMax = 7,
                Timestamps = 3,
                CustomTimestamp = new DateTime(2026, 1, 2, 3, 4, 5),
                CustomTimestampEndEnabled = true,
                CustomTimestampEnd = new DateTime(2026, 1, 2, 4, 4, 5),
                LargeKey = "large_key",
                LargeText = "Large",
                LargeURL = "https://example.com/l",
                SmallKey = "small_key",
                SmallText = "Small",
                SmallURL = "https://example.com/s2",
                Button1Text = "One",
                Button1URL = "https://example.com/1",
                Button2Text = "Two",
                Button2URL = "https://example.com/2",
            };

            var (rp, normalized) = Build(preset);

            Assert.Equal("CustomRP", rp.Name);
            Assert.Equal(ActivityType.Playing, rp.Type);
            Assert.Equal(StatusDisplayType.State, rp.StatusDisplay);
            Assert.Equal("details", rp.Details);
            Assert.Equal("state", rp.State);
            Assert.Equal("CustomRP", rp.Party.ID);
            Assert.Equal(3, rp.Party.Size);
            Assert.Equal(7, rp.Party.Max);
            Assert.Equal("https://example.com/d", rp.DetailsUrl);
            Assert.Equal("https://example.com/s", rp.StateUrl);
            Assert.Equal("large_key", rp.Assets.LargeImageKey);
            Assert.Equal("Large", rp.Assets.LargeImageText);
            Assert.Equal("https://example.com/l", rp.Assets.LargeImageUrl);
            Assert.Equal("small_key", rp.Assets.SmallImageKey);
            Assert.Equal("Small", rp.Assets.SmallImageText);
            Assert.Equal("https://example.com/s2", rp.Assets.SmallImageUrl);
            Assert.Equal(2, rp.Buttons.Length);
            Assert.Equal("One", rp.Buttons[0].Label);
            Assert.Equal("https://example.com/1", rp.Buttons[0].Url);
            Assert.Equal("Two", rp.Buttons[1].Label);
            Assert.Equal("https://example.com/2", rp.Buttons[1].Url);
            Assert.Null(rp.Timestamps);

            // Valid URL fields pass through normalized unchanged; everything else is copied
            Assert.Equal(preset.ID, normalized.ID);
            Assert.Equal(preset.Name, normalized.Name);
            Assert.Equal(preset.Details, normalized.Details);
            Assert.Equal(preset.DetailsURL, normalized.DetailsURL);
            Assert.Equal(preset.StateURL, normalized.StateURL);
            Assert.Equal(preset.PartySize, normalized.PartySize);
            Assert.Equal(preset.PartyMax, normalized.PartyMax);
            Assert.Equal(preset.Timestamps, normalized.Timestamps);
            Assert.Equal(preset.CustomTimestamp, normalized.CustomTimestamp);
            Assert.Equal(preset.CustomTimestampEndEnabled, normalized.CustomTimestampEndEnabled);
            Assert.Equal(preset.CustomTimestampEnd, normalized.CustomTimestampEnd);
            Assert.Equal(preset.LargeKey, normalized.LargeKey);
            Assert.Equal(preset.LargeText, normalized.LargeText);
            Assert.Equal(preset.LargeURL, normalized.LargeURL);
            Assert.Equal(preset.SmallKey, normalized.SmallKey);
            Assert.Equal(preset.SmallText, normalized.SmallText);
            Assert.Equal(preset.SmallURL, normalized.SmallURL);
            Assert.Equal(preset.Button1Text, normalized.Button1Text);
            Assert.Equal(preset.Button1URL, normalized.Button1URL);
            Assert.Equal(preset.Button2Text, normalized.Button2Text);
            Assert.Equal(preset.Button2URL, normalized.Button2URL);
        }
    }
}
