using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Structures;
using WeifenLuo.WinFormsUI.Docking;

namespace myseq
{
    /// <summary>Saves and restores the place of the main window and of the panels docked in it.</summary>
    public sealed class WindowLayout
    {
        private readonly frmMain main;
        private readonly DockPanel dockPanel;
        private readonly Settings settings;

        public WindowLayout(frmMain main, DockPanel dockPanel, Settings settings)
        {
            this.main = main;
            this.settings = settings;
            this.dockPanel = dockPanel;
        }

        private static ThemeBase CreateTheme()
        {
            if (Theme.IsDark)
            {
                var dark = new VS2015DarkTheme();
                dark.Skin.AutoHideStripSkin.TextFont = dark.Skin.DockPaneStripSkin.TextFont = Program.DefaultFont;
                dark.Extender.DockPaneStripFactory = new DarkTabStrips(dark.Extender.DockPaneStripFactory, dark.ImageService);
                return dark;
            }

            var theme = new VS2005Theme();
            var font = Program.DefaultFont;

            AutoHideStripSkin autoHide = theme.Skin.AutoHideStripSkin;
            autoHide.TextFont = font;
            autoHide.TabGradient.StartColor = SystemColors.ControlLightLight;

            DockPaneStripSkin strip = theme.Skin.DockPaneStripSkin;
            strip.TextFont = font;

            TabGradient activeTab = strip.DocumentGradient.ActiveTabGradient;
            activeTab.StartColor = SystemColors.ControlLight;
            activeTab.EndColor = SystemColors.GradientInactiveCaption;

            TabGradient inactiveCaption = strip.ToolWindowGradient.InactiveCaptionGradient;
            inactiveCaption.StartColor = inactiveCaption.EndColor = SystemColors.ActiveBorder;
            inactiveCaption.TextColor = SystemColors.ControlText;

            return theme;
        }

        /// <summary>Loads the panels from the first file that exists, or shows them in their default places.</summary>
        public void LoadPanels(params string[] files)
        {
            // Keeps the arrows for docking a panel on the monitor in use. Otherwise their window covers all
            // monitors, and the arrows can be off screen when the monitors have different scaling.
            PatchController.EnablePerScreenDpi = true;

            // This creates the window, so it comes after RestoreWindow. Before it, a maximized window would open at its normal size.
            dockPanel.Theme = CreateTheme();
            dockPanel.DocumentStyle = DocumentStyle.DockingMdi; // the main window is an MDI container

            string file = files.FirstOrDefault(File.Exists);
            if (file != null)
            {
                try
                {
                    dockPanel.LoadFromXml(file, FindPanel);
                    return;
                }
                catch (Exception ex)
                {
                    // It might be a bad or incompatible file
                    LogLib.WriteLine("Error loading the window layout from " + file + ": ", ex);
                }
            }

            main.mapPane.Show(dockPanel, DockState.Document);
            main.SpawnList.Show(dockPanel, DockState.DockLeft);
            main.SpawnTimerList.Show(dockPanel, DockState.DockTop);
            main.GroundItemList.Show(dockPanel, DockState.DockBottom);
            main.SpawnTimerList.DockState = DockState.DockLeft;
            main.GroundItemList.DockState = DockState.DockLeft;
        }

        public void SavePanels(string file)
        {
            using (MemoryStream positions = new MemoryStream())
            {
                dockPanel.SaveAsXml(positions, Encoding.Unicode);
                SettingsFile.Write(file, positions.ToArray());
            }
        }

        private IDockContent FindPanel(string name)
        {
            switch (name)
            {
                case "SpawnList": return main.SpawnList;
                case "SpawnTimerList": return main.SpawnTimerList;
                case "GroundSpawnList": return main.GroundItemList;
                case "MobSearches": return main.SearchPanel;
                default: return main.mapPane;
            }
        }

        /// <summary>Puts the main window where the settings say it was.</summary>
        public void RestoreWindow()
        {
            Settings s = settings;

            // The screen it was on may be gone
            if (s.WindowsPosition == SavedStartPosition.Manual)
                MoveWindowOnScreen();

            if (s.WindowState == SavedWindowState.Maximized)
            {
                main.Location = s.WindowsLocation;
                main.StartPosition = FormStartPosition.Manual;
                main.WindowState = FormWindowState.Maximized;
            }
            else
            {
                main.WindowState = (FormWindowState)s.WindowState;
                main.Size = Dpi.ToScreen(s.WindowsSize);
                main.Location = s.WindowsLocation;
                main.StartPosition = (FormStartPosition)s.WindowsPosition;
            }
        }

        /// <summary>Copies the place of the main window to the settings.</summary>
        public void RememberWindow()
        {
            if (main.WindowState == FormWindowState.Minimized)
                main.WindowState = FormWindowState.Normal;

            Settings s = settings;
            s.WindowState = (SavedWindowState)main.WindowState;
            s.WindowsPosition = SavedStartPosition.Manual;

            if (main.WindowState == FormWindowState.Maximized)
            {
                s.WindowsSize = Dpi.ToSaved(main.RestoreBounds.Size);
                s.WindowsLocation = main.RestoreBounds.Location;
                return;
            }

            s.WindowsSize = Dpi.ToSaved(main.Size);
            s.WindowsLocation = main.Location;
            MoveWindowOnScreen();

            if (!IsOnScreen(s.OptionsWindowsLocation, s.OptionsWindowsSize))
            {
                s.OptionsWindowsLocation = new Point(20, 20);
                s.OptionsWindowsSize = new Size(296, 480);
            }
        }

        private void MoveWindowOnScreen()
        {
            Settings s = settings;
            if (!IsOnScreen(s.WindowsLocation, s.WindowsSize))
            {
                s.WindowsLocation = new Point(20, 20);
                s.WindowsSize = new Size(800, 600);
            }
        }

        private static bool IsOnScreen(Point location, Size size) =>
            Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(new Rectangle(location, Dpi.ToScreen(size))));
    }
}
