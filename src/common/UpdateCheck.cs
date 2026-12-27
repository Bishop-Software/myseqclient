using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Structures;

namespace myseq
{
    /// <summary>Asks GitHub for the latest release. It downloads nothing, and sends nothing about the user or their settings.</summary>
    public static class UpdateCheck
    {
        public static readonly Uri LatestRelease = new Uri("https://api.github.com/repos/Bishop-Software/myseqclient/releases/latest");

        public static string ReleasePage(string version) => "https://github.com/Bishop-Software/myseqclient/releases/tag/v" + version;

        /// <summary>The version of the latest release if it is newer, or null. Also null when there is no usable answer.</summary>
        public static async Task<string> FindNewer(Uri latestRelease, Version current)
        {
            try
            {
                using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) })
                {
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("MySEQ-Client"); // GitHub refuses requests without a name
                    return Newer(await client.GetStringAsync(latestRelease).ConfigureAwait(false), current);
                }
            }
            catch (Exception e)
            {
                // Being offline is not an error
                LogLib.WriteLine("Could not look for a new version: " + e.Message, LogLevel.Info);
                return null;
            }
        }

        /// <param name="release">GitHub's description of a release, in JSON.</param>
        public static string Newer(string release, Version current)
        {
            using (JsonDocument json = JsonDocument.Parse(release))
            {
                string tag = json.RootElement.GetProperty("tag_name").GetString() ?? "";
                if (!Version.TryParse(tag.TrimStart('v'), out Version latest) || latest.Build < 0)
                    return null;

                // Releases have three-part versions, and the fourth part of the program's own version is always 0
                return new Version(latest.ToString(3)) > new Version(current.ToString(3)) ? latest.ToString(3) : null;
            }
        }
    }
}
