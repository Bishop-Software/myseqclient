using Structures;

namespace myseq
{
    /// <summary>What <see cref="EQCommunications"/> tells the window. All calls are on the window's thread.</summary>
    public interface IServerEvents
    {
        /// <summary>The first part of a reply arrived.</summary>
        void ReplyStarted();

        void RecordReceived(SPAWNINFO record, bool updateHidden);

        /// <summary>All whole records of one socket read were received. A long reply takes several reads.</summary>
        void ReadFinished();

        /// <summary>The whole reply was received.</summary>
        void ReplyFinished();

        /// <summary>
        /// The server closed the connection, or cannot be used. The receiver must call
        /// <see cref="EQCommunications.StopListening"/>.
        /// </summary>
        /// <param name="message">What to tell the user, or null.</param>
        void ConnectionLost(string message);
    }
}
