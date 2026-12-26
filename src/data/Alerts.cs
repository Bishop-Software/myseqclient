using System;
using System.Collections;
using System.ComponentModel;
using System.Net.Mail;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using Discord.Webhook;
using SpeechLib;
using Structures;

namespace myseq
{
    /// <summary>Matches spawns and ground items against the alert filters, and sends the alerts (sound, speech, email, Discord).</summary>
    public class Alerts
    {
        private readonly Settings settings;

        public Alerts(Settings settings)
        {
            this.settings = settings;
        }

        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        public static extern bool PlaySound(string lpszName, IntPtr hModule, uint dwFlags);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        internal static extern bool Beep(uint freq, uint dur);

        // Copied from the settings to improve packet processing speed
        private bool PrefixStars = true;
        private bool AffixStars = true;
        public bool CorpseAlerts = true;
        private bool MatchFullTextH = false;
        private bool MatchFullTextC = false;
        private bool MatchFullTextD = false;
        private bool MatchFullTextA = false;
        private string HuntPrefix = "";
        private string CautionPrefix = "";
        private string DangerPrefix = "";
        private string AlertPrefix = "";

        private bool playAlerts = false;
        private string messagecontent = "";
        private static string sndFile;

        public void LoadSpawnInfo()
        {
            // Used to improve packet processing speed
            PrefixStars = settings.PrefixStars;
            AffixStars = settings.AffixStars;
            CorpseAlerts = settings.CorpseAlerts;
            MatchFullTextH = settings.MatchFullTextH;
            MatchFullTextC = settings.MatchFullTextC;
            MatchFullTextD = settings.MatchFullTextD;
            MatchFullTextA = settings.MatchFullTextA;
            HuntPrefix = settings.HuntPrefix;
            CautionPrefix = settings.CautionPrefix;
            DangerPrefix = settings.DangerPrefix;
            AlertPrefix = settings.AlertPrefix;
        }

