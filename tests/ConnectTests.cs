using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Connects the main form to servers on this computer, with its buttons and menus.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class ConnectTests
    {
        private const string First = "127.0.0.1", Second = "127.0.0.2";

        private TempFolder prefs, folder;
        private SettingsSnapshot settings;
        private Listeners listener;
        private frmMain main;
        private TcpClient connection;

        [SetUp]
        public void SetUp()
        {
            prefs = new TempFolder();
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings s = Settings.Instance;
            s.MapDir = s.CfgDir = s.FilterDir = s.LogDir = s.TimerDir = folder.Path;
            s.AutoConnect = s.saveSpawnTimers = false;
            s.WindowsLocation = new Point(30, 30);
            s.IPAddress1 = First;
            s.IPAddress2 = Second;
            s.IPAddress3 = s.IPAddress4 = s.IPAddress5 = "";
            s.CurrentIPAddress = 1;
            listener = Listen(20000 + PortOffset);
        }

        [TearDown]
        public void TearDown()
        {
            connection?.Close();
            if (main != null)
            {
                main.StopListening();
                Pump(() => false, 30);
                main.Dispose();
            }
            main = null;
            connection = null;
            listener.Stop();
            settings.Dispose();
            folder.Dispose();
            prefs.Dispose();
        }

        [TestCase("toolStripStartStop")]
        [TestCase("mnuConnect")]
        public void Go_connects_to_the_chosen_server_and_stop_disconnects(string button)
        {
            Settings.Instance.CurrentIPAddress = 2;
            Start();
            AssertShows(false, "");

            Click(button);
            Assert.That(ConnectedTo(), Is.EqualTo(Second));
            AssertShows(true, Second);

            Click(button);
            AssertShows(false, "");
            Assert.That(Pump(() => connection.Client.Poll(0, SelectMode.SelectRead)), Is.True, "the server sees it close");
        }

        [Test]
        public void Connect_on_startup_connects_without_a_click()
        {
            Settings.Instance.AutoConnect = true;

            Start();

            Assert.That(ConnectedTo(), Is.EqualTo(First));
            AssertShows(true, First);
        }

        [Test]
        public void Connect_on_startup_shows_no_message_when_the_server_is_off()
        {
            listener.Stop();
            Settings.Instance.AutoConnect = true;

            Start();

            AssertShows(false, "");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Choosing_a_server_connects_to_it(bool connected)
        {
            Start();
            if (connected)
            {
                Click("toolStripStartStop");
                Assert.That(ConnectedTo(), Is.EqualTo(First));
            }

            Click("mnuIPAddress2");

            Assert.That(ConnectedTo(), Is.EqualTo(Second));
            AssertShows(true, Second);
            Assert.That(Settings.Instance.CurrentIPAddress, Is.EqualTo(2));
            Assert.That(Ticks(), Is.EqualTo("01000"));
        }

        [Test]
        public void The_menu_lists_the_servers_that_have_an_address([Range(1, 5)] int current)
        {
            Settings s = Settings.Instance;
            s.IPAddress3 = "";
            s.IPAddress5 = "server.example";
            s.CurrentIPAddress = current;

            Start();

            Assert.That(Servers().Select(m => m.Text), Is.EqualTo(new[] { First, Second, "", "", "server.example" }));
            Assert.That(Servers().Select(m => m.Enabled), Is.EqualTo(new[] { true, true, false, false, true }));
            Assert.That(Ticks(), Is.EqualTo("00000".Remove(current - 1, 1).Insert(current - 1, "1")));
        }

        [Test]
        public void Nothing_happens_without_an_address()
        {
            Settings.Instance.CurrentIPAddress = 3;
            Start();

            Click("toolStripStartStop");

            AssertShows(false, "");
            Assert.That(listener.Pending(), Is.False);
        }

        [Test]
        public void The_first_address_entered_in_the_options_is_used()
        {
            Settings.Instance.IPAddress1 = Settings.Instance.IPAddress2 = "";
            Settings.Instance.CurrentIPAddress = 0;
            Start();
            using (var options = new frmOptions())
            {
                options.LoadSettings();
                options.txtIPAddress1.Text = First;
                options.SaveSettings();
            }
            ShowServers();

            Click("toolStripStartStop");

            AssertShows(true, First);
            Assert.That(ConnectedTo(), Is.EqualTo(First));
            Assert.That(Ticks(), Is.EqualTo("10000"));
        }

        [Test]
        public void Losing_the_connection_stops_and_it_can_connect_again()
        {
            Start();
            Click("toolStripStartStop");
            Assert.That(ConnectedTo(), Is.EqualTo(First));

            connection.Close();
            Assert.That(Pump(() => Text("toolStripStartStop") == "Go"), Is.True);
            AssertShows(false, "");

            Click("toolStripStartStop");
            Assert.That(ConnectedTo(), Is.EqualTo(First));
            AssertShows(true, First);
        }

        [Test]
        public void Ports_above_32767_work()
        {
            listener.Stop();
            listener = Listen(40000 + PortOffset);
            Start();

            Assert.That(Comm.ConnectToServer(First, Settings.Instance.Port, false), Is.True);
            Assert.That(ConnectedTo(), Is.EqualTo(First));
        }

        [Test]
        public void Connecting_after_a_failed_try_does_not_freeze_the_window()
        {
            Start();
            int port = Settings.Instance.Port;
            listener.Stop();
            Assert.That(Comm.ConnectToServer(First, port, false), Is.False);
            listener = new Listeners(port);

            var time = Stopwatch.StartNew();
            Assert.That(Comm.ConnectToServer(First, port, false), Is.True);

            Assert.That(time.ElapsedMilliseconds, Is.LessThan(1500));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void A_character_chosen_before_connecting_does_not_block_switching(bool halfSent)
        {
            Start();
            if (halfSent)
            {
                // The connection ends between the two messages that switch the character.
                Click("toolStripStartStop");
                Assert.That(ConnectedTo(), Is.EqualTo(First));
                typeof(EQCommunications).GetField("mbGetProcessInfo", Any).SetValue(Comm, false);
                Comm.SwitchCharacter(new ProcessInfo(77, "Toon"));
                Comm.Tick();
                Click("toolStripStartStop");
            }
            else
            {
                Comm.SwitchCharacter(new ProcessInfo(77, "Toon"));
            }

            Click("toolStripStartStop");
            Assert.That(ConnectedTo(), Is.EqualTo(First));
            Comm.Tick();

            var request = new byte[4];
            connection.ReceiveTimeout = 3000;
            Assert.That(connection.GetStream().Read(request, 0, 4), Is.EqualTo(4));
            Assert.That(BitConverter.ToInt32(request, 0) & (int)RequestType.GET_PROCESSINFO, Is.Not.Zero, "asks for the characters");
            Assert.That(Comm.CanSwitchChars(), Is.True);
        }

        #region Helpers

        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private object Get(string field) => typeof(frmMain).GetField(field, Any).GetValue(main);
        private void Click(string item) => ((ToolStripItem)Get(item)).PerformClick();
        private string Text(string item) => ((ToolStripItem)Get(item)).Text;
        private EQCommunications Comm => (EQCommunications)Get("comm");
        private ToolStripMenuItem[] Servers() =>
            Enumerable.Range(1, 5).Select(i => (ToolStripMenuItem)Get("mnuIPAddress" + i)).ToArray();
        private string Ticks() => string.Concat(Servers().Select(m => m.Checked ? "1" : "0"));

        /// <summary>What the main form does after the options window is closed.</summary>
        private void ShowServers() => ((ServerMenu)Get("serverMenu")).Update();

        private void Start()
        {
            main = new frmMain(prefs.Path);
            Assert.That(main.Handle, Is.Not.EqualTo(IntPtr.Zero)); // replies are only handled when the window exists
            ((System.Windows.Forms.Timer)Get("timPackets")).Interval = 60000; // the tests send the requests
        }

        /// <summary>Keeps test runs at the same time, such as Debug and Release, off each other's ports.</summary>
        private static int PortOffset => Process.GetCurrentProcess().Id % 1000 * 10;

        private static Listeners Listen(int port)
        {
            for (; ; port++)
            {
                try
                {
                    var servers = new Listeners(port);
                    Settings.Instance.Port = port;
                    return servers;
                }
                catch (SocketException) { }
            }
        }

        /// <summary>Two servers on the same port that only this computer can reach.</summary>
        private sealed class Listeners
        {
            private readonly TcpListener[] servers;

            public Listeners(int port)
            {
                servers = new[] { First, Second }.Select(a => new TcpListener(IPAddress.Parse(a), port) { ExclusiveAddressUse = true }).ToArray();
                try
                {
                    foreach (TcpListener server in servers)
                        server.Start();
                }
                catch (SocketException)
                {
                    Stop();
                    throw;
                }
            }

            public bool Pending() => servers.Any(s => s.Pending());
            public TcpClient AcceptTcpClient() => servers.First(s => s.Pending()).AcceptTcpClient();

            public void Stop()
            {
                foreach (TcpListener server in servers)
                    server.Stop();
            }
        }

        /// <summary>The address the client connected to, or null when it did not connect.</summary>
        private string ConnectedTo()
        {
            if (!Pump(listener.Pending))
                return null;
            connection?.Close();
            connection = listener.AcceptTcpClient();
            return ((IPEndPoint)connection.Client.LocalEndPoint).Address.ToString();
        }

        private void AssertShows(bool connected, string address)
        {
            Assert.That(Text("toolStripStartStop"), Is.EqualTo(connected ? "Stop" : "Go"));
            Assert.That(((ToolStripItem)Get("toolStripStartStop")).ToolTipText, Is.EqualTo(connected ? "Disconnect from Server" : "Connect to Server"));
            Assert.That(Text("mnuConnect"), Is.EqualTo(connected ? "&Disconnect" : "&Connect"));
            Assert.That(main.mapPane.cmdCommand.Text, Is.EqualTo(connected ? "Stop" : "GO"));
            Assert.That(Text("toolStripServerAddress"), Is.EqualTo(address));
            Assert.That(((System.Windows.Forms.Timer)Get("timPackets")).Enabled, Is.EqualTo(connected));
        }

        private static bool Pump(Func<bool> done, int milliseconds = 5000)
        {
            var time = Stopwatch.StartNew();
            while (!done() && time.ElapsedMilliseconds < milliseconds)
            {
                Application.DoEvents();
                Thread.Sleep(1);
            }
            return done();
        }

        #endregion
    }
}
