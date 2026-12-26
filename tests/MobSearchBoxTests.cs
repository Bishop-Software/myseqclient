using System;
using System.Collections;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Uses the six mob search boxes on the real toolbar and checks which mobs they mark.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class MobSearchBoxTests
    {
        private const string Hint = "Mob Search";

        private TempFolder folder;
        private SettingsSnapshot settings;
        private frmMain main;
        private EQData eq;
        private SPAWNINFO rat, snake;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings.Instance.CfgDir = Settings.Instance.LogDir = Settings.Instance.FilterDir = folder.Path;
            Settings.Instance.saveSpawnTimers = false;

            // The real constructor loads the user's settings, so only run the parts that build the toolbar.
            main = (frmMain)FormatterServices.GetUninitializedObject(typeof(frmMain));
            typeof(Form).GetConstructor(Type.EmptyTypes).Invoke(main, null);
            eq = new EQData(Settings.Instance);
            Set("settings", Settings.Instance);
            Set("eq", eq);
            Call("InitializeComponent");
            typeof(frmMain).GetMethod("CreateMobSearchBoxes", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(main, null);

            rat = AddMob(7, "a_large_rat00", 5);
            snake = AddMob(8, "a_snake00", 12);
        }

        [TearDown]
        public void TearDown()
        {
            main.Dispose();
            settings.Dispose();
            folder.Dispose();
        }

        #region Helpers

        private SPAWNINFO AddMob(uint id, string name, int level)
        {
            var mob = new SPAWNINFO { SpawnID = id, Name = name, Level = (byte)level };
            ((Hashtable)typeof(EQData).GetField("mobs", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(eq)).Add(id, mob);
            return mob;
        }

        private T Item<T>(string name, int box) =>
            (T)typeof(frmMain).GetField(name + (box == 0 ? "" : box.ToString()), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(main);

        private ToolStripTextBox Box(int box) => Item<ToolStripTextBox>("toolStripLookupBox", box);
        private ToolStripButton Mode(int box) => Item<ToolStripButton>("toolStripCheckLookup", box);
        private ToolStripButton Reset(int box) => Item<ToolStripButton>("toolStripResetLookup", box);

        private void Set(string field, object value) =>
            typeof(frmMain).GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(main, value);

        private void Call(string method, params object[] args) =>
            typeof(frmMain).GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(main, args);

        private static void Raise(ToolStripItem item, string name, EventArgs e) =>
            item.GetType().GetMethod("On" + name, BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { e.GetType() }, null).Invoke(item, new object[] { e });

        private bool Press(int box, char key)
        {
            var e = new KeyPressEventArgs(key);
            Raise(Box(box), "KeyPress", e);
            return e.Handled;
        }

        private void Click(int box) => Raise(Box(box), "Click", EventArgs.Empty);
        private void Leave(int box) => Raise(Box(box), "Leave", EventArgs.Empty);

        private void Search(int box, string text)
        {
            Click(box);
            Box(box).Text = text;
            Press(box, '\r');
        }

        private void AssertHint(int box)
        {
            Assert.That(Box(box).Text, Is.EqualTo(Hint));
            Assert.That(Box(box).ForeColor, Is.EqualTo(SystemColors.GrayText));
        }

        #endregion

        [Test]
        public void A_box_starts_with_the_hint_in_lookup_mode([Range(0, 5)] int box)
        {
            AssertHint(box);
            Assert.That(Mode(box).Text, Is.EqualTo("L"));
            Assert.That(rat.isLookup, Is.False);
        }

        [Test]
        public void Clicking_clears_the_hint_but_not_a_search([Range(0, 5)] int box)
        {
            Click(box);
            Assert.That(Box(box).Text, Is.Empty);
            Assert.That(Box(box).ForeColor, Is.EqualTo(SystemColors.WindowText));

            Box(box).Text = "rat";
            Click(box);
            Assert.That(Box(box).Text, Is.EqualTo("rat"));
        }

        [Test]
        public void Enter_marks_matching_mobs_with_the_box_number([Range(0, 5)] int box)
        {
            Click(box);
            Box(box).Text = "large rat";
            Assert.That(Press(box, 't'), Is.False);
            Assert.That(rat.isLookup, Is.False, "only Enter starts the search");

            Assert.That(Press(box, '\r'), Is.True);
            Assert.That(rat.isLookup, Is.True);
            Assert.That(rat.lookupNumber, Is.EqualTo((box + 1).ToString()));
            Assert.That(rat.hidden, Is.False);
            Assert.That(snake.isLookup, Is.False);
        }

        [Test]
        public void Enter_on_an_empty_box_clears_the_marks([Range(0, 5)] int box)
        {
            Search(box, "rat");
            Search(box, "");
            Assert.That(rat.isLookup, Is.False);
            Assert.That(Box(box).Text, Is.Empty);
        }

        [Test]
        public void Leaving_searches_or_brings_the_hint_back([Range(0, 5)] int box)
        {
            Click(box);
            Box(box).Text = "rat";
            Leave(box);
            Assert.That(rat.isLookup, Is.True);
            Assert.That(Box(box).Text, Is.EqualTo("rat"));

            Box(box).Text = "";
            Leave(box);
            Assert.That(rat.isLookup, Is.False);
            AssertHint(box);

            Leave(box);
            AssertHint(box);
        }

        [Test]
        public void Reset_clears_the_search([Range(0, 5)] int box)
        {
            Search(box, "rat");
            Reset(box).PerformClick();
            Assert.That(Box(box).Text, Is.Empty);
            Assert.That(rat.isLookup, Is.False);
        }

        [Test]
        public void Filter_mode_hides_matching_mobs([Range(0, 5)] int box)
        {
            Search(box, "rat");
            Mode(box).PerformClick();
            Assert.That(Mode(box).Text, Is.EqualTo("F"));
            Assert.That(rat.hidden, Is.True);
            Assert.That(snake.hidden, Is.False);

            Search(box, "snake");
            Assert.That(snake.hidden, Is.True, "the mode is kept for the next search");
            Leave(box);
            Assert.That(snake.hidden, Is.True);

            Mode(box).PerformClick();
            Assert.That(Mode(box).Text, Is.EqualTo("L"));
            Assert.That(snake.hidden, Is.False);
        }

        [Test]
        public void Changing_the_mode_without_a_search_marks_nothing([Range(0, 5)] int box)
        {
            AddMob(9, "Mob_Search", 1);
            Mode(box).PerformClick();
            Assert.That(eq.GetMobsReadonly().Values.Cast<SPAWNINFO>().Any(m => m.isLookup || m.hidden), Is.False);
        }

        [Test]
        public void Boxes_search_independently()
        {
            Search(1, "rat");
            Search(4, "L:12");
            Mode(4).PerformClick();
            Assert.That(rat.lookupNumber, Is.EqualTo("2"));
            Assert.That(snake.lookupNumber, Is.EqualTo("5"));
            Assert.That(rat.hidden, Is.False);
            Assert.That(snake.hidden, Is.True);

            Reset(4).PerformClick();
            Assert.That(rat.isLookup, Is.True);
            Assert.That(snake.isLookup, Is.False);
        }

        [Test]
        public void Reloading_filters_searches_again([Range(0, 5)] int box)
        {
            Settings.Instance.LogDir = folder.Path;
            main.filters = new Filters(Settings.Instance);
            main.curZone = "testzone";
            Set("map", new EQMap());
            Search(box, "rat");
            Mode(box).PerformClick();
            rat.isLookup = rat.hidden = false;

            // The map isn't set up in this test, so the mobs stay in place.
            main.reloadAlertFiles();

            Assert.That(rat.isLookup, Is.True);
            Assert.That(rat.hidden, Is.True);
        }

        [Test]
        public void Moving_the_mouse_over_a_list_does_not_interrupt_typing([Values("toolStripLookupBox", "toolStripLookupBox1",
            "toolStripLookupBox2", "toolStripLookupBox3", "toolStripLookupBox4", "toolStripLookupBox5",
            "toolStripLevel", "toolStripScale", "toolStripZPos", "toolStripZNeg")] string name)
        {
            var box = Item<ToolStripControlHost>(name, 0);
            var toolbar = Item<ToolStrip>("toolBarStrip", 0);
            foreach (ToolStripItem item in toolbar.Items)
                item.Visible = item == box; // so that none of them are cut off
            box.Enabled = true;

            using (main.mapPane = new MapPane(Settings.Instance))
            using (var list = new ListViewPanel(0, Settings.Instance))
            using (var other = new TextBox())
            using (var window = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-3000, -3000), ShowInTaskbar = false })
            {
                list.SetComponents(eq, null, null, null, main);
                window.Controls.AddRange(new Control[] { list.listView, other, toolbar });
                window.Show();

                box.Focus();
                Assert.That(box.Focused, Is.True);
                MouseEnter(list);
                Assert.That(box.Focused, Is.True, "still typing");

                other.Focus();
                MouseEnter(list);
                Assert.That(list.listView.Focused, Is.True, "otherwise the list takes the focus, so the mouse wheel works");
            }
        }

        private static void MouseEnter(ListViewPanel list) =>
            typeof(ListViewPanel).GetMethod("listView_MouseEnter", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(list, new object[] { null, EventArgs.Empty });
    }
}
