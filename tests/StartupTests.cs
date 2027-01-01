using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Linq;
using myseq;
using NUnit.Framework;
using Structures;
using WeifenLuo.WinFormsUI.Docking;

namespace MySEQ.Tests
{
    /// <summary>Starts the main form with a settings folder of its own, saves the settings and starts it again.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class StartupTests
    {
        private TempFolder prefs, folder;
        private SettingsSnapshot settings;
        private Settings originalSettings;
        private SMTPSettings originalEmail;
        private DiscordSettings originalDiscord;

        [SetUp]
        public void SetUp()
        {
            prefs = new TempFolder();
            folder = new TempFolder();
            originalSettings = Settings.Instance;
            originalEmail = SMTPSettings.Instance;
            originalDiscord = DiscordSettings.Instance;
            settings = new SettingsSnapshot();
            Settings s = Settings.Instance;
            s.MapDir = s.CfgDir = s.FilterDir = s.LogDir = s.TimerDir = folder.Path;
            s.AutoConnect = s.saveSpawnTimers = s.AlwaysOnTop = false;
            s.WindowState = SavedWindowState.Normal;
            s.WindowsPosition = SavedStartPosition.Manual;
            s.WindowsLocation = OnScreen(30, 40);
            s.WindowsSize = new Size(700, 500);
            s.TitleBar = "Test title";
        }

        [TearDown]
        public void TearDown()
        {
            Settings.Instance = originalSettings;
            SMTPSettings.Instance = originalEmail;
            DiscordSettings.Instance = originalDiscord;
            settings.Dispose();
            folder.Dispose();
            prefs.Dispose();
        }

        [Test]
        public void First_start_shows_the_default_layout()
        {
            using (frmMain main = Start())
            {
                Assert.That(Layout(main), Is.EqualTo(DefaultLayout));
                Assert.That(main.Text, Is.EqualTo("Test title"));
                Assert.That(main.TopMost, Is.False);
            }
        }

        [TestCase("")]
        [TestCase("this is not xml")]
        [TestCase("<?xml version=\"1.0\"?><Other />")]
        public void An_unreadable_layout_is_replaced_by_the_default_one(string text)
        {
            prefs.Write("positions.xml", text);

            using (frmMain main = Start())
                Assert.That(Layout(main), Is.EqualTo(DefaultLayout));
        }

        [Test]
        public void A_cut_off_layout_is_replaced_by_the_default_one([Values(4, 2)] int part)
        {
            string file = Path.Combine(prefs.Path, "positions.xml");
            using (frmMain main = Start())
                main.savePrefs();
            string text = File.ReadAllText(file);
            File.WriteAllText(file, text.Substring(0, text.Length - text.Length / part), System.Text.Encoding.Unicode);

            using (frmMain main = Start())
                Assert.That(Layout(main), Is.EqualTo(DefaultLayout));
        }

        [Test]
        public void A_layout_saved_by_docking_library_2_5_is_used()
        {
            File.Copy(Path.Combine(TestContext.CurrentContext.TestDirectory, "OldSettings", "positions.xml"), prefs.File("positions.xml"));

            using (frmMain main = Start())
                Assert.That(Layout(main), Is.EqualTo(new[] { "Document", "DockRight", "DockBottomAutoHide", "DockBottom" }));
        }

        [Test]
        public void Layout_window_and_settings_are_the_same_after_a_restart()
        {
            string[] moved = { "Document", "DockRight", "DockBottom", "Hidden" };
            using (frmMain main = Start())
            {
                main.SpawnList.DockState = DockState.DockRight;
                main.SpawnTimerList.DockState = DockState.DockBottom;
                main.GroundItemList.DockState = DockState.Hidden;
                main.Location = OnScreen(55, 66);
                main.Size = new Size(640, 480);
                main.SpawnList.listView.Columns[2].Width = 123;
                Settings.Instance.RangeCircle = 321;
                SMTPSettings.Instance.SmtpServer = "mail.example";
                DiscordSettings.Instance.DiscordWebhookUrl = "https://discord.example/";
                Assert.That(Layout(main), Is.EqualTo(moved));
                main.savePrefs();
            }

            Assert.That(Directory.GetFiles(prefs.Path).Select(Path.GetFileName),
                Is.EquivalentTo(new[] { "settings.json", "email.json", "discord.json", "positions.xml", "config.ini" }));
            Settings.Instance.RangeCircle = 1;
            Settings.Instance.WindowsLocation = new Point(1, 1);
            SMTPSettings.Instance = null;
            DiscordSettings.Instance = null;

            using (frmMain main = Start())
            {
                Assert.That(Layout(main), Is.EqualTo(moved));
                Assert.That(main.Location, Is.EqualTo(OnScreen(55, 66)));
                Assert.That(main.Size, Is.EqualTo(new Size(640, 480)));
                Assert.That(main.SpawnList.listView.Columns[2].Width, Is.EqualTo(123));
                Assert.That(Settings.Instance.RangeCircle, Is.EqualTo(321));
                Assert.That(SMTPSettings.Instance.SmtpServer, Is.EqualTo("mail.example"));
                Assert.That(DiscordSettings.Instance.DiscordWebhookUrl, Is.EqualTo("https://discord.example/"));
            }
        }

        [Test]
        public void The_toolbar_button_shows_and_hides_the_mob_searches()
        {
            Settings.Instance.ShowMobSearches = true; // but the layout does not have the panel
            using (frmMain main = Start())
            {
                object Item(string name) => typeof(frmMain).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(main);
                var button = (ToolStripButton)Item("toolStripMobSearches");
                var menu = (ToolStripMenuItem)Item("mnuShowMobSearches");
                void Check(bool shown) => Assert.That(new[] { main.SearchPanel.IsShown, button.Checked, menu.Checked, Settings.Instance.ShowMobSearches }, Is.All.EqualTo(shown));

                main.Show();
                Check(false);
                button.PerformClick();
                Check(true);
                button.PerformClick();
                Check(false);
                menu.PerformClick();
                Check(true);
                main.SearchPanel.Close();
                Check(false);
            }
        }

        [Test]
        public void Mob_searches_and_their_panel_are_kept_after_a_restart()
        {
            Settings.Instance.MobSearches = new System.Collections.Generic.List<MobSearch>();
            using (frmMain main = Start())
            {
                Assert.That(main.SearchPanel.DockState, Is.EqualTo(DockState.Unknown), "not shown until it is used");
                main.Show();
                main.toolStripLookupBox.Text = "rat";
                typeof(ToolStripControlHost).GetMethod("OnKeyPress", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(main.toolStripLookupBox, new object[] { new KeyPressEventArgs('\r') });
                Assert.That(main.SearchPanel.DockState, Is.EqualTo(DockState.DockRight));
                Assert.That(Settings.Instance.ShowMobSearches, Is.True);
                main.SearchPanel.DockState = DockState.DockBottom;
                main.savePrefs();
            }
            Settings.Instance.MobSearches = null;

            using (frmMain main = Start())
            {
                Assert.That(Layout(main), Is.EqualTo(DefaultLayout));
                Assert.That(main.SearchPanel.DockState, Is.EqualTo(DockState.DockBottom));
                Assert.That(main.SearchPanel.list.Items.Cast<ListViewItem>().Select(row => row.SubItems[1].Text), Is.EqualTo(new[] { "rat" }));
            }
        }

        [Test]
        public void Settings_from_an_older_version_are_used_and_the_old_files_are_kept()
        {
            string[] names = { "prefs.xml", "myseq.xml", "discord.xml" };
            foreach (string name in names)
            {
                XDocument old = XDocument.Load(Path.Combine(TestContext.CurrentContext.TestDirectory, "OldSettings", name), LoadOptions.PreserveWhitespace);
                foreach (XElement dir in old.Descendants().Where(e => new[] { "mapDir", "filterDir", "cfgDir", "logDir", "timerDir" }.Contains(e.Name.LocalName)))
                {
                    dir.RemoveAttributes();
                    dir.Value = folder.Path;
                }
                old.Descendants("listBackColor").Remove(); // the made-up color is transparent, which lists do not support
                old.Save(prefs.File(name), SaveOptions.DisableFormatting);
            }
            string[] before = names.Select(n => File.ReadAllText(prefs.File(n))).ToArray();

            for (int start = 1; start <= 2; start++)
            {
                using (frmMain main = Start())
                {
                    Assert.That(Settings.Instance.RangeCircle, Is.EqualTo(1011));
                    Assert.That(SMTPSettings.Instance.SmtpPort, Is.EqualTo(1008));
                    Assert.That(DiscordSettings.Instance.DiscordWebhookUrl, Does.Contain("discordWebhookUrl"));
                    main.savePrefs();
                }
                Assert.That(File.Exists(prefs.File("settings.json")), Is.True);
                Assert.That(names.Select(n => File.ReadAllText(prefs.File(n))), Is.EqualTo(before));
                Settings.Instance = null;
                SMTPSettings.Instance = null;
                DiscordSettings.Instance = null;
            }
        }

        [Test]
        public void Docking_arrows_stay_on_the_monitor_in_use()
        {
            PatchController.EnablePerScreenDpi = false;
            using (Start())
                Assert.That(PatchController.EnablePerScreenDpi, Is.True);
        }

        [Test]
        public void A_maximized_window_is_maximized_after_a_restart()
        {
            Settings.Instance.WindowState = SavedWindowState.Maximized;
            for (int start = 1; start <= 2; start++)
            {
                using (frmMain main = Start())
                {
                    Assert.That(main.WindowState, Is.EqualTo(FormWindowState.Maximized), "start " + start);
                    main.savePrefs();
                }
                Settings.Instance = null; // the next start reads the file
            }
        }

        [Test]
        public void A_window_that_was_off_screen_when_saved_opens_on_screen()
        {
            using (frmMain main = Start())
            {
                main.Location = new Point(-20000, -20000);
                Settings.Instance.OptionsWindowsLocation = new Point(-20000, -20000);
                main.savePrefs();
            }

            using (frmMain main = Start())
            {
                Assert.That(main.Bounds, Is.EqualTo(new Rectangle(20, 20, 800, 600)));
                Assert.That(Settings.Instance.OptionsWindowsLocation, Is.EqualTo(new Point(20, 20)));
                Assert.That(Settings.Instance.OptionsWindowsSize, Is.EqualTo(new Size(296, 480)));
            }
        }

        [Test]
        public void A_window_saved_on_a_screen_that_is_gone_opens_on_screen()
        {
            Settings.Instance.WindowsLocation = new Point(-20000, -20000);

            using (frmMain main = Start())
                Assert.That(main.Bounds, Is.EqualTo(new Rectangle(20, 20, 800, 600)));
        }

        [Test]
        public void Alerts_trails_and_the_depth_filter_are_off_after_starting()
        {
            Settings s = Settings.Instance;
            s.EmailAlerts = s.DiscordAlerts = s.CollectMobTrails = s.DepthFilter = true;

            using (Start())
                Assert.That(new[] { s.EmailAlerts, s.DiscordAlerts, s.CollectMobTrails, s.DepthFilter }, Is.All.False);
        }

        [Test]
        public void Lists_have_their_columns_and_fonts()
        {
            Settings s = Settings.Instance;
            s.c1w = 101; s.c9w = 109; s.c10w = 110; s.c11w = 111; s.c12w = 112; s.c13w = 113;
            s.ListFontName = "Arial";
            s.ListFontSize = 11;
            s.ListFontStyle = FontStyle.Bold;
            s.MapLabelFontName = "Arial";
            s.MapLabelFontSize = 10;
            s.TargetInfoFontName = "Arial";
            s.TargetInfoFontSize = 13;

            using (frmMain main = Start())
            {
                Assert.That(Columns(main.SpawnTimerList), Is.EqualTo("Spawn Name 101, Remain 110, Interval 110, Zone 110, " +
                    "X 112, Y 111, Z 113, Count 109, Spawn Time 110, Kill Time 110, Next Spawn 110"));
                Assert.That(Columns(main.GroundItemList), Is.EqualTo("Description 101, Name 101, Spawn Time 110, X 112, Y 111, Z 113"));
                Assert.That(main.SpawnList.listView.Columns, Has.Count.EqualTo(17));
                foreach (ListViewPanel list in new[] { main.SpawnList, main.SpawnTimerList, main.GroundItemList })
                {
                    Assert.That(list.listView.Font, Is.EqualTo(new Font("Arial", 11, FontStyle.Bold)));
                    Assert.That(list.HideOnClose, Is.True);
                }
                Assert.That(new[] { main.SpawnList.TabText, main.SpawnTimerList.TabText, main.GroundItemList.TabText },
                    Is.EqualTo(new[] { "Spawn List", "Spawn Timer List", "Ground Items" }));
                Assert.That(new[] { main.mapCon.drawFont.Size, main.mapCon.drawFont1.Size, main.mapCon.drawFont3.Size },
                    Is.EqualTo(new[] { 10f, 9f, 11f }).Within(0.01));
                Assert.That(main.mapCon.lblMobInfo.Font.Size, Is.EqualTo(13));
                Assert.That(main.mapCon.lblGameClock.Font.Bold, Is.True);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Missing_data_folders_are_replaced_by_the_ones_next_to_the_program(bool set)
        {
            Settings s = Settings.Instance;
            s.MapDir = s.FilterDir = s.CfgDir = s.LogDir = set ? Path.Combine(folder.Path, "gone") : "";

            DataFolders.ReplaceMissing(Settings.Instance, prefs.Path);

            Assert.That(new[] { s.MapDir, s.FilterDir, s.CfgDir, s.LogDir, s.TimerDir }, Is.EqualTo(new[]
            {
                Path.Combine(prefs.Path, "maps"), Path.Combine(prefs.Path, "filters"),
                Path.Combine(prefs.Path, "cfg"), Path.Combine(prefs.Path, "logs"), folder.Path,
            }));
            Assert.That(Directory.GetDirectories(prefs.Path), Has.Length.EqualTo(4));
        }

        [Test]
        public void Copies_of_older_versions_are_deleted()
        {
            folder.Write("aB3x.bin", "an old copy");
            string running = folder.Write("Old2.bin", "a copy that is still running");
            string program = folder.Write("client.exe", "the program");
            string other = folder.Write("my-notes.bin", "not a name that the client made");
            using (File.OpenRead(running))
                Program.DeleteOldCopies(folder.Path);

            Assert.That(Directory.GetFiles(folder.Path), Is.EquivalentTo(new[] { running, program, other }));
        }

        [Test]
        public void Links_open_in_the_browser() =>
            Assert.That(WebLink.StartInfo("https://example.invalid/").UseShellExecute, Is.True);

        #region Helpers

        private static readonly string[] DefaultLayout = { "Document", "DockLeft", "DockLeft", "DockLeft" };

        private frmMain Start() => (frmMain)Activator.CreateInstance(typeof(frmMain), prefs.Path);

        private static Point OnScreen(int x, int y)
        {
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            return new Point(area.X + x, area.Y + y);
        }

        private static string[] Layout(frmMain main) => new DockContent[]
        {
            main.mapPane, main.SpawnList, main.SpawnTimerList, main.GroundItemList
        }.Select(p => p.DockState.ToString()).ToArray();

        private static string Columns(ListViewPanel list) =>
            string.Join(", ", list.listView.Columns.Cast<ColumnHeader>().Select(c => c.Text + " " + c.Width));

        #endregion
    }
}
