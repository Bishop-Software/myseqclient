using System.Collections;
using System.Drawing;

namespace myseq
{
    public class MapPoint
    {
        public int x = 0;
        public int y = 0;
        public int z = 0;
    }

    public class MapLine
    {
        public int maxZ;
        public int minZ;
        public string name = "";

        /// <summary>The color in the map file.</summary>
        public Color color;

        /// <summary>The color to draw with. ZoneMap.CalculateMapColors sets this.</summary>
        public Color draw_color;

        /// <summary>The color for lines that the depth filter fades.</summary>
        public Color fade_color;

        public ArrayList aPoints = new ArrayList();
        public PointF[] linePoints;

        public MapPoint Point(int index) => (MapPoint)aPoints[index];
    }

    public class MapText
    {
        public string text = "";
        public int offset = 0;

        /// <summary>The color in the map file.</summary>
        public Color color;

        /// <summary>The color to draw with. ZoneMap.CalculateMapColors sets this.</summary>
        public Color draw_color;

        public int x = 0;
        public int y = 0;
        public int z = 0;
        public int size = 2;
    }
}
