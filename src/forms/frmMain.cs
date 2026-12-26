using System;

using SpeechLib;

using System.IO;
using System.Linq;

using System.Net;

using System.Drawing;

using System.Reflection;

using System.Collections;

using System.Collections.Generic;

using System.Diagnostics;

using System.Text;

using System.Windows.Forms;

using System.ComponentModel;

using WeifenLuo.WinFormsUI.Docking;

using System.Text.RegularExpressions;

using System.Runtime.InteropServices;



// Class Files

using SocketSystem;

using Structures;



namespace myseq 

{

    [Serializable]

    public partial class frmMain : System.Windows.Forms.Form

    {

        public string Version = typeof(frmMain).Assembly.GetName().Version.ToString(3);     

        public Filters filters = new Filters();

        public string curZone = "map_pane";


        public float rawScale = 1.0f;

        public string BaseTitle = "";


        public myseq.MapCon mapCon;

        public myseq.MapPane mapPane = new MapPane();        

        public myseq.ListViewPanel SpawnList = new ListViewPanel(0);

        public myseq.ListViewPanel SpawnTimerList = new ListViewPanel(1);

        public myseq.ListViewPanel GroundItemList = new ListViewPanel(2);

        private EQData eq;

        private EQCommunications comm;

        private EQMap map;

        public RegexHelper reHelper = new RegexHelper();

        public DrawOptions DrawOpts=DrawOptions.DrawNormal;

        public string alertAddmobname = "";
        public float alertX = 0.0f;
        public float alertY = 0.0f;
        public float alertZ = 0.0f;

        private MapLoader maps;

        private MapLabels mapLabels;

        /// <summary>Settings that are not in prefs.xml, such as the depth filter of each zone.</summary>
        private readonly string configIni;

        /// <summary>The folder with the settings files.</summary>
        private readonly string prefsFolder;

        private WindowLayout layout;
        public int gLastconLevel = -1;
        public int gconLevel = -1;
        public string gConBaseName = "";

        private ConnectionState connection;

        /// <summary>True while connected to the server.</summary>
        private bool bIsRunning => connection == ConnectionState.Connected;
        private MobSearchBox[] mobSearchBoxes;
        private CharacterMenu characterMenu;
        private ServerMenu serverMenu;
        private SettingMenu settingMenu;

        public void StopListening() 

        {

            // Stop the Timer

            timPackets.Stop();
            timDelayAlerts.Stop();
            eq.alerts.DisablePlayAlerts();

            comm.StopListening();

            

            ShowConnection(ConnectionState.Stopped, "");
        }

