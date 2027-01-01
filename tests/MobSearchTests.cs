using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Mob searches find the same mobs whether they come before or after the search.</summary>
    [TestFixture]
    public class MobSearchTests
    {
        private TempFolder folder;
        private SettingsSnapshot settings;
        private EQData eq;
        private FakeRowList rows;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings s = Settings.Instance;
            s.CfgDir = s.LogDir = s.TimerDir = s.FilterDir = folder.Path;
            s.SaveSpawnLogs = s.EmailAlerts = s.DiscordAlerts = s.HideFilteredOnMap = s.HideSearchedInList = false;
            s.MobSearches = new List<MobSearch>();
            s.ShowNPCs = s.ShowPets = s.ShowMounts = s.ShowFamiliars = s.ShowPlayers = s.ShowCorpses = true;
            eq = new EQData(s);
            eq.InitLookups();
            rows = new FakeRowList();
        }

        [TearDown]
        public void TearDown()
        {
            settings.Dispose();
            folder.Dispose();
        }

        private SPAWNINFO Send(string name, byte level = 5, byte type = 1, uint owner = 0, string lastName = "", bool updateHidden = false, uint id = 7)
        {
            eq.spawnProcessor.ProcessSpawns(
                new SPAWNINFO { SpawnID = id, Name = name, Lastname = lastName, Type = type, Level = level, Class = 1, Race = 1, OwnerID = owner },
                rows, new Filters(Settings.Instance), new RegexHelper(), updateHidden);
            return (SPAWNINFO)eq.GetMobsReadonly()[id];
        }

        private MobSearch Add(string text, bool hide = false)
        {
            MobSearch search = MobSearch.FromText(text);
            search.Hide = hide;
            eq.mobSearches.Add(search);
            return search;
        }

        /// <summary>Sends a mob before or after the search.</summary>
        private SPAWNINFO Find(bool mobFirst, string search, bool hide, string name, byte level = 5, uint owner = 0, string lastName = "")
        {
            if (!mobFirst)
                Add(search, hide);
            SPAWNINFO mob = Send(name, level, owner: owner, lastName: lastName);
            if (mobFirst)
                Add(search, hide);
            return mob;
        }

        private SPAWNINFO SendAgain(SPAWNINFO mob, string name, byte level = 5, byte type = 1, uint owner = 0)
        {
            mob.refresh = 100;
            return Send(name, level, type, owner);
        }

        [Test]
        public void A_search_marks_or_hides([Values] bool mobFirst, [Values] bool hide,
            [Values("rat", "LARGE RAT", "large_rat", "rat00", "^a_large", "L:5", "l:3-9", "L:9-3")] string search)
        {
            Add("snake");
            SPAWNINFO mob = Find(mobFirst, search, hide, "a_large_rat00");
            Assert.That(mob.isLookup, Is.True);
            Assert.That(mob.lookupNumber, Is.EqualTo("2"));
            Assert.That(mob.lookupColor, Is.EqualTo(eq.mobSearches.All[1].Color));
            Assert.That(eq.IsHiddenOnMap(mob), Is.EqualTo(hide));
        }

        [Test]
        public void Other_mobs_are_left_alone([Values] bool mobFirst, [Values("snake", "L:50", "L:6-9", "L:", "")] string search)
        {
            SPAWNINFO mob = Find(mobFirst, search, true, "a_large_rat00");
            Assert.That(mob.isLookup || eq.IsHiddenOnMap(mob), Is.False);
            Assert.That(mob.lookupNumber, Is.Empty);
        }

        [Test]
        public void Names_with_spaces_or_punctuation_are_found([Values] bool mobFirst, [Values("Bo`bark", "Bo bark", "(Bo")] string name) =>
            Assert.That(Find(mobFirst, name, false, name).isLookup, Is.True);

        [TestCase("Gobab", 1u, "")]
        [TestCase("Someones_Mount00", 0u, "")]
        [TestCase("Someone`s_familiar00", 0u, "")]
        [TestCase("Hired", 0u, "Someone's Mercenary")]
        public void Pets_and_the_like_are_found(string name, uint owner, string lastName)
        {
            foreach (bool mobFirst in new[] { true, false })
            {
                eq.GetMobsReadonly().Clear();
                eq.GetMobsReadonly().Add(1u, new SPAWNINFO { SpawnID = 1, Name = "Owner", m_isPlayer = true });
                eq.mobSearches.Remove(eq.mobSearches.All);
                Assert.That(Find(mobFirst, name, false, name, owner: owner, lastName: lastName).isLookup, Is.True, "mob first: " + mobFirst);
            }
        }

        [Test]
        public void Removing_or_turning_off_or_changing_a_search_shows_its_mobs_again([Values("remove", "off", "change")] string what)
        {
            SPAWNINFO mob = Find(true, "rat", true, "a_rat00");
            MobSearch search = eq.mobSearches.All[0];
            if (what == "remove")
                eq.mobSearches.Remove(new[] { search });
            else if (what == "change")
                eq.mobSearches.Replace(search, new MobSearch { Name = "snake", Hide = true });
            else
            {
                search.On = false;
                eq.mobSearches.Refresh();
            }
            Assert.That(eq.IsHiddenOnMap(mob) || mob.isLookup, Is.False);
            Assert.That(eq.mobSearches.Found(), Is.Empty);
        }

        [Test]
        public void The_last_match_wins_for_new_spawns_too([Values] bool mobFirst)
        {
            MobSearch goblin = Add("goblin");
            SPAWNINFO scout = Find(mobFirst, "scout", true, "a_goblin_scout00");
            Assert.That(eq.IsHiddenOnMap(scout), Is.True);

            eq.mobSearches.Move(goblin, 1);
            Assert.That(eq.IsHiddenOnMap(scout), Is.False);
            Assert.That(scout.lookupNumber, Is.EqualTo("2"));
            Assert.That(scout.lookupColor, Is.EqualTo(goblin.Color));
        }

        [TestCase(0, "bac")]
        [TestCase(1, "abc")]
        [TestCase(2, "acb")]
        [TestCase(9, "acb")]
        [TestCase(-1, "bac")]
        public void A_search_can_be_moved(int index, string expected)
        {
            MobSearch[] searches = { Add("a"), Add("b"), Add("c") };
            eq.mobSearches.Move(searches[1], index);
            Assert.That(string.Concat(eq.mobSearches.All.Select(s => s.Name)), Is.EqualTo(expected));
        }

        [Test]
        public void Each_search_counts_all_mobs_it_finds()
        {
            MobSearch rat = Add("rat"), large = Add("large", true), snake = Add("snake");
            Send("a_large_rat00");
            Send("a_rat01", id: 8);

            Assert.That(eq.mobSearches.Found(), Is.EquivalentTo(new Dictionary<MobSearch, int> { [rat] = 2, [large] = 1 }));
        }

        [Test]
        public void A_search_uses_race_class_type_and_levels()
        {
            SPAWNINFO mob = Send("a_rat00", 50);
            foreach ((MobSearch search, bool expected) in new[]
            {
                (new MobSearch { Race = eq.raceNumtoString(1) }, true),
                (new MobSearch { Race = "Other" }, false),
                (new MobSearch { Class = eq.classNumToString(1) }, true),
                (new MobSearch { Class = "Other" }, false),
                (new MobSearch { Kind = SpawnKind.NPC }, true),
                (new MobSearch { Kind = SpawnKind.Player }, false),
                (new MobSearch { LowestLevel = 50, HighestLevel = 55 }, true),
                (new MobSearch { LowestLevel = 51 }, false),
                (new MobSearch { HighestLevel = 49 }, false),
                (new MobSearch { Name = "rat", LowestLevel = 51 }, false),
                (new MobSearch(), false),
            })
            {
                eq.mobSearches.Remove(eq.mobSearches.All);
                eq.mobSearches.Add(search);
                Assert.That(mob.isLookup, Is.EqualTo(expected), search.ToString());
            }
        }

        [Test]
        public void Text_that_is_in_the_list_is_turned_on_and_not_added_again()
        {
            eq.mobSearches.AddText("rat");
            eq.mobSearches.All[0].On = false;
            eq.mobSearches.AddText(" RAT ");
            eq.mobSearches.AddText("  ");
            Assert.That(eq.mobSearches.All, Has.Count.EqualTo(1));
            Assert.That(eq.mobSearches.All[0].On, Is.True);
        }

        [Test]
        public void Searches_get_different_colors()
        {
            for (int i = 0; i < 9; i++)
                Add("rat" + i);
            Assert.That(eq.mobSearches.All.Take(7).Select(s => s.Color), Is.Unique);
            Assert.That(eq.mobSearches.All.Select(s => s.Color.IsEmpty), Is.All.False);
        }

        [Test]
        public void The_view_menu_and_a_search_do_not_undo_each_other()
        {
            SPAWNINFO mob = Find(true, "rat", true, "a_rat00");
            Send("a_rat00", updateHidden: true);
            Assert.That(eq.IsHiddenOnMap(mob), Is.True, "still hidden by the search");

            Settings.Instance.ShowNPCs = false;
            Send("a_rat00", updateHidden: true);
            eq.mobSearches.All[0].Hide = false;
            eq.mobSearches.Refresh();
            Assert.That(mob.isLookup, Is.True);
            Assert.That(eq.IsHiddenOnMap(mob), Is.True, "still hidden by the View menu");

            Settings.Instance.ShowNPCs = true;
            Send("a_rat00", updateHidden: true);
            Assert.That(eq.IsHiddenOnMap(mob), Is.False);
        }

        [Test]
        public void A_search_does_not_change_the_spawn_list()
        {
            SPAWNINFO mob = Find(false, "rat", true, "a_rat00");
            Assert.That(mob.hidden || mob.delFromList || mob.filteredOut, Is.False);
            Assert.That(eq.newSpawns, Has.Member(mob.row));
        }

        [Test]
        public void A_search_can_also_hide_mobs_in_the_spawn_list()
        {
            Settings.Instance.HideSearchedInList = true;
            MobSearch search = Add("rat", true);
            SPAWNINFO rat = Send("a_rat00"), snake = Send("a_snake00", id: 8);
            Assert.That(eq.newSpawns, Is.EqualTo(new[] { snake.row }));
            rows.AddRows(new[] { snake.row }, false);

            search.Hide = false;
            eq.mobSearches.Refresh();
            eq.ApplySpawnFilter(rows);
            Assert.That(rows.Rows, Is.EquivalentTo(new[] { rat.row, snake.row }), "marked mobs are listed");

            search.Hide = true;
            eq.mobSearches.Refresh();
            eq.ApplySpawnFilter(rows);
            Assert.That(rows.Rows, Is.EqualTo(new[] { snake.row }));

            eq.spawnFilter.LowestLevel = 50;
            eq.mobSearches.Remove(new[] { search });
            eq.ApplySpawnFilter(rows);
            Assert.That(rows.Rows, Is.Empty, "the filter still holds them back");

            eq.spawnFilter.Clear();
            eq.ApplySpawnFilter(rows);
            Assert.That(rows.Rows, Is.EquivalentTo(new[] { rat.row, snake.row }));
        }

        [Test]
        public void A_change_to_a_mob_is_searched_again()
        {
            SPAWNINFO mob = Find(true, "L:6", false, "a_rat00");
            Assert.That(mob.isLookup, Is.False);
            SendAgain(mob, "a_rat00", 6);
            Assert.That(mob.isLookup, Is.True);

            eq.mobSearches.Add(new MobSearch { Kind = SpawnKind.Corpse, Hide = true });
            Assert.That(eq.IsHiddenOnMap(mob), Is.False);
            SendAgain(mob, "a_rat's_corpse00", 6, type: 2);
            Assert.That(eq.IsHiddenOnMap(mob), Is.True);
        }

        [Test]
        public void Searches_are_saved_with_the_settings()
        {
            Add("rat", true).On = false;
            eq.mobSearches.Add(new MobSearch { Race = "Elf", Class = "Cleric", Kind = SpawnKind.Player, LowestLevel = 50, HighestLevel = 55, Color = Color.FromArgb(1, 2, 3) });
            string file = System.IO.Path.Combine(folder.Path, "settings.json");
            Settings.Instance.Save(file);

            var loaded = new Settings();
            loaded.Load(file, null);
            Assert.That(loaded.MobSearches, Has.Count.EqualTo(2));
            MobSearch rat = loaded.MobSearches[0], elf = loaded.MobSearches[1];
            Assert.That((rat.Name, rat.Hide, rat.On), Is.EqualTo(("rat", true, false)));
            Assert.That(rat.Color.ToArgb(), Is.EqualTo(eq.mobSearches.All[0].Color.ToArgb()));
            Assert.That(elf.ToString(), Is.EqualTo("Elf, Cleric, Player, level 50-55"));
            Assert.That(elf.Color.ToArgb(), Is.EqualTo(Color.FromArgb(1, 2, 3).ToArgb()));
            Assert.That(elf.On, Is.True);
        }
    }
}
