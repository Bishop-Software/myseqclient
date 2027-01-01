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
            s.SaveSpawnLogs = s.EmailAlerts = s.DiscordAlerts = s.HideFilteredOnMap = false;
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

        private SPAWNINFO Send(string name, byte level = 5, byte type = 1, uint owner = 0, string lastName = "", bool updateHidden = false)
        {
            eq.spawnProcessor.ProcessSpawns(
                new SPAWNINFO { SpawnID = 7, Name = name, Lastname = lastName, Type = type, Level = level, Class = 1, Race = 1, OwnerID = owner },
                rows, new Filters(Settings.Instance), new RegexHelper(), updateHidden);
            return (SPAWNINFO)eq.GetMobsReadonly()[7u];
        }

        /// <summary>Sends a mob before or after the search.</summary>
        private SPAWNINFO Find(bool mobFirst, string search, bool hide, string name, byte level = 5, uint owner = 0, string lastName = "")
        {
            if (!mobFirst)
                eq.mobSearches.Set(2, search, hide);
            SPAWNINFO mob = Send(name, level, owner: owner, lastName: lastName);
            if (mobFirst)
                eq.mobSearches.Set(2, search, hide);
            return mob;
        }

        [Test]
        public void A_search_marks_or_hides([Values] bool mobFirst, [Values] bool hide,
            [Values("rat", "LARGE RAT", "large_rat", "rat00", "^a_large", "L:5")] string search)
        {
            SPAWNINFO mob = Find(mobFirst, search, hide, "a_large_rat00");
            Assert.That(mob.isLookup, Is.True);
            Assert.That(mob.lookupNumber, Is.EqualTo("3"));
            Assert.That(eq.IsHiddenOnMap(mob), Is.EqualTo(hide));
        }

        [Test]
        public void Other_mobs_are_left_alone([Values] bool mobFirst, [Values("snake", "L:50", "L:", "")] string search)
        {
            SPAWNINFO mob = Find(mobFirst, search, true, "a_large_rat00");
            Assert.That(mob.isLookup || eq.IsHiddenOnMap(mob), Is.False);
            Assert.That(mob.lookupNumber, Is.Empty);
        }

        [Test]
        public void Names_with_spaces_or_punctuation_are_found([Values] bool mobFirst, [Values("Bo`bark", "Bo bark")] string name) =>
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
                eq.mobSearches.Set(2, "", false);
                Assert.That(Find(mobFirst, name, false, name, owner: owner, lastName: lastName).isLookup, Is.True, "mob first: " + mobFirst);
            }
        }

        [Test]
        public void Clearing_or_changing_a_search_shows_its_mobs_again([Values("", "snake")] string next)
        {
            SPAWNINFO mob = Find(true, "rat", true, "a_rat00");
            eq.mobSearches.Set(2, next, true);
            Assert.That(eq.IsHiddenOnMap(mob), Is.False);
        }

        [Test]
        public void The_last_match_wins_for_new_spawns_too([Values] bool mobFirst)
        {
            eq.mobSearches.Set(0, "goblin", false);
            SPAWNINFO scout = Find(mobFirst, "scout", true, "a_goblin_scout00");
            Assert.That(eq.IsHiddenOnMap(scout), Is.True);

            eq.mobSearches.Set(4, "goblin", false);
            Assert.That(eq.IsHiddenOnMap(scout), Is.False);
            Assert.That(scout.lookupNumber, Is.EqualTo("5"));
        }

        [Test]
        public void The_view_menu_and_a_search_do_not_undo_each_other()
        {
            SPAWNINFO mob = Find(true, "rat", true, "a_rat00");
            Send("a_rat00", updateHidden: true);
            Assert.That(eq.IsHiddenOnMap(mob), Is.True, "still hidden by the search");

            Settings.Instance.ShowNPCs = false;
            Send("a_rat00", updateHidden: true);
            eq.mobSearches.Set(2, "rat", false);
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
            Assert.That(mob.hidden || mob.delFromList, Is.False);
            Assert.That(eq.newSpawns, Has.Member(mob.row));
        }

        [Test]
        public void A_new_level_or_name_is_searched_again()
        {
            SPAWNINFO mob = Find(true, "L:6", false, "a_rat00");
            Assert.That(mob.isLookup, Is.False);

            mob.refresh = 100;
            Send("a_rat00", 6);
            Assert.That(mob.isLookup, Is.True);

            eq.mobSearches.Set(2, "corpse", true);
            mob.refresh = 100;
            Send("a_rat's_corpse00", 6, type: 2);
            Assert.That(eq.IsHiddenOnMap(mob), Is.True);
        }
    }
}
