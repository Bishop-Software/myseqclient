using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace myseq
{
    /// <summary>Asks what a mob search looks for, and whether it marks or hides the mobs.</summary>
    public sealed class MobSearchWindow : Form
    {
        public readonly TextBox name = new TextBox { Dock = DockStyle.Fill };
        public readonly ComboBox race = List("Any race"), @class = List("Any class"), type = List("Any type");
        public readonly TextBox lowest = LevelBox("Lowest level"), highest = LevelBox("Highest level");
        public readonly RadioButton mark = new RadioButton { Text = "Mark with a ring", AutoSize = true }, hide = new RadioButton { Text = "Hide", AutoSize = true };
        public readonly Button color = new Button { AccessibleName = "Color", FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false, Size = Dpi.ToScreen(new Size(48, 23)) };
        public readonly Button ok = Command("OK");
        private readonly Button cancel = Command("Cancel");

        private readonly MobSearch search;

        /// <summary>The search with the changes. The one that was given is not changed.</summary>
        public MobSearch Search
        {
            get
            {
                MobSearch changed = search.Copy();
                changed.Name = name.Text.Trim();
                changed.Race = Chosen(race);
                changed.Class = Chosen(@class);
                changed.Kind = (SpawnKind)type.SelectedIndex;
                int? low = Level(lowest), high = Level(highest);
                changed.LowestLevel = low > high ? high : low;
                changed.HighestLevel = low > high ? low : high;
                changed.Hide = hide.Checked;
                changed.Color = color.BackColor;
                return changed;
            }
        }

        public MobSearchWindow(EQData eq, MobSearch search)
        {
            this.search = search;

            name.Text = search.Name;
            Fill(race, eq.RaceNames(), search.Race);
            Fill(@class, eq.ClassNames(), search.Class);
            type.Items.AddRange(Enum.GetNames(typeof(SpawnKind)).Skip(1).ToArray<object>());
            type.SelectedIndex = (int)search.Kind;
            lowest.Text = search.LowestLevel.ToString();
            highest.Text = search.HighestLevel.ToString();
            color.BackColor = search.Color;
            mark.Checked = !search.Hide;
            hide.Checked = search.Hide;

            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            AddRow(table, "&Name", name);
            AddRow(table, "&Race", race);
            AddRow(table, "&Class", @class);
            AddRow(table, "&Type", type);
            AddRow(table, "&Level", Line(lowest, Caption("to"), highest));
            AddRow(table, "Action", Line(mark, color, hide));

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
            buttons.Controls.AddRange(new Control[] { cancel, ok });
            Controls.Add(table);
            Controls.Add(buttons);

            foreach (Control box in new Control[] { name, race, @class, type, lowest, highest })
                box.TextChanged += (s, e) => EnableControls();
            foreach (ComboBox box in new[] { race, @class, type })
                box.SelectedIndexChanged += (s, e) => EnableControls();
            mark.CheckedChanged += (s, e) => EnableControls();
            color.Click += (s, e) => ChooseColor();
            ok.DialogResult = DialogResult.OK;
            cancel.DialogResult = DialogResult.Cancel;
            AcceptButton = ok;
            CancelButton = cancel;
            EnableControls();

            Text = "Mob Search";
            AutoScaleMode = AutoScaleMode.None;
            Padding = new Padding(Dpi.ToScreen(8));
            ClientSize = new Size(Dpi.ToScreen(340), table.GetPreferredSize(Size.Empty).Height + buttons.GetPreferredSize(Size.Empty).Height + 2 * Dpi.ToScreen(12));
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowIcon = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
        }

        private static ComboBox List(string any)
        {
            var list = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            list.Items.Add(any);
            return list;
        }

        private static void Fill(ComboBox list, string[] names, string chosen)
        {
            // The user may have renamed it in the cfg files since
            if (!string.IsNullOrEmpty(chosen) && !names.Contains(chosen))
                names = names.Append(chosen).ToArray();
            list.Items.AddRange(names.ToArray<object>());
            list.SelectedIndex = string.IsNullOrEmpty(chosen) ? 0 : Array.IndexOf(names, chosen) + 1;
        }

        private static TextBox LevelBox(string name)
        {
            var box = new TextBox { AccessibleName = name, Width = Dpi.ToScreen(40), MaxLength = 3 };
            box.KeyPress += (s, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsAsciiDigit(e.KeyChar);
            return box;
        }

        private static Button Command(string text) => new Button { Text = text, AutoSize = true, MinimumSize = Dpi.ToScreen(new Size(88, 26)) };

        private static Label Caption(string text) => new Label { Text = text, AutoSize = true, Margin = new Padding(3, 6, 3, 0) };

        private static FlowLayoutPanel Line(params Control[] controls)
        {
            var line = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            line.Controls.AddRange(controls);
            return line;
        }

        private static void AddRow(TableLayoutPanel table, string caption, Control control)
        {
            table.Controls.Add(Caption(caption));
            table.Controls.Add(control);
        }

        private static string Chosen(ComboBox list) => list.SelectedIndex > 0 ? (string)list.SelectedItem : "";

        private static int? Level(TextBox box) => int.TryParse(box.Text, out int level) ? level : (int?)null;

        private void EnableControls()
        {
            ok.Enabled = !Search.IsEmpty();
            color.Enabled = mark.Checked;
        }

        private void ChooseColor()
        {
            using (var picker = new ColorDialog { Color = color.BackColor, FullOpen = true })
                if (picker.ShowDialog(this) == DialogResult.OK)
                    color.BackColor = picker.Color;
        }
    }
}
