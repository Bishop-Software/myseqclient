using System.IO;
using System.Linq;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    [TestFixture]
    public class AlertFilterTests
    {
        private TempFolder folder;
        private string originalFilterDir;
        private Filters filters;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            originalFilterDir = Settings.Instance.FilterDir;
            Settings.Instance.FilterDir = folder.Path;
            filters = new Filters(Settings.Instance);
        }

        [TearDown]
        public void TearDown()
        {
            Settings.Instance.FilterDir = originalFilterDir;
            folder.Dispose();
        }

        [Test]
        public void Reads_every_section_of_a_zone_file()
        {
            folder.Write("ecommons.xml",
                "<seqfilters>",
                "<section name=\"Hunt\">", "<oldfilter><regex>Name:a hunted mob</regex></oldfilter>", "</section>",
                "<section name=\"Caution\">", "<oldfilter><regex>Name:a griffon</regex></oldfilter>", "</section>",
                "<section name=\"Danger\">", "<oldfilter><regex>Name:a cyclops</regex></oldfilter>", "</section>",
                "<section name=\"Locate\">", "<oldfilter><regex>Name:a located mob</regex></oldfilter>", "</section>",
                "<section name=\"Alert\">", "<oldfilter><regex>Name:Kizdean Gix</regex></oldfilter>", "</section>",
                "<section name=\"Email\">", "<oldfilter><regex>Name:an emailed mob</regex></oldfilter>", "</section>",
                "<section name=\"Primary\">", "<oldfilter><regex>Name:10400</regex></oldfilter>", "</section>",
                "<section name=\"Offhand\">", "<oldfilter><regex>Name:10500</regex></oldfilter>", "</section>",
                "</seqfilters>");

            filters.ReadNewAlertFile("ECommons");

            Assert.That(filters.hunt, Is.EqualTo(new[] { "a hunted mob" }));
            Assert.That(filters.caution, Is.EqualTo(new[] { "a griffon" }));
            Assert.That(filters.danger, Is.EqualTo(new[] { "a cyclops" }));
            Assert.That(filters.alert, Is.EqualTo(new[] { "a located mob", "Kizdean Gix" }));
            Assert.That(filters.emailAlert, Is.EqualTo(new[] { "an emailed mob" }));
            Assert.That(filters.primaryItem, Is.EqualTo(new[] { "10400" }));
            Assert.That(filters.offhandItem, Is.EqualTo(new[] { "10500" }));
        }

        [Test]
        public void Global_file_fills_only_the_global_lists()
        {
            folder.Write("global.xml", "<section name=\"Danger\">", "<oldfilter><regex>Name:a dragon</regex></oldfilter>", "</section>");
            filters.ReadNewAlertFile("global");
            Assert.That(filters.globalDanger, Is.EqualTo(new[] { "a dragon" }));
            Assert.That(filters.danger, Is.Empty);
        }

        [Test]
        public void Names_with_unsupported_characters_are_ignored()
        {
            folder.Write("ecommons.xml", "<section name=\"Hunt\">", "Name:a.*mob", "Name:^a mob", "Name:[a] mob", "Name:a mob", "</section>");
            filters.ReadNewAlertFile("ecommons");
            Assert.That(filters.hunt, Is.EqualTo(new[] { "a mob" }));
        }

        [Test]
        public void The_same_name_is_added_once_whatever_its_case()
        {
            filters.AddToAlerts(filters.hunt, "A Mob");
            filters.AddToAlerts(filters.hunt, "a mob");
            Assert.That(filters.hunt, Is.EqualTo(new[] { "A Mob" }));
        }

        [TestCase("ecommons")]
        [TestCase("global")]
        public void What_is_written_reads_back(string zone)
        {
            bool global = zone == "global";
            (global ? filters.globalHunt : filters.hunt).Add("a hunted mob");
            (global ? filters.globalCaution : filters.caution).Add("a griffon");
            (global ? filters.globalDanger : filters.danger).Add("a cyclops");
            (global ? filters.globalAlert : filters.alert).Add("Kizdean Gix");
            if (!global)
            {
                filters.emailAlert.Add("an emailed mob");
                filters.primaryItem.Add("10400");
                filters.offhandItem.Add("10500");
            }
            filters.writeAlertFile(zone);

            var read = new Filters(Settings.Instance);
            read.ReadNewAlertFile(zone);

            Assert.That(All(read), Is.EqualTo(All(filters)));
        }

        private static string[] All(Filters f) => new[]
        {
            f.hunt, f.globalHunt, f.caution, f.globalCaution, f.danger, f.globalDanger,
            f.alert, f.globalAlert, f.emailAlert, f.primaryItem, f.offhandItem
        }.Select(list => string.Join("|", list.Cast<string>())).ToArray();

        [Test]
        public void Old_conf_files_are_read_and_replaced_on_save()
        {
            folder.Write("custom_ecommons.conf", "# comment", "[Hunt]", "Name:a hunted mob", "[Rare]", "Name:Kizdean Gix", "[Other]", "Name:ignored");
            folder.Write("filters_ecommons.conf", "[Danger]", "Name:a cyclops");

            filters.loadAlerts("ecommons");
            Assert.That(filters.hunt, Is.EqualTo(new[] { "a hunted mob" }));
            Assert.That(filters.alert, Is.EqualTo(new[] { "Kizdean Gix" }));
            Assert.That(filters.caution, Is.EqualTo(new[] { "a cyclops" }), "the old format had no separate danger list");

            filters.writeAlertFile("ecommons");
            Assert.That(Directory.GetFiles(folder.Path, "*.conf"), Is.Empty);
            Assert.That(File.Exists(folder.File("ecommons.xml")), Is.True);
        }

        [Test]
        public void Missing_files_are_created_empty()
        {
            filters.loadAlerts("ecommons");
            Assert.That(File.Exists(folder.File("ecommons.xml")), Is.True);
            Assert.That(File.Exists(folder.File("global.xml")), Is.True);
            Assert.That(All(filters), Is.All.Empty);
        }

        // --- matching, through ground items, which use the same matcher as spawns ---

        private GroundItem See(string name)
        {
            var eq = new EQData(Settings.Instance);
            eq.alerts.LoadSpawnInfo();
            var item = new SPAWNINFO();
            item.frombytes(new RecordBuilder(SPAWNINFO.PacketType.GroundItem).Name(name).Build(), 0);
            eq.ProcessGroundItems(item, filters, null);
            return eq.GetItemsReadonly().Cast<GroundItem>().Single();
        }

        [TestCase("chest", true)]
        [TestCase("CHEST", true)]
        [TestCase("barrel", false)]
        public void Hunt_matches_part_of_a_name_in_any_case(string filter, bool expected)
        {
            filters.hunt.Add(filter);
            Assert.That(See("IT63_wooden_chest").isHunt, Is.EqualTo(expected));
        }

        [TestCase("chest", false)]
        [TestCase("it63_wooden_chest", true)]
        public void Full_text_matching_needs_the_whole_name(string filter, bool expected)
        {
            bool original = Settings.Instance.MatchFullTextH;
            Settings.Instance.MatchFullTextH = true;
            try
            {
                filters.hunt.Add(filter);
                Assert.That(See("IT63_wooden_chest").isHunt, Is.EqualTo(expected));
            }
            finally { Settings.Instance.MatchFullTextH = original; }
        }

        [Test]
        public void Only_the_first_matching_level_applies()
        {
            filters.danger.Add("chest");
            filters.globalCaution.Add("chest");
            filters.alert.Add("chest");

            GroundItem item = See("IT63_wooden_chest");

            Assert.That(item.isCaution, Is.True);
            Assert.That(new[] { item.isHunt, item.isDanger, item.isAlert }, Is.All.False);
        }
    }
}