        /// <summary>Checks a new spawn, marks it, and adds the prefixes to its list text. True if any filter matched.</summary>
        public bool CheckSpawn(SPAWNINFO si, Filters filters, string matchmobname, string fullmobname,
            string primaryName, string offhandName, ref string mobnameWithInfo)
        {
            bool alert = false;

            /* ************************************* *
            * ************* ALERTS **************** *
            * ************************************* */
            // [hunt]
            if (filters.hunt.Count > 0 && (!si.isCorpse || CorpseAlerts))
                if (FindMatches(filters.hunt, matchmobname, settings.NoneOnHunt,
                    settings.TalkOnHunt, "Hunt Mob",
                    settings.PlayOnHunt, settings.HuntAudioFile,
                    settings.BeepOnHunt, MatchFullTextH, FullName: fullmobname))
                {
                    alert = true;
                    si.isHunt = true;
                    if (PrefixStars)
                        mobnameWithInfo = HuntPrefix + " " + mobnameWithInfo;
                    if (AffixStars)
                        mobnameWithInfo += " " + HuntPrefix;
                }
            if (filters.globalHunt.Count > 0 && !alert && (!si.isCorpse || CorpseAlerts))
                if (FindMatches(filters.globalHunt, matchmobname, settings.NoneOnHunt,
                    settings.TalkOnHunt, "Hunt Mob",
                    settings.PlayOnHunt, settings.HuntAudioFile,
                    settings.BeepOnHunt, MatchFullTextH, FullName: fullmobname))
                {
                    alert = true;
                    si.isHunt = true;
                    if (PrefixStars)
                        mobnameWithInfo = HuntPrefix + " " + mobnameWithInfo;
                    if (AffixStars)
                        mobnameWithInfo += " " + HuntPrefix;
                }

            // [caution]
            if (filters.caution.Count > 0 && !alert && (!si.isCorpse || CorpseAlerts))
                if (FindMatches(filters.caution, matchmobname, settings.NoneOnCaution,
                    settings.TalkOnCaution, "Caution Mob",
                    settings.PlayOnCaution, settings.CautionAudioFile,
                    settings.BeepOnCaution, MatchFullTextC, FullName: fullmobname))
                {
                    alert = true;
                    si.isCaution = true;
                    if (PrefixStars)
                        mobnameWithInfo = CautionPrefix + " " + mobnameWithInfo;
                    if (AffixStars)
                        mobnameWithInfo += " " + CautionPrefix;
                }
            if (filters.globalCaution.Count > 0 && !alert && (!si.isCorpse || CorpseAlerts))
                if (FindMatches(filters.globalCaution, matchmobname, settings.NoneOnCaution,
                    settings.TalkOnCaution, "Caution Mob",
                    settings.PlayOnCaution, settings.CautionAudioFile,
                    settings.BeepOnCaution, MatchFullTextC, FullName: fullmobname))
                {
                    alert = true;
                    si.isCaution = true;
                    if (PrefixStars)
                        mobnameWithInfo = CautionPrefix + " " + mobnameWithInfo;
                    if (AffixStars)
                        mobnameWithInfo += " " + CautionPrefix;
                }
            // [danger]
            if (filters.danger.Count > 0 && !alert && (!si.isCorpse || CorpseAlerts))
                if (FindMatches(filters.danger, matchmobname, settings.NoneOnDanger,
                    settings.TalkOnDanger, "Danger Mob",
                    settings.PlayOnDanger, settings.DangerAudioFile,
                    settings.BeepOnDanger, MatchFullTextD, FullName: fullmobname))
                {
                    alert = true;
                    si.isDanger = true;
                    if (PrefixStars)
                        mobnameWithInfo = DangerPrefix + " " + mobnameWithInfo;
                    if (AffixStars)
                        mobnameWithInfo += " " + DangerPrefix;
                }
            if (filters.globalDanger.Count > 0 && !alert && (!si.isCorpse || CorpseAlerts))
                if (FindMatches(filters.globalDanger, matchmobname, settings.NoneOnDanger,
                    settings.TalkOnDanger, "Danger Mob",
                    settings.PlayOnDanger, settings.DangerAudioFile,
                    settings.BeepOnDanger, MatchFullTextD, FullName: fullmobname))
                {
                    alert = true;
                    si.isDanger = true;
                    if (PrefixStars)
                        mobnameWithInfo = DangerPrefix + " " + mobnameWithInfo;
                    if (AffixStars)
                        mobnameWithInfo += " " + DangerPrefix;
                }

            // [rare]
            if (filters.alert.Count > 0 && !alert && (!si.isCorpse || CorpseAlerts))
                if (FindMatches(filters.alert, matchmobname, settings.NoneOnAlert,
                    settings.TalkOnAlert, "Rare Mob",
                    settings.PlayOnAlert, settings.AlertAudioFile,
                    settings.BeepOnAlert, MatchFullTextA, DiscordOnMatch: settings.DiscordAlerts, FullName: fullmobname))
                {
                    alert = true;
                    si.isAlert = true;
                    if (PrefixStars)
                        mobnameWithInfo = AlertPrefix + " " + mobnameWithInfo;
                    if (AffixStars)
                        mobnameWithInfo += " " + AlertPrefix;
                }
            if (filters.globalAlert.Count > 0 && !alert && (!si.isCorpse || CorpseAlerts))
                if (FindMatches(filters.globalAlert, matchmobname, settings.NoneOnAlert,
                    settings.TalkOnAlert, "Rare Mob",
                    settings.PlayOnAlert, settings.AlertAudioFile,
                    settings.BeepOnAlert, MatchFullTextA, DiscordOnMatch: settings.DiscordAlerts, FullName: fullmobname))
                {
                    alert = true;
                    si.isAlert = true;
                    if (PrefixStars)
                        mobnameWithInfo = AlertPrefix + " " + mobnameWithInfo;
                    if (AffixStars)
                        mobnameWithInfo += " " + AlertPrefix;
                }
            // [Email]
            if (filters.emailAlert.Count > 0 && !si.isCorpse)
            {
                // email alerts will always match the full text,
                // never match corpses
                // will send a beep
                if (FindMatches(filters.emailAlert, matchmobname, false, false, "", false, "", !si.isAlert && !si.isCaution && !si.isDanger && !si.isHunt, true, settings.EmailAlerts, FullName: fullmobname))
                {
                    alert = true;
                    // Flag on map as an alert mob
                    si.isAlert = true;
                }
            }
            // [Primary]
            // Acts like a hunt mob.
            if (filters.primaryItem.Count > 0 && (!si.isCorpse || CorpseAlerts))
                if (FindMatches(filters.primaryItem, primaryName, settings.NoneOnHunt,
                    settings.TalkOnHunt, "Hunt Mob Primary",
                    settings.PlayOnHunt, settings.HuntAudioFile,
                    settings.BeepOnHunt, MatchFullTextH))
                {
                    alert = true;
                    si.isHunt = true;
                    if (PrefixStars)
                        mobnameWithInfo = HuntPrefix + " " + mobnameWithInfo;
                    if (AffixStars)
                        mobnameWithInfo += " " + HuntPrefix;
                }
            // [Offhand]
            // Acts like a hunt mob.
            if (filters.offhandItem.Count > 0 && (!si.isCorpse || CorpseAlerts))
                if (FindMatches(filters.offhandItem, offhandName, settings.NoneOnHunt,
                    settings.TalkOnHunt, "Hunt Mob",
                    settings.PlayOnHunt, settings.HuntAudioFile,
                    settings.BeepOnHunt, MatchFullTextH))
                {
                    alert = true;
                    si.isHunt = true;
                    if (PrefixStars)
                        mobnameWithInfo = HuntPrefix + " " + mobnameWithInfo;
                    if (AffixStars)
                        mobnameWithInfo += " " + HuntPrefix;
                }

            return alert;
        }

