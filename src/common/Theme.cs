using System.Drawing;
using System.Windows.Forms;
using Structures;

namespace myseq
{
    public enum ColorTheme { Light, Dark, Windows }

    /// <summary>The light or dark colors of the windows. They are chosen when the client starts.</summary>
    public static class Theme
    {
        /// <summary>Call this before a window is created. Windows that are already open keep some of their old colors.</summary>
        public static void Use(ColorTheme theme) => Application.SetColorMode(
            theme == ColorTheme.Dark ? SystemColorMode.Dark :
            theme == ColorTheme.Windows ? SystemColorMode.System : SystemColorMode.Classic);

        public static bool IsDark => Application.IsDarkModeEnabled;

        /// <summary>The background of the lists. White is the default, so the dark theme replaces it. Other colors were chosen by the user.</summary>
        public static Color ListBackground(Settings settings) =>
            IsDark && settings.ListBackColor.ToArgb() == Color.White.ToArgb() ? SystemColors.Window : settings.ListBackColor;

        /// <summary>The background of the spawn information when it does not show a con color.</summary>
        public static Color InfoBackground => IsDark ? SystemColors.Window : Color.White;

        /// <summary>Black or white, whichever is easier to read on the background.</summary>
        public static Color TextOn(Color background) =>
            background.R * 0.299 + background.G * 0.587 + background.B * 0.114 < 110 ? Color.White : Color.Black;

        /// <summary>Changes the text colors that are hard to read on the background of a list.</summary>
        public static Color ListText(Color color, Color background) => ListText(color, background, IsDark);

        public static Color ListText(Color color, Color background, bool darkTheme)
        {
            bool Is(Color a, Color b) => a.ToArgb() == b.ToArgb();

            if (Is(color, Color.Maroon))
                return Color.Red;

            if (Is(background, Color.White))
                return Is(color, Color.White) ? Color.Black : Is(color, Color.Yellow) ? Color.Goldenrod : color;

            if (Is(background, Color.Black) && Is(color, Color.Black))
                return Color.White;

            // Without the dark theme, a dark list was chosen by the user, so the colors stay as they were
            if (darkTheme && TextOn(background) == Color.White)
                return Is(color, Color.Black) ? Color.White :
                    Is(color, Color.Blue) ? Color.CornflowerBlue :
                    Is(color, Color.Gray) ? Color.DarkGray : // it is lighter than Gray
                    Is(color, Color.DarkOrchid) ? Color.MediumOrchid : color;

            return color;
        }
    }
}
