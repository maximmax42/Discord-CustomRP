using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Serialization;
using CustomRPC.Core;
using Xunit;

namespace CustomRPC.Core.Tests
{
    public class PresetXmlSerializerTests
    {
        private static readonly string FixturePath = Path.Combine(
            AppContext.BaseDirectory, "Fixtures", "sample.crp");

        private static Preset DeserializeFixture()
        {
            var serializer = new XmlSerializer(typeof(Preset));
            using var stream = File.OpenRead(FixturePath);
            return (Preset)serializer.Deserialize(stream);
        }

        private static string SerializeToString(Preset preset)
        {
            var serializer = new XmlSerializer(typeof(Preset));
            using var stream = new MemoryStream();
            serializer.Serialize(stream, preset);
            return Encoding.UTF8.GetString(stream.ToArray());
        }

        [Fact]
        public void Fixture_DeserializesWithExpectedSyntheticValues()
        {
            var preset = DeserializeFixture();

            Assert.Equal("123456789012345678", preset.ID);
            Assert.Equal(0, preset.Type);
            Assert.Equal(0, preset.Display);
            Assert.Equal("Test", preset.Name);
            Assert.Equal("Hello", preset.Details);
            Assert.Equal("", preset.DetailsURL);
            Assert.Equal("Testing", preset.State);
            Assert.Equal("", preset.StateURL);
            Assert.Equal(1, preset.PartySize);
            Assert.Equal(4, preset.PartyMax);
            Assert.Equal(2, preset.Timestamps);
            Assert.Equal(new DateTime(2026, 1, 2, 3, 4, 5), preset.CustomTimestamp);
            Assert.True(preset.CustomTimestampEndEnabled);
            Assert.Equal(new DateTime(2026, 1, 2, 4, 4, 5), preset.CustomTimestampEnd);
            Assert.Equal("largekey", preset.LargeKey);
            Assert.Equal("Large", preset.LargeText);
            Assert.Equal("", preset.LargeURL);
            Assert.Equal("smallkey", preset.SmallKey);
            Assert.Equal("Small", preset.SmallText);
            Assert.Equal("", preset.SmallURL);
            Assert.Equal("Button One", preset.Button1Text);
            Assert.Equal("https://example.com/one", preset.Button1URL);
            Assert.Equal("Button Two", preset.Button2Text);
            Assert.Equal("https://example.com/two", preset.Button2URL);
        }

        [Fact]
        public void RoundTrip_SerializedOutputMatchesFixture()
        {
            // XmlWriter's newline output is platform-dependent (LF on Unix, CRLF on
            // Windows), so compare with normalized line endings; the shape assertions
            // in the other tests pin the platform-independent formatting.
            var deserialized = DeserializeFixture();
            var serialized = SerializeToString(deserialized);

            var expected = File.ReadAllText(FixturePath).Replace("\r\n", "\n");
            Assert.Equal(expected, serialized.Replace("\r\n", "\n"));
        }

        [Fact]
        public void EmptyStringFields_SerializeAsSelfClosingElements()
        {
            var preset = new Preset { Name = "", Details = "", LargeText = "" };
            var xml = SerializeToString(preset);

            Assert.Contains("<Name />", xml);
            Assert.Contains("<Details />", xml);
            Assert.Contains("<LargeText />", xml);
        }

        [Fact]
        public void NullStringFields_AreOmittedEntirely()
        {
            // Observed behavior of XmlSerializer: null strings are omitted,
            // while empty strings become self-closing elements.
            var preset = new Preset { Name = null, CustomTimestampEndEnabled = false };
            var xml = SerializeToString(preset);

            Assert.DoesNotContain("Name", xml);
            Assert.Contains("<CustomTimestampEndEnabled>false</CustomTimestampEndEnabled>", xml);
        }

        [Fact]
        public void Booleans_SerializeLowercase()
        {
            var preset = new Preset { CustomTimestampEndEnabled = true };
            var xml = SerializeToString(preset);

            Assert.Contains("<CustomTimestampEndEnabled>true</CustomTimestampEndEnabled>", xml);
            Assert.DoesNotContain("True", xml);
            Assert.DoesNotContain("FALSE", xml);
        }

