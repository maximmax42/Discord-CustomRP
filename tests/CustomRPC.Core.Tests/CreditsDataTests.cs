using System;
using System.Collections.Generic;
using System.Globalization;
using CustomRPC.Core;
using Xunit;

namespace CustomRPC.Core.Tests
{
    /// <summary>
    /// Invariants over the hardcoded credits data that now lives in
    /// CustomRPC.Core (Credits). A corrupted entry here breaks the
    /// Languages/Translators/Supporters menus at runtime, which is exactly
    /// what these tests guard against.
    /// </summary>
    public class CreditsDataTests
    {
        [Fact]
        public void Languages_EveryEntryHasNonEmptyUniqueCode()
        {
            // Sanity floor: the locale count fluctuates with POEditor syncs,
            // but the shipped data must never collapse below this.
            Assert.True(Credits.Languages.Count >= 50);

            // Duplicate or empty codes would corrupt the language menu
            // (drop-down entries are keyed by code).
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var language in Credits.Languages)
            {
                Assert.False(string.IsNullOrEmpty(language.Code),
                    $"Language '{language.Name}' has an empty Code.");
                Assert.True(seen.Add(language.Code),
                    $"Duplicate language Code '{language.Code}'.");
            }
        }

        [Fact]
        public void Supporters_EveryUSDAmountParsesAsInvariantFloat()
        {
            // SupportersSetup sorts with float.Parse(USDAmount,
            // CultureInfo.InvariantCulture); a malformed amount is a runtime
            // crash the first time the Help -> Supporters menu is built.
            // NumberStyles.Float | AllowThousands mirrors what
            // float.Parse(string, IFormatProvider) accepts.
            foreach (var supporter in Credits.Supporters)
            {
                var ok = float.TryParse(supporter.USDAmount,
                    NumberStyles.Float | NumberStyles.AllowThousands,
                    CultureInfo.InvariantCulture, out _);
                Assert.True(ok,
                    $"Supporter '{supporter.Name}' has unparsable USDAmount '{supporter.USDAmount}'.");
            }
        }
    }
}
