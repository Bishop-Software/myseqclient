using System;
using System.Collections;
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
    /// <summary>Saves the spawn list's column widths, and adds filters from the right-click menus.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class SpawnListAndFilterTests
    {
        private const int Columns = 17;

        private TempFolder folder;
        private SettingsSnapshot settings;
        private frmMain main;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings.Instance.CfgDir = Settings.Instance.LogDir = Settings.Instance.FilterDir = folder.Path;
            Settings.Instance.saveSpawnTimers = false;

            // The real constructor loads the user's settings, so build the form without running it.
            main = (frmMain)FormatterServices.GetUninitializedObject(typeof(frmMain));
            GC.SuppressFinalize(main);
            Set("settings", Settings.Instance);
        }

        [TearDown]
        public void TearDown()
        {
            settings.Dispose();
            folder.Dispose();
        }

        #region Column widths

        [Test]
        public void Spawn_list_column_widths_are_the_same_after_a_restart()
        {
            int[] widths = Enumerable.Range(0, Columns).Select(i => 40 + i * 5).ToArray();

            using (ListViewPanel list = StartSpawnList())
            {
                for (int i = 0; i < Columns; i++)
                    list.listView.Columns[i].Width = widths[i];
                Call(main, "SaveSpawnListWidths", ConfigFile);
            }

            for (int restart = 1; restart <= 2; restart++)
                using (ListViewPanel list = StartSpawnList())
                {
                    Assert.That(Widths(list), Is.EqualTo(widths), "restart " + restart);
                    Call(main, "SaveSpawnListWidths", ConfigFile);
                }
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("wide,-5,")]
        public void Missing_or_unreadable_widths_keep_the_defaults(string saved)
        {
            if (saved != null)
                folder.Write("config.ini", "[SpawnList]", "ColumnWidths=" + saved);
            Settings.Instance.c1w = 211;
            Settings.Instance.c2w = 44;
            using (ListViewPanel list = StartSpawnList())
                Assert.That(Widths(list).Take(2), Is.EqualTo(new[] { 211, 44 }));
        }

        [Test]
        public void Saving_widths_keeps_the_depth_filter_entries()
        {
            folder.Write("config.ini", "[Zones]", "QEYNOS=1");
            using (StartSpawnList())
                Call(main, "SaveSpawnListWidths", ConfigFile);
            Assert.That(new IniFile(ConfigFile).ReadValue("Zones", "QEYNOS", ""), Is.EqualTo("1"));
        }

        private string ConfigFile => folder.File("config.ini");

        private ListViewPanel StartSpawnList()
        {
            main.SpawnList = new ListViewPanel(0, Settings.Instance);
            Call(main, "AddSpawnListColumns");
            Call(main, "LoadSpawnListWidths", ConfigFile);
            Assert.That(main.SpawnList.listView.Columns.Count, Is.EqualTo(Columns));
            return main.SpawnList;
        }

        private static int[] Widths(ListViewPanel list) => list.listView.Columns.Cast<ColumnHeader>().Select(c => c.Width).ToArray();

        #endregion

        #region Adding filters

        [TestCase("mnuAddHuntFilter_Click", "hunt")]
        [TestCase("mnuAddCautionFilter_Click", "caution")]
        [TestCase("mnuAddDangerFilter_Click", "danger")]
        [TestCase("mnuAddAlertFilter_Click", "alert")]
        [TestCase("addZoneEmailAlertFilterToolStripMenuItem_Click", "emailAlert")]
        public void The_map_menu_adds_the_name_as_edited(string menuItem, string filterList)
        {
            Assert.That(AddFilter(() => { main.alertAddmobname = "a rat"; return main; }, menuItem, filterList), Is.EqualTo(new[] { "a giant rat" }));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void Each_list_menu_adds_the_name_as_edited(int listType)
        {
            Func<object> list = () =>
            {
                ListViewPanel panel = new[] { main.SpawnList, main.SpawnTimerList, main.GroundItemList }[listType];
                panel.SetComponents(null, null, null, main.filters, main);
                panel.mobname = "a rat";
                return panel;
            };
            Assert.That(AddFilter(list, "mnuAddHuntFilter_Click", "globalHunt"), Is.EqualTo(new[] { "a giant rat" }));
        }

        [Test]
        public void Cancelling_adds_nothing()
        {
            Assert.That(AddFilter(() => { main.alertAddmobname = "a rat"; return main; }, "mnuAddHuntFilter_Click", "hunt", DialogResult.Cancel), Is.Empty);
        }

        /// <summary>Clicks a menu item, changes the name it asks about, and returns the filter list after it is saved and loaded.</summary>
        private string[] AddFilter(Func<object> getOwner, string menuItem, string filterList, DialogResult answer = DialogResult.OK)
        {
            using (main.SpawnList = new ListViewPanel(0, Settings.Instance))
            using (main.SpawnTimerList = new ListViewPanel(1, Settings.Instance))
            using (main.GroundItemList = new ListViewPanel(2, Settings.Instance))
            using (var delay = new System.Timers.Timer(60000))
            using (var typing = new System.Windows.Forms.Timer { Interval = 20 })
            {
                main.filters = new Filters(Settings.Instance);
                main.curZone = "testzone";
                Set("eq", new EQData(Settings.Instance));
                Set("map", new EQMap());
                Set("timDelayAlerts", delay);
                Set("mobSearchBoxes", new MobSearchBox[0]);

                typing.Tick += (s, e) =>
                {
                    frmDialogBox dialog = Application.OpenForms.OfType<frmDialogBox>().FirstOrDefault();
                    if (dialog == null) return;
                    typing.Stop();
                    dialog.dlgTextBox = "a giant rat";
                    dialog.DialogResult = answer;
                };
                typing.Start();
                Call(getOwner(), menuItem, null, EventArgs.Empty);
                return ((ArrayList)typeof(Filters).GetField(filterList).GetValue(main.filters)).Cast<string>().ToArray();
            }
        }

        #endregion

        private void Set(string field, object value) =>
            typeof(frmMain).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(main, value);

        private static void Call(object owner, string method, params object[] args) =>
            owner.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(owner, args);
    }
}
