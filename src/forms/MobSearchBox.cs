using System;
using System.Windows.Forms;

namespace myseq
{
    /// <summary>The box on the toolbar that adds a mob search to the list when Enter is pressed.</summary>
    public sealed class MobSearchBox
    {
        private readonly ToolStripTextBox box;
        private readonly EQData eq;
        private readonly Action added;

        /// <param name="added">Called after a search was added.</param>
        public MobSearchBox(ToolStripTextBox box, EQData eq, Action added)
        {
            this.box = box;
            this.eq = eq;
            this.added = added;

            box.TextBox.PlaceholderText = "Mob Search";
            box.KeyPress += Box_KeyPress;
        }

        private void Box_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar != (char)Keys.Enter)
                return;

            e.Handled = true;
            string text = box.Text.Trim();
            box.Text = "";
            if (text.Length == 0)
                return;

            eq.mobSearches.AddText(text);
            added();
        }
    }
}
