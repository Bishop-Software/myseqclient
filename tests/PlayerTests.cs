using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>What EQData does with the player's record, without a window.</summary>
    [TestFixture]
    public class PlayerTests
    {
        private TempFolder folder;
        private SettingsSnapshot settings;
        private EQData eq;
        private int renamed, moved, colored;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings.Instance.CfgDir = Settings.Instance.LogDir = folder.Path;
            Settings.Instance.LevelOverride = -1;
            Settings.Instance.FollowOption = FollowOption.Player;
            eq = new EQData(Settings.Instance);
            Player(50);
            renamed = moved = colored = 0;
            eq.PlayerRenamed += () => renamed++;
            eq.FollowedSpawnMoved += () => moved++;
            eq.ConColorsChanged += () => colored++;
        }

        [TearDown]
        public void TearDown()
        {
            settings.Dispose();
            folder.Dispose();
        }

        private void Player(byte level, string name = "Tester", float x = 0) =>
            eq.ProcessPlayer(new SPAWNINFO { Name = name, Level = level, X = x });

        [Test]
        public void Nothing_is_reported_when_nothing_changed()
        {
            Player(50);
            Assert.That(new[] { renamed, moved, colored }, Is.All.Zero);
        }

        [Test]
        public void A_new_name_is_reported_once()
        {
            Player(50, "Other");
            Player(50, "Other");
            Assert.That(renamed, Is.EqualTo(1));
            Assert.That(eq.playerinfo.Name, Is.EqualTo("Other"));
        }

        [TestCase(FollowOption.Player, 1)]
        [TestCase(FollowOption.Target, 0)]
        public void Moving_is_reported_when_the_map_follows_the_player(FollowOption follow, int expected)
        {
            Settings.Instance.FollowOption = follow;
            Player(50, x: 10);
            Assert.That(moved, Is.EqualTo(expected));
        }

        [Test]
        public void A_chosen_level_changes_the_colors_with_the_next_reply()
        {
            eq.SetConLevel(20);
            Assert.That(colored, Is.Zero);
            Player(50);
            Player(50);
            Assert.That(colored, Is.EqualTo(1));
        }

        [TestCase(20, 52, 22)]
        [TestCase(20, 45, 15)]
        [TestCase(254, 55, EQData.MaxLevel)]
        public void The_level_of_a_mob_changes_with_the_player(int mob, byte player, int expected)
        {
            eq.SetConLevel(mob, "a rat");
            Player(player);
            Assert.That(eq.ConLevel, Is.EqualTo(expected));
            Assert.That(Settings.Instance.LevelOverride, Is.EqualTo(expected));
            Assert.That(eq.ConLevelMob, Is.EqualTo("a rat"));
        }

        [Test]
        public void A_mob_level_below_1_goes_back_to_the_player()
        {
            eq.SetConLevel(3, "a rat");
            Player(40);
            Assert.That(eq.ConLevel, Is.EqualTo(-1));
            Assert.That(eq.ConLevelMob, Is.Empty);
        }

        [Test]
        public void A_typed_level_stays_when_the_player_levels()
        {
            eq.SetConLevel(20);
            Player(51);
            Assert.That(eq.ConLevel, Is.EqualTo(20));
        }
    }
}
