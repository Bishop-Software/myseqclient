using System.Drawing;
using System.Linq;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>What the ground items do with their list rows, without a window.</summary>
    [TestFixture]
    public class GroundItemRowTests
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
            s.CfgDir = s.LogDir = folder.Path;
            s.EmailAlerts = s.DiscordAlerts = false;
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

        private void Send(params int[] numbers)
        {
            foreach (int i in numbers)
                eq.ProcessGroundItems(new SPAWNINFO { Name = "IT" + i + "_ACTORDEF", X = i * 100, Y = 2, Z = 3 }, new Filters(Settings.Instance), list);
            eq.ProcessGroundItemList(list);
        }

        [Test]
        public void A_new_item_is_added_once()
        {
            Send(1);
            Send(1);
            Assert.That(list.Calls, Is.EqualTo(new[] { "add 1" }));

            FakeRow row = list.Rows.Single();
            Assert.That(row.Columns.Count, Is.EqualTo(6));
            Assert.That(row[1], Is.EqualTo("IT1_ACTORDEF"));
            Assert.That(row.Columns.Skip(3), Is.EqualTo(new[] { 100f, 2f, 3f }.Select(v => v.ToString("#.000"))));
            Assert.That(row.Color, Is.EqualTo(Color.Empty), "the text color of the list");
        }

        [TestCase(2, "remove 2")]
        [TestCase(6, "remove 6 paused")]
        public void Items_that_are_gone_are_removed_together(int count, string expected)
        {
            Send(Enumerable.Range(1, count).ToArray());
            list.Calls.Clear();
            for (int i = 0; i < 100 && list.Rows.Count > 0; i++)
                eq.checkMobs(new FakeRowList(), list);
            Assert.That(list.Calls, Is.EqualTo(new[] { expected }));
            Assert.That(eq.GetItemsReadonly().Count, Is.Zero);
        }

        [Test]
        public void Selecting_an_item_on_the_map_shows_its_row()
        {
            Send(1, 2);
            Assert.That(eq.SelectGroundItem(5, 200, 2), Is.True);
            Assert.That(list.Rows.Select(r => r.Shown), Is.EqualTo(new[] { false, true }));
        }
    }
}
