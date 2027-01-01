using System;


using System.IO;
using System.Linq;

using System.Net;

using System.Drawing;

using System.Reflection;

using System.Collections;

using System.Collections.Generic;

using System.Diagnostics;

using System.Text;

using System.Threading.Tasks;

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

    public partial class frmMain : System.Windows.Forms.Form, IServerEvents

    {

        public string Version = typeof(frmMain).Assembly.GetName().Version.ToString(3);     

        public Filters filters;

        public string curZone = "map_pane";


        public float rawScale = 1.0f;

        public string BaseTitle = "";


        public myseq.MapCon mapCon;

        public myseq.MapPane mapPane;        

        public myseq.ListViewPanel SpawnList;

        public myseq.ListViewPanel SpawnTimerList;

        public myseq.ListViewPanel GroundItemList;

        public MobSearchPanel SearchPanel;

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

        /// <summary>Settings that are not in settings.json, such as the depth filter of each zone.</summary>
        private readonly string configIni;

        /// <summary>The folder with the settings files.</summary>
        private readonly string prefsFolder;

        private readonly Settings settings;

        private WindowLayout layout;

        private ConnectionState connection;

        /// <summary>True while connected to the server.</summary>
        private bool bIsRunning => connection == ConnectionState.Connected;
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

        #region IServerEvents
        void IServerEvents.ReplyStarted() => StartNewPackets();

        void IServerEvents.RecordReceived(SPAWNINFO record, bool updateHidden) => ProcessPacket(record, updateHidden);

        void IServerEvents.ReadFinished()
        {
            ProcessSpawnList();
            ProcessGroundItemList();
        }

        void IServerEvents.ReplyFinished()
        {
            checkMobs();
            eq.CheckRangeAlerts(mapCon.filterpos, mapCon.filterneg);
            mapCon.Invalidate();
        }

        void IServerEvents.ConnectionLost(string message)
        {
            StopListening();
            if (message != null)
                MessageBox.Show(this, message, "Server Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        #endregion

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

            comm.ConnectToServer(address, settings.Port, error =>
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
            Icons.Set(mnuConnect, canStop ? Icons.Disconnect : Icons.Connect);
            Icons.Set(toolStripStartStop, canStop ? Icons.Disconnect : Icons.Connect);
        }

        public frmMain() : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MySEQ"))
        {
        }

        /// <param name="prefsFolder">The folder with the settings files. Tests use one of their own.</param>
        public frmMain(string prefsFolder)
        {
            this.prefsFolder = prefsFolder;
            settings = Settings.Instance;
            // The colors have to be chosen before any window exists. LoadPrefs loads the settings again when the windows can use them.
            settings.Load(Path.Combine(prefsFolder, "settings.json"), OldPrefsFile("prefs.xml"));
            Theme.Use(settings.ColorTheme);
            filters = new Filters(settings);
            mapPane = new MapPane(settings);
            SpawnList = new ListViewPanel(0, settings);
            SpawnTimerList = new ListViewPanel(1, settings);
            GroundItemList = new ListViewPanel(2, settings);
            configIni = Path.Combine(prefsFolder, "config.ini");

            // This shuts up the error messages when running under a debugger

            Control.CheckForIllegalCrossThreadCalls = false;

            eq = new EQData(settings);
            eq.alerts.Sounds = new AlertSounds();
            eq.cfg.UserFolder = Path.Combine(prefsFolder, "cfg");

            comm = new EQCommunications(eq, this, new WindowThread(this));

            map = new EQMap();

            InitializeComponent();
            CreateMobSearchBox();
            eq.spawnProcessor.ShowsWholeMap = () => mapPane.scale.Value == 100M;
            CreateCharacterMenu();
            ShowPlayerChanges();
            serverMenu = new ServerMenu(settings, Restart, mnuIPAddress1, mnuIPAddress2, mnuIPAddress3, mnuIPAddress4, mnuIPAddress5);
            CreateMapLoader();
            CreateSettingMenu();
            CreateThemeMenu();
            SetIcons();
            ScaleToolStrips();
            layout = new WindowLayout(this, dockPanel, settings);

            LogLib.maxLogLevel = LogLevel.DefaultMaxLevel;

            SearchPanel = new MobSearchPanel(eq, settings);

            LoadPrefs();

            LogLib.WriteLine("MySEQ Client Version: " + Version, LogLevel.Info);
            
            LogLib.WriteLine("Loaded settings", LogLevel.Info);

            SMTPSettings.Instance.Load(Path.Combine(prefsFolder, "email.json"), OldPrefsFile("myseq.xml"));
            DiscordSettings.Instance.Load(Path.Combine(prefsFolder, "discord.json"), OldPrefsFile("discord.xml"));
            if (string.IsNullOrEmpty(DiscordSettings.Instance.DiscordWebhookUrl))
                settings.DiscordAlerts = false;
            ShowDiscordAlerts();

            mapCon = mapPane.mapCon;
            
            // Set Map Window Options
            mapPane.DockAreas = ((DockAreas)(DockAreas.Document));
            mapPane.CloseButton = mapPane.CloseButtonVisible = false;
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

            mapPane.SetComponents(this);

            SpawnList.SetComponents(eq,mapCon,mapPane,filters,this);
            SpawnList.ShowFilters(settings.ShowSpawnFilters);

            SpawnTimerList.SetComponents(eq, mapCon, mapPane, filters, this);

            GroundItemList.SetComponents(eq, mapCon, mapPane, filters, this);

            map.SetComponents(SpawnList, SpawnTimerList, GroundItemList, eq);

            SearchPanel.DockStateChanged += SearchPanel_DockStateChanged;
            eq.mobSearches.Changed += MobSearchesChanged;
            map.MapCleared += SearchPanel.ShowFound;

            eq.mobsTimers.SetComponents(map);

            LogLib.WriteLine("Loading Position.Xml", LogLevel.Info);

            // Older versions kept the layout next to the program
            layout.LoadPanels(
                Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "positions.xml"),
                Path.Combine(prefsFolder, "positions.xml"));
            SearchPanel_DockStateChanged(null, null); // the layout may not have the panel

            if (settings.AlwaysOnTop)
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

            timPackets.Interval = settings.UpdateDelay;

            // This is delay that stops emails and alert sounds right after zoning
            timDelayAlerts.Interval = 10000;

            // This is for processing timers, do it once per second.
            timProcessTimers.Interval = 1000;

            SetUpdateSteps();

            this.Text = BaseTitle;

            if (settings.AutoConnect)
                Connect(false);

        }

        /// <summary>Adds a link to the main menu when there is a newer version. The window can be used in the meantime.</summary>
        /// <param name="latestRelease">Where to ask for the latest release. Tests use a server of their own.</param>
        public async Task LookForUpdate(Uri latestRelease)
        {
            if (!settings.CheckForUpdates)
                return;

            // On another thread, because looking up the proxy can take a while
            System.Version current = typeof(frmMain).Assembly.GetName().Version;
            string newer = await Task.Run(() => UpdateCheck.FindNewer(latestRelease, current));
            if (newer == null || IsDisposed)
                return;

            var link = new ToolStripMenuItem("Version " + newer + " is available")
            {
                Name = "mnuNewVersion",
                ToolTipText = "Open the download page",
            };
            link.Click += (sender, e) => WebLink.Open(UpdateCheck.ReleasePage(newer));
            mnuMainMenu.ShowItemToolTips = true;
            mnuMainMenu.Items.Add(link);
        }

        /// <summary>Downloads the maps. Tests use a server of their own.</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public MapPack MapPack { get; set; } = new MapPack();

        /// <summary>Adds an item to the main menu when there are newer maps than those the user downloaded.</summary>
        public async Task LookForNewMaps()
        {
            if (!settings.CheckForNewMaps)
                return;

            string folder = settings.MapDir;
            string newer = await Task.Run(() => MapPack.FindNewer(folder));
            if (newer == null || IsDisposed || folder != settings.MapDir || MapPack.InstalledVersion(folder) == newer)
                return;

            var link = new ToolStripMenuItem("New maps are available") { Name = "mnuNewMaps", ToolTipText = "Download the latest maps" };
            link.Click += mnuDownloadMaps_Click;
            mnuMainMenu.ShowItemToolTips = true;
            mnuMainMenu.Items.Add(link);
        }

        /// <summary>Asks once whether to download maps, if there are none.</summary>
        public void OfferMaps()
        {
            if (!settings.OfferMaps || MapPack.HasZoneMaps(settings.MapDir))
                return;

            if (MessageBox.Show(this, "You have no zone maps yet. Do you want to download Good's Maps for all zones?" + Environment.NewLine + Environment.NewLine +
                "You can also do this later with File, Download Maps.", "Download maps?", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                mnuDownloadMaps_Click(this, EventArgs.Empty);
            else
                settings.OfferMaps = false;
        }

        private void mnuDownloadMaps_Click(object sender, EventArgs e)
        {
            using (var window = new MapDownloadWindow(MapPack, settings.MapDir))
            {
                window.ShowDialog(this);
                if (window.Installed)
                    UseNewMaps(window.Folder);
            }
        }

        /// <summary>Shows the map of the zone again, after maps were downloaded to the folder.</summary>
        public void UseNewMaps(string folder)
        {
            settings.MapDir = folder;
            mnuMainMenu.Items.RemoveByKey("mnuNewMaps");
            ReloadMap();
        }

        /// <summary>The path of a settings file from before 3.0.0. Even older versions kept these next to the program.</summary>
        private string OldPrefsFile(string name)
        {
            string file = Path.Combine(prefsFolder, name);
            return File.Exists(file) ? file : name;
        }

        private void frmMain_Closing(object sender, CancelEventArgs e)

        {
            eq.mobsTimers.SaveChanges();

            if (settings.SaveOnExit)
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

            if (settings.ShowZoneName && eq.zoneMap.longname.Length > 0 && eq.zoneMap.longname != "map_pane")

                this.Text += " - " + eq.zoneMap.longname; 

            if (settings.ShowCharName && eq.playerinfo != null && eq.playerinfo.Name.Length > 1)

                this.Text += " - " + eq.playerinfo.Name;

        }

        private void LoadPrefs()

        {

            //SetGridInterval();

            settings.Load(Path.Combine(prefsFolder, "settings.json"), OldPrefsFile("prefs.xml"));

            // Always want these off on starting up.

            settings.CollectMobTrails = false;

            settings.EmailAlerts = false;

            settings.DepthFilter = false;

            SetGridInterval();

            layout.RestoreWindow();

            if (settings.TitleBar.ToString().Length > 0)

                BaseTitle = settings.TitleBar;

            settingMenu.Update();
            UpdateConMenu();
            ShowDepthFilter();
            SetFollowOption(settings.FollowOption);
            ShowListGridLines();
            if (!settings.ShowListSearchBox)
                ShowListSearchBoxes();
            ShowBars();

            if (settings.CurrentIPAddress == 0 && settings.IPAddress1.Length > 0)

                settings.CurrentIPAddress = 1;

            serverMenu.Update();

            
            eq.alerts.LoadSpawnInfo();

            // SpawnList

            SpawnList.listView.BackColor = Theme.ListBackground(settings);

            SpawnTimerList.listView.BackColor = Theme.ListBackground(settings);

            GroundItemList.listView.BackColor = Theme.ListBackground(settings);
            SearchPanel.SetBackColor(Theme.ListBackground(settings));

            LogLib.maxLogLevel = settings.MaxLogLevel;



            DataFolders.ReplaceMissing(settings, AppDomain.CurrentDomain.BaseDirectory);

            DrawOpts = settings.DrawOptions;

            timProcessTimers.Start();

        }

        private void AddSpawnListColumns()
        {
            SpawnList.ColumnsAdd("Name", settings.c1w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Level", settings.c2w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Class", settings.c3w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Primary", settings.c3w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Offhand", settings.c3w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Race", settings.c4w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Owner", settings.c4w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Last Name", settings.c5w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Type", settings.c6w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Invis", settings.c7w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Run Speed", settings.c8w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("SpawnID", settings.c9w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Spawn Time", settings.c10w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("X", settings.c11w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Y", settings.c12w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Z", settings.c13w, HorizontalAlignment.Left);
            SpawnList.ColumnsAdd("Distance", settings.c14w, HorizontalAlignment.Left);
        }

        private void AddSpawnTimerListColumns()
        {
            SpawnTimerList.ColumnsAdd("Spawn Name", settings.c1w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Remain", settings.c10w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Interval", settings.c10w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Zone", settings.c10w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("X", settings.c12w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Y", settings.c11w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Z", settings.c13w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Count", settings.c9w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Spawn Time", settings.c10w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Kill Time", settings.c10w, HorizontalAlignment.Left);
            SpawnTimerList.ColumnsAdd("Next Spawn", settings.c10w, HorizontalAlignment.Left);
        }

        private void AddGroundItemListColumns()
        {
            GroundItemList.ColumnsAdd("Description", settings.c1w, HorizontalAlignment.Left);
            GroundItemList.ColumnsAdd("Name", settings.c1w, HorizontalAlignment.Left);
            GroundItemList.ColumnsAdd("Spawn Time", settings.c10w, HorizontalAlignment.Left);
            GroundItemList.ColumnsAdd("X", settings.c12w, HorizontalAlignment.Left);
            GroundItemList.ColumnsAdd("Y", settings.c11w, HorizontalAlignment.Left);
            GroundItemList.ColumnsAdd("Z", settings.c13w, HorizontalAlignment.Left);
        }

        private void SetFonts()
        {
            Settings s = settings;

            try
            {
                foreach (ListViewPanel list in new[] { SpawnList, SpawnTimerList, GroundItemList })
                    list.listView.Font = new Font(s.ListFontName, s.ListFontSize, s.ListFontStyle);
                SearchPanel.list.Font = SpawnList.listView.Font;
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

        private void CreateThemeMenu()
        {
            // The borders of the boxes are white in the dark theme
            if (Theme.IsDark)
                foreach (ToolStripStatusLabel box in statusBarStrip.Items.OfType<ToolStripStatusLabel>())
                    box.BorderSides = ToolStripStatusLabelBorderSides.None;

            var themes = new ToolStripMenuItem("Color Theme") { Name = "mnuColorTheme" };
            foreach (ColorTheme theme in new[] { ColorTheme.Light, ColorTheme.Dark, ColorTheme.Windows })
            {
                var item = new ToolStripMenuItem(theme == ColorTheme.Windows ? "Same as Windows" : theme.ToString()) { Tag = theme };
                item.Click += (sender, e) => ChooseTheme(theme);
                themes.DropDownItems.Add(item);
            }
            themes.DropDownOpening += (sender, e) =>
            {
                foreach (ToolStripMenuItem item in themes.DropDownItems)
                    item.Checked = (ColorTheme)item.Tag == settings.ColorTheme;
            };
            mnuViewMain.DropDownItems.Insert(mnuViewMain.DropDownItems.IndexOf(toolbarsToolStripMenuItem) + 1, themes);
        }

        private void ChooseTheme(ColorTheme theme)
        {
            if (theme == settings.ColorTheme)
                return;

            settings.ColorTheme = theme;
            settings.SaveColorTheme(Path.Combine(prefsFolder, "settings.json"), OldPrefsFile("prefs.xml"));
            if (MessageBox.Show(this, "MySEQ has to restart to change the colors. Restart now?\n\nChoose No to use them the next time you start it.",
                "Color Theme", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                CloseAndRestart();
        }

        /// <summary>What to start the client with again after it closes, or null to only close it.</summary>
        public string[] RestartArguments { get; private set; }

        public void CloseAndRestart()
        {
            RestartArguments = connection == ConnectionState.Stopped ? new string[0] : Program.ConnectArguments(settings.CurrentIPAddress);
            StopListening();
            Close();
        }

        /// <summary>Connects to a server in the menu, unless the client is already connecting to it.</summary>
        public void ConnectTo(int server)
        {
            if (connection != ConnectionState.Stopped)
            {
                if (settings.CurrentIPAddress == server)
                    return;
                StopListening();
            }
            settings.CurrentIPAddress = server;
            serverMenu.Update();
            Connect(false);
        }

        /// <summary>Makes the toolbar and menu images and the boxes in the status bar larger. Windows Forms does the rest.</summary>
        private void SetIcons()
        {
            Icons.Set(mnuConnect, Icons.Connect);
            Icons.Set(toolStripStartStop, Icons.Connect);
            Icons.Set(mnuOpenMap, Icons.OpenFolder);
            Icons.Set(mnuDownloadMaps, Icons.Download);
            Icons.Set(mnuSavePrefs, Icons.Save);
            Icons.Set(mnuOptions, Icons.Options);
            Icons.Set(mnuReloadAlerts, Icons.Refresh);
            Icons.Set(mnuShowGridLines, Icons.Grid);
            Icons.Set(mnuSearchAllakhazam, Icons.Search);
            Icons.Set(toolStripZoomIn, Icons.ZoomIn);
            Icons.Set(toolStripZoomOut, Icons.ZoomOut);
            Icons.Set(toolStripDepthFilterButton, Icons.DepthFilter);
            Icons.Set(toolStripZPosUp, Icons.Up);
            Icons.Set(toolStripZPosDown, Icons.Down);
            Icons.Set(toolStripZNegUp, Icons.Up);
            Icons.Set(toolStripZNegDown, Icons.Down);
            Icons.Set(toolStripResetDepthFilter, Icons.Undo);
            Icons.Set(toolStripEmailAlerts, Icons.Email);
            Icons.Set(toolStripDiscordAlerts, Icons.Chat);
            Icons.Set(toolStripMobSearches, Icons.List);
            Icons.Set(toolStripOptions, Icons.Options);
        }

        private void ScaleToolStrips()
        {
            if (Dpi.Scale == 1)
                return;

            toolBarStrip.Renderer = new ToolbarRenderer();
            foreach (ToolStrip strip in new ToolStrip[] { mnuMainMenu, toolBarStrip, statusBarStrip, mnuContext, mnuContextAddFilter })
            {
                strip.ImageScalingSize = Dpi.ToScreen(new Size(16, 16));
                ScaleItems(strip.Items);
            }
        }

        private static void ScaleItems(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items)
            {
                item.ImageScaling = ToolStripItemImageScaling.SizeToFit;
                if (item is ToolStripStatusLabel && !item.AutoSize)
                    item.Size = Dpi.ToScreen(item.Size);
                if (item is ToolStripDropDownItem menu)
                {
                    menu.DropDown.ImageScalingSize = Dpi.ToScreen(new Size(16, 16));
                    ScaleItems(menu.DropDownItems);
                }
            }
        }

        private void LoadSpawnListWidths(string configFile)
        {
            string saved = new IniFile(configFile).ReadValue("SpawnList", "ColumnWidths", "");
            string[] widths = saved.Split(',');
            for (int i = 0; i < widths.Length && i < SpawnList.listView.Columns.Count; i++)
                if (int.TryParse(widths[i], out int width) && width >= 0)
                    SpawnList.listView.Columns[i].Width = Dpi.ToScreen(width);
        }

        private void SaveSpawnListWidths(string configFile)
        {
            var widths = SpawnList.listView.Columns.Cast<ColumnHeader>().Select(c => Dpi.ToSaved(c.Width));
            new IniFile(configFile).WriteValue("SpawnList", "ColumnWidths", string.Join(",", widths));
        }

        public void savePrefs()
        {
            Directory.CreateDirectory(prefsFolder);

            SaveSpawnListWidths(configIni);

            layout.RememberWindow();

            settings.Save(Path.Combine(prefsFolder, "settings.json"));
            SMTPSettings.Instance.Save(Path.Combine(prefsFolder, "email.json"));
            DiscordSettings.Instance.Save(Path.Combine(prefsFolder, "discord.json"));
            layout.SavePanels(Path.Combine(prefsFolder, "positions.xml"));

            // Old positions file - get rid of it, since we saved new one to application data folder
            File.Delete(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "positions.xml"));
        }

        /// <summary>Connects the menu items that turn a setting on or off.</summary>
        private void CreateSettingMenu()
        {
            settingMenu = new SettingMenu(settings);

            // Panels and toolbars
            settingMenu.Add(nameof(Settings.ShowMobList), () => ShowPanel(SpawnList, settings.ShowMobList), mnuShowSpawnList);
            settingMenu.Add(nameof(Settings.ShowMobListTimer), () => ShowPanel(SpawnTimerList, settings.ShowMobListTimer), mnuShowSpawnListTimer);
            settingMenu.Add(nameof(Settings.ShowGroundItemList), () => ShowPanel(GroundItemList, settings.ShowGroundItemList), mnuShowGroundItemList);
            settingMenu.Add(nameof(Settings.ShowMobSearches), () => ShowPanel(SearchPanel, settings.ShowMobSearches), mnuShowMobSearches);
            toolStripMobSearches.Click += (sender, e) => mnuShowMobSearches.PerformClick();
            settingMenu.Add(nameof(Settings.ShowListGridLines), ShowListGridLines, mnuShowListGridLines);
            settingMenu.Add(nameof(Settings.ShowListSearchBox), ShowListSearchBoxes, mnuShowListSearchBox);
            settingMenu.Add(nameof(Settings.ShowSpawnFilters), () => SpawnList.ShowFilters(settings.ShowSpawnFilters), mnuShowSpawnFilters);
            settingMenu.Add(nameof(Settings.ShowMenuBar), ShowBars, mnuViewMenuBar, mnuShowMenuBar);
            settingMenu.Add(nameof(Settings.ShowStatusBar), ShowBars, mnuViewStatusBar);
            settingMenu.Add(nameof(Settings.ShowToolBar), ShowBars, mnuViewDepthFilterBar);
            settingMenu.Add(nameof(Settings.AlwaysOnTop), () => TopMost = settings.AlwaysOnTop, mnuAlwaysOnTop);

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

        private void ShowPanel(DockContent panel, bool show)
        {
            if (show)
                panel.Show(dockPanel);
            else
                panel.Hide();
        }

        private void ShowListGridLines()
        {
            foreach (ListViewPanel list in new[] { SpawnList, SpawnTimerList, GroundItemList })
                list.listView.GridLines = settings.ShowListGridLines;
        }

        private void ShowListSearchBoxes()
        {
            foreach (ListViewPanel list in new[] { SpawnList, SpawnTimerList, GroundItemList })
            {
                if (settings.ShowListSearchBox)
                    list.ShowSearchBox();
                else
                    list.HideSearchBox();
            }
        }

        private void ShowBars()
        {
            mnuMainMenu.Visible = settings.ShowMenuBar;
            statusBarStrip.Visible = settings.ShowStatusBar;
            toolBarStrip.Visible = settings.ShowToolBar;
        }

        private void UpdateDrawOptions()
        {
            DrawOpts = settings.DrawOptions;
            RedrawMap();
        }

        private void RedrawMap() => mapCon?.Invalidate();

        private void CreateMapLoader()
        {
            maps = new MapLoader(map, eq, settings);
            // Later, because a message box lets the next packet in while this one is still being handled
            var thread = new WindowThread(this);
            maps.LoadFailed += message => thread.Post(() => MessageBox.Show(this, message));
            mapLabels = new MapLabels(eq, maps, settings);
        }

        private void frmMain_Move(object sender, EventArgs e) 

        {

            if (WindowState == FormWindowState.Normal)

            {

                settings.WindowsLocation = this.Location;

            }

        }

        private void frmMain_Resize(object sender, EventArgs e) 

        {
            // The window is still being created, and is scaled to its font. Do not save that size.
            if (layout == null)
                return;

            if (WindowState == FormWindowState.Normal)

            {

                settings.WindowsSize = Dpi.ToSaved(this.Size);

            }

            settings.WindowState = (SavedWindowState)WindowState;

            if (mapCon != null)
                mapCon.ReAdjust();

        }

        public void checkMobs() 

        {
            
            eq.checkMobs(SpawnList, GroundItemList);
            if (eq.spawnFilter.IsOn)
                SpawnList.ShowFilterStatus();
            SearchPanel.ShowFound();

        }

        private void timPackets_Tick(object sender, System.EventArgs e) 

        {

            DrawOpts = settings.DrawOptions;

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

            settings.ShowMobList = SpawnList.Visible;

            this.mnuShowSpawnList.Checked = SpawnList.Visible;

        }

        private void SpawnTimerList_VisibleChanged(object sender, System.EventArgs e)

        {

            settings.ShowMobListTimer = SpawnTimerList.Visible;

            this.mnuShowSpawnListTimer.Checked = SpawnTimerList.Visible;

        }

        private void SearchPanel_DockStateChanged(object sender, System.EventArgs e)
        {
            settings.ShowMobSearches = mnuShowMobSearches.Checked = toolStripMobSearches.Checked = SearchPanel.IsShown;
        }

        private void GroundItemList_VisibleChanged(object sender, System.EventArgs e)
        {

            settings.ShowGroundItemList = GroundItemList.Visible;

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
                    ? eq.cfg.ReadIni("Zones.ini", "Zones", curZone, curZone.ToLower())
                    : "map_pane";

                // Turn off collecting mob trails anytime load a new map
                mnuCollectMobTrails.Checked = false;
                settings.CollectMobTrails = false;

                // Start Delay for doing spawn alerts.  This stops sounds and emails.
                timDelayAlerts.Start();
                eq.alerts.DisablePlayAlerts();

                // The depth filter is off unless it was turned on in this zone before
                bool isZone = MapLoader.IsZone(zone);
                bool depthFilter = isZone && new IniFile(configIni).ReadValue("Zones", curZone, "") == "1";
                if (settings.DepthFilter != depthFilter)
                    ToggleDepthFilter();

                SpawnList.ClearFilters();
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

            if (settings.GridInterval<=100)

                mnuGridInterval100.Checked = true;

            else if (settings.GridInterval<=250)

                mnuGridInterval250.Checked = true;

            else if (settings.GridInterval<=500)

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
                if (settings.ShowMenuBar)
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

            openFileDialog.InitialDirectory = settings.MapDir;

            openFileDialog.Filter = "Map Files (*.txt)|*.txt|All Files (*.*)|*.*";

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
            using (frmOptions options = new frmOptions(settings))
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
            int updateDelay = settings.UpdateDelay;
            bool corpseAlerts = settings.CorpseAlerts;
            Color backColor = settings.BackColor;
            Color borderColor = settings.PCBorderColor;
            int fadedLines = settings.FadedLines;

            options.SaveSettings();

            if (settings.UpdateDelay != updateDelay)
            {
                timPackets.Interval = settings.UpdateDelay;
                SetUpdateSteps();
            }

            if (settings.CorpseAlerts != corpseAlerts)
                reloadAlertFiles();

            if (settings.BackColor != backColor || settings.FadedLines != fadedLines)
                resetMapPens();

            if (settings.PCBorderColor != borderColor && mapCon != null)
                mapCon.UpdatePCBorder();

            SpawnList.listView.BackColor = Theme.ListBackground(settings);
            SpawnTimerList.listView.BackColor = Theme.ListBackground(settings);
            GroundItemList.listView.BackColor = Theme.ListBackground(settings);
            SearchPanel.SetBackColor(Theme.ListBackground(settings));

            if (settings.TitleBar.ToString().Length > 0)
                BaseTitle = settings.TitleBar;

            DrawOpts = settings.DrawOptions;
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
                new IniFile(configIni).WriteValue("Zones", curZone, settings.DepthFilter ? "1" : "0");
            }
            catch (Exception ex) { LogLib.WriteLine("Error writing depth filter setting to ini file: ", ex); }
        }

        private void ToggleDepthFilter()
        {
            settings.DepthFilter = !settings.DepthFilter;
            ShowDepthFilter();
        }

        private void ShowDepthFilter()
        {
            bool on = settings.DepthFilter;

            mnuDepthFilter.Checked = mnuDepthFilter2.Checked = toolStripDepthFilterButton.Checked = on;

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

            settings.GridInterval = GridInterval();

            if (mapCon != null)

                mapCon.Invalidate();

        }

        private void mnuGridColor_Click(object sender, System.EventArgs e) 

        {

            if(colorPicker.ShowDialog() != DialogResult.Cancel) 

            {

                if (settings.GridColor != colorPicker.Color)

                {
                    settings.GridColor = colorPicker.Color;

                    if (mapCon != null)

                        mapCon.Invalidate();
                }

            }

        }

        private void mnuBackgroungColor_Click(object sender, System.EventArgs e) 

        {

            if(colorPicker.ShowDialog() != DialogResult.Cancel) 

            {
                if (colorPicker.Color != settings.BackColor)
                {

                    settings.BackColor = colorPicker.Color;

                    resetMapPens();

                }

            }

        }

        private void SetFollowOption(FollowOption NewFollowOption)

        {

            settings.FollowOption = NewFollowOption;

            mnuFollowNone.Checked = mnuFollowNone2.Checked = NewFollowOption == FollowOption.None;
            mnuFollowPlayer.Checked = mnuFollowPlayer2.Checked = NewFollowOption == FollowOption.Player;
            mnuFollowTarget.Checked = mnuFollowTarget2.Checked = NewFollowOption == FollowOption.Target;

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

            settings.ListFontName = font.FontFamily.Name;
            settings.ListFontSize = font.Size;
            settings.ListFontStyle = font.Style;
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

                settings.ListBackColor = colorPicker.Color;

                SpawnList.listView.BackColor = Theme.ListBackground(settings);

                SpawnTimerList.listView.BackColor = Theme.ListBackground(settings);

                GroundItemList.listView.BackColor = Theme.ListBackground(settings);
                SearchPanel.SetBackColor(Theme.ListBackground(settings));

            }

        }

        private void mnuAlertFilters_Click(object sender, EventArgs e)
        {
            using (FilterWindow window = CreateFilterWindow())
            {
                window.TopMost = TopMost;
                window.ShowDialog(this);
            }
        }

        public FilterWindow CreateFilterWindow()
        {
            bool hasZone = !curZone.Equals("map_pane", StringComparison.OrdinalIgnoreCase);
            // Without a zone, no filters are loaded yet
            return new FilterWindow(filters, hasZone ? curZone : null, () =>
            {
                if (!curZone.Equals("map_pane", StringComparison.OrdinalIgnoreCase))
                    reloadAlertFiles();
            });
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

            settings.TargetInfoFontName = font.FontFamily.Name;
            settings.TargetInfoFontSize = font.Size;
            settings.TargetInfoFontStyle = font.Style;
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

        /// <summary>Keeps the title, menu, map and level box up to date with the player.</summary>
        private void ShowPlayerChanges()
        {
            eq.PlayerRenamed += () =>
            {
                SetCharSelection(eq.playerinfo.Name);
                SetTitle();
            };
            eq.FollowedSpawnMoved += ReAdjust;
            eq.ConColorsChanged += () => toolStripLevel.Text = ConLevelText;
        }

        private string ConLevelText => settings.LevelOverride == -1 ? "Auto" : settings.LevelOverride.ToString();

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

        private void CreateMobSearchBox()
        {
            new MobSearchBox(toolStripLookupBox, eq, () =>
            {
                ShowMobSearches();
                mapCon?.Focus();
            });
        }

        /// <summary>Opens the list after a search was added, because it can only be changed or removed there.</summary>
        public void ShowMobSearches()
        {
            if (SearchPanel?.IsShown == false)
                SearchPanel.Show(dockPanel);
        }

        /// <summary>Called after the mob searches changed.</summary>
        private void MobSearchesChanged()
        {
            eq.ApplySpawnFilter(SpawnList);
            if (eq.spawnFilter.IsOn)
                SpawnList.ShowFilterStatus();
            mapCon.Invalidate();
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
        }

        public void resetMapPens()
        {
            eq.zoneMap.CalculateMapColors();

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

                    eq.ProcessPlayer(si);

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

                    eq.spawnProcessor.ProcessSpawns(si, SpawnList, filters, reHelper, update_hidden);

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

            settings.MapLabelFontName = font.FontFamily.Name;
            settings.MapLabelFontSize = font.Size;
            settings.MapLabelFontStyle = font.Style;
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

                settings.GridLabelColor = colorPicker.Color;

                if (mapCon != null)

                    mapCon.Invalidate();

            }

        }

        public void addMapText(string textToAdd)
        {
            bool saved = mapLabels.Add(textToAdd, alertX, alertY, alertZ);

            // Without its layer the new label would be gone the next time the map loads
            if (saved && maps.LabelFile.EndsWith("_3.txt") && !settings.ShowLayer3)
            {
                settings.ShowLayer3 = true;
                settingMenu.Update();
                ReloadMap();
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
            settings.SoDCon = sender == mnuConSoD;
            settings.SoFCon = sender == mnuConSoF;
            settings.DefaultCon = sender == mnuConDefault;
            UpdateConMenu();

            eq.fillConColors();
            eq.UpdateMobListColors();
        }

        private void UpdateConMenu()
        {
            mnuConSoD.Checked = settings.SoDCon;
            mnuConSoF.Checked = settings.SoFCon;
            mnuConDefault.Checked = settings.DefaultCon;
        }

        private void mnuAddHuntFilter_Click(object sender, EventArgs e)
        {
            if (dialogBox("Add to Zone Hunt Filters", "Add name to Hunt list:", ref alertAddmobname))
            {

                filters.Add(curZone, FilterType.Hunt, alertAddmobname);

                reloadAlertFiles();

            }
        }

        private void mnuAddCautionFilter_Click(object sender, EventArgs e)
        {
            if (dialogBox("Add to Zone Caution Filters", "Add name to Caution list:", ref alertAddmobname))
            {

                filters.Add(curZone, FilterType.Caution, alertAddmobname);

                reloadAlertFiles();

            }
        }

        private void mnuAddDangerFilter_Click(object sender, EventArgs e)
        {
            if (dialogBox("Add to Zone Danger Alert Filters", "Add name to Danger list:", ref alertAddmobname))
            {

                filters.Add(curZone, FilterType.Danger, alertAddmobname);

                reloadAlertFiles();

            }
        }

        private void mnuAddAlertFilter_Click(object sender, EventArgs e)
        {
            if (dialogBox("Add to Zone Rare Alert Filters", "Add name to Rare list:", ref alertAddmobname))
            {

                filters.Add(curZone, FilterType.Rare, alertAddmobname);

                reloadAlertFiles();

            }
        }

        private void mnuSearchAllakhazam_Click(object sender, EventArgs e)
        {
            string searchname = Regex.Replace(alertAddmobname.Replace("_", " "), "[0-9#]", "").Trim();

            if (searchname.Length > 0)
            {

                string searchURL = String.Format(settings.SearchString, searchname);

                WebLink.Open(searchURL);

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
            int update_steps = 1000 / settings.UpdateDelay + 1;
            if (update_steps < 3)
                update_steps = 3;

            int update_ticks = 250 / settings.UpdateDelay;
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
            if (toolStripScale.SelectedItem == null)
                return; // the list was only opened and closed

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

                filters.Add(curZone, FilterType.Email, alertAddmobname);

                reloadAlertFiles();

            }
        }

        private void toolStripEmailAlerts_Click(object sender, EventArgs e)
        {
            if (settings.EmailAlerts == true)
            {
                // turn off alerts
                settings.EmailAlerts = false;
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
                    settings.EmailAlerts = !settings.EmailAlerts;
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
                    frmLogin f4 = new frmLogin(settings);
                    f4.StartPosition = FormStartPosition.CenterScreen;
                    // the validation in the ShowDialog, will turn on alerts if passes and ok pushed.
                    f4.ShowDialog();
                }
            }
            
            this.toolStripEmailAlerts.Checked = settings.EmailAlerts;

            if (settings.EmailAlerts)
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
            if (settings.DiscordAlerts == true)
            {
                // turn off alerts
                settings.DiscordAlerts = false;
            }
            else
            {
                // trying to turn on alerts.
                if (DiscordSettings.Instance.DiscordWebhookUrl == string.Empty)
                {
                    MessageBox.Show("Set Discord Settings on the Discord tab in the\r\nOptions Dialog before enabling Discord alerts.", "Initial Discord Settings", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    return;
                }
                settings.DiscordAlerts = true;
            }

            ShowDiscordAlerts();
        }

        private void ShowDiscordAlerts()
        {
            bool on = settings.DiscordAlerts;
            toolStripDiscordAlerts.Checked = on;
            toolStripDiscordAlerts.ToolTipText = on ? "Disable Discord Alerts" : "Enable Discord Alerts";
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

        private void toolStripLevel_Leave(object sender, EventArgs e)
        {
            string current = ConLevelText;
            string text = toolStripLevel.Text.Trim();

            if (text == current || SetConLevel(text))
                return;

            toolStripLevel.Text = current;
            if (text.Length > 0)
                MessageBox.Show("Enter a number between 1 and " + EQData.MaxLevel + ", or Auto");
        }

        /// <summary>Uses a level for the con colors, or the player's own level for "Auto". Returns false when it is neither.</summary>
        private bool SetConLevel(string text)
        {
            int level = -1;
            if (!text.Equals("Auto", StringComparison.OrdinalIgnoreCase)
                && !(int.TryParse(text, out level) && level >= 1 && level <= EQData.MaxLevel))
                return false;

            eq.SetConLevel(level);
            return true;
        }

        private void toolStripLevel_DropDownClosed(object sender, EventArgs e)
        {
            if (toolStripLevel.SelectedItem != null) // nothing is chosen when the list is only opened and closed
                SetConLevel(toolStripLevel.SelectedItem.ToString());
        }

        private void toolStripLevel_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                SetConLevel(toolStripLevel.Text.Trim());
                toolStripScale.Focus(); // leaving the box says so when the level is wrong
                e.Handled = true;
            }
        }

    }
}



