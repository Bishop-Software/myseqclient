using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Which sound an alert makes.</summary>
    [TestFixture]
    public class AlertSoundTests
    {
        private sealed class Sounds : IAlertSounds
        {
            public readonly List<string> Calls = new List<string>();

            public void Beep() => Calls.Add("beep");
            public void Speak(string text) => Calls.Add("speak " + text);
            public void PlayFile(string fileName) => Calls.Add("file");
            public void PlaySystemSound(string name) => Calls.Add("system " + name);
        }

        private TempFolder folder;
        private SettingsSnapshot snapshot;
        private EQData eq;
        private Filters filters;
        private Sounds sounds;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            snapshot = new SettingsSnapshot();
            Settings s = Settings.Instance;
            s.CfgDir = s.LogDir = s.TimerDir = folder.Path;
            s.SaveSpawnLogs = s.EmailAlerts = s.DiscordAlerts = false;
            s.NoneOnHunt = s.BeepOnHunt = s.PlayOnHunt = s.TalkOnHunt = false;
            eq = new EQData(s);
            eq.InitLookups();
            eq.alerts.LoadSpawnInfo();
            eq.alerts.Sounds = sounds = new Sounds();
            eq.alerts.EnablePlayAlerts();
            filters = new Filters(s);
            filters.globalHunt.Add("rat");
        }

        [TearDown]
        public void TearDown()
        {
            snapshot.Dispose();
            folder.Dispose();
        }

        private void See(string name) => eq.spawnProcessor.ProcessSpawns(
            new SPAWNINFO { SpawnID = 1, Name = name, Lastname = "", Type = 1, Level = 5, Class = 1, Race = 1 },
            new FakeRowList(), filters, new RegexHelper(), false);

        [TestCase("BeepOnHunt", "beep")]
        [TestCase("PlayOnHunt", "file")]
        [TestCase("TalkOnHunt", "speak")]
        public void An_alert_makes_the_chosen_sound(string setting, string expected)
        {
            typeof(Settings).GetProperty(setting).SetValue(Settings.Instance, true);
            See("a_rat00");
            Assert.That(sounds.Calls, Has.Count.EqualTo(1));
            Assert.That(sounds.Calls[0], Does.StartWith(expected));
            if (expected == "speak")
                Assert.That(sounds.Calls[0], Does.Contain("rat").And.EndsWith(", is up."));
        }

        [Test]
        public void Other_spawns_and_disabled_alerts_are_silent()
        {
            Settings.Instance.BeepOnHunt = true;
            See("a_snake00");
            eq.alerts.DisablePlayAlerts();
            eq.Clear();
            See("a_rat00");
            Assert.That(sounds.Calls, Is.Empty);
        }

        [Test]
        public void The_map_alert_uses_the_sound_from_the_settings()
        {
            Settings.Instance.AlertSound = "Hand";
            eq.alerts.PlayAlertSound();
            Assert.That(sounds.Calls, Is.EqualTo(new[] { "system Hand" }));
        }

        [TestCase(typeof(SavedWindowState), typeof(FormWindowState))]
        [TestCase(typeof(SavedStartPosition), typeof(FormStartPosition))]
        public void Saved_window_settings_match_the_real_ones(Type saved, Type real) =>
            Assert.That(Enum.GetNames(saved).Select(n => n + (int)Enum.Parse(saved, n)),
                Is.EquivalentTo(Enum.GetNames(real).Select(n => n + (int)Enum.Parse(real, n))));
    }
}
