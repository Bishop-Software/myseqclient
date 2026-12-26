using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;

namespace MySEQ.Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class IconsTests
    {
        private static char[] All() => typeof(Icons).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral).Select(f => (char)f.GetRawConstantValue()).ToArray();

        [TestCaseSource(nameof(All))]
        public void Icon_is_drawn_at_the_size_of_the_screen(char icon)
        {
            using (var button = new ToolStripButton { ImageTransparentColor = Color.White })
            {
                Icons.Set(button, icon);
                if (button.Image == null)
                    Assert.Ignore("Windows has no icon font here");

                Assert.That(button.Image.Size, Is.EqualTo(Dpi.ToScreen(new Size(16, 16))));
                var bitmap = (Bitmap)button.Image;
                int drawn = Enumerable.Range(0, bitmap.Width * bitmap.Height)
                    .Count(i => bitmap.GetPixel(i % bitmap.Width, i / bitmap.Width).A > 128);
                Assert.That(drawn, Is.GreaterThan(10), "it is not empty");
            }
        }
    }
}
