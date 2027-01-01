using System;

using System.Collections.Generic;

using System.IO;

using System.Text;

using System.Text.RegularExpressions;

using System.Drawing;

using System.Security;

using System.Security.Cryptography;

using System.Reflection;

using System.Runtime.InteropServices;

using myseq;



namespace Structures

{

    public enum DrawOptions {

        DrawMap             = 0x00000001,       // Do we want to draw the map?

        Readjust            = 0x00000002,       // Readjust?

        Player              = 0x00000004,       // Draw the player?

        SpotLine            = 0x00000008,       // Draw the shift-click line?

        Spawns              = 0x00000010,       // Draw all spawns?

        SpawnTrails         = 0x00000020,       // Draw the mob trails?

        GroundItems         = 0x00000040,       // Draw the ground items?

        SpawnTimers         = 0x00000080,       // Draw the spawn timers?

        DirectionLines      = 0x00000100,       // Draw Direction lines (direction lines and such)

        SpawnRings          = 0x00000200,       // Draw Shopkeeper(etc) rings around mobs

        GridLines           = 0x00000400,       // Draw grid lines

        ZoneText            = 0x00000800,       // Draw zone text

        //

        DrawAll             = 0x0fffffff,

        DrawNormal          = DrawMap           // Standard, nice, savings

                              +Readjust

                              +Player

                              +SpotLine

                              +Spawns

                              +GroundItems

                              +SpawnTimers

                              +DirectionLines

                              +GridLines

                              +ZoneText,   

        DrawLess            = DrawNormal        // Takes away more uncritically things

                              -DirectionLines

                              -GroundItems

                              -SpawnTimers

                              -ZoneText,

        DrawEvenLess        = DrawLess          // Takes away substantially

                              -Readjust,

        DrawNone            = 0x00000000,       // Maximum savings - all enabled

    };


    /// <summary>Text encrypted by Windows, so that only the same Windows account can read it.</summary>
    public enum FollowOption{None, Player, Target}

    public enum ColorTheme { Light, Dark, Windows }

    /// <summary>The names and values are those of FormWindowState, because they are in the saved settings.</summary>
    public enum SavedWindowState { Normal, Minimized, Maximized }

    /// <summary>The names and values are those of FormStartPosition, because they are in the saved settings.</summary>
    public enum SavedStartPosition { Manual, CenterScreen, WindowsDefaultLocation, WindowsDefaultBounds, CenterParent }

    internal static class ProtectedText
    {
        private const string Mark = "dpapi:";

        public static bool IsProtected(string text) => text.StartsWith(Mark, StringComparison.Ordinal);

        public static string Protect(string text) => string.IsNullOrEmpty(text) ? "" : Mark + Convert.ToBase64String(
            ProtectedData.Protect(Encoding.UTF8.GetBytes(text), null, DataProtectionScope.CurrentUser));

        /// <summary>Throws an exception if the text came from another computer or Windows account.</summary>
        public static string Unprotect(string text) => Encoding.UTF8.GetString(
            ProtectedData.Unprotect(Convert.FromBase64String(text.Substring(Mark.Length)), null, DataProtectionScope.CurrentUser));
    }

    #region DiscordSettings class

    public sealed class DiscordSettings

    {
        private volatile static DiscordSettings instance;

        private static object syncObj = new object();

        // Encrypted. Versions up to 3.1.0 saved it as plain text.
        private string discordWebhookUrl = "";

        public string DiscordWebhookUrl
        {
            get
            {
                if (string.IsNullOrEmpty(discordWebhookUrl))
                    return "";
                if (!ProtectedText.IsProtected(discordWebhookUrl))
                    return discordWebhookUrl;

                try
                {
                    return ProtectedText.Unprotect(discordWebhookUrl);
                }
                catch (Exception ex)
                {
                    // For example, the file came from another computer or Windows account.
                    LogLib.WriteLine("The saved Discord webhook address could not be read. Enter it again in Options: ", ex);
                    return "";
                }
            }
            set { discordWebhookUrl = ProtectedText.Protect(value); }
        }

