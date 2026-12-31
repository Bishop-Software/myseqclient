using System;
using System.Drawing;
using System.Linq;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>What the spawn timers do with their list rows, without a window.</summary>
    [TestFixture]
    public class TimerRowTests
    {
        private TempFolder folder;
        private SettingsSnapshot settings;
        private EQData eq;
        private FakeRowList list;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings s = Settings.Instance;
            s.CfgDir = s.LogDir = s.TimerDir = folder.Path;
            s.AutoSelectSpawnList = true;
            eq = new EQData(s);
            list = new FakeRowList();
        }

        [TearDown]
        public void TearDown()
        {
            settings.Dispose();
            folder.Dispose();
        }

        private SPAWNTIMER Add(string name, float x = 0, double seconds = 0)
        {
            var timer = new SPAWNTIMER(new SPAWNINFO { Name = name, X = x, Y = 20 }, DateTime.Now) { zone = "testzone", SpawnTimer = 400 };
            if (seconds > 0)
                timer.NextSpawnDT = DateTime.Now.AddSeconds(seconds);
            eq.mobsTimers.mobsTimer2.Add(name, timer);
            return timer;
        }

        [Test]
        public void New_timers_are_added_together_and_only_once()
        {
            Add("a_rat00", 10);
            Add("a_snake00", 30);
            eq.mobsTimers.UpdateList(list);
            eq.mobsTimers.UpdateList(list);

            Assert.That(list.Calls, Is.EqualTo(new[] { "add 2" }));
            FakeRow row = list.Rows.Single(r => r[0] == "a rat00");
            Assert.That(row.Columns.Count, Is.EqualTo(11));
            Assert.That(row.Columns.Skip(1).Take(7), Is.EqualTo(new[] { "0", "400", "testzone", "10", "20", "0", "1" }));
        }

        // Half a second more than the limit, so a slow test still sees the same second.
        [TestCase(20.5, "Red")]
        [TestCase(45.5, "IndianRed")]
        [TestCase(75.5, "Orange")]
        [TestCase(105.5, "Goldenrod")]
        public void The_color_shows_that_a_spawn_is_near(double seconds, string color)
        {
            Add("a_rat00", seconds: seconds);
            eq.mobsTimers.UpdateList(list);
            Assert.That(list.Rows[0].Color, Is.EqualTo(Color.FromName(color)));
        }

        [TestCase(0)]
        [TestCase(300)]
        public void Other_timers_have_a_plain_color(double seconds)
        {
            Add("a_rat00", seconds: seconds);
            eq.mobsTimers.UpdateList(list);
            Assert.That(list.Rows[0].Plain, Is.True);
        }

        [Test]
        public void The_remaining_time_counts_down()
        {
            SPAWNTIMER timer = Add("a_rat00", seconds: 300);
            eq.mobsTimers.UpdateList(list);
            timer.NextSpawnDT = DateTime.Now.AddSeconds(20.5);
            eq.mobsTimers.UpdateList(list);

            Assert.That(int.Parse(list.Rows[0][1]), Is.InRange(15, 20));
            Assert.That(list.Rows[0].Color, Is.EqualTo(Color.Red));
        }

        [Test]
        public void Selecting_a_timer_on_the_map_shows_its_row()
        {
            SPAWNTIMER timer = Add("a_rat00", 10);
            eq.mobsTimers.UpdateList(list);
            Assert.That(eq.SelectTimer(5, 10, 20), Is.True);
            Assert.That(list.Rows[0].Shown, Is.True);
            Assert.That(eq.FindListViewTimer(list.Rows[0]), Is.SameAs(timer));
        }
    }
}
