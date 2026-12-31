using System;
using System.IO;
using System.Linq;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    [TestFixture]
    public class DiscordAddressTests
    {
        private const string Token = "s3cret-Token_x";
        private const string Url = "https://discord.com/api/webhooks/123456/" + Token;

        private TempFolder folder;
        private DiscordSettings original;
        private string originalLogDir;
        private LogLevel originalLevel;
        private string file;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            file = folder.File("discord.json");
            original = DiscordSettings.Instance;
            DiscordSettings.Instance = null; // the next use creates a new one
            originalLogDir = Settings.Instance.LogDir;
            originalLevel = LogLib.maxLogLevel;
            Settings.Instance.LogDir = folder.File("logs");
            LogLib.maxLogLevel = LogLevel.Trace;
        }

        [TearDown]
        public void TearDown()
        {
            LogLib.maxLogLevel = originalLevel;
            Settings.Instance.LogDir = originalLogDir;
            DiscordSettings.Instance = original;
            folder.Dispose();
        }

        private string Log() => Directory.Exists(folder.File("logs"))
            ? string.Concat(Directory.GetFiles(folder.File("logs")).Select(File.ReadAllText)) : "";

        private void Load(string oldFile = "none.xml") => DiscordSettings.Instance.Load(file, folder.File(oldFile));

        [Test]
        public void The_file_holds_the_address_encrypted_by_Windows()
        {
            DiscordSettings.Instance.DiscordWebhookUrl = Url;
            DiscordSettings.Instance.Save(file);

            string contents = File.ReadAllText(file);
            Assert.That(contents, Does.Contain("dpapi:"));
            Assert.That(contents, Does.Not.Contain(Token));
            DiscordSettings.Instance = null;
            Load();
            Assert.That(DiscordSettings.Instance.DiscordWebhookUrl, Is.EqualTo(Url));
        }

        [Test]
        public void An_address_saved_as_plain_text_is_read_and_encrypted_at_the_next_save([Values] bool oldFile)
        {
            string old = folder.File("discord.xml");
            if (oldFile)
                File.WriteAllText(old, File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "OldSettings", "discord.xml"))
                    .Replace(" discordWebhookUrl &#60;&#38;&#62; p\u00e4ss ", Url));
            else
                folder.Write("discord.json", "{ \"discordWebhookUrl\": \"" + Url + "\" }");
            string oldContents = oldFile ? File.ReadAllText(old) : null;

            Load("discord.xml");
            Assert.That(DiscordSettings.Instance.DiscordWebhookUrl, Is.EqualTo(Url));
            DiscordSettings.Instance.Save(file);

            Assert.That(File.ReadAllText(file), Does.Contain("dpapi:").And.Not.Contain(Token));
            if (oldFile)
                Assert.That(File.ReadAllText(old), Is.EqualTo(oldContents));
        }

        [TestCase("dpapi:AAAA")]
        [TestCase("dpapi:not base 64")]
        public void An_address_that_cannot_be_decrypted_is_empty_and_logged(string stored)
        {
            folder.Write("discord.json", "{ \"discordWebhookUrl\": \"" + stored + "\" }");
            Load();

            Assert.That(DiscordSettings.Instance.DiscordWebhookUrl, Is.Empty);
            Assert.That(Log(), Does.Contain("Discord webhook address could not be read"));
        }

        [Test]
        public void An_empty_address_stays_empty([Values("", null)] string address)
        {
            DiscordSettings.Instance.DiscordWebhookUrl = address;
            Assert.That(DiscordSettings.Instance.DiscordWebhookUrl, Is.Empty);
            DiscordSettings.Instance.Save(file);
            Assert.That(File.ReadAllText(file), Does.Not.Contain("dpapi:"));
        }

        [TestCase(Url)]
        [TestCase("https://other.example/s3cret-Token_x")]
        public void Errors_are_logged_without_the_address(string address)
        {
            DiscordSettings.Instance.DiscordWebhookUrl = address;
            DiscordQueue.LogError("Error: ", new InvalidOperationException("Could not post to " + address + " now"));

            Assert.That(Log(), Does.Contain("Could not post to").And.Contain(" now").And.Not.Contain(Token));
        }

        [Test]
        public void The_secret_part_of_an_address_that_is_no_longer_used_is_not_logged()
        {
            DiscordSettings.Instance.DiscordWebhookUrl = "https://new.example/";
            DiscordQueue.LogError("Error: ", new InvalidOperationException("Could not post to " + Url));
            Assert.That(Log(), Does.Contain("Could not post to").And.Not.Contain(Token));
        }
    }
}