        /// <summary>Removes the webhook address, and the secret part of any other one, from an error message.</summary>
        public string HideAddress(string message)
        {
            string address = DiscordWebhookUrl;
            if (address.Length > 0)
                message = message.Replace(address, "(webhook address)", StringComparison.OrdinalIgnoreCase);
            return Regex.Replace(message, @"(webhooks/\d+/)[\w-]+", "$1(hidden)", RegexOptions.IgnoreCase);
        }

        private DiscordSettings() { }

        public static DiscordSettings Instance
        {

            get
            {

                // only create a new instance if one doesn't already exist.

                if (instance == null)

                    // use this lock to ensure that only one thread is access this block of code at once.

                    lock (syncObj)

                        if (instance == null)

                            instance = new DiscordSettings();

                // return instance where it was just created or already existed.

                return instance;

            }

            set { instance = value; }

        }

        public void Save(string filename)
        {
            SettingsFile.Save(filename, this);
        }

        /// <param name="oldFilename">The file older versions used, for when there is no new one yet.</param>
        public void Load(string filename, string oldFilename)
        {
            var loaded = new DiscordSettings();
            if (!SettingsFile.Load(filename, oldFilename, loaded))
                return;

            // Encrypt an address that was saved as plain text, for the next save.
            loaded.DiscordWebhookUrl = loaded.DiscordWebhookUrl;
            Instance = loaded;
        }
    }

    #endregion

    #region SMTPSettings class

    public sealed class SMTPSettings 
    
    {
        private volatile static SMTPSettings instance;

        private static object syncObj = new object();

        // SMTP Server

        private string smtpServer = "";

        private string smtpDomain = "";

        private string smtpUsername = "";

        private string smtpPassword = "";

        private int smtpPort = 25;

        private string fromEmail = "";

        private string toEmail = "";

        private string ccEmail = "";

        private bool useNetworkCredentials = false;

        private bool useSSL = false;

        private bool savePassword = false;

        /// <summary>A copy that later changes do not affect, with the password still encrypted.</summary>
        public SMTPSettings Copy() => (SMTPSettings)MemberwiseClone();

        public string SmtpServer { get { return smtpServer; } set { smtpServer = value; } }

        public string SmtpDomain { get { return smtpDomain; } set { smtpDomain = value; } }

        public string SmtpUsername { get { return smtpUsername; } set { smtpUsername = value; } }

        public string SmtpPassword {
            get
            {
                if (string.IsNullOrEmpty(smtpPassword))
                    return "";

                try
                {
                    // Older versions encrypted it with a key built into the program.
                    return ProtectedText.IsProtected(smtpPassword) ? ProtectedText.Unprotect(smtpPassword) : DecryptOldPassword(smtpPassword);
                }
                catch (Exception ex)
                {
                    // For example, the file came from another computer or Windows account.
                    LogLib.WriteLine("The saved email password could not be read. Enter it again in Options: ", ex);
                    return "";
                }
            }
            set
            {
                smtpPassword = ProtectedText.Protect(value);
            }
        }

        public int SmtpPort { get { return smtpPort; } set { smtpPort = value; } }
        
        public string FromEmail { get { return fromEmail; } set { fromEmail = value; } }

        public string ToEmail { get { return toEmail; } set { toEmail = value; } }

        public string CCEmail { get { return ccEmail; } set { ccEmail = value; } }

        public bool UseNetworkCredentials { get { return useNetworkCredentials; } set { useNetworkCredentials = value; } }

        public bool UseSSL { get { return useSSL; } set { useSSL = value; } }

        public bool SavePassword { get { return savePassword; } set { savePassword = value; } }

        private SMTPSettings() {}

        public static SMTPSettings Instance
        {

            get
            {

                // only create a new instance if one doesn't already exist.

                if (instance == null)

                    // use this lock to ensure that only one thread is access this block of code at once.

                    lock (syncObj)

                        if (instance == null)

                            instance = new SMTPSettings();

                // return instance where it was just created or already existed.

                return instance;

            }

            set { instance = value; }

        }

        public void Save(string filename)
        {
            SMTPSettings saved = Instance.Copy();
            if (!saved.SavePassword)
                saved.SmtpPassword = "";
            SettingsFile.Save(filename, saved);
        }

