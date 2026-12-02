using System;
using System.Collections.Generic;
using CustomRPC.Core;
using Octokit;
using Xunit;

namespace CustomRPC.Core.Tests
{
    /// <summary>
    /// BuildChangelog moved verbatim from MainForm.CheckForUpdates, so these
    /// pin the quirks the Windows app renders: the "Changes:" header strip,
    /// the last-lines strip (exe/zip download descriptions), the cut at the
    /// release matching the current version, markdown conversion, and the
    /// Split("\r\n".ToCharArray()) quirk that treats \r and \n as two
    /// independent separators (leaving empty entries between body lines,
    /// which the strip loop turns into blank lines - a "fix" here would
    /// silently drop changelog entries).
    /// </summary>
    public class UpdateCheckerTests
    {
        /// <summary>
        /// Test-side factory over Octokit's public Release constructor; Name,
        /// TagName and Body are the only members BuildChangelog reads.
        /// </summary>
        static Release Release(string tag, string name, string body) =>
            new Release(url: null, htmlUrl: null, assetsUrl: null, uploadUrl: null, id: 1,
                nodeId: null, tagName: tag, targetCommitish: null, name: name, body: body,
                draft: false, prerelease: false, createdAt: DateTimeOffset.Now, publishedAt: null,
                author: null, tarballUrl: null, zipballUrl: null, assets: new List<ReleaseAsset>());

        /// <summary>
        /// A release body shaped like the real maximmax42/Discord-CustomRP ones.
        /// </summary>
        static string RealBody(string version) =>
            "Changes:\r\n" +
            "* Fixed a crash on startup.\r\n" +
            "* Improved **reliability** of the updater.\r\n" +
            $"CustomRP {version}.zip description\r\n" +
            $"CustomRP {version} portable.zip description";

        [Fact]
        public void BuildChangelog_WrapsTitleInH3_AndKeepsBody()
        {
            var releases = new List<Release> { Release("v1.19.4", "CustomRP v1.19.4", RealBody("v1.19.4")) };
            var current = VersionHelper.GetVersion("v1.19.3");

            var changelog = UpdateChecker.BuildChangelog(releases, current);

            Assert.Contains("<h3>CustomRP v1.19.4</h3>", changelog);
            Assert.Contains("Fixed a crash on startup.", changelog);
            Assert.Contains("<strong>reliability</strong>", changelog); // markdown converted
        }

        [Fact]
        public void BuildChangelog_StripsFirstLine_AndDownloadDescriptions()
        {
            var releases = new List<Release> { Release("v1.19.4", "CustomRP v1.19.4", RealBody("v1.19.4")) };
            var current = VersionHelper.GetVersion("v1.19.3");

            var changelog = UpdateChecker.BuildChangelog(releases, current);

            Assert.DoesNotContain("Changes:", changelog);          // 1st line stripped
            Assert.DoesNotContain("zip description", changelog);   // exe/zip lines stripped
        }

        [Fact]
        public void BuildChangelog_StopsAtReleaseMatchingCurrent()
        {
            var releases = new List<Release>
            {
                Release("v1.19.4", "CustomRP v1.19.4", RealBody("v1.19.4")),
                Release("v1.19.3", "CustomRP v1.19.3", RealBody("v1.19.3")),
                Release("v1.19.2", "CustomRP v1.19.2", RealBody("v1.19.2")),
            };
            var current = VersionHelper.GetVersion("v1.19.3");

            var changelog = UpdateChecker.BuildChangelog(releases, current);

            Assert.Contains("<h3>CustomRP v1.19.4</h3>", changelog);
            Assert.DoesNotContain("v1.19.3", changelog); // loop breaks here...
            Assert.DoesNotContain("v1.19.2", changelog); // ...so nothing older leaks in
        }

        [Fact]
        public void BuildChangelog_KeepsEveryReleaseAboveCurrent_InOrder()
        {
            var releases = new List<Release>
            {
                Release("v1.19.4", "CustomRP v1.19.4", RealBody("v1.19.4")),
                Release("v1.19.3", "CustomRP v1.19.3", RealBody("v1.19.3")),
            };
            var current = VersionHelper.GetVersion("v1.19.2");

            var changelog = UpdateChecker.BuildChangelog(releases, current);

            var newest = changelog.IndexOf("<h3>CustomRP v1.19.4</h3>", StringComparison.Ordinal);
            var older = changelog.IndexOf("<h3>CustomRP v1.19.3</h3>", StringComparison.Ordinal);
            Assert.True(newest >= 0 && older > newest, $"newest={newest}, older={older}\n{changelog}");
        }

        [Fact]
        public void BuildChangelog_PlainTextLine_BecomesParagraph()
        {
            var body = "Changes:\r\nPlain line one.\r\nCustomRP v1.19.4.zip description\r\nCustomRP v1.19.4 portable.zip description";
            var releases = new List<Release> { Release("v1.19.4", "CustomRP v1.19.4", body) };
            var current = VersionHelper.GetVersion("v1.19.3");

            var changelog = UpdateChecker.BuildChangelog(releases, current);

            Assert.Contains("<p>Plain line one.</p>", changelog);
            Assert.DoesNotContain("Changes:", changelog);
        }

        /// <summary>
        /// The "\r\n".ToCharArray() split is a known quirk: it splits on \r
        /// and \n independently, producing an empty entry between every pair
        /// of body lines. The strip loop (i &lt; Length - 3) then joins those
        /// empties back into blank lines, so the markdown list renders loose
        /// (&lt;p&gt; inside &lt;li&gt;) AND a second body line survives. If
        /// the split were ever "fixed" to Split("\r\n"), the loop math would
        /// drop the second line and render a tight list - both asserted here.
        /// </summary>
        [Fact]
        public void BuildChangelog_SplitQuirk_SecondLineSurvives_AndListIsLoose()
        {
            var releases = new List<Release> { Release("v1.19.4", "CustomRP v1.19.4", RealBody("v1.19.4")) };
            var current = VersionHelper.GetVersion("v1.19.3");

            var changelog = UpdateChecker.BuildChangelog(releases, current);

            Assert.Contains("Improved", changelog); // 2nd body line survives
            Assert.Contains("<p>Fixed a crash on startup.</p>", changelog); // loose list: blank line between items
        }
    }
}