        [Fact]
        public void Timestamps_LocalTime_RoundTrips()
        {
            var serializer = new XmlSerializer(typeof(Preset));
            var original = new Preset { Timestamps = 2 };

            using var stream = new MemoryStream();
            serializer.Serialize(stream, original);
            stream.Position = 0;
            var roundTripped = (Preset)serializer.Deserialize(stream);

            Assert.Equal(2, roundTripped.Timestamps);
            Assert.Contains("<Timestamps>2</Timestamps>", Encoding.UTF8.GetString(stream.ToArray()));
        }

        [Fact]
        public void DateTime_UnspecifiedKind_RoundTripsAsBareLocalWallClock()
        {
            // XmlSerializer writes ISO 8601 with local-time semantics: a Kind=Unspecified
            // DateTime round-trips as bare wall-clock text with no timezone offset.
            var serializer = new XmlSerializer(typeof(Preset));
            var original = new Preset
            {
                CustomTimestamp = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Unspecified),
                CustomTimestampEnd = new DateTime(2026, 1, 2, 4, 4, 5, DateTimeKind.Unspecified),
            };

            using var stream = new MemoryStream();
            serializer.Serialize(stream, original);
            var xml = Encoding.UTF8.GetString(stream.ToArray());

            Assert.Contains("<CustomTimestamp>2026-01-02T03:04:05</CustomTimestamp>", xml);
            Assert.Contains("<CustomTimestampEnd>2026-01-02T04:04:05</CustomTimestampEnd>", xml);

            stream.Position = 0;
            var roundTripped = (Preset)serializer.Deserialize(stream);
            Assert.Equal(original.CustomTimestamp, roundTripped.CustomTimestamp);
            Assert.Equal(DateTimeKind.Unspecified, roundTripped.CustomTimestamp.Kind);
            Assert.Equal(original.CustomTimestampEnd, roundTripped.CustomTimestampEnd);
        }

        [Fact]
        public void DateTime_LocalKind_RoundTripsThroughOffsetForm()
        {
            // Kind=Local DateTimes are written with the machine's UTC offset suffix;
            // deserializing that form converts back to local wall clock, so the instant round-trips.
            var serializer = new XmlSerializer(typeof(Preset));
            var original = new Preset
            {
                CustomTimestamp = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Local),
            };

            using var stream = new MemoryStream();
            serializer.Serialize(stream, original);
            var xml = Encoding.UTF8.GetString(stream.ToArray());

            var match = Regex.Match(xml, @"<CustomTimestamp>([^<]+)</CustomTimestamp>");
            Assert.True(match.Success);
            Assert.Matches(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}[+-]\d{2}:\d{2}$", match.Groups[1].Value);

            stream.Position = 0;
            var roundTripped = (Preset)serializer.Deserialize(stream);
            Assert.Equal(DateTimeKind.Local, roundTripped.CustomTimestamp.Kind);
            Assert.Equal(original.CustomTimestamp, roundTripped.CustomTimestamp);
        }

        [Fact]
        public void Preset_HasAll24SerializedFields()
        {
            var fields = typeof(Preset)
                .GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Select(f => f.Name)
                .ToList();

            Assert.Equal(24, fields.Count);
            Assert.Equal(new[]
            {
                "ID", "Type", "Display", "Name", "Details", "DetailsURL", "State", "StateURL",
                "PartySize", "PartyMax", "Timestamps", "CustomTimestamp",
                "CustomTimestampEndEnabled", "CustomTimestampEnd",
                "LargeKey", "LargeText", "LargeURL", "SmallKey", "SmallText", "SmallURL",
                "Button1Text", "Button1URL", "Button2Text", "Button2URL",
            }, fields);
        }
    }

    public class TimestampTypeTests
    {
        [Fact]
        public void EnumValues_MatchBackwardsCompatibleDeclaration()
        {
            // Values as declared in CustomRPC.Core/Preset.cs; the first four are
            // hardcoded for backwards compatibility, SincePresenceUpdate follows
            // implicitly after Custom = 3.
            Assert.Equal(0, (int)TimestampType.SinceLastConnection);
            Assert.Equal(1, (int)TimestampType.SinceStartup);
            Assert.Equal(2, (int)TimestampType.LocalTime);
            Assert.Equal(3, (int)TimestampType.Custom);
            Assert.Equal(4, (int)TimestampType.SincePresenceUpdate);
        }
    }
}
