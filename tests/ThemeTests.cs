using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;
using WeifenLuo.WinFormsUI.Docking;

namespace MySEQ.Tests
{
    [TestFixture, Apartment(ApartmentState.STA)]
    public class ThemeTests
    {
        private SettingsSnapshot settings;
        private TempFolder prefs;

        [SetUp]
        public void SetUp()
        {
            settings = new SettingsSnapshot();
            prefs = new TempFolder();
            Settings s = Settings.Instance;
            s.MapDir = s.CfgDir = s.FilterDir = s.LogDir = s.TimerDir = prefs.Path;
            s.AutoConnect = false;
        }

        [TearDown]
        public void TearDown()
        {
            Theme.Use(ColorTheme.Light);
            settings.Dispose();
            prefs.Dispose();
        }

        private frmMain Start(ColorTheme theme)
        {
            Settings.Instance.ColorTheme = theme;
            return (frmMain)Activator.CreateInstance(typeof(frmMain), prefs.Path);
        }

        [Test]
        public void The_saved_theme_is_used_at_the_next_start()
        {
            Settings.Instance.RangeCircle = 123;
            Settings.Instance.Save(prefs.File("settings.json"));
            Settings.Instance.RangeCircle = 456; // not saved by the user
            Settings.Instance.ColorTheme = ColorTheme.Dark;
            Settings.Instance.SaveColorTheme(prefs.File("settings.json"), prefs.File("none.xml"));

            using (Start(ColorTheme.Light))
            {
                Assert.That(Theme.IsDark, Is.True);
                Assert.That(Settings.Instance.ColorTheme, Is.EqualTo(ColorTheme.Dark));
                Assert.That(Settings.Instance.RangeCircle, Is.EqualTo(123), "other changes are not saved with the theme");
            }
        }

        [Test]
        public void The_theme_is_light_by_default()
        {
            using (var main = Start(ColorTheme.Light))
            {
                Assert.That(Theme.IsDark, Is.False);
                Assert.That(main.SpawnList.listView.BackColor.ToArgb(), Is.EqualTo(Color.White.ToArgb()));
            }
        }

        [Test]
        public void Only_the_default_list_color_becomes_dark()
        {
            Settings.Instance.ListBackColor = Color.White;
            using (var main = Start(ColorTheme.Dark))
            {
                Assert.That(main.SpawnList.listView.BackColor.GetBrightness(), Is.LessThan(0.3));
                Settings.Instance.ListBackColor = Color.LightYellow;
                Assert.That(Theme.ListBackground(Settings.Instance), Is.EqualTo(Color.LightYellow));
            }
        }

        // Without the dark theme, the rules are the same as before
        [TestCase("Maroon", "White", false, "Red")]
        [TestCase("White", "White", false, "Black")]
        [TestCase("Yellow", "White", false, "Goldenrod")]
        [TestCase("Black", "Black", false, "White")]
        [TestCase("Blue", "Black", false, "Blue")]
        [TestCase("Gray", "Black", false, "Gray")]
        [TestCase("Blue", "Black", true, "CornflowerBlue")]
        [TestCase("Gray", "Black", true, "DarkGray")]
        [TestCase("DarkOrchid", "Black", true, "MediumOrchid")]
        [TestCase("Yellow", "Black", true, "Yellow")]
        [TestCase("Blue", "LightYellow", true, "Blue")]
        public void List_text_is_readable(string color, string background, bool darkTheme, string expected) =>
            Assert.That(Theme.ListText(Color.FromName(color), Color.FromName(background), darkTheme).ToArgb(), Is.EqualTo(Color.FromName(expected).ToArgb()));

        [Test]
        public void The_information_has_readable_text_on_every_con_color()
        {
            using (var map = new MapCon())
            {
                foreach (Color con in new[] { Color.White, Color.Yellow, Color.PaleGreen, Color.LightGray })
                {
                    map.lblMobInfo.BackColor = con;
                    Assert.That(map.lblMobInfo.ForeColor, Is.EqualTo(Color.Black), con.Name);
                }
                map.lblMobInfo.BackColor = Color.FromArgb(50, 50, 50);
                Assert.That(map.lblMobInfo.ForeColor, Is.EqualTo(Color.White));
            }
        }

