using System;
using System.Collections.Generic;
using System.Linq;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>What loading a map tells the window, without a window.</summary>
    [TestFixture]
    public class MapEventsTests
    {
        private const string Line = "L 0, 0, 0, 100, 200, 0, 0, 0, 0";

        private TempFolder folder;
        private SettingsSnapshot settings;
        private EQData eq;
        private EQMap map;
        private MapLoader loader;
        private FakeRowList spawns, timers, items;
        private List<string> calls, errors;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings s = Settings.Instance;
            s.MapDir = s.CfgDir = s.LogDir = s.TimerDir = folder.Path;
            s.ShowLayer1 = true;
            s.ShowLayer2 = s.ShowLayer3 = false;

            eq = new EQData(s);
            map = new EQMap();
            map.SetComponents(spawns = new FakeRowList(), timers = new FakeRowList(), items = new FakeRowList(), eq);
            calls = new List<string>();
            map.ExitMap += m => calls.Add("exit");
            map.MapCleared += () => calls.Add("cleared");
            map.EnterMap += m => calls.Add("enter");

            loader = new MapLoader(map, eq, s);
            errors = new List<string>();
            loader.LoadFailed += errors.Add;
        }

        [TearDown]
        public void TearDown()
        {
            settings.Dispose();
            folder.Dispose();
        }

        [Test]
        public void A_layer_is_added_without_leaving_the_map()
        {
            folder.Write("testzone.txt", Line);
            folder.Write("testzone_1.txt", Line);
            loader.LoadZone("testzone");
            // It clears the map for each kind of file it tries, but not for a layer.
            Assert.That(calls.Skip(calls.Count - 4), Is.EqualTo(new[] { "exit", "cleared", "enter", "enter" }));
            Assert.That(errors, Is.Empty);
        }

        [Test]
        public void A_zone_without_a_map_is_entered_too()
        {
            loader.LoadZone("testzone");
            Assert.That(calls.Skip(calls.Count - 3), Is.EqualTo(new[] { "exit", "cleared", "enter" }));
            Assert.That(calls.Count(c => c == "enter"), Is.EqualTo(1));
            Assert.That(eq.zoneMap.shortname, Is.EqualTo("testzone"));
            Assert.That(errors, Is.Empty);
        }

        [Test]
        public void A_new_map_empties_the_lists_and_the_selection()
        {
            var timer = new SPAWNTIMER(new SPAWNINFO { Name = "a_rat00" }, DateTime.Now) { zone = "testzone" };
            eq.mobsTimers.mobsTimer2.Add("rat", timer);
            eq.mobsTimers.UpdateList(timers);
            eq.selectedID = 7;
            eq.SpawnX = eq.SpawnY = 5;

            loader.LoadZone("testzone");

            Assert.That(new[] { spawns, timers, items }, Is.All.Matches<FakeRowList>(l => l.Calls.Contains("clear") && l.Rows.Count == 0));
            Assert.That(timer.row, Is.Null, "it gets a new row in the next zone");
            Assert.That(new[] { eq.selectedID, eq.SpawnX, eq.SpawnY }, Is.EqualTo(new[] { 99999f, -1f, -1f }));
        }

        [Test]
        public void A_file_that_cannot_be_loaded_is_reported()
        {
            string file = folder.Write("testzone.txt", Line);
            map.EnterMap += m => throw new InvalidOperationException("broken");
            loader.OpenFile(file);
            Assert.That(errors, Has.Count.EqualTo(1));
            Assert.That(errors[0], Does.Contain("testzone.txt").And.Contain("broken"));
        }

        [Test]
        public void The_map_grows_for_far_spawns_only_when_it_is_not_zoomed([Values] bool wholeMap)
        {
            folder.Write("testzone.txt", Line);
            Settings.Instance.AutoExpand = true;
            loader.LoadZone("testzone");
            float before = eq.zoneMap.maxx;

            eq.spawnProcessor.ShowsWholeMap = () => wholeMap;
            eq.spawnProcessor.ProcessSpawns(new SPAWNINFO { SpawnID = 1, Name = "a_rat00", Lastname = "", Type = 1, X = before + 500 },
                spawns, new Filters(Settings.Instance), new RegexHelper(), false);
            Assert.That(eq.zoneMap.maxx > before, Is.EqualTo(wholeMap));
        }
    }
}
