using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>
    /// Reads settings saved by versions that used SoapFormatter. The files in OldSettings were written by
    /// that code, with a made-up value for each setting (see <see cref="MadeUpValue"/>).
    /// </summary>
    [TestFixture]
    public class OldSettingsTests
    {
        private const BindingFlags AllFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private TempFolder folder;
        private Settings originalSettings;
        private SMTPSettings originalEmail;
        private DiscordSettings originalDiscord;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            originalSettings = Settings.Instance;
            originalEmail = SMTPSettings.Instance;
            originalDiscord = DiscordSettings.Instance;
            Settings.Instance = null; // the next use creates a new one
            SMTPSettings.Instance = null;
            DiscordSettings.Instance = null;
        }

        [TearDown]
        public void TearDown()
        {
            Settings.Instance = originalSettings;
            SMTPSettings.Instance = originalEmail;
            DiscordSettings.Instance = originalDiscord;
            folder.Dispose();
        }

        [Test]
        public void Every_setting_is_read_and_is_the_same_after_saving()
        {
            string old = OldFile("prefs.xml"), file = folder.File("settings.json");
            byte[] before = File.ReadAllBytes(old);

            Settings.Instance.Load(file, old);
            AssertMadeUpValues(Settings.Instance, old, 159);

            Settings.Instance.Save(file);
            Settings.Instance = null;
            Settings.Instance.Load(file, folder.File("none.xml"));
            AssertMadeUpValues(Settings.Instance, old, 159);
            Assert.That(File.ReadAllBytes(old), Is.EqualTo(before));
        }

        [Test]
        public void Email_and_Discord_settings_are_read()
        {
            SMTPSettings.Instance.Load(folder.File("email.json"), OldFile("myseq.xml"));
            DiscordSettings.Instance.Load(folder.File("discord.json"), OldFile("discord.xml"));

            AssertMadeUpValues(SMTPSettings.Instance, OldFile("myseq.xml"), 10, "smtpPassword");
            Assert.That(DiscordSettings.Instance.DiscordWebhookUrl, Is.EqualTo(MadeUpValue("discordWebhookUrl", typeof(string)))); // stored encrypted
        }

        [Test]
        public void The_old_file_is_not_used_once_there_is_a_new_one()
        {
            string file = folder.File("settings.json");
            Settings.Instance.RangeCircle = 321;
            Settings.Instance.Save(file);

            Settings.Instance.Load(file, OldFile("prefs.xml"));
            Assert.That(Settings.Instance.RangeCircle, Is.EqualTo(321));
        }

        [Test]
        public void The_old_file_is_used_if_the_new_one_is_damaged()
        {
            string file = folder.Write("settings.json", "{ \"rangeCircle\": 321, \"port");
            Settings.Instance.Load(file, OldFile("prefs.xml"));
            Assert.That(Settings.Instance.RangeCircle, Is.EqualTo(MadeUpValue("rangeCircle", typeof(int))));
        }

        [Test]
        public void Missing_unknown_and_invalid_settings_do_not_affect_the_others()
        {
            XDocument xml = XDocument.Load(OldFile("prefs.xml"), LoadOptions.PreserveWhitespace);
            XElement Setting(string name) => xml.Descendants(name).Single();
            Setting("updateDelay").Remove();
            Setting("port").Value = "not a number";
            Setting("backColor").Element("state").Remove();
            Setting("rangeCircle").AddBeforeSelf(new XElement("somethingElse", "1"));
            string old = folder.File("prefs.xml");
            xml.Save(old, SaveOptions.DisableFormatting);

            Settings.Instance.Load(folder.File("settings.json"), old);

            Settings s = Settings.Instance;
            Assert.That(s.UpdateDelay, Is.EqualTo(200));
            Assert.That(s.Port, Is.EqualTo(5555));
            Assert.That(s.BackColor, Is.EqualTo(Color.Black));
            AssertMadeUpValues(s, old, 156, "port", "backColor");
        }

        [Test]
        public void Settings_before_the_damage_are_kept()
        {
            string text = File.ReadAllText(OldFile("prefs.xml"));
            string old = folder.File("prefs.xml");
            File.WriteAllText(old, text.Substring(0, text.IndexOf("<updateDelay>") + 15));

            Settings.Instance.Load(folder.File("settings.json"), old);

            Assert.That(Settings.Instance.RangeCircle, Is.EqualTo(MadeUpValue("rangeCircle", typeof(int))));
            Assert.That(Settings.Instance.UpdateDelay, Is.EqualTo(200));
        }

        [TestCase("")]
        [TestCase("this is not xml")]
        [TestCase("<?xml version=\"1.0\"?><Other />")]
        public void A_file_without_settings_leaves_them_as_they_are(string text)
        {
            Settings.Instance.RangeCircle = 321;
            Settings.Instance.Load(folder.File("settings.json"), folder.Write("prefs.xml", text));
            Assert.That(Settings.Instance.RangeCircle, Is.EqualTo(321));
        }

        #region Helpers

        private static string OldFile(string name) => Path.Combine(TestContext.CurrentContext.TestDirectory, "OldSettings", name);

        /// <summary>The value the old files have for a setting. Even name lengths give text and colors that are used more than once.</summary>
        private static object MadeUpValue(string name, Type type)
        {
            int length = name.Length;
            bool even = length % 2 == 0;
            if (type == typeof(bool)) return even;
            if (type == typeof(int)) return 1000 + length;
            if (type == typeof(float)) return length + 0.25f;
            if (type == typeof(string)) return even ? "shared text" : " " + name + " <&> p\u00e4ss ";
            if (type == typeof(Size)) return new Size(length + 300, length + 200);
            if (type == typeof(Point)) return new Point(-length, length);
            if (type == typeof(Color)) return even ? Color.Teal : Color.FromArgb(200, length, 20, 30);
            if (type == typeof(FontStyle)) return FontStyle.Bold | FontStyle.Italic;
            return Enum.GetValues(type).GetValue(1);
        }

        private static void AssertMadeUpValues(object settings, string oldFile, int count, params string[] except)
        {
            string[] saved = XDocument.Load(oldFile).Root.Elements().Single().Elements().Single()
                .Elements().Select(e => e.Name.LocalName).ToArray();
            FieldInfo[] fields = settings.GetType().GetFields(AllFields)
                .Where(f => saved.Contains(f.Name) && !except.Contains(f.Name)).ToArray();

            Assert.That(fields, Has.Length.EqualTo(count));
            foreach (FieldInfo field in fields)
                Assert.That(field.GetValue(settings), Is.EqualTo(MadeUpValue(field.Name, field.FieldType)), field.Name);
        }

        #endregion
    }
}
