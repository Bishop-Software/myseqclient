using System.IO;
using System.Linq;
using System.Threading;
using myseq;
using NUnit.Framework;

namespace MySEQ.Tests
{
    public class TalkerTests
    {
        [Test]
        public void Alerts_at_the_same_time_are_all_spoken()
        {
            Assume.That(Talker.speech.GetInstalledVoices().Any(v => v.Enabled), "This computer has no voices.");
            using (var sound = new MemoryStream())
            {
                Talker.speech.SetOutputToWaveStream(sound);
                try
                {
                    // Background threads, so that a hang fails the test and does not keep the test run open.
                    var threads = Enumerable.Range(0, 8)
                        .Select(i => new Thread(new Talker { speakText = "Mob " + i + ", is up." }.SpeakText) { IsBackground = true })
                        .ToList();
                    threads.ForEach(t => t.Start());
                    Assert.That(threads.All(t => t.Join(10000)), Is.True, "An alert was never finished.");
                    Assert.That(sound.Length, Is.GreaterThan(0));
                }
                finally
                {
                    Talker.speech.SetOutputToDefaultAudioDevice();
                }
            }
        }
    }
}
