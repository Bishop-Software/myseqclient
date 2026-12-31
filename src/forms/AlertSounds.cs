using System;
using System.Media;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;
using System.Threading;

namespace myseq
{
    /// <summary>Makes the sounds of the alerts with Windows.</summary>
    public sealed class AlertSounds : IAlertSounds
    {
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        private static extern bool PlaySound(string lpszName, IntPtr hModule, uint dwFlags);

        [DllImport("kernel32.dll", EntryPoint = "Beep", ExactSpelling = true)]
        private static extern bool SystemBeep(uint freq, uint dur);

        // These all wait until the sound is done, so they run on another thread.
        public void Beep() => ThreadPool.QueueUserWorkItem(_ => SystemBeep(300, 100));

        public void Speak(string text) => new Thread(new Talker { speakText = text }.SpeakText).Start();

        public void PlayFile(string fileName) => new Thread(() => PlaySound(fileName, IntPtr.Zero, 0)).Start();

        public void PlaySystemSound(string name)
        {
            switch (name)
            {
                case "Asterisk":
                    SystemSounds.Asterisk.Play();
                    break;
                case "Beep":
                    SystemSounds.Beep.Play();
                    break;
                case "Exclamation":
                    SystemSounds.Exclamation.Play();
                    break;
                case "Hand":
                    SystemSounds.Hand.Play();
                    break;
                case "Question":
                    SystemSounds.Question.Play();
                    break;
            }
        }
    }

    public class Talker
    {
        public string speakText;

        public static SpeechSynthesizer speech = new SpeechSynthesizer();
        private static readonly object speaking = new object();

        /// <summary>Speaks the text and waits until it is done. Alerts take turns, because Speak can hang when threads call it at the same time.</summary>
        public void SpeakText()
        {
            lock (speaking)
            {
                speech.Speak(speakText);
            }
        }
    }
}
