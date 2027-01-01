using System.Drawing;
using System.Linq;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>The colors that map lines and labels are drawn with.</summary>
    [TestFixture]
    public class MapColorTests
    {
        private TempFolder folder;
        private SettingsSnapshot settings;
        private ZoneMap map;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings s = Settings.Instance;
            s.MapDir = s.CfgDir = s.LogDir = folder.Path;
            s.ForceDistinct = s.ForceDistinctText = false;
            s.BackColor = Color.White;
            s.FadedLines = 20;

            var eq = new EQData(s);
            map = eq.zoneMap;
            Assert.That(map.loadLoYMapInternal(folder.Write("testzone.txt",
                "L 0, 0, 0, 100, 200, 0, 255, 0, 0", "L 500, 0, 0, 600, 200, 0, 250, 250, 250", "P 1, 2, 3, 250, 250, 250, 2, Bank")), Is.True);
            map.CalculateMapColors();
        }

        [TearDown]
        public void TearDown()
        {
            settings.Dispose();
            folder.Dispose();
        }

        private MapLine Line(int index) => map.GetLinesReadonly().Cast<MapLine>().ElementAt(index);
        private MapText Label => map.GetTextsReadonly().Cast<MapText>().Single();
        private static int Argb(Color color) => color.ToArgb();

        [Test]
        public void Colors_that_are_easy_to_see_stay()
        {
            Assert.That(Argb(Line(0).draw_color), Is.EqualTo(Argb(Color.Red)));
            Assert.That(Argb(Line(0).fade_color), Is.EqualTo(Argb(Color.FromArgb(51, Color.Red))));
        }

        [Test]
        public void Forced_colors_replace_all_others()
        {
            Settings.Instance.ForceDistinct = Settings.Instance.ForceDistinctText = true;
            map.CalculateMapColors();
            Assert.That(new[] { Line(0).draw_color, Line(1).draw_color, Label.draw_color }.Select(Argb), Is.All.EqualTo(Argb(Color.Black)));
        }

        [Test]
        public void Another_background_does_not_change_the_colors_of_the_file()
        {
            Color file = Color.FromArgb(250, 250, 250);
            Assert.That(Argb(Label.draw_color), Is.Not.EqualTo(Argb(file)), "it is hard to see on white");

            Settings.Instance.BackColor = Color.Black;
            map.CalculateMapColors();
            Assert.That(new[] { Line(1).draw_color, Label.draw_color }.Select(Argb), Is.All.EqualTo(Argb(file)));
        }
    }
}
