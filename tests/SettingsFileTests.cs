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
            DiscordSettings.Instance.Load(file, folder.File("none.xml"));
            Assert.That(DiscordSettings.Instance.DiscordWebhookUrl, Is.EqualTo(Url));
        }

        [Test]
        public void Discord_url_is_saved()
        {
            string file = folder.File("discord.json");
            DiscordSettings.Instance.DiscordWebhookUrl = Url;
            DiscordSettings.Instance.Save(file);
            AssertSavedUrl(file);
        }

        [Test]
        public void Saving_waits_for_another_copy_to_close_the_file()
        {
            string file = folder.Write("discord.json", "in use");
            DiscordSettings.Instance.DiscordWebhookUrl = Url;

            var other = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            Task release = Task.Run(() => { Thread.Sleep(300); other.Dispose(); });
            DiscordSettings.Instance.Save(file);
            release.Wait();

            AssertSavedUrl(file);
        }

        [Test]
        public void Loading_waits_for_another_copy_to_close_the_file()
        {
            string file = folder.File("discord.json");
            DiscordSettings.Instance.DiscordWebhookUrl = Url;
            DiscordSettings.Instance.Save(file);

            var other = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            Task release = Task.Run(() => { Thread.Sleep(300); other.Dispose(); });
            AssertSavedUrl(file);
            release.Wait();
        }

        [Test]
        public void Missing_unknown_and_invalid_settings_do_not_affect_the_others()
        {
            Settings original = Settings.Instance;
            Settings.Instance = null; // the next use creates a new one
            try
            {
                string file = folder.Write("settings.json", "{ \"somethingElse\": [1], \"port\": \"not a number\", \"backColor\": 5.5,",
                    "\"windowState\": \"Sideways\", \"ipAddress1\": null, \"Title\": \"2020-01-02T03:04:05Z\", \"rangeCircle\": 321 }");
                Settings s = Settings.Instance;
                s.Load(file, folder.File("none.xml"));

                Assert.That(Settings.Instance, Is.SameAs(s), "classes keep the settings they were given");
                Assert.That(s.Port, Is.EqualTo(5555));
                Assert.That(s.BackColor, Is.EqualTo(System.Drawing.Color.Black));
                Assert.That(s.WindowState, Is.EqualTo(System.Windows.Forms.FormWindowState.Normal));
                Assert.That(s.IPAddress1, Is.EqualTo("127.0.0.1"));
                Assert.That(s.TitleBar, Is.EqualTo("2020-01-02T03:04:05Z"));
                Assert.That(s.UpdateDelay, Is.EqualTo(200));
                Assert.That(s.RangeCircle, Is.EqualTo(321));
            }
            finally
            {
                Settings.Instance = original;
            }
        }
    }
}