        /// <param name="oldFilename">The file older versions used, for when there is no new one yet.</param>
        public void Load(string filename, string oldFilename)
        {
            var loaded = new SMTPSettings();
            if (!SettingsFile.Load(filename, oldFilename, loaded))
                return;

            // Encrypt a password from an older version the new way, for the next save.
            loaded.SmtpPassword = loaded.SmtpPassword;
            Instance = loaded;
        }

        private static string DecryptOldPassword(string message)
        {
            // Older versions used the GUID of a .NET Framework class, which is different in later versions of .NET.
            const string key = "02639d71-0935-35e8-9d1b-9dd1a2a34627";

            using (var hash = MD5.Create())
            using (var service = TripleDES.Create())
            {
                service.Key = hash.ComputeHash(Encoding.UTF8.GetBytes(key));
                service.Mode = CipherMode.ECB;
                service.Padding = PaddingMode.PKCS7;

                using (ICryptoTransform decryptor = service.CreateDecryptor())
                {
                    byte[] data = Convert.FromBase64String(message);
                    return Encoding.UTF8.GetString(decryptor.TransformFinalBlock(data, 0, data.Length));
                }
            }
        }
    }

    #endregion

    #region Settings class

    // Settings singleton

    public sealed class Settings  

    {

        private volatile static Settings instance;

        private static object syncObj = new object();

        private SavedWindowState windowState = SavedWindowState.Normal;

        private Size windowsSize = new Size(800, 600);

        private Point windowsLocation = new Point(20, 20);

        private Point optionWindowsLocation = new Point(20, 20);

        private Size optionWindowsSize = new Size(296, 480);

        private SavedStartPosition windowsPosition = SavedStartPosition.Manual;

        private string ipAddress1 = "127.0.0.1";

        private string ipAddress2 = "";

        private string ipAddress3 = "";

        private string ipAddress4 = "";

        private string ipAddress5 = "";

        private int currentIPAddress = 0;

        private int port = 5555;

        private bool autoConnect = true;

        private bool prefixStars = true;        

        private bool affixStars = true; // affix

        private bool corpseAlerts = true;

        private int rangeCircle = 150;

        private int levelOverride = -1;

        private int splitterLoc = 256;

        private int updateDelay = 200;

        private bool depthFilter = false;

        private bool collectMobTrails = false;

        private bool saveOnExit = true;

        private bool checkForUpdates = true;
        private bool checkForNewMaps = true;
        private bool offerMaps = true;

        private LogLevel maxLogLevel = LogLevel.DefaultMaxLevel;

        private Color selectedAddMapText = Color.White;

        private bool showPCNames = false;

        private bool showNPCNames = false;

        private bool showNPCCorpseNames = false;

        private bool showPlayerCorpseNames = false;

        private bool showMenuBar = true;

        private bool showStatusBar = true;

        private bool showToolBar = true;

        public int c1w = 125;

        public int c2w = 40;

        public int c3w = 50;

        public int c4w = 50;

        public int c5w = 75;

        public int c6w = 50;

        public int c7w = 50;

        public int c8w = 75;

        public int c9w = 50;

        public int c10w = 100;

        public int c11w = 50;

        public int c12w = 50;

        public int c13w = 50;

        public int c14w = 50;

        public int c15w = 50;

        

        private string fontName = "Segoe UI";

        private float fontSize = 6.75f;

        private FontStyle fontStyle = 0;



        private string maplabelfontName = "Segoe UI";

        private float maplabelfontSize = 6.75f;

        private FontStyle maplabelfontStyle = 0;



        private string targetFontName = "Segoe UI";

        private float targetFontSize = 6.75f;

        private FontStyle targetFontStyle = 0;



        private Color backColor = Color.Black;

        private Color gridColor = Color.DarkGreen;

        private Color gridLabelColor = Color.Yellow;

        private Color rangeCircleColor = Color.DarkGray;

        private Color listBackColor = Color.White;

        private ColorTheme colorTheme = ColorTheme.Light;

        private Color pcBorderColor = Color.Fuchsia;



        private int gridInterval  = 500;

