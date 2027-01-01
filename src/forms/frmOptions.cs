using System;

using System.Media;

using System.Drawing;

using System.Drawing.Drawing2D;

using System.Text.RegularExpressions;

using System.Collections;

using System.ComponentModel;

using System.IO;

using System.Reflection;

using System.Threading.Tasks;

using System.Windows.Forms;

using Structures;


using System.Net;

using System.Net.Mail;

using Discord;

using Discord.Webhook;



namespace myseq

{

	/// <summary>

	/// Summary description for frmOptions.

	/// </summary>

    public class frmOptions : System.Windows.Forms.Form

    {

        private readonly ColorDialog colorOptionPicker = new ColorDialog();
        private readonly FolderBrowserDialog fldrBrowser = new FolderBrowserDialog();

        // General
        public readonly TextBox txtIPAddress1 = Box(130), txtIPAddress2 = Box(130), txtIPAddress3 = Box(130),
            txtIPAddress4 = Box(130), txtIPAddress5 = Box(130), txtPortNo = Box(60);
        public readonly NumericUpDown spnUpdateDelay = Number(10, 1000), spnOverrideLevel = Number(-1, 255), spnLogLevel = Number(0, 100);
        public readonly TextBox txtWindowName = Box(300), txtSearchString = Box(300);
        public readonly CheckBox chkShowZoneName = Check("Show the zone name"), chkShowCharName = Check("Show the character name"),
            chkSaveOnExit = Check("Save settings when MySEQ closes"),
            chkCheckForUpdates = Check("Look for a new version when MySEQ starts"),
            chkCheckForNewMaps = Check("Look for newer maps when MySEQ starts, if you downloaded them with MySEQ");

        // Map
        private readonly CheckBox chkMap = Check("Map"), chkText = Check("Zone labels"), chkGrid = Check("Grid lines"),
            chkPlayer = Check("Your character"), chkSpawns = Check("Spawns"), chkGround = Check("Ground items"),
            chkTimers = Check("Spawn timers"), chkTrails = Check("Spawn trails"), chkDirection = Check("Heading lines"),
            chkHighlight = Check("Highlight merchants"), chkLineToPoint = Check("Line to the selected point");
        public readonly CheckBox chkAddjust = Check("Readjust the map"), chkDrawFoV = Check("Field of view in the range circle"),
            chkShowTargetInfo = Check("Spawn information window"), chkSelectSpawnList = Check("Also select the spawn in the spawn list");
        public readonly NumericUpDown spnSpawnSize = Number(1, 12), pvpLevels = Number(-1, 100), FadedLines = Number(0, 100);

        // Alerts
        public readonly CheckBox chkPrefixAlerts = Check("Add the text before the name"), chkAffixAlerts = Check("Add the text after the name"),
            chkCorpsesAlerts = Check("Match corpses");
        public readonly TextBox txtHuntPrefix = Prefix(), txtCautionPrefix = Prefix(), txtDangerPrefix = Prefix(), txtAlertPrefix = Prefix();
        public readonly CheckBox chkHuntMatchFull = Check("Full name only"), chkCautionMatchFull = Check("Full name only"),
            chkDangerMatchFull = Check("Full name only"), chkAlertMatchFull = Check("Full name only");
        public readonly RadioButton optHuntNone = Option("None"), optHuntBeep = Option("Beep"), optHuntSpeak = Option("Speak"), optHuntPlay = Option("Play file:"),
            optCautionNone = Option("None"), optCautionBeep = Option("Beep"), optCautionSpeak = Option("Speak"), optCautionPlay = Option("Play file:"),
            optDangerNone = Option("None"), optDangerBeep = Option("Beep"), optDangerSpeak = Option("Speak"), optDangerPlay = Option("Play file:"),
            optAlertNone = Option("None"), optAlertBeep = Option("Beep"), optAlertSpeak = Option("Speak"), optAlertPlay = Option("Play file:");
        public readonly TextBox txtHuntAudioFile = Box(130), txtCautionAudioFile = Box(130), txtDangerAudioFile = Box(130), txtAlertAudioFile = Box(130);
        public readonly CheckBox chkHuntDiscord = Check("Discord"), chkCautionDiscord = Check("Discord"),
            chkDangerDiscord = Check("Discord"), chkAlertDiscord = Check("Discord");
        public readonly CheckBox chkColorRangeCircle = Check("Range circle");
        public readonly NumericUpDown spnRangeCircle = Number(0, 1000), numMinAlertLevel = Number(-1, 255);
        public readonly ComboBox cmbHatch = new ComboBox { Width = Dpi.ToScreen(160) }, cmbAlertSound = new ComboBox { Width = Dpi.ToScreen(160) };

        // Colors
        public readonly PictureBox picMapBackgroundColor = Swatch(), picGridColor = Swatch(), picGridLabelColor = Swatch(),
            picRangeCircleColor = Swatch(), picPlayerBorder = Swatch(), picListBackgroundColor = Swatch();

        // Folders
        public readonly TextBox txtMapDir = Box(400), txtCfgDir = Box(400), txtFilterDir = Box(400), txtLogDir = Box(400), txtTimerDir = Box(400);

        // Email and Discord
        private readonly TextBox textSMTPAddress = Box(240), textSMTPPort = Box(60), textBoxSMTPDomain = Box(240),
            textSMTPUsername = Box(240), textSMTPPassword = Box(240), textSMTPFromEmail = Box(300), textSMTPToEmail = Box(300),
            textSMTPCCEmail = Box(300), textDiscordWebhookUrl = Box(440);
        private readonly CheckBox checkBoxSMTPUseSecureAuthentication = Check("Use a secure connection (SSL)"),
            checkBoxSMTPUseNetworkCredentials = Check("Sign in with my Windows account"), checkBoxSavePassword = Check("Save the password"),
            checkBoxShowDiscordWebhookUrl = Check("Show the address");
        private readonly Button btnTestEmail = Command("Send Test Email"), btnTestMessage = Command("Send Test Message");

        private readonly TabControl tabOptions = new TabControl();
        private readonly Button cmdCommand = Command("&Save"), cmdCancel = Command("Cancel");

        private readonly Settings settings;

