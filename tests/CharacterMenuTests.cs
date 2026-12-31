using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Sends character records to the main form and uses the character menu they fill.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class CharacterMenuTests
    {
        private const int Slots = 12;

        private TempFolder folder;
        private SettingsSnapshot settings;
        private frmMain main;
        private EQData eq;
        private EQCommunications comm;
        private ToolStripMenuItem[] menu;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings.Instance.CfgDir = Settings.Instance.LogDir = folder.Path;

            // The real constructor loads the user's settings, so only run the parts that build the menu.
            main = (frmMain)RuntimeHelpers.GetUninitializedObject(typeof(frmMain));
            typeof(Form).GetConstructor(Type.EmptyTypes).Invoke(main, null);
            Set("settings", Settings.Instance);
            Set("eq", eq = new EQData(Settings.Instance));
            Set("comm", comm = new EQCommunications(eq, main, new WindowThread(main)));
            Call("InitializeComponent");
            Call("CreateCharacterMenu");

            menu = Enumerable.Range(1, Slots).Select(i => (ToolStripMenuItem)Field("mnuChar" + i).GetValue(main)).ToArray();
        }

        [TearDown]
        public void TearDown()
        {
            main.Dispose();
            settings.Dispose();
            folder.Dispose();
        }

        #region Helpers

        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static FieldInfo Field(string name) => typeof(frmMain).GetField(name, Any);
        private void Set(string field, object value) => Field(field)?.SetValue(main, value);
        private void Call(string method, params object[] args) => typeof(frmMain).GetMethod(method, Any)?.Invoke(main, args);

        private static string[] Names(int count) => Enumerable.Range(1, count).Select(i => "Toon" + i).ToArray();

        /// <summary>A reply that lists the running characters. Their process ids are 101, 102 and so on.</summary>
        private void Receive(params string[] names)
        {
            main.StartNewPackets();
            for (int i = 0; i < names.Length; i++)
                Record((uint)(101 + i), names[i]);
        }

        private void Record(uint processId, string name)
        {
            var si = new SPAWNINFO();
            si.frombytes(new RecordBuilder(SPAWNINFO.PacketType.GetProcessInfo).Name(name).Put(50, BitConverter.GetBytes(processId)).Build(), 0);
            main.ProcessPacket(si, false);
        }

        private string[] Shown() => menu.Where(i => i.Available).Select(i => i.Text).ToArray();
        private string[] Ticked() => menu.Where(i => i.Checked).Select(i => i.Text).ToArray();

        /// <summary>Marks the last list request as sent, as the next tick does.</summary>
        private void ListRequestSent() => ListRequested = false;

        private bool ListRequested
        {
            set { typeof(EQCommunications).GetField("mbGetProcessInfo", Any).SetValue(comm, value); }
        }

        #endregion

        [Test]
        public void Running_characters_are_listed([Range(1, Slots)] int count)
        {
            Receive(Names(count));
            Assert.That(Shown(), Is.EqualTo(Names(count)));
            Assert.That(menu.Skip(count).Select(i => i.Text), Is.EqualTo(Enumerable.Range(count + 1, Slots - count).Select(i => "Char " + i)));
        }

        [Test]
        public void Characters_past_the_last_slot_are_left_out()
        {
            Receive(Names(14));
            Assert.That(Shown(), Is.EqualTo(Names(12)));
        }

        [Test]
        public void A_new_list_replaces_the_old_one()
        {
            Receive(Names(12));
            Receive("Alpha", "Beta");
            Assert.That(Shown(), Is.EqualTo(new[] { "Alpha", "Beta" }));

            Receive("Alpha", "Beta", "Gamma");
            Assert.That(Shown(), Is.EqualTo(new[] { "Alpha", "Beta", "Gamma" }));
        }

        [Test]
        public void An_empty_record_keeps_the_list_and_cancels_the_switch()
        {
            Receive(Names(3));
            comm.newProcessID = 102;
            Record(0, "");
            Assert.That(Shown(), Is.EqualTo(Names(3)));
            Assert.That(comm.newProcessID, Is.Zero);
        }

        [Test]
        public void The_current_character_is_ticked([Range(1, Slots)] int slot)
        {
            eq.playerinfo.Name = "Toon" + slot;
            Receive(Names(12));
            Assert.That(Ticked(), Is.EqualTo(new[] { "Toon" + slot }));

            main.SetCharSelection("Toon1");
            Assert.That(Ticked(), Is.EqualTo(new[] { "Toon1" }));
            main.SetCharSelection("Someone");
            Assert.That(Ticked(), Is.Empty);
        }

        [Test]
        public void Choosing_a_character_switches_to_it([Range(1, Slots)] int slot)
        {
            Receive(Names(12));
            menu[slot - 1].PerformClick();
            Assert.That(comm.newProcessID, Is.EqualTo(100 + slot));
        }

        [Test]
        public void Opening_the_file_menu_hides_the_list_until_the_reply()
        {
            Receive(Names(12));
            Call("mnuFileMain_DropDownOpening", null, EventArgs.Empty);
            Assert.That(Shown(), Is.Empty);
            Assert.That(menu.Select(i => i.Text), Is.EqualTo(Enumerable.Range(1, Slots).Select(i => "Char " + i)));

            Receive(Names(2));
            Assert.That(Shown(), Is.EqualTo(Names(2)));
        }

        [Test]
        public void Refreshing_the_list_forgets_the_characters()
        {
            Receive(Names(12));
            Call("mnuCharRefresh_Click", null, EventArgs.Empty);
            Assert.That(Shown(), Is.Empty);
            menu[0].Checked = false;
            menu[0].Available = true;
            menu[0].PerformClick();
            Assert.That(comm.newProcessID, Is.Zero);
        }

        [Test]
        public void Choosing_the_current_character_does_nothing([Range(1, Slots)] int slot)
        {
            eq.playerinfo.Name = "Toon" + slot;
            Receive(Names(12));
            menu[slot - 1].PerformClick();
            Assert.That(comm.newProcessID, Is.Zero);
        }

        [Test]
        public void Choosing_a_character_during_a_switch_does_nothing([Range(1, Slots)] int slot)
        {
            Receive(Names(12));
            comm.newProcessID = 555;
            menu[slot - 1].PerformClick();
            Assert.That(comm.newProcessID, Is.EqualTo(555));

            // Asking for a switch now would leave the client waiting for a list it never requests.
            comm.newProcessID = 0;
            ListRequested = true;
            menu[slot - 1].PerformClick();
            Assert.That(comm.newProcessID, Is.Zero);

            ListRequestSent();
            menu[slot - 1].PerformClick();
            Assert.That(comm.newProcessID, Is.EqualTo(100 + slot));
        }
    }
}