        private bool showListGridLines = false;

        private bool showListSearchBox = false;

        private bool showSpawnFilters = true;

        // Whether spawns that the spawn list filters leave out are also hidden on the map
        private bool hideFilteredOnMap = false;

        private List<MobSearch> mobSearches = new List<MobSearch>();

        // Whether mobs that a search hides on the map are also left out of the spawn list
        private bool hideSearchedInList = false;

        private bool showMobSearches = false;

        private bool showMobList = true;

        private bool showMobListTimer = true;

        private bool showGroundItemList = true;

        private bool showLayer1 = false;

        private bool showLayer2 = false;

        private bool showLayer3 = false;



        private string Title = "";

        private string searchString = "http://everquest.allakhazam.com/search.html?q={0}";

        private int SpawnSize = 3;

        private int pvpLevels = 10;

        private int minAlertLevel = -1;

        private bool colorRangeCircle = false;

        private string hatchselected = "Percent05";

        private string alertsound = "Beep";

        private bool drawFoV = true;

        private bool showZoneName = true;

        private bool showCharName = true;

        private bool sodCon = false;

        private bool sofCon = false;

        private bool defaultCon = true;

        private bool showTargetInfo = true;

        private bool smallTargetInfo = true;

        private bool autoSelectEQTarget = true;

        private string mapDir = "";

        private string filterDir = "";

        private string cfgDir = "";

        private string logDir = "";

        private string timerDir = "";



        // Alerts

        private string mHuntPrefix = " [H]"; // hunt

        private bool matchFullTextH = false; 

        private bool noneOnHunt = true;

        private bool beepOnHunt = false;

        private bool talkOnHunt = false;

        private bool playOnHunt = false;

        private string mHuntAudioFile = "";

        private string mCautionPrefix = " [C]"; // caution

        private bool matchFullTextC = false; 

        private bool noneOnCaution = true;

        private bool beepOnCaution = false;

        private bool talkOnCaution = false;

        private bool playOnCaution = false;

        private string mCautionAudioFile = "";



        private string mDangerPrefix = " [D]"; // danger

        private bool matchFullTextD = false;

        private bool noneOnDanger = true;

        private bool beepOnDanger = false;

        private bool talkOnDanger = false;

        private bool playOnDanger = false;

        private string mDangerAudioFile = "";



        private string mAlertPrefix = " [R]"; // rare

        private bool matchFullTextA = false;

        private bool noneOnAlert = true;

        private bool beepOnAlert = false;

        private bool talkOnAlert = false;

        private bool playOnAlert = false;

        private string mAlertAudioFile = "";

        // Email Alerts

        private bool emailAlerts = false;

        private bool discordAlerts = false;

        // Which alerts go to Discord while discordAlerts is on
        private bool discordOnHunt = false;

        private bool discordOnCaution = false;

        private bool discordOnDanger = false;

        private bool discordOnAlert = true;

        // new filters stuff


        private bool showPlayers = true;

        private bool showNPCs = true;

        private bool showLookupText = false;

        private bool showLookupNumber = true;

        private bool alwaysOnTop = false;

        private bool showCorpses = true;

        private bool showPCCorpses = true;

        private bool showMyCorpse = true;

        private bool showInvis = true;

        private bool showMounts = true;

        private bool showFamiliars = true;

        private bool showPets = true;

        private bool showPVP = false;

        private bool showPVPLevel = false;

        private bool showNPCLevels = false;

        private bool autoSelectSpawnList = true;

        

        private FollowOption followOption = FollowOption.Player;

        private bool keepCentered = false;

        private bool autoExpand = true;

        

        public DrawOptions DrawOptions = DrawOptions.DrawNormal;

        

        public bool saveSpawnTimers = true;

        private bool saveSpawnLogs = false;

        private bool spawnCountdown = false;



        // Advanced map drawing

        private bool forceDistinct = false;

        private bool forceDistinctText = false;

        private bool useDynamicAlpha = true;

        private int fadedLines = 10;

        private bool filterGroundItems = true;

        private bool filterNPCs = true;

        private bool filterPlayers = true;

        private bool filterMapLines = true;

