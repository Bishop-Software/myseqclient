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
    /// <summary>The filters above the spawn list, in the real main form.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class SpawnFilterBarTests
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private TempFolder prefs, folder;
        private SettingsSnapshot settings;
        private frmMain main;
        private EQData eq;
        private SpawnFilterBar bar;

        [SetUp]
        public void SetUp()
        {
            prefs = new TempFolder();
            folder = new TempFolder();
            folder.Write("Classes.txt", "Unknown", "Warrior", "Cleric");
            folder.Write("Races.txt", "Unknown", "Human", "Barbarian");
            settings = new SettingsSnapshot();
            Settings s = Settings.Instance;
            s.MapDir = s.CfgDir = s.FilterDir = s.LogDir = s.TimerDir = folder.Path;
            s.AutoConnect = s.saveSpawnTimers = false;
            s.IPAddress1 = "";
            s.WindowsLocation = new Point(30, 30);
            main = new frmMain(prefs.Path);
            eq = (EQData)typeof(frmMain).GetField("eq", Any).GetValue(main);
            bar = main.SpawnList.Controls.OfType<SpawnFilterBar>().Single();

            // As when connecting: the zone and the player come before the spawns.
            main.ProcessMap(new SPAWNINFO { Name = "freporte" });
            eq.fillConColors(main);

            Add(1, "a_rat00", 10, 1, 2);
            Add(2, "a_cleric00", 60, 2, 1);
            Add(3, "a_cleric01", 66, 2, 1);
            EndOfReply();
        }

        [TearDown]
        public void TearDown()
        {
            main.Dispose();
            settings.Dispose();
            folder.Dispose();
            prefs.Dispose();
        }

        private void Add(uint id, string name, byte level, byte @class, int race) => eq.spawnProcessor.ProcessSpawns(
            new SPAWNINFO { SpawnID = id, Name = name, Type = 1, Level = level, Class = @class, Race = race },
            main, main.SpawnList, new Filters(Settings.Instance), null, new RegexHelper(), false);

        private void EndOfReply()
        {
            main.ProcessSpawnList();
            main.checkMobs();
        }

        private T Get<T>(string name) where T : Control => bar.Controls.OfType<T>().Single(c => c.Name == name);

        private void Choose(string list, string choice)
        {
            var box = Get<ComboBox>(list);
            typeof(ComboBox).GetMethod("OnDropDown", Any).Invoke(box, new object[] { System.EventArgs.Empty });
            Assert.That(box.Items, Does.Contain(choice));
            box.SelectedItem = choice;
        }

        private int Listed => main.SpawnList.listView.Items.Count;

        [Test]
        public void Choices_filter_the_list_and_clear_turns_them_off()
        {
            Assert.That(Get<Button>("clear").Enabled, Is.False);

            Choose("class", "Cleric");
            Get<TextBox>("lowest").Text = "60";
            Get<TextBox>("highest").Text = "65";
            Assert.That(Listed, Is.EqualTo(1));
            Assert.That(Get<Label>("status").Text, Is.EqualTo("Filter on: 1 of 3 spawns"));
            Assert.That(Get<Button>("clear").Enabled, Is.True);

            Add(4, "a_rat01", 10, 1, 2);
            EndOfReply();
            Assert.That(Get<Label>("status").Text, Is.EqualTo("Filter on: 1 of 4 spawns"));

            // PerformClick does nothing while the panel is not visible.
            typeof(Button).GetMethod("OnClick", Any).Invoke(Get<Button>("clear"), new object[] { System.EventArgs.Empty });
            Assert.That(Listed, Is.EqualTo(4));
            Assert.That(Get<ComboBox>("class").SelectedIndex, Is.Zero);
            Assert.That(Get<TextBox>("lowest").Text, Is.Empty);
            Assert.That(Get<Button>("clear").Enabled, Is.False);
        }

        [Test]
        public void A_class_that_the_chosen_race_does_not_have_is_cleared()
        {
            Choose("class", "Cleric");
            Choose("race", "Barbarian");
            Assert.That(eq.spawnFilter.Class, Is.Empty);
            Assert.That(Get<ComboBox>("class").SelectedIndex, Is.Zero);
            Assert.That(Listed, Is.EqualTo(1));
        }

        [Test]
        public void A_large_change_keeps_the_selected_spawn()
        {
            for (uint id = 10; id < 60; id++)
                Add(id, "a_rat" + id, 10, 1, 2);
            EndOfReply();
            var rows = main.SpawnList.listView.Items.Cast<ListViewItem>();
            ListViewItem cleric = rows.Single(r => r.Text == "a cleric00");
            cleric.Selected = true;

            Get<TextBox>("lowest").Text = "60";
            Assert.That(rows.Select(r => r.Text), Is.EquivalentTo(new[] { "a cleric00", "a cleric01" }));
            Assert.That(cleric.Selected, Is.True);

            Get<TextBox>("lowest").Text = "";
            Assert.That(Listed, Is.EqualTo(53));
            Assert.That(cleric.Selected, Is.True);
        }

        [Test]
        public void Changes_of_the_user_are_next_to_the_settings()
        {
            Assert.That(eq.cfg.UserFolder, Is.EqualTo(prefs.File("cfg")));
        }

        [Test]
        public void Zoning_clears_the_filters()
        {
            Choose("type", "NPC");
            Get<TextBox>("lowest").Text = "60";
            main.ProcessMap(new SPAWNINFO { Name = "qeynos" });
            Assert.That(eq.spawnFilter.IsOn, Is.False);
            Assert.That(Get<TextBox>("lowest").Text, Is.Empty);
            Assert.That(Get<ComboBox>("type").SelectedIndex, Is.Zero);
        }

        [Test]
        public void Refreshing_the_spawn_list_keeps_the_filters()
        {
            Get<TextBox>("lowest").Text = "60";
            typeof(frmMain).GetMethod("mnuRefreshSpawnList_Click", Any).Invoke(main, new object[] { null, null });
            Add(1, "a_rat00", 10, 1, 2);
            Add(2, "a_cleric00", 60, 2, 1);
            EndOfReply();
            Assert.That(Listed, Is.EqualTo(1));
        }

        [Test]
        public void Hiding_the_filters_turns_them_off_and_gives_the_list_their_space()
        {
            int top = main.SpawnList.listView.Top;
            Get<TextBox>("lowest").Text = "60";
            main.SpawnList.ShowFilters(false);
            Assert.That(Listed, Is.EqualTo(3));
            Assert.That(main.SpawnList.listView.Top, Is.LessThan(top));
            Assert.That(main.SpawnList.listView.Bottom, Is.EqualTo(main.SpawnList.Height));
        }

        [Test]
        public void The_map_option_is_remembered()
        {
            Assert.That(Get<CheckBox>("onMap").Checked, Is.False);
            Get<CheckBox>("onMap").Checked = true;
            Assert.That(Settings.Instance.HideFilteredOnMap, Is.True);
        }
    }
}
