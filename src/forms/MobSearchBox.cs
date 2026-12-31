using System;
using System.Drawing;
using System.Windows.Forms;

namespace myseq
{
    /// <summary>One mob search box on the toolbar, with its reset button and its lookup (L) or filter (F) button.</summary>
    public sealed class MobSearchBox
    {
        private const string Hint = "Mob Search";

        private readonly int number;
        private readonly ToolStripTextBox box;
        private readonly ToolStripButton lookupMode;
        private readonly EQData eq;
        private readonly Action leaveBox;

        /// <param name="number">0 to 5. Mobs it finds are marked with this number plus one.</param>
        /// <param name="lookupMode">Checked marks the mobs it finds, unchecked hides them.</param>
        /// <param name="leaveBox">Moves the focus elsewhere after a search.</param>
        public MobSearchBox(int number, ToolStripTextBox box, ToolStripButton reset, ToolStripButton lookupMode, EQData eq, Action leaveBox)
        {
            this.number = number;
            this.box = box;
            this.lookupMode = lookupMode;
            this.eq = eq;
            this.leaveBox = leaveBox;

            box.Click += Box_Click;
            box.KeyPress += Box_KeyPress;
            box.Leave += Box_Leave;
            reset.Click += Reset_Click;
            lookupMode.CheckedChanged += LookupMode_CheckedChanged;
        }

        /// <summary>The text to search for, or empty.</summary>
        public string SearchText => TextOf(box);

        public static string TextOf(ToolStripTextBox box) => box.Text == Hint ? "" : box.Text;

        /// <summary>Marks the mobs again if there is a search.</summary>
        public void SearchAgain()
        {
            if (SearchText.Length > 0)
                Search();
        }

        // An empty box or the hint clears this box's marks.
        private void Search()
        {
            string name = SearchText.Replace(" ", "_");
            eq.MarkLookups(number + ":" + name, !lookupMode.Checked);
        }

        private void Box_Click(object sender, EventArgs e)
        {
            if (box.Text == Hint)
            {
                box.Text = "";
                box.ForeColor = SystemColors.WindowText;
            }
        }

        private void Box_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar != (char)Keys.Enter)
                return;

            Search();
            if (box.Text.Length > 0)
                leaveBox();
            e.Handled = true;
        }

        private void Box_Leave(object sender, EventArgs e)
        {
            if (box.Text.Length == 0)
                box.Text = Hint;
            if (box.Text == Hint)
                box.ForeColor = SystemColors.GrayText;
            Search();
        }

        private void Reset_Click(object sender, EventArgs e)
        {
            box.Text = "";
            box.Focus();
            Search();
        }

        private void LookupMode_CheckedChanged(object sender, EventArgs e)
        {
            lookupMode.Text = lookupMode.Checked ? "L" : "F";
            Search();
        }
    }
}
