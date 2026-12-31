using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Lists alert filters and removes them from their files.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class FilterWindowTests
    {
        private TempFolder folder;
        private SettingsSnapshot settings;
        private Filters filters;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings s = Settings.Instance;
            s.MapDir = s.CfgDir = s.FilterDir = s.LogDir = s.TimerDir = folder.Path;
            s.AutoConnect = s.saveSpawnTimers = false;
            s.WindowsLocation = new System.Drawing.Point(30, 30);
            filters = new Filters(s);
        }

        [TearDown]
        public void TearDown()
        {
            settings.Dispose();
            folder.Dispose();
        }

        private const string Zone =
            "<?xml version=\"1.0\"?>\r\n<!-- my notes -->\r\n<seqfilters>\n" +
            "    <section name=\"Hunt\">\r\n" +
            "        <oldfilter><regex>Name:a rat</regex></oldfilter>\r\n" +
            "\r\n" +
            "        <oldfilter><regex>Name:A RAT</regex></oldfilter>\r\n" +
            "        <oldfilter><regex>Name:a.*[bc]at</regex></oldfilter>\r\n" +
            "        <!-- <oldfilter><regex>Name:a rat</regex></oldfilter> -->\r\n" +
            "        <oldfilter><regex>Name:a rat king</regex></oldfilter>\r\n" +
            "    </section>\r\n" +
            "    <section name=\"Danger\">\r\n" +
            "        Name:a rat\r\n" +
            "    </section>\r\n" +
            "    <section name=\"Filtered\">\r\n" +
            "        <oldfilter><regex>Name:a rat</regex></oldfilter>\r\n" +
            "    </section>\r\n" +
            "</seqfilters>";

        [Test]
        public void Only_the_removed_filter_leaves_the_file([Values] bool byteOrderMark)
        {
            string file = folder.File("ecommons.xml");
            File.WriteAllText(file, Zone, new UTF8Encoding(byteOrderMark));

            filters.Remove(new[] { new AlertFilter("ECommons", FilterType.Hunt, "a rat") });

            string expected = Zone
                .Replace("\">\r\n        <oldfilter><regex>Name:a rat</regex></oldfilter>\r\n\r\n", "\">\r\n\r\n")
                .Replace("        <oldfilter><regex>Name:A RAT</regex></oldfilter>\r\n", "");
            byte[] mark = byteOrderMark ? Encoding.UTF8.GetPreamble() : new byte[0];
            Assert.That(File.ReadAllBytes(file), Is.EqualTo(mark.Concat(Encoding.UTF8.GetBytes(expected))));
            Assert.That(Directory.GetFiles(folder.Path), Has.Length.EqualTo(1), "no copy is left");
        }

        [Test]
        public void Text_that_is_not_utf8_is_kept()
        {
            string file = folder.File("ecommons.xml");
            byte[] bytes = Encoding.Latin1.GetBytes("<!-- caf\u00e9 -->\n<section name=\"Hunt\">\nName:a rat\n</section>\n");
            File.WriteAllBytes(file, bytes);

            filters.Remove(new[] { new AlertFilter("ecommons", FilterType.Hunt, "a rat") });

            Assert.That(File.ReadAllText(file, Encoding.Latin1), Is.EqualTo("<!-- caf\u00e9 -->\n<section name=\"Hunt\">\n</section>\n"));
        }

        [Test]
        public void Filters_are_removed_from_old_files_too()
        {
            folder.Write("custom_ecommons.conf", "# comment", "[Danger]", "Name:a cyclops", "Name:a griffon", "[Other]", "Name:a cyclops");
            folder.Write("filters_ecommons.conf", "[Caution]", "a cyclops");
            Assert.That(filters.Read("ecommons").Select(f => f.Type + " " + f.Name), Is.EqualTo(new[] { "Caution a cyclops", "Caution a griffon" }));

            filters.Remove(filters.Read("ecommons").Where(f => f.Name == "a cyclops"));

            Assert.That(File.ReadAllLines(folder.File("custom_ecommons.conf")),
                Is.EqualTo(new[] { "# comment", "[Danger]", "Name:a griffon", "[Other]", "Name:a cyclops" }));
            Assert.That(File.ReadAllLines(folder.File("filters_ecommons.conf")), Is.EqualTo(new[] { "[Caution]" }));
        }

        [Test]
        public void The_window_lists_the_filters_that_the_client_uses()
        {
            File.WriteAllText(folder.File("ecommons.xml"), Zone);
            folder.Write("global.xml", "<section name=\"Alert\">", "Name:Kizdean Gix", "</section>", "<section name=\"Email\">", "Name:not used", "</section>");

            using (var window = new FilterWindow(filters, "ECOMMONS", () => { }))
                Assert.That(Rows(window), Is.EqualTo(new[]
                {
                    "a rat|Hunt|ecommons", "a rat king|Hunt|ecommons", "a rat|Danger|ecommons", "Kizdean Gix|Rare|All zones",
                }));
        }

        [Test]
        public void Without_a_zone_only_global_filters_are_listed_and_no_file_is_made()
        {
            using (var main = new frmMain(folder.File("prefs")))
            using (FilterWindow window = main.CreateFilterWindow())
                Assert.That(Rows(window), Is.Empty);

            Assert.That(Directory.GetFiles(folder.Path, "*.xml"), Is.Empty);
        }

        [TestCase(DialogResult.Yes, true)]
        [TestCase(DialogResult.No, false)]
        public void Removed_filters_are_no_longer_used(DialogResult answer, bool removed)
        {
            File.WriteAllText(folder.File("ecommons.xml"), Zone);
            folder.Write("global.xml", "<section name=\"Alert\">", "Name:Kizdean Gix", "Name:a rat", "</section>");
            using (var main = new frmMain(folder.File("prefs")))
            {
                main.curZone = "ECOMMONS";
                main.reloadAlertFiles();
                using (FilterWindow window = main.CreateFilterWindow())
                using (var boxes = new MessageBoxes(window, answer))
                {
                    window.Show();
                    Assert.That(window.cmdRemove.Enabled, Is.False);
                    window.list.Items[0].Selected = window.list.Items[4].Selected = true;
                    Application.DoEvents();
                    Assert.That(window.cmdRemove.Enabled, Is.True);

                    window.cmdRemove.PerformClick();

                    Assert.That(boxes.Count, Is.EqualTo(1));
                    Assert.That(Rows(window), Has.Length.EqualTo(removed ? 3 : 5));
                }
                Assert.That(main.filters.hunt, Is.EqualTo(removed ? new[] { "a rat king" } : new[] { "a rat", "a rat king" }));
                Assert.That(main.filters.danger, Is.EqualTo(new[] { "a rat" }));
                Assert.That(main.filters.globalAlert, Is.EqualTo(removed ? new[] { "a rat" } : new[] { "Kizdean Gix", "a rat" }));
            }
        }

        private static string[] Rows(FilterWindow window) => window.list.Items.Cast<ListViewItem>()
            .Select(row => string.Join("|", row.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(s => s.Text))).ToArray();
    }
}
