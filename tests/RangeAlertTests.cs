using System;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>The sound for mobs that come within the range circle.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class RangeAlertTests
    {
        private sealed class Sounds : IAlertSounds
        {
            public int Count;

            public void Beep() { }
            public void Speak(string text) { }
            public void PlayFile(string fileName) { }
            public void PlaySystemSound(string name) => Count++;
        }


        private SettingsSnapshot snapshot;
        private EQData eq;
        private Sounds sounds;
        private SPAWNINFO mob;
        private int depthAbove, depthBelow;

        [SetUp]
        public void SetUp()
        {
            snapshot = new SettingsSnapshot();
            Settings s = Settings.Instance;
            s.ColorRangeCircle = true;
            s.RangeCircle = 100;
            s.MinAlertLevel = 10;
            s.DepthFilter = false;
            s.FilterNPCs = true;
            depthAbove = depthBelow = 50;
            eq = new EQData(s);
            eq.alerts.Sounds = sounds = new Sounds();
            eq.playerinfo = new SPAWNINFO { SpawnID = 1, Level = 20 };
            mob = new SPAWNINFO { SpawnID = 2, Type = 1, Level = 10, alertMob = true };
            eq.GetMobsReadonly().Add(mob.SpawnID, mob);
        }

        [TearDown]
        public void TearDown() => snapshot.Dispose();

        /// <summary>Puts the mob this far from the player, and returns how many alerts there have been.</summary>
        private int Move(float away, float above = 0)
        {
            mob.X = eq.playerinfo.X + away;
            mob.Z = eq.playerinfo.Z + above;
            eq.CheckRangeAlerts(depthAbove, depthBelow);
            return sounds.Count;
        }

        [Test]
        public void A_mob_alerts_once_until_it_leaves([Values(0, 5000, -5000)] float height, [Values] bool depthFilter,
            [Values(50, 200)] int above, [Values(50, 200)] int below)
        {
            depthAbove = above;
            depthBelow = below;
            Settings.Instance.DepthFilter = depthFilter;
            eq.playerinfo.Z = height;
            float top = depthFilter ? above : 100, bottom = depthFilter ? -below : -100;

            Assert.That(Move(150), Is.EqualTo(0), "too far");
            Assert.That(Move(50, top + 1), Is.EqualTo(0), "too high");
            Assert.That(Move(50, bottom - 1), Is.EqualTo(0), "too low");
            Assert.That(Move(50), Is.EqualTo(1), "enters");
            Assert.That(Move(50), Is.EqualTo(1), "stays");
            Assert.That(Move(110), Is.EqualTo(1), "just outside");
            Assert.That(Move(50, top * 1.1f), Is.EqualTo(1), "just above");
            Assert.That(Move(50, bottom * 1.1f), Is.EqualTo(1), "just below");
            Assert.That(Move(50), Is.EqualTo(1), "never left");

            Move(130);
            Assert.That(Move(50), Is.EqualTo(2), "left and came back");
            Move(50, top * 1.3f);
            Assert.That(Move(50), Is.EqualTo(3), "went up and came back");
            Move(50, bottom * 1.3f);
            Assert.That(Move(50), Is.EqualTo(4), "went down and came back");
        }

        [Test]
        public void Some_mobs_do_not_alert()
        {
            void Silent(string why, Action change, Action undo)
            {
                change();
                Assert.That(Move(50), Is.EqualTo(0), why);
                Assert.That(mob.proxAlert, Is.False, why);
                undo();
            }

            Silent("low level", () => mob.Level = 9, () => mob.Level = 10);
            Silent("corpse", () => mob.Type = 2, () => mob.Type = 1);
            Silent("selected", () => eq.selectedID = 2, () => eq.selectedID = 99999);
            Silent("not an alert mob", () => mob.alertMob = false, () => mob.alertMob = true);
            Silent("circle is off", () => Settings.Instance.ColorRangeCircle = false, () => Settings.Instance.ColorRangeCircle = true);
            Silent("no range", () => Settings.Instance.RangeCircle = 0, () => Settings.Instance.RangeCircle = 100);
            Assert.That(Move(50), Is.EqualTo(1));
        }

        [TestCase(-10, 1)]
        [TestCase(-9, 0)]
        public void Without_a_minimum_level_grey_mobs_do_not_alert(int greyRange, int expected)
        {
            Settings.Instance.MinAlertLevel = -1;
            eq.greyRange = greyRange;
            Assert.That(Move(50), Is.EqualTo(expected));
        }

        [Test]
        public void A_reply_alerts_while_the_window_is_minimized()
        {
            using var prefs = new TempFolder();
            Settings s = Settings.Instance;
            s.MapDir = s.CfgDir = s.FilterDir = s.LogDir = s.TimerDir = prefs.Path;
            s.AutoConnect = s.saveSpawnTimers = false;
            s.IPAddress1 = "";
            using var main = new frmMain(prefs.Path);
            // The form loads the settings
            s.ColorRangeCircle = true;
            s.RangeCircle = 100;
            s.MinAlertLevel = 1;
            s.DepthFilter = false;
            var data = (EQData)typeof(frmMain).GetField("eq", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(main);
            data.alerts.Sounds = sounds;
            data.GetMobsReadonly().Add(mob.SpawnID, mob);
            main.WindowState = FormWindowState.Minimized;

            ((IServerEvents)main).ReplyFinished();
            Assert.That(sounds.Count, Is.EqualTo(1));

            // The depths come from the map's Z+ and Z- boxes
            s.DepthFilter = s.FilterNPCs = true;
            main.mapPane.filterzpos.Value = 50;
            main.mapPane.filterzneg.Value = 200;
            mob.Z = 100;
            mob.gone = 0; // the server still sends it
            ((IServerEvents)main).ReplyFinished();
            Assert.That(sounds.Count, Is.EqualTo(1), "above Z+");
            mob.Z = -100;
            mob.gone = 0;
            ((IServerEvents)main).ReplyFinished();
            Assert.That(sounds.Count, Is.EqualTo(2), "within Z-");
        }
    }
}
