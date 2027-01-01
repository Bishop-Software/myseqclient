using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>The download window and the menu items, with a web server on this computer.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class MapDownloadWindowTests
    {
        private const string First = "1111111111111111111111111111111111111111", Second = "2222222222222222222222222222222222222222";

        private TempFolder folder;
        private MapServer server;
        private bool autoInstall;
        private SynchronizationContext context;

        [SetUp]
        public void SetUp()
        {
            // As in the client, where the message loop keeps this. Application.DoEvents would remove it.
            autoInstall = WindowsFormsSynchronizationContext.AutoInstall;
            context = SynchronizationContext.Current;
            WindowsFormsSynchronizationContext.AutoInstall = false;
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());

            folder = new TempFolder();
            server = new MapServer();
            server.Offer(First, ("freporte.txt", "L 1"), ("qeynos.txt", "L 2"));
        }

        [TearDown]
        public void TearDown()
        {
            SynchronizationContext.SetSynchronizationContext(context);
            WindowsFormsSynchronizationContext.AutoInstall = autoInstall;
            server.Dispose();
            folder.Dispose();
        }

        private static void Wait(Func<bool> done)
        {
            DateTime end = DateTime.Now.AddSeconds(20);
            while (!done() && DateTime.Now < end)
            {
                Application.DoEvents();
                Thread.Sleep(5);
            }
            Assert.That(done(), Is.True, "took too long");
        }

        private MapDownloadWindow Open(string path = null)
        {
            var window = new MapDownloadWindow(server.Pack(), path ?? folder.Path) { StartPosition = FormStartPosition.Manual, Location = new Point(30, 30) };
            window.Show();
            return window;
        }

        [Test]
        public void Nothing_is_downloaded_until_the_button_is_pressed()
        {
            using (MapDownloadWindow window = Open())
            {
                Application.DoEvents();
                Assert.That(server.Requests, Is.Empty);
                folder.Write("qeynos.txt", "mine");

                window.download.PerformClick();
                Assert.That(window.download.Enabled, Is.False);
                Wait(() => window.download.Enabled);

                Assert.That(window.Installed, Is.True);
                Assert.That(window.status.Text, Is.EqualTo("Map files added or updated: 1"));
                Assert.That(window.details.Text, Does.Contain("kept").And.EndWith("qeynos.txt"));
            }
        }

        [Test]
        public void Cancel_and_closing_stop_the_download([Values] bool closing)
        {
            server.SendOnly = 20;
            server.Hang = true;
            using (MapDownloadWindow window = Open())
            {
                Task task = window.Download();
                Wait(() => server.Requests.Count == 2);
                if (closing)
                    window.Close();
                else
                    window.close.PerformClick();
                Assert.That(window.Visible, Is.True, "waits until the download stopped");
                Wait(() => task.IsCompleted);

                Assert.That(window.Visible, Is.EqualTo(!closing));
                Assert.That(window.Installed, Is.False);
                if (!closing)
                    Assert.That(window.status.Text, Does.StartWith("Cancelled"));
                Assert.That(Directory.GetFileSystemEntries(folder.Path), Is.Empty);
            }
        }

        [Test]
        public void A_problem_is_shown_and_the_download_can_be_tried_again()
        {
            byte[] zip = server.Zip;
            server.Zip = null;
            using (MapDownloadWindow window = Open())
            {
                Task task = window.Download();
                Wait(() => task.IsCompleted);
                Assert.That(window.status.Text, Is.EqualTo("The maps could not be downloaded."));
                Assert.That(window.details.Text, Does.Contain("404"));

                server.Zip = zip;
                task = window.Download();
                Wait(() => task.IsCompleted);
                Assert.That(window.Installed, Is.True);
            }
        }

        [Test]
        public void A_folder_that_cannot_be_written_to_asks_for_another()
        {
            // Without the right to add anything to it, as in Program Files
            string closed = Path.Combine(folder.Path, "closed");
            var info = Directory.CreateDirectory(closed);
            var rule = new System.Security.AccessControl.FileSystemAccessRule(System.Security.Principal.WindowsIdentity.GetCurrent().User,
                System.Security.AccessControl.FileSystemRights.CreateDirectories | System.Security.AccessControl.FileSystemRights.CreateFiles,
                System.Security.AccessControl.AccessControlType.Deny);
            var rights = info.GetAccessControl();
            rights.AddAccessRule(rule);
            info.SetAccessControl(rights);
            try
            {
                using (MapDownloadWindow window = Open(closed))
                {
                    Task task = window.Download();
                    Wait(() => task.IsCompleted);
                    Assert.That(window.status.Text, Does.Contain("Choose another"));
                    Assert.That(server.Requests, Is.Empty);

                    window.Folder = folder.Path;
                    task = window.Download();
                    Wait(() => task.IsCompleted);
                    Assert.That(window.Installed, Is.True);
                }
            }
            finally
            {
                rights.RemoveAccessRule(rule);
                info.SetAccessControl(rights);
            }
        }

        [Test]
        public void Newer_maps_are_shown_in_the_menu_and_used([Values] bool on)
        {
            using (var prefs = new TempFolder())
            using (new SettingsSnapshot())
            {
                Settings s = Settings.Instance;
                s.MapDir = s.CfgDir = s.FilterDir = s.LogDir = s.TimerDir = folder.Path;
                s.AutoConnect = s.saveSpawnTimers = false;
                s.WindowsLocation = new Point(30, 30);
                s.CheckForNewMaps = on;
                server.Pack().Install(folder.Path, null, CancellationToken.None).GetAwaiter().GetResult();
                server.Offer(Second, ("freporte.txt", "L 0,0,0,100,100,0,0,0,0"));

                using (var main = new frmMain(prefs.Path) { MapPack = server.Pack() })
                {
                    Task check = main.LookForNewMaps();
                    Wait(() => check.IsCompleted);
                    Assert.That(check.IsCompletedSuccessfully, Is.True);
                    Assert.That(main.MainMenuStrip.Items["mnuNewMaps"]?.Text, Is.EqualTo(on ? "New maps are available" : null));
                    Assert.That(server.Requests.Count, Is.EqualTo(on ? 3 : 2));

                    string other = Directory.CreateDirectory(Path.Combine(folder.Path, "other")).FullName;
                    main.UseNewMaps(other);
                    Assert.That(s.MapDir, Is.EqualTo(other));
                    Assert.That(main.MainMenuStrip.Items["mnuNewMaps"], Is.Null);
                }
            }
        }
    }
}
