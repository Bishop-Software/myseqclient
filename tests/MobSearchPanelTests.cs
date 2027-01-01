using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>The list of mob searches and the window that changes one.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class MobSearchPanelTests
    {
        private TempFolder folder;
        private SettingsSnapshot settings;
        private EQData eq;
        private MobSearchPanel panel;
        private SPAWNINFO rat;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings s = Settings.Instance;
            s.CfgDir = s.LogDir = s.FilterDir = folder.Path;
            s.HideSearchedInList = false;
            s.MobSearches = new List<MobSearch>
            {
                new MobSearch { Name = "rat", Color = Color.Orange },
                new MobSearch { Name = "snake", Color = Color.Violet, On = false },
                new MobSearch { Name = "scout", Color = Color.White, Hide = true },
            };
            eq = new EQData(s);
            rat = new SPAWNINFO { SpawnID = 7, Name = "a_rat00", Level = 5 };
            eq.GetMobsReadonly().Add(7u, rat);
            eq.mobSearches.Refresh();

            panel = new MobSearchPanel(eq, s) { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-3000, -3000) };
            panel.Show();
        }

        [TearDown]
        public void TearDown()
        {
            panel.Dispose();
            settings.Dispose();
            folder.Dispose();
        }

        private string[] Rows => panel.list.Items.Cast<ListViewItem>()
            .Select(row => (row.Checked ? "x " : "- ") + string.Join("|", row.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(c => c.Text))).ToArray();

        private void Raise(string name, EventArgs e) =>
            typeof(Control).GetMethod("On" + name, BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { e.GetType() }, null).Invoke(panel.list, new object[] { e });

        private void Press(Keys keys) => Raise("KeyDown", new KeyEventArgs(keys));

        private MouseEventArgs On(int row, int column, int clicks = 1)
        {
            Rectangle cell = panel.list.Items[row].SubItems[column].Bounds;
            return new MouseEventArgs(MouseButtons.Left, clicks, cell.Left + cell.Width / 2, cell.Top + cell.Height / 2, 0);
        }

        private Control Find(string name) => panel.Controls.Find(name, true).Single();

        [Test]
        public void The_list_shows_the_searches()
        {
            Assert.That(Rows, Is.EqualTo(new[] { "x 1|rat|Mark||1", "- 2|snake|Mark||0", "x 3|scout|Hide|-|0" }));
            Assert.That(panel.list.Items[0].SubItems[3].BackColor, Is.EqualTo(Color.Orange));
        }

        [Test]
        public void A_tick_turns_a_search_on_or_off()
        {
            panel.list.Items[0].Checked = false;
            Assert.That(rat.isLookup, Is.False);
            Assert.That(Rows[0], Is.EqualTo("- 1|rat|Mark||0"));

            panel.list.Items[0].Checked = true;
            Assert.That(rat.isLookup, Is.True);
        }

        [Test]
        public void A_click_on_the_action_changes_it()
        {
            Raise("MouseClick", On(0, 1));
            Assert.That(eq.IsHiddenOnMap(rat), Is.False, "another column");
            Raise("MouseClick", On(0, 2));
            Assert.That(eq.IsHiddenOnMap(rat), Is.True);
            Raise("MouseClick", On(0, 2));
            Assert.That(eq.IsHiddenOnMap(rat), Is.False);
        }

        [Test]
        public void A_double_click_edits_and_does_not_tick()
        {
            MobSearch asked = null;
            panel.Ask = s => { asked = s; return new MobSearch { Name = "bat" }; };
            panel.list.Items[1].Selected = true;

            Raise("MouseDown", On(1, 1, clicks: 2));
            panel.list.Items[1].Checked = true;
            Raise("MouseUp", On(1, 1));
            Raise("MouseDoubleClick", On(1, 1, clicks: 2));

            Assert.That(asked.Name, Is.EqualTo("snake"));
            Assert.That(asked.On, Is.False);
            Assert.That(eq.mobSearches.All.Select(s => s.Name), Is.EqualTo(new[] { "rat", "bat", "scout" }));
        }

        [Test]
        public void Searches_are_added_unless_the_user_cancels()
        {
            panel.Ask = s => null;
            ((Button)Find("add")).PerformClick();
            Assert.That(Rows, Has.Length.EqualTo(3));

            panel.Ask = s => { s.LowestLevel = 5; return s; };
            ((Button)Find("add")).PerformClick();
            Assert.That(Rows[3], Is.EqualTo("x 4|level 5 and up|Mark||1"));
            Assert.That(rat.lookupNumber, Is.EqualTo("4"));
        }

        [Test]
        public void The_selected_searches_are_removed()
        {
            Assert.That(Find("remove").Enabled || Find("edit").Enabled, Is.False);
            panel.list.Items[0].Selected = panel.list.Items[2].Selected = true;
            Assert.That(Find("remove").Enabled, Is.True);
            Assert.That(Find("edit").Enabled, Is.False);

            Press(Keys.Delete);
            Assert.That(Rows, Is.EqualTo(new[] { "- 1|snake|Mark||0" }));
            Assert.That(rat.isLookup, Is.False);
        }

        [Test]
        public void Keys_move_the_selected_search()
        {
            panel.list.Items[0].Selected = true;
            Press(Keys.Alt | Keys.Down);
            Press(Keys.Alt | Keys.Down);
            Press(Keys.Alt | Keys.Down);
            Assert.That(eq.mobSearches.All.Select(s => s.Name), Is.EqualTo(new[] { "snake", "scout", "rat" }));
            Assert.That(panel.list.SelectedIndices.Cast<int>(), Is.EqualTo(new[] { 2 }));
            Press(Keys.Alt | Keys.Up);
            Assert.That(eq.mobSearches.All.Select(s => s.Name), Is.EqualTo(new[] { "snake", "rat", "scout" }));
        }

        [Test]
        public void Dragging_moves_a_row()
        {
            typeof(MobSearchPanel).GetField("dragged", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(panel, eq.mobSearches.All[0]);
            MouseEventArgs target = On(2, 1);
            Point screen = panel.list.PointToScreen(target.Location);
            Raise("DragOver", new DragEventArgs(new DataObject(), 0, screen.X, screen.Y, DragDropEffects.Move, DragDropEffects.None));
            Assert.That(Rows, Is.EqualTo(new[] { "- 1|snake|Mark||0", "x 2|scout|Hide|-|0", "x 3|rat|Mark||1" }));
        }

        [Test]
        public void The_check_box_sets_whether_the_list_hides_mobs()
        {
            bool changed = false;
            eq.mobSearches.Changed += () => changed = true;
            ((CheckBox)Find("inList")).Checked = true;
            Assert.That(Settings.Instance.HideSearchedInList && changed, Is.True);
        }

        [Test]
        public void The_window_reads_and_changes_a_search()
        {
            eq.Races = new[] { "Human", "Elf" };
            eq.Classes = new[] { "Warrior", "Cleric" };
            var search = new MobSearch { Name = "a", Race = "Elf", Class = "Gone", Kind = SpawnKind.Pet, LowestLevel = 3, Hide = true, Color = Color.Orange, On = false };
            using (var window = new MobSearchWindow(eq, search))
            {
                Assert.That(window.Search.ToString(), Is.EqualTo(search.ToString()));
                Assert.That((window.Search.Hide, window.Search.On, window.color.Enabled), Is.EqualTo((true, false, false)));

                window.name.Text = " b ";
                window.race.SelectedItem = "Human";
                window.@class.SelectedIndex = window.type.SelectedIndex = 0;
                window.lowest.Text = "20";
                window.highest.Text = "10";
                window.mark.Checked = true;
                Assert.That(window.Search.ToString(), Is.EqualTo("b, Human, level 10-20"));
                Assert.That(window.Search.Hide, Is.False);
                Assert.That(window.color.Enabled && window.ok.Enabled, Is.True);
                Assert.That(search.Name, Is.EqualTo("a"), "not changed");

                window.name.Text = window.lowest.Text = window.highest.Text = "";
                window.race.SelectedIndex = 0;
                Assert.That(window.ok.Enabled, Is.False);
            }
        }
    }
}
