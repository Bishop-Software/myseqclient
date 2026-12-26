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

        public string currentIPAddress = "";

        public float rawScale = 1.0f;

        public string BaseTitle = "";

        private Point addTextFormLocation = new Point(0, 0);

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

        public System.Collections.ArrayList colProcesses = new ArrayList();

        public ProcessInfo CurrentProcess = new ProcessInfo(0,"");

        public int processcount = 0;

        public string alertAddmobname = "";
        public float alertX = 0.0f;
        public float alertY = 0.0f;
        public float alertZ = 0.0f;

        public string mapnameWithLabels = "";

        private DeserializeDockContent m_deserializeDockContent;
        public int gLastconLevel = -1;
        public int gconLevel = -1;
        public string gConBaseName = "";

        bool bIsRunning = false;
        bool bFilter0 = false;
        bool bFilter1 = false;
        bool bFilter2 = false;
        bool bFilter3 = false;
        bool bFilter4 = false;
        bool bFilter5 = false;

        public void StopListening() 

        {

            // Stop the Timer

            timPackets.Stop();
            timDelayAlerts.Stop();
            eq.alerts.DisablePlayAlerts();

            comm.StopListening();

            

            mapPane.cmdCommand.Text = "GO";

            this.mnuConnect.Text = "&Connect";

            this.mnuConnect.Image = global::myseq.Properties.Resources.PlayHS;

            this.toolStripStartStop.Text = "Go";
            this.toolStripStartStop.ToolTipText = "Connect to Server";
            this.toolStripStartStop.Image = global::myseq.Properties.Resources.PlayHS;

            bIsRunning = false;

            toolStripServerAddress.Text = "";

        }

        public frmMain()         

        {

            // This shuts up the error messages when running under a debugger

            Control.CheckForIllegalCrossThreadCalls = false;

            m_deserializeDockContent = new DeserializeDockContent(GetContentFromPersistString);
        
            eq = new EQData();

            comm = new EQCommunications(eq,this);

            map = new EQMap();

            InitializeComponent();

            LogLib.maxLogLevel = LogLevel.DefaultMaxLevel;

            String myPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MySEQ");

            String newFile = Path.Combine(myPath, "prefs.xml");

            if (File.Exists(newFile))
                LoadPrefs(newFile);
            else
                LoadPrefs("prefs.xml");

            LogLib.WriteLine("MySEQ Open Version: " + Version, LogLevel.Info);
            
           // Version = Application.ProductVersion.ToString().Substring(0, Application.ProductVersion.Length - 2);

            LogLib.WriteLine("Loaded Prefs.Xml", LogLevel.Info);

            String newSMTPFile = Path.Combine(myPath, "myseq.xml");
            String newDiscordFile = Path.Combine(myPath, "discord.xml");

            if (File.Exists(newSMTPFile))
                SMTPSettings.Instance.Load(newSMTPFile);
            else
                SMTPSettings.Instance.Load("myseq.xml");

            if (File.Exists(newDiscordFile))
                DiscordSettings.Instance.Load(newDiscordFile);
            else
                DiscordSettings.Instance.Load("discord.xml");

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

            String configFile = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "positions.xml");

            // This in the application data folder.
            String newConfigFile = Path.Combine(myPath, "positions.xml");

            if (File.Exists(configFile))
            {
                try
                {
                    dockPanel.LoadFromXml(configFile, m_deserializeDockContent);
                }

                catch (Exception ex)
                {
                    LogLib.WriteLine("Error loading config from positions.xml: ", ex);

                    // Re-Set up initial windows - might have bad or incompatible positions file
                    mapPane.Show(dockPanel, DockState.Document);

                    SpawnList.Show(dockPanel, DockState.DockLeft);

                    SpawnTimerList.Show(dockPanel, DockState.DockTop);

                    GroundItemList.Show(dockPanel, DockState.DockBottom);

                    SpawnTimerList.DockState = DockState.DockLeft;

                    GroundItemList.DockState = DockState.DockLeft;

                }
            }
            else if (File.Exists(newConfigFile))
            {
                try
                {
                    dockPanel.LoadFromXml(newConfigFile, m_deserializeDockContent);
                }

                catch (Exception ex)
                {
                    LogLib.WriteLine("Error loading config from AppData positions.xml: ", ex);

                    // Re-Set up initial windows - might have bad or incompatible positions file
                    mapPane.Show(dockPanel, DockState.Document);

                    SpawnList.Show(dockPanel, DockState.DockLeft);

                    SpawnTimerList.Show(dockPanel, DockState.DockTop);

                    GroundItemList.Show(dockPanel, DockState.DockBottom);

                    SpawnTimerList.DockState = DockState.DockLeft;

                    GroundItemList.DockState = DockState.DockLeft;

                }
            }
            else
            {
                // Set up initial windows, when no previous window layout exists
                mapPane.Show(dockPanel, DockState.Document);

                SpawnList.Show(dockPanel, DockState.DockLeft);

                SpawnTimerList.Show(dockPanel, DockState.DockTop);

                GroundItemList.Show(dockPanel, DockState.DockBottom);

                SpawnTimerList.DockState = DockState.DockLeft;

                GroundItemList.DockState = DockState.DockLeft;

            }

            if (Settings.Instance.AlwaysOnTop)
            {
                this.TopMost = true;
                this.TopLevel = true;
            }

            AddSpawnListColumns();
            LoadSpawnListWidths(Path.Combine(myPath, "config.ini"));

            // Set the Font, Size, Style for the Spawn List Window

            try {SpawnList.listView.Font = new Font(Settings.Instance.ListFontName, Settings.Instance.ListFontSize, Settings.Instance.ListFontStyle);}

            catch (Exception ex) {LogLib.WriteLine("Error setting spawn list font: ", ex);}

            

            // Add the Columns to the Spawn Timer Window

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



            // Set the Font, Size, Style for the Spawn List Timer Window

            try { SpawnTimerList.listView.Font = new Font(Settings.Instance.ListFontName, Settings.Instance.ListFontSize, Settings.Instance.ListFontStyle); }

            catch (Exception ex) { LogLib.WriteLine("Error setting spawn timer list font: ", ex); }


            GroundItemList.ColumnsAdd("Description", Settings.Instance.c1w, HorizontalAlignment.Left);

            GroundItemList.ColumnsAdd("Name", Settings.Instance.c1w, HorizontalAlignment.Left);

            GroundItemList.ColumnsAdd("Spawn Time", Settings.Instance.c10w, HorizontalAlignment.Left);

            GroundItemList.ColumnsAdd("X", Settings.Instance.c12w, HorizontalAlignment.Left);

            GroundItemList.ColumnsAdd("Y", Settings.Instance.c11w, HorizontalAlignment.Left);

            GroundItemList.ColumnsAdd("Z", Settings.Instance.c13w, HorizontalAlignment.Left);

           


            // Set the Font, Size, Style for the Spawn List Window

            try { GroundItemList.listView.Font = new Font(Settings.Instance.ListFontName, Settings.Instance.ListFontSize, Settings.Instance.ListFontStyle); }

            catch (Exception ex) { LogLib.WriteLine("Error setting ground item list font: ", ex); }



            // Set the Font, Size, Style for the Map Labels

            try { 
                mapCon.drawFont = new Font(Settings.Instance.MapLabelFontName, Settings.Instance.MapLabelFontSize, Settings.Instance.MapLabelFontStyle);
                mapCon.drawFont1 = new Font(Settings.Instance.MapLabelFontName, Settings.Instance.MapLabelFontSize * 0.9f, Settings.Instance.MapLabelFontStyle);
                mapCon.drawFont3 = new Font(Settings.Instance.MapLabelFontName, Settings.Instance.MapLabelFontSize * 1.1f, Settings.Instance.MapLabelFontStyle);
            }

            catch (Exception ex) { LogLib.WriteLine("Error setting map label font: ", ex); }



            // Set the Font, Size, Style to the Spawn Info Window

            try {

                mapCon.lblMobInfo.Font = new Font(Settings.Instance.TargetInfoFontName, Settings.Instance.TargetInfoFontSize, Settings.Instance.TargetInfoFontStyle);

                mapCon.lblGameClock.Font = new Font(Settings.Instance.TargetInfoFontName, Settings.Instance.TargetInfoFontSize, FontStyle.Bold);

            }

            catch (Exception ex) { LogLib.WriteLine("Error setting Target Info font: ", ex); }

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
                AutoConnect();

        }

        [STAThread]

        static void Main() 
        {
            AppDomain root = AppDomain.CurrentDomain;
            if (root.FriendlyName.Substring(root.FriendlyName.Length - 4) != ".bin")
            {
                string[] bins = System.IO.Directory.GetFiles(root.BaseDirectory, "*.bin");
                foreach (string deletefile in bins)
                {
                    // A copy that is still running can't be deleted, so leave it.
                    try { System.IO.File.Delete(deletefile); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
                Random rnd = new Random();
                int file_name_len = rnd.Next(4, 16);
                const string pool = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
                StringBuilder str_build = new StringBuilder();
                for (var i = 0; i < file_name_len; i++)
                {
                    var letter = pool[rnd.Next(0, pool.Length)];
                    str_build.Append(letter);
                }
                str_build.Append(".bin");
                string filename = str_build.ToString();
                string new_file_path = Path.Combine(root.BaseDirectory, filename);
                File.Copy(Path.Combine(root.BaseDirectory, root.FriendlyName), new_file_path);
                System.Diagnostics.Process p = new System.Diagnostics.Process();
                p.StartInfo.FileName = new_file_path;
                p.StartInfo.UseShellExecute = false;
                p.Start();
                System.Environment.Exit(0);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try {Application.Run(new frmMain());}
            catch (Exception e) 
            {
                string s = "Uncaught exception in Main(): " + e.Message;
                LogLib.WriteLine(s);
                MessageBox.Show(s);
                Application.Exit();
            }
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

            if (!bIsRunning) 

            {

                StartListening();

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

        public void AutoConnect()
        {
            if (colProcesses != null)
                colProcesses.Clear();

            if (eq.playerinfo != null)
                eq.playerinfo.Name = "";

            if (mnuIPAddress1.Checked == true)

                currentIPAddress = Settings.Instance.IPAddress1;

            else if (mnuIPAddress2.Checked == true)

                currentIPAddress = Settings.Instance.IPAddress2;

            else if (mnuIPAddress3.Checked == true)

                currentIPAddress = Settings.Instance.IPAddress3;

            else if (mnuIPAddress4.Checked == true)

                currentIPAddress = Settings.Instance.IPAddress4;

            else if (mnuIPAddress5.Checked == true)

                currentIPAddress = Settings.Instance.IPAddress5;



            if (currentIPAddress.Length == 0)

                return;



            // Try to connect to the server         

            if (!comm.ConnectToServer(currentIPAddress, Settings.Instance.Port, false))
            {

                return;

            }

            else
            {

                toolStripServerAddress.Text = currentIPAddress;

            }



            // Clear map

            map.ClearMap();

            // Start the timer

            timPackets.Start();

            mapCon.Focus();

            mapPane.cmdCommand.Text = "Stop";

            this.mnuConnect.Text = "&Disconnect";

            this.mnuConnect.Image = global::myseq.Properties.Resources.RedDelete;

            this.toolStripStartStop.Text = "Stop";
            this.toolStripStartStop.ToolTipText = "Disconnect from Server";
            this.toolStripStartStop.Image = global::myseq.Properties.Resources.RedDelete;

            bIsRunning = true;

        }

        public void StartListening() 

        {
            if (colProcesses != null)
                colProcesses.Clear();

            if (eq.playerinfo != null)
                eq.playerinfo.Name = "";

            if (mnuIPAddress1.Checked == true)

                currentIPAddress = Settings.Instance.IPAddress1;

            else if (mnuIPAddress2.Checked == true)

                currentIPAddress = Settings.Instance.IPAddress2;

            else if (mnuIPAddress3.Checked == true)

                currentIPAddress = Settings.Instance.IPAddress3;

            else if (mnuIPAddress4.Checked == true)

                currentIPAddress = Settings.Instance.IPAddress4;

            else if (mnuIPAddress5.Checked == true)

                currentIPAddress = Settings.Instance.IPAddress5;



            if (currentIPAddress.Length == 0)

                return;



            // Try to connect to the server         

            if (!comm.ConnectToServer(currentIPAddress, Settings.Instance.Port)) 

            {

                return;

            }

            else

            {

                toolStripServerAddress.Text = currentIPAddress;

            }

            

            // Clear map

            map.ClearMap();



            // Start the timer

            timPackets.Start();

            mapCon.Focus();

            mapPane.cmdCommand.Text = "Stop";

            this.mnuConnect.Text = "&Disconnect";

            this.mnuConnect.Image = global::myseq.Properties.Resources.RedDelete;

            this.toolStripStartStop.Text = "Stop";
            this.toolStripStartStop.ToolTipText = "Disconnect from Server";
            this.toolStripStartStop.Image = global::myseq.Properties.Resources.RedDelete;

            bIsRunning = true;

        }

        public void SetCharSelection(string player_name)
        {
            if (player_name == mnuChar1.Text.ToString())
                mnuChar1.Checked = true;
            else
                mnuChar1.Checked = false;

            if (player_name == mnuChar2.Text.ToString())
                mnuChar2.Checked = true;
            else
                mnuChar2.Checked = false;

            if (player_name == mnuChar3.Text.ToString())
                mnuChar3.Checked = true;
            else
                mnuChar3.Checked = false;

            if (player_name == mnuChar4.Text.ToString())
                mnuChar4.Checked = true;
            else
                mnuChar4.Checked = false;

            if (player_name == mnuChar5.Text.ToString())
                mnuChar5.Checked = true;
            else
                mnuChar5.Checked = false;

            if (player_name == mnuChar6.Text.ToString())
                mnuChar6.Checked = true;
            else
                mnuChar6.Checked = false;
 
            if (player_name == mnuChar7.Text.ToString())
                mnuChar7.Checked = true;
            else
                mnuChar7.Checked = false;

            if (player_name == mnuChar8.Text.ToString())
                mnuChar8.Checked = true;
            else
                mnuChar8.Checked = false;

            if (player_name == mnuChar9.Text.ToString())
                mnuChar9.Checked = true;
            else
                mnuChar9.Checked = false;

            if (player_name == mnuChar10.Text.ToString())
                mnuChar10.Checked = true;
            else
                mnuChar10.Checked = false;

            if (player_name == mnuChar10.Text.ToString())
                mnuChar10.Checked = true;
            else
                mnuChar10.Checked = false;

            if (player_name == mnuChar11.Text.ToString())
                mnuChar11.Checked = true;
            else
                mnuChar11.Checked = false;
 
            if (player_name == mnuChar12.Text.ToString())
                mnuChar12.Checked = true;
            else
                mnuChar12.Checked = false;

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

            // restore the normal windows state, if we were closed maximized
            if (Settings.Instance.WindowState == FormWindowState.Maximized)
            {
                this.Location = Settings.Instance.WindowsLocation;
                //this.Size = Settings.Instance.WindowsSize;
                this.StartPosition = FormStartPosition.Manual;
                this.WindowState = FormWindowState.Maximized;
            }
            else
            {
                this.WindowState = Settings.Instance.WindowState;
                this.Size = Settings.Instance.WindowsSize;
                this.Location = Settings.Instance.WindowsLocation;
                this.StartPosition = Settings.Instance.WindowsPosition;
            }
            

            if (Settings.Instance.TitleBar.ToString().Length > 0)

                BaseTitle = Settings.Instance.TitleBar;

            this.mnuShowSpawnList.Checked = Settings.Instance.ShowMobList;

            this.mnuShowSpawnListTimer.Checked = Settings.Instance.ShowMobListTimer;

            this.mnuShowGroundItemList.Checked = Settings.Instance.ShowGroundItemList;

            this.mnuShowGridLines.Checked = (Settings.Instance.DrawOptions & DrawOptions.GridLines) != DrawOptions.DrawNone;

            this.mnuShowZoneText.Checked = (Settings.Instance.DrawOptions & DrawOptions.ZoneText) != DrawOptions.DrawNone;
            this.mnuShowZoneText2.Checked = (Settings.Instance.DrawOptions & DrawOptions.ZoneText) != DrawOptions.DrawNone;
            this.mnuShowLayer1.Checked = Settings.Instance.ShowLayer1;
            this.mnuShowLayer21.Checked = Settings.Instance.ShowLayer1;
            this.mnuShowLayer2.Checked = Settings.Instance.ShowLayer2;
            this.mnuShowLayer22.Checked = Settings.Instance.ShowLayer2;
            this.mnuShowLayer3.Checked = Settings.Instance.ShowLayer3;
            this.mnuShowLayer23.Checked = Settings.Instance.ShowLayer3;
            this.mnuShowListGridLines.Checked = Settings.Instance.ShowListGridLines;
            this.SpawnList.listView.GridLines = Settings.Instance.ShowListGridLines;
            this.SpawnTimerList.listView.GridLines = Settings.Instance.ShowListGridLines;
            this.GroundItemList.listView.GridLines = Settings.Instance.ShowListGridLines;

            this.mnuShowListSearchBox.Checked = Settings.Instance.ShowListSearchBox;
            if (!Settings.Instance.ShowListSearchBox)
            {
                this.SpawnList.HideSearchBox();
                this.SpawnTimerList.HideSearchBox();
                this.GroundItemList.HideSearchBox();
            }

            SetFollowOption(Settings.Instance.FollowOption);

            this.mnuKeepCentered.Checked = Settings.Instance.KeepCentered;
            this.mnuKeepCentered2.Checked = Settings.Instance.KeepCentered;

            this.mnuShowTargetInfo.Checked = Settings.Instance.ShowTargetInfo;
            this.mnuShowTargetInfo2.Checked = Settings.Instance.ShowTargetInfo;

            this.mnuSmallTargetInfo.Checked = Settings.Instance.SmallTargetInfo;
            this.mnuSmallTargetInfo2.Checked = Settings.Instance.SmallTargetInfo;

            this.mnuAutoSelectEQTarget.Checked = Settings.Instance.AutoSelectEQTarget;
            this.mnuAutoSelectEQTarget2.Checked = Settings.Instance.AutoSelectEQTarget;

            this.mnuAutoExpand.Checked = Settings.Instance.AutoExpand;
            this.mnuAutoExpand2.Checked = Settings.Instance.AutoExpand;

            // new filter stuff

            this.mnuShowNPCs.Checked = Settings.Instance.ShowNPCs;

            this.mnuShowCorpses.Checked = Settings.Instance.ShowCorpses;

            this.mnuShowPCCorpses.Checked = Settings.Instance.ShowPCCorpses;

            this.mnuShowMyCorpse.Checked = Settings.Instance.ShowMyCorpse;

            this.mnuShowPlayers.Checked = Settings.Instance.ShowPlayers;

            this.mnuShowInvis.Checked = Settings.Instance.ShowInvis;

            this.mnuShowMounts.Checked = Settings.Instance.ShowMounts;

            this.mnuShowFamiliars.Checked = Settings.Instance.ShowFamiliars;

            this.mnuShowPets.Checked = Settings.Instance.ShowPets;

            this.mnuShowLookupText.Checked = Settings.Instance.ShowLookupText;

            this.mnuAlwaysOnTop.Checked = Settings.Instance.AlwaysOnTop;

            this.mnuShowLookupNumber.Checked = Settings.Instance.ShowLookupNumber;

            this.mnuShowSpawnPoints.Checked = (Settings.Instance.DrawOptions & DrawOptions.SpawnTimers) != DrawOptions.DrawNone;
            this.mnuShowSpawnPoints2.Checked = (Settings.Instance.DrawOptions & DrawOptions.SpawnTimers) != DrawOptions.DrawNone;

            this.mnuDepthFilter.Checked = Settings.Instance.DepthFilter;
            this.mnuDepthFilter2.Checked = Settings.Instance.DepthFilter;

            // update the toolbar settings
            this.toolStripDepthFilterButton.Checked = Settings.Instance.DepthFilter;
            this.toolStripZNegUp.Enabled = Settings.Instance.DepthFilter;
            this.toolStripZNeg.Enabled = Settings.Instance.DepthFilter;
            this.toolStripZNegDown.Enabled = Settings.Instance.DepthFilter;
            this.toolStripZPosDown.Enabled = Settings.Instance.DepthFilter;
            this.toolStripZOffsetLabel.Enabled = Settings.Instance.DepthFilter;
            this.toolStripZPosUp.Enabled = Settings.Instance.DepthFilter;
            this.toolStripZPos.Enabled = Settings.Instance.DepthFilter;
            this.toolStripZPosLabel.Enabled = Settings.Instance.DepthFilter;
            this.toolStripResetDepthFilter.Enabled = Settings.Instance.DepthFilter;

            if (Settings.Instance.DepthFilter)
                this.toolStripDepthFilterButton.Image = global::myseq.Properties.Resources.ExpandSpaceHS;
            

            this.mnuDynamicAlpha.Checked = Settings.Instance.UseDynamicAlpha;
            this.mnuDynamicAlpha2.Checked = Settings.Instance.UseDynamicAlpha;

            this.mnuForceDistinct.Checked = Settings.Instance.ForceDistinct;
            this.mnuForceDistinct2.Checked = Settings.Instance.ForceDistinct;

            this.mnuForceDistinctText.Checked = Settings.Instance.ForceDistinctText;
            this.mnuForceDistinctText2.Checked = Settings.Instance.ForceDistinctText;

            this.mnuCollectMobTrails.Checked = Settings.Instance.CollectMobTrails;

            this.mnuShowMobTrails.Checked = (Settings.Instance.DrawOptions & DrawOptions.SpawnTrails) != DrawOptions.DrawNone;

            this.mnuConSoD.Checked = Settings.Instance.SoDCon;

            this.mnuConDefault.Checked = Settings.Instance.DefaultCon;

            this.mnuConSoF.Checked = Settings.Instance.SoFCon;

            this.mnuShowPCNames.Checked = Settings.Instance.ShowPCNames;
            this.mnuShowPCNames2.Checked = Settings.Instance.ShowPCNames;

            this.mnuShowNPCNames.Checked = Settings.Instance.ShowNPCNames;
            this.mnuShowNPCNames2.Checked = Settings.Instance.ShowNPCNames;

            this.mnuSaveSpawnLog.Checked = Settings.Instance.SaveSpawnLogs;

            this.mnuShowNPCCorpseNames.Checked = Settings.Instance.ShowNPCCorpseNames;
            this.mnuShowNPCCorpseNames2.Checked = Settings.Instance.ShowNPCCorpseNames;

            this.mnuShowPlayerCorpseNames.Checked = Settings.Instance.ShowPlayerCorpseNames;
            this.mnuShowPlayerCorpseNames2.Checked = Settings.Instance.ShowPlayerCorpseNames;

            this.mnuShowPVP.Checked = Settings.Instance.ShowPVP;
            this.mnuShowPVP2.Checked = Settings.Instance.ShowPVP;

            this.mnuShowPVPLevel.Checked = Settings.Instance.ShowPVPLevel;
            this.mnuShowPVPLevel2.Checked = Settings.Instance.ShowPVPLevel;

            this.mnuShowNPCLevels.Checked = Settings.Instance.ShowNPCLevels;
            this.mnuShowNPCLevels2.Checked = Settings.Instance.ShowNPCLevels;

            this.mnuShowLookupText.Checked = Settings.Instance.ShowLookupText;

            this.mnuAlwaysOnTop.Checked = Settings.Instance.AlwaysOnTop;
            
            this.mnuShowLookupNumber.Checked = Settings.Instance.ShowLookupNumber;

            this.mnuFilterMapLines.Checked = Settings.Instance.FilterMapLines;
            this.mnuFilterMapLines2.Checked = Settings.Instance.FilterMapLines;

            this.mnuFilterMapText.Checked = Settings.Instance.FilterMapText;
            this.mnuFilterMapText2.Checked = Settings.Instance.FilterMapText;

            this.mnuFilterNPCs.Checked = Settings.Instance.FilterNPCs;
            this.mnuFilterNPCs2.Checked = Settings.Instance.FilterNPCs;

            this.mnuFilterPlayers.Checked = Settings.Instance.FilterPlayers;
            this.mnuFilterPlayers2.Checked = Settings.Instance.FilterPlayers;

            this.mnuFilterSpawnPoints.Checked = Settings.Instance.FilterSpawnPoints;
            this.mnuFilterSpawnPoints2.Checked = Settings.Instance.FilterSpawnPoints;

            this.mnuFilterPlayerCorpses.Checked = Settings.Instance.FilterPlayerCorpses;
            this.mnuFilterPlayerCorpses2.Checked = Settings.Instance.FilterPlayerCorpses;

            this.mnuFilterGroundItems.Checked = Settings.Instance.FilterGroundItems;
            this.mnuFilterGroundItems2.Checked = Settings.Instance.FilterGroundItems;

            this.mnuFilterNPCCorpses.Checked = Settings.Instance.FilterNPCCorpses;
            this.mnuFilterNPCCorpses2.Checked = Settings.Instance.FilterNPCCorpses;

            this.mnuSpawnCountdown.Checked = Settings.Instance.SpawnCountdown;
            this.mnuSpawnCountdown2.Checked = Settings.Instance.SpawnCountdown;

            this.mnuShowMenuBar.Checked = Settings.Instance.ShowMenuBar;

            this.mnuViewStatusBar.Checked = Settings.Instance.ShowStatusBar;

            this.mnuViewDepthFilterBar.Checked = Settings.Instance.ShowToolBar;

            if (!Settings.Instance.ShowStatusBar)
                this.statusBarStrip.Hide();

            if (!Settings.Instance.ShowToolBar)
                this.toolBarStrip.Hide();
            
            this.mnuViewMenuBar.Checked = Settings.Instance.ShowMenuBar;
            
            if (Settings.Instance.ShowMenuBar)
            {
                this.mnuMainMenu.Show();
            }
            else
            {
                this.mnuMainMenu.Hide();
            }

            if (Settings.Instance.CurrentIPAddress == 0 && Settings.Instance.IPAddress1.Length > 0)

                Settings.Instance.CurrentIPAddress = 1;

            ResetMenu(Settings.Instance.CurrentIPAddress);

            ServerSelection();

            this.mnuAutoConnect.Checked = Settings.Instance.AutoConnect;
            
            eq.alerts.LoadSpawnInfo();

            // SpawnList

            SpawnList.listView.BackColor = Settings.Instance.ListBackColor;

            SpawnTimerList.listView.BackColor = Settings.Instance.ListBackColor;

            GroundItemList.listView.BackColor = Settings.Instance.ListBackColor;

            SpawnList.listView.GridLines = Settings.Instance.ShowListGridLines;

            SpawnTimerList.listView.GridLines = Settings.Instance.ShowListGridLines;

            GroundItemList.listView.GridLines = Settings.Instance.ShowListGridLines;

            LogLib.maxLogLevel = Settings.Instance.MaxLogLevel;



            if (Settings.Instance.MapDir == string.Empty || !Directory.Exists(Settings.Instance.MapDir))

            {

                //MessageBox.Show(String.Format("Map folder not found: {0} Setting to default.", Settings.Instance.MapDir), "Map Folder Not Found", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);

                // Slartibartfast - using .\ fails when the working directory is changed by eg loading a map manually

                //Settings.Instance.MapDir = @".\maps";

                Settings.Instance.MapDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "maps");

                if (!Directory.Exists(Settings.Instance.MapDir)) Directory.CreateDirectory(Settings.Instance.MapDir);

            }

            if (Settings.Instance.FilterDir == string.Empty || !Directory.Exists(Settings.Instance.FilterDir))

            {

                //MessageBox.Show(String.Format("Filter folder not found: {0} Setting to default.", Settings.Instance.FilterDir), "Filter Folder Not Found", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);

                // Slartibartfast - using .\ fails when the working directory is changed by eg loading a map manually

                //Settings.Instance.FilterDir = @".\filters";

                Settings.Instance.FilterDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "filters");

                if (!Directory.Exists(Settings.Instance.FilterDir)) Directory.CreateDirectory(Settings.Instance.FilterDir);

            }

            if (Settings.Instance.CfgDir == string.Empty || !Directory.Exists(Settings.Instance.CfgDir))

            {

                //MessageBox.Show(String.Format("Config folder not found: {0} Setting to default.", Settings.Instance.CfgDir), "Config Folder Not Found", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);

                // Slartibartfast - using .\ fails when the working directory is changed by eg loading a map manually

                //Settings.Instance.CfgDir = @".\cfg";

                Settings.Instance.CfgDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "cfg");

                if (!Directory.Exists(Settings.Instance.CfgDir)) Directory.CreateDirectory(Settings.Instance.CfgDir);

            }

            if (Settings.Instance.LogDir == string.Empty || !Directory.Exists(Settings.Instance.LogDir))

            {

                //MessageBox.Show(String.Format("Log folder not found: {0} Setting to default.", Settings.Instance.LogDir), "Log Folder Not Found", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);

                // Slartibartfast - using .\ fails when the working directory is changed by eg loading a map manually

                //Settings.Instance.LogDir = @".\logs";

                Settings.Instance.LogDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");

                if (!Directory.Exists(Settings.Instance.LogDir)) Directory.CreateDirectory(Settings.Instance.LogDir);

            }

            if (Settings.Instance.TimerDir == string.Empty || !Directory.Exists(Settings.Instance.TimerDir))

            {

                //MessageBox.Show(String.Format("Spawn Timer folder not found: {0} Setting to default.", Settings.Instance.TimerDir), "Timers Folder Not Found", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);

                // Slartibartfast - using .\ fails when the working directory is changed by eg loading a map manually

                //Settings.Instance.TimerDir = @".\timers";

                Settings.Instance.TimerDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "timers");

                if (!Directory.Exists(Settings.Instance.TimerDir)) Directory.CreateDirectory(Settings.Instance.TimerDir);

            }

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
            String myPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MySEQ");
            
            if (!Directory.Exists(myPath))
                Directory.CreateDirectory(myPath);
           
            String strAppDir = AppDomain.CurrentDomain.BaseDirectory;

            String oldposfile = Path.Combine(strAppDir, "positions.xml");

            String strPosFile = Path.Combine(myPath, "positions.xml");

            SaveSpawnListWidths(Path.Combine(myPath, "config.ini"));

            if (this.WindowState == FormWindowState.Minimized)
                this.WindowState = FormWindowState.Normal;

            Settings.Instance.WindowState = this.WindowState;
            Settings.Instance.WindowsPosition = FormStartPosition.Manual;

            if (this.WindowState == FormWindowState.Maximized)
            {
                Settings.Instance.WindowsSize = this.RestoreBounds.Size;
                Settings.Instance.WindowsLocation = this.RestoreBounds.Location;
                Settings.Instance.WindowsPosition = FormStartPosition.Manual;
            }
            else
            {
                Settings.Instance.WindowsSize = this.Size;
                Settings.Instance.WindowsLocation = this.Location;
                Rectangle window_bounds = new Rectangle(this.Location, this.Size);
                Rectangle option_bounds = new Rectangle(Settings.Instance.OptionsWindowsLocation, Settings.Instance.OptionsWindowsSize);
                bool found_onscreen = false;
                foreach (Screen screen in Screen.AllScreens)
                {
                    if (screen.WorkingArea.IntersectsWith(window_bounds))
                    {
                        found_onscreen = true;
                        break;
                    }
                }
                if (!found_onscreen)
                {
                    Settings.Instance.WindowsPosition = FormStartPosition.Manual;
                    Settings.Instance.WindowsSize = new Size(800, 600);
                    Settings.Instance.WindowsLocation = new Point(20, 20);
                }
                found_onscreen = false;
                foreach (Screen screen in Screen.AllScreens)
                {
                    if (screen.WorkingArea.IntersectsWith(option_bounds))
                    {
                        found_onscreen = true;
                        break;
                    }
                }
                if (!found_onscreen)
                {
                    Settings.Instance.OptionsWindowsLocation = new Point(20, 20);
                    Settings.Instance.OptionsWindowsSize = new Size(296, 480);
                }
            }

            Settings.Instance.Save(Path.Combine(myPath, "prefs.xml"));
            SMTPSettings.Instance.Save(Path.Combine(myPath, "myseq.xml"));
            DiscordSettings.Instance.Save(Path.Combine(myPath, "discord.xml"));

            using (MemoryStream positions = new MemoryStream())
            {
                dockPanel.SaveAsXml(positions, Encoding.Unicode);
                SettingsFile.Write(strPosFile, positions.ToArray());
            }

            // Old positions file - get rid of it, since we saved new one to application data folder
            if (File.Exists(oldposfile))
                File.Delete(oldposfile);

        }

        public bool loadmap(string filename) 

        {

            try 

            {

                if (filename.EndsWith(".map")) 

                {

                    if (!map.loadMap(filename)) 

                    {

                        //this.Text = BaseTitle + " ERROR LOADING MAP: " + filename;

                        return false;

                    }

                } 

                else if (filename.EndsWith(".txt")) 

                {

                    if (filename.EndsWith("_1.txt") || filename.EndsWith("_2.txt") || filename.EndsWith("_3.txt"))

                    {

                        if (!map.loadLoYMap(filename, false))

                        {

                            return false;

                        }

                    }

                    else

                    {

                        if (!map.loadLoYMap(filename, true))

                        {

                            //this.Text = BaseTitle + " ERROR LOADING MAP: " + filename;

                            return false;

                        }

                    }

                }

                SetTitle();

                return true;

            } 

            catch(Exception ex) 

            {

                string msg = String.Format("Failed to load map {0}: {1}", filename, ex.Message);

                LogLib.WriteLine(msg);

                MessageBox.Show(msg);

                return false;

            }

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

            ProcessInfo PI = new ProcessInfo((int)si.SpawnID, si.Name);

            if (si.SpawnID==0)

            {
                PI.sCharName = "";
                CurrentProcess = PI;
                if (comm != null)
                    comm.newProcessID = 0;

            }

            else

            {
                processcount++;

                while (colProcesses.Count > 0 && colProcesses.Count >= processcount) //si.Level)

                {

                    colProcesses.Remove(colProcesses[colProcesses.Count-1]);

                }

                colProcesses.Add(PI);

                

                switch (colProcesses.Count) 

                {

                    case 1: 

                    {

                        mnuChar1.Text = si.Name;

                        mnuChar1.Visible = true;

                        mnuChar1.Checked = ((CurrentProcess!=null) && (CurrentProcess.ProcessID == PI.ProcessID));

                        break;

                    }

                    case 2: 

                    {

                        mnuChar2.Text = si.Name;

                        mnuChar2.Visible = true;

                        mnuChar2.Checked = ((CurrentProcess!=null) && (CurrentProcess.ProcessID == PI.ProcessID));

                        break;

                    }

                    case 3: 

                    {

                        mnuChar3.Text = si.Name;

                        mnuChar3.Visible = true;

                        mnuChar3.Checked = ((CurrentProcess!=null) && (CurrentProcess.ProcessID == PI.ProcessID));

                        break;

                    }

                    case 4: 

                    {

                        mnuChar4.Text = si.Name;

                        mnuChar4.Visible = true;

                        mnuChar4.Checked = ((CurrentProcess!=null) && (CurrentProcess.ProcessID == PI.ProcessID));

                        break;

                    }

                    case 5: 

                    {

                        mnuChar5.Text = si.Name;

                        mnuChar5.Visible = true;

                        mnuChar5.Checked = ((CurrentProcess!=null) && (CurrentProcess.ProcessID == PI.ProcessID));

                        break;

                    }

                    case 6:
                    {

                        mnuChar6.Text = si.Name;

                        mnuChar6.Visible = true;

                        mnuChar6.Checked = ((CurrentProcess != null) && (CurrentProcess.ProcessID == PI.ProcessID));

                        break;

                    }

                    case 7:
                    {

                        mnuChar7.Text = si.Name;

                        mnuChar7.Visible = true;

                        mnuChar7.Checked = ((CurrentProcess != null) && (CurrentProcess.ProcessID == PI.ProcessID));

                        break;

                    }

                    case 8:
                    {

                        mnuChar8.Text = si.Name;

                        mnuChar8.Visible = true;

                        mnuChar8.Checked = ((CurrentProcess != null) && (CurrentProcess.ProcessID == PI.ProcessID));

                        break;

                    }

                    case 9:
                    {

                        mnuChar9.Text = si.Name;

                        mnuChar9.Visible = true;

                        mnuChar9.Checked = ((CurrentProcess != null) && (CurrentProcess.ProcessID == PI.ProcessID));

                        break;

                    }

                    case 10:
                    {

                        mnuChar10.Text = si.Name;

                        mnuChar10.Visible = true;

                        mnuChar10.Checked = ((CurrentProcess != null) && (CurrentProcess.ProcessID == PI.ProcessID));

                        break;

                    }
  
                    case 11:
                    {

                        mnuChar11.Text = si.Name;

                        mnuChar11.Visible = true;

                        mnuChar11.Checked = ((CurrentProcess != null) && (CurrentProcess.ProcessID == PI.ProcessID));

                        break;

                    }
 
                    case 12:
                    {

                        mnuChar12.Text = si.Name;

                        mnuChar12.Visible = true;

                        mnuChar12.Checked = ((CurrentProcess != null) && (CurrentProcess.ProcessID == PI.ProcessID));

                        break;

                    }
                   

                }

                switch (colProcesses.Count) 

                {

                    case 1: 

                    {

                        mnuChar2.Visible = false;
                        mnuChar2.Text = "Char 2";
                        mnuChar2.Checked = false;

                        goto case 2;

                    }

                    case 2: 

                    {

                        mnuChar3.Visible = false;
                        mnuChar3.Text = "Char 3";
                        mnuChar3.Checked = false;
                        goto case 3;

                    }

                    case 3: 

                    {

                        mnuChar4.Visible = false;
                        mnuChar4.Text = "Char 4";
                        mnuChar4.Checked = false;
                        goto case 4;

                    }

                    case 4: 

                    {

                        mnuChar5.Visible = false;
                        mnuChar5.Text = "Char 5";
                        mnuChar5.Checked = false;
                        goto case 5;

                    }

                    case 5:
                    {

                        mnuChar6.Visible = false;
                        mnuChar6.Text = "Char 6";
                        mnuChar6.Checked = false;
                        goto case 6;

                    }

                    case 6:
                    {

                        mnuChar7.Visible = false;
                        mnuChar7.Text = "Char 7";
                        mnuChar7.Checked = false;
                        goto case 7;

                    }

                    case 7:
                    {

                        mnuChar8.Visible = false;
                        mnuChar8.Text = "Char 8";
                        mnuChar8.Checked = false;
                        goto case 8;

                    }

                    case 8:
                    {

                        mnuChar9.Visible = false;
                        mnuChar9.Text = "Char 9";
                        mnuChar9.Checked = false;
                        goto case 9;

                    }

                    case 9:
                    {

                        mnuChar10.Visible = false;
                        mnuChar10.Text = "Char 10";
                        mnuChar10.Checked = false;
                        goto case 10;

                    }

                    case 10:
                    {

                        mnuChar11.Visible = false;
                        mnuChar11.Text = "Char 11";
                        mnuChar11.Checked = false;
                        goto case 11;

                    }

                    case 11:
                    {

                        mnuChar12.Visible = false;
                        mnuChar12.Text = "Char 12";
                        mnuChar12.Checked = false;
                        break;

                    }


                    default:

                        break;

                }

    

                

            }

        }

        #endregion



        #region ProccessMap

        public void ProcessMap(SPAWNINFO si) 

        {

            mapnameWithLabels = "";

            LogLib.WriteLine("Entering ProcessMap()", LogLevel.Trace);

            try 

            {

                LogLib.WriteLine("Short Zone Name: (" + si.Name + ")", LogLevel.Info);

                bool foundmap = false;                

                string f = Settings.Instance.MapDir + "\\";

                string fn = si.Name.Trim();

                int location = fn.IndexOf("_", 0);

                if (location > 0)

                    fn = fn.Substring(0, location);

                LogLib.WriteLine("Using Short Zone Name: (" + fn + ")", LogLevel.Info);

                f += fn;

                toolStripShortName.Text = fn.ToUpper(); 

                string newzonename = fn.ToUpper().Trim();

                curZone = newzonename;

                String ZonesFile = Path.Combine(Settings.Instance.CfgDir, "Zones.ini");

                if (File.Exists(ZonesFile))
                {

                    IniFile Ini = new IniFile(ZonesFile);

                    string sIniValue = "";

                    if (curZone.Length == 0)
                    {
                        mapPane.TabText = "map_pane";
                    }
                    else
                    {

                        sIniValue = Ini.ReadValue("Zones", curZone, curZone.ToLower());
                        mapPane.TabText = sIniValue.ToString();
                    }
                }
                else
                {
                    if (curZone.Length > 0)
                        mapPane.TabText = curZone.ToLower();
                    else
                        mapPane.TabText = "map_pane";
                }

                // Turn off collecting mob trails anytime load a new map

                this.mnuCollectMobTrails.Checked = false;

                Settings.Instance.CollectMobTrails = false;
          
                // Start Delay for doing spawn alerts.  This stops sounds and emails.
                timDelayAlerts.Start();
                eq.alerts.DisablePlayAlerts();

                try 

                {
                    if (curZone.Length > 0 && curZone != "CLZ" && curZone != "DEFAULT")
                    {
                        // Try loading depth filter settings from file
                        String myPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MySEQ");

                        String ConfigFile = Path.Combine(myPath, "config.ini");
                        if (File.Exists(ConfigFile))
                        {

                            IniFile ConIni = new IniFile(ConfigFile);

                            string strIniValue = "";

                            strIniValue = ConIni.ReadValue("Zones", curZone, "");
                            if (strIniValue.Length > 0)
                            {
                                if ((strIniValue == "0" && Settings.Instance.DepthFilter) ||
                                (strIniValue == "1" && !Settings.Instance.DepthFilter))
                                    ToggleDepthFilter();
                            }
                            else
                            {
                                // We dont currently have a setting for this zone, so set to off
                                if (Settings.Instance.DepthFilter)
                                    ToggleDepthFilter();
                            }


                        }
                        else
                        {
                            // We dont currently have a setting file, so set depth filter to off
                            if (Settings.Instance.DepthFilter)
                                ToggleDepthFilter();
                        }

                    }

                    if (curZone.Length == 0 || curZone == "CLZ" || curZone == "DEFAULT")

                    {
                        if (Settings.Instance.DepthFilter)
                            ToggleDepthFilter();

                        eq.Zoning = true;

                        map.loadDummyMap(curZone);

                        //this.Text = BaseTitle;

                        foundmap = true;

                        mapnameWithLabels = "";
                    }

                    // Try it as a SEQ map first   

                    else if (loadmap(f + ".map"))
                    {
                        eq.Zoning = false;
                        foundmap = true;

                        mapnameWithLabels = f + ".map";

                    } else {
                        eq.Zoning = false;
                        // If it didn't work, try an SOE map

                        if (loadmap(f + ".txt"))
                            foundmap = true;

                        if (Settings.Instance.ShowLayer1 && loadmap(f + "_1.txt"))
                            foundmap = true;

                        if (Settings.Instance.ShowLayer2 && loadmap(f + "_2.txt"))
                            foundmap = true;

                        if (Settings.Instance.ShowLayer3 && loadmap(f + "_3.txt"))
                            foundmap = true;
                        // try the _1, _2, _3 sequence if the plain .txt had no map lines
                        //if (eq.zoneMap.GetLinesReadonly().Count == 0)
                        //{
                        //    for (int mapnum = 1; mapnum < 4; mapnum++)
                        //    {
                        //        if (loadmap(string.Format("{0}_{1}.txt", f, mapnum)))
                        //        {
                        //            foundmap = true;
                        //        }
                        //    }
                        //}
                        //else
                        //{
                        //    // load labels from the _3.txt file
                        //    if (loadmap(string.Format("{0}_3.txt", f)))
                        //    {
                        //        foundmap = true;
                        //    }
                        //}

                        // use _3.txt file for map labels
                        if (foundmap)
                            mapnameWithLabels = string.Format("{0}_3.txt", f);

                        //SetTitle();

                    }
                    //... Missing map

                    if (!foundmap)
                    {

                        //this.Text = BaseTitle + " - Couldn't find a map for the zone: " + si.Name.ToString();

                        LogLib.WriteLine("No map found for zone: " + fn, LogLevel.Warning);

                        map.loadDummyMap(fn);
                        
                    }

                } 

                catch (Exception ex) 

                {

                    LogLib.WriteLine("Error in ProcessMap() Load Map: ", ex);

                    map.loadDummyMap(fn);

                }

                eq.zoneMap.longname = mapPane.TabText.ToString();

                filters.ClearArrays();

                filters.loadAlerts(fn);

                SetTitle();

                //this.Text = BaseTitle;

            }

            catch (Exception ex) {LogLib.WriteLine("Error in ProcessMap(): ", ex);}

            LogLib.WriteLine("Exiting ProcessMap()", LogLevel.Trace);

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
                if (mapnameWithLabels.Length > 0)
                    this.mnuAddMapLabel.Enabled = true;
                else
                    this.mnuAddMapLabel.Enabled = false;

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
                mapnameWithLabels = "";

                string filename = openFileDialog.FileName;          

                loadmap(filename);

                int lastSlashIndex = filename.LastIndexOf("\\");

                if (lastSlashIndex > 0)

                    filename = filename.Substring(lastSlashIndex+1);

                filename = filename.Substring(0, filename.Length - 4);

                if (filename.EndsWith("_1"))

                    filename = filename.Substring(0, filename.Length - 2);

                toolStripShortName.Text = filename.ToUpper();

                mapPane.TabText = filename.ToLower();

                curZone = filename.ToUpper();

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

            frmOptions f3 = new frmOptions();
            if (Settings.Instance.OptionsWindowsLocation.X != 0 && Settings.Instance.OptionsWindowsLocation.Y != 0)
            {
                f3.StartPosition = FormStartPosition.Manual;
                f3.Location = Settings.Instance.OptionsWindowsLocation;
                f3.Size = Settings.Instance.OptionsWindowsSize;
            }
            
            // Set the Options

            f3.txtIPAddress1.Text = Settings.Instance.IPAddress1;

            f3.txtIPAddress2.Text = Settings.Instance.IPAddress2;

            f3.txtIPAddress3.Text = Settings.Instance.IPAddress3;

            f3.txtIPAddress4.Text = Settings.Instance.IPAddress4;

            f3.txtIPAddress5.Text = Settings.Instance.IPAddress5;

            f3.txtPortNo.Text = Settings.Instance.Port.ToString();



            f3.spnOverrideLevel.Value = Settings.Instance.LevelOverride;

            f3.spnUpdateDelay.Value = Settings.Instance.UpdateDelay;

            f3.chkSaveOnExit.Checked = Settings.Instance.SaveOnExit;

            f3.chkPrefixAlerts.Checked = Settings.Instance.PrefixStars;

            f3.chkAffixAlerts.Checked = Settings.Instance.AffixStars;       // affix

            f3.chkCorpsesAlerts.Checked = Settings.Instance.CorpseAlerts;

            f3.txtHuntPrefix.Text = Settings.Instance.HuntPrefix;

            f3.chkHuntMatchFull.Checked = Settings.Instance.MatchFullTextH;  //hunt

            f3.optHuntNone.Checked = Settings.Instance.NoneOnHunt;

            f3.optHuntBeep.Checked =  Settings.Instance.BeepOnHunt;

            f3.optHuntSpeak.Checked = Settings.Instance.TalkOnHunt;

            f3.optHuntPlay.Checked = Settings.Instance.PlayOnHunt;

            f3.txtHuntAudioFile.Text = Settings.Instance.HuntAudioFile;



            f3.txtCautionPrefix.Text = Settings.Instance.CautionPrefix;

            f3.chkCautionMatchFull.Checked = Settings.Instance.MatchFullTextC;  //Caution

            f3.optCautionNone.Checked = Settings.Instance.NoneOnCaution;

            f3.optCautionBeep.Checked = Settings.Instance.BeepOnCaution;

            f3.optCautionSpeak.Checked = Settings.Instance.TalkOnCaution;

            f3.optCautionPlay.Checked = Settings.Instance.PlayOnCaution;

            f3.txtCautionAudioFile.Text = Settings.Instance.CautionAudioFile;



            f3.txtDangerPrefix.Text = Settings.Instance.DangerPrefix;

            f3.chkDangerMatchFull.Checked = Settings.Instance.MatchFullTextD;  //danger

            f3.optDangerNone.Checked = Settings.Instance.NoneOnDanger;

            f3.optDangerBeep.Checked = Settings.Instance.BeepOnDanger;

            f3.optDangerSpeak.Checked = Settings.Instance.TalkOnDanger;

            f3.optDangerPlay.Checked = Settings.Instance.PlayOnDanger;

            f3.txtDangerAudioFile.Text = Settings.Instance.DangerAudioFile;



            f3.txtAlertPrefix.Text = Settings.Instance.AlertPrefix;

            f3.chkAlertMatchFull.Checked = Settings.Instance.MatchFullTextA;  //Rare

            f3.optAlertNone.Checked = Settings.Instance.NoneOnAlert;

            f3.optAlertBeep.Checked = Settings.Instance.BeepOnAlert;

            f3.optAlertSpeak.Checked = Settings.Instance.TalkOnAlert;

            f3.optAlertPlay.Checked = Settings.Instance.PlayOnAlert;

            f3.txtAlertAudioFile.Text = Settings.Instance.AlertAudioFile;

            f3.spnRangeCircle.Value = Settings.Instance.RangeCircle;

            f3.numMinAlertLevel.Value = Settings.Instance.MinAlertLevel;

            f3.spnSpawnSize.Value = Settings.Instance.SpawnDrawSize;

            f3.FadedLines.Value = Settings.Instance.FadedLines;

            f3.pvpLevels.Value = Settings.Instance.PVPLevels;

            f3.txtWindowName.Text = Settings.Instance.TitleBar.ToString();

            f3.txtSearchString.Text = Settings.Instance.SearchString.ToString();

            f3.picMapBackgroundColor.BackColor = Settings.Instance.BackColor;

            f3.picListBackgroundColor.BackColor = Settings.Instance.ListBackColor;

            f3.picGridColor.BackColor = Settings.Instance.GridColor;

            f3.picGridLabelColor.BackColor = Settings.Instance.GridLabelColor;

            f3.picRangeCircleColor.BackColor = Settings.Instance.RangeCircleColor;

            f3.picPlayerBorder.BackColor = Settings.Instance.PCBorderColor;

            f3.chkColorRangeCircle.Checked = Settings.Instance.ColorRangeCircle;

            f3.cmbAlertSound.SelectedItem = Settings.Instance.AlertSound;

            f3.cmbHatch.SelectedItem = Settings.Instance.HatchIndex;

            f3.chkDrawFoV.Checked = Settings.Instance.DrawFoV;

            f3.chkShowZoneName.Checked = Settings.Instance.ShowZoneName;

            f3.chkShowCharName.Checked = Settings.Instance.ShowCharName;

            f3.chkShowTargetInfo.Checked = Settings.Instance.ShowTargetInfo;

            f3.txtMapDir.Text = Settings.Instance.MapDir;

            f3.txtFilterDir.Text = Settings.Instance.FilterDir;

            f3.txtCfgDir.Text = Settings.Instance.CfgDir;

            f3.txtLogDir.Text = Settings.Instance.LogDir;

            f3.txtTimerDir.Text = Settings.Instance.TimerDir;

            f3.spnLogLevel.Value = (int)Settings.Instance.MaxLogLevel;

            f3.chkSelectSpawnList.Checked = Settings.Instance.AutoSelectSpawnList;

            f3.SetFgDrawOptions(Settings.Instance.DrawOptions);

            // Show the Option Window

            f3.ShowDialog();
            if (f3.DialogResult.ToString() == "Cancel")
            {
                f3.Hide();
                return;
            }
            // Set the Settings

            if (Settings.Instance.IPAddress1 != f3.txtIPAddress1.Text)
                Settings.Instance.IPAddress1 = f3.txtIPAddress1.Text;

            if (Settings.Instance.IPAddress2 != f3.txtIPAddress2.Text)
                Settings.Instance.IPAddress2 = f3.txtIPAddress2.Text;

            if (Settings.Instance.IPAddress3 != f3.txtIPAddress3.Text)
                Settings.Instance.IPAddress3 = f3.txtIPAddress3.Text;

            if (Settings.Instance.IPAddress4 != f3.txtIPAddress4.Text)
                Settings.Instance.IPAddress4 = f3.txtIPAddress4.Text;

            if (Settings.Instance.IPAddress5 != f3.txtIPAddress5.Text)
                Settings.Instance.IPAddress5 = f3.txtIPAddress5.Text;

            if (Settings.Instance.Port != int.Parse(f3.txtPortNo.Text))
                Settings.Instance.Port = int.Parse(f3.txtPortNo.Text);

            if (Settings.Instance.LevelOverride != (int)f3.spnOverrideLevel.Value)
                Settings.Instance.LevelOverride = (int)f3.spnOverrideLevel.Value;

            if (Settings.Instance.SaveOnExit != f3.chkSaveOnExit.Checked)
                Settings.Instance.SaveOnExit = f3.chkSaveOnExit.Checked;

            if (Settings.Instance.UpdateDelay != (int)f3.spnUpdateDelay.Value)
            {
                Settings.Instance.UpdateDelay = (int)f3.spnUpdateDelay.Value;
                timPackets.Interval = Settings.Instance.UpdateDelay;
                SetUpdateSteps();
            }

            if (Settings.Instance.CorpseAlerts != f3.chkCorpsesAlerts.Checked) {
                Settings.Instance.CorpseAlerts = f3.chkCorpsesAlerts.Checked;
                reloadAlertFiles();
            }

            if (Settings.Instance.BackColor != f3.picMapBackgroundColor.BackColor) {
                Settings.Instance.BackColor = f3.picMapBackgroundColor.BackColor;
                resetMapPens();
            }

            if (Settings.Instance.PCBorderColor != f3.picPlayerBorder.BackColor)
            {
                Settings.Instance.PCBorderColor = f3.picPlayerBorder.BackColor;
                if (mapCon != null)
                    mapCon.UpdatePCBorder();
            }

            Settings.Instance.PrefixStars = f3.chkPrefixAlerts.Checked;

            Settings.Instance.AffixStars = f3.chkAffixAlerts.Checked;

            Settings.Instance.HuntPrefix = f3.txtHuntPrefix.Text;

            Settings.Instance.MatchFullTextH = f3.chkHuntMatchFull.Checked;  //hunt

            Settings.Instance.NoneOnHunt = f3.optHuntNone.Checked;

            Settings.Instance.BeepOnHunt = f3.optHuntBeep.Checked;

            Settings.Instance.TalkOnHunt = f3.optHuntSpeak.Checked;

            Settings.Instance.PlayOnHunt = f3.optHuntPlay.Checked;

            Settings.Instance.HuntAudioFile = f3.txtHuntAudioFile.Text;

            Settings.Instance.CautionPrefix = f3.txtCautionPrefix.Text;

            Settings.Instance.MatchFullTextC = f3.chkCautionMatchFull.Checked;  //Caution

            Settings.Instance.NoneOnCaution = f3.optCautionNone.Checked;

            Settings.Instance.BeepOnCaution = f3.optCautionBeep.Checked;

            Settings.Instance.TalkOnCaution = f3.optCautionSpeak.Checked;

            Settings.Instance.PlayOnCaution = f3.optCautionPlay.Checked;

            Settings.Instance.CautionAudioFile = f3.txtCautionAudioFile.Text;

            Settings.Instance.DangerPrefix = f3.txtDangerPrefix.Text;

            Settings.Instance.MatchFullTextD = f3.chkDangerMatchFull.Checked;  //Caution

            Settings.Instance.NoneOnDanger = f3.optDangerNone.Checked;

            Settings.Instance.BeepOnDanger = f3.optDangerBeep.Checked;

            Settings.Instance.TalkOnDanger = f3.optDangerSpeak.Checked;

            Settings.Instance.PlayOnDanger = f3.optDangerPlay.Checked;

            Settings.Instance.DangerAudioFile = f3.txtDangerAudioFile.Text;

            Settings.Instance.AlertPrefix = f3.txtAlertPrefix.Text;

            Settings.Instance.MatchFullTextA = f3.chkAlertMatchFull.Checked;  //Rare

            Settings.Instance.NoneOnAlert = f3.optAlertNone.Checked;

            Settings.Instance.BeepOnAlert = f3.optAlertBeep.Checked;

            Settings.Instance.TalkOnAlert = f3.optAlertSpeak.Checked;

            Settings.Instance.PlayOnAlert = f3.optAlertPlay.Checked;

            Settings.Instance.AlertAudioFile = f3.txtAlertAudioFile.Text;

            Settings.Instance.RangeCircle = (int)f3.spnRangeCircle.Value;

            Settings.Instance.DrawOptions = f3.GetDrawOptions();

            Settings.Instance.ShowTargetInfo = f3.chkShowTargetInfo.Checked;

            Settings.Instance.ShowZoneName = f3.chkShowZoneName.Checked;

            Settings.Instance.ShowCharName = f3.chkShowCharName.Checked;

            Settings.Instance.DrawFoV = f3.chkDrawFoV.Checked;

            Settings.Instance.ColorRangeCircle = f3.chkColorRangeCircle.Checked;

            Settings.Instance.AlertSound = f3.cmbAlertSound.SelectedItem.ToString();

            Settings.Instance.HatchIndex = f3.cmbHatch.SelectedItem.ToString();

            Settings.Instance.SpawnDrawSize = (int)f3.spnSpawnSize.Value;

            if (Settings.Instance.FadedLines != (int)f3.FadedLines.Value)
            {
                Settings.Instance.FadedLines = (int)f3.FadedLines.Value;
                resetMapPens();
            }

            Settings.Instance.PVPLevels = (int)f3.pvpLevels.Value;

            Settings.Instance.MinAlertLevel = (int)f3.numMinAlertLevel.Value;

            Settings.Instance.TitleBar = f3.txtWindowName.Text;

            Settings.Instance.SearchString = f3.txtSearchString.Text;

            SpawnList.listView.BackColor = Settings.Instance.ListBackColor;

            SpawnTimerList.listView.BackColor = Settings.Instance.ListBackColor;

            GroundItemList.listView.BackColor = Settings.Instance.ListBackColor;

            if (Settings.Instance.TitleBar.ToString().Length > 0)

                BaseTitle = Settings.Instance.TitleBar;

            Settings.Instance.MapDir = f3.txtMapDir.Text;

            Settings.Instance.FilterDir = f3.txtFilterDir.Text;

            Settings.Instance.CfgDir = f3.txtCfgDir.Text;

            Settings.Instance.LogDir = f3.txtLogDir.Text;

            Settings.Instance.TimerDir = f3.txtTimerDir.Text;

            Settings.Instance.AutoSelectSpawnList = f3.chkSelectSpawnList.Checked;

            Settings.Instance.OptionsWindowsLocation = f3.Location;

            Settings.Instance.OptionsWindowsSize = f3.Size;

            Settings.Instance.MaxLogLevel = (LogLevel)f3.spnLogLevel.Value;

            if (Settings.Instance.CurrentIPAddress == 0 && f3.txtIPAddress1.Text.Length > 0)

                Settings.Instance.CurrentIPAddress = 1;

            DrawOpts = Settings.Instance.DrawOptions;

            mnuShowGridLines.Checked = (Settings.Instance.DrawOptions & DrawOptions.GridLines) != DrawOptions.DrawNone;

            mnuShowZoneText.Checked = (Settings.Instance.DrawOptions & DrawOptions.ZoneText) != DrawOptions.DrawNone;
            mnuShowLayer1.Checked = Settings.Instance.ShowLayer1;
            mnuShowLayer2.Checked = Settings.Instance.ShowLayer2;
            mnuShowLayer3.Checked = Settings.Instance.ShowLayer3;
            mnuShowSpawnPoints.Checked = (Settings.Instance.DrawOptions & DrawOptions.SpawnTimers) != DrawOptions.DrawNone;

            ServerSelection();

            if (eq != null)

                eq.alerts.LoadSpawnInfo();

            SetTitle();

            savePrefs();

            if (mapCon != null)

                mapCon.Invalidate();
        }

        private void ServerSelection() 

        {

            mnuIPAddress1.Text = Settings.Instance.IPAddress1;

            mnuIPAddress2.Text = Settings.Instance.IPAddress2;

            mnuIPAddress3.Text = Settings.Instance.IPAddress3;

            mnuIPAddress4.Text = Settings.Instance.IPAddress4;

            mnuIPAddress5.Text = Settings.Instance.IPAddress5;

            mnuIPAddress1.Enabled = mnuIPAddress1.Visible = Convert.ToBoolean(mnuIPAddress1.Text.Length);

            mnuIPAddress2.Enabled = mnuIPAddress2.Visible = Convert.ToBoolean(mnuIPAddress2.Text.Length);

            mnuIPAddress3.Enabled = mnuIPAddress3.Visible = Convert.ToBoolean(mnuIPAddress3.Text.Length);

            mnuIPAddress4.Enabled = mnuIPAddress4.Visible = Convert.ToBoolean(mnuIPAddress4.Text.Length);

            mnuIPAddress5.Enabled = mnuIPAddress5.Visible = Convert.ToBoolean(mnuIPAddress5.Text.Length);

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
            if (curZone.Length > 0 && curZone != "CLZ" && curZone != "DEFAULT")
            {
                try
                {
                    // Save depth filter settings to file
                    String myPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MySEQ");
                    if (!Directory.Exists(myPath))
                        Directory.CreateDirectory(myPath);
                    String ConfigFile = Path.Combine(myPath, "config.ini");

                    IniFile ConIni = new IniFile(ConfigFile);
                    if (Settings.Instance.DepthFilter)
                        ConIni.WriteValue("Zones", curZone, "1");
                    else
                        ConIni.WriteValue("Zones", curZone, "0");
                }
                catch (Exception ex) { LogLib.WriteLine("Error writing depth filter setting to ini file: ", ex); }
            }
            
        }

        private void ToggleDepthFilter()
        {
            mnuDepthFilter.Checked = !mnuDepthFilter.Checked;
            mnuDepthFilter2.Checked = mnuDepthFilter.Checked;

            Settings.Instance.DepthFilter = mnuDepthFilter.Checked;

            // update the toolbar settings
            this.toolStripDepthFilterButton.Checked = Settings.Instance.DepthFilter;
            this.toolStripZNegUp.Enabled = Settings.Instance.DepthFilter;
            this.toolStripZNeg.Enabled = Settings.Instance.DepthFilter;
            this.toolStripZNegDown.Enabled = Settings.Instance.DepthFilter;
            this.toolStripZPosDown.Enabled = Settings.Instance.DepthFilter;
            this.toolStripZOffsetLabel.Enabled = Settings.Instance.DepthFilter;
            this.toolStripZPosUp.Enabled = Settings.Instance.DepthFilter;
            this.toolStripZPos.Enabled = Settings.Instance.DepthFilter;
            this.toolStripZPosLabel.Enabled = Settings.Instance.DepthFilter;
            this.toolStripResetDepthFilter.Enabled = Settings.Instance.DepthFilter;

            if (Settings.Instance.DepthFilter)
                this.toolStripDepthFilterButton.Image = global::myseq.Properties.Resources.ExpandSpaceHS;
            else
                this.toolStripDepthFilterButton.Image = global::myseq.Properties.Resources.ShrinkSpaceHS;

        }

        private void mnuDynamicAlpha_Click(object sender, System.EventArgs e)

        {

            mnuDynamicAlpha.Checked = !mnuDynamicAlpha.Checked;
            mnuDynamicAlpha2.Checked = mnuDynamicAlpha.Checked;


            Settings.Instance.UseDynamicAlpha = mnuDynamicAlpha.Checked;

        }

        private void mnuForceDistinct_Click(object sender, System.EventArgs e)

        {

            mnuForceDistinct.Checked = !mnuForceDistinct.Checked;
            mnuForceDistinct2.Checked = mnuForceDistinct.Checked;

            Settings.Instance.ForceDistinct = mnuForceDistinct.Checked;

            resetMapPens();

        }

        private void mnuShowGridLines_Click(object sender, System.EventArgs e) 

        {

            mnuShowGridLines.Checked = !mnuShowGridLines.Checked;

            if (mnuShowGridLines.Checked)

            {

                Settings.Instance.DrawOptions = Settings.Instance.DrawOptions | DrawOptions.GridLines;

            }

            else

            {

                Settings.Instance.DrawOptions = Settings.Instance.DrawOptions & (DrawOptions.DrawAll ^ DrawOptions.GridLines);

            }

            DrawOpts = Settings.Instance.DrawOptions;

            if (mapCon != null)

                mapCon.Invalidate();

        }

        private void mnuShowListGridLines_Click(object sender, System.EventArgs e)

        {

            mnuShowListGridLines.Checked = !mnuShowListGridLines.Checked;

            Settings.Instance.ShowListGridLines = mnuShowListGridLines.Checked;

            SpawnList.listView.GridLines = mnuShowListGridLines.Checked;

            SpawnTimerList.listView.GridLines = mnuShowListGridLines.Checked;

            GroundItemList.listView.GridLines = mnuShowListGridLines.Checked;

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

        private void mnuSpawnListFont_Click(object sender, System.EventArgs e) 

        {

            fontDialog1.Font = SpawnList.listView.Font;

            fontDialog1.ShowApply = true;

            if(fontDialog1.ShowDialog() != DialogResult.Cancel) 

            {

                SpawnList.listView.Font = fontDialog1.Font;

                SpawnTimerList.listView.Font = fontDialog1.Font;

                Settings.Instance.ListFontSize = fontDialog1.Font.Size;

                Settings.Instance.ListFontName = fontDialog1.Font.FontFamily.Name;

                Settings.Instance.ListFontStyle = fontDialog1.Font.Style;

                reloadAlertFiles();

            }

        }

        private void mnuCollectMobTrails_Click(object sender, System.EventArgs e) 

        {

            mnuCollectMobTrails.Checked = !mnuCollectMobTrails.Checked;   

            Settings.Instance.CollectMobTrails = mnuCollectMobTrails.Checked;

            if (mapCon != null)

                mapCon.Invalidate();

        }

        private void mnuShowSpawnList_Click(object sender, System.EventArgs e) 

        {

            mnuShowSpawnList.Checked = !mnuShowSpawnList.Checked;

            Settings.Instance.ShowMobList = mnuShowSpawnList.Checked;

            if (Settings.Instance.ShowMobList)

                SpawnList.Show(dockPanel);

            else

                SpawnList.Hide();

        }

        private void mnuShowSpawnListTimer_Click(object sender, System.EventArgs e)

        {

            mnuShowSpawnListTimer.Checked = !mnuShowSpawnListTimer.Checked;

            Settings.Instance.ShowMobListTimer = mnuShowSpawnListTimer.Checked;

            if (Settings.Instance.ShowMobListTimer)

                SpawnTimerList.Show(dockPanel);

            else

                SpawnTimerList.Hide();

        }

        private void mnuShowGroundItemList_Click(object sender, System.EventArgs e)
        {

            mnuShowGroundItemList.Checked = !mnuShowGroundItemList.Checked;

            Settings.Instance.ShowGroundItemList = mnuShowGroundItemList.Checked;

            if (Settings.Instance.ShowGroundItemList)

                GroundItemList.Show(dockPanel);

            else

                GroundItemList.Hide();

        }

        private void mnuShowMobTrails_Click(object sender, System.EventArgs e) 

        {

            mnuShowMobTrails.Checked = !mnuShowMobTrails.Checked;

            if (mnuShowMobTrails.Checked)

                Settings.Instance.DrawOptions = Settings.Instance.DrawOptions | DrawOptions.SpawnTrails;

            else

                Settings.Instance.DrawOptions = Settings.Instance.DrawOptions & (DrawOptions.DrawAll ^ DrawOptions.SpawnTrails);

            if (mapCon != null)

                mapCon.Invalidate();

        }

        private void mnuAbout_Click(object sender, System.EventArgs e) 

        {

            AboutDlg ab = new AboutDlg();
            this.TopMost = false;
            ab.ShowDialog();
            this.TopMost = mnuAlwaysOnTop.Checked;

        }

        private void mnuShowTargetInfo_Click(object sender, System.EventArgs e) 

        {
            Settings.Instance.ShowTargetInfo = !Settings.Instance.ShowTargetInfo;

            mnuShowTargetInfo.Checked = Settings.Instance.ShowTargetInfo;
            mnuShowTargetInfo2.Checked = Settings.Instance.ShowTargetInfo;

            if (mapCon != null)

                mapCon.Invalidate();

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

        private void mnuAutoSelectEQTarget_Click(object sender, System.EventArgs e) 

        {
            Settings.Instance.AutoSelectEQTarget = !Settings.Instance.AutoSelectEQTarget;
            
            mnuAutoSelectEQTarget.Checked = Settings.Instance.AutoSelectEQTarget;
            mnuAutoSelectEQTarget2.Checked = Settings.Instance.AutoSelectEQTarget;

        }

        private void mnuGlobalAlerts_Click(object sender, System.EventArgs e) 

        {

            filters.editAlertFile("global");

        }

        private void mnuShowNPCs_Click(object sender, System.EventArgs e)

        {

            mnuShowNPCs.Checked = !mnuShowNPCs.Checked;

            Settings.Instance.ShowNPCs = mnuShowNPCs.Checked;

            comm.UpdateHidden();

        }

        private void mnuShowLookupText_Click(object sender, System.EventArgs e)

        {

            mnuShowLookupText.Checked = !mnuShowLookupText.Checked;

            Settings.Instance.ShowLookupText = mnuShowLookupText.Checked;

            comm.UpdateHidden();

        }
        private void mnuAlwaysOnTop_Click(object sender, System.EventArgs e)

        {

            mnuAlwaysOnTop.Checked = !mnuAlwaysOnTop.Checked;

            Settings.Instance.AlwaysOnTop = mnuAlwaysOnTop.Checked;

            if (mnuAlwaysOnTop.Checked)
            {
                this.TopMost = true;
                this.TopLevel = true;
            } else
            {
                this.TopMost = false;
            }


        }

        private void mnuShowLookupNumber_Click(object sender, System.EventArgs e)

        {

            mnuShowLookupNumber.Checked = !mnuShowLookupNumber.Checked;

            Settings.Instance.ShowLookupNumber = mnuShowLookupNumber.Checked;

            comm.UpdateHidden();

        }

        private void mnuShowCorpses_Click(object sender, System.EventArgs e)

        {

            mnuShowCorpses.Checked = !mnuShowCorpses.Checked;

            Settings.Instance.ShowCorpses = mnuShowCorpses.Checked;

            comm.UpdateHidden();

        }

        private void mnuShowPlayers_Click(object sender, System.EventArgs e)

        {

            mnuShowPlayers.Checked = !mnuShowPlayers.Checked;

            Settings.Instance.ShowPlayers = mnuShowPlayers.Checked;

            comm.UpdateHidden();

        }

        private void mnuShowInvis_Click(object sender, System.EventArgs e)

        {

            mnuShowInvis.Checked = !mnuShowInvis.Checked;

            Settings.Instance.ShowInvis = mnuShowInvis.Checked;

            comm.UpdateHidden();

        }

        private void mnuShowMounts_Click(object sender, System.EventArgs e)

        {

            mnuShowMounts.Checked = !mnuShowMounts.Checked;

            Settings.Instance.ShowMounts = mnuShowMounts.Checked;

            comm.UpdateHidden();
        }

        private void mnuShowFamiliars_Click(object sender, System.EventArgs e)

        {

            mnuShowFamiliars.Checked = !mnuShowFamiliars.Checked;

            Settings.Instance.ShowFamiliars = mnuShowFamiliars.Checked;

            comm.UpdateHidden();
        }

        private void mnuShowPets_Click(object sender, System.EventArgs e)

        {

            mnuShowPets.Checked = !mnuShowPets.Checked;

            Settings.Instance.ShowPets = mnuShowPets.Checked;

            comm.UpdateHidden();

        }     

        private void mnuTargetInfoFont_Click(object sender, System.EventArgs e) 

        {

            fontDialog1.Font = mapCon.lblMobInfo.Font;

            fontDialog1.ShowApply = true;

            if(fontDialog1.ShowDialog() != DialogResult.Cancel) 

            {

                mapCon.lblMobInfo.Font = fontDialog1.Font;

                mapCon.lblGameClock.Font = new System.Drawing.Font(fontDialog1.Font.FontFamily.Name,fontDialog1.Font.Size, FontStyle.Bold);

                Settings.Instance.TargetInfoFontSize = fontDialog1.Font.Size;

                Settings.Instance.TargetInfoFontName = fontDialog1.Font.FontFamily.Name;

                Settings.Instance.TargetInfoFontStyle = fontDialog1.Font.Style;

            }

        }

        private void mnuShowSpawnPoints_Click(object sender, System.EventArgs e) 

        {
            if (sender.Equals(mnuShowSpawnPoints))
            {
                mnuShowSpawnPoints.Checked = !mnuShowSpawnPoints.Checked;
                mnuShowSpawnPoints2.Checked = mnuShowSpawnPoints.Checked;
            }
            else
            {
                mnuShowSpawnPoints2.Checked = !mnuShowSpawnPoints2.Checked;
                mnuShowSpawnPoints.Checked = mnuShowSpawnPoints2.Checked;
            }

            if (mnuShowSpawnPoints.Checked)

            {

                Settings.Instance.DrawOptions = Settings.Instance.DrawOptions | DrawOptions.SpawnTimers;

            }

            else

            {

                Settings.Instance.DrawOptions = Settings.Instance.DrawOptions & (DrawOptions.DrawAll ^ DrawOptions.SpawnTimers);

            }

        }

        private void mnuIPAddress1_Click(object sender, System.EventArgs e) 

        {

            ResetMenu(1);

            Restart();

        }

        private void mnuIPAddress2_Click(object sender, System.EventArgs e) 

        {

            ResetMenu(2);

            Restart();

        }

        private void mnuIPAddress3_Click(object sender, System.EventArgs e) 

        {

            ResetMenu(3);

            Restart();

        }

        private void mnuIPAddress4_Click(object sender, System.EventArgs e) 

        {

            ResetMenu(4);

            Restart();

        }

        private void mnuIPAddress5_Click(object sender, System.EventArgs e) 

        {

            ResetMenu(5);

            Restart();

        }

        private void ResetMenu(int isCheck) 

        {

            mnuIPAddress1.Checked = false;

            mnuIPAddress2.Checked = false;

            mnuIPAddress3.Checked = false;

            mnuIPAddress4.Checked = false;

            mnuIPAddress5.Checked = false;

            Settings.Instance.CurrentIPAddress = isCheck;

            switch (isCheck) 

            {

                case 1: {mnuIPAddress1.Checked = true; currentIPAddress = Settings.Instance.IPAddress1; break;}

                case 2: {mnuIPAddress2.Checked = true; currentIPAddress = Settings.Instance.IPAddress2; break;}

                case 3: {mnuIPAddress3.Checked = true; currentIPAddress = Settings.Instance.IPAddress3; break;}

                case 4: {mnuIPAddress4.Checked = true; currentIPAddress = Settings.Instance.IPAddress4; break;}

                case 5: {mnuIPAddress5.Checked = true; currentIPAddress = Settings.Instance.IPAddress5; break;}

            }

        } 

        private void Restart() 

        {
            comm.StopListening();

            if (bIsRunning)

                StopListening();

            StartListening();

        }

        private void mnuCharRefresh_Click(object sender, System.EventArgs e)

        {

            colProcesses.Clear();

            mnuChar1.Visible = false;

            mnuChar1.Text = "Char 1";

            mnuChar2.Visible = false;

            mnuChar2.Text = "Char 2";

            mnuChar3.Visible = false;

            mnuChar3.Text = "Char 3";

            mnuChar4.Visible = false;

            mnuChar4.Text = "Char 4";

            mnuChar5.Visible = false;

            mnuChar5.Text = "Char 5";

            mnuChar6.Visible = false;

            mnuChar6.Text = "Char 6";

            mnuChar7.Visible = false;

            mnuChar7.Text = "Char 7";

            mnuChar8.Visible = false;

            mnuChar8.Text = "Char 8";

            mnuChar9.Visible = false;

            mnuChar9.Text = "Char 9";

            mnuChar10.Visible = false;

            mnuChar10.Text = "Char 10";

            mnuChar11.Visible = false;

            mnuChar11.Text = "Char 11";

            mnuChar12.Visible = false;

            mnuChar12.Text = "Char 12";


            comm.CharRefresh();

        }

        private void SwitchCharacter(int CharacterIndex)

        {

            if (colProcesses.Count>=CharacterIndex)

            {

                ProcessInfo PI = (ProcessInfo) colProcesses[CharacterIndex-1];
                
                comm.SwitchCharacter(PI);

            }

        }



        private void mnuChar1_Click(object sender, System.EventArgs e)
        {
            if (!mnuChar1.Checked && comm.CanSwitchChars())
                SwitchCharacter(1);
        }



        private void mnuChar2_Click(object sender, System.EventArgs e)
        {
            if (!mnuChar2.Checked && comm.CanSwitchChars())
                SwitchCharacter(2);
        }



        private void mnuChar3_Click(object sender, System.EventArgs e)

        {
             SwitchCharacter(3);
        }



        private void mnuChar4_Click(object sender, System.EventArgs e)

        {
             SwitchCharacter(4);
        }



        private void mnuChar5_Click(object sender, System.EventArgs e)

        {
             SwitchCharacter(5);
        }



        private void mnuChar6_Click(object sender, System.EventArgs e)
        {
            SwitchCharacter(6);
        }



        private void mnuChar7_Click(object sender, EventArgs e)
        {
            SwitchCharacter(7);
        }



        private void mnuChar8_Click(object sender, EventArgs e)
        {
            SwitchCharacter(8);
        }
       

        private void mnuKeepCentered_Click(object sender, System.EventArgs e)

        {

            Settings.Instance.KeepCentered = !Settings.Instance.KeepCentered;

            mnuKeepCentered.Checked = Settings.Instance.KeepCentered;
            mnuKeepCentered2.Checked = Settings.Instance.KeepCentered;

        }

        public void ReAdjust()
        {
            if (mapCon !=null)
                mapCon.ReAdjust();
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

            if (this.toolStripLookupBox.Text.Length > 0 && toolStripLookupBox.Text != "Mob Search")

                eq.MarkLookups("0:" + this.toolStripLookupBox.Text.Replace(" ", "_"), bFilter0);

            if (this.toolStripLookupBox1.Text.Length > 0 && toolStripLookupBox1.Text != "Mob Search")

                eq.MarkLookups("1:" + this.toolStripLookupBox1.Text.Replace(" ", "_"), bFilter1);

            if (this.toolStripLookupBox2.Text.Length > 0 && toolStripLookupBox2.Text != "Mob Search")

                eq.MarkLookups("2:" + this.toolStripLookupBox2.Text.Replace(" ", "_"), bFilter2);

            if (this.toolStripLookupBox3.Text.Length > 0 && toolStripLookupBox3.Text != "Mob Search")

                eq.MarkLookups("3:" + this.toolStripLookupBox3.Text.Replace(" ", "_"), bFilter3);

            if (this.toolStripLookupBox4.Text.Length > 0 && toolStripLookupBox4.Text != "Mob Search")

                eq.MarkLookups("4:" + this.toolStripLookupBox4.Text.Replace(" ", "_"), bFilter4);

            if (this.toolStripLookupBox5.Text.Length > 0 && toolStripLookupBox5.Text != "Mob Search")

                eq.MarkLookups("5:" + this.toolStripLookupBox5.Text.Replace(" ", "_"), bFilter5);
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

            fontDialog1.Font = mapCon.drawFont;

            fontDialog1.ShowApply = true;

            if(fontDialog1.ShowDialog() != DialogResult.Cancel) 

            {

                mapCon.drawFont = fontDialog1.Font;

                Settings.Instance.MapLabelFontSize = fontDialog1.Font.Size;

                Settings.Instance.MapLabelFontName = fontDialog1.Font.FontFamily.Name;

                Settings.Instance.MapLabelFontStyle = fontDialog1.Font.Style;

                mapCon.drawFont1 = new Font(Settings.Instance.MapLabelFontName, Settings.Instance.MapLabelFontSize * 0.9f, Settings.Instance.MapLabelFontStyle);
                mapCon.drawFont3 = new Font(Settings.Instance.MapLabelFontName, Settings.Instance.MapLabelFontSize * 1.1f, Settings.Instance.MapLabelFontStyle);

                //map.ClearMap();      

            }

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

        public void addMapText(string textToAdd)
        {
            frmAddMapText mapBox = new frmAddMapText();
            mapBox.txtColr = Settings.Instance.SelectedAddMapText;
            string new_text = textToAdd.Replace("#","");

            if (addTextFormLocation.X != 0 && addTextFormLocation.Y != 0)
            {
                mapBox.StartPosition = FormStartPosition.Manual;
                mapBox.Location = addTextFormLocation;
            }

            if (new_text.Length > 0)
                mapBox.txtAdd = new_text;
            else
                mapBox.txtAdd = "Enter Text Label";
            mapBox.txtBkg = Settings.Instance.BackColor;
            if (mapnameWithLabels.Length > 4  && (mapnameWithLabels.EndsWith(".txt") || mapnameWithLabels.EndsWith(".map")))
            {
                int lastSlashIndex = mapnameWithLabels.LastIndexOf("\\");
                if (lastSlashIndex > 0)
                {
                    mapBox.mapName = "Add to Map: ";
                    mapBox.mapName += mapnameWithLabels.Substring(lastSlashIndex + 1);
                }
                else
                {
                    return;
                }
            }
            else
            {
                // we dont have a good map name
                return;
            }

            mapBox.updateColorBoxes();
            addTextFormLocation = mapBox.Location;
            if (mapBox.ShowDialog() == DialogResult.OK)
            {
                // save selected color
                if (Settings.Instance.SelectedAddMapText != mapBox.txtColr)
                    Settings.Instance.SelectedAddMapText = mapBox.txtColr;
                // we have a valid addition of text
                new_text = mapBox.txtAdd.TrimEnd('_', ' ');
                
                // add it to map now
                if (new_text.Length > 0)
                {
                    if(mapnameWithLabels.EndsWith(".txt")) {

                        MapText work = new MapText();
                        work.text = new_text;
                        work.x = (int)alertX;
                        work.y = (int)alertY;
                        work.z = (int)alertZ;
                        work.size = mapBox.txtSize;
                        work.color = new SolidBrush(mapBox.txtColr);
                        work.draw_color = MapColors.GetDistinctColor(work.color);
                        eq.zoneMap.AddMapText(work);

                        // string to append to map file
                        new_text = new_text.Replace(" ", "_");
                        string soe_maptext = String.Format("P {0:f4}, {1:f4}, {2:f4}, {3}, {4}, {5}, {6}, {7}\n", this.alertX * -1, this.alertY * -1, this.alertZ, mapBox.txtColr.R, mapBox.txtColr.G, mapBox.txtColr.B, mapBox.txtSize, new_text);
                        if (DialogResult.Yes == MessageBox.Show("Do you want to write the label to " + mapBox.mapName + "?" + Environment.NewLine + Environment.NewLine + soe_maptext, "Write label to map file?", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1))
                            File.AppendAllText(mapnameWithLabels, soe_maptext);
                        else
                            eq.zoneMap.DeleteMapText(work);
                    }
                    else if (mapnameWithLabels.EndsWith(".map"))
                    {
                        // string to append to .map file
                        string seq_maptext = String.Format("P,{0},{1},{2:f0},{3:f0},{4:f0}\n", new_text, mapBox.txtColr.Name, alertX, alertY, alertZ);
                        
                        MapText work = new MapText();
                        work.text = new_text;
                        work.x = (int)alertX;
                        work.y = (int)alertY;
                        work.z = (int)alertZ;
                        work.color = new SolidBrush(mapBox.txtColr);
                        work.draw_color = MapColors.GetDistinctColor(work.color);
                        eq.zoneMap.AddMapText(work);

                        if (DialogResult.Yes == MessageBox.Show("Do you want to write the label to " + mapBox.mapName + "?" + Environment.NewLine + Environment.NewLine + seq_maptext, "Write label to map file?", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1))
                            File.AppendAllText(mapnameWithLabels, seq_maptext);
                        else
                            eq.zoneMap.DeleteMapText(work);
                    }

                }
            }
        }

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



        private void mnuShowZoneText_Click(object sender, EventArgs e)

        {
            if (sender.Equals(mnuShowZoneText))
            {
                mnuShowZoneText.Checked = !mnuShowZoneText.Checked;
                mnuShowZoneText2.Checked = mnuShowZoneText.Checked;
            }
            else
            {
                mnuShowZoneText2.Checked = !mnuShowZoneText2.Checked;
                mnuShowZoneText.Checked = mnuShowZoneText2.Checked;
            }
            

            if (mnuShowZoneText.Checked)

            {

                Settings.Instance.DrawOptions = Settings.Instance.DrawOptions | DrawOptions.ZoneText;

            }

            else

            {

                Settings.Instance.DrawOptions = Settings.Instance.DrawOptions & (DrawOptions.DrawAll ^ DrawOptions.ZoneText);

            }

            DrawOpts = Settings.Instance.DrawOptions;

            if (mapCon != null)

                mapCon.Invalidate();

        }


        private void mnuMapReset_Click(object sender, EventArgs e)

        {

            mapCon.MapReset();

        }


        private void mnuShowLayer1_Click(object sender, EventArgs e)

        {
            if (sender.Equals(mnuShowLayer1))
            {
                mnuShowLayer1.Checked = !mnuShowLayer1.Checked;
                mnuShowLayer21.Checked = mnuShowLayer1.Checked;
            }
            else
            {
                mnuShowLayer21.Checked = !mnuShowLayer21.Checked;
                mnuShowLayer1.Checked = mnuShowLayer21.Checked;
            }

            Settings.Instance.ShowLayer1 = mnuShowLayer1.Checked;

            string f = Settings.Instance.MapDir + "\\" + eq.zoneMap.shortname;
            bool foundmap = false;
            if (loadmap(f + ".txt"))
                foundmap = true;

            if (Settings.Instance.ShowLayer1 && loadmap(f + "_1.txt"))
                foundmap = true;

            if (Settings.Instance.ShowLayer2 && loadmap(f + "_2.txt"))
                foundmap = true;

            if (Settings.Instance.ShowLayer3 && loadmap(f + "_3.txt"))
                foundmap = true;

        }




        private void mnuShowLayer2_Click(object sender, EventArgs e)

        {
            if (sender.Equals(mnuShowLayer2))
            {
                mnuShowLayer2.Checked = !mnuShowLayer2.Checked;
                mnuShowLayer22.Checked = mnuShowLayer2.Checked;
            }
            else
            {
                mnuShowLayer22.Checked = !mnuShowLayer22.Checked;
                mnuShowLayer2.Checked = mnuShowLayer22.Checked;
            }


            Settings.Instance.ShowLayer2 = mnuShowLayer2.Checked;

            string f = Settings.Instance.MapDir + "\\" + eq.zoneMap.shortname;
            bool foundmap = false;
            if (loadmap(f + ".txt"))
                foundmap = true;

            if (Settings.Instance.ShowLayer1 && loadmap(f + "_1.txt"))
                foundmap = true;

            if (Settings.Instance.ShowLayer2 && loadmap(f + "_2.txt"))
                foundmap = true;

            if (Settings.Instance.ShowLayer3 && loadmap(f + "_3.txt"))
                foundmap = true;

        }

        private void mnuShowLayer3_Click(object sender, EventArgs e)

        {
            if (sender.Equals(mnuShowLayer3))
            {
                mnuShowLayer3.Checked = !mnuShowLayer3.Checked;
                mnuShowLayer23.Checked = mnuShowLayer3.Checked;
            }
            else
            {
                mnuShowLayer23.Checked = !mnuShowLayer23.Checked;
                mnuShowLayer3.Checked = mnuShowLayer23.Checked;
            }

            Settings.Instance.ShowLayer3 = mnuShowLayer3.Checked;

            string f = Settings.Instance.MapDir + "\\" + eq.zoneMap.shortname;
            bool foundmap = false;
            if (loadmap(f + ".txt"))
                foundmap = true;

            if (Settings.Instance.ShowLayer1 && loadmap(f + "_1.txt"))
                foundmap = true;

            if (Settings.Instance.ShowLayer2 && loadmap(f + "_2.txt"))
                foundmap = true;

            if (Settings.Instance.ShowLayer3 && loadmap(f + "_3.txt"))
                foundmap = true;

        }


        private void mnuSodTitanium_Click(object sender, EventArgs e)

        {

            mnuConSoD.Checked = true;

            mnuConSoF.Checked = false;

            mnuConDefault.Checked = false;

            Settings.Instance.SoDCon = true;

            Settings.Instance.SoFCon = false;

            Settings.Instance.DefaultCon = false;

            eq.fillConColors(this);

            eq.UpdateMobListColors();

            

        }



        private void mnuConDefault_Click(object sender, EventArgs e)

        {

            mnuConSoD.Checked = false;

            mnuConSoF.Checked = false;

            mnuConDefault.Checked = true;

            Settings.Instance.SoDCon = false;

            Settings.Instance.SoFCon = false;

            Settings.Instance.DefaultCon = true;

            eq.fillConColors(this);

            eq.UpdateMobListColors();

        }



        private void mnuConSoF_Click(object sender, EventArgs e)

        {

            mnuConSoD.Checked = false;

            mnuConSoF.Checked = true;

            mnuConDefault.Checked = false;

            Settings.Instance.SoDCon = false;

            Settings.Instance.SoFCon = true;

            Settings.Instance.DefaultCon = false;

            eq.fillConColors(this);

            eq.UpdateMobListColors();

        }



        private void mnuShowPCNames_Click(object sender, EventArgs e)

        {

            Settings.Instance.ShowPCNames = !Settings.Instance.ShowPCNames;

            mnuShowPCNames.Checked = Settings.Instance.ShowPCNames;
            mnuShowPCNames2.Checked = Settings.Instance.ShowPCNames;

        }



        private void mnuShowNPCNames_Click(object sender, EventArgs e)

        {

            Settings.Instance.ShowNPCNames = !Settings.Instance.ShowNPCNames;

            mnuShowNPCNames.Checked = Settings.Instance.ShowNPCNames;
            mnuShowNPCNames2.Checked = Settings.Instance.ShowNPCNames;

        }



        private void mnuShowNPCCorpseNames_Click(object sender, EventArgs e)

        {

            Settings.Instance.ShowNPCCorpseNames = !Settings.Instance.ShowNPCCorpseNames;

            mnuShowNPCCorpseNames.Checked = Settings.Instance.ShowNPCCorpseNames;
            mnuShowNPCCorpseNames2.Checked = Settings.Instance.ShowNPCCorpseNames;

        }



        private void mnuShowPlayerCorpseNames_Click(object sender, EventArgs e)

        {

            Settings.Instance.ShowPlayerCorpseNames = !Settings.Instance.ShowPlayerCorpseNames;

            mnuShowPlayerCorpseNames.Checked = Settings.Instance.ShowPlayerCorpseNames;
            mnuShowPlayerCorpseNames2.Checked = Settings.Instance.ShowPlayerCorpseNames;

        }

        private void mnuFilterMapLines_Click(object sender, EventArgs e)

        {

            Settings.Instance.FilterMapLines = !Settings.Instance.FilterMapLines;

            mnuFilterMapLines.Checked = Settings.Instance.FilterMapLines;
            mnuFilterMapLines2.Checked = Settings.Instance.FilterMapLines;

        }

        private void mnuFilterMapText_Click(object sender, EventArgs e)
        {

            Settings.Instance.FilterMapText = !Settings.Instance.FilterMapText;

            mnuFilterMapText.Checked = Settings.Instance.FilterMapText;
            mnuFilterMapText2.Checked = Settings.Instance.FilterMapText;

        }

        private void mnuFilterNPCs_Click(object sender, EventArgs e)

        {

            Settings.Instance.FilterNPCs = !Settings.Instance.FilterNPCs;

            mnuFilterNPCs.Checked = Settings.Instance.FilterNPCs;
            mnuFilterNPCs2.Checked = Settings.Instance.FilterNPCs;

        }



        private void mnuFilterPlayers_Click(object sender, EventArgs e)

        {

            Settings.Instance.FilterPlayers = !Settings.Instance.FilterPlayers;

            mnuFilterPlayers.Checked = Settings.Instance.FilterPlayers;
            mnuFilterPlayers2.Checked = Settings.Instance.FilterPlayers;

        }



        private void mnuFilterSpawnPoints_Click(object sender, EventArgs e)

        {

            Settings.Instance.FilterSpawnPoints = !Settings.Instance.FilterSpawnPoints;

            mnuFilterSpawnPoints.Checked = Settings.Instance.FilterSpawnPoints;
            mnuFilterSpawnPoints2.Checked = Settings.Instance.FilterSpawnPoints;

        }

        private void mnuFilterPlayerCorpses_Click(object sender, EventArgs e)

        {

            Settings.Instance.FilterPlayerCorpses = !Settings.Instance.FilterPlayerCorpses;

            mnuFilterPlayerCorpses.Checked = Settings.Instance.FilterPlayerCorpses;
            mnuFilterPlayerCorpses2.Checked = Settings.Instance.FilterPlayerCorpses;

        }

        private void mnuFilterGroundItems_Click(object sender, EventArgs e)
        {

            Settings.Instance.FilterGroundItems = !Settings.Instance.FilterGroundItems;

            mnuFilterGroundItems.Checked = Settings.Instance.FilterGroundItems;
            mnuFilterGroundItems2.Checked = Settings.Instance.FilterGroundItems;

        }

        private void mnuFilterNPCCorpses_Click(object sender, EventArgs e)

        {

            Settings.Instance.FilterNPCCorpses = !Settings.Instance.FilterNPCCorpses;

            mnuFilterNPCCorpses.Checked = Settings.Instance.FilterNPCCorpses;
            mnuFilterNPCCorpses2.Checked = Settings.Instance.FilterNPCCorpses;

        }

        private void mnuShowPVP_Click(object sender, EventArgs e)

        {

            Settings.Instance.ShowPVP = !Settings.Instance.ShowPVP;

            mnuShowPVP.Checked = Settings.Instance.ShowPVP;
            mnuShowPVP2.Checked = Settings.Instance.ShowPVP;

        }

        private void mnuShowPVPLevel_Click(object sender, EventArgs e)

        {

            Settings.Instance.ShowPVPLevel = !Settings.Instance.ShowPVPLevel;

            mnuShowPVPLevel.Checked = Settings.Instance.ShowPVPLevel;
            mnuShowPVPLevel2.Checked = Settings.Instance.ShowPVPLevel;

        }



        private void mnuShowNPCLevels_Click(object sender, EventArgs e)

        {

            Settings.Instance.ShowNPCLevels = !Settings.Instance.ShowNPCLevels;

            mnuShowNPCLevels.Checked = Settings.Instance.ShowNPCLevels;
            mnuShowNPCLevels2.Checked = Settings.Instance.ShowNPCLevels;

        }



        private void mnuAutoExpand_Click(object sender, EventArgs e)

        {

            Settings.Instance.AutoExpand = !Settings.Instance.AutoExpand;

            mnuAutoExpand.Checked = Settings.Instance.AutoExpand;
            mnuAutoExpand2.Checked = Settings.Instance.AutoExpand;

        }



        private void mnuSaveSpawnLog_Click(object sender, EventArgs e)

        {

            mnuSaveSpawnLog.Checked = !mnuSaveSpawnLog.Checked;

            Settings.Instance.SaveSpawnLogs = mnuSaveSpawnLog.Checked;

        }



        private void mnuSpawnCountdown_Click(object sender, EventArgs e)

        {

            Settings.Instance.SpawnCountdown = !Settings.Instance.SpawnCountdown;
            
            mnuSpawnCountdown.Checked = Settings.Instance.SpawnCountdown;
            mnuSpawnCountdown2.Checked = Settings.Instance.SpawnCountdown;

        }



        private void mnuShowPCCorpses_Click(object sender, EventArgs e)

        {

            mnuShowPCCorpses.Checked = !mnuShowPCCorpses.Checked;

            Settings.Instance.ShowPCCorpses = mnuShowPCCorpses.Checked;

            comm.UpdateHidden();
        }



        private void mnuShowMyCorpse_Click(object sender, EventArgs e)

        {

            mnuShowMyCorpse.Checked = !mnuShowMyCorpse.Checked;

            Settings.Instance.ShowMyCorpse = mnuShowMyCorpse.Checked;

            comm.UpdateHidden();

        }

        private void mnuForceDistinctText_Click(object sender, EventArgs e)
        {
            Settings.Instance.ForceDistinctText = !Settings.Instance.ForceDistinctText;

            mnuForceDistinctText.Checked = Settings.Instance.ForceDistinctText;
            mnuForceDistinctText2.Checked = Settings.Instance.ForceDistinctText;

            resetMapPens();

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

        private void mnuShowMenuBar_Click(object sender, EventArgs e)
        {
            Settings.Instance.ShowMenuBar = !Settings.Instance.ShowMenuBar;

            mnuShowMenuBar.Checked = Settings.Instance.ShowMenuBar;
            this.mnuViewMenuBar.Checked = Settings.Instance.ShowMenuBar;

            if (Settings.Instance.ShowMenuBar)
            {
                this.mnuMainMenu.Show();
            }
            else
            {
                this.mnuMainMenu.Hide();
            }
        }

        private void menuItem5_Click(object sender, EventArgs e)
        {
            this.addMapText("Testing");
        }

        private void mnuViewStatusBar_Click(object sender, EventArgs e)
        {
            Settings.Instance.ShowStatusBar = !Settings.Instance.ShowStatusBar;

            this.mnuViewStatusBar.Checked = Settings.Instance.ShowStatusBar;
            if (Settings.Instance.ShowStatusBar)
                this.statusBarStrip.Show();
            else
                this.statusBarStrip.Hide();
        }

        private void mnuViewDepthFilterToolBar_Click(object sender, EventArgs e)
        {
            Settings.Instance.ShowToolBar = !Settings.Instance.ShowToolBar;

            this.mnuViewDepthFilterBar.Checked = Settings.Instance.ShowToolBar;
            if (Settings.Instance.ShowToolBar)
            {
                this.toolBarStrip.Show();
            }
            else
            {
                this.toolBarStrip.Hide();
            }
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

        private void toolStripResetLookup_Click(object sender, EventArgs e)
        {
            this.toolStripLookupBox.Text = "";
            this.toolStripLookupBox.Focus();
            eq.MarkLookups("0:");
        }
        private void toolStripResetLookup1_Click(object sender, EventArgs e)
        {
            this.toolStripLookupBox1.Text = "";
            this.toolStripLookupBox1.Focus();
            eq.MarkLookups("1:");
        }
        private void toolStripResetLookup2_Click(object sender, EventArgs e)
        {
            this.toolStripLookupBox2.Text = "";
            this.toolStripLookupBox2.Focus();
            eq.MarkLookups("2:");
        }
        private void toolStripResetLookup3_Click(object sender, EventArgs e)
        {
            this.toolStripLookupBox3.Text = "";
            this.toolStripLookupBox3.Focus();
            eq.MarkLookups("3:");
        }
        private void toolStripResetLookup4_Click(object sender, EventArgs e)
        {
            this.toolStripLookupBox4.Text = "";
            this.toolStripLookupBox4.Focus();
            eq.MarkLookups("4:");
        }
        private void toolStripResetLookup5_Click(object sender, EventArgs e)
        {
            this.toolStripLookupBox5.Text = "";
            this.toolStripLookupBox5.Focus();
            eq.MarkLookups("5:");
        }
        private void toolStripCheckLookup_CheckChanged(object sender, EventArgs e)
        {
            if (this.toolStripCheckLookup.Checked)
            {
                this.toolStripCheckLookup.Text = "L";
                bFilter0 = false;
            }
            else
            {
                this.toolStripCheckLookup.Text = "F";
                bFilter0 = true;
            }
            string new_text = toolStripLookupBox.Text.Replace(" ", "_");
            eq.MarkLookups("0:" + new_text, bFilter0);
        }
        private void toolStripCheckLookup1_CheckChanged(object sender, EventArgs e)
        {
            if (this.toolStripCheckLookup1.Checked)
            {
                this.toolStripCheckLookup1.Text = "L";
                bFilter1 = false;
            }
            else
            {
                this.toolStripCheckLookup1.Text = "F";
                bFilter1 = true;
            }
            string new_text = toolStripLookupBox1.Text.Replace(" ", "_");
            eq.MarkLookups("1:" + new_text, bFilter1);
        }
        private void toolStripCheckLookup2_CheckChanged(object sender, EventArgs e)
        {
            if (this.toolStripCheckLookup2.Checked)
            {
                this.toolStripCheckLookup2.Text = "L";
                bFilter2 = false;
            }
            else
            {
                this.toolStripCheckLookup2.Text = "F";
                bFilter2 = true;
            }
            string new_text = toolStripLookupBox2.Text.Replace(" ", "_");
            eq.MarkLookups("2:" + new_text, bFilter2);
        }
        private void toolStripCheckLookup3_CheckChanged(object sender, EventArgs e)
        {
            if (this.toolStripCheckLookup3.Checked)
            {
                this.toolStripCheckLookup3.Text = "L";
                bFilter3 = false;
            }
            else
            {
                this.toolStripCheckLookup3.Text = "F";
                bFilter3 = true;
            }
            string new_text = toolStripLookupBox3.Text.Replace(" ", "_");
            eq.MarkLookups("3:" + new_text, bFilter3);
        }
        private void toolStripCheckLookup4_CheckChanged(object sender, EventArgs e)
        {
            if (this.toolStripCheckLookup4.Checked)
            {
                this.toolStripCheckLookup4.Text = "L";
                bFilter4 = false;
            }
            else
            {
                this.toolStripCheckLookup4.Text = "F";
                bFilter4 = true;
            }
            string new_text = toolStripLookupBox4.Text.Replace(" ", "_");
            eq.MarkLookups("4:" + new_text, bFilter4);
        }
        private void toolStripCheckLookup5_CheckChanged(object sender, EventArgs e)
        {
            if (this.toolStripCheckLookup5.Checked)
            {
                this.toolStripCheckLookup5.Text = "L";
                bFilter5 = false;
            }
            else
            { this.toolStripCheckLookup5.Text = "F";
                bFilter5 = true;
            }
            string new_text = toolStripLookupBox5.Text.Replace(" ", "_");
            eq.MarkLookups("5:" + new_text, bFilter5);
        }

        private void toolStripTextBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                if (toolStripLookupBox.Text.Length > 0)
                {
                    string new_text = toolStripLookupBox.Text.Replace(" ", "_");
                    eq.MarkLookups("0:" + new_text, bFilter0);
                    if (mapCon != null)
                        mapCon.Focus();
                }
                else
                {
                    // text is blank, enter was pressed, but leave focus here
                    eq.MarkLookups("0:");
                }

                e.Handled = true;

            }
        }
        private void toolStripTextBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                if (toolStripLookupBox1.Text.Length > 0)
                {
                    string new_text = toolStripLookupBox1.Text.Replace(" ", "_");
                    eq.MarkLookups("1:" + new_text, bFilter1);
                    if (mapCon != null)
                        mapCon.Focus();
                }
                else
                {
                    // text is blank, enter was pressed, but leave focus here
                    eq.MarkLookups("1:");
                }

                e.Handled = true;

            }
        }
        private void toolStripTextBox2_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                if (toolStripLookupBox2.Text.Length > 0)
                {
                    string new_text = toolStripLookupBox2.Text.Replace(" ", "_");
                    eq.MarkLookups("2:" + new_text, bFilter2);
                    if (mapCon != null)
                        mapCon.Focus();
                }
                else
                {
                    // text is blank, enter was pressed, but leave focus here
                    eq.MarkLookups("2:");
                }

                e.Handled = true;

            }
        }
        private void toolStripTextBox3_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                if (toolStripLookupBox3.Text.Length > 0)
                {
                    string new_text = toolStripLookupBox3.Text.Replace(" ", "_");
                    eq.MarkLookups("3:" + new_text, bFilter3);
                    if (mapCon != null)
                        mapCon.Focus();
                }
                else
                {
                    // text is blank, enter was pressed, but leave focus here
                    eq.MarkLookups("3:");
                }

                e.Handled = true;

            }
        }
        private void toolStripTextBox4_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                if (toolStripLookupBox4.Text.Length > 0)
                {
                    string new_text = toolStripLookupBox4.Text.Replace(" ", "_");
                    eq.MarkLookups("4:" + new_text, bFilter4);
                    if (mapCon != null)
                        mapCon.Focus();
                }
                else
                {
                    // text is blank, enter was pressed, but leave focus here
                    eq.MarkLookups("4:");
                }

                e.Handled = true;

            }
        }
        private void toolStripTextBox5_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                if (toolStripLookupBox5.Text.Length > 0)
                {
                    string new_text = toolStripLookupBox5.Text.Replace(" ", "_");
                    eq.MarkLookups("5:" + new_text, bFilter5
                        );
                    if (mapCon != null)
                        mapCon.Focus();
                }
                else
                {
                    // text is blank, enter was pressed, but leave focus here
                    eq.MarkLookups("5:");
                }

                e.Handled = true;

            }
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
        private IDockContent GetContentFromPersistString(string persistString)
        {
            if (persistString == "SpawnList")
                return SpawnList;
            else if (persistString == "SpawnTimerList")
                return SpawnTimerList;
            else if (persistString == "GroundSpawnList")
                return GroundItemList;
            else
                return mapPane;
        }

        private void mnuShowListSearchBox_Click(object sender, EventArgs e)
        {
            Settings.Instance.ShowListSearchBox = !Settings.Instance.ShowListSearchBox;

            this.mnuShowListSearchBox.Checked = Settings.Instance.ShowListSearchBox;

            if (Settings.Instance.ShowListSearchBox)
            {
                this.SpawnList.ShowSearchBox();
                this.SpawnTimerList.ShowSearchBox();
                this.GroundItemList.ShowSearchBox();
            }
            else
            {
                this.SpawnList.HideSearchBox();
                this.SpawnTimerList.HideSearchBox();
                this.GroundItemList.HideSearchBox();
            }
        }

        private void mnuSmallTargetInfo_Click(object sender, EventArgs e)
        {        
            Settings.Instance.SmallTargetInfo = !Settings.Instance.SmallTargetInfo;

            mnuSmallTargetInfo.Checked = Settings.Instance.SmallTargetInfo;
            mnuSmallTargetInfo2.Checked = Settings.Instance.SmallTargetInfo;

        }
        private void mnuSmallTargetInfo2_Click(object sender, EventArgs e)
        {
            Settings.Instance.SmallTargetInfo = !Settings.Instance.SmallTargetInfo;

            mnuSmallTargetInfo.Checked = Settings.Instance.SmallTargetInfo;
            mnuSmallTargetInfo2.Checked = Settings.Instance.SmallTargetInfo;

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

        private void mnuAutoConnect_Click(object sender, EventArgs e)
        {
            Settings.Instance.AutoConnect = !Settings.Instance.AutoConnect;
            this.mnuAutoConnect.Checked = Settings.Instance.AutoConnect;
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


        private void toolStripLookupBox_Click(object sender, EventArgs e)
        {
            if (toolStripLookupBox.Text == "Mob Search")
            {
                toolStripLookupBox.Text = "";
                this.toolStripLookupBox.ForeColor = System.Drawing.SystemColors.WindowText;
            }
            
        }
        private void toolStripLookupBox1_Click(object sender, EventArgs e)
        {
            if (toolStripLookupBox1.Text == "Mob Search")
            {
                toolStripLookupBox1.Text = "";
                this.toolStripLookupBox1.ForeColor = System.Drawing.SystemColors.WindowText;
            }

        }
        private void toolStripLookupBox2_Click(object sender, EventArgs e)
        {
            if (toolStripLookupBox2.Text == "Mob Search")
            {
                toolStripLookupBox2.Text = "";
                this.toolStripLookupBox2.ForeColor = System.Drawing.SystemColors.WindowText;
            }

        }
        private void toolStripLookupBox3_Click(object sender, EventArgs e)
        {
            if (toolStripLookupBox3.Text == "Mob Search")
            {
                toolStripLookupBox3.Text = "";
                this.toolStripLookupBox3.ForeColor = System.Drawing.SystemColors.WindowText;
            }

        }
        private void toolStripLookupBox4_Click(object sender, EventArgs e)
        {
            if (toolStripLookupBox4.Text == "Mob Search")
            {
                toolStripLookupBox4.Text = "";
                this.toolStripLookupBox4.ForeColor = System.Drawing.SystemColors.WindowText;
            }

        }
        private void toolStripLookupBox5_Click(object sender, EventArgs e)
        {
            if (toolStripLookupBox5.Text == "Mob Search")
            {
                toolStripLookupBox5.Text = "";
                this.toolStripLookupBox5.ForeColor = System.Drawing.SystemColors.WindowText;
            }

        }
        private void toolStripLookupBox_Leave(object sender, EventArgs e)
        {

            if (toolStripLookupBox.Text.Length > 0)
            {
                if (toolStripLookupBox.Text == "Mob Search")
                {
                    this.toolStripLookupBox.ForeColor = System.Drawing.SystemColors.GrayText;
                    eq.MarkLookups("0:");
                }
                else
                {
                    string new_text = toolStripLookupBox.Text.Replace(" ", "_");
                    eq.MarkLookups("0:" + new_text, bFilter0);
                }
            }
            else
            {
                this.toolStripLookupBox.ForeColor = System.Drawing.SystemColors.GrayText;
                toolStripLookupBox.Text = "Mob Search";
                eq.MarkLookups("0:");
            }
        }

        private void toolStripLookupBox1_Leave(object sender, EventArgs e)
        {

            if (toolStripLookupBox1.Text.Length > 0)
            {
                if (toolStripLookupBox1.Text == "Mob Search")
                {
                    this.toolStripLookupBox1.ForeColor = System.Drawing.SystemColors.GrayText;
                    eq.MarkLookups("1:");
                }
                else
                {
                    string new_text = toolStripLookupBox1.Text.Replace(" ", "_");
                    eq.MarkLookups("1:" + new_text, bFilter1);
                }
            }
            else
            {
                this.toolStripLookupBox1.ForeColor = System.Drawing.SystemColors.GrayText;
                toolStripLookupBox1.Text = "Mob Search";
                eq.MarkLookups("1:");
            }
        }

        private void toolStripLookupBox2_Leave(object sender, EventArgs e)
        {

            if (toolStripLookupBox2.Text.Length > 0)
            {
                if (toolStripLookupBox2.Text == "Mob Search")
                {
                    this.toolStripLookupBox2.ForeColor = System.Drawing.SystemColors.GrayText;
                    eq.MarkLookups("2:");
                }
                else
                {
                    string new_text = toolStripLookupBox2.Text.Replace(" ", "_");
                    eq.MarkLookups("2:" + new_text, bFilter2);
                }
            }
            else
            {
                this.toolStripLookupBox2.ForeColor = System.Drawing.SystemColors.GrayText;
                toolStripLookupBox2.Text = "Mob Search";
                eq.MarkLookups("2:");
            }
        }

        private void toolStripLookupBox3_Leave(object sender, EventArgs e)
        {

            if (toolStripLookupBox3.Text.Length > 0)
            {
                if (toolStripLookupBox3.Text == "Mob Search")
                {
                    this.toolStripLookupBox3.ForeColor = System.Drawing.SystemColors.GrayText;
                    eq.MarkLookups("3:");
                }
                else
                {
                    string new_text = toolStripLookupBox3.Text.Replace(" ", "_");
                    eq.MarkLookups("3:" + new_text, bFilter3);
                }
            }
            else
            {
                this.toolStripLookupBox3.ForeColor = System.Drawing.SystemColors.GrayText;
                toolStripLookupBox3.Text = "Mob Search";
                eq.MarkLookups("3:");
            }
        }

        private void toolStripLookupBox4_Leave(object sender, EventArgs e)
        {

            if (toolStripLookupBox4.Text.Length > 0)
            {
                if (toolStripLookupBox4.Text == "Mob Search")
                {
                    this.toolStripLookupBox4.ForeColor = System.Drawing.SystemColors.GrayText;
                    eq.MarkLookups("4:");
                }
                else
                {
                    string new_text = toolStripLookupBox4.Text.Replace(" ", "_");
                    eq.MarkLookups("4:" + new_text, bFilter4);
                }
            }
            else
            {
                this.toolStripLookupBox4.ForeColor = System.Drawing.SystemColors.GrayText;
                toolStripLookupBox4.Text = "Mob Search";
                eq.MarkLookups("4:");
            }
        }

        private void toolStripLookupBox5_Leave(object sender, EventArgs e)
        {

            if (toolStripLookupBox5.Text.Length > 0)
            {
                if (toolStripLookupBox5.Text == "Mob Search")
                {
                    this.toolStripLookupBox5.ForeColor = System.Drawing.SystemColors.GrayText;
                    eq.MarkLookups("5:");
                }
                else
                {
                    string new_text = toolStripLookupBox5.Text.Replace(" ", "_");
                    eq.MarkLookups("5:" + new_text, bFilter5);
                }
            }
            else
            {
                this.toolStripLookupBox5.ForeColor = System.Drawing.SystemColors.GrayText;
                toolStripLookupBox5.Text = "Mob Search";
                eq.MarkLookups("5:");
            }
        }

      
        
        private void mnuFileMain_DropDownOpening(object sender, EventArgs e)
        {
            // Update the Character Selection list
            // colProcesses.Clear();

            mnuChar1.Visible = false;

            mnuChar1.Text = "Char 1";

            mnuChar2.Visible = false;

            mnuChar2.Text = "Char 2";

            mnuChar3.Visible = false;

            mnuChar3.Text = "Char 3";

            mnuChar4.Visible = false;

            mnuChar4.Text = "Char 4";

            mnuChar5.Visible = false;

            mnuChar5.Text = "Char 5";

            mnuChar6.Visible = false;

            mnuChar6.Text = "Char 6";

            mnuChar7.Visible = false;

            mnuChar7.Text = "Char 7";

            mnuChar8.Visible = false;

            mnuChar8.Text = "Char 8";

            mnuChar9.Visible = false;

            mnuChar9.Text = "Char 9";

            mnuChar10.Visible = false;

            mnuChar10.Text = "Char 10";

            mnuChar11.Visible = false;

            mnuChar11.Text = "Char 11";

            mnuChar12.Visible = false;

            mnuChar12.Text = "Char 12";

            comm.CharRefresh();
        }

        public void StartNewPackets()
        {
            processcount = 0;
        }

        private void mnuChar9_Click(object sender, EventArgs e)
        {
            SwitchCharacter(9);
        }

        private void mnuChar10_Click(object sender, EventArgs e)
        {
            SwitchCharacter(10);
        }

        private void mnuChar11_Click(object sender, EventArgs e)
        {
            SwitchCharacter(11);
        }

        private void mnuChar12_Click(object sender, EventArgs e)
        {
            SwitchCharacter(12);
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



