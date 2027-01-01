using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using myseq;
using NUnit.Framework;

namespace MySEQ.Tests
{
    /// <summary>Downloads maps from a web server on this computer, never from GitHub.</summary>
    [TestFixture]
    public class MapPackTests
    {
        private const string First = "1111111111111111111111111111111111111111", Second = "2222222222222222222222222222222222222222";

        private TempFolder folder;
        private MapServer server;
        private MapPack pack;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            server = new MapServer();
            pack = server.Pack();
            server.Offer(First, ("freporte.txt", "L 1"), ("freporte_3.txt", "P 1"), ("qeynos.txt", "L 2"));
        }

        [TearDown]
        public void TearDown()
        {
            server.Dispose();
            folder.Dispose();
        }

        private MapPackResult Install(IProgress<MapPackProgress> progress = null, CancellationToken cancel = default) =>
            pack.Install(folder.Path, progress, cancel).GetAwaiter().GetResult();

        private string Read(string name) => File.ReadAllText(Path.Combine(folder.Path, name));

        private string[] Files() => Directory.GetFileSystemEntries(folder.Path).Select(Path.GetFileName).OrderBy(n => n).ToArray();

        [Test]
        public void Maps_are_installed_in_an_empty_folder()
        {
            Assert.That(MapPack.HasZoneMaps(folder.Path), Is.False);
            MapPackResult result = Install();

            Assert.That((result.Installed, result.Kept.Count, result.Failed.Count), Is.EqualTo((3, 0, 0)));
            Assert.That(Files(), Is.EqualTo(new[] { "freporte.txt", "freporte_3.txt", MapPack.RecordFile, "qeynos.txt" }));
            Assert.That(Read("freporte.txt"), Is.EqualTo("L 1"));
            Assert.That(MapPack.InstalledVersion(folder.Path), Is.EqualTo(First));
            Assert.That(MapPack.HasZoneMaps(folder.Path), Is.True);
        }

        [Test]
        public void An_update_keeps_labels_and_own_maps()
        {
            folder.Write("qeynos.txt", "my own map");
            Assert.That(Install().Kept, Is.EqualTo(new[] { "qeynos.txt" }));
            File.AppendAllText(Path.Combine(folder.Path, "freporte_3.txt"), "\nP my label\n");

            server.Offer(Second, ("freporte.txt", "L new"), ("freporte_3.txt", "P new"), ("qeynos.txt", "L new"), ("nektulos.txt", "L 3"));
            MapPackResult result = Install();

            Assert.That(result.Installed, Is.EqualTo(2));
            Assert.That(result.Kept, Is.EqualTo(new[] { "freporte_3.txt", "qeynos.txt" }));
            Assert.That(Read("freporte.txt"), Is.EqualTo("L new"));
            Assert.That(Read("nektulos.txt"), Is.EqualTo("L 3"));
            Assert.That(Read("freporte_3.txt"), Does.Contain("my label"));
            Assert.That(Read("qeynos.txt"), Does.StartWith("my own map"));
            Assert.That(Install().Kept, Has.Count.EqualTo(2), "still kept the next time");
        }

        [Test]
        public void A_map_that_was_there_and_is_the_same_is_updated_later()
        {
            File.WriteAllText(Path.Combine(folder.Path, "FREPORTE.txt"), "L 1");
            Assert.That(Install().Kept, Is.Empty);
            server.Offer(Second, ("freporte.txt", "L new"));
            Assert.That(Install().Installed, Is.EqualTo(1));
            Assert.That(Read("freporte.txt"), Is.EqualTo("L new"));
        }

        [Test]
        public void Maps_that_are_no_longer_in_the_pack_are_left_alone()
        {
            Install();
            server.Offer(Second, ("freporte.txt", "L new"));
            Install();
            Assert.That(Read("qeynos.txt"), Is.EqualTo("L 2"));
        }

        [Test]
        public void A_file_in_use_is_reported_and_updated_the_next_time()
        {
            Install();
            server.Offer(Second, ("freporte.txt", "L new"), ("qeynos.txt", "L new"));
            using (new FileStream(Path.Combine(folder.Path, "qeynos.txt"), FileMode.Open, FileAccess.Read, FileShare.Read))
                Assert.That(Install().Failed, Is.EqualTo(new[] { "qeynos.txt" }));
            Assert.That(MapPack.InstalledVersion(folder.Path), Is.EqualTo(First), "not up to date yet");

            Assert.That(Install().Failed, Is.Empty);
            Assert.That(Read("qeynos.txt"), Is.EqualTo("L new"));
            Assert.That(MapPack.InstalledVersion(folder.Path), Is.EqualTo(Second));
        }

