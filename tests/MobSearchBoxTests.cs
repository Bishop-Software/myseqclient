using System;
using System.Collections;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Uses the mob search box on the real toolbar.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class MobSearchBoxTests
    {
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
            Settings.Instance.MobSearches = new System.Collections.Generic.List<MobSearch>();

            // The real constructor loads the user's settings, so only run the parts that build the toolbar.
            main = (frmMain)RuntimeHelpers.GetUninitializedObject(typeof(frmMain));
            typeof(Form).GetConstructor(Type.EmptyTypes).Invoke(main, null);
            eq = new EQData(Settings.Instance);
            Set("settings", Settings.Instance);
            Set("eq", eq);
            Call("InitializeComponent");
            Call("CreateMobSearchBox");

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

        private T Item<T>(string name) =>
            (T)typeof(frmMain).GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(main);

        private ToolStripTextBox Box => main.toolStripLookupBox;

        private void Set(string field, object value) =>
            typeof(frmMain).GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(main, value);

        private void Call(string method, params object[] args) =>
            typeof(frmMain).GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(main, args);

        private static void Raise(ToolStripItem item, string name, EventArgs e) =>
            item.GetType().GetMethod("On" + name, BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { e.GetType() }, null).Invoke(item, new object[] { e });

        private bool Press(char key)
        {
            var e = new KeyPressEventArgs(key);
            Raise(Box, "KeyPress", e);
            return e.Handled;
        }

        #endregion

        [Test]
        public void Enter_adds_the_text_to_the_searches()
        {
            Assert.That(Box.Text, Is.Empty);
            Box.Text = "large rat";
            Assert.That(Press('t'), Is.False);
            Assert.That(rat.isLookup, Is.False, "only Enter starts the search");

            Assert.That(Press('\r'), Is.True);
            Assert.That(rat.isLookup, Is.True);
            Assert.That(rat.hiddenBySearch || snake.isLookup, Is.False);
            Assert.That(Box.Text, Is.Empty, "ready for the next search");

            Box.Text = "L:12";
            Press('\r');
            Assert.That(rat.isLookup && snake.isLookup, Is.True);
            Assert.That(eq.mobSearches.All.Select(s => s.ToString()), Is.EqualTo(new[] { "large rat", "level 12" }));
        }

        [Test]
        public void Enter_on_an_empty_box_adds_nothing([Values("", "  ")] string text)
        {
            Box.Text = text;
            Assert.That(Press('\r'), Is.True);
            Assert.That(eq.mobSearches.All, Is.Empty);
        }

        [Test]
        public void Moving_the_mouse_over_a_list_does_not_interrupt_typing([Values("toolStripLookupBox", "toolStripLevel", "toolStripScale", "toolStripZPos", "toolStripZNeg")] string name)
        {
            var box = Item<ToolStripControlHost>(name);
            var toolbar = Item<ToolStrip>("toolBarStrip");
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