		public frmOptions(Settings settings)  {
            this.settings = settings;

			//

			// Required for Windows Form Designer support

			//
			CreateLayout();

            foreach (string styleName in Enum.GetNames(typeof(HatchStyle)))

            {

                cmbHatch.Items.Add(styleName);

            }

            textDiscordWebhookUrl.Text = DiscordSettings.Instance.DiscordWebhookUrl.ToString();

            textSMTPAddress.Text = SMTPSettings.Instance.SmtpServer.ToString();
            textSMTPPort.Text = SMTPSettings.Instance.SmtpPort.ToString();
            textBoxSMTPDomain.Text = SMTPSettings.Instance.SmtpDomain.ToString();
            textSMTPUsername.Text = SMTPSettings.Instance.SmtpUsername.ToString();

            if (SMTPSettings.Instance.SmtpPassword.ToString().Length > 0)
                textSMTPPassword.Text = "Password:::1";
            else
                textSMTPPassword.Text = "";
            textSMTPToEmail.Text = SMTPSettings.Instance.ToEmail;
            textSMTPFromEmail.Text = SMTPSettings.Instance.FromEmail;
            textSMTPCCEmail.Text = SMTPSettings.Instance.CCEmail;
            checkBoxSMTPUseNetworkCredentials.Checked = SMTPSettings.Instance.UseNetworkCredentials;
            checkBoxSMTPUseSecureAuthentication.Checked = SMTPSettings.Instance.UseSSL;
            checkBoxSavePassword.Checked = SMTPSettings.Instance.SavePassword;

            EnableSignIn();
            cmbHatch.SelectedText = settings.HatchIndex;

            cmbAlertSound.SelectedText = settings.AlertSound;

		}



        /// <summary>Puts back the settings that change while the window is open.</summary>
        private Action undoChanges;

        /// <summary>Shows the saved settings in the window.</summary>
        public void LoadSettings()
        {
            undoChanges = RememberSettings();

            if (settings.OptionsWindowsLocation.X != 0 && settings.OptionsWindowsLocation.Y != 0)
            {
                StartPosition = FormStartPosition.Manual;
                Location = settings.OptionsWindowsLocation;
            }
            txtIPAddress1.Text = settings.IPAddress1;
            txtIPAddress2.Text = settings.IPAddress2;
            txtIPAddress3.Text = settings.IPAddress3;
            txtIPAddress4.Text = settings.IPAddress4;
            txtIPAddress5.Text = settings.IPAddress5;
            txtPortNo.Text = settings.Port.ToString();
            spnOverrideLevel.Value = settings.LevelOverride;
            spnUpdateDelay.Value = settings.UpdateDelay;
            chkSaveOnExit.Checked = settings.SaveOnExit;
            chkCheckForUpdates.Checked = settings.CheckForUpdates;
            chkCheckForNewMaps.Checked = settings.CheckForNewMaps;
            chkPrefixAlerts.Checked = settings.PrefixStars;
            chkAffixAlerts.Checked = settings.AffixStars;       // affix
            chkCorpsesAlerts.Checked = settings.CorpseAlerts;
            txtHuntPrefix.Text = settings.HuntPrefix;
            chkHuntMatchFull.Checked = settings.MatchFullTextH;  //hunt
            optHuntNone.Checked = settings.NoneOnHunt;
            optHuntBeep.Checked =  settings.BeepOnHunt;
            optHuntSpeak.Checked = settings.TalkOnHunt;
            optHuntPlay.Checked = settings.PlayOnHunt;
            txtHuntAudioFile.Text = settings.HuntAudioFile;
            chkHuntDiscord.Checked = settings.DiscordOnHunt;
            txtCautionPrefix.Text = settings.CautionPrefix;
            chkCautionMatchFull.Checked = settings.MatchFullTextC;  //Caution
            optCautionNone.Checked = settings.NoneOnCaution;
            optCautionBeep.Checked = settings.BeepOnCaution;
            optCautionSpeak.Checked = settings.TalkOnCaution;
            optCautionPlay.Checked = settings.PlayOnCaution;
            txtCautionAudioFile.Text = settings.CautionAudioFile;
            chkCautionDiscord.Checked = settings.DiscordOnCaution;
            txtDangerPrefix.Text = settings.DangerPrefix;
            chkDangerMatchFull.Checked = settings.MatchFullTextD;  //danger
            optDangerNone.Checked = settings.NoneOnDanger;
            optDangerBeep.Checked = settings.BeepOnDanger;
            optDangerSpeak.Checked = settings.TalkOnDanger;
            optDangerPlay.Checked = settings.PlayOnDanger;
            txtDangerAudioFile.Text = settings.DangerAudioFile;
            chkDangerDiscord.Checked = settings.DiscordOnDanger;
            txtAlertPrefix.Text = settings.AlertPrefix;
            chkAlertMatchFull.Checked = settings.MatchFullTextA;  //Rare
            optAlertNone.Checked = settings.NoneOnAlert;
            optAlertBeep.Checked = settings.BeepOnAlert;
            optAlertSpeak.Checked = settings.TalkOnAlert;
            optAlertPlay.Checked = settings.PlayOnAlert;
            txtAlertAudioFile.Text = settings.AlertAudioFile;
            chkAlertDiscord.Checked = settings.DiscordOnAlert;
            spnRangeCircle.Value = settings.RangeCircle;
            numMinAlertLevel.Value = settings.MinAlertLevel;
            spnSpawnSize.Value = settings.SpawnDrawSize;
            FadedLines.Value = settings.FadedLines;
            pvpLevels.Value = settings.PVPLevels;
            txtWindowName.Text = settings.TitleBar.ToString();
            txtSearchString.Text = settings.SearchString.ToString();
            picMapBackgroundColor.BackColor = settings.BackColor;
            picListBackgroundColor.BackColor = settings.ListBackColor;
            picGridColor.BackColor = settings.GridColor;
            picGridLabelColor.BackColor = settings.GridLabelColor;
            picRangeCircleColor.BackColor = settings.RangeCircleColor;
            picPlayerBorder.BackColor = settings.PCBorderColor;
            chkColorRangeCircle.Checked = settings.ColorRangeCircle;
            cmbAlertSound.SelectedItem = settings.AlertSound;
            cmbHatch.SelectedItem = settings.HatchIndex;
            chkDrawFoV.Checked = settings.DrawFoV;
            chkShowZoneName.Checked = settings.ShowZoneName;
            chkShowCharName.Checked = settings.ShowCharName;
            chkShowTargetInfo.Checked = settings.ShowTargetInfo;
            txtMapDir.Text = settings.MapDir;
            txtFilterDir.Text = settings.FilterDir;
            txtCfgDir.Text = settings.CfgDir;
            txtLogDir.Text = settings.LogDir;
            txtTimerDir.Text = settings.TimerDir;
            spnLogLevel.Value = (int)settings.MaxLogLevel;
            chkSelectSpawnList.Checked = settings.AutoSelectSpawnList;
            SetFgDrawOptions(settings.DrawOptions);
        }