        /// <summary>Checks a new ground item and marks it.</summary>
        public void CheckGroundItem(GroundItem gi, Filters filters, string itemname)
        {
            bool alert = false;

            // [hunt]
            if (filters.hunt.Count > 0)
                if (FindMatches(filters.hunt, itemname, settings.NoneOnHunt,
                    settings.TalkOnHunt, "Ground Item",
                    settings.PlayOnHunt, settings.HuntAudioFile,
                    settings.BeepOnHunt, MatchFullTextH))
                {
                    alert = true;
                    gi.isHunt = true;
                }
            if (filters.globalHunt.Count > 0 && !alert)
                if (FindMatches(filters.globalHunt, itemname, settings.NoneOnHunt,
                    settings.TalkOnHunt, "Ground Item",
                    settings.PlayOnHunt, settings.HuntAudioFile,
                    settings.BeepOnHunt, MatchFullTextH))
                {
                    alert = true;
                    gi.isHunt = true;
                }

            // [caution]
            if (filters.caution.Count > 0 && !alert)
                if (FindMatches(filters.caution, itemname, settings.NoneOnCaution,
                    settings.TalkOnCaution, "Ground Item",
                    settings.PlayOnCaution, settings.CautionAudioFile,
                    settings.BeepOnCaution, MatchFullTextC))
                {
                    alert = true;
                    gi.isCaution = true;
                }
            if (filters.globalCaution.Count > 0 && !alert)
                if (FindMatches(filters.globalCaution, itemname, settings.NoneOnCaution,
                    settings.TalkOnCaution, "Ground Item",
                    settings.PlayOnCaution, settings.CautionAudioFile,
                    settings.BeepOnCaution, MatchFullTextC))
                {
                    alert = true;
                    gi.isCaution = true;
                }
            // [danger]
            if (filters.danger.Count > 0 && !alert)
                if (FindMatches(filters.danger, itemname, settings.NoneOnDanger,
                    settings.TalkOnDanger, "Ground Item",
                    settings.PlayOnDanger, settings.DangerAudioFile,
                    settings.BeepOnDanger, MatchFullTextD))
                {
                    alert = true;
                    gi.isDanger = true;
                }
            if (filters.globalDanger.Count > 0 && !alert)
                if (FindMatches(filters.globalDanger, itemname, settings.NoneOnDanger,
                    settings.TalkOnDanger, "Ground Item",
                    settings.PlayOnDanger, settings.DangerAudioFile,
                    settings.BeepOnDanger, MatchFullTextD))
                {
                    alert = true;
                    gi.isDanger = true;
                }

            // [rare]
            if (filters.alert.Count > 0 && !alert)
                if (FindMatches(filters.alert, itemname, settings.NoneOnAlert,
                    settings.TalkOnAlert, "Ground Item",
                    settings.PlayOnAlert, settings.AlertAudioFile,
                    settings.BeepOnAlert, MatchFullTextA))
                {
                    alert = true;
                    gi.isAlert = true;
                }
            if (filters.globalAlert.Count > 0 && !alert)
                if (FindMatches(filters.globalAlert, itemname, settings.NoneOnAlert,
                    settings.TalkOnAlert, "Ground Item",
                    settings.PlayOnAlert, settings.AlertAudioFile,
                    settings.BeepOnAlert, MatchFullTextA))
                {
                    alert = true;
                    gi.isAlert = true;
                }
        }

