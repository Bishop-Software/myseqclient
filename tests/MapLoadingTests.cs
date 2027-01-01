using System.Drawing;
using System.IO;
using System.Linq;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    [TestFixture]
    public class MapLoadingTests
    {
        private TempFolder folder;
        private EQData eq;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            eq = new EQData(Settings.Instance);
        }

        [TearDown]
        public void TearDown() => folder.Dispose();

        private MapLine[] Lines => eq.zoneMap.GetLinesReadonly().Cast<MapLine>().ToArray();

        private MapText[] Texts => eq.zoneMap.GetTextsReadonly().Cast<MapText>().ToArray();

        private static string Points(MapLine line) =>
            string.Join(" ", line.aPoints.Cast<MapPoint>().Select(p => $"({p.x},{p.y},{p.z})"));

        // --- .txt maps, the format the client loads for each zone ---

        [Test]
        public void Txt_line_has_x_and_y_flipped()
        {
            Assert.That(eq.zoneMap.loadLoYMapInternal(folder.Write("zone.txt", "L 10.9, -20.5, 3, 40, 50, -6, 255, 128, 1")), Is.True);

            Assert.That(Lines, Has.Length.EqualTo(1));
            Assert.That(Points(Lines[0]), Is.EqualTo("(-10,20,3) (-40,-50,-6)"));
            Assert.That(Lines[0].linePoints, Is.EqualTo(new[] { new PointF(-10, 20), new PointF(-40, -50) }));
            Assert.That(Lines[0].color.ToArgb(), Is.EqualTo(Color.FromArgb(255, 128, 1).ToArgb()));
        }

        [Test]
        public void Txt_label()
        {
            eq.zoneMap.loadLoYMapInternal(folder.Write("zone.txt", "P 10, -20, 3, 0, 0, 255, 3, to_The_Bank"));

            Assert.That(Texts, Has.Length.EqualTo(1));
            Assert.That(Texts[0].text.Trim(), Is.EqualTo("to_The_Bank"));
            Assert.That(new[] { Texts[0].x, Texts[0].y, Texts[0].z }, Is.EqualTo(new[] { -10, 20, 3 }));
            Assert.That(Texts[0].color.ToArgb(), Is.EqualTo(Color.Blue.ToArgb()));
        }

        [TestCase("L 1, 2, 3")]
        [TestCase("L one, 2, 3, 4, 5, 6, 0, 0, 0")]
        [TestCase("Q nonsense")]
        [TestCase("")]
        public void Txt_bad_line_is_skipped_and_the_rest_loads(string bad)
        {
            Assert.That(eq.zoneMap.loadLoYMapInternal(folder.Write("zone.txt", bad, "L 1, 2, 3, 4, 5, 6, 0, 0, 0")), Is.True);
            Assert.That(Lines, Has.Length.EqualTo(1));
        }

        [Test]
        public void Txt_layers_add_to_the_same_map()
        {
            eq.zoneMap.loadLoYMapInternal(folder.Write("zone.txt", "L 1, 2, 3, 4, 5, 6, 0, 0, 0"));
            eq.zoneMap.loadLoYMapInternal(folder.Write("zone_1.txt", "L 7, 8, 9, 10, 11, 12, 0, 0, 0"));
            Assert.That(Lines, Has.Length.EqualTo(2));
        }

        [Test]
        public void Missing_files_are_reported()
        {
            Assert.That(eq.zoneMap.loadLoYMapInternal(folder.File("nowhere.txt")), Is.False);
        }

        [Test]
        public void The_default_map_we_ship_loads()
        {
            string map = Path.Combine(TestContext.CurrentContext.TestDirectory, "maps", "default.txt");
            Assert.That(eq.zoneMap.loadLoYMapInternal(map), Is.True);
            Assert.That(Lines, Has.Length.EqualTo(8));
            Assert.That(Texts.Select(t => t.text), Has.Some.Contains("Welcome to MySEQ!"));
        }

        [Test]
        public void Extents_cover_every_point()
        {
            eq.zoneMap.loadLoYMapInternal(folder.Write("zone.txt", "L 100, -5, 0, -40, 60, 0, 0, 0, 0", "L 0, 0, -7, -1, -300, 8, 0, 0, 0"));
            Assert.That(new[] { eq.zoneMap.minx, eq.zoneMap.maxx, eq.zoneMap.miny, eq.zoneMap.maxy, eq.zoneMap.minz, eq.zoneMap.maxz }, Is.EqualTo(new float[] { -100, 40, -60, 300, -7, 8 }));
        }

        [Test]
        public void Extents_grow_to_include_a_position_but_not_a_far_away_one()
        {
            var map = new ZoneMap(Settings.Instance);
            map.ExpandTo(-1500, 1600);
            map.ExpandTo(1700, -1800);
            map.ExpandTo(0, 0);
            map.ExpandTo(-20000, 20000);
            map.ExpandTo(20000, -20000);

            Assert.That(new[] { map.minx, map.maxx, map.miny, map.maxy }, Is.EqualTo(new float[] { -1500, 1700, -1800, 1600 }));
        }

        // --- joining lines after a load ---

        private void LoadAndOptimize(params string[] lines)
        {
            eq.zoneMap.loadLoYMapInternal(folder.Write("zone.txt", lines));
            eq.zoneMap.OptimizeMap();
        }

        [Test]
        public void Lines_that_meet_at_a_corner_are_joined()
        {
            LoadAndOptimize("L 0, 0, 0, -10, 0, 0, 0, 0, 0", "L -10, 0, 0, -10, -10, 0, 0, 0, 0");
            Assert.That(Lines, Has.Length.EqualTo(1));
            Assert.That(Points(Lines[0]), Is.EqualTo("(0,0,0) (10,0,0) (10,10,0)"));
            Assert.That(Lines[0].linePoints, Is.EqualTo(new[] { new PointF(0, 0), new PointF(10, 0), new PointF(10, 10) }));
        }

        [Test]
        public void A_straight_join_drops_the_middle_point()
        {
            LoadAndOptimize("L 0, 0, 0, -10, 0, 0, 0, 0, 0", "L -10, 0, 0, -20, 0, 0, 0, 0, 0");
            Assert.That(Lines, Has.Length.EqualTo(1));
            Assert.That(Points(Lines[0]), Is.EqualTo("(0,0,0) (20,0,0)"));
        }

        [TestCase("L -10, 0, 0, -10, -10, 0, 255, 0, 0", TestName = "Lines_of_different_colors_stay_separate")]
        [TestCase("L -50, 0, 0, -60, -10, 0, 0, 0, 0", TestName = "Lines_that_do_not_meet_stay_separate")]
        public void Lines_stay_separate(string second)
        {
            LoadAndOptimize("L 0, 0, 0, -10, 0, 0, 0, 0, 0", second);
            Assert.That(Lines, Has.Length.EqualTo(2));
        }
    }
}
