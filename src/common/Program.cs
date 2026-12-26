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
        private static void Main()
        {
            // The client runs as a copy with a random name
            string program = Environment.ProcessPath;
            if (!IsCopy(program))
            {
                string copy = CreateCopy(AppContext.BaseDirectory, Path.GetFileName(program));
                Process.Start(new ProcessStartInfo(copy) { UseShellExecute = false });
                Environment.Exit(0);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // Sharp on the main monitor and others with the same scaling. Windows resizes the windows on other monitors.
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.SetDefaultFont(DefaultFont);
            try { Application.Run(new frmMain()); }
            catch (Exception e)
            {
                LogLib.WriteLine("Uncaught exception in Main(): ", e);
                MessageBox.Show("Uncaught exception in Main(): " + e.Message);
                Application.Exit();
            }
        }

        public static Font DefaultFont => new Font("Segoe UI", 9f);

        /// <summary>
        /// Whether this is the copy. AppDomain.FriendlyName does not tell: it is "MySEQ" whatever the file is called.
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
