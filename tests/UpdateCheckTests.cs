using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Looks for a new version on a web server on this computer, never on GitHub.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class UpdateCheckTests
    {
        private static readonly Version Current = new Version(3, 1, 0, 0);

        [TestCase("v3.1.0", null)]
        [TestCase("v3.0.9", null)]
        [TestCase("v2.9.9", null)]
        [TestCase("v3.1.1", "3.1.1")]
        [TestCase("v3.10.0", "3.10.0")]
        [TestCase("v4.0.0", "4.0.0")]
        [TestCase("4.0.0", "4.0.0")]
        [TestCase("v4.0", null)]
        [TestCase("nightly", null)]
        [TestCase("", null)]
        public void Only_a_newer_version_is_reported(string tag, string expected) =>
            Assert.That(UpdateCheck.Newer(Release(tag), Current), Is.EqualTo(expected));

        [TestCase("200 OK", "this is not json")]
        [TestCase("200 OK", "[]")]
        [TestCase("200 OK", "{}")]
        [TestCase("200 OK", "{\"tag_name\":7}")]
        [TestCase("403 Forbidden", "{\"tag_name\":\"v99.0.0\"}")]
        public void An_unusable_answer_is_ignored(string status, string body)
        {
            using (var server = new Server(status, body))
                Assert.That(UpdateCheck.FindNewer(server.Address, Current).GetAwaiter().GetResult(), Is.Null);
        }

        [Test]
        public void No_connection_is_ignored()
        {
            Uri address;
            using (var server = new Server("200 OK", ""))
                address = server.Address;

            Assert.That(UpdateCheck.FindNewer(address, Current).GetAwaiter().GetResult(), Is.Null);
        }

        [Test]
        public void The_request_says_nothing_about_the_user()
        {
            using (var server = new Server("200 OK", Release("v99.0.0")))
            {
                Assert.That(UpdateCheck.FindNewer(server.Address, Current).GetAwaiter().GetResult(), Is.EqualTo("99.0.0"));
                Assert.That(server.Request.Trim().Split("\r\n"), Is.EquivalentTo(new[]
                {
                    "GET /latest HTTP/1.1", "Host: " + server.Address.Authority, "User-Agent: MySEQ-Client",
                }));
            }
        }

        [TestCase(true, "v99.0.0", "Version 99.0.0 is available")]
        [TestCase(true, "v1.0.0", null)]
        [TestCase(false, "v99.0.0", null)]
        public void The_menu_shows_a_newer_version_unless_turned_off(bool on, string tag, string expected)
        {
            using (var prefs = new TempFolder())
            using (var folder = new TempFolder())
            using (new SettingsSnapshot())
            using (var server = new Server("200 OK", Release(tag)))
            {
                Settings s = Settings.Instance;
                s.MapDir = s.CfgDir = s.FilterDir = s.LogDir = s.TimerDir = folder.Path;
                s.AutoConnect = s.saveSpawnTimers = false;
                s.WindowsLocation = new Point(30, 30);
                s.CheckForUpdates = on;

                using (var main = new frmMain(prefs.Path))
                {
                    Task check = main.LookForUpdate(server.Address);
                    DateTime end = DateTime.Now.AddSeconds(20);
                    while (!check.IsCompleted && DateTime.Now < end)
                    {
                        Application.DoEvents();
                        Thread.Sleep(5);
                    }

                    Assert.That(check.IsCompletedSuccessfully, Is.True);
                    Assert.That(main.MainMenuStrip.Items["mnuNewVersion"]?.Text, Is.EqualTo(expected));
                    Assert.That(server.Request != null, Is.EqualTo(on), "asked the server");
                }
            }
        }

        private static string Release(string tag) => "{\"name\":\"MySEQ\",\"tag_name\":\"" + tag + "\"}";

        /// <summary>Gives the same answer to one request.</summary>
        private sealed class Server : IDisposable
        {
            private readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);

            public readonly Uri Address;
            public volatile string Request;

            public Server(string status, string body)
            {
                listener.Start();
                Address = new Uri("http://" + listener.LocalEndpoint + "/latest");
                Task.Run(() =>
                {
                    try
                    {
                        using (TcpClient client = listener.AcceptTcpClient())
                        using (NetworkStream stream = client.GetStream())
                        {
                            var reader = new StreamReader(stream);
                            var request = new StringBuilder();
                            for (string line = reader.ReadLine(); !string.IsNullOrEmpty(line); line = reader.ReadLine())
                                request.Append(line).Append("\r\n");
                            Request = request.ToString();
                            stream.Write(Encoding.UTF8.GetBytes("HTTP/1.1 " + status + "\r\nContent-Length: " +
                                Encoding.UTF8.GetByteCount(body) + "\r\nConnection: close\r\n\r\n" + body));
                        }
                    }
                    catch (SocketException) { } // the test ended without a request
                });
            }

            public void Dispose() => listener.Stop();
        }
    }
}
