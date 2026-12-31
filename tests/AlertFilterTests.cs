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
        public void What_is_added_reads_back(string zone)
        {
            var added = new[] { FilterType.Hunt, FilterType.Caution, FilterType.Danger, FilterType.Rare, FilterType.Email, FilterType.Primary, FilterType.Offhand }
                .Take(zone == "global" ? 4 : 7).Select(type => new AlertFilter(zone, type, "a " + type)).ToArray();
            foreach (AlertFilter filter in added)
                filters.Add(zone, filter.Type, filter.Name);

            Assert.That(filters.Read(zone), Is.EquivalentTo(added));
            string[] lines = File.ReadAllLines(folder.File(zone + ".xml"));
            Assert.That(lines.Count(l => l.Contains("</section>")), Is.EqualTo(lines.Count(l => l.Contains("<section"))));
        }

        private const string Edited =
            "<!-- my notes -->\n<seqfilters>\n\n" +
            "    <section name=\"Hunt\">\n" +
            "        <oldfilter><regex>Name:a.*[bc]at</regex></oldfilter>\n" +
            "        <oldfilter><regex>Name:a rat</regex></oldfilter>\n" +
            "    </section>\n" +
            "    <section name=\"Filtered\">\n        Name:a bat\n    </section>\n" +
            "    <section name=\"Email\">\n    <section name=\"Offhand\">\n    </section>\n" +
            "</seqfilters>";

        private const string NewLine = "        <oldfilter><regex>Name:a bat</regex></oldfilter>\n";

        [TestCase(FilterType.Hunt, "Name:a rat</regex></oldfilter>\n", NewLine)]
        [TestCase(FilterType.Email, "    <section name=\"Email\">\n", NewLine)]
        [TestCase(FilterType.Rare, "    <section name=\"Offhand\">\n    </section>\n", "    <section name=\"Alert\">\n" + NewLine + "    </section>\n")]
        public void Only_the_new_filter_is_added(FilterType type, string after, string added)
        {
            File.WriteAllText(folder.File("ecommons.xml"), Edited);

            filters.Add("ECOMMONS", type, "a bat");

            Assert.That(File.ReadAllText(folder.File("ecommons.xml")), Is.EqualTo(Edited.Replace(after, after + added)));
            Assert.That(filters.Read("ecommons"), Has.Member(new AlertFilter("ecommons", type, "a bat")));
        }

        [TestCase("A Rat")]
        [TestCase("a.*[bc]at")]
        [TestCase(" ")]
        public void Names_that_are_there_or_cannot_be_used_are_not_added(string name)
        {
            File.WriteAllText(folder.File("ecommons.xml"), Edited);
            filters.Add("ecommons", FilterType.Hunt, name);
            Assert.That(File.ReadAllText(folder.File("ecommons.xml")), Is.EqualTo(Edited));
        }

        [Test]
        public void A_section_at_the_end_without_a_line_end_gets_the_filter()
        {
            File.WriteAllText(folder.File("ecommons.xml"), "<section name=\"Hunt\">");
            filters.Add("ecommons", FilterType.Hunt, "a bat");
            Assert.That(filters.Read("ecommons"), Is.EqualTo(new[] { new AlertFilter("ecommons", FilterType.Hunt, "a bat") }));
        }

        private static string[] All(Filters f) => new[]
        {
            f.hunt, f.globalHunt, f.caution, f.globalCaution, f.danger, f.globalDanger,
            f.alert, f.globalAlert, f.emailAlert, f.primaryItem, f.offhandItem
        }.Select(list => string.Join("|", list.Cast<string>())).ToArray();

        [Test]
        public void Old_conf_files_are_read_and_kept()
        {
            folder.Write("custom_ecommons.conf", "# comment", "[Hunt]", "Name:a hunted mob", "[Rare]", "Name:Kizdean Gix", "[Other]", "Name:ignored");
            folder.Write("filters_ecommons.conf", "[Danger]", "Name:a cyclops");

            filters.loadAlerts("ecommons");
            Assert.That(filters.hunt, Is.EqualTo(new[] { "a hunted mob" }));
            Assert.That(filters.alert, Is.EqualTo(new[] { "Kizdean Gix" }));
            Assert.That(filters.caution, Is.EqualTo(new[] { "a cyclops" }), "the old format had no separate danger list");

            string old = File.ReadAllText(folder.File("custom_ecommons.conf"));
            filters.Add("ecommons", FilterType.Hunt, "a hunted mob");
            filters.Add("ecommons", FilterType.Hunt, "a rat");
            Assert.That(Directory.GetFiles(folder.Path, "*.conf"), Has.Length.EqualTo(2));
            Assert.That(File.ReadAllText(folder.File("custom_ecommons.conf")), Is.EqualTo(old));
            Assert.That(FilterFile.Xml(folder.Path, "ecommons").Read().Select(f => f.Name), Is.EqualTo(new[] { "a rat" }));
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
            eq.ProcessGroundItems(item, filters, new FakeRowList());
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
