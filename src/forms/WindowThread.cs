using System;
using System.Windows.Forms;

namespace myseq
{
    /// <summary>The thread of a window. Create this on that thread.</summary>
    public class WindowThread : IWindowThread
    {
        private readonly Control window;
        private readonly WindowsFormsSynchronizationContext context = new WindowsFormsSynchronizationContext();

        public WindowThread(Control window)
        {
            this.window = window;
        }

        public void Run(Action action)
        {
            if (!window.IsHandleCreated)
                return;

            try { window.Invoke(action); }
            // The window closed while this was waiting, so nothing needs the data any more.
            catch (Exception) when (window.Disposing || window.IsDisposed || !window.IsHandleCreated) { }
        }

        public void Post(Action action) => context.Post(state => action(), null);
    }
}
