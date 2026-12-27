using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;
using static MySEQ.Tests.OptionsWindowTests;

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
        private System.Windows.Forms.Timer closeMessages;
        private int messages;
        private string messageText;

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
            closeMessages?.Dispose();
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

            Assert.That(Pump(() => Text("toolStripStartStop") == "Go"), Is.True);
            AssertShows(false, "");
            Assert.That(messages, Is.Zero);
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
            using (var options = new frmOptions(Settings.Instance))
            {
                options.LoadSettings();
                options.txtIPAddress1.Text = First;
                options.SaveSettings();
            }
            ShowServers();

            Click("toolStripStartStop");

            Assert.That(ConnectedTo(), Is.EqualTo(First));
            AssertShows(true, First);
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

            Click("toolStripStartStop");

            Assert.That(ConnectedTo(), Is.EqualTo(First));
            AssertShows(true, First);
        }

        #region Servers that do not answer

        // Windows takes about two seconds to give up on a port that nothing listens on.

        [Test]
        public void The_window_keeps_working_while_connecting()
        {
            listener.Stop();
            Start();

            var time = Stopwatch.StartNew();
            Click("toolStripStartStop");

            Assert.That(time.ElapsedMilliseconds, Is.LessThan(500));
            AssertConnecting();
            Assert.That(Pump(() => messages > 0), Is.True, "says that it failed");
            AssertShows(false, "");
        }

        [Test]
        public void Connect_on_startup_does_not_delay_the_window()
        {
            listener.Stop();
            Settings.Instance.AutoConnect = true;
            Start();

            AssertConnecting();
            Assert.That(Pump(() => Text("toolStripStartStop") == "Go"), Is.True);
            AssertShows(false, "");
            Assert.That(messages, Is.Zero);
        }

        [Test]
        public void Connecting_works_after_a_failed_try()
        {
            Start();
            listener.Stop();
            Click("toolStripStartStop");
            Assert.That(Pump(() => messages > 0), Is.True);
            listener = new Listeners(Settings.Instance.Port);

            var time = Stopwatch.StartNew();
            Click("toolStripStartStop");

            Assert.That(ConnectedTo(), Is.EqualTo(First));
            AssertShows(true, First);
            Assert.That(time.ElapsedMilliseconds, Is.LessThan(1500));
        }

        [Test]
        public void Stop_cancels_connecting()
        {
            listener.Stop();
            Start();
            Click("toolStripStartStop");

            Click("toolStripStartStop");

            AssertShows(false, "");
            Pump(() => false, 3000);
            AssertShows(false, "");
            Assert.That(messages, Is.Zero);
        }

        [Test]
        public void A_server_that_answers_after_stop_is_disconnected()
        {
            listener.Stop();
            Start();
            Click("toolStripStartStop");
            Click("toolStripStartStop");
            listener = new Listeners(Settings.Instance.Port);

            Assert.That(ConnectedTo(), Is.EqualTo(First));

            Assert.That(Pump(() => connection.Client.Poll(0, SelectMode.SelectRead)), Is.True, "the server sees it close");
            AssertShows(false, "");
        }

        [Test]
        public void Another_server_can_be_chosen_while_connecting()
        {
            listener.Stop();
            listener = new Listeners(Settings.Instance.Port, Second);
            Start();
            Click("toolStripStartStop");
            AssertConnecting();

            Click("mnuIPAddress2");

            Assert.That(ConnectedTo(), Is.EqualTo(Second));
            AssertShows(true, Second);
            Pump(() => false, 3000); // the first try fails now
            AssertShows(true, Second);
            Assert.That(messages, Is.Zero);
        }

        #endregion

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
                AnswerVersion(1);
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
            AnswerVersion(1);
            Comm.Tick();

            Assert.That(ReadRequest() & (int)RequestType.GET_PROCESSINFO, Is.Not.Zero, "asks for the characters");
            Assert.That(Comm.CanSwitchChars(), Is.True);
        }

        #region Protocol version

        [TestCase(1u, 9, TestName = "A_server_with_the_same_version_is_asked_for_the_game")]
        [TestCase(null, 0, TestName = "An_old_server_that_sends_no_records_is_asked_for_the_game")]
        [TestCase(0u, 6, TestName = "An_old_server_without_a_game_is_asked_for_the_game")]
        public void Works_with(uint? id, int type)
        {
            Start();
            Click("toolStripStartStop");
            Assert.That(ConnectedTo(), Is.EqualTo(First));

            Comm.Tick();
            Assert.That(ReadRequest(), Is.EqualTo((int)RequestType.PROTOCOL_VERSION));
            Assert.That(connection.Available, Is.Zero, "waits for the version first");

            Reply(id, type);
            Assert.That(Pump(() => !Comm.RequestPending), Is.True);
            Comm.Tick();

            Assert.That(ReadRequest() & (int)RequestType.MOBS, Is.Not.Zero);
            AssertShows(true, First);
            Assert.That(messages, Is.Zero);
        }

        [TestCase(2u, "Update the client: https://github.com/Bishop-Software/myseqclient/releases")]
        [TestCase(0u, "Update the server: https://github.com/Bishop-Software/myseqserver/releases")]
        public void Another_version_disconnects_and_says_what_to_update(uint version, string advice)
        {
            Start();
            Click("toolStripStartStop");
            Assert.That(ConnectedTo(), Is.EqualTo(First));

            Assert.That(ReadRequest(), Is.EqualTo((int)RequestType.PROTOCOL_VERSION));
            Reply(version, 9);

            Assert.That(Pump(() => messages > 0), Is.True);
            Assert.That(messageText, Does.Contain(advice));
            AssertShows(false, "");
            Assert.That(Pump(() => connection.Client.Poll(0, SelectMode.SelectRead)), Is.True, "the server sees it close");
            Assert.That(connection.Available, Is.Zero, "asked for nothing else");
            Assert.That(messages, Is.EqualTo(1));
        }

        private int ReadRequest()
        {
            var request = new byte[4];
            connection.ReceiveTimeout = 3000;
            connection.GetStream().ReadExactly(request, 0, 4);
            return BitConverter.ToInt32(request, 0);
        }

        /// <summary>Sends one record, or an empty reply without an ID.</summary>
        private void Reply(uint? id, int type)
        {
            var reply = new byte[id == null ? 4 : 104];
            if (id != null)
            {
                BitConverter.GetBytes(1).CopyTo(reply, 0);
                BitConverter.GetBytes(id.Value).CopyTo(reply, 4 + 50);
                BitConverter.GetBytes(type).CopyTo(reply, 4 + 96);
            }
            connection.GetStream().Write(reply, 0, reply.Length);
        }

        private void AnswerVersion(uint version)
        {
            Assert.That(ReadRequest(), Is.EqualTo((int)RequestType.PROTOCOL_VERSION));
            Reply(version, 9);
            Assert.That(Pump(() => !Comm.RequestPending), Is.True);
        }

        #endregion

        #region Helpers

        private const int WM_CLOSE = 0x10;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetDlgItemText(IntPtr window, int item, StringBuilder text, int size);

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

            SetActiveWindow(main.Handle); // a message fails to open when the active window was disposed by an earlier test
            messages = 0;
            closeMessages = new System.Windows.Forms.Timer { Interval = 50 };
            closeMessages.Tick += (sender, e) =>
            {
                IntPtr message = FindWindow(null, "Server Connection Error");
                if (message == IntPtr.Zero || !IsOurs(message))
                    return;
                messages++;
                var text = new StringBuilder(500);
                GetDlgItemText(message, 0xFFFF, text, text.Capacity);
                messageText = text.ToString();
                SendMessage(message, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            };
            closeMessages.Start();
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

            public Listeners(int port, params string[] addresses)
            {
                servers = (addresses.Length > 0 ? addresses : new[] { First, Second }).Select(a => new TcpListener(IPAddress.Parse(a), port) { ExclusiveAddressUse = true }).ToArray();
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
            Pump(() => TimerRuns, 1000); // the window hears about it a moment later
            return ((IPEndPoint)connection.Client.LocalEndPoint).Address.ToString();
        }

        private void AssertShows(bool connected, string address)
        {
            Assert.That(Text("toolStripStartStop"), Is.EqualTo(connected ? "Stop" : "Go"));
            Assert.That(((ToolStripItem)Get("toolStripStartStop")).ToolTipText, Is.EqualTo(connected ? "Disconnect from Server" : "Connect to Server"));
            Assert.That(Text("mnuConnect"), Is.EqualTo(connected ? "&Disconnect" : "&Connect"));
            Assert.That(main.mapPane.cmdCommand.Text, Is.EqualTo(connected ? "Stop" : "GO"));
            Assert.That(Text("toolStripServerAddress"), Is.EqualTo(address));
            Assert.That(TimerRuns, Is.EqualTo(connected));
        }

        private void AssertConnecting()
        {
            Assert.That(Text("toolStripStartStop"), Is.EqualTo("Stop"));
            Assert.That(Text("mnuConnect"), Is.EqualTo("&Disconnect"));
            Assert.That(main.mapPane.cmdCommand.Text, Is.EqualTo("Stop"));
            Assert.That(Text("toolStripServerAddress"), Is.EqualTo("Connecting..."));
            Assert.That(TimerRuns, Is.False);
        }

        private bool TimerRuns => ((System.Windows.Forms.Timer)Get("timPackets")).Enabled;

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
