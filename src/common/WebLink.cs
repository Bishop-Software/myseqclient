using System.Diagnostics;

namespace myseq
{
    public static class WebLink
    {
        /// <summary>Opens an address in the browser. .NET only asks Windows to do that when UseShellExecute is set.</summary>
        public static void Open(string url) => Process.Start(StartInfo(url));

        public static ProcessStartInfo StartInfo(string url) => new ProcessStartInfo(url) { UseShellExecute = true };
    }
}
