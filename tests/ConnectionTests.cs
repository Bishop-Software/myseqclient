using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Connects to a local server and checks that replies are handled on the window's thread.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class ConnectionTests
    {
        private EQData eq;
        private MapCon mapCon;
        private ListViewPanel groundItemList;
        private Control window;
        private EQCommunications comm;
        private TcpListener listener;
        private TcpClient server;

        [SetUp]
        public void SetUp()
        {
            eq = new EQData(Settings.Instance);
            mapCon = new MapCon();
            mapCon.UseSettings(Settings.Instance);
            window = new Control();
            window.CreateControl();
            Assert.That(window.Handle, Is.Not.EqualTo(IntPtr.Zero));

            // The real constructor loads the user's settings, so build the form without running it.
            var main = (frmMain)RuntimeHelpers.GetUninitializedObject(typeof(frmMain));
            GC.SuppressFinalize(main);
            Set(main, "settings", Settings.Instance);
            Set(main, "eq", eq);
            Set(main, "characterMenu", new CharacterMenu(null));
            Set(main, "mapCon", mapCon);
            Set(main, "GroundItemList", groundItemList = new ListViewPanel(2, Settings.Instance));
            Set(main, "filters", new Filters(Settings.Instance));
            comm = new EQCommunications(eq, main, new WindowThread(window));

            listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            // The client takes a signed 16-bit port, and Windows gives out higher ones.
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            for (int next = 20000; port > short.MaxValue; next++)
            {
                listener.Stop();
                listener = new TcpListener(IPAddress.Loopback, next);
                try { listener.Start(); port = next; }
                catch (SocketException) { }
            }
            string result = "waiting";
            comm.ConnectToServer("127.0.0.1", port, error => result = error);
            Assert.That(Pump(() => result != "waiting"), Is.True);
            Assert.That(result, Is.Null);
            server = listener.AcceptTcpClient();
        }

        [TearDown]
        public void TearDown()
        {
            comm.StopListening();
            server.Close();
            listener.Stop();
            Pump(() => false, 50);
            window.Dispose();
            groundItemList.Dispose();
            mapCon.Dispose();
        }

        private static void Set(frmMain main, string field, object value) =>
            typeof(frmMain).GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(main, value);

        private void SendGroundItems(int first, int count)
        {
            byte[] reply = RecordBuilder.Reply(Enumerable.Range(first, count)
                .Select(i => new RecordBuilder(SPAWNINFO.PacketType.GroundItem).Name("IT" + i + "_ACTORDEF").Position(i, 0, 0).Build()).ToArray());
            server.GetStream().Write(reply, 0, reply.Length);
        }

        /// <summary>Handles window messages, as the running app does, until something is true or time is up.</summary>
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

        private int Items => eq.GetItemsReadonly().Count;

        [Test]
        public void A_reply_waits_for_the_window()
        {
            SendGroundItems(1, 5);
            Thread.Sleep(300);
            Assert.That(Items, Is.Zero, "nothing may change while the window is busy, for example drawing");

            Assert.That(Pump(() => Items == 5), Is.True);
        }

        [Test]
        public void A_large_reply_arrives_whole_while_the_window_reads_the_list()
        {
            // Too big for one read, so the window reads the list between the parts.
            const int count = 3000;
            var sender = new Thread(() => SendGroundItems(1, count));
            sender.Start();

            int Read() => eq.GetItemsReadonly().Cast<GroundItem>().Count(i => { Thread.SpinWait(200); return true; });
            bool all = Pump(() => Read() == count, 20000);
            sender.Join();
            Assert.That(all, Is.True);
        }

        [Test]
        public void A_reply_from_a_closed_connection_is_ignored()
        {
            SendGroundItems(1, 5);
            Thread.Sleep(300);
            comm.StopListening();

            Pump(() => Items > 0, 300);
            Assert.That(Items, Is.Zero);
            Assert.That(comm.numPackets, Is.Zero);
        }

        [Test]
        public void Closing_the_window_while_data_waits_logs_no_error([Values] bool serverCloses)
        {
            using (var settings = new SettingsSnapshot())
            using (var logs = new TempFolder())
            {
                Settings.Instance.LogDir = logs.Path;
                LogLevel level = LogLib.maxLogLevel;
                LogLib.maxLogLevel = LogLevel.Error;
                if (serverCloses)
                    server.Close();
                else
                    SendGroundItems(1, 5);
                Thread.Sleep(300); // the socket now waits for the window
                window.Dispose();
                Thread.Sleep(300);

                string log = string.Concat(System.IO.Directory.GetFiles(logs.Path).Select(System.IO.File.ReadAllText));
                LogLib.maxLogLevel = level;
                Assert.That(log, Does.Not.Contain("Error with"));
                Assert.That(Items, Is.Zero);
            }
        }
    }
}
