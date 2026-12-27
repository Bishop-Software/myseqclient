using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Which spawns are sent to Discord, and how messages are combined. Nothing goes online.</summary>
    [TestFixture]
    public class DiscordAlertTests
    {
        private SettingsSnapshot snapshot;
        private Settings settings;
        private Filters filters;
        private BlockingCollection<string> sent;
        private Alerts alerts;

        [SetUp]
        public void SetUp()
        {
            snapshot = new SettingsSnapshot();
            settings = Settings.Instance;
            settings.DiscordAlerts = true;
            settings.CorpseAlerts = true;
            settings.DiscordOnHunt = settings.DiscordOnCaution = settings.DiscordOnDanger = settings.DiscordOnAlert = false;
            settings.NoneOnHunt = settings.NoneOnCaution = settings.NoneOnDanger = settings.NoneOnAlert = true;
            settings.EmailAlerts = false;
            filters = new Filters(settings);
            sent = new BlockingCollection<string>();
            alerts = new Alerts(settings, new DiscordQueue(sent.Add, TimeSpan.Zero));
            alerts.LoadSpawnInfo();
            alerts.EnablePlayAlerts();
        }

        [TearDown]
        public void TearDown() => snapshot.Dispose();

        [Test]
        public void Only_the_chosen_types_are_sent([Values("Hunt", "Caution", "Danger", "Alert")] string chosen,
            [Values("Hunt", "Caution", "Danger", "Alert")] string type, [Values] bool global)
        {
            typeof(Settings).GetProperty("DiscordOn" + chosen).SetValue(settings, true);
            AddFilter(type, global);

            See("a rat");

            Assert.That(Sent(), chosen == type ? Does.StartWith("a rat Spawned at ") : Is.Null);
        }

        [Test]
        public void Only_rare_mobs_are_sent_until_the_user_chooses()
        {
            var defaults = (Settings)Activator.CreateInstance(typeof(Settings), true);

            Assert.That(new[] { defaults.DiscordOnHunt, defaults.DiscordOnCaution, defaults.DiscordOnDanger, defaults.DiscordOnAlert },
                Is.EqualTo(new[] { false, false, false, true }));
        }

        [Test]
        public void Nothing_is_sent_while_the_toolbar_button_is_off()
        {
            settings.DiscordOnHunt = true;
            settings.DiscordAlerts = false;
            filters.hunt.Add("a rat");

            See("a rat");

            Assert.That(Sent(), Is.Null);
        }

        [Test]
        public void Nothing_is_sent_right_after_zoning()
        {
            settings.DiscordOnHunt = true;
            filters.hunt.Add("a rat");
            alerts.DisablePlayAlerts();

            See("a rat");

            Assert.That(Sent(), Is.Null);
        }

        [Test]
        public void An_email_filter_alone_sends_nothing_to_Discord()
        {
            settings.DiscordOnAlert = true;
            filters.emailAlert.Add("a rat");
            alerts.DisablePlayAlerts(); // no beep
            SPAWNINFO spawn = See("a rat");
            Assert.That(spawn.isAlert, Is.True);

            alerts.EnablePlayAlerts();
            filters.emailAlert.Clear();
            filters.emailAlert.Add("a bat");
            See("a bat");

            Assert.That(Sent(), Is.Null);
        }

        [Test]
        public void A_mob_with_a_hunted_weapon_is_sent_once_with_its_own_name()
        {
            settings.DiscordOnHunt = true;
            filters.hunt.Add("a guard");
            filters.primaryItem.Add("Fiery Sword");
            filters.offhandItem.Add("Shield");

            See("a guard", "Fiery Sword", "Shield");

            Assert.That(Sent(), Does.StartWith("a guard Spawned at ").And.Not.Contain("\n"));
            Assert.That(Sent(), Is.Null);
        }

        [Test]
        public void Messages_during_the_pause_are_sent_together()
        {
            var clock = Stopwatch.StartNew();
            var queue = new DiscordQueue(sent.Add, TimeSpan.FromMilliseconds(600));

            queue.Add("first");
            Assert.That(sent.TryTake(out string first, 5000), Is.True);
            Assert.That(first, Is.EqualTo("first"));
            for (int i = 1; i <= DiscordQueue.MostLines + 7; i++)
                queue.Add("mob " + i);

            Assert.That(sent.TryTake(out string rest, 5000), Is.True);
            Assert.That(clock.ElapsedMilliseconds, Is.GreaterThan(500));
            string[] lines = rest.Split('\n');
            Assert.That(lines.Take(DiscordQueue.MostLines), Is.EqualTo(Enumerable.Range(1, DiscordQueue.MostLines).Select(i => "mob " + i)));
            Assert.That(lines.Last(), Is.EqualTo("and 7 more"));
            Assert.That(sent.TryTake(out _, 800), Is.False);
        }

        [Test]
        public void A_failed_message_does_not_stop_the_next_one()
        {
            int calls = 0;
            var queue = new DiscordQueue(text =>
            {
                if (Interlocked.Increment(ref calls) == 1)
                    throw new InvalidOperationException("no connection");
                sent.Add(text);
            }, TimeSpan.FromMilliseconds(50));

            queue.Add("lost");
            Assert.That(() => Volatile.Read(ref calls), Is.EqualTo(1).After(5000, 10));
            queue.Add("next");

            Assert.That(sent.TryTake(out string text, 5000), Is.True);
            Assert.That(text, Is.EqualTo("next"));
        }

        private void AddFilter(string type, bool global)
        {
            var list = type switch
            {
                "Hunt" => global ? filters.globalHunt : filters.hunt,
                "Caution" => global ? filters.globalCaution : filters.caution,
                "Danger" => global ? filters.globalDanger : filters.danger,
                _ => global ? filters.globalAlert : filters.alert,
            };
            list.Add("a rat");
        }

        private SPAWNINFO See(string name, string primary = "", string offhand = "")
        {
            var spawn = new SPAWNINFO { Name = name };
            string listText = name;
            alerts.CheckSpawn(spawn, filters, name, name, primary, offhand, ref listText);
            return spawn;
        }

        /// <summary>The next message, or null if there is none.</summary>
        private string Sent() => sent.TryTake(out string message, 150) ? message : null;
    }
}
