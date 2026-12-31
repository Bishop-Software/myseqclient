using System;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    [TestFixture, Apartment(ApartmentState.STA)]
    public class DpiTests
    {
        private float oldScale;
        private SettingsSnapshot settings;
        private TempFolder prefs;

        [SetUp]
        public void SetUp()
        {
            oldScale = Dpi.Scale;
            settings = new SettingsSnapshot();
            prefs = new TempFolder();
            Settings s = Settings.Instance;
            s.MapDir = s.CfgDir = s.FilterDir = s.LogDir = s.TimerDir = prefs.Path;
            s.AutoConnect = false;
        }

        [TearDown]
        public void TearDown()
        {
            Dpi.Scale = oldScale;
            settings.Dispose();
            prefs.Dispose();
        }

        [Test]
        public void Saved_sizes_do_not_change_over_many_restarts([Values(1f, 1.25f, 1.5f, 1.75f, 2f)] float scale)
        {
            Dpi.Scale = scale;
            for (int size = 0; size < 2000; size++)
                Assert.That(Dpi.ToSaved(Dpi.ToScreen(size)), Is.EqualTo(size));
        }

        [TestCase(1f, 1)]
        [TestCase(1.5f, 1)]
        [TestCase(2f, 2)]
        [TestCase(3f, 3)]
        public void Thin_lines_are_whole_pixels(float scale, int width)
        {
            Dpi.Scale = scale;
            Assert.That(Dpi.ThinLine, Is.EqualTo(width));
        }

        [Test]
        public void The_window_and_columns_are_larger_but_saved_as_they_were([Values(1f, 1.5f, 2f)] float scale)
        {
            Dpi.Scale = scale;
            Settings.Instance.WindowState = SavedWindowState.Normal;
            Settings.Instance.WindowsPosition = SavedStartPosition.Manual;
            Settings.Instance.WindowsLocation = Screen.PrimaryScreen.WorkingArea.Location + new Size(10, 10);
            Settings.Instance.WindowsSize = new Size(400, 300);
            prefs.Write("config.ini", "[SpawnList]", "ColumnWidths=101,33");

            using (var main = (frmMain)Activator.CreateInstance(typeof(frmMain), prefs.Path))
            {
                Assert.That(main.Size, Is.EqualTo(new Size((int)(400 * scale), (int)(300 * scale))));
                Assert.That(main.SpawnList.listView.Columns[0].Width, Is.EqualTo((int)Math.Round(101 * scale, MidpointRounding.AwayFromZero)));
                main.savePrefs();
            }
            Assert.That(Settings.Instance.WindowsSize, Is.EqualTo(new Size(400, 300)));
            string[] widths = new IniFile(prefs.File("config.ini")).ReadValue("SpawnList", "ColumnWidths", "").Split(',');
            Assert.That(widths.Take(2), Is.EqualTo(new[] { "101", "33" }));
        }

        [Test]
        public void Spawns_are_larger_on_the_map()
        {
            float SizeAt(float scale)
            {
                Dpi.Scale = scale;
                using (var map = new MapCon())
                {
                    map.UseSettings(Settings.Instance);
                    const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic;
                    typeof(MapCon).GetMethod("SetSpawnSizes", any).Invoke(map, null);
                    return (float)typeof(MapCon).GetField("SelectSize", any).GetValue(map);
                }
            }
            Assert.That(SizeAt(2), Is.EqualTo(2 * SizeAt(1)));
        }
    }
}
