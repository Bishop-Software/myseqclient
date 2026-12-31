using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Structures;

namespace myseq
{
    public static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            // The client runs as a copy with a random name
            string program = Environment.ProcessPath;
            if (!IsCopy(program))
            {
                StartCopy(program, args);
                Environment.Exit(0);
            }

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
                main.Shown += (sender, e) => _ = main.LookForUpdate(UpdateCheck.LatestRelease);
                Application.Run(main);

                // The settings are saved and the server is free again, so the next one can start
                if (main.RestartArguments != null)
                    StartCopy(program, main.RestartArguments);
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

        private static void StartCopy(string program, string[] args)
        {
            var start = new ProcessStartInfo(CreateCopy(AppContext.BaseDirectory, Path.GetFileName(program))) { UseShellExecute = false };
            foreach (string arg in args)
                start.ArgumentList.Add(arg);
            Process.Start(start);
        }

        public static Font DefaultFont => new Font("Segoe UI", 9f);

        /// <summary>
        /// Whether this is the copy. AppDomain.FriendlyName does not tell: it is "client" whatever the file is called.
        /// </summary>
        public static bool IsCopy(string program) => program.EndsWith(".bin", StringComparison.Ordinal);

        /// <summary>Copies the program to a randomly named .bin file in the same folder, and deletes older copies.</summary>
        public static string CreateCopy(string folder, string exeName)
        {
            foreach (string oldCopy in Directory.GetFiles(folder, "*.bin"))
            {
                // A copy that is still running can't be deleted, so leave it.
                try { File.Delete(oldCopy); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }

            const string letters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            Random random = new Random();
            StringBuilder name = new StringBuilder();
            for (int length = random.Next(4, 16); length > 0; length--)
                name.Append(letters[random.Next(letters.Length)]);

            string copy = Path.Combine(folder, name + ".bin");
            File.Copy(Path.Combine(folder, exeName), copy);
            return copy;
        }
    }
}
