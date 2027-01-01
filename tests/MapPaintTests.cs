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
    /// <summary>What the map control puts on the screen.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class MapPaintTests
    {
        private TempFolder folder;
        private SettingsSnapshot settings;
        private frmMain main;
        private MapCon map;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings s = Settings.Instance;
            s.MapDir = s.CfgDir = s.FilterDir = s.LogDir = s.TimerDir = folder.Path;
            s.AutoConnect = s.saveSpawnTimers = false;
            s.IPAddress1 = "";
            s.WindowState = SavedWindowState.Normal;
            s.WindowsLocation = new Point(30, 30);
            main = new frmMain(folder.Path);
            main.Show();
            map = main.mapCon;
            Settings.Instance.BackColor = Color.Navy;
        }

        [TearDown]
        public void TearDown()
        {
            main.Dispose();
            settings.Dispose();
            folder.Dispose();
        }

        private Color[] Paint()
        {
            using (var picture = new Bitmap(map.Width, map.Height))
            {
                using (Graphics graphics = Graphics.FromImage(picture))
                using (var e = new PaintEventArgs(graphics, map.ClientRectangle))
                    typeof(Control).GetMethod("OnPaint", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(map, new object[] { e });
                return new[] { picture.GetPixel(0, 0), picture.GetPixel(map.Width - 1, map.Height - 1) };
            }
        }

        [Test]
        public void A_paint_shows_the_new_frame()
        {
            main.DrawOpts = DrawOptions.DrawNone;
            Assert.That(Paint().Select(c => c.ToArgb()), Is.All.EqualTo(Color.Navy.ToArgb()));
            Settings.Instance.BackColor = Color.Maroon;
            Assert.That(Paint().Select(c => c.ToArgb()), Is.All.EqualTo(Color.Maroon.ToArgb()), "not the one before");
        }

        [Test]
        public void The_whole_map_is_drawn_after_each_resize()
        {
            main.DrawOpts = DrawOptions.DrawNone;
            foreach (Size size in new[] { new Size(600, 500), new Size(900, 700), new Size(500, 400) })
            {
                main.Size = size;
                Assert.That(Paint().Select(c => c.ToArgb()), Is.All.EqualTo(Color.Navy.ToArgb()), size.ToString());
            }
        }

        [Test]
        public void An_error_while_drawing_does_not_leave_the_map_blank()
        {
            main.DrawOpts = DrawOptions.DrawNone;
            typeof(MapCon).GetField("eq", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(map, null);
            Assert.That(Paint().Select(c => (int)c.A), Is.All.EqualTo(255));
        }
    }
}
