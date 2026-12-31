using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Discord.Webhook;
using Structures;

namespace myseq
{
    /// <summary>
    /// Sends messages to Discord on a thread of its own. Discord refuses more than about 30 a minute,
    /// so messages that come soon after another one wait, and are then sent together.
    /// </summary>
    public class DiscordQueue
    {
        /// <summary>The most lines in one message. Discord allows 2000 characters.</summary>
        public const int MostLines = 15;

        private readonly Action<string> send;
        private readonly TimeSpan pause;
        private readonly List<string> waiting = new List<string>();
        private bool sending;
        private long nextTime; // in Environment.TickCount64

        /// <param name="pause">The shortest time between two messages.</param>
        public DiscordQueue(Action<string> send, TimeSpan pause)
        {
            this.send = send;
            this.pause = pause;
        }

        public void Add(string line)
        {
            lock (waiting)
            {
                waiting.Add(line);
                if (sending)
                    return;
                sending = true;
            }
            // Not a background thread, so that the last messages are still sent when MySEQ closes
            new Thread(SendWaiting).Start();
        }

        private void SendWaiting()
        {
            while (true)
            {
                long wait = nextTime - Environment.TickCount64;
                if (wait > 0)
                    Thread.Sleep((int)wait);

                string message;
                lock (waiting)
                {
                    message = Combine(waiting);
                    waiting.Clear();
                }

                // An uncaught exception on this thread would end the app
                try { send(message); }
                catch (Exception ex) { LogError("Error sending Discord alert: ", ex); }
                nextTime = Environment.TickCount64 + (long)pause.TotalMilliseconds;

                lock (waiting)
                {
                    if (waiting.Count == 0)
                    {
                        sending = false;
                        return;
                    }
                }
            }
        }

        private static string Combine(List<string> lines)
        {
            string message = string.Join("\n", lines.Take(MostLines));
            return lines.Count > MostLines ? message + "\nand " + (lines.Count - MostLines) + " more" : message;
        }

        /// <summary>Logs an error without the webhook address, which anyone could use to post in the channel.</summary>
        public static void LogError(string message, Exception ex) =>
            LogLib.WriteLine(message + DiscordSettings.Instance.HideAddress(ex.Message) + "\n" + ex.StackTrace);

        public static void SendToWebhook(string message)
        {
            using (var client = new DiscordWebhookClient(DiscordSettings.Instance.DiscordWebhookUrl))
                client.SendMessageAsync(text: message).GetAwaiter().GetResult();
        }
    }
}
