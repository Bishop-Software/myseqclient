using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Structures;

namespace myseq
{
    /// <summary>Lists the alert filters for all zones and for the current zone, and removes them.</summary>
    public class FilterWindow : Form
    {
        private readonly Filters filters;
        private readonly string zone;
        private readonly Action removed;

        public readonly ListView list = new ListView
        {
            View = View.Details, FullRowSelect = true, HideSelection = false, HeaderStyle = ColumnHeaderStyle.Nonclickable, Dock = DockStyle.Fill,
        };
        public readonly Button cmdRemove = Command("&Remove");
        private readonly Button cmdClose = Command("Close");

        /// <param name="zone">The current zone, or null if there is none.</param>
        /// <param name="removed">Called after filters were removed from the files.</param>
        public FilterWindow(Filters filters, string zone, Action removed)
        {
            this.filters = filters;
            this.zone = zone;
            this.removed = removed;

            list.Columns.Add("Name", Dpi.ToScreen(240));
            list.Columns.Add("Type", Dpi.ToScreen(100));
            list.Columns.Add("Zone", Dpi.ToScreen(120));
            list.SelectedIndexChanged += (sender, e) => cmdRemove.Enabled = list.SelectedItems.Count > 0;
            list.KeyDown += (sender, e) =>
            {
                if (e.KeyCode == Keys.Delete)
                    RemoveSelected();
                else if (e.KeyData == (Keys.Control | Keys.A))
                    foreach (ListViewItem item in list.Items)
                        item.Selected = true;
            };
            cmdRemove.Click += (sender, e) => RemoveSelected();
            cmdClose.DialogResult = DialogResult.Cancel;
            CancelButton = cmdClose;

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
            buttons.Controls.AddRange(new Control[] { cmdClose, cmdRemove });
            Controls.Add(list); // first, so that it fills what the buttons leave
            Controls.Add(buttons);

            Text = "Alert Filters";
            AutoScaleMode = AutoScaleMode.None;
            Padding = new Padding(Dpi.ToScreen(8));
            ClientSize = Dpi.ToScreen(new Size(500, 400));
            MinimumSize = Dpi.ToScreen(new Size(320, 200));
            MaximizeBox = MinimizeBox = ShowIcon = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;

            ShowFilters();
        }

        private static Button Command(string text) =>
            new Button { Text = text, AutoSize = true, MinimumSize = Dpi.ToScreen(new Size(88, 26)) };

        private void ShowFilters()
        {
            var all = new List<AlertFilter>();
            try
            {
                if (zone != null)
                    all.AddRange(filters.Read(zone));
                all.AddRange(filters.Read("global"));
            }
            catch (Exception ex) { ShowError("The filters could not be read.", ex); }

            list.BeginUpdate();
            list.Items.Clear();
            // The zone comes before all zones
            foreach (AlertFilter filter in all.OrderBy(f => f.Zone == "global").ThenBy(f => f.Type).ThenBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase))
                list.Items.Add(new ListViewItem(new[] { filter.Name, TypeText(filter.Type), filter.Zone == "global" ? "All zones" : filter.Zone.ToLower() }) { Tag = filter });
            list.EndUpdate();
            cmdRemove.Enabled = false;
        }

        private static string TypeText(FilterType type) =>
            type == FilterType.Primary ? "Primary item" : type == FilterType.Offhand ? "Offhand item" : type.ToString();

        private void RemoveSelected()
        {
            AlertFilter[] selected = list.SelectedItems.Cast<ListViewItem>().Select(item => (AlertFilter)item.Tag).ToArray();
            if (selected.Length == 0)
                return;

            string question = selected.Length == 1 ? "Remove the filter \"" + selected[0].Name + "\"?" : "Remove " + selected.Length + " filters?";
            if (MessageBox.Show(this, question, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try { filters.Remove(selected); }
            catch (Exception ex) { ShowError("The filters could not be removed.", ex); }
            // Also after an error, because some may be removed
            removed();
            ShowFilters();
        }

        private void ShowError(string text, Exception ex)
        {
            LogLib.WriteLine(text, ex);
            MessageBox.Show(this, text + "\r\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
