using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>What the spawns do with their list rows, without a window.</summary>
    [TestFixture]
    public class SpawnRowTests
    {
        private sealed class Row : IListRow
        {
            public readonly List<string> Columns;
            public bool Listed, Selected, Shown, Bold;
            public Color Color;

            public Row(IEnumerable<string> columns) => Columns = columns.ToList();

            public string this[int column] { get => Columns[column]; set => Columns[column] = value; }
            public bool InList => Listed;
            public void SetColor(Color color) => Color = color;
            public void Select(bool selected) => Selected = selected;
            public void Show() => Selected = Shown = true;
        }

        private sealed class List : IRowList
        {
            public readonly List<Row> Rows = new List<Row>();
            public readonly List<string> Calls = new List<string>();

            public IListRow CreateRow(IEnumerable<string> columns, Color color, bool bold) => new Row(columns) { Color = color, Bold = bold };

            public void AddRows(IReadOnlyCollection<IListRow> rows, bool pauseDrawing)
            {
                Calls.Add($"add {rows.Count}");
                foreach (Row row in rows) { row.Listed = true; Rows.Add(row); }
            }

            public void RemoveRows(IReadOnlyCollection<IListRow> rows, bool pauseDrawing)
            {
                Calls.Add($"remove {rows.Count}" + (pauseDrawing ? " paused" : ""));
                foreach (Row row in rows) { row.Listed = false; Rows.Remove(row); }
            }

            public void ChangeRows(IReadOnlyCollection<IListRow> removed, IReadOnlyCollection<IListRow> added)
            {
                Calls.Add($"change -{removed.Count} +{added.Count}");
                foreach (Row row in removed) { row.Listed = false; Rows.Remove(row); }
                foreach (Row row in added) { row.Listed = true; Rows.Add(row); }
            }
        }

        private TempFolder folder;
        private SettingsSnapshot settings;
        private EQData eq;
        private List list;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings s = Settings.Instance;
            s.CfgDir = s.LogDir = s.TimerDir = folder.Path;
            s.SaveSpawnLogs = s.EmailAlerts = s.DiscordAlerts = false;
            s.ShowNPCs = s.AutoSelectSpawnList = true;
            s.LevelOverride = -1;
            eq = new EQData(s);
            eq.InitLookups();
            eq.alerts.LoadSpawnInfo();
            eq.playerinfo.Name = "Tester";
            eq.playerinfo.Level = 50;
            eq.fillConColors();
            list = new List();
        }

        [TearDown]
        public void TearDown()
        {
            settings.Dispose();
            folder.Dispose();
        }

        private void Send(uint id, string name, byte level = 50) => eq.spawnProcessor.ProcessSpawns(
            new SPAWNINFO { SpawnID = id, Name = name, Lastname = "", Type = 1, Level = level, Class = 1, Race = 1 },
            list, new Filters(Settings.Instance), null, new RegexHelper(), false);

        private void SendMany(int count)
        {
            for (uint id = 1; id <= count; id++)
                Send(id, "a_rat0" + id);
            eq.ProcessSpawnList(list);
            list.Calls.Clear();
        }

        private SPAWNINFO Mob(uint id) => (SPAWNINFO)eq.GetMobsReadonly()[id];

        [Test]
        public void New_spawns_are_added_together_at_the_end_of_a_read()
        {
            Send(1, "a_rat00");
            Send(2, "a_snake00");
            Assert.That(list.Rows, Is.Empty);

            eq.ProcessSpawnList(list);
            eq.ProcessSpawnList(list);
            Assert.That(list.Calls, Is.EqualTo(new[] { "add 2" }));
            Assert.That(list.Rows.Select(r => r[0]), Is.EqualTo(new[] { "a rat00", "a snake00" }));
        }

        [Test]
        public void A_new_level_changes_the_row()
        {
            SendMany(1);
            Mob(1).refresh = 100;
            Send(1, "a_rat01", 60);
            Assert.That(list.Rows[0][1], Is.EqualTo("60"));
            Assert.That(list.Rows[0].Color, Is.EqualTo(eq.conColors[60].Color));
        }

        [TestCase(2, "remove 2")]
        [TestCase(6, "remove 6 paused")]
        public void Spawns_that_are_gone_are_removed_together(int count, string expected)
        {
            SendMany(count);
            for (int i = 0; i < 100 && list.Rows.Count > 0; i++)
                eq.checkMobs(list, null);
            Assert.That(list.Calls, Is.EqualTo(new[] { expected }));
            Assert.That(eq.GetMobsReadonly().Count, Is.Zero);
        }

        [Test]
        public void Con_colors_reach_every_row()
        {
            SendMany(2);
            foreach (Row row in list.Rows)
                row.Color = Color.Empty;
            eq.UpdateMobListColors();
            Assert.That(list.Rows.Select(r => r.Color), Is.All.EqualTo(eq.conColors[50].Color));
        }

        [TestCase("rat", true)]
        [TestCase("snake", false)]
        [TestCase("", false)]
        public void Mob_searches_mark_new_spawns(string search, bool expected)
        {
            eq.spawnProcessor.MobSearches = () => new[] { "", search };
            Send(1, "a_rat00");
            Assert.That(Mob(1).isLookup, Is.EqualTo(expected));
        }

        [Test]
        public void Selecting_a_spawn_on_the_map_shows_its_row()
        {
            SendMany(1);
            Assert.That(eq.SelectMob(5, 0, 0), Is.True);
            Assert.That(list.Rows[0].Shown, Is.True);
        }
    }
}