        /// <summary>Drops every change made in the window. Call this when it was cancelled.</summary>
        public void UndoChanges() => undoChanges?.Invoke();

        /// <summary>
        /// Some options are set as soon as they are changed, so that the map shows them straight away,
        /// and the test buttons use the email and Discord settings.
        /// </summary>
        private Action RememberSettings()
        {
            var listColor = settings.ListBackColor;
            var gridColor = settings.GridColor;
            var gridLabelColor = settings.GridLabelColor;
            var rangeCircleColor = settings.RangeCircleColor;
            string alertSound = settings.AlertSound;
            string hatch = settings.HatchIndex;
            int spawnSize = settings.SpawnDrawSize;
            int pvpLevels = settings.PVPLevels;
            string discordUrl = DiscordSettings.Instance.DiscordWebhookUrl;
            SMTPSettings email = SMTPSettings.Instance.Copy();

            return () =>
            {
                settings.ListBackColor = listColor;
                settings.GridColor = gridColor;
                settings.GridLabelColor = gridLabelColor;
                settings.RangeCircleColor = rangeCircleColor;
                settings.AlertSound = alertSound;
                settings.HatchIndex = hatch;
                settings.SpawnDrawSize = spawnSize;
                settings.PVPLevels = pvpLevels;
                DiscordSettings.Instance.DiscordWebhookUrl = discordUrl;
                SMTPSettings.Instance = email;
            };
        }

