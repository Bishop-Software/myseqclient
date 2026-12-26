using System;
using System.IO;
using System.Linq;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    [TestFixture]
    public class LoggingTests
    {
        private TempFolder folder;
        private SettingsSnapshot settings;
        private LogLevel oldLevel;

        [SetUp]
        public void SetUp()
        {
            oldLevel = LogLib.maxLogLevel;
            settings = new SettingsSnapshot();
            folder = new TempFolder();
            Settings.Instance.LogDir = Path.Combine(folder.Path, "logs");
            Settings.Instance.TimerDir = folder.Path;
        }

        [TearDown]
        public void TearDown()
        {
            settings.Dispose();
            LogLib.maxLogLevel = oldLevel;
            folder.Dispose();
        }

        private static void SetLevel(LogLevel level) =>
            LogLib.maxLogLevel = Settings.Instance.MaxLogLevel = level;

        private static string[] LogFiles => Directory.Exists(Settings.Instance.LogDir)
            ? Directory.GetFiles(Settings.Instance.LogDir).Select(Path.GetFileName).ToArray()
            : new string[0];

        private static string LogText => string.Concat(
            LogFiles.Select(f => File.ReadAllText(Path.Combine(Settings.Instance.LogDir, f))));

        private void LoadMaps()
        {
            var eq = new EQData(Settings.Instance);
            Assert.That(eq.zoneMap.loadMapInternal(Path.Combine(folder.Path, "missing.map")), Is.False);
            Assert.That(eq.zoneMap.loadLoYMapInternal(Path.Combine(folder.Path, "missing.txt")), Is.False);
            Assert.That(eq.zoneMap.loadLoYMapInternal(folder.Write("zone.txt", "L 1, 2, 3, 4, 5, 6, 0, 0, 0")), Is.True);
        }

        private static void SpawnTwiceAndKill()
        {
            var timers = new MobsTimers(Settings.Instance);
            timers.EnterMap(new EQMap { eq = new EQData(Settings.Instance) { zoneMap = { shortname = "testzone" } } });
            var mob = new SPAWNINFO { Name = "a_rat00", X = 10, Y = 20, Level = 5, Race = 36, Type = 1 };
            timers.Spawn(mob);
            timers.Spawn(mob);
            timers.Kill(mob);
            Assert.That(LogText, Does.Not.Contain("Error"));
        }

        [Test]
        public void Loading_maps_is_not_logged_as_an_error()
        {
            SetLevel(LogLevel.Error);
            LoadMaps();
            Assert.That(LogFiles, Is.Empty);
        }

        [Test]
        public void Loading_maps_is_logged_at_info()
        {
            SetLevel(LogLevel.Info);
            LoadMaps();
            Assert.That(LogText, Does.Contain("[3]").And.Contain("missing.map").And.Contain("missing.txt").And.Contain("zone.txt"));
        }

        [Test]
        public void Errors_are_still_logged_at_the_default_level()
        {
            SetLevel(LogLevel.DefaultMaxLevel);
            LogLib.WriteLine("Something failed: ", new InvalidOperationException("reason"));
            Assert.That(LogText, Does.Contain("[1]").And.Contain("Something failed: reason"));
        }

        [TestCase(LogLevel.Off)]
        [TestCase(LogLevel.Error)]
        [TestCase(LogLevel.Info)]
        public void Spawn_timer_log_is_not_written_below_debug(LogLevel level)
        {
            SetLevel(level);
            SpawnTwiceAndKill();
            Assert.That(LogFiles, Has.No.Member("SpawnTimer.txt"));
        }

        [Test]
        public void Spawn_timer_log_is_written_at_debug()
        {
            SetLevel(LogLevel.Debug);
            SpawnTwiceAndKill();
            Assert.That(LogFiles, Has.Member("SpawnTimer.txt"));
            Assert.That(LogText, Does.Contain("Added Spawn").And.Contain("Found Spawn").And.Contain("a_rat00"));
        }
    }
}
