using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommonMark;
using Octokit;

namespace CustomRPC.Core
{
    public static class UpdateChecker
    {
        /// <summary>
        /// GitHub client used for fetching all the releases of the app.
        /// </summary>
        static GitHubClient githubClient = new GitHubClient(new ProductHeaderValue("CustomRP"));

        /// <summary>
        /// Fetching all the releases of the app from GitHub.
        /// </summary>
        /// <returns>A list of releases, newest first.</returns>
        public static async Task<IReadOnlyList<Release>> FetchReleases()
        {
            // Fetching all releases
            return await githubClient.Repository.Release.GetAll("maximmax42", "Discord-CustomRP");
        }

        /// <summary>
        /// Building the changelog for everything newer than the current version.
        /// </summary>
        /// <param name="releases">All releases of the app, newest first.</param>
        /// <param name="current">The currently running version of the app.</param>
        /// <returns>An HTML string with the changelog.</returns>
        public static string BuildChangelog(IReadOnlyList<Release> releases, Version current)
        {
            var changelogBuilder = new System.Text.StringBuilder(); // ...build the changelog...

            foreach (var release in releases)
            {
                Version releaseVer = VersionHelper.GetVersion(release.TagName);

                if (releaseVer.Equals(current))
                    break;

                var releaseBodyArr = release.Body.Split("\r\n".ToCharArray());
                var releaseBody = "";

                // Removing 1st ("Changes:") and 2 last lines (description to exe and zip files) from the changelog
                for (int i = 1; i < releaseBodyArr.Length - 3; i++)
                {
                    releaseBody += releaseBodyArr[i] + "\r\n";
                }

                changelogBuilder
                    .Append("<h3>" + release.Name + "</h3>")
                    .Append(CommonMarkConverter.Convert(releaseBody.Trim()));
            }

            string changelog = changelogBuilder.ToString();

            return changelog;
        }
    }
}
