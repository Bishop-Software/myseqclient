using System.Drawing;
using System.Linq;
using myseq;
using NUnit.Framework;

namespace MySEQ.Tests
{
    /// <summary>Names outside the map are not drawn, but every name that is partly in view is.</summary>
    [TestFixture]
    public class SpawnNameTests
    {
        private static readonly Size View = new Size(120, 80);

        private static bool Draws(string name, Font font, float x, float y)
        {
            using (var picture = new Bitmap(View.Width + 1, View.Height + 1))
            using (Graphics graphics = Graphics.FromImage(picture))
            {
                graphics.DrawString(name, font, Brushes.Black, x - graphics.MeasureString(name, font).Width * 0.5f, y);
                return Enumerable.Range(0, picture.Width * picture.Height).Any(i => picture.GetPixel(i % picture.Width, i / picture.Width).A > 0);
            }
        }

        [Test]
        public void A_name_that_is_skipped_has_no_part_in_view(
            [Values("Arial", "Microsoft Sans Serif", "Courier New", "Arial Black")] string fontName, [Values(8f, 20f)] float size,
            [Values("W", "50: WWWWWWWW", "i", "120: a_goblin_scout00")] string name)
        {
            using (var font = new Font(fontName, size, FontStyle.Bold))
            {
                float height = font.GetHeight(), half = height * (name.Length + 1) / 2;
                // Just outside each edge, where a name would be cut off if the limits were too tight
                foreach (PointF place in new[]
                {
                    new PointF(-half - 1, 30), new PointF(View.Width + half + 1, 30), new PointF(60, -2 * height - 1), new PointF(60, View.Height + height + 1)
                })
                {
                    Assert.That(MapCon.CanSeeName(name, height, place.X, place.Y, View), Is.False);
                    Assert.That(Draws(name, font, place.X, place.Y), Is.False, place.ToString());
                }
            }
        }

        [TestCase(60, 30)]
        [TestCase(-20, 30)]
        [TestCase(140, 30)]
        [TestCase(60, -10)]
        [TestCase(60, 74)]
        public void A_name_at_the_edge_is_drawn(float x, float y)
        {
            using (var font = new Font("Arial", 12))
            {
                Assert.That(Draws("50: a_rat00", font, x, y), Is.True, "partly in view");
                Assert.That(MapCon.CanSeeName("50: a_rat00", font.GetHeight(), x, y, View), Is.True);
            }
        }
    }
}