        private bool filterMapText = true;

        private bool filterSpawnPoints = true;

        private bool filterNPCCorpses = true;

        private bool filterPlayerCorpses = true;



        public bool KeepCentered{get{return keepCentered;} set{keepCentered = value;}}

        public bool AutoExpand { get { return autoExpand; } set { autoExpand = value; } }

        public bool AutoSelectSpawnList {get{return autoSelectSpawnList;} set{autoSelectSpawnList = value;}}

        public bool ShowPlayers { get { return showPlayers; } set { showPlayers = value; } }

        public bool ShowNPCs { get { return showNPCs; } set { showNPCs = value; } }

        public bool ShowLookupText { get { return showLookupText; } set { showLookupText = value; } }

        public bool ShowLookupNumber { get { return showLookupNumber; } set { showLookupNumber = value; } }

        public bool AlwaysOnTop { get { return alwaysOnTop; } set { alwaysOnTop = value; } }


        public bool ShowCorpses { get { return showCorpses; } set { showCorpses = value; } }

        public bool ShowPCCorpses { get { return showPCCorpses; } set { showPCCorpses = value; } }

        public bool ShowMyCorpse { get { return showMyCorpse; } set { showMyCorpse = value; } }

        public bool ShowInvis { get { return showInvis; } set { showInvis = value; } }

        public bool ShowMounts { get { return showMounts; } set { showMounts = value; } }

        public bool ShowFamiliars { get { return showFamiliars; } set { showFamiliars = value; } }

        public bool ShowPets { get { return showPets; } set { showPets = value; } }

        public bool AutoSelectEQTarget { get { return autoSelectEQTarget; } set { autoSelectEQTarget = value; } }

        public bool ForceDistinct { get { return forceDistinct; } set { forceDistinct = value; } }

        public bool ForceDistinctText { get { return forceDistinctText; } set { forceDistinctText = value; } }

        public bool UseDynamicAlpha { get { return useDynamicAlpha; } set { useDynamicAlpha = value; } }

        public int FadedLines { get { return fadedLines; } set { fadedLines = value; } }

        public bool FilterGroundItems { get { return filterGroundItems; } set { filterGroundItems = value; } }

        public bool FilterNPCs { get { return filterNPCs; } set { filterNPCs = value; } }

        public bool FilterMapLines { get { return filterMapLines; } set { filterMapLines = value; } }

        public bool FilterMapText { get { return filterMapText; } set { filterMapText = value; } }

        public bool FilterPlayers { get { return filterPlayers; } set { filterPlayers = value; } }

        public bool FilterSpawnPoints { get { return filterSpawnPoints; } set { filterSpawnPoints = value; } }

        public bool FilterPlayerCorpses { get { return filterPlayerCorpses; } set { filterPlayerCorpses = value; } }

        public bool FilterNPCCorpses { get { return filterNPCCorpses; } set { filterNPCCorpses = value; } }

        public bool ShowTargetInfo { get { return showTargetInfo; } set { showTargetInfo = value; } }

        public bool SmallTargetInfo { get { return smallTargetInfo; } set { smallTargetInfo = value; } }

        public bool ShowZoneName { get { return showZoneName; } set { showZoneName = value; } }

        public bool ShowCharName { get { return showCharName; } set { showCharName = value; } }

        public bool ShowPVP { get { return showPVP; } set { showPVP = value; } }

        public bool ShowPVPLevel { get { return showPVPLevel; } set { showPVPLevel = value; } }

        public bool ShowNPCLevels { get { return showNPCLevels; } set { showNPCLevels = value; } }

        public bool SoDCon { get { return sodCon; } set { sodCon = value; } }

        public bool SoFCon { get { return sofCon; } set { sofCon = value; } }

        public bool DefaultCon { get { return defaultCon; } set { defaultCon = value; } }

        public bool DrawFoV {get{return drawFoV;} set{drawFoV = value;}}

        public bool ColorRangeCircle {get{return colorRangeCircle;} set{colorRangeCircle = value;}}

        public Color BackColor {get{return backColor;} set{backColor = value;}}

        public string HatchIndex { get { return hatchselected; } set { hatchselected = value; } }

