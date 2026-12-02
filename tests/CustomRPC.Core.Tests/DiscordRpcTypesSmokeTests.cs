using CustomRPC.Core;
using DiscordRPC;
using Xunit;

namespace CustomRPC.Core.Tests
{
    /// <summary>
    /// Smoke tests proving the vendored net45 DiscordRPC.dll loads and its enum
    /// types execute on the .NET 10 test runtime. The vendored binary is interim
    /// (a NuGet swap is planned); these tests lock in that it keeps working until
    /// then. Tests touching these types need a direct DiscordRPC reference
    /// (CS0012 - the Core ProjectReference alone does not transit it).
    /// </summary>
    public class DiscordRpcTypesSmokeTests
    {
        [Fact]
        public void PresenceType_Ctor_RunsOnNet10Runtime()
        {
            var presenceType = new PresenceType("Playing", ActivityType.Playing);

            Assert.Equal("Playing", presenceType.Name);
            Assert.Equal(ActivityType.Playing, presenceType.Type);
        }

        [Fact]
        public void DisplayType_Ctor_RunsOnNet10Runtime()
        {
            var displayType = new DisplayType(StatusDisplayType.Details);

            Assert.Equal(StatusDisplayType.Details, displayType.Type);
        }
    }
}
