using System;
using System.Collections;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Sends spawn records to SpawnProcessor.ProcessSpawns and checks the stored mob and its list row.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class SpawnProcessingTests
    {
        private const byte Player = 0, Npc = 1, Corpse = 2;
        private const int InvisibleMan = 127;

        // Columns of the spawn list
        private const int Level = 1, Class = 2, Primary = 3, Offhand = 4, Race = 5, Owner = 6, LastName = 7,
            Speed = 10, SpawnId = 11, X = 13, Y = 14, Z = 15, Distance = 16;

        private TempFolder folder;
        private SettingsSnapshot settings;
        private EQData eq;
        private frmMain main;
        private Filters filters;
        private ListViewPanel spawnList;
        private ListViewPanel groundItemList;
        private ToolStripTextBox[] searchBoxes;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            folder.Write("Classes.txt", "Unknown", "Warrior", "Cleric");
            folder.Write("Races.txt", "Unknown", "Human", "Barbarian");
            folder.Write("GroundItems.ini", "[Items]", "IT10400_ACTORDEF=Fiery Sword", "IT10500_ACTORDEF=Round Shield");

            settings = new SettingsSnapshot();
            Settings.Instance.CfgDir = Settings.Instance.LogDir = Settings.Instance.TimerDir = folder.Path;
            Settings.Instance.SaveSpawnLogs = Settings.Instance.EmailAlerts = Settings.Instance.DiscordAlerts = false;

            eq = new EQData(Settings.Instance);
            eq.InitLookups();
            eq.alerts.LoadSpawnInfo();
            eq.playerinfo.Name = "Tester";
            eq.playerinfo.Level = 50;

            // The real constructor loads the user's settings, so build the form without running it.
            main = (frmMain)RuntimeHelpers.GetUninitializedObject(typeof(frmMain));
            GC.SuppressFinalize(main);
            SetPrivate(main, "settings", Settings.Instance);
            FieldInfo levelBox = typeof(frmMain).GetField("toolStripLevel", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            levelBox.SetValue(main, Activator.CreateInstance(levelBox.FieldType));
            searchBoxes = Enumerable.Range(0, 6).Select(i => new ToolStripTextBox()).ToArray();
            main.toolStripLookupBox = searchBoxes[0];
            main.toolStripLookupBox1 = searchBoxes[1];
            main.toolStripLookupBox2 = searchBoxes[2];
            main.toolStripLookupBox3 = searchBoxes[3];
            main.toolStripLookupBox4 = searchBoxes[4];
            main.toolStripLookupBox5 = searchBoxes[5];
            eq.fillConColors(main);

            filters = new Filters(Settings.Instance);
            spawnList = new ListViewPanel(0, Settings.Instance);
            spawnList.listView.BackColor = Color.Black;
            groundItemList = new ListViewPanel(2, Settings.Instance);
        }

        [TearDown]
        public void TearDown()
        {
            spawnList.Dispose();
            groundItemList.Dispose();
            foreach (ToolStripTextBox box in searchBoxes)
                box.Dispose();
            settings.Dispose();
            folder.Dispose();
        }

        #region Helpers

        private static SPAWNINFO Spawn(uint id, string name, byte type = Npc, byte level = 50, byte @class = 1, int race = 1,
            uint owner = 0, int primary = 0, int offhand = 0, string lastName = "", float speed = 0, float x = 0, float y = 0, float z = 0)
        {
            byte[] record = new RecordBuilder(SPAWNINFO.PacketType.Spawn).Name(name).Position(x, y, z)
                .Put(46, BitConverter.GetBytes(speed)).Put(50, BitConverter.GetBytes(id)).Put(54, BitConverter.GetBytes(owner))
                .Put(58, type, @class).Put(60, BitConverter.GetBytes(race)).Put(64, level)
                .Put(66, BitConverter.GetBytes(primary)).Put(70, BitConverter.GetBytes(offhand))
                .Put(74, Encoding.ASCII.GetBytes(lastName)).Build();
            var si = new SPAWNINFO();
            si.frombytes(record, 0);
            return si;
        }

        private void Send(SPAWNINFO si, bool updateHidden = false) =>
            eq.spawnProcessor.ProcessSpawns(si, main, spawnList, filters, null, new RegexHelper(), updateHidden);

        /// <summary>Sends a change to a known mob. Most details are only looked at every tenth time or so.</summary>
        private void SendChange(SPAWNINFO si)
        {
            Mob(si.SpawnID).refresh = 100;
            Send(si);
        }

        private SPAWNINFO Mob(uint id) => (SPAWNINFO)eq.GetMobsReadonly()[id];

        private string Column(uint id, int column) => Mob(id).listitem.SubItems[column].Text;

        private string[] Listed() => spawnList.listView.Items.Cast<ListViewItem>().Select(i => i.SubItems[SpawnId].Text).ToArray();

        private void EndOfReply()
        {
            eq.ProcessSpawnList(spawnList);
            eq.checkMobs(spawnList, groundItemList);
        }

        private static void SetShow(string setting, bool value) => typeof(Settings).GetProperty(setting).SetValue(Settings.Instance, value);

        private static bool Flag(SPAWNINFO mob, string flag) => (bool)typeof(SPAWNINFO).GetField(flag).GetValue(mob);

        private ArrayList FilterList(string name) => (ArrayList)typeof(Filters).GetField(name).GetValue(filters);

        #endregion

        #region Spawn list filters

        private void Filter(Action<SpawnFilter> change)
        {
            change(eq.spawnFilter);
            eq.ApplySpawnFilter(spawnList);
        }

        private void SendMixedSpawns()
        {
            Send(Spawn(1, "Tester", Player, 50, 2, 1));
            Send(Spawn(2, "a_rat00", Npc, 10, 1, 2));
            Send(Spawn(3, "a_cleric00", Npc, 60, 2, 1));
            Send(Spawn(4, "a_cleric01", Npc, 66, 2, 2));
            Send(Spawn(5, "a_rat's_corpse00", Corpse, 10, 1, 2));
            Send(Spawn(6, "Pet00", Npc, 40, 1, 1, owner: 1));
            Send(Spawn(7, "Merc00", Npc, 50, 1, 1, lastName: "Tester's Mercenary"));
            EndOfReply();
        }

        [TestCase("Barbarian", "", null, null, SpawnKind.Any, "2 4 5")]
        [TestCase("", "Cleric", null, null, SpawnKind.Any, "1 3 4")]
        [TestCase("", "Cleric", 60, 65, SpawnKind.Any, "3")]
        [TestCase("", "", 50, null, SpawnKind.Any, "1 3 4 7")]
        [TestCase("", "", null, 10, SpawnKind.Any, "2 5")]
        [TestCase("", "", null, null, SpawnKind.NPC, "2 3 4")]
        [TestCase("", "", null, null, SpawnKind.Player, "1")]
        [TestCase("", "", null, null, SpawnKind.Corpse, "5")]
        [TestCase("", "", null, null, SpawnKind.Pet, "6")]
        [TestCase("", "", null, null, SpawnKind.Mercenary, "7")]
        [TestCase("", "", null, null, SpawnKind.Any, "1 2 3 4 5 6 7")]
        public void Filters_choose_what_is_listed(string race, string @class, int? lowest, int? highest, SpawnKind kind, string expected)
        {
            void Choose(SpawnFilter f)
            {
                f.Race = race;
                f.Class = @class;
                f.LowestLevel = lowest;
                f.HighestLevel = highest;
                f.Kind = kind;
            }

            SendMixedSpawns();
            Filter(Choose);
            Assert.That(Listed(), Is.EquivalentTo(expected.Split(' ')), "spawns that were listed");
            Assert.That(eq.HeldBackCount(), Is.EqualTo(7 - Listed().Length));

            Filter(f => f.Clear());
            Assert.That(Listed(), Has.Length.EqualTo(7));
            Assert.That(eq.HeldBackCount(), Is.Zero);

            eq.Clear();
            spawnList.listView.Items.Clear();
            Filter(Choose);
            SendMixedSpawns();
            Assert.That(Listed(), Is.EquivalentTo(expected.Split(' ')), "new spawns");
        }

        [Test]
        public void Races_and_classes_are_those_in_the_zone()
        {
            Assert.That(eq.spawnFilter.Races(), Is.Empty);
            Send(Spawn(1, "a_rat00", @class: 1, race: 2));
            Send(Spawn(2, "a_cleric00", @class: 2, race: 1));
            Send(Spawn(3, "a_cleric01", @class: 2, race: 1));

            Assert.That(eq.spawnFilter.Races(), Is.EqualTo(new[] { "Barbarian", "Human" }));
            Assert.That(eq.spawnFilter.Classes(), Is.EqualTo(new[] { "Cleric", "Warrior" }));
            eq.spawnFilter.Race = "Human";
            Assert.That(eq.spawnFilter.Classes(), Is.EqualTo(new[] { "Cleric" }));
        }

        [Test]
        public void A_spawn_that_changes_enters_and_leaves_the_filtered_list()
        {
            Send(Spawn(1, "a_rat00", level: 10));
            EndOfReply();
            Filter(f => f.LowestLevel = 20);
            Assert.That(Listed(), Is.Empty);

            SendChange(Spawn(1, "a_rat00", level: 20));
            EndOfReply();
            Assert.That(Listed(), Is.EqualTo(new[] { "1" }));

            SendChange(Spawn(1, "a_rat00", level: 19));
            EndOfReply();
            Assert.That(Listed(), Is.Empty);
        }

        [Test]
        public void A_filter_that_changes_before_a_row_is_removed_keeps_one_row()
        {
            Send(Spawn(1, "a_rat00", level: 10));
            EndOfReply();
            Filter(f => f.HighestLevel = 15);
            SendChange(Spawn(1, "a_rat00", level: 20)); // removed at the end of the reply
            Filter(f => f.Clear());
            EndOfReply();
            Assert.That(Listed(), Is.EqualTo(new[] { "1" }));
        }

        [Test]
        public void Filters_and_the_view_menu_work_together()
        {
            Send(Spawn(1, "a_rat00", level: 10));
            EndOfReply();
            Filter(f => f.LowestLevel = 20);

            SetShow("ShowNPCs", false);
            Send(Spawn(1, "a_rat00", level: 10), updateHidden: true);
            EndOfReply();
            Filter(f => f.Clear());
            Assert.That(Listed(), Is.Empty, "still hidden by the menu");

            Filter(f => f.LowestLevel = 20);
            SetShow("ShowNPCs", true);
            Send(Spawn(1, "a_rat00", level: 10), updateHidden: true);
            EndOfReply();
            Assert.That(Listed(), Is.Empty, "still held back by the filter");

            Filter(f => f.Clear());
            Assert.That(Listed(), Is.EqualTo(new[] { "1" }));
        }

        [Test]
        public void Filtered_spawns_are_only_hidden_on_the_map_when_asked()
        {
            Send(Spawn(1, "a_rat00", level: 10, x: 5, y: 5));
            EndOfReply();
            Filter(f => f.LowestLevel = 20);

            Settings.Instance.HideFilteredOnMap = false;
            Assert.That(eq.IsHiddenOnMap(Mob(1)), Is.False);
            Assert.That(eq.FindMob(1, 5, 5), Is.SameAs(Mob(1)));

            Settings.Instance.HideFilteredOnMap = true;
            Assert.That(eq.IsHiddenOnMap(Mob(1)), Is.True);
            Assert.That(eq.FindMob(1, 5, 5), Is.Null);
            Filter(f => f.Clear());
            Assert.That(eq.IsHiddenOnMap(Mob(1)), Is.False);
        }

        [Test]
        public void A_filtered_spawn_still_gives_an_alert()
        {
            Settings.Instance.HideFilteredOnMap = true;
            Filter(f => f.LowestLevel = 60);
            FilterList("hunt").Add("Fippy");
            Send(Spawn(1, "Fippy_Darkpaw00", level: 5));
            EndOfReply();
            Assert.That(Listed(), Is.Empty);
            Assert.That(Mob(1).isHunt, Is.True);
        }

        #endregion

        #region New spawns

        [Test]
        public void A_new_spawn_is_stored_and_listed_with_its_details()
        {
            eq.playerinfo.X = 10;
            eq.playerinfo.Y = 20;
            eq.playerinfo.Z = 5;

            Send(Spawn(7, "a_large_rat00", level: 12, @class: 2, race: 2, primary: 10400, offhand: 10500,
                lastName: "of Doom", speed: 1.5f, x: 13, y: 24, z: 5));
            EndOfReply();

            Assert.That(Listed(), Is.EqualTo(new[] { "7" }));
            Assert.That(Mob(7).listitem.Text, Is.EqualTo("a large rat00"));
            Assert.That(Column(7, Level), Is.EqualTo("12"));
            Assert.That(Column(7, Class), Is.EqualTo("Cleric"));
            Assert.That(Column(7, Primary), Is.EqualTo("Fiery Sword"));
            Assert.That(Column(7, Offhand), Is.EqualTo("Round Shield"));
            Assert.That(Column(7, Race), Is.EqualTo("Barbarian"));
            Assert.That(Column(7, Owner), Is.Empty);
            Assert.That(Column(7, LastName), Is.EqualTo("of Doom"));
            Assert.That(Column(7, Speed), Is.EqualTo(1.5f.ToString()));
            Assert.That(Column(7, X), Is.EqualTo(13f.ToString("#.000")));
            Assert.That(Column(7, Y), Is.EqualTo(24f.ToString("#.000")));
            Assert.That(Column(7, Z), Is.EqualTo(5f.ToString("#.000")));
            Assert.That(Column(7, Distance), Is.EqualTo(5f.ToString("#.000")));
        }

        [Test]
        public void A_spawn_without_a_name_is_ignored()
        {
            Send(Spawn(7, ""));
            Assert.That(eq.GetMobsReadonly(), Is.Empty);
        }

        [Test]
        public void A_repeated_spawn_is_listed_once()
        {
            for (int i = 0; i < 30; i++)
            {
                Send(Spawn(7, "a_rat00"));
                EndOfReply();
            }
            Assert.That(Listed(), Is.EqualTo(new[] { "7" }));
        }

        #endregion

        #region Types

        [Test]
        public void A_player()
        {
            Send(Spawn(7, "Someone", Player));
            Assert.That(Mob(7).IsPlayer(), Is.True);
            Assert.That(Mob(7).isCorpse, Is.False);
        }

        [TestCase("a_rat's_corpse00", false, false)]
        [TestCase("Someone's corpse0", true, false)]
        [TestCase("Tester's corpse0", true, true)]
        public void A_corpse(string name, bool isPlayer, bool isMine)
        {
            Send(Spawn(7, name, Corpse));
            Assert.That(Mob(7).isCorpse, Is.True);
            Assert.That(Mob(7).IsPlayer(), Is.EqualTo(isPlayer));
            Assert.That(Mob(7).m_isMyCorpse, Is.EqualTo(isMine));
        }

        [TestCase("Someones_Mount00", "", "isMount")]
        [TestCase("Someone`s_familiar00", "", "isFamiliar")]
        [TestCase("Hired_Help00", "Someone's Mercenary", "isMerc")]
        public void A_mount_familiar_or_mercenary(string name, string lastName, string flag)
        {
            Send(Spawn(7, name, lastName: lastName));
            foreach (string other in new[] { "isMount", "isFamiliar", "isMerc" })
                Assert.That(Flag(Mob(7), other), Is.EqualTo(other == flag), other);
        }

        [TestCase("_controller00", 50, 1)]
        [TestCase("a_trigger00", 1, 1)]
        [TestCase("a_trigger00", 50, 62)]
        public void An_invisible_man_is_an_event_controller(string name, int level, int @class)
        {
            Send(Spawn(7, name, level: (byte)level, @class: (byte)@class, race: InvisibleMan));
            Assert.That(Mob(7).isEventController, Is.True);
            Assert.That(Mob(7).listitem.ForeColor, Is.EqualTo(Color.DarkOrchid));
        }

        [Test]
        public void An_LDoN_object()
        {
            Send(Spawn(7, "a_chest00", @class: 62));
            Assert.That(Mob(7).isLDONObject, Is.True);
            Assert.That(Mob(7).listitem.ForeColor, Is.EqualTo(Color.Gray));
        }

        [Test]
        public void A_pet_shows_its_owner()
        {
            Send(Spawn(1, "Someone", Player));
            Send(Spawn(2, "Gobab", owner: 1));
            Assert.That(Mob(2).isPet, Is.True);
            Assert.That(Column(2, Owner), Is.EqualTo("Someone"));
        }

        [Test]
        public void A_mob_owned_by_an_npc_is_not_a_pet()
        {
            Send(Spawn(1, "an_orc_shaman00"));
            Send(Spawn(2, "a_wolf00", owner: 1));
            Assert.That(Mob(2).isPet, Is.False);
            Assert.That(Column(2, Owner), Is.EqualTo("an orc shaman00"));
        }

        [Test]
        public void A_pet_that_arrives_before_its_owner_is_recognised_later()
        {
            Send(Spawn(2, "Gobab", owner: 1));
            Assert.That(Mob(2).isPet, Is.False);

            Send(Spawn(1, "Someone", Player));
            SendChange(Spawn(2, "Gobab", owner: 1));

            Assert.That(Mob(2).isPet, Is.True);
            Assert.That(Column(2, Owner), Is.EqualTo("Someone"));
        }

        #endregion

        #region Colours

        [TestCase(1, "Gray")]
        [TestCase(50, "White")]
        [TestCase(53, "Yellow")]
        [TestCase(54, "Red")]
        [TestCase(80, "Red")]
        public void The_row_has_the_con_colour(int level, string colour)
        {
            Send(Spawn(7, "a_rat00", level: (byte)level));
            Assert.That(Mob(7).listitem.ForeColor.Name, Is.EqualTo(colour));
        }

        [TestCase(50, "Black")]
        [TestCase(53, "Goldenrod")]
        public void White_and_yellow_are_darkened_on_a_white_list(int level, string colour)
        {
            spawnList.listView.BackColor = Color.White;
            Send(Spawn(7, "a_rat00", level: (byte)level));
            Assert.That(Mob(7).listitem.ForeColor.Name, Is.EqualTo(colour));
        }

        #endregion

        #region Hidden spawns

        private static readonly object[] HiddenTypes =
        {
            new object[] { "ShowPlayers", "Someone", Player, 0u, 1 },
            new object[] { "ShowNPCs", "a_rat00", Npc, 0u, 1 },
            new object[] { "ShowCorpses", "a_rat's_corpse00", Corpse, 0u, 1 },
            new object[] { "ShowPCCorpses", "Someone's corpse0", Corpse, 0u, 1 },
            new object[] { "ShowMyCorpse", "Tester's corpse0", Corpse, 0u, 1 },
            new object[] { "ShowMounts", "Someones_Mount00", Npc, 0u, 1 },
            new object[] { "ShowFamiliars", "Someone`s_familiar00", Npc, 0u, 1 },
            new object[] { "ShowPets", "Gobab", Npc, 1u, 1 },
            new object[] { "ShowInvis", "_controller00", Npc, 0u, InvisibleMan },
        };

        [TestCaseSource(nameof(HiddenTypes))]
        public void A_new_spawn_of_a_hidden_type_is_stored_but_not_listed(string setting, string name, byte type, uint owner, int race)
        {
            Send(Spawn(1, "Owner", Player));
            SetShow(setting, false);

            Send(Spawn(7, name, type, owner: owner, race: race));
            EndOfReply();

            Assert.That(Mob(7).hidden, Is.True);
            Assert.That(Listed(), Is.EqualTo(new[] { "1" }));
        }

        [TestCaseSource(nameof(HiddenTypes))]
        public void Turning_a_type_off_and_on_removes_and_restores_its_row(string setting, string name, byte type, uint owner, int race)
        {
            Send(Spawn(1, "Owner", Player));
            Send(Spawn(7, name, type, owner: owner, race: race));
            EndOfReply();
            Assert.That(Listed(), Does.Contain("7"));

            SetShow(setting, false);
            Send(Spawn(7, name, type, owner: owner, race: race), updateHidden: true);
            EndOfReply();
            Assert.That(Listed(), Does.Not.Contain("7"));

            SetShow(setting, true);
            Send(Spawn(7, name, type, owner: owner, race: race), updateHidden: true);
            EndOfReply();
            Assert.That(Listed(), Does.Contain("7"));
        }

        #endregion

        #region Alerts

        [TestCase("hunt", "isHunt", "[H]")]
        [TestCase("globalHunt", "isHunt", "[H]")]
        [TestCase("caution", "isCaution", "[C]")]
        [TestCase("globalCaution", "isCaution", "[C]")]
        [TestCase("danger", "isDanger", "[D]")]
        [TestCase("globalDanger", "isDanger", "[D]")]
        [TestCase("alert", "isAlert", "[R]")]
        [TestCase("globalAlert", "isAlert", "[R]")]
        public void A_match_is_flagged_and_marked_in_bold(string list, string flag, string mark)
        {
            FilterList(list).Add("large rat");
            Send(Spawn(7, "a_large_rat00"));
            Send(Spawn(8, "a_snake00"));

            foreach (string other in new[] { "isHunt", "isCaution", "isDanger", "isAlert" })
                Assert.That(Flag(Mob(7), other), Is.EqualTo(other == flag), other);
            Assert.That(Mob(7).listitem.Text, Is.EqualTo($" {mark} a large rat00  {mark}"));
            Assert.That(Mob(7).listitem.Font.Bold, Is.True);

            Assert.That(Flag(Mob(8), flag), Is.False);
            Assert.That(Mob(8).listitem.Text, Is.EqualTo("a snake00"));
        }

        [Test]
        public void Only_the_first_matching_list_counts()
        {
            foreach (string list in new[] { "alert", "danger", "caution", "hunt" })
                FilterList(list).Add("a rat");
            Send(Spawn(7, "a_rat00"));

            Assert.That(Mob(7).isHunt, Is.True);
            Assert.That(Mob(7).isCaution || Mob(7).isDanger || Mob(7).isAlert, Is.False);
        }

        [TestCase("primaryItem", 10400, 0)]
        [TestCase("offhandItem", 0, 10400)]
        public void A_held_item_can_match(string list, int primary, int offhand)
        {
            FilterList(list).Add("Fiery Sword");
            Send(Spawn(7, "a_rat00", primary: primary, offhand: offhand));
            Send(Spawn(8, "a_rat01", primary: offhand, offhand: primary));

            Assert.That(Mob(7).isHunt, Is.True);
            Assert.That(Mob(8).isHunt, Is.False);
        }

        [TestCase("Bo`bark_the_Twisted00", "Bo`bark the Twisted")]
        [TestCase("Bo`bark_the_Twisted00", "Bo`bark")]
        [TestCase("Bo`bark_the_Twisted00", "Bobark the Twisted", Description = "without the punctuation")]
        [TestCase("Bo`bark_the_Twisted00", "bark the Twisted")]
        [TestCase("#Coercer_T`vala00", "#Coercer T`vala")]
        [TestCase("Bzzt,_Worker_Leader00", "Bzzt, Worker Leader")]
        [TestCase("a_Sludge-Eating_Fly00", "Sludge-Eating Fly")]
        [TestCase("Rallos's_Guard00", "Rallos's Guard")]
        [TestCase("Bo`bark00", "^Bo`bark$")]
        public void A_filter_matches_a_name_with_punctuation(string name, string filter)
        {
            filters.hunt.Add(filter);
            Send(Spawn(7, name));
            Send(Spawn(8, "Vorgal_the_Devourer00"));
            Assert.That(Mob(7).isHunt, Is.True);
            Assert.That(Mob(8).isHunt, Is.False);
        }

        [TestCase("Bo`bark", true)]
        [TestCase("Bobark", true)]
        [TestCase("Bo`", false)]
        public void Full_text_matching_accepts_a_name_with_or_without_punctuation(string filter, bool matches)
        {
            Settings.Instance.MatchFullTextH = true;
            eq.alerts.LoadSpawnInfo();
            filters.hunt.Add(filter);
            Send(Spawn(7, "Bo`bark00"));
            Assert.That(Mob(7).isHunt, Is.EqualTo(matches));
        }

        [TestCase("caution", "isCaution")]
        [TestCase("danger", "isDanger")]
        [TestCase("alert", "isAlert")]
        [TestCase("emailAlert", "isAlert")]
        [TestCase("globalHunt", "isHunt")]
        [TestCase("globalCaution", "isCaution")]
        [TestCase("globalDanger", "isDanger")]
        [TestCase("globalAlert", "isAlert")]
        public void Every_list_matches_a_name_with_punctuation(string list, string flag)
        {
            FilterList(list).Add("Bo`bark");
            Send(Spawn(7, "Bo`bark00"));
            Assert.That(Flag(Mob(7), flag), Is.True);
        }

        [TestCase("alert", true, true)]
        [TestCase("globalAlert", true, true)]
        [TestCase("alert", false, false)]
        [TestCase("globalAlert", false, false)]
        public void Rare_mobs_on_either_list_send_a_discord_alert_when_it_is_on(string list, bool discordOn, bool sends)
        {
            string url = DiscordSettings.Instance.DiscordWebhookUrl;
            LogLevel level = LogLib.maxLogLevel;
            try
            {
                // Not a webhook address, so the attempt fails without using the network and is logged.
                DiscordSettings.Instance.DiscordWebhookUrl = "not a webhook";
                LogLib.maxLogLevel = LogLevel.Error;
                Settings.Instance.DiscordAlerts = discordOn;
                Settings.Instance.NoneOnAlert = Settings.Instance.TalkOnAlert = Settings.Instance.PlayOnAlert = Settings.Instance.BeepOnAlert = false;
                eq.alerts.EnablePlayAlerts();
                FilterList(list).Add("Fippy");

                Send(Spawn(1, "Fippy_Darkpaw00"));

                // The alert is sent on its own thread.
                Assert.That(SpinWait.SpinUntil(DiscordWasTried, sends ? 10000 : 300), Is.EqualTo(sends));
            }
            finally
            {
                LogLib.maxLogLevel = level;
                DiscordSettings.Instance.DiscordWebhookUrl = url;
            }
        }

        private bool DiscordWasTried()
        {
            Thread.Sleep(10);
            try
            {
                return Directory.GetFiles(folder.Path, DateTime.Now.ToString("MM-dd-yyyy") + ".txt")
                    .Any(f => File.ReadAllText(f).Contains("Error sending Discord alert"));
            }
            catch (IOException) { return false; } // still being written
        }

        [Test]
        public void Full_text_matching_needs_the_whole_name()
        {
            Settings.Instance.MatchFullTextH = true;
            eq.alerts.LoadSpawnInfo();
            filters.hunt.Add("a rat");
            Send(Spawn(7, "a_rat00"));
            Send(Spawn(8, "a_rat_king00"));

            Assert.That(Mob(7).isHunt, Is.True);
            Assert.That(Mob(8).isHunt, Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Corpses_match_only_when_corpse_alerts_are_on(bool corpseAlerts)
        {
            Settings.Instance.CorpseAlerts = corpseAlerts;
            filters.hunt.Add("a rat");
            Send(Spawn(7, "a_rat's_corpse00", Corpse));
            Assert.That(Mob(7).isHunt, Is.EqualTo(corpseAlerts));
        }

        [TestCase("Someones_Mount00", "", 0u, 1, 1)]
        [TestCase("Someone`s_familiar00", "", 0u, 1, 1)]
        [TestCase("Some_Help00", "Someone's Mercenary", 0u, 1, 1)]
        [TestCase("Some_Pet00", "", 1u, 1, 1)]
        [TestCase("_Some_controller00", "", 0u, 1, InvisibleMan)]
        [TestCase("Some_chest00", "", 0u, 62, 1)]
        public void Types_that_never_match(string name, string lastName, uint owner, int @class, int race)
        {
            Send(Spawn(1, "Owner", Player));
            filters.hunt.Add("Some");
            Send(Spawn(7, name, lastName: lastName, owner: owner, @class: (byte)@class, race: race));
            Assert.That(Mob(7).isHunt, Is.False);
        }

        #endregion

        #region Mob search

        [Test]
        public void A_search_box_marks_matching_spawns([Range(0, 5)] int box)
        {
            searchBoxes[box].Text = "LARGE";
            Send(Spawn(7, "a_large_rat00"));
            Send(Spawn(8, "a_snake00"));

            Assert.That(Mob(7).isLookup, Is.True);
            Assert.That(Mob(8).isLookup, Is.False);
        }

        [Test]
        public void A_search_finds_a_new_spawn_with_punctuation_in_its_name()
        {
            searchBoxes[0].Text = "Bo`bark";
            Send(Spawn(7, "Bo`bark00"));
            Assert.That(Mob(7).isLookup, Is.True);
        }

        [Test]
        public void The_search_box_hint_is_not_a_search()
        {
            foreach (ToolStripTextBox box in searchBoxes)
                box.Text = "Mob Search";
            Send(Spawn(7, "Mob_Search00"));
            Assert.That(Mob(7).isLookup, Is.False);
        }

        [Test]
        public void A_search_that_is_not_a_valid_pattern_does_not_lose_spawns()
        {
            searchBoxes[0].Text = "(";
            Send(Spawn(7, "a_rat00"));
            Assert.That(Mob(7), Is.Not.Null);
        }

        [Test]
        public void An_alert_filter_that_is_not_a_valid_pattern_does_not_lose_spawns()
        {
            filters.hunt.Add("a rat (");
            filters.hunt.Add("a snake");
            Send(Spawn(7, "a_rat00"));
            Send(Spawn(8, "a_snake00"));
            Assert.That(Mob(7).isHunt, Is.False);
            Assert.That(Mob(8).isHunt, Is.True);
        }

        [Test]
        public void A_search_marks_spawns_already_on_the_map([Range(0, 5)] int box)
        {
            Send(Spawn(7, "a_large_rat00"));
            Send(Spawn(8, "a_snake00"));
            eq.MarkLookups(box + ":LARGE_RAT");

            Assert.That(Mob(7).isLookup, Is.True);
            Assert.That(Mob(7).lookupNumber, Is.EqualTo((box + 1).ToString()));
            Assert.That(Mob(8).isLookup, Is.False);
        }

        [Test]
        public void An_invalid_pattern_is_searched_as_plain_text([Range(0, 5)] int box)
        {
            Send(Spawn(7, "a_rat_(large)00"));
            Send(Spawn(8, "a_snake00"));
            eq.MarkLookups(box + ":(LARGE");

            Assert.That(Mob(7).isLookup, Is.True);
            Assert.That(Mob(8).isLookup, Is.False);
        }

        [Test]
        public void A_level_search_marks_only_that_level([Range(0, 5)] int box)
        {
            Send(Spawn(7, "a_rat00", level: 50));
            Send(Spawn(8, "a_snake00", level: 5));
            eq.MarkLookups(box + ":l:50");

            Assert.That(Mob(7).isLookup, Is.True);
            Assert.That(Mob(8).isLookup, Is.False);
        }

        [Test]
        public void A_filter_search_hides_the_mobs_it_finds([Range(0, 5)] int box)
        {
            Send(Spawn(7, "a_rat00"));
            Send(Spawn(8, "a_snake00"));
            eq.MarkLookups(box + ":rat", filterMob: true);

            Assert.That(Mob(7).hidden, Is.True);
            Assert.That(Mob(8).hidden, Is.False);
        }

        [Test]
        public void The_last_search_box_that_matches_wins()
        {
            Send(Spawn(7, "a_rat00"));
            eq.MarkLookups("4:rat");
            eq.MarkLookups("1:rat", filterMob: true);

            Assert.That(Mob(7).lookupNumber, Is.EqualTo("5"));
            Assert.That(Mob(7).hidden, Is.False);
        }

        [Test]
        public void An_empty_search_clears_only_its_own_box()
        {
            Send(Spawn(7, "a_rat00"));
            Send(Spawn(8, "a_snake00"));
            eq.MarkLookups("0:rat");
            eq.MarkLookups("1:snake");
            eq.MarkLookups("0:");

            Assert.That(Mob(7).isLookup, Is.False);
            Assert.That(Mob(8).lookupNumber, Is.EqualTo("2"));
        }

        #endregion

        #region Changes to a known spawn

        [Test]
        public void Changed_details_are_shown()
        {
            Send(Spawn(7, "a_rat00", level: 50, primary: 10400));
            SendChange(Spawn(7, "a_rat00", level: 54, @class: 2, race: 2, offhand: 10500));

            Assert.That(Column(7, Level), Is.EqualTo("54"));
            Assert.That(Column(7, Class), Is.EqualTo("Cleric"));
            Assert.That(Column(7, Race), Is.EqualTo("Barbarian"));
            Assert.That(Column(7, Primary), Is.Empty);
            Assert.That(Column(7, Offhand), Is.EqualTo("Round Shield"));
            Assert.That(Mob(7).listitem.ForeColor, Is.EqualTo(Color.Red));
        }

        [Test]
        public void Changed_details_are_picked_up_within_twelve_updates()
        {
            Send(Spawn(7, "a_rat00", level: 50));
            for (int i = 0; i < 12; i++)
                Send(Spawn(7, "a_rat00", level: 51));
            Assert.That(Mob(7).Level, Is.EqualTo(51));
        }

        [Test]
        public void A_new_name_keeps_the_alert_marks()
        {
            filters.hunt.Add("a rat");
            Send(Spawn(7, "a_rat00"));
            SendChange(Spawn(7, "a_fat_rat00"));
            Assert.That(Mob(7).Name, Is.EqualTo("a_fat_rat00"));
            Assert.That(Mob(7).listitem.Text, Is.EqualTo(" [H] a fat rat00  [H]"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void A_mob_that_dies_becomes_a_corpse(bool corpseAlerts)
        {
            Settings.Instance.CorpseAlerts = corpseAlerts;
            filters.hunt.Add("a rat");
            Send(Spawn(7, "a_rat00"));
            SendChange(Spawn(7, "a_rat's_corpse00", Corpse));

            Assert.That(Mob(7).isCorpse, Is.True);
            Assert.That(Mob(7).isHunt, Is.EqualTo(corpseAlerts));
            Assert.That(Mob(7).listitem.ForeColor, Is.EqualTo(Color.Gray));
            Assert.That(Mob(7).listitem.Text, Does.Contain("a rat's corpse00"));
        }

        [Test]
        public void Every_update_moves_the_mob_on_the_map()
        {
            Send(Spawn(7, "a_rat00"));
            Send(Spawn(7, "a_rat00", x: 1, y: 2, z: 3));
            Assert.That(new[] { Mob(7).X, Mob(7).Y, Mob(7).Z }, Is.EqualTo(new float[] { 1, 2, 3 }));

            Send(Spawn(7, "a_rat00", x: 1, y: 5, z: 6));
            Assert.That(new[] { Mob(7).X, Mob(7).Y, Mob(7).Z }, Is.EqualTo(new float[] { 1, 5, 6 }));
        }

        [Test]
        public void Only_the_selected_mob_updates_its_position_in_the_list()
        {
            Send(Spawn(7, "a_rat00", x: 100, y: 100, z: 100));
            Send(Spawn(8, "a_snake00", x: 100, y: 100, z: 100));
            eq.selectedID = 7;
            Send(Spawn(7, "a_rat00", x: 3, y: 4));
            Send(Spawn(8, "a_snake00", x: 3, y: 4));

            Assert.That(Mob(7).X, Is.EqualTo(3));
            Assert.That(Column(7, X), Is.EqualTo("3"));
            Assert.That(Column(7, Y), Is.EqualTo("4"));
            Assert.That(Column(7, Z), Is.EqualTo("0"));
            Assert.That(Column(7, Distance), Is.EqualTo(5f.ToString("#.000")));
            Assert.That(Column(8, X), Is.EqualTo(100f.ToString("#.000")));
        }

        [Test]
        public void The_selected_mob_updates_its_speed_in_the_list()
        {
            Send(Spawn(7, "a_rat00"));
            eq.selectedID = 7;
            Send(Spawn(7, "a_rat00", speed: 2));
            Assert.That(Column(7, Speed), Is.EqualTo("2"));
        }

        [Test]
        public void Other_mobs_update_their_speed_with_their_other_details()
        {
            Send(Spawn(7, "a_rat00"));
            SendChange(Spawn(7, "a_rat00", speed: 2));
            Assert.That(Column(7, Speed), Is.EqualTo("2"));
        }

        #endregion

        #region Spawns that leave

        [Test]
        public void A_spawn_that_is_no_longer_sent_is_removed_after_a_while()
        {
            Send(Spawn(7, "a_rat00"));
            Send(Spawn(8, "a_snake00"));
            EndOfReply();
            EndOfReply();
            Assert.That(Listed(), Does.Contain("7"), "one missed reply is not enough");

            for (int i = 0; i < 20; i++)
            {
                Send(Spawn(8, "a_snake00"));
                EndOfReply();
            }

            Assert.That(Listed(), Is.EqualTo(new[] { "8" }));
            Assert.That(Mob(7), Is.Null);
        }

        #endregion

        #region Alert delay

        [Test]
        public void Refreshing_the_spawn_list_only_mutes_alerts_for_the_usual_delay()
        {
            Settings.Instance.saveSpawnTimers = false; // no zone is loaded here
            using (var delay = new System.Timers.Timer(60000))
            {
                SetPrivate(main, "eq", eq);
                SetPrivate(main, "map", new EQMap());
                SetPrivate(main, "timDelayAlerts", delay);
                eq.alerts.EnablePlayAlerts();

                CallPrivate("mnuRefreshSpawnList_Click");
                Assert.That(AlertsPlay(), Is.False, "muted while the list fills again");
                Assert.That(delay.Enabled, Is.True, "the delay that turns alerts back on is running");

                CallPrivate("timDelayPlay_Tick");
                Assert.That(AlertsPlay(), Is.True);
                Assert.That(delay.Enabled, Is.False);
            }
        }

        private bool AlertsPlay() =>
            (bool)typeof(Alerts).GetField("playAlerts", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(eq.alerts);

        private void CallPrivate(string handler) =>
            typeof(frmMain).GetMethod(handler, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(main, new object[] { null, EventArgs.Empty });

        private static void SetPrivate(frmMain form, string field, object value) =>
            typeof(frmMain).GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(form, value);

        #endregion

        private string ConColors(int level)
        {
            Settings.Instance.SoDCon = Settings.Instance.SoFCon = false;
            Settings.Instance.DefaultCon = true;
            Settings.Instance.LevelOverride = level;
            eq.fillConColors(main);

            // The last level below the player with each color, and the last yellow level
            int Last(Color color) => Array.FindLastIndex(eq.conColors, b => b.Color == color);
            return Last(Color.Gray) + "/" + Last(Color.Lime) + "/" + Last(Color.Aqua) + "/" + Last(Color.Blue) + "/" + Last(Color.Yellow);
        }

        [TestCase(25, "15/17/19/24/28")]
        [TestCase(80, "58/63/74/79/83")]
        [TestCase(100, "78/83/94/99/103")]
        public void Con_colors_are_built_in_without_a_file(int level, string expected) =>
            Assert.That(ConColors(level), Is.EqualTo(expected));

        [TestCase(25, "15/17/19/24/28")]
        [TestCase(80, "59/64/75/79/83")]
        [TestCase(100, "78/83/94/99/103")]
        public void The_con_color_file_is_used_only_for_the_levels_it_lists(int level, string expected)
        {
            folder.Write("ConLevels.Ini", "[Con Levels]", "20=12/14/15", "80=59/64/75");
            Assert.That(ConColors(level), Is.EqualTo(expected));
        }

        [TestCase(25, "15/17/19/24/27")]
        [TestCase(80, "59/64/75/79/82")]
        public void The_yellow_range_in_the_file_is_used_for_every_level(int level, string expected)
        {
            folder.Write("ConLevels.Ini", "[Con Levels]", "0=2", "80=59/64/75");
            Assert.That(ConColors(level), Is.EqualTo(expected));
        }

        [TestCase(1, "Human")]
        [TestCase(127, "Invisible Man")]
        [TestCase(1006, "Gold Construct")] // after 1005, which the game does not have
        [TestCase(1007, "Hippopode")]
        [TestCase(1008, "1008: Unknown")]
        [TestCase(2250, "Interactive Object")]
        public void The_line_number_in_the_races_file_is_the_race_number(int race, string expected)
        {
            Settings.Instance.CfgDir = System.IO.Path.Combine(SourceFolder(), "..", "cfg");
            eq.InitLookups();
            Assert.That(eq.raceNumtoString(race), Is.EqualTo(expected));
        }

        #region Names and colors from the user

        private void UserFile(string name, params string[] lines)
        {
            eq.cfg.UserFolder = folder.File("user");
            Directory.CreateDirectory(eq.cfg.UserFolder);
            File.WriteAllLines(Path.Combine(eq.cfg.UserFolder, name), lines);
        }

        [Test]
        public void Race_and_class_names_of_the_user_are_used_first()
        {
            UserFile("Races.ini", "; my names", "[Races]", "2 = Northman", "2250=Thing", "3000=New Race", "x=Bad", "1=");
            UserFile("Classes.ini", "1=Fighter");
            eq.InitLookups();

            Assert.That(new[] { 1, 2, 3, 2250, 3000 }.Select(eq.raceNumtoString),
                Is.EqualTo(new[] { "Human", "Northman", "3: Unknown", "Thing", "New Race" }));
            Assert.That(new[] { 1, 2 }.Select(eq.classNumToString), Is.EqualTo(new[] { "Fighter", "Cleric" }));
        }

        [Test]
        public void Item_names_of_the_user_are_used_first_and_bad_lines_are_ignored()
        {
            UserFile("GroundItems.ini", "; IT10500_ACTORDEF=Comment", "x=y", "ITx_ACTORDEF=Bad", "IT10400_ACTORDEF=My Sword", "IT5_ACTORDEF=New Item");
            eq.InitLookups();
            Assert.That(new[] { 10400, 10500, 5 }.Select(eq.itemNumToString), Is.EqualTo(new[] { "My Sword", "Round Shield", "New Item" }));
        }

        [Test]
        public void Colors_of_the_user_are_added()
        {
            folder.Write("RGB.txt", "1 2 3\t\tfirst", "4 5 6\t\tsecond");
            UserFile("RGB.txt", "300 0 0\t\tbad", "7 8 9\t\tfirst");
            eq.InitLookups();
            Assert.That(eq.zoneMap.ColorChart.StringToColor("first").ToArgb(), Is.EqualTo(Color.FromArgb(7, 8, 9).ToArgb()));
            Assert.That(eq.zoneMap.ColorChart.StringToColor("second").ToArgb(), Is.EqualTo(Color.FromArgb(4, 5, 6).ToArgb()));
        }

        [TestCase(80, "50/64/75/79/82")]
        [TestCase(20, "12/14/15/19/22")]
        public void Con_levels_of_the_user_are_used_first(int level, string expected)
        {
            folder.Write("ConLevels.ini", "[Con Levels]", "0=2", "20=12/14/15", "80=59/64/75");
            UserFile("ConLevels.ini", "[Con Levels]", "80=50/64/75");
            Assert.That(ConColors(level), Is.EqualTo(expected));
        }

        [TestCase("Races.txt")]
        [TestCase("Classes.txt")]
        [TestCase("GroundItems.ini")]
        [TestCase("Zones.ini")]
        [TestCase("RGB.txt")]
        public void The_files_that_a_new_version_replaces_say_so(string name) =>
            Assert.That(File.ReadLines(Path.Combine(SourceFolder(), "..", "cfg", name)).First(), Does.Contain(@"%APPDATA%\MySEQ\cfg"));

        #endregion

        private static string SourceFolder([CallerFilePath] string file = null) => System.IO.Path.GetDirectoryName(file);
    }
}
