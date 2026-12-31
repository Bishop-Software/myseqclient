using System;

namespace myseq
{
    /// <summary>Moves work from other threads to the window's thread.</summary>
    public interface IWindowThread
    {
        /// <summary>Runs this and waits until it is done. Does nothing if the window is not there.</summary>
        void Run(Action action);

        /// <summary>Runs this later, without waiting. Also works before the window exists.</summary>
        void Post(Action action);
    }
}
