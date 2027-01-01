using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Structures;

namespace myseq
{
    public static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            DeleteOldCopies(AppContext.BaseDirectory);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // Sharp on the main monitor and others with the same scaling. Windows resizes the windows on other monitors.
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.SetDefaultFont(DefaultFont);
            try
            {
                var main = new frmMain();
                if (ServerToConnect(args) is int server)
                    main.ConnectTo(server);
                // Only here, so that tests that start the form do not go online
                main.Shown += (sender, e) =>
                {
                    _ = main.LookForUpdate(UpdateCheck.LatestRelease);
                    _ = main.LookForNewMaps();
                    main.OfferMaps();
                };
                Application.Run(main);

                // The settings are saved and the server is free again, so the next one can start
                if (main.RestartArguments != null)
                    Start(main.RestartArguments);
            }
            catch (Exception e)
            {
                LogLib.WriteLine("Uncaught exception in Main(): ", e);
                MessageBox.Show("Uncaught exception in Main(): " + e.Message);
                Application.Exit();
            }
        }

        private const string ServerArgument = "--server=";

        /// <summary>Makes the client connect at the next start. The number is that of the server in the menu.</summary>
        public static string[] ConnectArguments(int server) => new[] { ServerArgument + server };

        public static int? ServerToConnect(string[] args)
        {
            foreach (string arg in args)
                if (arg.StartsWith(ServerArgument, StringComparison.Ordinal) &&
                    int.TryParse(arg.Substring(ServerArgument.Length), out int server) && server >= 1 && server <= 5)
                    return server;
            return null;
        }

        private static void Start(string[] args)
        {
            var start = new ProcessStartInfo(Environment.ProcessPath) { UseShellExecute = false };
            foreach (string arg in args)
                start.ArgumentList.Add(arg);
            Process.Start(start);
        }

        public static Font DefaultFont => new Font("Segoe UI", 9f);

        /// <summary>Up to version 3.2.0, the client ran as a randomly named .bin copy of itself. This deletes what is left of them.</summary>
        public static void DeleteOldCopies(string folder)
        {
            foreach (string copy in Directory.GetFiles(folder, "*.bin"))
            {
                if (!Regex.IsMatch(Path.GetFileName(copy), "^[a-zA-Z0-9]{4,15}[.]bin$"))
                    continue;
                // A copy that is still running can't be deleted, so leave it.
                try { File.Delete(copy); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