        /// <summary>Connects to the chosen server and starts asking it for the zone.</summary>
        private void Connect(bool showError)
        {
            characterMenu.Clear();

            if (eq.playerinfo != null)
                eq.playerinfo.Name = "";

            string address = serverMenu.Address;
            if (address.Length == 0)
                return;

            mapCon.Focus();
            ShowConnection(ConnectionState.Connecting, "Connecting...");

            comm.ConnectToServer(address, Settings.Instance.Port, error =>
            {
                if (error == null)
                {
                    map.ClearMap();
                    timPackets.Start();
                    ShowConnection(ConnectionState.Connected, address);
                    return;
                }

                StopListening();
                if (showError)
                    MessageBox.Show(error + "\r\nTry selecting a different server!", "Server Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            });
        }

        private enum ConnectionState { Stopped, Connecting, Connected }

        private void ShowConnection(ConnectionState state, string text)
        {
            connection = state;
            toolStripServerAddress.Text = text;

            bool canStop = state != ConnectionState.Stopped;
            mapPane.cmdCommand.Text = canStop ? "Stop" : "GO";
            mnuConnect.Text = canStop ? "&Disconnect" : "&Connect";
            toolStripStartStop.Text = canStop ? "Stop" : "Go";
            toolStripStartStop.ToolTipText = canStop ? "Disconnect from Server" : "Connect to Server";
            mnuConnect.Image = toolStripStartStop.Image =
                canStop ? Properties.Resources.RedDelete : Properties.Resources.PlayHS;
        }

        public frmMain() : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MySEQ"))
        {
        }

        /// <param name="prefsFolder">The folder with the settings files. Tests use one of their own.</param>
        public frmMain(string prefsFolder)
        {
            this.prefsFolder = prefsFolder;
            configIni = Path.Combine(prefsFolder, "config.ini");

            // This shuts up the error messages when running under a debugger

            Control.CheckForIllegalCrossThreadCalls = false;

            eq = new EQData();

            comm = new EQCommunications(eq,this);

            map = new EQMap();

            InitializeComponent();
            CreateMobSearchBoxes();
            CreateCharacterMenu();
            serverMenu = new ServerMenu(Restart, mnuIPAddress1, mnuIPAddress2, mnuIPAddress3, mnuIPAddress4, mnuIPAddress5);
            CreateMapLoader();
            CreateSettingMenu();
            layout = new WindowLayout(this, dockPanel);

            LogLib.maxLogLevel = LogLevel.DefaultMaxLevel;

            LoadPrefs(PrefsFile("prefs.xml"));

            LogLib.WriteLine("MySEQ Open Version: " + Version, LogLevel.Info);
            
            LogLib.WriteLine("Loaded Prefs.Xml", LogLevel.Info);

            SMTPSettings.Instance.Load(PrefsFile("myseq.xml"));
            DiscordSettings.Instance.Load(PrefsFile("discord.xml"));

            mapCon = mapPane.mapCon;
            
            // Set Map Window Options
            mapPane.DockAreas = ((DockAreas)(DockAreas.Document));
            mapPane.CloseButtonVisible = false;
            mapPane.TabText = "map_pane";
            
            LogLib.WriteLine("Creating SpawnList Window", LogLevel.Info);

            // Set Spawn List Window Options
            SpawnList.HideOnClose = true;
            SpawnList.TabText = "Spawn List";

            this.SpawnList.VisibleChanged += new System.EventHandler(SpawnList_VisibleChanged);

            LogLib.WriteLine("Creating SpawnTimerList Window", LogLevel.Info);

            // Set Spawn Timer Window Options
            SpawnTimerList.HideOnClose = true;
            SpawnTimerList.TabText = "Spawn Timer List";
            this.SpawnTimerList.VisibleChanged += new System.EventHandler(SpawnTimerList_VisibleChanged);
            
            LogLib.WriteLine("Creating GroundItemList Window", LogLevel.Info);

            // Set Ground Item Window Options
            this.GroundItemList.HideOnClose = true;
            this.GroundItemList.TabText = "Ground Items";
            
            this.GroundItemList.VisibleChanged += new System.EventHandler(GroundItemList_VisibleChanged);

            
            // [42!] Make all the components known to each other

            // TODO: use this to remove all the implicit interdependencies between the comps ("Parent"...)

            mapCon.SetComponents(this,mapPane,eq,map);

            mapPane.SetComponents(this,eq);

            SpawnList.SetComponents(eq,mapCon,mapPane,filters,this);

            SpawnTimerList.SetComponents(eq, mapCon, mapPane, filters, this);

            GroundItemList.SetComponents(eq, mapCon, mapPane, filters, this);

            map.SetComponents(mapCon,SpawnList,SpawnTimerList,GroundItemList,mapPane,eq);

            eq.mobsTimers.SetComponents(map);

            LogLib.WriteLine("Loading Position.Xml", LogLevel.Info);

            // Older versions kept the layout next to the program
            layout.LoadPanels(
                Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "positions.xml"),
                Path.Combine(prefsFolder, "positions.xml"));

            if (Settings.Instance.AlwaysOnTop)
            {
                this.TopMost = true;
                this.TopLevel = true;
            }

            AddSpawnListColumns();
            AddSpawnTimerListColumns();
            AddGroundItemListColumns();
            LoadSpawnListWidths(configIni);
            SetFonts();

            toolStripVersion.Text = Version;


            mapCon.SetInitialParams();

            eq.InitLookups();

            timPackets.Interval = Settings.Instance.UpdateDelay;

            // This is delay that stops emails and alert sounds right after zoning
            timDelayAlerts.Interval = 10000;

            // This is for processing timers, do it once per second.
            timProcessTimers.Interval = 1000;

            SetUpdateSteps();

            this.Text = BaseTitle;

            if (Settings.Instance.AutoConnect)
                Connect(false);

        }

        /// <summary>The path of a settings file. Older versions kept these next to the program.</summary>
        private string PrefsFile(string name)
        {
            string file = Path.Combine(prefsFolder, name);
            return File.Exists(file) ? file : name;
        }

        private void frmMain_Closing(object sender, CancelEventArgs e) 

        {

            if (Settings.Instance.SaveOnExit)
            {
                savePrefs();
            }

        }



        public void cmdCommand_Click(object sender, System.EventArgs e) 

        {

            if (connection == ConnectionState.Stopped) 

            {

                Connect(true);

            }

            else 

            {

                StopListening();

            }

        }

        public void NewMap()
        {
            if (map != null)
                map.NewMap();
        }

        public void SetCharSelection(string player_name)
        {
            characterMenu.Select(player_name);
        }

        public void SetTitle()
        {
            this.Text = BaseTitle;

            if (Settings.Instance.ShowZoneName && eq.zoneMap.longname.Length > 0 && eq.zoneMap.longname != "map_pane")

                this.Text += " - " + eq.zoneMap.longname; 

            if (Settings.Instance.ShowCharName && eq.playerinfo != null && eq.playerinfo.Name.Length > 1)

                this.Text += " - " + eq.playerinfo.Name;

        }

        public void LoadPrefs(string filename) 

        {

            //SetGridInterval();

            Settings.Instance.Load(filename);

            // Always want these off on starting up.

            Settings.Instance.CollectMobTrails = false;

            Settings.Instance.EmailAlerts = false;

            Settings.Instance.DiscordAlerts = false;

            Settings.Instance.DepthFilter = false;

            SetGridInterval();

            layout.RestoreWindow();

            if (Settings.Instance.TitleBar.ToString().Length > 0)

                BaseTitle = Settings.Instance.TitleBar;

            settingMenu.Update();
            UpdateConMenu();
            ShowDepthFilter();
            SetFollowOption(Settings.Instance.FollowOption);
            ShowListGridLines();
            if (!Settings.Instance.ShowListSearchBox)
                ShowListSearchBoxes();
            ShowBars();

            if (Settings.Instance.CurrentIPAddress == 0 && Settings.Instance.IPAddress1.Length > 0)

                Settings.Instance.CurrentIPAddress = 1;

            serverMenu.Update();

            
            eq.alerts.LoadSpawnInfo();

            // SpawnList

            SpawnList.listView.BackColor = Settings.Instance.ListBackColor;

            SpawnTimerList.listView.BackColor = Settings.Instance.ListBackColor;

            GroundItemList.listView.BackColor = Settings.Instance.ListBackColor;

            LogLib.maxLogLevel = Settings.Instance.MaxLogLevel;



            DataFolders.ReplaceMissing(AppDomain.CurrentDomain.BaseDirectory);

            DrawOpts = Settings.Instance.DrawOptions;

            timProcessTimers.Start();

        }

        private void AddSpawnListColumns()
        {
            SpawnList.ColumnsAdd("Name", Settings.Instance.c1w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Level", Settings.Instance.c2w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Class", Settings.Instance.c3w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Primary", Settings.Instance.c3w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Offhand", Settings.Instance.c3w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Race", Settings.Instance.c4w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Owner", Settings.Instance.c4w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Last Name", Settings.Instance.c5w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Type", Settings.Instance.c6w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Invis", Settings.Instance.c7w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Run Speed", Settings.Instance.c8w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("SpawnID", Settings.Instance.c9w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Spawn Time", Settings.Instance.c10w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("X", Settings.Instance.c11w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Y", Settings.Instance.c12w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Z", Settings.Instance.c13w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Distance", Settings.Instance.c14w, HorizontalAlignment.Left);
        }

        private void AddSpawnTimerListColumns()
        {
            SpawnTimerList.ColumnsAdd("Spawn Name", Settings.Instance.c1w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Remain", Settings.Instance.c10w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Interval", Settings.Instance.c10w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Zone", Settings.Instance.c10w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("X", Settings.Instance.c12w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Y", Settings.Instance.c11w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Z", Settings.Instance.c13w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Count", Settings.Instance.c9w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Spawn Time", Settings.Instance.c10w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Kill Time", Settings.Instance.c10w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Next Spawn", Settings.Instance.c10w, HorizontalAlignment.Left);
        }

        private void AddGroundItemListColumns()
        {
            GroundItemList.ColumnsAdd("Description", Settings.Instance.c1w, HorizontalAlignment.Left);
            GroundItemList.ColumnsAdd("Name", Settings.Instance.c1w, HorizontalAlignment.Left);
            GroundItemList.ColumnsAdd("Spawn Time", Settings.Instance.c10w, HorizontalAlignment.Left);
            GroundItemList.ColumnsAdd("X", Settings.Instance.c12w, HorizontalAlignment.Left);
            GroundItemList.ColumnsAdd("Y", Settings.Instance.c11w, HorizontalAlignment.Left);
            GroundItemList.ColumnsAdd("Z", Settings.Instance.c13w, HorizontalAlignment.Left);
        }

        private void SetFonts()
        {
            Settings s = Settings.Instance;

            try
            {
                foreach (ListViewPanel list in new[] { SpawnList, SpawnTimerList, GroundItemList })
                    list.listView.Font = new Font(s.ListFontName, s.ListFontSize, s.ListFontStyle);
            }
            catch (Exception ex) { LogLib.WriteLine("Error setting list font: ", ex); }

            try
            {
                mapCon.drawFont = new Font(s.MapLabelFontName, s.MapLabelFontSize, s.MapLabelFontStyle);
                mapCon.drawFont1 = new Font(s.MapLabelFontName, s.MapLabelFontSize * 0.9f, s.MapLabelFontStyle);
                mapCon.drawFont3 = new Font(s.MapLabelFontName, s.MapLabelFontSize * 1.1f, s.MapLabelFontStyle);
            }
            catch (Exception ex) { LogLib.WriteLine("Error setting map label font: ", ex); }

            try
            {
                mapCon.lblMobInfo.Font = new Font(s.TargetInfoFontName, s.TargetInfoFontSize, s.TargetInfoFontStyle);
                mapCon.lblGameClock.Font = new Font(s.TargetInfoFontName, s.TargetInfoFontSize, FontStyle.Bold);
            }
            catch (Exception ex) { LogLib.WriteLine("Error setting Target Info font: ", ex); }
        }

        // Kept in config.ini: adding a field to Settings stops existing prefs.xml files from loading.
        private void LoadSpawnListWidths(string configFile)
        {
            string saved = new IniFile(configFile).ReadValue("SpawnList", "ColumnWidths", "");
            string[] widths = saved.Split(',');
            for (int i = 0; i < widths.Length && i < SpawnList.listView.Columns.Count; i++)
                if (int.TryParse(widths[i], out int width) && width >= 0)
                    SpawnList.listView.Columns[i].Width = width;
        }

        private void SaveSpawnListWidths(string configFile)
        {
            var widths = SpawnList.listView.Columns.Cast<ColumnHeader>().Select(c => c.Width);
            new IniFile(configFile).WriteValue("SpawnList", "ColumnWidths", string.Join(",", widths));
        }

        public void savePrefs()
        {
            Directory.CreateDirectory(prefsFolder);

            SaveSpawnListWidths(configIni);

            layout.RememberWindow();

            Settings.Instance.Save(Path.Combine(prefsFolder, "prefs.xml"));
            SMTPSettings.Instance.Save(Path.Combine(prefsFolder, "myseq.xml"));
            DiscordSettings.Instance.Save(Path.Combine(prefsFolder, "discord.xml"));
            layout.SavePanels(Path.Combine(prefsFolder, "positions.xml"));

            // Old positions file - get rid of it, since we saved new one to application data folder
            File.Delete(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "positions.xml"));
        }

        /// <summary>Connects the menu items that turn a setting on or off.</summary>
        private void CreateSettingMenu()
        {
            settingMenu = new SettingMenu();

            // Panels and toolbars
            settingMenu.Add(nameof(Settings.ShowMobList), () => ShowPanel(SpawnList, Settings.Instance.ShowMobList), mnuShowSpawnList);
            settingMenu.Add(nameof(Settings.ShowMobListTimer), () => ShowPanel(SpawnTimerList, Settings.Instance.ShowMobListTimer), mnuShowSpawnListTimer);
            settingMenu.Add(nameof(Settings.ShowGroundItemList), () => ShowPanel(GroundItemList, Settings.Instance.ShowGroundItemList), mnuShowGroundItemList);
            settingMenu.Add(nameof(Settings.ShowListGridLines), ShowListGridLines, mnuShowListGridLines);
            settingMenu.Add(nameof(Settings.ShowListSearchBox), ShowListSearchBoxes, mnuShowListSearchBox);
            settingMenu.Add(nameof(Settings.ShowMenuBar), ShowBars, mnuViewMenuBar, mnuShowMenuBar);
            settingMenu.Add(nameof(Settings.ShowStatusBar), ShowBars, mnuViewStatusBar);
            settingMenu.Add(nameof(Settings.ShowToolBar), ShowBars, mnuViewDepthFilterBar);
            settingMenu.Add(nameof(Settings.AlwaysOnTop), () => TopMost = Settings.Instance.AlwaysOnTop, mnuAlwaysOnTop);

            // Which spawns are listed and drawn
            settingMenu.Add(nameof(Settings.ShowNPCs), comm.UpdateHidden, mnuShowNPCs);
            settingMenu.Add(nameof(Settings.ShowCorpses), comm.UpdateHidden, mnuShowCorpses);
            settingMenu.Add(nameof(Settings.ShowPCCorpses), comm.UpdateHidden, mnuShowPCCorpses);
            settingMenu.Add(nameof(Settings.ShowMyCorpse), comm.UpdateHidden, mnuShowMyCorpse);
            settingMenu.Add(nameof(Settings.ShowPlayers), comm.UpdateHidden, mnuShowPlayers);
            settingMenu.Add(nameof(Settings.ShowInvis), comm.UpdateHidden, mnuShowInvis);
            settingMenu.Add(nameof(Settings.ShowMounts), comm.UpdateHidden, mnuShowMounts);
            settingMenu.Add(nameof(Settings.ShowFamiliars), comm.UpdateHidden, mnuShowFamiliars);
            settingMenu.Add(nameof(Settings.ShowPets), comm.UpdateHidden, mnuShowPets);
            settingMenu.Add(nameof(Settings.ShowLookupText), comm.UpdateHidden, mnuShowLookupText);
            settingMenu.Add(nameof(Settings.ShowLookupNumber), comm.UpdateHidden, mnuShowLookupNumber);

            // The map
            settingMenu.Add(DrawOptions.GridLines, UpdateDrawOptions, mnuShowGridLines);
            settingMenu.Add(DrawOptions.SpawnTrails, UpdateDrawOptions, mnuShowMobTrails);
            settingMenu.Add(DrawOptions.ZoneText, UpdateDrawOptions, mnuShowZoneText, mnuShowZoneText2);
            settingMenu.Add(DrawOptions.SpawnTimers, UpdateDrawOptions, mnuShowSpawnPoints, mnuShowSpawnPoints2);
            settingMenu.Add(nameof(Settings.ShowLayer1), ReloadMap, mnuShowLayer1, mnuShowLayer21);
            settingMenu.Add(nameof(Settings.ShowLayer2), ReloadMap, mnuShowLayer2, mnuShowLayer22);
            settingMenu.Add(nameof(Settings.ShowLayer3), ReloadMap, mnuShowLayer3, mnuShowLayer23);
            settingMenu.Add(nameof(Settings.ForceDistinct), resetMapPens, mnuForceDistinct, mnuForceDistinct2);
            settingMenu.Add(nameof(Settings.ForceDistinctText), resetMapPens, mnuForceDistinctText, mnuForceDistinctText2);
            settingMenu.Add(nameof(Settings.UseDynamicAlpha), null, mnuDynamicAlpha, mnuDynamicAlpha2);
            settingMenu.Add(nameof(Settings.CollectMobTrails), RedrawMap, mnuCollectMobTrails);
            settingMenu.Add(nameof(Settings.ShowTargetInfo), RedrawMap, mnuShowTargetInfo, mnuShowTargetInfo2);
            settingMenu.Add(nameof(Settings.SmallTargetInfo), null, mnuSmallTargetInfo, mnuSmallTargetInfo2);
            settingMenu.Add(nameof(Settings.AutoSelectEQTarget), null, mnuAutoSelectEQTarget, mnuAutoSelectEQTarget2);
            settingMenu.Add(nameof(Settings.AutoExpand), null, mnuAutoExpand, mnuAutoExpand2);
            settingMenu.Add(nameof(Settings.KeepCentered), null, mnuKeepCentered, mnuKeepCentered2);
            settingMenu.Add(nameof(Settings.SpawnCountdown), null, mnuSpawnCountdown, mnuSpawnCountdown2);

            // Labels on the map
            settingMenu.Add(nameof(Settings.ShowPCNames), null, mnuShowPCNames, mnuShowPCNames2);
            settingMenu.Add(nameof(Settings.ShowNPCNames), null, mnuShowNPCNames, mnuShowNPCNames2);
            settingMenu.Add(nameof(Settings.ShowNPCCorpseNames), null, mnuShowNPCCorpseNames, mnuShowNPCCorpseNames2);
            settingMenu.Add(nameof(Settings.ShowPlayerCorpseNames), null, mnuShowPlayerCorpseNames, mnuShowPlayerCorpseNames2);
            settingMenu.Add(nameof(Settings.ShowPVP), null, mnuShowPVP, mnuShowPVP2);
            settingMenu.Add(nameof(Settings.ShowPVPLevel), null, mnuShowPVPLevel, mnuShowPVPLevel2);
            settingMenu.Add(nameof(Settings.ShowNPCLevels), null, mnuShowNPCLevels, mnuShowNPCLevels2);

            // What the depth filter applies to
            settingMenu.Add(nameof(Settings.FilterMapLines), null, mnuFilterMapLines, mnuFilterMapLines2);
            settingMenu.Add(nameof(Settings.FilterMapText), null, mnuFilterMapText, mnuFilterMapText2);
            settingMenu.Add(nameof(Settings.FilterNPCs), null, mnuFilterNPCs, mnuFilterNPCs2);
            settingMenu.Add(nameof(Settings.FilterPlayers), null, mnuFilterPlayers, mnuFilterPlayers2);
            settingMenu.Add(nameof(Settings.FilterSpawnPoints), null, mnuFilterSpawnPoints, mnuFilterSpawnPoints2);
            settingMenu.Add(nameof(Settings.FilterPlayerCorpses), null, mnuFilterPlayerCorpses, mnuFilterPlayerCorpses2);
            settingMenu.Add(nameof(Settings.FilterGroundItems), null, mnuFilterGroundItems, mnuFilterGroundItems2);
            settingMenu.Add(nameof(Settings.FilterNPCCorpses), null, mnuFilterNPCCorpses, mnuFilterNPCCorpses2);

            // Other
            settingMenu.Add(nameof(Settings.SaveSpawnLogs), null, mnuSaveSpawnLog);
            settingMenu.Add(nameof(Settings.AutoConnect), null, mnuAutoConnect);
        }

        private void ShowPanel(ListViewPanel panel, bool show)
        {
            if (show)
                panel.Show(dockPanel);
            else
                panel.Hide();
        }

        private void ShowListGridLines()
        {
            foreach (ListViewPanel list in new[] { SpawnList, SpawnTimerList, GroundItemList })
                list.listView.GridLines = Settings.Instance.ShowListGridLines;
        }

        private void ShowListSearchBoxes()
        {
            foreach (ListViewPanel list in new[] { SpawnList, SpawnTimerList, GroundItemList })
            {
                if (Settings.Instance.ShowListSearchBox)
                    list.ShowSearchBox();
                else
                    list.HideSearchBox();
            }
        }

        private void ShowBars()
        {
            mnuMainMenu.Visible = Settings.Instance.ShowMenuBar;
            statusBarStrip.Visible = Settings.Instance.ShowStatusBar;
            toolBarStrip.Visible = Settings.Instance.ShowToolBar;
        }

        private void UpdateDrawOptions()
        {
            DrawOpts = Settings.Instance.DrawOptions;
            RedrawMap();
        }

        private void RedrawMap() => mapCon?.Invalidate();

        private void CreateMapLoader()
        {
            maps = new MapLoader(map, eq);
            mapLabels = new MapLabels(eq, maps);
        }

        private void frmMain_Move(object sender, EventArgs e) 

        {

            if (WindowState == FormWindowState.Normal)

            {

                Settings.Instance.WindowsLocation = this.Location;

            }

        }

        private void frmMain_Resize(object sender, EventArgs e) 

        {

            if (WindowState == FormWindowState.Normal)

            {

                Settings.Instance.WindowsSize = this.Size;

            }

            Settings.Instance.WindowState = this.WindowState;

            if (mapCon != null)
                mapCon.ReAdjust();

        }

        public void checkMobs() 

        {
            
            eq.checkMobs(SpawnList, GroundItemList);

        }

        private void timPackets_Tick(object sender, System.EventArgs e) 

        {

            DrawOpts = Settings.Instance.DrawOptions;

            comm.Tick();
            mapCon.Tick();

        }

        private void timDelayPlay_Tick(object sender, System.EventArgs e)
        {
            // our alert sound/email delay interval has passed.
            eq.alerts.EnablePlayAlerts();
            timDelayAlerts.Stop();
        }

        private void timProcessTimers_Tick(object sender, System.EventArgs e)
        {
            // allow processing timers.
            ProcessSpawnTimer();

            if (!bIsRunning && mapCon != null)
                mapCon.Invalidate();
        }

        private void SpawnList_VisibleChanged(object sender, System.EventArgs e)

        {

            Settings.Instance.ShowMobList = SpawnList.Visible;

            this.mnuShowSpawnList.Checked = SpawnList.Visible;

        }

        private void SpawnTimerList_VisibleChanged(object sender, System.EventArgs e)

        {

            Settings.Instance.ShowMobListTimer = SpawnTimerList.Visible;

            this.mnuShowSpawnListTimer.Checked = SpawnTimerList.Visible;

        }

        private void GroundItemList_VisibleChanged(object sender, System.EventArgs e)
        {

            Settings.Instance.ShowGroundItemList = GroundItemList.Visible;

            this.mnuShowGroundItemList.Checked = GroundItemList.Visible;

        }



        #region ProcessProcessInfo

        private void ProcessProcessInfo(SPAWNINFO si)
        {
            if (si.SpawnID == 0)
            {
                if (comm != null)
                    comm.newProcessID = 0;
            }
            else
            {
                characterMenu.Add(new ProcessInfo((int)si.SpawnID, si.Name));
            }
        }

        #endregion



        #region ProccessMap

        public void ProcessMap(SPAWNINFO si)
        {
            try
            {
                string zone = si.Name.Trim();
                int end = zone.IndexOf('_');
                if (end > 0)
                    zone = zone.Substring(0, end);
                LogLib.WriteLine("Zone: " + zone + " (" + si.Name + ")", LogLevel.Info);

                curZone = zone.ToUpper();
                toolStripShortName.Text = curZone;
                mapPane.TabText = curZone.Length > 0
                    ? new IniFile(Path.Combine(Settings.Instance.CfgDir, "Zones.ini")).ReadValue("Zones", curZone, curZone.ToLower())
                    : "map_pane";

                // Turn off collecting mob trails anytime load a new map
                mnuCollectMobTrails.Checked = false;
                Settings.Instance.CollectMobTrails = false;

                // Start Delay for doing spawn alerts.  This stops sounds and emails.
                timDelayAlerts.Start();
                eq.alerts.DisablePlayAlerts();

                // The depth filter is off unless it was turned on in this zone before
                bool isZone = MapLoader.IsZone(zone);
                bool depthFilter = isZone && new IniFile(configIni).ReadValue("Zones", curZone, "") == "1";
                if (Settings.Instance.DepthFilter != depthFilter)
                    ToggleDepthFilter();

                eq.Zoning = !isZone;
                maps.LoadZone(zone);
                eq.zoneMap.longname = mapPane.TabText;

                filters.ClearArrays();
                filters.loadAlerts(zone);

                SetTitle();
            }
            catch (Exception ex) { LogLib.WriteLine("Error in ProcessMap(): ", ex); }
        }

        #endregion


        #region ProcessSpawnList

        public void ProcessSpawnList() 

        {

            eq.ProcessSpawnList(SpawnList);

        }

        #endregion

        #region ProcessGroundItemList

        public void ProcessGroundItemList()
        {

            eq.ProcessGroundItemList(GroundItemList);

        }

        #endregion

        #region ProcessSpawnTimer

        public void ProcessSpawnTimer() 

        {
            if (eq.mobsTimers.mobsTimer2.Count > 0)
                eq.mobsTimers.UpdateList(SpawnTimerList);

        }

        #endregion

        /*

                #region AddSpawnTimer

                private void AddSpawnTimer(SPAWNINFO si, DateTime dt) {

                    EQData eq = eq;

                    eq.AddSpawnTimer(si,dt);

                }

                #endregion

        */

        private void SetGridInterval() 

        {

            mnuGridInterval100.Checked = false;

            mnuGridInterval250.Checked = false;

            mnuGridInterval500.Checked = false;

            mnuGridInterval1000.Checked = false;

            if (Settings.Instance.GridInterval<=100)

                mnuGridInterval100.Checked = true;

            else if (Settings.Instance.GridInterval<=250)

                mnuGridInterval250.Checked = true;

            else if (Settings.Instance.GridInterval<=500)

                mnuGridInterval500.Checked = true;

            else

                mnuGridInterval1000.Checked = true;

        }

        private int GridInterval() 

        {

            if (mnuGridInterval100.Checked)

                return 100;

            else if (mnuGridInterval250.Checked)

                return 250;

            else if (mnuGridInterval500.Checked)

                return 500;

            else

                return 1000;

        }

        private void SyncMenuText(ToolStripMenuItem sourceMenu, ToolStripMenuItem targetMenu)

        {
            if (sourceMenu.DropDownItems.Count == targetMenu.DropDownItems.Count)

            {

                IEnumerator sourceEnum = sourceMenu.DropDown.Items.GetEnumerator();

                IEnumerator targetEnum = targetMenu.DropDown.Items.GetEnumerator();

                while (sourceEnum.MoveNext())

                {

                    targetEnum.MoveNext();

                    ToolStripMenuItem sMenuItem = (ToolStripMenuItem)sourceEnum.Current;

                    ToolStripMenuItem tMenuItem = (ToolStripMenuItem)targetEnum.Current;

                    tMenuItem.Text = sMenuItem.Text;

                }

            }

        }

        private void SyncMenu(ToolStripMenuItem sourceMenu, ToolStripMenuItem targetMenu)

        {

            foreach (ToolStripMenuItem sMenuItem in sourceMenu.DropDownItems)

            {

                foreach(ToolStripMenuItem tMenuItem in targetMenu.DropDownItems)

                {

                    if (tMenuItem.Text == sMenuItem.Text && tMenuItem.Text != "")

                    {

                        if (sMenuItem.Text == "Server Selection" || sMenuItem.Text == "Character Selection")

                        {

                            SyncMenuText(sMenuItem, tMenuItem);

                        }

                        if (sMenuItem.DropDown.Items.Count > 0)

                        {

                            SyncMenu(sMenuItem, tMenuItem);

                        }

                        tMenuItem.Checked = sMenuItem.Checked;

                        tMenuItem.Visible = sMenuItem.Visible;

                        break;

                    }

                }

            }

        }

        public void SetContextMenu(bool notground = true)
        {
            if (alertAddmobname.Length > 0)
            {
                this.ContextMenuStrip = this.mnuContextAddFilter;
                // set text for mob name in the top
                this.mnuMobName.Text = "'" + alertAddmobname + "'";
                this.mnuMobName.Enabled = true;
                this.mnuMobName.Visible = true;
                // dont add email alerts for ground items
                this.addZoneEmailAlertFilterToolStripMenuItem.Enabled = notground;
                this.mnuAddMapLabel.Enabled = maps.LabelFile.Length > 0;

            }
            else
            {
                // Set the default context menu, since we don't have a proper name to work with
                this.ContextMenuStrip = this.mnuContext;
                if (eq.zoneMap.longname.Length > 0 && eq.playerinfo != null && eq.playerinfo.Name.Length > 0)
                {
                    addMapTextToolStripMenuItem.Enabled = true;
                }
                else
                {
                    addMapTextToolStripMenuItem.Enabled = false;
                }
                if (Settings.Instance.ShowMenuBar)
                {
                    this.mnuShowMenuBar.Visible = false;
                }
                else
                {
                    this.mnuShowMenuBar.Visible = true;
                }
            }
        }

        private void mnuOpenMap_Click(object sender, System.EventArgs e) 

        {

            openFileDialog.InitialDirectory = Settings.Instance.MapDir;

            openFileDialog.Filter = "Map Files (*.map;*.txt)|*.map;*.txt|All Files (*.*)|*.*";

            openFileDialog.FilterIndex = 1;

            if (openFileDialog.ShowDialog() == DialogResult.OK) 

            {
                string zone = maps.OpenFile(openFileDialog.FileName);

                SetTitle();

                toolStripShortName.Text = zone.ToUpper();

                mapPane.TabText = zone.ToLower();

                curZone = zone.ToUpper();

            }

        }   

        private void mnuSaveMobs_Click(object sender, System.EventArgs e) 

        {

            eq.SaveMobs();

        }

        private void mnuSavePrefs_Click(object sender, System.EventArgs e) 

        {

            savePrefs();

        }

        private void mnuExit_Click(object sender, System.EventArgs e) 

        {

            StopListening();

            this.Close();

            Application.Exit();

        } 

        private void mnuOptions_Click(object sender, System.EventArgs e)
        {
            using (frmOptions options = new frmOptions())
            {
                options.LoadSettings();

                if (options.ShowDialog() != DialogResult.Cancel)
                {
                    ApplyOptions(options);
                }
                else
                {
                    options.UndoChanges();
                    mapCon?.Invalidate();
                }
            }
        }

        /// <summary>Saves what was chosen in the options window and updates everything that uses it.</summary>
        private void ApplyOptions(frmOptions options)
        {
            int updateDelay = Settings.Instance.UpdateDelay;
            bool corpseAlerts = Settings.Instance.CorpseAlerts;
            Color backColor = Settings.Instance.BackColor;
            Color borderColor = Settings.Instance.PCBorderColor;
            int fadedLines = Settings.Instance.FadedLines;

            options.SaveSettings();

            if (Settings.Instance.UpdateDelay != updateDelay)
            {
                timPackets.Interval = Settings.Instance.UpdateDelay;
                SetUpdateSteps();
            }

            if (Settings.Instance.CorpseAlerts != corpseAlerts)
                reloadAlertFiles();

            if (Settings.Instance.BackColor != backColor || Settings.Instance.FadedLines != fadedLines)
                resetMapPens();

            if (Settings.Instance.PCBorderColor != borderColor && mapCon != null)
                mapCon.UpdatePCBorder();

            SpawnList.listView.BackColor = Settings.Instance.ListBackColor;
            SpawnTimerList.listView.BackColor = Settings.Instance.ListBackColor;
            GroundItemList.listView.BackColor = Settings.Instance.ListBackColor;

            if (Settings.Instance.TitleBar.ToString().Length > 0)
                BaseTitle = Settings.Instance.TitleBar;

            DrawOpts = Settings.Instance.DrawOptions;
            settingMenu.Update();
            serverMenu.Update();
            if (eq != null)
                eq.alerts.LoadSpawnInfo();
            SetTitle();
            savePrefs();
            if (mapCon != null)
                mapCon.Invalidate();
        }

        private void mnuRefreshSpawnList_Click(object sender, System.EventArgs e) 

        {
            // Alerts come back on when the delay ends.
            timDelayAlerts.Start();

            eq.alerts.DisablePlayAlerts();

            eq.mobsTimers.ResetTimers();

            map.ClearMap();

            eq.mobsTimers.LoadTimers();

        }

        private void mnuDepthFilter_Click(object sender, System.EventArgs e)
        {
            ToggleDepthFilter();

            if (!MapLoader.IsZone(curZone))
                return;

            try
            {
                // Remember the choice for this zone
                Directory.CreateDirectory(Path.GetDirectoryName(configIni));
                new IniFile(configIni).WriteValue("Zones", curZone, Settings.Instance.DepthFilter ? "1" : "0");
            }
            catch (Exception ex) { LogLib.WriteLine("Error writing depth filter setting to ini file: ", ex); }
        }

        private void ToggleDepthFilter()
        {
            Settings.Instance.DepthFilter = !Settings.Instance.DepthFilter;
            ShowDepthFilter();
        }

        private void ShowDepthFilter()
        {
            bool on = Settings.Instance.DepthFilter;

            mnuDepthFilter.Checked = mnuDepthFilter2.Checked = toolStripDepthFilterButton.Checked = on;
            toolStripDepthFilterButton.Image = on ? Properties.Resources.ExpandSpaceHS : Properties.Resources.ShrinkSpaceHS;

            foreach (ToolStripItem item in new ToolStripItem[]
            {
                toolStripZNegUp, toolStripZNeg, toolStripZNegDown, toolStripZOffsetLabel, toolStripZPosDown,
                toolStripZPosUp, toolStripZPos, toolStripZPosLabel, toolStripResetDepthFilter
            })
                item.Enabled = on;
        }

        private void mnuGridInterval_Click(object sender, System.EventArgs e) 

        {

            mnuGridInterval100.Checked = sender.Equals(mnuGridInterval100);

            mnuGridInterval250.Checked = sender.Equals(mnuGridInterval250);

            mnuGridInterval500.Checked = sender.Equals(mnuGridInterval500);

            mnuGridInterval1000.Checked = sender.Equals(mnuGridInterval1000);

            Settings.Instance.GridInterval = GridInterval();

            if (mapCon != null)

                mapCon.Invalidate();

        }

        private void mnuGridColor_Click(object sender, System.EventArgs e) 

        {

            if(colorPicker.ShowDialog() != DialogResult.Cancel) 

            {

                if (Settings.Instance.GridColor != colorPicker.Color)

                {
                    Settings.Instance.GridColor = colorPicker.Color;

                    if (mapCon != null)

                        mapCon.Invalidate();
                }

            }

        }

        private void mnuBackgroungColor_Click(object sender, System.EventArgs e) 

        {

            if(colorPicker.ShowDialog() != DialogResult.Cancel) 

            {
                if (colorPicker.Color != Settings.Instance.BackColor)
                {

                    Settings.Instance.BackColor = colorPicker.Color;

                    resetMapPens();

                }

            }

        }

        private void SetFollowOption(FollowOption NewFollowOption)

        {

            Settings.Instance.FollowOption = NewFollowOption;

            if (NewFollowOption == FollowOption.None)
            {
                this.mnuFollowNone.Image = global::myseq.Properties.Resources.BlackX;
                this.mnuFollowNone2.Image = global::myseq.Properties.Resources.BlackX;
            }
            else
            {
                this.mnuFollowNone.Image = null;
                this.mnuFollowNone2.Image = null;
            }
            if (NewFollowOption == FollowOption.Player)
            {
                this.mnuFollowPlayer.Image = global::myseq.Properties.Resources.BlackX;
                this.mnuFollowPlayer2.Image = global::myseq.Properties.Resources.BlackX;
            }
            else
            {
                this.mnuFollowPlayer.Image = null;
                this.mnuFollowPlayer2.Image = null;
            }
            if (NewFollowOption == FollowOption.Target)
            {
                this.mnuFollowTarget.Image = global::myseq.Properties.Resources.BlackX;
                this.mnuFollowTarget2.Image = global::myseq.Properties.Resources.BlackX;
            }
            else
            {
                this.mnuFollowTarget.Image = null;
                this.mnuFollowTarget2.Image = null;
            }
            switch (NewFollowOption)

            {

                case FollowOption.None:

                    toolStripCoPStatus.Text = "";

                    break;

                case FollowOption.Player:

                    toolStripCoPStatus.Text = "CoP";

                    mapPane.offsetx.Value = 0;

                    mapPane.offsety.Value = 0;

                    break;

                case FollowOption.Target:

                    toolStripCoPStatus.Text = "CoT";

                    mapPane.offsetx.Value = 0;

                    mapPane.offsety.Value = 0;

                    break;

            }

        }

        private void mnuFollowNone_Click(object sender, System.EventArgs e)

        {

            SetFollowOption(FollowOption.None);

        }

        private void mnuFollowPlayer_Click(object sender, System.EventArgs e) 

        {

            SetFollowOption(FollowOption.Player);

        }

        private void mnuFollowTarget_Click(object sender, System.EventArgs e)

        {

            SetFollowOption(FollowOption.Target);

        }

        private void mnuReloadAlerts_Click(object sender, System.EventArgs e) 

        {
            if (bIsRunning == false)

                return;

            filters.ClearArrays();

            filters.loadAlerts(curZone);

            timDelayAlerts.Start();

            eq.alerts.DisablePlayAlerts();

            eq.mobsTimers.ResetTimers();
            if (map != null)
                map.ClearMap();

            eq.mobsTimers.LoadTimers();

        }   

        private void mnuAddEditAlerts_Click(object sender, System.EventArgs e) 

        {

            filters.editAlertFile(curZone);

        }

        /// <summary>Asks for a font. Returns null when it was cancelled.</summary>
        private Font ChooseFont(Font current)
        {
            fontDialog1.Font = current;
            fontDialog1.ShowApply = true;
            return fontDialog1.ShowDialog() == DialogResult.Cancel ? null : fontDialog1.Font;
        }

        private void mnuSpawnListFont_Click(object sender, EventArgs e)
        {
            Font font = ChooseFont(SpawnList.listView.Font);
            if (font == null)
                return;

            Settings.Instance.ListFontName = font.FontFamily.Name;
            Settings.Instance.ListFontSize = font.Size;
            Settings.Instance.ListFontStyle = font.Style;
            SetFonts();
            reloadAlertFiles();
        }

        private void mnuAbout_Click(object sender, System.EventArgs e) 

        {

            AboutDlg ab = new AboutDlg();
            this.TopMost = false;
            ab.ShowDialog();
            this.TopMost = mnuAlwaysOnTop.Checked;

        }

        private void mnuListColor_Click(object sender, System.EventArgs e) 

        {

            if(colorPicker.ShowDialog() != DialogResult.Cancel) 

            {

                Settings.Instance.ListBackColor = colorPicker.Color;

                SpawnList.listView.BackColor = Settings.Instance.ListBackColor;

                SpawnTimerList.listView.BackColor = Settings.Instance.ListBackColor;

                GroundItemList.listView.BackColor = Settings.Instance.ListBackColor;

            }

        }

        private void mnuGlobalAlerts_Click(object sender, System.EventArgs e) 

        {

            filters.editAlertFile("global");

        }

        private void mnuTargetInfoFont_Click(object sender, EventArgs e)
        {
            Font font = ChooseFont(mapCon.lblMobInfo.Font);
            if (font == null)
                return;

            Settings.Instance.TargetInfoFontName = font.FontFamily.Name;
            Settings.Instance.TargetInfoFontSize = font.Size;
            Settings.Instance.TargetInfoFontStyle = font.Style;
            SetFonts();
        }

        private void Restart()
        {
            StopListening();
            Connect(true);
        }

        private void mnuCharRefresh_Click(object sender, System.EventArgs e)
        {
            characterMenu.Clear();
            characterMenu.HideAll();
            comm.CharRefresh();
        }

        public void ReAdjust()
        {
            if (mapCon !=null)
                mapCon.ReAdjust();
        }

        private void CreateCharacterMenu()
        {
            characterMenu = new CharacterMenu(comm, mnuChar1, mnuChar2, mnuChar3, mnuChar4, mnuChar5, mnuChar6,
                mnuChar7, mnuChar8, mnuChar9, mnuChar10, mnuChar11, mnuChar12);
        }

        /// <summary>True while a text or drop-down box on the toolbar has the focus.</summary>
        public bool IsTypingOnToolbar()
        {
            return toolBarStrip.Items.OfType<ToolStripControlHost>().Any(box => box.Focused);
        }

        private void CreateMobSearchBoxes()
        {
            Action focusMap = () => mapCon?.Focus();
            mobSearchBoxes = new[]
            {
                new MobSearchBox(0, toolStripLookupBox, toolStripResetLookup, toolStripCheckLookup, eq, focusMap),
                new MobSearchBox(1, toolStripLookupBox1, toolStripResetLookup1, toolStripCheckLookup1, eq, focusMap),
                new MobSearchBox(2, toolStripLookupBox2, toolStripResetLookup2, toolStripCheckLookup2, eq, focusMap),
                new MobSearchBox(3, toolStripLookupBox3, toolStripResetLookup3, toolStripCheckLookup3, eq, focusMap),
                new MobSearchBox(4, toolStripLookupBox4, toolStripResetLookup4, toolStripCheckLookup4, eq, focusMap),
                new MobSearchBox(5, toolStripLookupBox5, toolStripResetLookup5, toolStripCheckLookup5, eq, focusMap)
            };
        }

        public void reloadAlertFiles()

        {

            filters.ClearArrays();

            filters.loadAlerts(curZone);

            timDelayAlerts.Start();

            eq.alerts.DisablePlayAlerts();

            eq.mobsTimers.ResetTimers();

            map.ClearMap();

            eq.mobsTimers.LoadTimers();

            foreach (MobSearchBox box in mobSearchBoxes)
                box.SearchAgain();
        }

        public void resetMapPens()
        {
            eq.zoneMap.CalculateMapLinePens();

            if (mapCon != null)

            {
                mapCon.SetDistinctPens();

                mapCon.Invalidate();
            }

        }

        public void ProcessPacket(SPAWNINFO si, bool update_hidden)

        {

            // SPAWN  // si.flags == 0  

            // Target // si.flags == 1

            //  MAP   // si.flags == 4                      

            // GROUND // si.flags == 5  

            //ProcInfo// si.flags == 6

            //World//    si.flags == 8

            // PLAYER // si.flags == 253                

            switch (si.flags) 

            {

                case SPAWNINFO.PacketType.Zone:

                    ProcessMap(si);

                    break;

                case SPAWNINFO.PacketType.Player:

                    eq.ProcessPlayer(si, this);

                    break;

                case SPAWNINFO.PacketType.GroundItem:

                    eq.ProcessGroundItems(si,filters,GroundItemList);

                    break;

                case SPAWNINFO.PacketType.Target:

                    eq.ProcessTarget(si);

                    break;

                case SPAWNINFO.PacketType.World:

                    eq.ProcessWorld(si);

                    break;

                case SPAWNINFO.PacketType.Spawn:

                    eq.spawnProcessor.ProcessSpawns(si,this,SpawnList,filters,mapPane,reHelper, update_hidden);

                    break;

                case SPAWNINFO.PacketType.GetProcessInfo:

                    ProcessProcessInfo(si);

                    if (eq.playerinfo != null && eq.playerinfo.Name.Length > 1)
                        SetCharSelection(eq.playerinfo.Name.ToString());

                    break;

                default:

                    this.Text = "Unknown Packet Type: " + si.flags.ToString();

                    break;

            }          

        }



        private void mnuMapLabelsFont_Click(object sender, EventArgs e)
        {
            Font font = ChooseFont(mapCon.drawFont);
            if (font == null)
                return;

            Settings.Instance.MapLabelFontName = font.FontFamily.Name;
            Settings.Instance.MapLabelFontSize = font.Size;
            Settings.Instance.MapLabelFontStyle = font.Style;
            SetFonts();
        }

        private void mnuClearSavedTimers_Click(object sender, EventArgs e)

        {

            // Clear Saved Spawn Timers

            eq.mobsTimers.ClearSavedTimers();

            SpawnTimerList.listView.BeginUpdate();

            SpawnTimerList.listView.Items.Clear();

            SpawnTimerList.listView.EndUpdate();

            eq.SpawnX = -1.0f;

            eq.SpawnY = -1.0f;

            map.ClearMap();

        }



        private void mnuGridLabelColor_Click(object sender, EventArgs e)

        {

            if (colorPicker.ShowDialog() != DialogResult.Cancel)

            {

                Settings.Instance.GridLabelColor = colorPicker.Color;

                if (mapCon != null)

                    mapCon.Invalidate();

            }

        }

        public void addMapText(string textToAdd) => mapLabels.Add(textToAdd, alertX, alertY, alertZ);

        /// <summary>Asks for a name. Returns true and changes the name when one is entered.</summary>
        public bool dialogBox(string titleText, string labelText, ref string name)

        {

            frmDialogBox dlgBox = new frmDialogBox();

            dlgBox.dlgTitle = titleText;

            dlgBox.dlgLabel = labelText;

            dlgBox.dlgTextBox = name;

            dlgBox.TopMost = true;

            if (dlgBox.ShowDialog() == DialogResult.OK)

            {

                if (dlgBox.dlgTextBox.Length > 0)

                {

                    name = dlgBox.dlgTextBox;

                    return true;

                }

                else

                    return false;

            }

            else

            {

                return false;

            }

        }



        private void mnuSaveAlerts_Click(object sender, EventArgs e)

        {

            filters.writeAlertFile(curZone);

            filters.writeAlertFile("global");

        }



        private void mnuMapReset_Click(object sender, EventArgs e)

        {

            mapCon.MapReset();

        }


        private void ReloadMap()
        {
            // Loading a map clears the spawns. Without this, all mobs that are up would alert again.
            eq.alerts.DisablePlayAlerts();
            timDelayAlerts.Stop();
            if (bIsRunning)
                timDelayAlerts.Start();

            maps.Reload();
            SetTitle();
        }

        private void mnuCon_Click(object sender, EventArgs e)
        {
            Settings.Instance.SoDCon = sender == mnuConSoD;
            Settings.Instance.SoFCon = sender == mnuConSoF;
            Settings.Instance.DefaultCon = sender == mnuConDefault;
            UpdateConMenu();

            eq.fillConColors(this);
            eq.UpdateMobListColors();
        }

        private void UpdateConMenu()
        {
            mnuConSoD.Checked = Settings.Instance.SoDCon;
            mnuConSoF.Checked = Settings.Instance.SoFCon;
            mnuConDefault.Checked = Settings.Instance.DefaultCon;
        }

        private void mnuAddHuntFilter_Click(object sender, EventArgs e)
        {
            if (dialogBox("Add to Zone Hunt Filters", "Add name to Hunt list:", ref alertAddmobname))
            {

                filters.AddToAlerts(filters.hunt, alertAddmobname);

                filters.writeAlertFile(curZone);

                reloadAlertFiles();

            }
        }

        private void mnuAddCautionFilter_Click(object sender, EventArgs e)
        {
            if (dialogBox("Add to Zone Caution Filters", "Add name to Caution list:", ref alertAddmobname))
            {

                filters.AddToAlerts(filters.caution, alertAddmobname);

                filters.writeAlertFile(curZone);

                reloadAlertFiles();

            }
        }

        private void mnuAddDangerFilter_Click(object sender, EventArgs e)
        {
            if (dialogBox("Add to Zone Danger Alert Filters", "Add name to Danger list:", ref alertAddmobname))
            {

                filters.AddToAlerts(filters.danger, alertAddmobname);

                filters.writeAlertFile(curZone);

                reloadAlertFiles();

            }
        }

        private void mnuAddAlertFilter_Click(object sender, EventArgs e)
        {
            if (dialogBox("Add to Zone Rare Alert Filters", "Add name to Rare list:", ref alertAddmobname))
            {

                filters.AddToAlerts(filters.alert, alertAddmobname);

                filters.writeAlertFile(curZone);

                reloadAlertFiles();

            }
        }

        private void mnuSearchAllakhazam_Click(object sender, EventArgs e)
        {
            string searchname = Regex.Replace(alertAddmobname.Replace("_", " "), "[0-9#]", "").Trim();

            if (searchname.Length > 0)
            {

                string searchURL = String.Format(Settings.Instance.SearchString, searchname);

                System.Diagnostics.Process.Start(searchURL);

            }
        }

        private void menuItem5_Click(object sender, EventArgs e)
        {
            this.addMapText("Testing");
        }

        private void toolStripScale_TextUpdate(object sender, EventArgs e)
        {
            string Str = this.toolStripScale.Text.Trim();
            Str = Str.Replace("%", "");

            double Num;
            bool validnum = false;
            if (Str.Length > 0)
            {
                bool isNum = double.TryParse(Str, out Num);

                if (isNum)
                {
                    if (Num < 1 || Num > (double)mapPane.scale.Maximum)
                        validnum = false;
                    else
                        validnum = true;
                }  
            }


            if (!validnum)
            {
                toolStripScale.Text = String.Format("{0:0.0%}", mapPane.scale.Value / 100);
                MessageBox.Show(String.Format("Enter a number between {0} and {1}", mapPane.scale.Minimum, mapPane.scale.Maximum), "Invalid Value Entered.");
            }

        }

        private void toolStripScale_Leave(object sender, EventArgs e)
        {
            string Str = this.toolStripScale.Text.Trim();
            Str = Str.Replace("%", "");

            double Num;
            bool validnum = false;
            if (Str.Length > 0)
            {
                bool isNum = double.TryParse(Str, out Num);

                if (isNum)
                {
                    if (Num >= (double)mapPane.scale.Minimum && Num <= (double)mapPane.scale.Maximum)
                    {
                        mapPane.scale.Value = (decimal)Num;
                        validnum = true;
                    } else

                        validnum = false;
                }
            }

            if (!validnum)
            {
                toolStripScale.Text = String.Format("{0:0.0%}", mapPane.scale.Value / 100);
                MessageBox.Show(String.Format("Enter a number between {0} and {1}", mapPane.scale.Minimum, mapPane.scale.Maximum), "Invalid Value Entered.");
            } else
                toolStripScale.Text = String.Format("{0:0.0%}", mapPane.scale.Value / 100);
        }

        private void toolStripZoomIn_Click(object sender, EventArgs e)
        {
            decimal current_val = mapPane.scale.Value;
            if (current_val < 100) {
                current_val += 10;
                if (current_val > 100)
                    current_val = 100;
            } else if (current_val < 200) {
                current_val += 25;
                if (current_val > 200)
                    current_val = 200;
            } else if (current_val < 300) {
                current_val += 25;
                if (current_val > 300)
                    current_val = 300;
            } else if (current_val < 500) {
                current_val += 50;
                if (current_val > 500)
                    current_val = 500;
            } else {
                current_val += 100;
            }

            if (current_val >= mapPane.scale.Minimum && current_val <= mapPane.scale.Maximum)
                mapPane.scale.Value = current_val;
        }

        private void toolStripZoomOut_Click(object sender, EventArgs e)
        {
            decimal current_val = mapPane.scale.Value;
            if (current_val <= 100)
            {
                current_val -= 10;
                if (current_val < 10)
                    current_val = 10;
            }
            else if (current_val <= 200)
            {
                current_val -= 25;
                if (current_val < 100)
                    current_val = 100;
            }
            else if (current_val <= 300)
            {
                current_val -= 25;
                if (current_val <= 200)
                    current_val = 200;
            }
            else if (current_val <= 400)
            {
                current_val -= 25;
                if (current_val < 300)
                    current_val = 300;
            }
            else if (current_val <= 500)
            {
                current_val -= 25;
                if (current_val < 400)
                    current_val = 400;
            }
            else
            {
                current_val -= 100;
            }

            if (current_val >= mapPane.scale.Minimum && current_val <= mapPane.scale.Maximum)
                mapPane.scale.Value = current_val;
        }

        private void toolStripZPos_TextChanged(object sender, EventArgs e)
        {
            // validate that text is a usable number
            // allow a value of 0 to 3500
            string Str = this.toolStripZPos.Text.Trim();
            
            double Num;
            bool validnum = true;
            if (Str.Length > 0)
            {
                bool isNum = double.TryParse(Str, out Num);
                validnum = false;
                if (isNum)
                {
                    if (Num < 0 || Num > 3500)
                        validnum = false;
                    else
                        validnum = true;
                }
                if (Str.Length == 1 & Str == ".")
                    validnum = true;
            }
            if (!validnum)
            {
                toolStripZPos.Text = String.Format("{0:0.0}",mapPane.filterzpos.Value);
                MessageBox.Show("Enter a number between 0 and 3500", "Invalid Z-Pos Value Entered.");
            }


        }

        private void toolStripZPosUp_Click(object sender, EventArgs e)
        {
            decimal current_val = mapPane.filterzpos.Value;
            current_val += 5;
            if (current_val > mapPane.filterzpos.Maximum)
                current_val = mapPane.filterzpos.Maximum;
            mapPane.filterzpos.Value = current_val;
            toolStripZPos.Text = String.Format("{0:0.0}",current_val);
        }

        private void toolStripZPosDown_Click(object sender, EventArgs e)
        {
            decimal current_val = mapPane.filterzpos.Value;
            current_val -= 5;
            if (current_val < mapPane.filterzpos.Minimum)
                current_val = mapPane.filterzpos.Minimum;
            mapPane.filterzpos.Value = current_val;
            toolStripZPos.Text = String.Format("{0:0.0}", current_val);
        }

        private void toolStripZNegDown_Click(object sender, EventArgs e)
        {
            decimal current_val = mapPane.filterzneg.Value;
            current_val -= 5;
            if (current_val < mapPane.filterzneg.Minimum)
                current_val = mapPane.filterzneg.Minimum;
            mapPane.filterzneg.Value = current_val;
            toolStripZNeg.Text = String.Format("{0:0.0}", current_val);
        }

        private void toolStripZNegUp_Click(object sender, EventArgs e)
        {
            decimal current_val = mapPane.filterzneg.Value;
            current_val += 5;
            if (current_val > mapPane.filterzneg.Maximum)
                current_val = mapPane.filterzneg.Maximum;
            mapPane.filterzneg.Value = current_val;
            toolStripZNeg.Text = String.Format("{0:0.0}", current_val);
        }

        private void toolStripResetDepthFilter_Click(object sender, EventArgs e)
        {
            mapPane.filterzneg.Value = 75;
            mapPane.filterzpos.Value = 75;
            toolStripZNeg.Text = String.Format("{0:0.0}", 75);
            toolStripZPos.Text = String.Format("{0:0.0}", 75);
        }

        private void toolStripZPos_Leave(object sender, EventArgs e)
        {
            // update Z-Pos value
            string Str = this.toolStripZPos.Text.Trim();
            bool validnum = false;
            double Num;
            if (Str.Length > 0)
            {
                bool isNum = double.TryParse(Str, out Num);
                if (isNum)
                {
                    if (Num >= 0 && Num <= 3500)
                    {
                        decimal z_pos = (decimal)Num;
                        mapPane.filterzpos.Value = z_pos;
                        validnum = true;
                    }
                }
            }
            if (!validnum)
                toolStripZPos.Text = String.Format("{0:0.0}", mapPane.filterzpos.Value);
        }

        private void toolStripZNeg_TextChanged(object sender, EventArgs e)
        {
            // validate that text is a usable number
            // allow a value of 0 to 3500
            string Str = this.toolStripZNeg.Text.Trim();

            double Num;
            bool validnum = true;
            if (Str.Length > 0)
            {
                bool isNum = double.TryParse(Str, out Num);
                validnum = false;
                if (isNum)
                {
                    if (Num < 0 || Num > 3500)
                        validnum = false;
                    else
                        validnum = true;
                }
                if (Str.Length == 1 & Str == ".")
                    validnum = true;
            }
            if (!validnum)
            {
                toolStripZNeg.Text = String.Format("{0:0.0}", mapPane.filterzneg.Value);
                MessageBox.Show("Enter a number between 0 and 3500", "Invalid Z-Neg Value Entered.");
            }
        }

        private void toolStripZNeg_Leave(object sender, EventArgs e)
        {
            // update Z-Pos value
            string Str = this.toolStripZNeg.Text.Trim();
            bool validnum = false;
            double Num;
            if (Str.Length > 0)
            {
                bool isNum = double.TryParse(Str, out Num);
                if (isNum)
                {
                    if (Num >= 0 && Num <= 3500)
                    {
                        decimal z_neg = (decimal)Num;
                        mapPane.filterzneg.Value = z_neg;
                        validnum = true;
                    }
                }
            }
            if (!validnum)
                toolStripZNeg.Text = String.Format("{0:0.0}", mapPane.filterzneg.Value);
        }

        private void mnuAddMapLabel_Click(object sender, EventArgs e)
        {
            this.addMapText(alertAddmobname);
        }

        private void toolStripScale_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                string Str = this.toolStripScale.Text.Trim();
                Str = Str.Replace("%", "");

                double Num;

                if (Str.Length > 0)
                {
                    bool isNum = double.TryParse(Str, out Num);

                    if (isNum)
                    {
                        if (Num >= (double)mapPane.scale.Minimum && Num <= (double)mapPane.scale.Maximum)
                            mapPane.scale.Value = (decimal)Num;
                    }
                }
                this.toolStripScale.Focus();

                e.Handled = true;

            }
        }

        private void SetUpdateSteps()
        {
            int update_steps = 1000 / Settings.Instance.UpdateDelay + 1;
            if (update_steps < 3)
                update_steps = 3;

            int update_ticks = 250 / Settings.Instance.UpdateDelay;
            if (update_ticks < 1)
                update_ticks = 1;

            mapCon.UpdateSteps = update_steps;
            mapCon.UpdateTicks = update_ticks;
        }

        private void addMapTextToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // add map text, to where the player is currently located
            if (eq.zoneMap.longname.Length > 0)
            {
                if (eq.playerinfo != null && eq.playerinfo.Name.Length > 0)
                {
                    alertX = eq.playerinfo.X;
                    alertY = eq.playerinfo.Y;
                    alertZ = eq.playerinfo.Z;
                    addMapText("Text to Add");
                }
            }
        }
        private void toolStripScale_DropDownClosed(object sender, EventArgs e)
        {
            string Str = this.toolStripScale.SelectedItem.ToString();
            Str = Str.Replace("%", "");
            
            double Num;

            if (Str.Length > 0)
            {
                bool isNum = double.TryParse(Str, out Num);

                if (isNum)
                {
                    if (Num >= (double)mapPane.scale.Minimum && Num <= (double)mapPane.scale.Maximum)
                    {
                        mapPane.scale.Value = (decimal)Num;
                    }
                }
            }
        }

