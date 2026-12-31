using System;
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
    /// <summary>Sends zone records to the main form, and uses the map layer and depth filter menus.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class ZoneChangeTests
    {
        private TempFolder folder;
        private SettingsSnapshot settings;
        private frmMain main;
        private EQData eq;
        private System.Timers.Timer alertDelay;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings s = Settings.Instance;
            s.MapDir = s.CfgDir = s.FilterDir = s.LogDir = s.TimerDir = folder.Path;
            s.ShowLayer1 = s.ShowLayer2 = s.ShowLayer3 = s.ShowZoneName = true;
            s.ShowCharName = s.DepthFilter = s.saveSpawnTimers = false;
            s.EmailAlerts = s.DiscordAlerts = s.SaveSpawnLogs = false;

            folder.Write("Zones.ini", "[Zones]", "QEYNOS=South Qeynos");
            foreach (string layer in new[] { "", "_1", "_2", "_3" })
                folder.Write("qeynos" + layer + ".txt", "L 0, 0, 0, 100, 100, 0, 0, 0, 0", "P 1, 2, 3, 0, 0, 0, 3, label" + layer);
            folder.Write("oldzone.map", "Old Zone,oldzone,100,100", "P,oldlabel,Red,10,20,30");

            // The real constructor loads the user's settings, so only run the parts that are needed.
            main = (frmMain)RuntimeHelpers.GetUninitializedObject(typeof(frmMain));
            typeof(Form).GetConstructor(Type.EmptyTypes).Invoke(main, null);
            main.filters = new Filters(Settings.Instance);
            main.reHelper = new RegexHelper();
            main.BaseTitle = "MySEQ";
            main.curZone = main.alertAddmobname = "";
            main.mapPane = new MapPane(Settings.Instance);
            main.mapCon = main.mapPane.mapCon;
            main.SpawnList = new ListViewPanel(0, Settings.Instance);
            main.SpawnTimerList = new ListViewPanel(1, Settings.Instance);
            main.GroundItemList = new ListViewPanel(2, Settings.Instance);
            Set("settings", Settings.Instance);
            Set("eq", eq = new EQData(Settings.Instance));
            Set("comm", new EQCommunications(eq, main, new WindowThread(main)));
            Set("configIni", ConfigIni);
            var map = new EQMap();
            Set("map", map);
            Call("InitializeComponent");
            main.mapCon.SetComponents(main, main.mapPane, eq, map);
            main.mapPane.SetComponents(main, eq);
            map.SetComponents(main.mapCon, main.SpawnList, main.SpawnTimerList, main.GroundItemList, main.mapPane, eq);
            eq.mobsTimers.SetComponents(map);
            Call("CreateMapLoader");
            Call("CreateSettingMenu");
            SetRunning(true);

            alertDelay = (System.Timers.Timer)Get("timDelayAlerts");
            alertDelay.Stop();
        }

        [TearDown]
        public void TearDown()
        {
            alertDelay.Dispose();
            main.SpawnList.Dispose();
            main.SpawnTimerList.Dispose();
            main.GroundItemList.Dispose();
            main.mapPane.Dispose();
            main.Dispose();
            settings.Dispose();
            folder.Dispose();
        }

        #region Zone changes

        [Test]
        public void Zoning_loads_the_map_with_the_chosen_layers([Values] bool one, [Values] bool two, [Values] bool three)
        {
            Settings.Instance.ShowLayer1 = one;
            Settings.Instance.ShowLayer2 = two;
            Settings.Instance.ShowLayer3 = three;

            Zone("qeynos");

            Assert.That(Labels(), Is.EqualTo(QeynosLabels()));
            Assert.That(LabelFile(), Is.EqualTo(folder.Path + @"\qeynos_3.txt"));
            Assert.That(eq.Zoning, Is.False);
        }

        [TestCase("qeynos", "South Qeynos")]
        [TestCase("qeynos_instance", "South Qeynos")]
        [TestCase("oldzone", "oldzone")]
        [TestCase("nomap", "nomap")]
        public void Zoning_shows_the_zone_name(string name, string longName)
        {
            Zone(name);

            string shortName = name.Split('_')[0];
            Assert.That(main.curZone, Is.EqualTo(shortName.ToUpper()));
            Assert.That(((ToolStripItem)Get("toolStripShortName")).Text, Is.EqualTo(shortName.ToUpper()));
            Assert.That(main.mapPane.TabText, Is.EqualTo(longName));
            Assert.That(eq.zoneMap.longname, Is.EqualTo(longName));
            Assert.That(eq.zoneMap.shortname, Is.EqualTo(shortName));
            Assert.That(main.Text, Is.EqualTo("MySEQ - " + longName));
        }

        [Test]
        public void Zone_names_of_the_user_are_used_first()
        {
            eq.cfg.UserFolder = folder.File("user");
            System.IO.Directory.CreateDirectory(eq.cfg.UserFolder);
            string file = System.IO.Path.Combine(eq.cfg.UserFolder, "Zones.ini");

            System.IO.File.WriteAllText(file, "[Zones]\r\nfreporte=My Zone\r\n");
            Zone("Qeynos");
            Assert.That(main.mapPane.TabText, Is.EqualTo("South Qeynos"));

            System.IO.File.WriteAllText(file, "[Zones]\r\nqeynos=My Qeynos\r\n");
            Zone("Qeynos");
            Assert.That(main.mapPane.TabText, Is.EqualTo("My Qeynos"));
        }

        [Test]
        public void Zone_names_are_lower_case_without_a_zones_file()
        {
            System.IO.File.Delete(System.IO.Path.Combine(folder.Path, "Zones.ini"));

            Zone("Qeynos");

            Assert.That(main.mapPane.TabText, Is.EqualTo("qeynos"));
        }

        [Test]
        public void An_old_map_file_is_used_before_the_txt_files()
        {
            folder.Write("oldzone.txt", "P 1, 2, 3, 0, 0, 0, 3, txtlabel");

            Zone("oldzone");

            Assert.That(Labels(), Is.EqualTo(new[] { "oldlabel" }));
            Assert.That(LabelFile(), Is.EqualTo(folder.Path + @"\oldzone.map"));
        }

        [TestCase("CLZ")]
        [TestCase("clz")]
        [TestCase("default")]
        [TestCase("")]
        public void No_map_is_shown_while_zoning(string name)
        {
            Zone("qeynos");
            SetDepthFilter(true);

            Zone(name);

            Assert.That(eq.Zoning, Is.True);
            Assert.That(Labels(), Is.Empty);
            Assert.That(LabelFile(), Is.Empty);
            Assert.That(Settings.Instance.DepthFilter, Is.False);
            Assert.That(main.mapPane.TabText, Is.EqualTo(name.Length == 0 ? "map_pane" : name.ToLower()));

            Zone("qeynos");
            Assert.That(eq.Zoning, Is.False);
            Assert.That(Labels(), Is.EqualTo(QeynosLabels()));
        }

        [Test]
        public void A_zone_without_a_map_shows_an_empty_one()
        {
            Zone("qeynos");

            Zone("nomap");

            Assert.That(Labels(), Is.Empty);
            Assert.That(LabelFile(), Is.Empty);
            Assert.That(eq.Zoning, Is.False);
            Assert.That(TimerZone(), Is.EqualTo("nomap"), "its spawn timers are kept");
        }

        [Test]
        public void Zoning_mutes_alerts_and_stops_collecting_trails()
        {
            var trails = (ToolStripMenuItem)Get("mnuCollectMobTrails");
            trails.Checked = Settings.Instance.CollectMobTrails = true;
            eq.alerts.EnablePlayAlerts();

            Zone("qeynos");

            Assert.That(AlertsPlay(), Is.False);
            Assert.That(alertDelay.Enabled, Is.True);
            Assert.That(trails.Checked || Settings.Instance.CollectMobTrails, Is.False);
        }

        #endregion

        #region Depth filter

        [Test]
        public void Zoning_uses_the_depth_filter_saved_for_the_zone(
            [Values("0", "1", "", null)] string saved, [Values] bool before)
        {
            if (saved != null)
                folder.Write("config.ini", "[Zones]", saved.Length > 0 ? "QEYNOS=" + saved : "OTHER=1");
            SetDepthFilter(before);

            Zone("qeynos");

            Assert.That(Settings.Instance.DepthFilter, Is.EqualTo(saved == "1"));
            Assert.That(DepthMenus(), Is.All.EqualTo(saved == "1"));
        }

        [TestCase("mnuDepthFilter")]
        [TestCase("mnuDepthFilter2")]
        [TestCase("toolStripDepthFilterButton")]
        public void The_depth_filter_is_remembered_for_the_zone(string item)
        {
            Zone("qeynos");
            Click(item);
            Assert.That(Settings.Instance.DepthFilter, Is.True);

            Zone("nomap");
            Assert.That(Settings.Instance.DepthFilter, Is.False);

            Zone("qeynos");
            Assert.That(Settings.Instance.DepthFilter, Is.True);
            Click(item);
            Zone("qeynos");
            Assert.That(Settings.Instance.DepthFilter, Is.False);
        }

        #endregion

        #region Layers

        [Test]
        public void Layer_menus_change_the_layer_and_the_map(
            [Values(1, 2, 3)] int layer, [Values("mnuShowLayer", "mnuShowLayer2")] string menu)
        {
            foreach (string name in new[] { "mnuShowLayer" + layer, "mnuShowLayer2" + layer })
                ((ToolStripMenuItem)Get(name)).Checked = true;
            Zone("qeynos");

            foreach (bool on in new[] { false, true })
            {
                Click(menu + layer);

                Assert.That(typeof(Settings).GetProperty("ShowLayer" + layer).GetValue(Settings.Instance), Is.EqualTo(on));
                Assert.That(((ToolStripMenuItem)Get("mnuShowLayer" + layer)).Checked, Is.EqualTo(on));
                Assert.That(((ToolStripMenuItem)Get("mnuShowLayer2" + layer)).Checked, Is.EqualTo(on));
                Assert.That(Labels(), Is.EqualTo(QeynosLabels()));
                Assert.That(LabelFile(), Is.EqualTo(folder.Path + @"\qeynos_3.txt"));
                Assert.That(TimerZone(), Is.EqualTo("qeynos"));
            }
        }

        [Test]
        public void Changing_a_layer_keeps_the_zone_name()
        {
            Zone("qeynos");

            Click("mnuShowLayer1");

            Assert.That(eq.zoneMap.longname, Is.EqualTo("South Qeynos"));
            Assert.That(main.Text, Is.EqualTo("MySEQ - South Qeynos"));
        }

        [Test]
        public void Changing_a_layer_keeps_an_old_map_file()
        {
            Zone("oldzone");

            Click("mnuShowLayer1");

            Assert.That(Labels(), Is.EqualTo(new[] { "oldlabel" }));
        }

        [Test]
        public void Changing_a_layer_in_a_zone_without_a_map_keeps_its_spawn_timers()
        {
            Zone("nomap");

            Click("mnuShowLayer1");

            Assert.That(TimerZone(), Is.EqualTo("nomap"));
            Assert.That(eq.zoneMap.longname, Is.EqualTo("nomap"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Changing_a_layer_mutes_alerts_for_mobs_that_are_already_up(bool running)
        {
            Zone("qeynos");
            alertDelay.Stop();
            eq.alerts.EnablePlayAlerts();
            SetRunning(running);

            Click("mnuShowLayer1"); // this clears the spawns, so the server's next reply adds them all again

            Assert.That(AlertsPlay(), Is.False);
            Assert.That(alertDelay.Enabled, Is.EqualTo(running), "they come back on later, but only while connected");
        }

        #endregion

        #region Opened maps and labels

        [TestCase("qeynos.txt", "qeynos", "label")]
        [TestCase("qeynos_2.txt", "qeynos", "label_2")]
        [TestCase("oldzone.map", "oldzone", "oldlabel")]
        public void An_opened_map_is_reloaded_from_its_own_folder(string file, string name, string label)
        {
            string files = folder.Path;
            Settings.Instance.MapDir = @"C:\no such folder";
            var maps = (MapLoader)Get("maps");

            Assert.That(maps.OpenFile(System.IO.Path.Combine(files, file)), Is.EqualTo(name));
            Assert.That(Labels(), Is.EqualTo(new[] { label }));

            Click("mnuShowLayer1");
            Assert.That(Labels(), Is.EqualTo(name == "oldzone" ? new[] { "oldlabel" } : QeynosLabels()));
            Assert.That(LabelFile(), Is.Empty, "it may not be the map of the player's zone");
        }

        [Test]
        public void Changing_a_layer_before_any_map_is_loaded_only_changes_the_setting()
        {
            Click("mnuShowLayer1");

            Assert.That(Labels(), Is.Empty);
        }

        [TestCase("qeynos_3.txt", "en-US")]
        [TestCase("qeynos_3.txt", "de-DE")]
        [TestCase("oldzone.map", "en-US")]
        [TestCase("oldzone.map", "de-DE")]
        public void An_added_label_is_there_after_zoning_back(string file, string language)
        {
            var before = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo(language);
                string path = System.IO.Path.Combine(folder.Path, file);
                string text = System.IO.File.ReadAllText(path).TrimEnd();
                System.IO.File.WriteAllText(path, text); // some map files do not end with a line break
                string zone = file.Split('_', '.')[0];
                Zone(zone);
                string[] labels = Labels();

                for (int i = 1; i <= 2; i++)
                    MapLabels.AppendLine(LabelFile(), MapLabels.FileLine(LabelFile(), "The Bank" + i, System.Drawing.Color.Red, 2, 12.5f, -20.25f, 3));
                Zone("nomap");
                Zone(zone);

                string space = file.EndsWith(".map") ? " " : "_";
                Assert.That(Labels(), Is.EqualTo(labels.Concat(new[] { "The" + space + "Bank1", "The" + space + "Bank2" })));
                MapText added = eq.zoneMap.GetTextsReadonly().Cast<MapText>().Last();
                Assert.That(new[] { added.x, added.z }, Is.EqualTo(new[] { file.EndsWith(".map") ? 13 : 12, 3 }));
                Assert.That(added.y, Is.EqualTo(-20));
                Assert.That(added.color.Color.ToArgb(), Is.EqualTo(System.Drawing.Color.Red.ToArgb()));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
        }

        [TestCase(DialogResult.Yes)]
        [TestCase(DialogResult.No)]
        public void Saving_a_label_turns_on_the_layer_it_is_in(DialogResult answer)
        {
            Settings.Instance.ShowLayer3 = false;
            Zone("qeynos");
            using (var boxes = new MessageBoxes(main, answer))
            using (var timer = new System.Windows.Forms.Timer { Interval = 30 })
            {
                timer.Tick += (sender, e) =>
                {
                    foreach (frmAddMapText window in Application.OpenForms.OfType<frmAddMapText>())
                        window.DialogResult = DialogResult.OK;
                };
                timer.Start();
                main.addMapText("Bank");
                Assert.That(boxes.Count, Is.EqualTo(1));
            }

            bool saved = answer == DialogResult.Yes;
            Assert.That(Settings.Instance.ShowLayer3, Is.EqualTo(saved));
            Assert.That(((ToolStripMenuItem)Get("mnuShowLayer3")).Checked, Is.EqualTo(saved));
            Assert.That(Labels().Contains("Bank"), Is.EqualTo(saved));
            Assert.That(Labels().Contains("label_3"), Is.EqualTo(saved));

            Zone("nomap");
            Zone("qeynos");
            Assert.That(Labels().Contains("Bank"), Is.EqualTo(saved));
        }

        [Test]
        public void A_label_file_that_does_not_exist_is_created()
        {
            string file = System.IO.Path.Combine(folder.Path, "new_3.txt");

            MapLabels.AppendLine(file, "one");
            MapLabels.AppendLine(file, "two");

            Assert.That(System.IO.File.ReadAllText(file), Is.EqualTo("one\ntwo\n"));
        }

        #endregion

        #region Helpers

        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private string ConfigIni => System.IO.Path.Combine(folder.Path, "config.ini");
        private object Get(string field) => typeof(frmMain).GetField(field, Any).GetValue(main);
        private void SetRunning(bool running) =>
            Set("connection", Enum.Parse(typeof(frmMain).GetNestedType("ConnectionState", BindingFlags.NonPublic), running ? "Connected" : "Stopped"));

        private void Set(string field, object value) => typeof(frmMain).GetField(field, Any).SetValue(main, value);
        private void Call(string method) => typeof(frmMain).GetMethod(method, Any)?.Invoke(main, null);
        private void Click(string item) => ((ToolStripItem)Get(item)).PerformClick();

        private void Zone(string name) => main.ProcessMap(new SPAWNINFO { Name = name });

        private string LabelFile() => ((MapLoader)Get("maps")).LabelFile;
        private string[] Labels() => eq.zoneMap.GetTextsReadonly().Cast<MapText>().Select(t => t.text.Trim()).ToArray();

        private static string[] QeynosLabels() => new[]
        {
            "label",
            Settings.Instance.ShowLayer1 ? "label_1" : null,
            Settings.Instance.ShowLayer2 ? "label_2" : null,
            Settings.Instance.ShowLayer3 ? "label_3" : null,
        }.Where(l => l != null).ToArray();

        private string TimerZone() => (string)typeof(MobsTimers).GetField("mapName", Any).GetValue(eq.mobsTimers);
        private bool AlertsPlay() => (bool)typeof(Alerts).GetField("playAlerts", Any).GetValue(eq.alerts);

        private void SetDepthFilter(bool on)
        {
            if (Settings.Instance.DepthFilter != on)
                Call("ToggleDepthFilter");
        }

        private bool[] DepthMenus() => new[]
        {
            ((ToolStripMenuItem)Get("mnuDepthFilter")).Checked, ((ToolStripMenuItem)Get("mnuDepthFilter2")).Checked,
            ((ToolStripButton)Get("toolStripDepthFilterButton")).Checked,
        };

        #endregion
    }
}
