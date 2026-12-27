using System.Drawing;
using System.Linq;
using WeifenLuo.WinFormsUI.Docking;

namespace myseq
{
    /// <summary>
    /// The dark theme draws a close button on every tab in the map area, also on the map's tab, which can't be
    /// closed. This hides the button while such a tab is the active one. Tabs that are not active have no button.
    /// </summary>
    internal sealed class DarkTabStrips : DockPanelExtender.IDockPaneStripFactory
    {
        private readonly DockPanelExtender.IDockPaneStripFactory strips;
        private readonly Image[] buttons;
        private readonly Image[] originals;
        private bool shown = true;

        public DarkTabStrips(DockPanelExtender.IDockPaneStripFactory strips, IImageService images)
        {
            this.strips = strips;
            foreach (Image button in new[] { images.TabInactive_Close, images.TabHoverInactive_Close, images.TabPressInactive_Close })
                Draw(button, null);

            buttons = new[]
            {
                images.TabActive_Close, images.TabHoverActive_Close, images.TabPressActive_Close,
                images.TabLostFocus_Close, images.TabHoverLostFocus_Close, images.TabPressLostFocus_Close
            };
            originals = buttons.Select(button => (Image)new Bitmap(button)).ToArray();
        }

        public DockPaneStripBase CreateDockPaneStrip(DockPane pane)
        {
            DockPaneStripBase strip = strips.CreateDockPaneStrip(pane);
            // Comes before the strip draws its tabs. All strips use the same images.
            strip.Paint += (sender, e) => ShowButtons(pane.ActiveContent?.DockHandler.CloseButtonVisible ?? true);
            return strip;
        }

        private void ShowButtons(bool show)
        {
            if (show == shown)
                return;

            shown = show;
            for (int i = 0; i < buttons.Length; i++)
                Draw(buttons[i], show ? originals[i] : null);
        }

        private static void Draw(Image button, Image picture)
        {
            using (Graphics g = Graphics.FromImage(button))
            {
                g.Clear(Color.Transparent);
                if (picture != null)
                    g.DrawImage(picture, new Rectangle(Point.Empty, button.Size));
            }
        }
    }
}
