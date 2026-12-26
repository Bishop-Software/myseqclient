using System;
using System.Drawing;
using Structures;

namespace myseq
{
    /// <summary>Changes colors that would be hard to see against the map background.</summary>
    public static class MapColors
    {
        private static int GetColorDiff(Color foreColor, Color backColor)
        {
            int lColDiff, lTmp;

            lColDiff = 0;

            lTmp = Math.Abs(backColor.R - foreColor.R);
            lColDiff = Math.Max(lColDiff, lTmp);

            lTmp = Math.Abs(backColor.G - foreColor.G);
            lColDiff = Math.Max(lColDiff, lTmp);

            lTmp = Math.Abs(backColor.B - foreColor.B);
            lColDiff = Math.Max(lColDiff, lTmp);

            return lColDiff;
        }

        private static Color GetInverseColor(Color foreColor)
        {
            short iFRed, iFGreen, iFBlue;
            iFRed = foreColor.R;
            iFGreen = foreColor.G;
            iFBlue = foreColor.B;

            return Color.FromArgb((int)(192 - iFRed * 0.75), (int)(192 - iFGreen * 0.75), (int)(192 - iFBlue * 0.75));
        }

        public static Color GetDistinctColor(Color foreColor, Color backColor)
        {
            // make sure the fore + back color can be distinguished.
            const int ColorThreshold = 55;

            if (GetColorDiff(foreColor, backColor) >= ColorThreshold)
                return foreColor;
            else
            {
                Color inverseColor = GetInverseColor(foreColor);

                if (GetColorDiff(inverseColor, backColor) > ColorThreshold)
                    return inverseColor;
                else //' if we have grey rgb(127,127,127) the inverse is the same so return black...
                    return Color.Black;
            }
        }

        public static Color GetDistinctColor(Color curColor)
        {
            return GetDistinctColor(curColor, Settings.Instance.BackColor);
        }

        public static Pen GetDistinctColor(Pen curPen)
        {
            curPen.Color = GetDistinctColor(curPen.Color, Settings.Instance.BackColor);
            return curPen;
        }

        public static SolidBrush GetDistinctColor(SolidBrush curBrush)
        {
            curBrush.Color = GetDistinctColor(curBrush.Color, Settings.Instance.BackColor);
            return curBrush;
        }
    }
}
