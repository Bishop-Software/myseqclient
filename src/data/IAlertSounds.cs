namespace myseq
{
    /// <summary>Makes the sounds of the alerts. None of these wait until the sound is done.</summary>
    public interface IAlertSounds
    {
        void Beep();
        void Speak(string text);
        void PlayFile(string fileName);

        /// <param name="name">A sound of Windows, as saved in Settings.AlertSound. Other names make no sound.</param>
        void PlaySystemSound(string name);
    }
}
