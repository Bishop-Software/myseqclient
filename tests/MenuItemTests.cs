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
    /// <summary>Clicks the menu items that turn a setting on or off.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class MenuItemTests
    {
        private TempFolder prefs, folder;
        private SettingsSnapshot settings;
        private frmMain main;

        /// <summary>The settings with one menu item, and those that are also in the right-click menu.</summary>
        private static readonly Dictionary<string, string[]> Items = new Dictionary<string, string[]>
        {
            ["ShowMobList"] = new[] { "mnuShowSpawnList" },
            ["ShowMobListTimer"] = new[] { "mnuShowSpawnListTimer" },
            ["ShowGroundItemList"] = new[] { "mnuShowGroundItemList" },
            ["ShowMobSearches"] = new[] { "mnuShowMobSearches" },
            ["ShowListGridLines"] = new[] { "mnuShowListGridLines" },
            ["ShowListSearchBox"] = new[] { "mnuShowListSearchBox" },
            ["ShowSpawnFilters"] = new[] { "mnuShowSpawnFilters" },
            ["CollectMobTrails"] = new[] { "mnuCollectMobTrails" },
            ["ShowNPCs"] = new[] { "mnuShowNPCs" },
            ["ShowCorpses"] = new[] { "mnuShowCorpses" },
            ["ShowPCCorpses"] = new[] { "mnuShowPCCorpses" },
            ["ShowMyCorpse"] = new[] { "mnuShowMyCorpse" },
            ["ShowPlayers"] = new[] { "mnuShowPlayers" },
            ["ShowInvis"] = new[] { "mnuShowInvis" },
            ["ShowMounts"] = new[] { "mnuShowMounts" },
            ["ShowFamiliars"] = new[] { "mnuShowFamiliars" },
            ["ShowPets"] = new[] { "mnuShowPets" },
            ["ShowLookupText"] = new[] { "mnuShowLookupText" },
            ["ShowLookupNumber"] = new[] { "mnuShowLookupNumber" },
            ["AlwaysOnTop"] = new[] { "mnuAlwaysOnTop" },
            ["SaveSpawnLogs"] = new[] { "mnuSaveSpawnLog" },
            ["AutoConnect"] = new[] { "mnuAutoConnect" },
            ["ShowStatusBar"] = new[] { "mnuViewStatusBar" },
            ["ShowToolBar"] = new[] { "mnuViewDepthFilterBar" },
            ["ShowMenuBar"] = new[] { "mnuViewMenuBar", "mnuShowMenuBar" },
            ["ShowLayer1"] = new[] { "mnuShowLayer1", "mnuShowLayer21" },
            ["ShowLayer2"] = new[] { "mnuShowLayer2", "mnuShowLayer22" },
            ["ShowLayer3"] = new[] { "mnuShowLayer3", "mnuShowLayer23" },
            ["UseDynamicAlpha"] = Both("mnuDynamicAlpha"),
            ["ForceDistinct"] = Both("mnuForceDistinct"),
            ["ForceDistinctText"] = Both("mnuForceDistinctText"),
            ["ShowTargetInfo"] = Both("mnuShowTargetInfo"),
            ["SmallTargetInfo"] = Both("mnuSmallTargetInfo"),
            ["AutoSelectEQTarget"] = Both("mnuAutoSelectEQTarget"),
            ["AutoExpand"] = Both("mnuAutoExpand"),
            ["KeepCentered"] = Both("mnuKeepCentered"),
            ["SpawnCountdown"] = Both("mnuSpawnCountdown"),
            ["ShowPCNames"] = Both("mnuShowPCNames"),
            ["ShowNPCNames"] = Both("mnuShowNPCNames"),
            ["ShowNPCCorpseNames"] = Both("mnuShowNPCCorpseNames"),
            ["ShowPlayerCorpseNames"] = Both("mnuShowPlayerCorpseNames"),
            ["ShowPVP"] = Both("mnuShowPVP"),
            ["ShowPVPLevel"] = Both("mnuShowPVPLevel"),
            ["ShowNPCLevels"] = Both("mnuShowNPCLevels"),
            ["FilterMapLines"] = Both("mnuFilterMapLines"),
            ["FilterMapText"] = Both("mnuFilterMapText"),
            ["FilterNPCs"] = Both("mnuFilterNPCs"),
            ["FilterPlayers"] = Both("mnuFilterPlayers"),
            ["FilterSpawnPoints"] = Both("mnuFilterSpawnPoints"),
            ["FilterPlayerCorpses"] = Both("mnuFilterPlayerCorpses"),
            ["FilterGroundItems"] = Both("mnuFilterGroundItems"),
            ["FilterNPCCorpses"] = Both("mnuFilterNPCCorpses"),
        };

        private static readonly Dictionary<DrawOptions, string[]> DrawItems = new Dictionary<DrawOptions, string[]>
        {
            [DrawOptions.GridLines] = new[] { "mnuShowGridLines" },
            [DrawOptions.SpawnTrails] = new[] { "mnuShowMobTrails" },
            [DrawOptions.ZoneText] = Both("mnuShowZoneText"),
            [DrawOptions.SpawnTimers] = Both("mnuShowSpawnPoints"),
        };

        private static string[] Both(string item) => new[] { item, item + "2" };

        // Starting the form takes a while, so the tests share one.
        [OneTimeSetUp]
        public void SetUp()
        {
            prefs = new TempFolder();
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings s = Settings.Instance;
            s.MapDir = s.CfgDir = s.FilterDir = s.LogDir = s.TimerDir = folder.Path;
            s.AutoConnect = s.saveSpawnTimers = false;
            s.IPAddress1 = "";
            s.WindowsLocation = new Point(30, 30);
            Start();
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            main.Dispose();
            settings.Dispose();
            folder.Dispose();
            prefs.Dispose();
        }

        private void Start()
        {
            main?.Dispose();
            main = new frmMain(prefs.Path);
        }

        private static IEnumerable<TestCaseData> EveryItem() =>
            Items.SelectMany(p => p.Value.Select(i => new TestCaseData(p.Key, i).SetName("Item_" + i)));

        [TestCaseSource(nameof(EveryItem))]
        public void Item_changes_its_setting_and_no_other(string setting, string item)
        {
            for (int click = 1; click <= 2; click++)
            {
                bool expected = !(bool)Setting(setting).GetValue(Settings.Instance);
                Dictionary<string, object> before = AllSettings(setting);

                Click(item);

                Assert.That(Setting(setting).GetValue(Settings.Instance), Is.EqualTo(expected));
                foreach (string shown in Items[setting])
                    Assert.That(Item(shown).Checked, Is.EqualTo(expected), shown);
                Assert.That(AllSettings(setting), Is.EqualTo(before));
            }
        }

        private static IEnumerable<TestCaseData> EveryDrawItem() =>
            DrawItems.SelectMany(p => p.Value.Select(i => new TestCaseData(p.Key, i).SetName("Item_" + i)));

        [TestCaseSource(nameof(EveryDrawItem))]
        public void Item_changes_what_the_map_draws(DrawOptions option, string item)
        {
            for (int click = 1; click <= 2; click++)
            {
                DrawOptions expected = Settings.Instance.DrawOptions ^ option;
                Dictionary<string, object> before = AllSettings("DrawOptions");

                Click(item);

                Assert.That(Settings.Instance.DrawOptions, Is.EqualTo(expected));
                Assert.That(main.DrawOpts, Is.EqualTo(expected), "used by the map, also while disconnected");
                foreach (string shown in DrawItems[option])
                    Assert.That(Item(shown).Checked, Is.EqualTo((expected & option) != 0), shown);
                Assert.That(AllSettings("DrawOptions"), Is.EqualTo(before));
            }
        }

        [Test]
        public void Items_are_ticked_like_the_settings_after_starting([Values] bool on)
        {
            // These are always off after starting, or change when a panel is shown
            string[] others = { "CollectMobTrails", "AutoConnect", "ShowMobList", "ShowMobListTimer", "ShowGroundItemList", "ShowMobSearches" };
            foreach (string setting in Items.Keys.Except(others))
                Setting(setting).SetValue(Settings.Instance, on);
            Settings.Instance.DrawOptions = on ? DrawOptions.DrawAll : DrawOptions.DrawNone;

            Start();

            string[] items = Items.Where(p => !others.Contains(p.Key)).SelectMany(p => p.Value).Concat(DrawItems.Values.SelectMany(i => i)).ToArray();
            Assert.That(items.Where(i => Item(i).Checked != on), Is.Empty);
            Assert.That(main.TopMost, Is.EqualTo(on));
            Assert.That(ListGridLines(), Is.All.EqualTo(on));
            foreach (string bar in new[] { "mnuMainMenu", "statusBarStrip", "toolBarStrip" })
                Assert.That(IsShown(bar), Is.EqualTo(on), bar);
        }

        [Test]
        public void Items_change_the_window_and_the_lists()
        {
            foreach (KeyValuePair<string, string> bar in new Dictionary<string, string>
            {
                ["mnuShowMenuBar"] = "mnuMainMenu", ["mnuViewStatusBar"] = "statusBarStrip", ["mnuViewDepthFilterBar"] = "toolBarStrip"
            })
                for (int click = 1; click <= 2; click++)
                {
                    bool before = IsShown(bar.Value);
                    Click(bar.Key);
                    Assert.That(IsShown(bar.Value), Is.Not.EqualTo(before), bar.Key);
                }

            for (int click = 1; click <= 2; click++)
            {
                Click("mnuAlwaysOnTop");
                Assert.That(main.TopMost, Is.EqualTo(Settings.Instance.AlwaysOnTop));
                Click("mnuShowListGridLines");
                Assert.That(ListGridLines(), Is.All.EqualTo(Settings.Instance.ShowListGridLines));
            }
        }

        [TestCase("mnuShowNPCs")]
        [TestCase("mnuShowCorpses")]
        [TestCase("mnuShowPCCorpses")]
        [TestCase("mnuShowMyCorpse")]
        [TestCase("mnuShowPlayers")]
        [TestCase("mnuShowInvis")]
        [TestCase("mnuShowMounts")]
        [TestCase("mnuShowFamiliars")]
        [TestCase("mnuShowPets")]
        [TestCase("mnuShowLookupText")]
        [TestCase("mnuShowLookupNumber")]
        public void Hidden_spawns_are_looked_at_again(string item)
        {
            FieldInfo again = typeof(EQCommunications).GetField("update_hidden", Any);
            object comm = typeof(frmMain).GetField("comm", Any).GetValue(main);
            again.SetValue(comm, false);

            Click(item);

            Assert.That(again.GetValue(comm), Is.True);
        }

        [TestCase("mnuConSoD", "SoDCon")]
        [TestCase("mnuConSoF", "SoFCon")]
        [TestCase("mnuConDefault", "DefaultCon")]
        public void One_con_color_scheme_is_chosen(string item, string setting)
        {
            Click(item);

            foreach (string[] pair in new[] { new[] { "mnuConSoD", "SoDCon" }, new[] { "mnuConSoF", "SoFCon" }, new[] { "mnuConDefault", "DefaultCon" } })
            {
                Assert.That(Item(pair[0]).Checked, Is.EqualTo(pair[0] == item), pair[0]);
                Assert.That(Setting(pair[1]).GetValue(Settings.Instance), Is.EqualTo(pair[1] == setting), pair[1]);
            }
        }

        [Test]
        public void Options_window_updates_the_ticks_and_the_window()
        {
            for (int turn = 1; turn <= 2; turn++)
            {
                bool info = !Settings.Instance.ShowTargetInfo;
                DrawOptions draw = Settings.Instance.DrawOptions
                    ^ (DrawOptions.GridLines | DrawOptions.SpawnTrails | DrawOptions.ZoneText | DrawOptions.SpawnTimers);
                using (var options = new frmOptions(Settings.Instance))
                {
                    options.LoadSettings();
                    options.chkShowTargetInfo.Checked = info;
                    options.SetFgDrawOptions(draw);
                    options.spnUpdateDelay.Value = 300 + turn;
                    options.txtWindowName.Text = "Title " + turn;
                    typeof(frmMain).GetMethod("ApplyOptions", Any).Invoke(main, new object[] { options });
                }

                Assert.That(main.Text, Does.StartWith("Title " + turn));
                Assert.That(((System.Windows.Forms.Timer)typeof(frmMain).GetField("timPackets", Any).GetValue(main)).Interval, Is.EqualTo(300 + turn));
                Assert.That(main.DrawOpts, Is.EqualTo(Settings.Instance.DrawOptions));
                var wrong = Items["ShowTargetInfo"].Where(i => Item(i).Checked != info)
                    .Concat(DrawItems.SelectMany(p => p.Value.Where(i => Item(i).Checked != ((draw & p.Key) != 0))));
                Assert.That(wrong, Is.Empty);
            }
        }

        #region Helpers

        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static PropertyInfo Setting(string name) => typeof(Settings).GetProperty(name);
        private ToolStripMenuItem Item(string name) => (ToolStripMenuItem)typeof(frmMain).GetField(name, Any).GetValue(main);
        private void Click(string name) => Item(name).PerformClick();

        private static Dictionary<string, object> AllSettings(string except) => typeof(Settings).GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0 && p.Name != except)
            .ToDictionary(p => p.Name, p => p.GetValue(Settings.Instance));

        private bool[] ListGridLines() =>
            new[] { main.SpawnList, main.SpawnTimerList, main.GroundItemList }.Select(l => l.listView.GridLines).ToArray();

        /// <summary>Whether a control was told to show, although the form around it is hidden.</summary>
        private bool IsShown(string name)
        {
            MethodInfo getState = typeof(Control).GetMethods(Any).Single(m => m.Name == "GetState");
            object visible = Enum.ToObject(getState.GetParameters()[0].ParameterType, 2);
            return (bool)getState.Invoke(typeof(frmMain).GetField(name, Any).GetValue(main), new[] { visible });
        }

        #endregion
    }
}
