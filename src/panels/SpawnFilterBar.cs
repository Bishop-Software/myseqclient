using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Structures;

namespace myseq
{
    /// <summary>The filters above the spawn list: name, race, class, level and type.</summary>
    public sealed class SpawnFilterBar : FlowLayoutPanel
    {
        private const string AnyRace = "Any race", AnyClass = "Any class", AnyType = "Any type";

        private readonly TextBox name = new TextBox
        {
            Name = "name", AccessibleName = "Name", PlaceholderText = "Any name", Width = Dpi.ToScreen(110), Margin = new Padding(0, 0, 3, 2)
        };
        private readonly ComboBox race = List("Race", AnyRace, 110), @class = List("Class", AnyClass, 100), type = List("Type", AnyType, 85);
        private readonly TextBox lowest = LevelBox("Lowest level"), highest = LevelBox("Highest level");
        private readonly CheckBox onMap = new CheckBox { Name = "onMap", Text = "Also on the map", AutoSize = true, Margin = new Padding(3, 4, 0, 0) };
        private readonly Button clear = new Button { Name = "clear", Text = "Clear", AutoSize = true, Margin = new Padding(3, 0, 0, 0), Enabled = false };
        private readonly Button save = new Button { Name = "save", Text = "Save as search", AutoSize = true, Margin = new Padding(3, 0, 0, 0), Enabled = false };
        private readonly Label status = new Label
        {
            Name = "status", AutoSize = true, Visible = false, Margin = new Padding(3, 2, 0, 0), Padding = new Padding(3),
            BackColor = SystemColors.Highlight, ForeColor = Theme.TextOn(SystemColors.Highlight)
        };

        private readonly Settings settings;
        private readonly SpawnFilter filter;
        private readonly Action changed;
        private bool updating;

        /// <param name="changed">Called after the user changed a filter, or whether it is used on the map.</param>
        /// <param name="saveAsSearch">Adds the filter to the mob searches.</param>
        public SpawnFilterBar(SpawnFilter filter, Settings settings, Action changed, Action saveAsSearch)
        {
            this.filter = filter;
            this.settings = settings;
            this.changed = changed;

            Name = "filterBar";
            type.Items.AddRange(Enum.GetNames(typeof(SpawnKind)).Skip(1).ToArray<object>());
            onMap.Checked = settings.HideFilteredOnMap;
            Controls.AddRange(new Control[] { name, race, @class, type, Caption("Level"), lowest, Caption("to"), highest, clear, save, onMap, status });

            // The choices are only looked up when they are needed, so that busy zones stay fast.
            race.Enter += (s, e) => FillRaces();
            race.DropDown += (s, e) => FillRaces();
            @class.Enter += (s, e) => FillClasses();
            @class.DropDown += (s, e) => FillClasses();

            name.TextChanged += (s, e) => Change();
            name.KeyPress += (s, e) => e.Handled = e.KeyChar == (char)Keys.Enter; // it would beep
            race.SelectedIndexChanged += (s, e) => Change();
            @class.SelectedIndexChanged += (s, e) => Change();
            type.SelectedIndexChanged += (s, e) => Change();
            lowest.TextChanged += (s, e) => Change();
            highest.TextChanged += (s, e) => Change();
            clear.Click += (s, e) => { ClearFilter(); changed(); };
            save.Click += (s, e) => saveAsSearch();
            onMap.CheckedChanged += (s, e) => { settings.HideFilteredOnMap = onMap.Checked; changed(); };
        }

        public bool IsTyping => Controls.OfType<TextBox>().Any(box => box.Focused);

        private static ComboBox List(string name, string any, int width)
        {
            var list = new ComboBox
            {
                Name = name.ToLowerInvariant(), AccessibleName = name, DropDownStyle = ComboBoxStyle.DropDownList,
                Width = Dpi.ToScreen(width), DropDownWidth = Dpi.ToScreen(180), Margin = new Padding(0, 0, 3, 2)
            };
            list.Items.Add(any);
            list.SelectedIndex = 0;
            return list;
        }

        private static TextBox LevelBox(string name)
        {
            var box = new TextBox { AccessibleName = name, Width = Dpi.ToScreen(32), MaxLength = 3, Margin = new Padding(0, 0, 3, 2) };
            box.Name = name.Split(' ')[0].ToLowerInvariant();
            box.KeyPress += (s, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsAsciiDigit(e.KeyChar);
            return box;
        }

        private static Label Caption(string text) => new Label { Text = text, AutoSize = true, Margin = new Padding(0, 4, 3, 0) };

        private void FillRaces() => Fill(race, AnyRace, filter.Race, filter.Races());

        private void FillClasses() => Fill(@class, AnyClass, filter.Class, filter.Classes());

        private void Fill(ComboBox list, string any, string chosen, string[] names)
        {
            // The last spawn with the chosen name may be gone, but it is still the filter.
            if (chosen.Length > 0 && !names.Contains(chosen))
                names = names.Append(chosen).ToArray();
            if (list.Items.Cast<string>().Skip(1).SequenceEqual(names))
                return;

            updating = true;
            list.BeginUpdate();
            list.Items.Clear();
            list.Items.Add(any);
            list.Items.AddRange(names.ToArray<object>());
            list.SelectedIndex = chosen.Length == 0 ? 0 : Array.IndexOf(names, chosen) + 1;
            list.EndUpdate();
            updating = false;
        }

        private static string Chosen(ComboBox list) => list.SelectedIndex > 0 ? (string)list.SelectedItem : "";

        private static int? Level(TextBox box) => int.TryParse(box.Text, out int level) ? level : (int?)null;

        private void Change()
        {
            if (updating)
                return;

            string oldRace = filter.Race;
            filter.Name = name.Text.Trim();
            filter.Race = Chosen(race);
            filter.Class = Chosen(@class);
            filter.LowestLevel = Level(lowest);
            filter.HighestLevel = Level(highest);
            filter.Kind = (SpawnKind)Math.Max(0, type.SelectedIndex);

            if (filter.Race != oldRace && filter.Class.Length > 0 && !filter.Classes().Contains(filter.Class))
            {
                filter.Class = "";
                updating = true;
                @class.SelectedIndex = 0;
                updating = false;
            }
            changed();
        }

        /// <summary>Turns all filters off. The caller must still apply that to the list.</summary>
        public void ClearFilter()
        {
            updating = true;
            race.SelectedIndex = @class.SelectedIndex = type.SelectedIndex = 0;
            name.Text = lowest.Text = highest.Text = "";
            updating = false;
            filter.Clear();
        }

        /// <summary>Shows whether a filter is on, and how many spawns it leaves in the list.</summary>
        public void ShowStatus(int listed, int heldBack)
        {
            clear.Enabled = save.Enabled = filter.IsOn;
            status.Text = "Filter on: " + listed + " of " + (listed + heldBack) + " spawns";
            status.Visible = filter.IsOn;
        }
    }
}
