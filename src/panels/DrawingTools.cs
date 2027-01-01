using System.Collections.Generic;
using System.Drawing;

namespace myseq
{
    /// <summary>Keeps one pen and one brush for each color, because the map is drawn too often to make new ones.</summary>
    internal sealed class DrawingTools
    {
        private readonly Dictionary<int, Pen> pens = new Dictionary<int, Pen>();
        private readonly Dictionary<int, SolidBrush> brushes = new Dictionary<int, SolidBrush>();

        /// <summary>Do not change the style of this pen, because others with this color use it too.</summary>
        public Pen Pen(Color color)
        {
            if (!pens.TryGetValue(color.ToArgb(), out Pen pen))
                pens.Add(color.ToArgb(), pen = new Pen(color));
            return pen;
        }

        public SolidBrush Brush(Color color)
        {
            if (!brushes.TryGetValue(color.ToArgb(), out SolidBrush brush))
                brushes.Add(color.ToArgb(), brush = new SolidBrush(color));
            return brush;
        }
    }
}