        /// <summary>Copies what the window shows to the settings.</summary>
        public void SaveSettings()
        {
            settings.IPAddress1 = txtIPAddress1.Text;
            settings.IPAddress2 = txtIPAddress2.Text;
            settings.IPAddress3 = txtIPAddress3.Text;
            settings.IPAddress4 = txtIPAddress4.Text;
            settings.IPAddress5 = txtIPAddress5.Text;
            // Keep the old port when the new one can't be used
            if (int.TryParse(txtPortNo.Text, out int port) && port > 0 && port <= 65535)
                settings.Port = port;
            settings.LevelOverride = (int)spnOverrideLevel.Value;
            settings.SaveOnExit = chkSaveOnExit.Checked;
            settings.CheckForUpdates = chkCheckForUpdates.Checked;
            settings.CheckForNewMaps = chkCheckForNewMaps.Checked;
            settings.UpdateDelay = (int)spnUpdateDelay.Value;
            settings.CorpseAlerts = chkCorpsesAlerts.Checked;
            settings.BackColor = picMapBackgroundColor.BackColor;
            settings.PCBorderColor = picPlayerBorder.BackColor;
            settings.PrefixStars = chkPrefixAlerts.Checked;
            settings.AffixStars = chkAffixAlerts.Checked;
            settings.HuntPrefix = txtHuntPrefix.Text;
            settings.MatchFullTextH = chkHuntMatchFull.Checked;  //hunt
            settings.NoneOnHunt = optHuntNone.Checked;
            settings.BeepOnHunt = optHuntBeep.Checked;
            settings.TalkOnHunt = optHuntSpeak.Checked;
            settings.PlayOnHunt = optHuntPlay.Checked;
            settings.HuntAudioFile = txtHuntAudioFile.Text;
            settings.DiscordOnHunt = chkHuntDiscord.Checked;
            settings.CautionPrefix = txtCautionPrefix.Text;
            settings.MatchFullTextC = chkCautionMatchFull.Checked;  //Caution
            settings.NoneOnCaution = optCautionNone.Checked;
            settings.BeepOnCaution = optCautionBeep.Checked;
            settings.TalkOnCaution = optCautionSpeak.Checked;
            settings.PlayOnCaution = optCautionPlay.Checked;
            settings.CautionAudioFile = txtCautionAudioFile.Text;
            settings.DiscordOnCaution = chkCautionDiscord.Checked;
            settings.DangerPrefix = txtDangerPrefix.Text;
            settings.MatchFullTextD = chkDangerMatchFull.Checked;  //Caution
            settings.NoneOnDanger = optDangerNone.Checked;
            settings.BeepOnDanger = optDangerBeep.Checked;
            settings.TalkOnDanger = optDangerSpeak.Checked;
            settings.PlayOnDanger = optDangerPlay.Checked;
            settings.DangerAudioFile = txtDangerAudioFile.Text;
            settings.DiscordOnDanger = chkDangerDiscord.Checked;
            settings.AlertPrefix = txtAlertPrefix.Text;
            settings.MatchFullTextA = chkAlertMatchFull.Checked;  //Rare
            settings.NoneOnAlert = optAlertNone.Checked;
            settings.BeepOnAlert = optAlertBeep.Checked;
            settings.TalkOnAlert = optAlertSpeak.Checked;
            settings.PlayOnAlert = optAlertPlay.Checked;
            settings.AlertAudioFile = txtAlertAudioFile.Text;
            settings.DiscordOnAlert = chkAlertDiscord.Checked;
            settings.RangeCircle = (int)spnRangeCircle.Value;
            settings.DrawOptions = GetDrawOptions();
            settings.ShowTargetInfo = chkShowTargetInfo.Checked;
            settings.ShowZoneName = chkShowZoneName.Checked;
            settings.ShowCharName = chkShowCharName.Checked;
            settings.DrawFoV = chkDrawFoV.Checked;
            settings.ColorRangeCircle = chkColorRangeCircle.Checked;
            // Nothing is selected when the text typed is not in the list
            if (cmbAlertSound.SelectedItem != null)
                settings.AlertSound = cmbAlertSound.SelectedItem.ToString();
            if (cmbHatch.SelectedItem != null)
                settings.HatchIndex = cmbHatch.SelectedItem.ToString();
            settings.SpawnDrawSize = (int)spnSpawnSize.Value;
            settings.FadedLines = (int)FadedLines.Value;
            settings.PVPLevels = (int)pvpLevels.Value;
            settings.MinAlertLevel = (int)numMinAlertLevel.Value;
            settings.TitleBar = txtWindowName.Text;
            settings.SearchString = txtSearchString.Text;
            settings.MapDir = txtMapDir.Text;
            settings.FilterDir = txtFilterDir.Text;
            settings.CfgDir = txtCfgDir.Text;
            settings.LogDir = txtLogDir.Text;
            settings.TimerDir = txtTimerDir.Text;
            settings.AutoSelectSpawnList = chkSelectSpawnList.Checked;
            settings.OptionsWindowsLocation = Location;
            settings.MaxLogLevel = (LogLevel)spnLogLevel.Value;
            if (settings.CurrentIPAddress == 0 && txtIPAddress1.Text.Length > 0)
                settings.CurrentIPAddress = 1;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                colorOptionPicker.Dispose();
                fldrBrowser.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Layout

        // Everything is placed in tables that size themselves, so it fits any font, scaling and text.

        private void CreateLayout()
        {
            SuspendLayout();
            NameControls();

            AddPage("General",
                Group("Servers", 2,
                    Caption("Server 1 (Ctrl+1)"), txtIPAddress1, Caption("Server 2 (Ctrl+2)"), txtIPAddress2,
                    Caption("Server 3 (Ctrl+3)"), txtIPAddress3, Caption("Server 4 (Ctrl+4)"), txtIPAddress4,
                    Caption("Server 5 (Ctrl+5)"), txtIPAddress5, Caption("Port"), txtPortNo,
                    Caption("Milliseconds between updates"), spnUpdateDelay),
                Group("Window title", 2,
                    Caption("Title"), txtWindowName,
                    Caption(""), Row(chkShowZoneName, chkShowCharName)),
                Group("Other", 2,
                    Caption("Your level for con colors (-1 is automatic)"), spnOverrideLevel,
                    Caption("Log level (0 is off, 1 is errors, 9 is everything)"), spnLogLevel,
                    Caption("Page for searches"), txtSearchString,
                    chkSaveOnExit, chkCheckForUpdates, chkCheckForNewMaps));

            AddPage("Map",
                Group("Show on the map", 3,
                    chkMap, chkSpawns, chkPlayer,
                    chkText, chkGround, chkDirection,
                    chkGrid, chkTimers, chkDrawFoV,
                    chkLineToPoint, chkTrails, chkShowTargetInfo,
                    chkHighlight),
                Group("Sizes and levels", 2,
                    Caption("Size of spawns"), spnSpawnSize,
                    Caption("Visibility of faded lines (%)"), FadedLines,
                    Caption("PVP level range"), pvpLevels),
                Group("Behavior", 1, chkAddjust, chkSelectSpawnList));

            AddPage("Alerts",
                Group("Spawns in your filters", 6,
                    Caption("Hunt"), txtHuntPrefix, chkHuntMatchFull, Row(optHuntNone, optHuntBeep, optHuntSpeak, optHuntPlay), txtHuntAudioFile, chkHuntDiscord,
                    Caption("Caution"), txtCautionPrefix, chkCautionMatchFull, Row(optCautionNone, optCautionBeep, optCautionSpeak, optCautionPlay), txtCautionAudioFile, chkCautionDiscord,
                    Caption("Danger"), txtDangerPrefix, chkDangerMatchFull, Row(optDangerNone, optDangerBeep, optDangerSpeak, optDangerPlay), txtDangerAudioFile, chkDangerDiscord,
                    Caption("Rare"), txtAlertPrefix, chkAlertMatchFull, Row(optAlertNone, optAlertBeep, optAlertSpeak, optAlertPlay), txtAlertAudioFile, chkAlertDiscord),
                Group("Text and names", 3, chkPrefixAlerts, chkAffixAlerts, chkCorpsesAlerts),
                Group("Spawns near you", 2,
                    chkColorRangeCircle, spnRangeCircle,
                    Caption("Pattern of the circle"), cmbHatch,
                    Caption("Sound"), cmbAlertSound,
                    Caption("Lowest level (-1 is all)"), numMinAlertLevel));

            AddPage("Colors",
                Group("Map", 2,
                    ColorButton("Background", picMapBackgroundColor, cmdMapBackgroundColor_Click), picMapBackgroundColor,
                    ColorButton("Grid lines", picGridColor, cmdGridColor_Click), picGridColor,
                    ColorButton("Grid labels", picGridLabelColor, cmdGridLabelColor_Click), picGridLabelColor,
                    ColorButton("Range circle", picRangeCircleColor, cmdRangeCircleColor_Click), picRangeCircleColor,
                    ColorButton("Player highlight", picPlayerBorder, butPlayerBorder_Click), picPlayerBorder),
                Group("Lists", 2,
                    ColorButton("Background", picListBackgroundColor, cmdListBackgroundColor_Click), picListBackgroundColor));

            AddPage("Folders",
                Group("Where MySEQ keeps its files", 3,
                    Caption("Maps"), txtMapDir, BrowseButton("Maps", cmdMapDirBrowse_Click),
                    Caption("Game data (cfg)"), txtCfgDir, BrowseButton("Game data", cmdCfgDirBrowse_Click),
                    Caption("Filters"), txtFilterDir, BrowseButton("Filters", cmdFilterDirBrowse_Click),
                    Caption("Logs"), txtLogDir, BrowseButton("Logs", cmdLogDir_Click),
                    Caption("Spawn timers"), txtTimerDir, BrowseButton("Spawn timers", cmdSpawnTimers_Click)));

            AddPage("Email",
                Group("Mail server", 2,
                    Caption("Server (SMTP)"), textSMTPAddress, Caption("Port"), textSMTPPort,
                    Caption(""), checkBoxSMTPUseSecureAuthentication),
                Group("Sign in", 2,
                    Caption(""), checkBoxSMTPUseNetworkCredentials,
                    Caption("User name"), textSMTPUsername, Caption("Password"), textSMTPPassword,
                    Caption(""), checkBoxSavePassword,
                    Caption("Domain (optional)"), textBoxSMTPDomain),
                Group("Message", 2,
                    Caption("From"), textSMTPFromEmail, Caption("To"), textSMTPToEmail, Caption("CC"), textSMTPCCEmail,
                    Caption(""), btnTestEmail));

            AddPage("Discord", Group("Webhook", 2, Caption("Address"), textDiscordWebhookUrl,
                Caption(""), checkBoxShowDiscordWebhookUrl, Caption(""), btnTestMessage,
                Caption(""), Caption("Choose which spawns to send on the Alerts tab. The Discord button on the toolbar turns them all on or off.")));

            textSMTPPassword.UseSystemPasswordChar = textDiscordWebhookUrl.UseSystemPasswordChar = true;
            checkBoxShowDiscordWebhookUrl.CheckedChanged += (s, e) =>
                textDiscordWebhookUrl.UseSystemPasswordChar = !checkBoxShowDiscordWebhookUrl.Checked;
            cmbAlertSound.Items.AddRange(new object[] { "Asterisk", "Beep", "Exclamation", "Hand", "Question" });

            spnSpawnSize.ValueChanged += spnSpawnSize_ValueChanged;
            pvpLevels.ValueChanged += pvpLevels_ValueChanged;
            cmbAlertSound.SelectionChangeCommitted += cmbAlertSound_SelectionChangeCommitted;
            cmbHatch.SelectionChangeCommitted += cmbHatch_SelectionChangeCommitted;
            checkBoxSMTPUseNetworkCredentials.Click += checkBoxSMTPUseNetworkCredentials_Click;
            checkBoxSMTPUseSecureAuthentication.Click += checkBoxSMTPUseSecureAuthentication_Click;
            checkBoxSavePassword.Click += checkBoxSavePassword_Click;
            btnTestEmail.Click += btnTestEmail_Click;
            btnTestMessage.Click += btnTestMessage_Click;
            cmdCommand.Click += cmdCommand_Click;

            cmdCommand.DialogResult = DialogResult.OK;
            cmdCancel.DialogResult = DialogResult.Cancel;
            AcceptButton = cmdCommand;
            CancelButton = cmdCancel;

            Text = "Options";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            TopMost = true;
            Icon = (Icon)new ComponentResourceManager(typeof(frmOptions)).GetObject("$this.Icon");

            ArrangeWindow();
            ResumeLayout(true);
        }

        /// <summary>Makes the window as large as its largest page needs.</summary>
        private void ArrangeWindow()
        {
            int margin = Dpi.ToScreen(8);
            Size page = Size.Empty;
            foreach (TabPage tab in tabOptions.TabPages)
            {
                Size needed = tab.Controls[0].GetPreferredSize(Size.Empty);
                page = new Size(Math.Max(page.Width, needed.Width), Math.Max(page.Height, needed.Height));
            }

            Controls.Add(tabOptions);
            Controls.Add(cmdCommand);
            Controls.Add(cmdCancel);
            tabOptions.Location = new Point(margin, margin);
            tabOptions.CreateControl();
            Size border = tabOptions.Size - tabOptions.DisplayRectangle.Size;
            tabOptions.Size = page + border + new Size(2 * margin, 2 * margin);

            Size buttons = cmdCancel.Size;
            ClientSize = new Size(tabOptions.Right + margin, tabOptions.Bottom + buttons.Height + 2 * margin);
            cmdCancel.Location = new Point(tabOptions.Right - buttons.Width, tabOptions.Bottom + margin);
            cmdCommand.Location = new Point(cmdCancel.Left - margin - cmdCommand.Width, cmdCancel.Top);
        }

        /// <summary>Gives each control the name of its field.</summary>
        private void NameControls()
        {
            foreach (FieldInfo field in GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                if (field.GetValue(this) is Control control)
                    control.Name = field.Name;
        }

        private void AddPage(string title, params Control[] groups)
        {
            TableLayoutPanel table = Table(1, groups);
            table.Dock = DockStyle.Top;
            table.Padding = new Padding(Dpi.ToScreen(6));
            foreach (Control group in groups)
                group.Dock = DockStyle.Fill; // all groups are as wide as the page

            var page = new TabPage(title) { UseVisualStyleBackColor = true };
            page.Controls.Add(table);
            tabOptions.TabPages.Add(page);
        }

        private static GroupBox Group(string title, int columns, params Control[] controls)
        {
            TableLayoutPanel table = Table(columns, controls);
            table.Dock = DockStyle.Fill;
            var group = new GroupBox { Text = title, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(Dpi.ToScreen(6)) };
            group.Controls.Add(table);
            return group;
        }

        private static TableLayoutPanel Table(int columns, Control[] controls)
        {
            var table = new TableLayoutPanel { ColumnCount = columns, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            for (int i = 0; i < columns; i++)
                table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            for (int i = 0; i < controls.Length; i++)
            {
                controls[i].Anchor = AnchorStyles.Left;
                table.Controls.Add(controls[i], i % columns, i / columns);
            }
            return table;
        }

        private static FlowLayoutPanel Row(params Control[] controls)
        {
            var row = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = Padding.Empty };
            row.Controls.AddRange(controls);
            return row;
        }

        private static Label Caption(string text) => new Label { Text = text, AutoSize = true };

        private static TextBox Box(int width) => new TextBox { Width = Dpi.ToScreen(width) };

        private static TextBox Prefix() => new TextBox { Width = Dpi.ToScreen(44), MaxLength = 5 };

        private static CheckBox Check(string text) => new CheckBox { Text = text, AutoSize = true };

        private static RadioButton Option(string text) => new RadioButton { Text = text, AutoSize = true };

        private static NumericUpDown Number(int lowest, int highest) =>
            new NumericUpDown { Minimum = lowest, Maximum = highest, Width = Dpi.ToScreen(64) };

        private static Button Command(string text) =>
            new Button { Text = text, AutoSize = true, MinimumSize = Dpi.ToScreen(new Size(88, 26)) };

        private static PictureBox Swatch() =>
            new PictureBox { Size = Dpi.ToScreen(new Size(120, 26)), BorderStyle = BorderStyle.FixedSingle };

        private static Button ColorButton(string text, PictureBox swatch, EventHandler choose)
        {
            Button button = Command(text);
            button.MinimumSize = Dpi.ToScreen(new Size(150, 26));
            button.Click += choose;
            swatch.Click += choose;
            return button;
        }

        private static Button BrowseButton(string folder, EventHandler browse)
        {
            var button = new Button { Text = "...", Size = Dpi.ToScreen(new Size(30, 25)), AccessibleName = "Choose the folder for " + folder };
            button.Click += browse;
            return button;
        }

        #endregion



		private void cmdCommand_Click(object sender, System.EventArgs e) {

            UpdateDiscordSettings();

            UpdateSMTPSettings();

			bool done = true;

			if (!Directory.Exists(this.txtMapDir.Text))

				if (DialogResult.Yes == MessageBox.Show("Map directory doesn't exist.  Create it?", "Directory Not Found", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1))

					Directory.CreateDirectory(this.txtMapDir.Text);

				else done = false;

			if (!Directory.Exists(this.txtFilterDir.Text))

				if (DialogResult.Yes == MessageBox.Show("Filter directory doesn't exist.  Create it?", "Directory Not Found", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1))

					Directory.CreateDirectory(this.txtFilterDir.Text);

				else done = false;

			if (!Directory.Exists(this.txtCfgDir.Text))

				if (DialogResult.Yes == MessageBox.Show("Config directory doesn't exist.  Create it?", "Directory Not Found", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1))

					Directory.CreateDirectory(this.txtCfgDir.Text);

				else done = false;

			if (!Directory.Exists(this.txtLogDir.Text))

				if (DialogResult.Yes == MessageBox.Show("Log directory doesn't exist.  Create it?", "Directory Not Found", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1))

					Directory.CreateDirectory(this.txtLogDir.Text);

				else done = false;

			if (!Directory.Exists(this.txtTimerDir.Text))

				if (DialogResult.Yes == MessageBox.Show("Spawn Timer directory doesn't exist.  Create it?", "Directory Not Found", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1))

					Directory.CreateDirectory(this.txtTimerDir.Text);

				else done = false;



			if (done)
				Hide();
			else
				DialogResult = DialogResult.None; // keep the window open
            

		}





		private void cmdMapBackgroundColor_Click(object sender, System.EventArgs e)

		{

			colorOptionPicker.Color = picMapBackgroundColor.BackColor;

			if(colorOptionPicker.ShowDialog() != DialogResult.Cancel) 

			{

				picMapBackgroundColor.BackColor = colorOptionPicker.Color;

			}

		}



		private void cmdListBackgroundColor_Click(object sender, System.EventArgs e)

		{

			colorOptionPicker.Color = picListBackgroundColor.BackColor;

			if(colorOptionPicker.ShowDialog() != DialogResult.Cancel)

			{

				settings.ListBackColor = colorOptionPicker.Color;

				picListBackgroundColor.BackColor = colorOptionPicker.Color;

			}

		}



		private void cmdGridColor_Click(object sender, System.EventArgs e)

		{

			colorOptionPicker.Color = picGridColor.BackColor;

			if(colorOptionPicker.ShowDialog() != DialogResult.Cancel) 

			{

				settings.GridColor = colorOptionPicker.Color;

				picGridColor.BackColor = colorOptionPicker.Color;

			}

		}





		private void cmdRangeCircleColor_Click(object sender, System.EventArgs e)

		{

			colorOptionPicker.Color = picRangeCircleColor.BackColor;

			if(colorOptionPicker.ShowDialog() != DialogResult.Cancel) 

			{

				settings.RangeCircleColor  = colorOptionPicker.Color;

				picRangeCircleColor.BackColor = colorOptionPicker.Color;

			}

		}



		private void cmdMapDirBrowse_Click(object sender, System.EventArgs e)

		{

			this.fldrBrowser.Description = "Map Directory";

            this.fldrBrowser.SelectedPath = settings.MapDir;

			fldrBrowser.ShowDialog();

			if (fldrBrowser.SelectedPath.Trim() != "")

				this.txtMapDir.Text = fldrBrowser.SelectedPath;

		}



		private void cmdCfgDirBrowse_Click(object sender, System.EventArgs e)

		{

			this.fldrBrowser.Description = "Config Directory";

            this.fldrBrowser.SelectedPath = settings.CfgDir;

			fldrBrowser.ShowDialog();

            if (fldrBrowser.SelectedPath.Trim() != "")

                this.txtCfgDir.Text = fldrBrowser.SelectedPath;

		}



		private void cmdFilterDirBrowse_Click(object sender, System.EventArgs e)

		{

            this.fldrBrowser.Description = "Filter Directory";

            this.fldrBrowser.SelectedPath = settings.FilterDir;

			fldrBrowser.ShowDialog();

            if (fldrBrowser.SelectedPath.Trim() != "")

                this.txtFilterDir.Text = fldrBrowser.SelectedPath;

		}



		private void cmdLogDir_Click(object sender, System.EventArgs e)

		{

            this.fldrBrowser.Description = "Log Directory";

            this.fldrBrowser.SelectedPath = settings.LogDir;

			fldrBrowser.ShowDialog();

            if (fldrBrowser.SelectedPath.Trim() != "")

                this.txtLogDir.Text = fldrBrowser.SelectedPath;

		}

        private void cmdSpawnTimers_Click(object sender, EventArgs e)

        {

            this.fldrBrowser.Description = "Timers Directory";

            this.fldrBrowser.SelectedPath = settings.TimerDir;

            fldrBrowser.ShowDialog();

            if (fldrBrowser.SelectedPath.Trim() != "")

                this.txtTimerDir.Text = fldrBrowser.SelectedPath;

        }

		public DrawOptions GetDrawOptions()

		{

			DrawOptions DrawOpts = DrawOptions.DrawNone;



			if (chkMap.Checked) DrawOpts=DrawOpts|DrawOptions.DrawMap;

			if (chkAddjust.Checked) DrawOpts=DrawOpts|DrawOptions.Readjust;

			if (chkPlayer.Checked) DrawOpts=DrawOpts|DrawOptions.Player;

			if (chkLineToPoint.Checked) DrawOpts=DrawOpts|DrawOptions.SpotLine;

			if (chkSpawns.Checked) DrawOpts=DrawOpts|DrawOptions.Spawns;

			if (chkTrails.Checked) DrawOpts=DrawOpts|DrawOptions.SpawnTrails;

			if (chkGround.Checked) DrawOpts=DrawOpts|DrawOptions.GroundItems;

			if (chkTimers.Checked) DrawOpts=DrawOpts|DrawOptions.SpawnTimers;

			if (chkDirection.Checked) DrawOpts=DrawOpts|DrawOptions.DirectionLines;

			if (chkHighlight.Checked) DrawOpts=DrawOpts|DrawOptions.SpawnRings;

			if (chkGrid.Checked) DrawOpts=DrawOpts|DrawOptions.GridLines;

			if (chkText.Checked) DrawOpts=DrawOpts|DrawOptions.ZoneText;



			return DrawOpts;

		}

		public void SetFgDrawOptions(DrawOptions DrawOpts)

		{

			chkMap.Checked = (DrawOpts & DrawOptions.DrawMap) != DrawOptions.DrawNone;

			chkAddjust.Checked = (DrawOpts & DrawOptions.Readjust) != DrawOptions.DrawNone;

			chkPlayer.Checked = (DrawOpts & DrawOptions.Player) != DrawOptions.DrawNone;

			chkLineToPoint.Checked = (DrawOpts & DrawOptions.SpotLine) != DrawOptions.DrawNone;

			chkSpawns.Checked = (DrawOpts & DrawOptions.Spawns) != DrawOptions.DrawNone;

			chkTrails.Checked = (DrawOpts & DrawOptions.SpawnTrails) != DrawOptions.DrawNone;

			chkGround.Checked = (DrawOpts & DrawOptions.GroundItems) != DrawOptions.DrawNone;

			chkTimers.Checked = (DrawOpts & DrawOptions.SpawnTimers) != DrawOptions.DrawNone;

			chkDirection.Checked = (DrawOpts & DrawOptions.DirectionLines) != DrawOptions.DrawNone;

			chkHighlight.Checked = (DrawOpts & DrawOptions.SpawnRings) != DrawOptions.DrawNone;

			chkGrid.Checked = (DrawOpts & DrawOptions.GridLines) != DrawOptions.DrawNone;

			chkText.Checked = (DrawOpts & DrawOptions.ZoneText) != DrawOptions.DrawNone;

		}

		private void butPlayerBorder_Click(object sender, System.EventArgs e)

		{

			colorOptionPicker.Color = picPlayerBorder.BackColor;

			if(colorOptionPicker.ShowDialog() != DialogResult.Cancel) 

			{

    			picPlayerBorder.BackColor = colorOptionPicker.Color;

			}

		}



        private void cmbAlertSound_SelectionChangeCommitted(object sender, EventArgs e)

        {

            settings.AlertSound = cmbAlertSound.SelectedItem.ToString();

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



        private void cmbHatch_SelectionChangeCommitted(object sender, EventArgs e)

        {

            settings.HatchIndex = cmbHatch.SelectedItem.ToString();

        }



        private void cmdGridLabelColor_Click(object sender, EventArgs e)

        {

            colorOptionPicker.Color = picGridLabelColor.BackColor;

            if (colorOptionPicker.ShowDialog() != DialogResult.Cancel)

            {

                settings.GridLabelColor = colorOptionPicker.Color;

                picGridLabelColor.BackColor = colorOptionPicker.Color;

            }

        }

        private void spnSpawnSize_ValueChanged(object sender, EventArgs e)

        {

            settings.SpawnDrawSize = (int)this.spnSpawnSize.Value;

        }

        private void pvpLevels_ValueChanged(object sender, EventArgs e)

        {

            settings.PVPLevels = (int)this.pvpLevels.Value;

        }

        private void checkBoxSMTPUseNetworkCredentials_Click(object sender, EventArgs e)
        {
            SMTPSettings.Instance.UseNetworkCredentials = !SMTPSettings.Instance.UseNetworkCredentials;

            checkBoxSMTPUseNetworkCredentials.Checked = SMTPSettings.Instance.UseNetworkCredentials;

            EnableSignIn();
        }

        /// <summary>The user name and password are not used with the Windows account.</summary>
        private void EnableSignIn() =>
            textSMTPUsername.Enabled = textSMTPPassword.Enabled = checkBoxSavePassword.Enabled = !SMTPSettings.Instance.UseNetworkCredentials;
        private void UpdateSMTPSettings()
        {
            SMTPSettings.Instance.UseSSL = this.checkBoxSMTPUseSecureAuthentication.Checked;
            if (this.textSMTPPassword.ToString().Length > 0 && this.textSMTPPassword.Text.ToString() != "Password:::1") {
                SMTPSettings.Instance.SmtpPassword = this.textSMTPPassword.Text.ToString();
                //char[] pass = this.textSMTPPassword.Text.ToCharArray();
                //settings.SmtpPassword.Clear();
                //foreach (char d in pass)
                //{
                //    settings.SmtpPassword.AppendChar(d);
                //}
                //this.textSMTPPassword.Text = "Password:::1";
            }

            if (this.textSMTPPassword.ToString().Length == 0 && SMTPSettings.Instance.SmtpPassword.ToString().Length > 0)
                SMTPSettings.Instance.SmtpPassword = "";
                //settings.SmtpPassword.Clear();
            SMTPSettings.Instance.SmtpUsername = this.textSMTPUsername.Text.ToString();
            SMTPSettings.Instance.SmtpDomain = this.textBoxSMTPDomain.Text.ToString();

            // make sure value for port is an int
            int Num;
            if (this.textSMTPPort.Text.ToString().Length > 0)
            {
                string Str = this.textSMTPPort.Text.ToString();
                bool isNum = int.TryParse(Str, out Num);
                if (isNum && Num > 0)
                {
                    SMTPSettings.Instance.SmtpPort = Num;
                }
                else
                {
                    this.textSMTPPort.Text = SMTPSettings.Instance.SmtpPort.ToString();
                }
            }

            // Check if emails entered look like email addresses
            string emailPattern = @"^([a-zA-Z0-9_\-\.]+)@((\[[0-9]{1,3}" +
                @"\.[0-9]{1,3}\.[0-9]{1,3}\.)|(([a-zA-Z0-9\-]+\" +
                @".)+))([a-zA-Z]{2,4}|[0-9]{1,3})(\]?)$";
            Regex re = new Regex(emailPattern);

            // From Email Address
            if (textSMTPFromEmail.Text.ToString().Length > 0)
                if (re.IsMatch(textSMTPFromEmail.Text.ToString()))
                    SMTPSettings.Instance.FromEmail = textSMTPFromEmail.Text.ToString();

            // To Email Address (can contain multiple addresses seperated by comma or semicolon
            if (textSMTPToEmail.Text.ToString().Length == 0)
                SMTPSettings.Instance.ToEmail = "";
            // split of To: email string with a , or ; delimiter, and verify
            if (textSMTPToEmail.Text.ToString().Length > 0)
            {
                string presplit = textSMTPToEmail.Text.ToString();
                string postsplit = "";
                string delim = ",;<>[] ";
                char[] delimarray = delim.ToCharArray();
                string[] split = null;
                split = presplit.Split(delimarray);
                foreach (string s in split)
                {
                    if (re.IsMatch(s.Trim()))
                    {
                        if (postsplit.Length > 0)
                            postsplit = postsplit + "; " + s.Trim();
                        else
                            postsplit = s.Trim();
                    }
                }
                if (postsplit.Length > 0)
                {
                    SMTPSettings.Instance.ToEmail = postsplit;
                }
                else
                {
                    SMTPSettings.Instance.ToEmail = "";
                }
            }

            // CC Email Address (can contain multiple addresses seperated by comma or semicolon
            if (textSMTPCCEmail.Text.ToString().Length == 0)
                SMTPSettings.Instance.CCEmail = "";
            if (textSMTPCCEmail.Text.ToString().Length > 0)
            {
                string presplit = textSMTPCCEmail.Text.ToString();
                string postsplit = "";
                string delim = ",;<>[] ";
                char[] delimarray = delim.ToCharArray();
                string[] split = null;
                split = presplit.Split(delimarray);
                foreach (string s in split)
                {
                    if (re.IsMatch(s.Trim()))
                    {
                        if (postsplit.Length > 0)
                            postsplit = postsplit + "; " + s.Trim();
                        else
                            postsplit = s.Trim();
                    }
                }
                if (postsplit.Length > 0)
                {
                    SMTPSettings.Instance.CCEmail = postsplit;
                }
                else
                {
                    SMTPSettings.Instance.CCEmail = "";
                }
            }

            textSMTPToEmail.Text = SMTPSettings.Instance.ToEmail.ToString();
            textSMTPFromEmail.Text = SMTPSettings.Instance.FromEmail.ToString();
            textSMTPCCEmail.Text = SMTPSettings.Instance.CCEmail.ToString();

            // Check if the SMTP Server Address looks like a host name
            string hostPattern = @"^((\[[0-9]{1,3}\.[0-9]{1,3}" +
                @"\.[0-9]{1,3}\.)|(([a-zA-Z0-9\-]+\" +
                @".)+))([a-zA-Z]{2,4}|[0-9]{1,3})(\]?)$";
            Regex reh = new Regex(hostPattern);
            if (textSMTPAddress.Text.ToString().Length == 0)
                SMTPSettings.Instance.SmtpServer = "";
            if (textSMTPAddress.Text.ToString().Length > 0)
                if (reh.IsMatch(textSMTPAddress.Text.ToString()))
                    SMTPSettings.Instance.SmtpServer = this.textSMTPAddress.Text.ToString();
            textSMTPAddress.Text = SMTPSettings.Instance.SmtpServer.ToString();

        }

        private void btnTestEmail_Click(object sender, EventArgs e)
        {
            UpdateSMTPSettings();
            // check email parameters all filled out
            string errmsg = "";
            if (textSMTPAddress.Text.ToString().Length == 0)
            {
                if (textSMTPPort.Text.ToString().Length == 0)
                    errmsg += "Enter a valid SMTP Server Address and Port.\r\n";
                else
                    errmsg += "Enter a valid SMTP Server Address.\r\n";
            }
            else if (textSMTPPort.Text.ToString().Length == 0)
            {
                errmsg += "Enter a valid SMTP Server Port.\r\n";
            }
            if (textSMTPFromEmail.Text.ToString().Length == 0)
            {
                if (textSMTPToEmail.Text.ToString().Length == 0)
                    errmsg += "Valid From and To Email Addresses are required.\r\n";
                else
                    errmsg += "Enter a valid From Email Address.\r\n";
            }
            else if (textSMTPToEmail.Text.ToString().Length == 0)
            {
                errmsg += "Enter a valid To Email Address.\r\n";
            }
            if (errmsg != string.Empty)
            {
                errmsg += "\r\nSending Test Email Aborted.";
                MessageBox.Show(errmsg, "Some Email Settings Missing.", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            else
            {

                // Set up the message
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
                mailMessage.Body = "This is a test MySEQ Email Alert.";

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
                try { smtpClient.SendAsync(mailMessage, UserState); }

                catch (Exception Ex) { MessageBox.Show("Send Mail Error: " + Ex.Message, "Mail Message Failed to Send.",MessageBoxButtons.OK,MessageBoxIcon.Error); }
            }
        }
        private void SmtpClient_OnCompleted(object sender, AsyncCompletedEventArgs e)
        {
            //Get the Original MailMessage object
            MailMessage mail = (MailMessage)e.UserState;

            //write out the subject
            string subject = mail.Subject;

            if (e.Cancelled)
            {
                MessageBox.Show("Send canceled for [" + subject + "].", "Sending Mail Canceled", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            if (e.Error != null)
            {
                MessageBox.Show("Error sending [" + subject +"\r\n" + e.Error.ToString(), "Error Sending Mail",MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            else
            {
                MessageBox.Show("Message [" + subject + "] sent successfully.", "SMTP Configured Properly", MessageBoxButtons.OK);
            }
        }

        private void checkBoxSavePassword_Click(object sender, EventArgs e)
        {
            SMTPSettings.Instance.SavePassword = !SMTPSettings.Instance.SavePassword;

            checkBoxSavePassword.Checked = SMTPSettings.Instance.SavePassword;
        }

        private void checkBoxSMTPUseSecureAuthentication_Click(object sender, EventArgs e)
        {
            SMTPSettings.Instance.UseSSL = !SMTPSettings.Instance.UseSSL;

            if (SMTPSettings.Instance.UseSSL)
            {
                SMTPSettings.Instance.SmtpPort = 587;
                textSMTPPort.Text = SMTPSettings.Instance.SmtpPort.ToString();
            }
            else
            {
                SMTPSettings.Instance.SmtpPort = 25;
                textSMTPPort.Text = SMTPSettings.Instance.SmtpPort.ToString();
            }

            checkBoxSMTPUseSecureAuthentication.Checked = SMTPSettings.Instance.UseSSL;
            
        }
        private void UpdateDiscordSettings()
        {

            DiscordSettings.Instance.DiscordWebhookUrl = this.textDiscordWebhookUrl.Text.ToString();

        }

        private async void btnTestMessage_Click(object sender, EventArgs e)
        {

            UpdateDiscordSettings();

            string errmsg = "";

            if (textDiscordWebhookUrl.Text.ToString().Length == 0)
            {

                errmsg += "Enter a valid Discord Webhook Url.\r\n";

            }


            if (errmsg != string.Empty)
            {

                errmsg += "\r\nSending Test Message Aborted.";
                MessageBox.Show(errmsg, "Some Discord Settings Missing.", MessageBoxButtons.OK, MessageBoxIcon.Error);

            }
            else
            {
                try
                {
                    using (var client = new DiscordWebhookClient(DiscordSettings.Instance.DiscordWebhookUrl))
                    {
                        await client.SendMessageAsync(text: "Test Message");
                    }
                }
                catch (Exception ex)
                {
                    DiscordQueue.LogError("Error sending Discord test message: ", ex);
                    MessageBox.Show("Could not send the test message: " + DiscordSettings.Instance.HideAddress(ex.Message), "Discord Test Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }


    }

}

