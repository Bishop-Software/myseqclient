using System;
using System.Diagnostics;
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
            AppDomain app = AppDomain.CurrentDomain;
            if (!app.FriendlyName.EndsWith(".bin", StringComparison.Ordinal))
            {
                string copy = CreateCopy(app.BaseDirectory, app.FriendlyName);
                Process.Start(new ProcessStartInfo(copy) { UseShellExecute = false });
                Environment.Exit(0);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { Application.Run(new frmMain()); }
            catch (Exception e)
            {
                LogLib.WriteLine("Uncaught exception in Main(): ", e);
                MessageBox.Show("Uncaught exception in Main(): " + e.Message);
                Application.Exit();
            }
        }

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