        public string AlertSound { get { return alertsound; } set { alertsound = value; } }

        public Color GridColor { get { return gridColor; } set { gridColor = value; } }

        public Color GridLabelColor { get { return gridLabelColor; } set { gridLabelColor = value; } }

        public Color RangeCircleColor { get { return rangeCircleColor; } set { rangeCircleColor = value; } }

        public ColorTheme ColorTheme { get { return colorTheme; } set { colorTheme = value; } }

        public Color ListBackColor {get{return listBackColor;} set{listBackColor = value;}}

        public Color PCBorderColor {get{return pcBorderColor;} set{pcBorderColor = value;}}

        public FollowOption FollowOption {get {return followOption;} set{followOption = value;}}

        public bool ShowMobList {get{return showMobList;} set{showMobList = value;}}

        public bool ShowMobListTimer {get{return showMobListTimer;} set{showMobListTimer = value; } }

        public bool ShowGroundItemList { get { return showGroundItemList; } set { showGroundItemList = value; } }

        public bool ShowLayer1 { get { return showLayer1; } set { showLayer1 = value; } }
        public bool ShowLayer2 { get { return showLayer2; } set { showLayer2 = value; } }

        public bool ShowLayer3 { get { return showLayer3; } set { showLayer3 = value; } }

        public bool NoneOnHunt {get{return noneOnHunt;} set{noneOnHunt = value;}}

        public bool NoneOnCaution {get{return noneOnCaution;} set{noneOnCaution = value;}}

        public bool NoneOnDanger { get { return noneOnDanger; } set { noneOnDanger = value; } }

        public bool NoneOnAlert {get{return noneOnAlert;} set{noneOnAlert = value;}}

        public bool BeepOnHunt {get{return beepOnHunt;} set{beepOnHunt = value;}}

        public bool BeepOnCaution { get { return beepOnCaution; } set { beepOnCaution = value; } }

        public bool BeepOnDanger { get { return beepOnDanger; } set { beepOnDanger = value; } }

        public bool BeepOnAlert { get { return beepOnAlert; } set { beepOnAlert = value; } }

        public bool PlayOnHunt {get{return playOnHunt;} set{playOnHunt = value;}}

        public bool PlayOnCaution { get { return playOnCaution; } set { playOnCaution = value; } }

        public bool PlayOnDanger { get { return playOnDanger; } set { playOnDanger = value; } }

        public bool PlayOnAlert { get { return playOnAlert; } set { playOnAlert = value; } }

        public bool TalkOnHunt {get{return talkOnHunt;} set{talkOnHunt = value;}}

        public bool TalkOnCaution { get { return talkOnCaution; } set { talkOnCaution = value; } }

        public bool TalkOnDanger { get { return talkOnDanger; } set { talkOnDanger = value; } }

        public bool TalkOnAlert { get { return talkOnAlert; } set { talkOnAlert = value; } }

        public bool EmailAlerts { get { return emailAlerts; } set { emailAlerts = value; } }

        public bool DiscordAlerts { get { return discordAlerts; } set { discordAlerts = value; } }

        public bool DiscordOnHunt { get { return discordOnHunt; } set { discordOnHunt = value; } }

        public bool DiscordOnCaution { get { return discordOnCaution; } set { discordOnCaution = value; } }

        public bool DiscordOnDanger { get { return discordOnDanger; } set { discordOnDanger = value; } }

        public bool DiscordOnAlert { get { return discordOnAlert; } set { discordOnAlert = value; } }

        public string HuntAudioFile {get{return mHuntAudioFile;} set{mHuntAudioFile = value;}}

        public string CautionAudioFile { get { return mCautionAudioFile; } set { mCautionAudioFile = value; } }

        public string DangerAudioFile { get { return mDangerAudioFile; } set { mDangerAudioFile = value; } }

        public string AlertAudioFile { get { return mAlertAudioFile; } set { mAlertAudioFile = value; } }

        public int SpawnDrawSize { get { return SpawnSize; } set { SpawnSize = value; } }

        public int PVPLevels { get { return pvpLevels; } set { pvpLevels = value; } }