        private void addZoneEmailAlertFilterToolStripMenuItem_Click(object sender, EventArgs e)
        {

            if (dialogBox("Add to Zone Email Alert Filters", "Add name to Email list:", ref alertAddmobname))
            {

                filters.AddToAlerts(filters.emailAlert, alertAddmobname);

                filters.writeAlertFile(curZone);

                reloadAlertFiles();

            }
        }

        private void toolStripEmailAlerts_Click(object sender, EventArgs e)
        {
            if (Settings.Instance.EmailAlerts == true)
            {
                // turn off alerts
                Settings.Instance.EmailAlerts = false;
            }
            else
            {
                // trying to turn on alerts.  Check if To and From emails set.
                if (SMTPSettings.Instance.FromEmail == string.Empty || SMTPSettings.Instance.ToEmail == string.Empty || SMTPSettings.Instance.SmtpServer == string.Empty)
                {
                    MessageBox.Show("Set Email Settings on the SMTP tab in the\r\nOptions Dialog before enabling email alerts.", "Initial Email Settings", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    return;
                }
                if (SMTPSettings.Instance.UseNetworkCredentials == true || (SMTPSettings.Instance.SmtpUsername.ToString().Length > 0 && SMTPSettings.Instance.SmtpPassword.ToString().Length > 0))
                {
                    // Check if we can resolve the host
                    IPHostEntry host;
                    try { host = Dns.GetHostEntry(SMTPSettings.Instance.SmtpServer.ToString()); }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error resolving SMTP Server Address\r\n\r\n" + SMTPSettings.Instance.SmtpServer.ToString() + "\r\n\r\n" + ex.Message, "Error Resolving SMTP Server Address", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    // Using network credentials, so no login prompt needed
                    Settings.Instance.EmailAlerts = !Settings.Instance.EmailAlerts;
                }
                else
                {
                    // we got here, so everything must be filled out
                    IPHostEntry host;
                    try { host = Dns.GetHostEntry(SMTPSettings.Instance.SmtpServer.ToString()); }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error resolving SMTP Server Address\r\n\r\n" + SMTPSettings.Instance.SmtpServer.ToString() + "\r\n\r\n" + ex.Message, "Error Resolving SMTP Server Address", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    // Pop up username/password login screen for email
                    frmLogin f4 = new frmLogin();
                    f4.StartPosition = FormStartPosition.CenterScreen;
                    // the validation in the ShowDialog, will turn on alerts if passes and ok pushed.
                    f4.ShowDialog();
                }
            }
            
            this.toolStripEmailAlerts.Checked = Settings.Instance.EmailAlerts;

            if (Settings.Instance.EmailAlerts)
            {
                toolStripEmailAlerts.ToolTipText = "Disable Email Alerts";
                if (filters.emailAlert.Count > 0)
                    reloadAlertFiles();
            }
            else
            {
                toolStripEmailAlerts.ToolTipText = "Enable Email Alerts";
            }
        }

        private void toolStripDiscordAlerts_Click(object sender, EventArgs e)
        {
            if (Settings.Instance.DiscordAlerts == true)
            {
                // turn off alerts
                Settings.Instance.DiscordAlerts = false;
            }
            else
            {
                // trying to turn on alerts.
                if (DiscordSettings.Instance.DiscordWebhookUrl == string.Empty)
                {
                    MessageBox.Show("Set Discord Settings on the Discord tab in the\r\nOptions Dialog before enabling Discord alerts.", "Initial Discord Settings", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    return;
                }
                Settings.Instance.DiscordAlerts = true;
            }

            this.toolStripDiscordAlerts.Checked = Settings.Instance.DiscordAlerts;

            if (Settings.Instance.DiscordAlerts)
            {
                toolStripDiscordAlerts.ToolTipText = "Disable Discord Alerts";
            }
            else
            {
                toolStripDiscordAlerts.ToolTipText = "Enable Discord Alerts";
            }
        }

        private void toolStripZPos_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {

                mapCon.Focus();
                e.Handled = true;

            }
        }

        private void toolStripZNeg_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {

                mapCon.Focus();
                e.Handled = true;

            }
        }


