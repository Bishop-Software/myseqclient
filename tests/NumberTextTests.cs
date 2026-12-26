using System;
using System.Globalization;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    [TestFixture]
    public class NumberTextTests
    {
        // The expected texts were written by .NET Framework 4.8.
        [TestCase(-993.3125f, 3, "-993.313")]
        [TestCase(2514.3125f, 3, "2514.313")]
        [TestCase(-22503.625f, 3, "-22503.630")]
        [TestCase(-0.0001f, 3, "0.000")]
        [TestCase(0f, 3, "0.000")]
        [TestCase(12.5f, 0, "13")]
        [TestCase(-2.5f, 0, "-3")]
        [TestCase(-0.4f, 0, "0")]
        public void Numbers_are_rounded_like_before(float value, int decimals, string expected) =>
            Assert.That(NumberText.Fixed(value, decimals, CultureInfo.InvariantCulture), Is.EqualTo(expected));

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.MaxValue)]
        [TestCase(float.Epsilon)]
        public void Unusual_numbers_do_not_fail(float value) =>
            Assert.That(NumberText.Fixed(value, 3), Is.Not.Empty);

        [Test]
        public void A_spawn_has_the_position_that_older_versions_saved()
        {
            using (var folder = new TempFolder())
            using (new SettingsSnapshot())
            using (new CultureScope("en-US"))
            {
                Settings.Instance.TimerDir = Settings.Instance.LogDir = folder.Path;
                var timers = new MobsTimers(Settings.Instance);
                timers.EnterMap(new EQMap { eq = new EQData(Settings.Instance) { zoneMap = { shortname = "testzone" } } });
                var mob = new SPAWNINFO { Name = "a_rat00", X = 2514.3125f, Y = -993.3125f, Level = 5, Race = 36, Type = 1 };
                timers.Spawn(mob);
                Assert.That(mob.SpawnLoc, Is.EqualTo("-993.313,2514.313"));
                Assert.That(mob.ZoneSpawnLoc, Is.EqualTo("testzone-993.313,2514.313"));
            }
        }

        private sealed class CultureScope : IDisposable
        {
            private readonly CultureInfo old = CultureInfo.CurrentCulture;
            public CultureScope(string name) => CultureInfo.CurrentCulture = new CultureInfo(name);
            public void Dispose() => CultureInfo.CurrentCulture = old;
        }
    }
}
