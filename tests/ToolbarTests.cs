using System;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>The level and zoom boxes on the toolbar, and the Discord button.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class ToolbarTests
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private TempFolder prefs, folder;
        private SettingsSnapshot settings;
        private DiscordSettings discord;
        private frmMain main;

        [SetUp]
        public void SetUp()
        {
            prefs = new TempFolder();
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            discord = DiscordSettings.Instance;
            Settings s = Settings.Instance;
            s.MapDir = s.CfgDir = s.FilterDir = s.LogDir = s.TimerDir = folder.Path;
            s.AutoConnect = s.saveSpawnTimers = false;
            s.IPAddress1 = "";
            s.WindowsLocation = new Point(30, 30);
            s.LevelOverride = -1;
            main = new frmMain(prefs.Path);
        }

        [TearDown]
        public void TearDown()
        {
            main.Dispose();
            settings.Dispose();
            DiscordSettings.Instance = discord;
            folder.Dispose();
            prefs.Dispose();
        }

        #region Con level

        [TestCase("50", 50)]
        [TestCase("1", 1)]
        [TestCase("106", 106)]
        [TestCase("255", 255)]
        [TestCase("Auto", -1)]
        [TestCase("auto", -1)]
        public void Typed_level_is_used_after_enter_or_leaving_the_box(string text, int expected)
        {
            foreach (string way in new[] { "Enter", "Leave" })
            {
                SetLevel(20);
                main.toolStripLevel.Text = text;

                int messages = way == "Enter" ? PressEnter(main.toolStripLevel) : Raise(main.toolStripLevel, "OnLeave", EventArgs.Empty);

                Assert.That(Settings.Instance.LevelOverride, Is.EqualTo(expected), way);
                Assert.That(Eq.ConLevel, Is.EqualTo(expected), way);
                Assert.That(messages, Is.Zero, way);
            }
        }

        [TestCase("0")]
        [TestCase("256")]
        [TestCase("abc")]
        public void A_wrong_level_is_not_used(string text)
        {
            SetLevel(20);
            main.toolStripLevel.Text = text;

            int messages = Raise(main.toolStripLevel, "OnLeave", EventArgs.Empty);

            Assert.That(messages, Is.EqualTo(1));
            Assert.That(Settings.Instance.LevelOverride, Is.EqualTo(20));
            Assert.That(Eq.ConLevel, Is.EqualTo(20));
            Assert.That(main.toolStripLevel.Text, Is.EqualTo("20"));
        }

        [Test]
        public void Leaving_the_box_without_a_change_keeps_following_the_mob()
        {
            SetLevel(20);
            Eq.SetConLevel(20, "a rat");

            Raise(main.toolStripLevel, "OnLeave", EventArgs.Empty);

            Assert.That(Eq.ConLevelMob, Is.EqualTo("a rat"));
        }

        [TestCase("Auto", -1)]
        [TestCase("105", 105)]
        [TestCase("130", 130)]
        public void Level_chosen_from_the_list_is_used(string text, int expected)
        {
            SetLevel(20);
            Assert.That(main.toolStripLevel.Items, Does.Contain(text));
            main.toolStripLevel.SelectedItem = text;

            Raise(main.toolStripLevel, "OnDropDownClosed", EventArgs.Empty);

            Assert.That(Settings.Instance.LevelOverride, Is.EqualTo(expected));
            Assert.That(Eq.ConLevel, Is.EqualTo(expected));
        }

        [TestCase("toolStripLevel")]
        [TestCase("toolStripScale")]
        public void Closing_a_list_without_choosing_changes_nothing(string box)
        {
            SetLevel(20);
            decimal zoom = main.mapPane.scale.Value;
            var list = (ToolStripComboBox)Get(box);
            list.SelectedIndex = -1;

            Raise(list, "OnDropDownClosed", EventArgs.Empty);

            Assert.That(Settings.Instance.LevelOverride, Is.EqualTo(20));
            Assert.That(main.mapPane.scale.Value, Is.EqualTo(zoom));
        }

        [Test]
        public void Zoom_chosen_from_the_list_is_used()
        {
            object item = main.toolStripScale.Items[main.toolStripScale.Items.Count - 1];
            decimal expected = decimal.Parse(item.ToString().Replace("%", ""), System.Globalization.CultureInfo.InvariantCulture);
            main.toolStripScale.SelectedItem = item;

            Raise(main.toolStripScale, "OnDropDownClosed", EventArgs.Empty);

            Assert.That(main.mapPane.scale.Value, Is.EqualTo(expected));
        }

        #endregion

        #region Discord alerts

        [TestCase(true, "https://server.example/hook", true)]
        [TestCase(false, "https://server.example/hook", false)]
        [TestCase(true, "", false)]
        public void Discord_alerts_are_remembered(bool on, string address, bool expected)
        {
            DiscordSettings.Instance.DiscordWebhookUrl = address;
            Settings.Instance.DiscordAlerts = on;
            Settings.Instance.EmailAlerts = true;
            main.savePrefs();
            main.Dispose();

            main = new frmMain(prefs.Path);

            Assert.That(Settings.Instance.DiscordAlerts, Is.EqualTo(expected));
            Assert.That(((ToolStripButton)Get("toolStripDiscordAlerts")).Checked, Is.EqualTo(expected));
            Assert.That(((ToolStripButton)Get("toolStripDiscordAlerts")).ToolTipText, Is.EqualTo(expected ? "Disable Discord Alerts" : "Enable Discord Alerts"));
            Assert.That(Settings.Instance.EmailAlerts, Is.False, "email needs its password again");
        }

        [Test]
        public void Discord_alerts_are_turned_off_when_the_address_cannot_be_decrypted()
        {
            DiscordSettings.Instance.DiscordWebhookUrl = "https://server.example/hook";
            Settings.Instance.DiscordAlerts = true;
            main.savePrefs();
            main.Dispose();
            prefs.Write("discord.json", "{ \"discordWebhookUrl\": \"dpapi:AAAA\" }");

            main = new frmMain(prefs.Path);

            Assert.That(DiscordSettings.Instance.DiscordWebhookUrl, Is.Empty);
            Assert.That(Settings.Instance.DiscordAlerts, Is.False);
            Assert.That(((ToolStripButton)Get("toolStripDiscordAlerts")).Checked, Is.False);
        }

        #endregion

        #region Helpers

        private object Get(string field) => typeof(frmMain).GetField(field, Any).GetValue(main);

        private EQData Eq => (EQData)Get("eq");

        private void SetLevel(int level)
        {
            Eq.SetConLevel(level);
            main.toolStripLevel.Text = level.ToString();
        }

        private int PressEnter(ToolStripItem item) => Raise(item, "OnKeyPress", new KeyPressEventArgs((char)Keys.Enter));

        /// <summary>Raises an event of a toolbar item. Returns how many messages it showed.</summary>
        private int Raise(ToolStripItem item, string method, EventArgs e)
        {
            using (var boxes = new MessageBoxes(main))
            {
                item.GetType().GetMethod(method, Any, null, new[] { e.GetType() }, null).Invoke(item, new object[] { e });
                return boxes.Count;
            }
        }

        #endregion
    }
}