        public int MinAlertLevel { get { return minAlertLevel; } set { minAlertLevel = value; } }

        public string TitleBar {get{return Title;} set{Title = value;}}

        public string SearchString { get { return searchString; } set { searchString = value; } }

        public bool CollectMobTrails {get{return collectMobTrails;} set{collectMobTrails = value;}}

        public float MapLabelFontSize { get { return maplabelfontSize; } set { maplabelfontSize = value; } }

        public string MapLabelFontName { get { return maplabelfontName; } set { maplabelfontName = value; } }

        public FontStyle MapLabelFontStyle { get { return maplabelfontStyle; } set { maplabelfontStyle = value; } }

        public float ListFontSize { get { return fontSize; } set { fontSize = value; } }

        public string ListFontName { get { return fontName; } set { fontName = value; } }

        public FontStyle ListFontStyle {get{return fontStyle;} set{fontStyle = value;}}

        public float TargetInfoFontSize {get{return targetFontSize;} set{targetFontSize = value;}}

        public string TargetInfoFontName {get{return targetFontName;} set{targetFontName = value;}}

        public FontStyle TargetInfoFontStyle {get{return targetFontStyle;} set{targetFontStyle = value;}}

        public bool DepthFilter {get{return depthFilter;} set{depthFilter = value;}}

        public int UpdateDelay {get{return updateDelay;} set{updateDelay = value;}}

        public bool MatchFullTextH { get { return matchFullTextH; } set { matchFullTextH = value; } }

        public bool MatchFullTextC { get { return matchFullTextC; } set { matchFullTextC = value; } }

        public bool MatchFullTextD { get { return matchFullTextD; } set { matchFullTextD = value; } }

        public bool MatchFullTextA { get { return matchFullTextA; } set { matchFullTextA = value; } }

        public string HuntPrefix {get{return mHuntPrefix;} set{mHuntPrefix = value;}}

        public string CautionPrefix {get{return mCautionPrefix;} set{mCautionPrefix = value;}}

        public string DangerPrefix { get { return mDangerPrefix; } set { mDangerPrefix = value; } }

        public string AlertPrefix {get{return mAlertPrefix;} set{mAlertPrefix = value;}}

        public bool SaveOnExit { get { return saveOnExit; } set { saveOnExit = value; } }

        public bool CheckForUpdates { get { return checkForUpdates; } set { checkForUpdates = value; } }

        /// <summary>Look for newer maps at the start, if the maps were downloaded from within MySEQ.</summary>
        public bool CheckForNewMaps { get { return checkForNewMaps; } set { checkForNewMaps = value; } }

        /// <summary>Offer to download maps at the start when there are none. False once the user said no.</summary>
        public bool OfferMaps { get { return offerMaps; } set { offerMaps = value; } }

        public bool ShowMenuBar { get { return showMenuBar; } set { showMenuBar = value; } }

        public bool ShowStatusBar { get { return showStatusBar; } set { showStatusBar = value; } }
        
        public bool ShowToolBar { get { return showToolBar; } set { showToolBar = value; } }
      
        public bool SaveSpawnLogs { get { return saveSpawnLogs; } set { saveSpawnLogs = value; } }

        public bool SpawnCountdown { get { return spawnCountdown; } set { spawnCountdown = value; } }

        public bool ShowNPCNames { get { return showNPCNames; } set { showNPCNames = value; } }

        public bool ShowPCNames { get { return showPCNames; } set { showPCNames = value; } }

        public bool ShowNPCCorpseNames { get { return showNPCCorpseNames; } set { showNPCCorpseNames = value; } }

        public bool ShowPlayerCorpseNames { get { return showPlayerCorpseNames; } set { showPlayerCorpseNames = value; } }

        public int SplitterLoc { get { return splitterLoc; } set { splitterLoc = value; } }

        public SavedWindowState WindowState {get{return windowState;} set{windowState = value;}}

        public Size WindowsSize { get { return windowsSize; } set { windowsSize = value; } }

        public Point WindowsLocation { get { return windowsLocation; } set { windowsLocation = value; } }

        public Size OptionsWindowsSize { get { return optionWindowsSize; } set { optionWindowsSize = value; } }