        private bool FindMatches(ArrayList exps, string mobname, bool NoneOnMatch,
             bool TalkOnMatch, string TalkDescr, bool PlayOnMatch, String AudioFile,
             bool BeepOnMatch, bool MatchFullText, bool EmailOnMatch = false, bool DiscordOnMatch = false, string FullName = null)
        {
            string t = mobname;
            bool alert = false;

            foreach (string str in exps)
            {
                bool matched = false;
                // if "match full text" is ON...
                if (MatchFullText)
                {
                    if (string.Compare(mobname, str, true) == 0 || string.Compare(FullName, str, true) == 0)
                        matched = true;
                }
                else if (isSubstring(mobname, str) || (FullName != null && isSubstring(FullName, str)))
                {
                    matched = true;
                }
                // if item has been matched...
                if (matched)
                {
                    if (!NoneOnMatch)
                    {
                        if (playAlerts)
                        {
                            if (TalkOnMatch)
                            {
                                Talker T = new Talker();
                                T.speakText = TalkDescr + ", " + FixMobNameToSpeak(t) + ", is up.";
                                ThreadStart threadDelegate = new ThreadStart(T.SpeakText);
                                Thread newThread = new Thread(threadDelegate);
                                newThread.Start();
                            }
                            else if (PlayOnMatch)
                            {
                                String tempstr = AudioFile.Replace("\\", "\\\\");
                                Play(tempstr);
                            }
                            else if (BeepOnMatch)
                            {
                                ThreadPool.QueueUserWorkItem(_ => Beep(300, 100)); // waits until the beep ends
                            }
                            if (DiscordOnMatch)
                            {
                                messagecontent = FixMobNameToSpeak(t) + " Spawned at " + DateTime.Now.ToShortTimeString() + " " + DateTime.Now.ToShortDateString();
                                DiscordMessage D = new DiscordMessage();
                                D.messageContent = messagecontent;
                                ThreadStart discordDelegate = new ThreadStart(D.Discord_Message);
                                Thread discordThread = new Thread(discordDelegate);
                                discordThread.Start();
                            }
                            if (EmailOnMatch)
                            {
                                // this is where we do an email alert
                                MailMessage mailMessage = new MailMessage();
                                mailMessage.From = new MailAddress(SMTPSettings.Instance.FromEmail);
                                // To Email Address could contain multiple addresses
                                string presplit = SMTPSettings.Instance.ToEmail.ToString();
                                string delim = ",;";
                                char[] delimarray = delim.ToCharArray();
                                string[] split = null;
                                split = presplit.Split(delimarray);
                                foreach (string s in split)
                                {
                                    if (s.Trim().Length > 0)
                                        mailMessage.To.Add(new MailAddress(s.Trim()));
                                }
                                // CC email addresses
                                split = null;
                                presplit = SMTPSettings.Instance.CCEmail.ToString();
                                split = presplit.Split(delimarray);
                                foreach (string s in split)
                                {
                                    if (s.Trim().Length > 0)
                                        mailMessage.CC.Add(new MailAddress(s.Trim()));
                                }
                                mailMessage.Subject = "MySEQ Spawn Alert";
                                mailMessage.Body = FixMobNameToSpeak(t) + " Spawned at " + DateTime.Now.ToShortTimeString() + " " + DateTime.Now.ToShortDateString();
                                //MessageBox.Show(mailMessage.Subject + "\r\n" + mailMessage.Body);
                                SmtpClient smtpClient = new SmtpClient(SMTPSettings.Instance.SmtpServer, SMTPSettings.Instance.SmtpPort);
                                smtpClient.DeliveryMethod = SmtpDeliveryMethod.Network;
                                if (SMTPSettings.Instance.UseNetworkCredentials)
                                {
                                    smtpClient.UseDefaultCredentials = true;
                                }
                                else
                                {
                                    smtpClient.UseDefaultCredentials = false;
                                    if (SMTPSettings.Instance.SmtpDomain.ToString() != string.Empty)
                                        smtpClient.Credentials = new System.Net.NetworkCredential(SMTPSettings.Instance.SmtpUsername, SMTPSettings.Instance.SmtpPassword.ToString(), SMTPSettings.Instance.SmtpDomain.ToString());
                                    else
                                        smtpClient.Credentials = new System.Net.NetworkCredential(SMTPSettings.Instance.SmtpUsername.ToString(), SMTPSettings.Instance.SmtpPassword.ToString());
                                }
                                // using SSL to authenticate?
                                if (SMTPSettings.Instance.UseSSL)
                                    smtpClient.EnableSsl = true;
                                else
                                    smtpClient.EnableSsl = false;
                                smtpClient.SendCompleted += new SendCompletedEventHandler(SmtpClient_OnCompleted);
                                object UserState = mailMessage;
                                // Send away ....
                                try
                                {
                                    smtpClient.SendAsync(mailMessage, UserState);
                                }
                                catch (Exception Ex)
                                {
                                    LogLib.WriteLine("Send Mail Error: " + Ex.Message, LogLevel.Error);
                                }
                            }
                        }
                    }
                    alert = true;
                    break;
                }
            }
            return alert;
        }

