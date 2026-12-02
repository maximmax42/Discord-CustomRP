using System;
using CustomRPC.Core;
using Xunit;

namespace CustomRPC.Core.Tests
{
    /// <summary>
    /// Version parsing/formatting invariants the update check, the update
    /// prompt and the About dialog rely on. The code moved verbatim from the
    /// WinForms shell, so these pin the behavior the Windows build ships with.
    /// </summary>
    public class VersionHelperTests
    {
        // --- GetVersion ---

        [Theory]
        [InlineData("v1.19.4", 1, 19, 4, 0)] // v-prefixed GitHub tag
        [InlineData("1.19", 1, 19, 0, 0)]    // 2-part
        [InlineData("1.19.4", 1, 19, 4, 0)]  // 3-part
        [InlineData("1.19.4.1", 1, 19, 4, 1)]// 4-part
        public void GetVersion_ParsesTwoToFourParts(string input, int major, int minor, int build, int revision)
        {
            var version = VersionHelper.GetVersion(input);

            Assert.Equal(new Version(major, minor, build, revision), version);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void GetVersion_NullOrEmpty_ThrowsArgumentNullException(string input)
        {
            Assert.Throws<ArgumentNullException>(() => VersionHelper.GetVersion(input));
        }

        [Theory]
        [InlineData("1")]
        [InlineData("1.19.4.1.2")]
        public void GetVersion_OneOrFiveParts_ThrowsArgumentException(string input)
        {
            Assert.Throws<ArgumentException>(() => VersionHelper.GetVersion(input));
        }

        // --- GetVersionString(Version) ---

        [Theory]
        [InlineData("1.19.4.1", "1.19.4.1")] // no trailing zeros to strip
        [InlineData("1.19.0.0", "1.19")]     // build and revision both zero
        [InlineData("1.19.4.0", "1.19.4")]   // only revision zero
        [InlineData("1.0.0.1", "1.0.0.1")]   // zero build, nonzero revision
        [InlineData("1.19.4", "1.19.4")]     // 3-part input: build set, revision unset
        [InlineData("1.19", "1.19")]         // 2-part input: build/revision unset
        public void GetVersionString_StripsTrailingZerosExceptMinor(string input, string expected)
        {
            Assert.Equal(expected, VersionHelper.GetVersionString(Version.Parse(input)));
        }

        // --- GetVersionString(string) ---

        [Theory]
        [InlineData("1.19.4.0", "1.19.4")]
        [InlineData("1.19.0.0", "1.19")]
        public void GetVersionString_StringOverload_StripsTrailingZeros(string input, string expected)
        {
            Assert.Equal(expected, VersionHelper.GetVersionString(input));
        }
    }
}
