using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    [TestFixture]
    public class SettingsFileTests
    {
        private TempFolder folder;
        private string originalUrl;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            originalUrl = DiscordSettings.Instance.DiscordWebhookUrl;
        }

        [TearDown]
        public void TearDown()
        {
            DiscordSettings.Instance.DiscordWebhookUrl = originalUrl;
            folder.Dispose();
        }

        private const string Url = "https://example.invalid/hook";

        private void AssertSavedUrl(string file)
        {
            DiscordSettings.Instance.DiscordWebhookUrl = "";
            DiscordSettings.Instance.Load(file);
            Assert.That(DiscordSettings.Instance.DiscordWebhookUrl, Is.EqualTo(Url));
        }

        [Test]
        public void Discord_url_is_saved()
        {
            string file = folder.File("discord.xml");
            DiscordSettings.Instance.DiscordWebhookUrl = Url;
            DiscordSettings.Instance.Save(file);
            AssertSavedUrl(file);
        }

        [Test]
        public void Saving_waits_for_another_copy_to_close_the_file()
        {
            string file = folder.Write("discord.xml", "in use");
            DiscordSettings.Instance.DiscordWebhookUrl = Url;

            var other = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            Task release = Task.Run(() => { Thread.Sleep(300); other.Dispose(); });
            DiscordSettings.Instance.Save(file);
            release.Wait();

            AssertSavedUrl(file);
        }
    }
}