        public Point OptionsWindowsLocation { get { return optionWindowsLocation; } set { optionWindowsLocation = value; } }

        public SavedStartPosition WindowsPosition { get { return windowsPosition; } set { windowsPosition = value; } }
        
        public bool PrefixStars {get{return prefixStars;} set{prefixStars = value;}}

        public bool AffixStars {get{return affixStars;} set{affixStars = value;}}

        public bool CorpseAlerts { get { return corpseAlerts; } set { corpseAlerts = value; } }

        public int LevelOverride {get{return levelOverride;} set{levelOverride = value;}}

        public int RangeCircle {get{return rangeCircle;} set{rangeCircle = value;}}

        public string IPAddress1 {get{return ipAddress1;} set{ipAddress1 = value;}}

        public string IPAddress2 {get{return ipAddress2;} set{ipAddress2 = value;}}

        public string IPAddress3 {get{return ipAddress3;} set{ipAddress3 = value;}}

        public string IPAddress4 {get{return ipAddress4;} set{ipAddress4 = value;}}

        public string IPAddress5 {get{return ipAddress5;} set{ipAddress5 = value;}}

        public int CurrentIPAddress {get{return currentIPAddress;} set{currentIPAddress = value;}}

        public int Port {get{return port;} set{port = value;}}

        public bool AutoConnect { get { return autoConnect; } set { autoConnect = value; } }

        public int GridInterval{get {return gridInterval;} set {gridInterval = value;}}

        public bool ShowListGridLines { get { return showListGridLines; } set { showListGridLines = value; } }

        public bool ShowListSearchBox { get { return showListSearchBox; } set { showListSearchBox = value; } }

        public bool ShowSpawnFilters { get { return showSpawnFilters; } set { showSpawnFilters = value; } }

        public bool HideFilteredOnMap { get { return hideFilteredOnMap; } set { hideFilteredOnMap = value; } }

        /// <summary>Use EQData.mobSearches to change it.</summary>
        public List<MobSearch> MobSearches { get { return mobSearches ??= new List<MobSearch>(); } set { mobSearches = value; } }

        public bool HideSearchedInList { get { return hideSearchedInList; } set { hideSearchedInList = value; } }

        public bool ShowMobSearches { get { return showMobSearches; } set { showMobSearches = value; } }

        public string MapDir{get {return mapDir;} set {mapDir = value;}}

        public string FilterDir{get {return filterDir;} set {filterDir = value;}}

        public string CfgDir{get {return cfgDir;} set {cfgDir = value;}}

        public string LogDir{get {return logDir;} set {logDir = value;}}

        public string TimerDir{get {return timerDir;} set {timerDir = value;}}

        public LogLevel MaxLogLevel{get {return maxLogLevel;} set {maxLogLevel = value;}}

        public Color SelectedAddMapText { get { return selectedAddMapText; } set { selectedAddMapText = value; } }

        public static Settings Instance {

            get {

                // only create a new instance if one doesn't already exist.

                if (instance == null)

                    // use this lock to ensure that only one thread is access this block of code at once.

                    lock(syncObj) 

                        if (instance == null)

                            instance = new Settings();

                

                // return instance where it was just created or already existed.

                return instance;

            }

            set{instance = value;}

        }



        public void Save(string filename)
        {
            SettingsFile.Save(filename, this);
        }

        /// <param name="oldFilename">The file older versions used, for when there is no new one yet.</param>
        public void Load(string filename, string oldFilename)
        {
            var loaded = new Settings();
            if (!SettingsFile.Load(filename, oldFilename, loaded))
                return;

            // Classes keep the settings they were given, so change this object instead of replacing it.
            foreach (FieldInfo field in typeof(Settings).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                field.SetValue(this, field.GetValue(loaded));
        }

        /// <summary>Saves only the color theme, which is used at the next start. Other changes may not have to be saved.</summary>
        public void SaveColorTheme(string filename, string oldFilename)
        {
            var saved = new Settings();
            SettingsFile.Load(filename, oldFilename, saved);
            saved.colorTheme = colorTheme;
            saved.Save(filename);
        }
    }

    #endregion



}