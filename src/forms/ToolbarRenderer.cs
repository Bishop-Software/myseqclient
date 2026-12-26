using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace myseq
{
    /// <summary>Shades the whole height of the toolbar. The usual shading starts again halfway when the toolbar is larger.</summary>
    public sealed class ToolbarRenderer : ToolStripProfessionalRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            var area = new Rectangle(Point.Empty, e.ToolStrip.Size);
            if (area.Width <= 0 || area.Height <= 0)
                return;

            using (var brush = new LinearGradientBrush(area, ColorTable.ToolStripGradientBegin, ColorTable.ToolStripGradientEnd, LinearGradientMode.Vertical))
                e.Graphics.FillRectangle(brush, area);
        }
    }
}