        [Test]
        public void An_interrupted_install_does_not_make_maps_look_changed()
        {
            Install();
            // As if it stopped after replacing one file, before the list was written
            string record = Path.Combine(folder.Path, MapPack.RecordFile);
            string hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes("L half")));
            File.WriteAllText(record, File.ReadAllText(record).Replace("\"Pending\":{}", "\"Pending\":{\"freporte.txt\":\"" + hash + "\"}"));
            File.WriteAllText(Path.Combine(folder.Path, "freporte.txt"), "L half");

            server.Offer(Second, ("freporte.txt", "L new"), ("qeynos.txt", "L new"));
            Assert.That(Install().Kept, Is.Empty);
            Assert.That(Read("freporte.txt"), Is.EqualTo("L new"));
        }

        [Test]
        public void A_damaged_list_of_files_keeps_every_map()
        {
            Install();
            folder.Write(MapPack.RecordFile, "this is not json");
            server.Offer(Second, ("freporte.txt", "L new"));
            Assert.That(Install().Kept, Is.EqualTo(new[] { "freporte.txt" }));
        }

        [TestCase("no connection")]
        [TestCase("no version")]
        [TestCase("not found")]
        [TestCase("cut off")]
        [TestCase("not a zip")]
        [TestCase("no maps")]
        [TestCase("stops")]
        public void A_failed_download_changes_nothing(string problem)
        {
            Install();
            File.WriteAllText(Path.Combine(folder.Path, "qeynos.txt"), "mine");
            string[] before = Files();
            server.Offer(Second, ("freporte.txt", new string('x', 5000) + Guid.NewGuid()), ("qeynos.txt", "L new"));
            switch (problem)
            {
                case "no connection": server.Dispose(); break;
                case "no version": server.Version = "../../evil"; break;
                case "not found": server.Zip = null; break;
                case "cut off": server.SendOnly = server.Zip.Length / 2; break;
                case "not a zip": server.Zip = Encoding.ASCII.GetBytes("<html>"); break;
                case "no maps": server.OfferPaths(Second, ("repo/Other/a.txt", "L 1")); break;
                case "stops": server.SendOnly = 20; server.Hang = true; pack.Patience = TimeSpan.FromMilliseconds(500); break;
            }

            Assert.That(() => Install(), Throws.InstanceOf<IOException>().Or.InstanceOf<HttpRequestException>().Or.InstanceOf<InvalidDataException>());
            Assert.That(Files(), Is.EqualTo(before));
            Assert.That(Read("freporte.txt"), Is.EqualTo("L 1"));
            Assert.That(Read("qeynos.txt"), Is.EqualTo("mine"));
            Assert.That(MapPack.InstalledVersion(folder.Path), Is.EqualTo(First));
        }

        private sealed class Reports : IProgress<MapPackProgress>
        {
            public Action<MapPackProgress> Action;
            public void Report(MapPackProgress value) => Action(value);
        }

        [Test]
        public void Cancelling_changes_nothing([Values("Looking", "Downloading", "Unpacking")] string when)
        {
            Install();
            string[] before = Files();
            // Enough files and data for progress reports in each step
            var random = new Random(1);
            server.Offer(Second, Enumerable.Range(0, 120).Select(i => ("zone" + i + ".txt", i == 0 ? "L new" : Convert.ToHexString(Enumerable.Range(0, 20000).Select(_ => (byte)random.Next(256)).ToArray()))).ToArray());
            server.Slowly = true;
            using (var cancel = new CancellationTokenSource())
            {
                var reports = new Reports { Action = p => { if (p.Step.StartsWith(when)) cancel.Cancel(); } };
                Assert.That(() => Install(reports, cancel.Token), Throws.InstanceOf<OperationCanceledException>());
                Assert.That(cancel.IsCancellationRequested, Is.True);
            }
            Assert.That(Files(), Is.EqualTo(before));
        }

        [Test]
        public void Only_maps_directly_in_the_folder_of_the_pack_are_unpacked()
        {
            server.OfferPaths(Second, ("repo/Good's Maps/ok.txt", "L 1"), ("repo/Good's Maps/../evil.txt", "x"), ("repo/Good's Maps/sub/evil.txt", "x"),
                ("repo/Good's Maps/..\\..\\evil.txt", "x"), ("repo/Good's Maps/C:evil.txt", "x"), ("repo/Good's Maps/evil.exe", "x"),
                ("repo/Good's Maps/con.txt", "x"), ("repo/Raids Maps/evil.txt", "x"), ("../evil.txt", "x"), ("repo/Good's Maps/evil.txt.exe", "x"));
            Assert.That(Install().Installed, Is.EqualTo(1));
            Assert.That(Files(), Is.EqualTo(new[] { MapPack.RecordFile, "ok.txt" }));
            Assert.That(Directory.GetFiles(Path.GetDirectoryName(folder.Path), "evil*"), Is.Empty);
        }

        [Test]
        public void Newer_maps_are_only_looked_for_after_a_download()
        {
            Assert.That(pack.FindNewer(folder.Path).Result, Is.Null);
            Assert.That(server.Requests, Is.Empty);

            Install();
            Assert.That(pack.FindNewer(folder.Path).Result, Is.Null);
            server.Version = Second;
            Assert.That(pack.FindNewer(folder.Path).Result, Is.EqualTo(Second));
            server.Dispose();
            Assert.That(pack.FindNewer(folder.Path).Result, Is.Null, "offline");
        }

        [Test]
        public void The_requests_say_nothing_about_the_user()
        {
            Install();
            Assert.That(server.Requests, Is.EqualTo(new[] { "GET /latest HTTP/1.1", "GET /" + First + ".zip HTTP/1.1" }));
            Assert.That(server.Headers, Is.All.Match("^(Host: 127.0.0.1:[0-9]+|User-Agent: MySEQ-Client)$"));
        }

        [Test]
        public void The_map_that_comes_with_the_client_is_not_a_zone()
        {
            folder.Write("default.txt", "L 1");
            Assert.That(MapPack.HasZoneMaps(folder.Path), Is.False);
            folder.Write("freporte.map", "x"); // no longer read
            Assert.That(MapPack.HasZoneMaps(folder.Path), Is.False);
            folder.Write("freporte.txt", "L 1");
            Assert.That(MapPack.HasZoneMaps(folder.Path), Is.True);
            Assert.That(MapPack.HasZoneMaps(Path.Combine(folder.Path, "gone")), Is.False);
        }
    }

    /// <summary>Answers as GitHub does, for tests.</summary>
    internal sealed class MapServer : IDisposable
    {
        private readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        private readonly Uri address;
        private readonly CancellationTokenSource stop = new CancellationTokenSource();

        public volatile string Version;
        public volatile byte[] Zip;
        public int SendOnly = int.MaxValue;
        public bool Hang, Slowly;
        public readonly List<string> Requests = new List<string>(), Headers = new List<string>();

        public MapServer()
        {
            listener.Start();
            address = new Uri("http://" + listener.LocalEndpoint + "/");
            Task.Run(() =>
            {
                try
                {
                    while (true)
                    {
                        TcpClient client = listener.AcceptTcpClient();
                        Task.Run(() => Answer(client));
                    }
                }
                catch (SocketException) { } // the test ended
            });
        }

        public MapPack Pack() => new MapPack(new Uri(address, "latest"), version => new Uri(address, version + ".zip"));

        public void Offer(string version, params (string name, string text)[] maps) =>
            OfferPaths(version, maps.Select(m => ("repo-" + version + "/Good's Maps/" + m.name, m.text)).ToArray());

        public void OfferPaths(string version, params (string path, string text)[] files)
        {
            using (var memory = new MemoryStream())
            {
                using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
                    foreach ((string path, string text) in files)
                        using (var writer = new StreamWriter(zip.CreateEntry(path).Open()))
                            writer.Write(text);
                Zip = memory.ToArray();
            }
            Version = version;
        }

        private void Answer(TcpClient client)
        {
            try
            {
                using (client)
                using (NetworkStream stream = client.GetStream())
                {
                    var reader = new StreamReader(stream);
                    string request = reader.ReadLine();
                    lock (Requests)
                    {
                        Requests.Add(request);
                        for (string line = reader.ReadLine(); !string.IsNullOrEmpty(line); line = reader.ReadLine())
                            Headers.Add(line);
                    }
                    bool zip = request.Contains(".zip");
                    byte[] body = zip ? Zip : Encoding.UTF8.GetBytes("[{\"sha\":\"" + Version + "\"}]");
                    stream.Write(Encoding.ASCII.GetBytes("HTTP/1.1 " + (body == null ? "404 Not Found" : "200 OK") +
                        "\r\nContent-Length: " + (body?.Length ?? 0) + "\r\nConnection: close\r\n\r\n"));
                    int length = Math.Min(body?.Length ?? 0, zip ? SendOnly : int.MaxValue);
                    int part = zip && Slowly ? 200000 : int.MaxValue;
                    for (int sent = 0; sent < length; sent += part)
                    {
                        stream.Write(body, sent, Math.Min(part, length - sent));
                        if (part == int.MaxValue)
                            break;
                        Thread.Sleep(20);
                    }
                    if (zip && Hang)
                        stop.Token.WaitHandle.WaitOne(10000);
                }
            }
            catch (IOException) { } // the client stopped
        }

        public void Dispose()
        {
            stop.Cancel();
            listener.Stop();
        }
    }
}
