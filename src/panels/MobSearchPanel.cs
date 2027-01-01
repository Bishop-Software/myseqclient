using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Structures;
using WeifenLuo.WinFormsUI.Docking;

namespace myseq
{
    /// <summary>The docked list of mob searches.</summary>
    public sealed class MobSearchPanel : DockContent
    {
        /// <summary>While Windows creates the list, it reports ticks that the user did not change.</summary>
        private sealed class SearchList : ListView
        {
            public bool Creating { get; private set; }

            public event Action Ready;

            protected override void OnHandleCreated(EventArgs e)
            {
                Creating = true;
                base.OnHandleCreated(e);
                Creating = false;
                Ready?.Invoke();
            }
        }

        private const int SearchColumn = 1, ActionColumn = 2, ColorColumn = 3, FoundColumn = 4;

        public readonly ListView list = new SearchList
        {
            Name = "list", View = View.Details, CheckBoxes = true, FullRowSelect = true, AllowDrop = true,
            HeaderStyle = ColumnHeaderStyle.Nonclickable, Dock = DockStyle.Fill
        };
        private readonly Button add = Command("add", "Add..."), edit = Command("edit", "Edit..."), remove = Command("remove", "Remove");
        private readonly CheckBox inList = new CheckBox { Name = "inList", Text = "Also hide in the spawn list", AutoSize = true, Margin = new Padding(3, 6, 0, 0) };

        private readonly EQData eq;
        private readonly Settings settings;
        private bool updating, doubleClick;
        private MobSearch dragged;

        /// <summary>Asks the user to change a search. Returns the new one, or null if they cancel.</summary>
        public Func<MobSearch, MobSearch> Ask;

        public MobSearchPanel(EQData eq, Settings settings)
        {
            this.eq = eq;
            this.settings = settings;
            Ask = search =>
            {
                using (var window = new MobSearchWindow(eq, search))
                    return window.ShowDialog(this) == DialogResult.OK ? window.Search : null;
            };

            Text = TabText = "Mob Searches";
            HideOnClose = true;
            ShowHint = DockState.DockRight;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = Dpi.ToScreen(new Size(300, 300));

            list.Columns.Add("On", Dpi.ToScreen(46));
            list.Columns.Add("Search", Dpi.ToScreen(110));
            list.Columns.Add("Action", Dpi.ToScreen(48));
            list.Columns.Add("Color", Dpi.ToScreen(44));
            list.Columns.Add("Found", Dpi.ToScreen(48), HorizontalAlignment.Right);
            // Stops the blinking when the numbers change
            typeof(Control).GetProperty("DoubleBuffered", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(list, true, null);

            inList.Checked = settings.HideSearchedInList;
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true };
            buttons.Controls.AddRange(new Control[] { add, edit, remove, inList });
            Controls.Add(list); // first, so that it fills what the buttons leave
            Controls.Add(buttons);

            add.Click += (s, e) => Add();
            edit.Click += (s, e) => EditSelected();
            remove.Click += (s, e) => RemoveSelected();
            inList.CheckedChanged += (s, e) =>
            {
                settings.HideSearchedInList = inList.Checked;
                eq.mobSearches.Refresh();
            };

            ((SearchList)list).Ready += ShowSearches;
            list.Resize += (s, e) => FitColumns();
            list.SelectedIndexChanged += (s, e) => EnableButtons();
            list.ItemCheck += List_ItemCheck;
            list.ItemChecked += List_ItemChecked;
            list.MouseDown += List_MouseDown;
            list.MouseUp += (s, e) => doubleClick = false;
            list.MouseClick += List_MouseClick;
            list.MouseDoubleClick += List_MouseDoubleClick;
            list.KeyDown += List_KeyDown;
            list.ItemDrag += List_ItemDrag;
            list.DragOver += List_DragOver;
            VisibleChanged += (s, e) => ShowFound();
            eq.mobSearches.Changed += ShowSearches;
            ShowSearches();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                eq.mobSearches.Changed -= ShowSearches;
            base.Dispose(disposing);
        }

        protected override string GetPersistString() => "MobSearches";

        /// <summary>False if it is closed or was never opened. Behind another tab it still counts as shown.</summary>
        public bool IsShown => DockState != DockState.Unknown && DockState != DockState.Hidden;

        private static Button Command(string name, string text) => new Button { Name = name, Text = text, AutoSize = true, MinimumSize = Dpi.ToScreen(new Size(60, 0)) };

        private MobSearch[] Selected => list.SelectedItems.Cast<ListViewItem>().Select(row => (MobSearch)row.Tag).ToArray();

        private void EnableButtons()
        {
            edit.Enabled = list.SelectedItems.Count == 1;
            remove.Enabled = list.SelectedItems.Count > 0;
        }

        // The search gets the space that the other columns leave.
        private void FitColumns()
        {
            int others = list.Columns.Cast<ColumnHeader>().Sum(c => c.Width) - list.Columns[SearchColumn].Width;
            list.Columns[SearchColumn].Width = Math.Max(Dpi.ToScreen(60), list.ClientSize.Width - others);
        }

