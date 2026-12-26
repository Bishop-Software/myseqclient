using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MySEQ.Tests
{
    /// <summary>Closes the message boxes that open while a test runs, and counts them.</summary>
    internal sealed class MessageBoxes : IDisposable
    {
        private const int WM_COMMAND = 0x111, WM_CLOSE = 0x10;

        private readonly Timer timer = new Timer { Interval = 30 };

        public int Count { get; private set; }

        /// <param name="answer">The button to press, or None to close the box.</param>
        public MessageBoxes(Form window, DialogResult answer = DialogResult.None)
        {
            SetActiveWindow(window.Handle); // a box fails to open when the active window was disposed by an earlier test
            timer.Tick += (sender, e) =>
            {
                for (IntPtr box = Next(IntPtr.Zero); box != IntPtr.Zero; box = Next(box))
                {
                    GetWindowThreadProcessId(box, out int process);
                    if (process != Process.GetCurrentProcess().Id)
                        continue; // of another test run on the same computer
                    Count++;
                    if (answer == DialogResult.None)
                        SendMessage(box, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    else
                        SendMessage(box, WM_COMMAND, (IntPtr)answer, IntPtr.Zero);
                    return;
                }
            };
            timer.Start();
        }

        public void Dispose() => timer.Dispose();

        private static IntPtr Next(IntPtr after) => FindWindowEx(IntPtr.Zero, after, "#32770", null);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);

        [DllImport("user32.dll")]
        private static extern int GetWindowThreadProcessId(IntPtr window, out int process);

        [DllImport("user32.dll")]
        private static extern IntPtr SetActiveWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
    }
}