        [TestCase("--server=3", 3)]
        [TestCase("--server=0", null)]
        [TestCase("--server=6", null)]
        [TestCase("--server=x", null)]
        [TestCase("something", null)]
        public void Only_a_server_from_the_menu_is_connected_to(string argument, int? server) =>
            Assert.That(Program.ServerToConnect(new[] { "other", argument }), Is.EqualTo(server));

        [Test]
        public void Restarting_saves_the_layout_and_the_timers()
        {
            Settings.Instance.SaveOnExit = true;
            Settings.Instance.saveSpawnTimers = true;
            using (var main = Start(ColorTheme.Light))
            {
                main.Show();
                Assert.That(main.RestartArguments, Is.Null);
                var eq = (EQData)typeof(frmMain).GetField("eq", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(main);
                eq.zoneMap.shortname = "testzone";
                eq.mobsTimers.EnterMap(new EQMap { eq = eq });
                var mob = new SPAWNINFO { Name = "a_rat00", X = 10, Y = 20, Level = 5, Race = 36, Type = 1 };
                eq.mobsTimers.GetRespawned().Add("rat", new SPAWNTIMER(mob, DateTime.Now) { zone = "testzone", SpawnTimer = 60 });
                Settings.Instance.TimerDir = prefs.Path;
                eq.mobsTimers.MustSave = true; // set when a timer changes

                main.CloseAndRestart();
                Assert.That(main.RestartArguments, Is.Empty, "it was not connected, so it does not connect again");
            }
            Assert.That(File.Exists(prefs.File("settings.json")), Is.True);
            Assert.That(File.Exists(prefs.File("positions.xml")), Is.True);
            Assert.That(File.Exists(prefs.File("spawns-testzone.txt")), Is.True);
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        [Test]
        public void The_map_cannot_be_closed([Values(ColorTheme.Light, ColorTheme.Dark)] ColorTheme theme)
        {
            using (var main = Start(theme))
            {
                main.Show();
                Application.DoEvents();
                DockPane pane = main.mapPane.Pane;
                Control strip = pane.Controls.OfType<DockPaneStripBase>().Single();
                for (int x = 0; x < Math.Min(strip.Width, 200); x += 3) // the dark theme draws a close button on the tab
                {
                    var place = (IntPtr)((strip.Height / 2 << 16) | x);
                    SendMessage(strip.Handle, 0x200, IntPtr.Zero, place);
                    SendMessage(strip.Handle, 0x201, (IntPtr)1, place);
                    SendMessage(strip.Handle, 0x202, IntPtr.Zero, place);
                }
                pane.CloseActiveContent();
                Application.DoEvents();
                Assert.That(main.mapPane.IsDisposed, Is.False);
                Assert.That(main.mapPane.IsHidden, Is.False);
                Assert.That(main.mapPane.DockState, Is.EqualTo(DockState.Document));
            }
        }

        [Test]
        public void The_dark_close_button_is_only_on_tabs_that_can_be_closed()
        {
            using (var main = Start(ColorTheme.Dark))
            {
                main.Show();
                Application.DoEvents();
                Assert.That(CloseButtonPixels(main.mapPane.Pane), Is.Zero, "the map");

                main.SpawnList.Show(main.mapPane.Pane, null);
                main.SpawnList.Activate();
                Application.DoEvents();
                Assert.That(main.SpawnList.DockState, Is.EqualTo(DockState.Document));
                Assert.That(CloseButtonPixels(main.mapPane.Pane), Is.Positive, "a list in the map area");

                main.mapPane.Activate();
                Application.DoEvents();
                Assert.That(CloseButtonPixels(main.mapPane.Pane), Is.Zero, "the map again");
            }
        }

        /// <summary>Draws the tabs, and counts what is visible in the picture that was used for the close button.</summary>
        private static int CloseButtonPixels(DockPane pane)
        {
            Control strip = pane.Controls.OfType<DockPaneStripBase>().Single();
            using (var picture = new Bitmap(strip.Width, strip.Height))
                strip.DrawToBitmap(picture, strip.ClientRectangle);

            var button = (Bitmap)pane.DockPanel.Theme.ImageService.TabActive_Close;
            return Enumerable.Range(0, button.Width * button.Height).Count(i => button.GetPixel(i % button.Width, i / button.Width).A != 0);
        }
    }
}