        private void mnuFileMain_DropDownOpening(object sender, EventArgs e)
        {
            // Update the Character Selection list
            characterMenu.HideAll();
            comm.CharRefresh();
        }

        public void StartNewPackets()
        {
            characterMenu.StartNewReply();
        }

        private void toolStripLevel_TextUpdate(object sender, EventArgs e)
        {
            string Str = this.toolStripLevel.Text.Trim();

            long Num;
            bool validnum = true;
            if (Str.Length > 0)
            {
                bool isNum = long.TryParse(Str, out Num);

                if (isNum)
                {
                    if (Num < 1 || Num > 105)
                    {
                        validnum = false;
                    }
                }
            }


            if (!validnum)
            {
                MessageBox.Show("1. Enter a number between 1-105 or select Auto");
            }
        }

        private void toolStripLevel_Leave(object sender, EventArgs e)
        {
            string Str = this.toolStripLevel.Text.Trim();

            long Num;
            bool validnum = true;
            if (Str.Length > 0)
            {
                bool isNum = long.TryParse(Str, out Num);

                if (isNum)
                {
                    if (Num < 1 || Num > 105)
                    {
                        validnum = false;
                    }
                } else {
                    if (Str != "Auto")
                    {
                        validnum = false;
                    }
                    else
                    {
                        Settings.Instance.LevelOverride = -1;
                        this.gconLevel = -1;
                    }
                }
            }

            if (!validnum)
            {
                MessageBox.Show("2. Enter a number between 1-105 or Auto");
            } else {
                this.gConBaseName = "";
            }
        }

        private void toolStripLevel_DropDownClosed(object sender, EventArgs e)
        {
            string Str = this.toolStripLevel.SelectedItem.ToString();

            long Num;

            if (Str.Length > 0)
            {
                bool isNum = long.TryParse(Str, out Num);
                this.gConBaseName = "";
                if (isNum)
                {
                    if (Num >= 1 && Num <= 105)
                    {
                        //Do Stuff
                        Settings.Instance.LevelOverride = (int)Num;
                        this.gconLevel = (int)Num;
                    }
                }
                else
                {
                    if (Str == "Auto")
                    {
                        Settings.Instance.LevelOverride = -1;
                        this.gconLevel = (int)Num;
                    }
                }
            }
        }

        private void toolStripLevel_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                string Str = this.toolStripLevel.Text.Trim();

                long Num;

                if (Str.Length > 0)
                {
                    bool isNum = long.TryParse(Str, out Num);

                    if (isNum)
                    {
                        if (Num >= 1 && Num <= 105)
                        {
                            //do stuff
                            Settings.Instance.LevelOverride = (int)Num;
                            this.gconLevel = (int)Num;
                        }
                    }
                }
                this.toolStripScale.Focus();

                e.Handled = true;

            }
        }

    }
}