        /// <summary>Keeps the rows and changes what is in them, because this is also called while the list handles a click on one.</summary>
        private void ShowSearches()
        {
            MobSearch[] selected = Selected;
            IReadOnlyList<MobSearch> all = eq.mobSearches.All;

            updating = true;
            list.BeginUpdate();
            while (list.Items.Count > all.Count)
                list.Items.RemoveAt(list.Items.Count - 1);
            while (list.Items.Count < all.Count)
                list.Items.Add(new ListViewItem(new[] { "", "", "", "", "" }) { UseItemStyleForSubItems = false });

            for (int i = 0; i < all.Count; i++)
            {
                MobSearch search = all[i];
                ListViewItem row = list.Items[i];
                row.Tag = search;
                row.Text = (i + 1).ToString();
                row.Checked = search.On;
                row.Selected = selected.Contains(search);
                row.SubItems[SearchColumn].Text = search.ToString();
                row.SubItems[ActionColumn].Text = search.Hide ? "Hide" : "Mark";
                row.SubItems[ColorColumn].Text = search.Hide ? "-" : "";
                row.SubItems[ColorColumn].BackColor = search.Hide ? list.BackColor : search.Color;
            }
            list.EndUpdate();
            updating = false;

            EnableButtons();
            ShowFound();
        }

        /// <summary>Shows how many mobs each search finds.</summary>
        public void ShowFound()
        {
            if (list.Items.Count == 0)
                return;

            Dictionary<MobSearch, int> found = eq.mobSearches.Found();
            foreach (ListViewItem row in list.Items)
            {
                string text = found.GetValueOrDefault((MobSearch)row.Tag).ToString();
                if (row.SubItems[FoundColumn].Text != text)
                    row.SubItems[FoundColumn].Text = text;
            }
        }

        /// <summary>Uses the color that the user chose for lists.</summary>
        public void SetBackColor(Color color)
        {
            list.BackColor = color;
            ShowSearches();
        }

        private void Add()
        {
            MobSearch search = Ask(new MobSearch { Color = eq.mobSearches.NextColor() });
            if (search != null)
                eq.mobSearches.Add(search);
        }

        private void EditSelected()
        {
            if (Selected.Length != 1)
                return;

            MobSearch search = Selected[0], changed = Ask(search);
            if (changed != null)
                eq.mobSearches.Replace(search, changed);
        }

        private void RemoveSelected() => eq.mobSearches.Remove(Selected);

        private void List_MouseDown(object sender, MouseEventArgs e) =>
            doubleClick = e.Clicks > 1 && list.HitTest(e.Location).Location != ListViewHitTestLocations.StateImage;

        // A double-click on a row edits it, but the list would also tick it.
        private void List_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (doubleClick && !updating)
                e.NewValue = e.CurrentValue;
        }

        private void List_ItemChecked(object sender, ItemCheckedEventArgs e)
        {
            if (updating || ((SearchList)list).Creating || !(e.Item.Tag is MobSearch search) || search.On == e.Item.Checked)
                return;

            search.On = e.Item.Checked;
            eq.mobSearches.Refresh();
        }

        private bool IsOnAction(Point point)
        {
            ListViewHitTestInfo hit = list.HitTest(point);
            return hit.Item != null && hit.Item.SubItems.IndexOf(hit.SubItem) == ActionColumn;
        }

        private void List_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || !IsOnAction(e.Location))
                return;

            var search = (MobSearch)list.HitTest(e.Location).Item.Tag;
            search.Hide = !search.Hide;
            eq.mobSearches.Refresh();
        }

        private void List_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            ListViewHitTestInfo hit = list.HitTest(e.Location);
            if (e.Button == MouseButtons.Left && hit.Item != null && hit.Location != ListViewHitTestLocations.StateImage && !IsOnAction(e.Location))
                EditSelected();
        }

        private void List_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyData)
            {
                case Keys.Delete: RemoveSelected(); break;
                case Keys.Enter: EditSelected(); break;
                case Keys.Alt | Keys.Up: MoveSelected(-1); break;
                case Keys.Alt | Keys.Down: MoveSelected(1); break;
                default: return;
            }
            e.Handled = e.SuppressKeyPress = true;
        }

        private void MoveSelected(int by)
        {
            if (Selected.Length != 1)
                return;

            MobSearch search = Selected[0];
            eq.mobSearches.Move(search, list.SelectedIndices[0] + by);
            list.SelectedItems[0].Focused = true;
        }

        private void List_ItemDrag(object sender, ItemDragEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            dragged = (MobSearch)((ListViewItem)e.Item).Tag;
            list.DoDragDrop(new DataObject("MySEQ mob search", ""), DragDropEffects.Move);
            dragged = null;
        }

        // The row moves while it is dragged
        private void List_DragOver(object sender, DragEventArgs e)
        {
            if (dragged == null)
                return;

            e.Effect = DragDropEffects.Move;
            Point point = list.PointToClient(new Point(e.X, e.Y));
            ListViewItem over = list.GetItemAt(point.X, point.Y);
            if (over != null && over.Tag != dragged)
                eq.mobSearches.Move(dragged, over.Index);
        }
    }
}
