using System;
using System.Drawing;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

namespace myseq
{
    /// <summary>
    /// The icons of the toolbar and menus. They are characters of the icon font of Windows, drawn at the
    /// size of the screen and in the color of the theme. Both fonts use the same characters.
    /// </summary>
    public static class Icons
    {
        public const char Connect = '\uE768', Disconnect = '\uE71A', ZoomIn = '\uE8A3', ZoomOut = '\uE71F',
            DepthFilter = '\uE81E', Up = '\uE70E', Down = '\uE70D', Undo = '\uE7A7', Email = '\uE715',
            Chat = '\uE8F2', Options = '\uE713', Save = '\uE74E', OpenFolder = '\uE838', Refresh = '\uE72C',
            Grid = '\uE80A', Search = '\uE721', List = '\uE8FD', Download = '\uE896';

        private static readonly Lazy<string> font = new Lazy<string>(() =>
        {
            using (var installed = new InstalledFontCollection())
                return new[] { "Segoe Fluent Icons", "Segoe MDL2 Assets" }
                    .FirstOrDefault(name => installed.Families.Any(family => family.Name == name));
        });

        /// <summary>
        /// Gives a button or menu item its icon. Without the icon font, it keeps the picture it has, or shows its name.
        /// </summary>
        public static void Set(ToolStripItem item, char icon)
        {
            if (font.Value == null)
            {
                if (item.Image == null)
                    item.DisplayStyle = ToolStripItemDisplayStyle.Text;
                return;
            }

            item.ImageTransparentColor = Color.Empty; // the icon may contain the color that was transparent in the old one
            item.Image = Draw(icon, font.Value, ColorOf(icon));
        }

        private static Color ColorOf(char icon) =>
            icon == Connect ? (Theme.IsDark ? Color.FromArgb(108, 203, 95) : Color.FromArgb(15, 123, 15)) :
            icon == Disconnect ? (Theme.IsDark ? Color.FromArgb(255, 120, 110) : Color.FromArgb(196, 43, 28)) :
            SystemColors.ControlText;

        private static Bitmap Draw(char icon, string fontName, Color color)
        {
            Size size = Dpi.ToScreen(new Size(16, 16));
            var bitmap = new Bitmap(size.Width, size.Height);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (var iconFont = new Font(fontName, size.Height, GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(color))
            using (var format = new StringFormat(StringFormat.GenericTypographic)
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoClip | StringFormatFlags.NoWrap // the line is a little higher than the icon
            })
            {
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                graphics.DrawString(icon.ToString(), iconFont, brush, new RectangleF(PointF.Empty, size), format);
            }
            return bitmap;
        }
    }
}
