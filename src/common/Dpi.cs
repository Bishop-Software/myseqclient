using System;
using System.Drawing;

namespace myseq
{
    /// <summary>
    /// Converts sizes between 100% scaling and the scaling of Windows. Sizes are saved for 100%, so they stay right
    /// when the scaling changes.
    /// </summary>
    public static class Dpi
    {
        /// <summary>1.5 at 150%. It does not change while the client runs. Tests set it.</summary>
        public static float Scale { get; set; } = SystemScale();

        /// <summary>The width of a thin line on the map, in whole pixels so that it stays sharp.</summary>
        public static int ThinLine => Math.Max(1, (int)Scale);

        public static int ToScreen(int size) => Convert(size, Scale);

        public static Size ToScreen(Size size) => new Size(ToScreen(size.Width), ToScreen(size.Height));

        public static int ToSaved(int size) => Convert(size, 1 / Scale);

        public static Size ToSaved(Size size) => new Size(ToSaved(size.Width), ToSaved(size.Height));

        private static int Convert(int size, float scale) => (int)Math.Round(size * scale, MidpointRounding.AwayFromZero);

        private static float SystemScale()
        {
            using (Graphics screen = Graphics.FromHwnd(IntPtr.Zero))
                return screen.DpiX / 96;
        }
    }
}