        private void SmtpClient_OnCompleted(object sender, AsyncCompletedEventArgs e)
        {
            //Get the Original MailMessage object
            MailMessage mail = (MailMessage)e.UserState;
            //write out the subject
            string subject = mail.Subject;
            if (e.Cancelled)
            {
                LogLib.WriteLine("SendAsync() Canceled [" + subject + "]", LogLevel.Error);
            }
            if (e.Error != null)
            {
                LogLib.WriteLine("SendAsync() Error [" + subject + "] " + e.Error.ToString(), LogLevel.Error);
            }
            else
            {
                LogLib.WriteLine("SendAsync() Completed [" + subject + "]", LogLevel.Info);
            }
        }

        public static bool isSubstring(string toSearch, string forSearch)
        {
            try
            {
                return Regex.IsMatch(toSearch, ".*" + forSearch + ".*", RegexOptions.IgnoreCase);
            }
            catch (ArgumentException)
            {
                // Not a valid pattern, so look for the text itself.
                return toSearch.IndexOf(forSearch, StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        private static string FixMobNameToSpeak(string name)
        {
            return Regex.Replace(name, "^*[^a-zA-Z ]", "");
        }

        public void EnablePlayAlerts()
        {
            playAlerts = true;
        }

        public void DisablePlayAlerts()
        {
            playAlerts = false;
        }

        public void PlayAlertSound()
        {
            switch (settings.AlertSound)
            {
                case "Asterisk":
                    System.Media.SystemSounds.Asterisk.Play();
                    break;
                case "Beep":
                    System.Media.SystemSounds.Beep.Play();
                    break;
                case "Exclamation":
                    System.Media.SystemSounds.Exclamation.Play();
                    break;
                case "Hand":
                    System.Media.SystemSounds.Hand.Play();
                    break;
                case "Question":
                    System.Media.SystemSounds.Question.Play();
                    break;
                default:
                    break;
            }
        }

        public static void Play(string fileName)
        {
            sndFile = fileName;
            System.Threading.ThreadStart entry =
                               new System.Threading.ThreadStart(PlaySnd);
            System.Threading.Thread thrd =
                                    new System.Threading.Thread(entry);
            thrd.Start();
        }

        private static void PlaySnd()
        {
            PlaySound(sndFile, IntPtr.Zero, 0);
        }
    }

    public class DiscordMessage
    {
        public string messageContent;
        public void Discord_Message()
        {
            // This runs on its own thread, where an uncaught exception would end the app.
            try
            {
                using (var client = new DiscordWebhookClient(DiscordSettings.Instance.DiscordWebhookUrl))
                {
                    client.SendMessageAsync(text: messageContent).GetAwaiter().GetResult();
                }
            }
            catch (Exception ex) { LogLib.WriteLine("Error sending Discord alert: ", ex); }
        }
    }

    public class Talker
    {
        public string speakText;
        public static SpVoice speech = new SpVoice();
        public void SpeakText()
        {
            speech.Speak(speakText, SpeechVoiceSpeakFlags.SVSFDefault);
        }
    }
}
