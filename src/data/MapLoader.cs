using System;
using System.IO;
using Structures;

namespace myseq
{
    /// <summary>Finds and loads the map files of a zone, with the layers chosen in the settings.</summary>
    public sealed class MapLoader
    {
        private readonly EQMap map;
        private readonly EQData eq;

        private string zone;         // the name of the map files, null when nothing was loaded yet
        private string openedFolder; // only set for a map that the user opened
        private bool toldAboutOldMap;

        private readonly Settings settings;

        public MapLoader(EQMap map, EQData eq, Settings settings)
        {
            this.settings = settings;
            this.map = map;
            this.eq = eq;
        }

        /// <summary>A map file could not be loaded. Gives the message for the user.</summary>
        public event Action<string> LoadFailed;

        /// <summary>The map file that new labels are added to, or empty when there is none.</summary>
        public string LabelFile { get; private set; } = "";

        /// <summary>False for the names used at the character screen and while zoning.</summary>
        public static bool IsZone(string name) => name.Length > 0
            && !name.Equals("CLZ", StringComparison.OrdinalIgnoreCase)
            && !name.Equals("DEFAULT", StringComparison.OrdinalIgnoreCase);

        /// <summary>Loads the map of a zone, or an empty one when it has none.</summary>
        public void LoadZone(string name)
        {
            zone = name;
            openedFolder = null;
            Load();
        }

        /// <summary>Loads a map file that the user chose. Returns the name of its zone.</summary>
        public string OpenFile(string filename)
        {
            zone = Path.GetFileNameWithoutExtension(filename);
            if (zone.EndsWith("_1") || zone.EndsWith("_2") || zone.EndsWith("_3"))
                zone = zone.Substring(0, zone.Length - 2);
            openedFolder = Path.GetDirectoryName(filename);
            LabelFile = "";

            if (filename.EndsWith(".map", StringComparison.OrdinalIgnoreCase))
                TellAboutOldMap(filename, false);
            else
                LoadFile(filename);
            return zone;
        }

        // Older versions also read .map files. One message is enough while zoning, as there may be many such zones.
        private void TellAboutOldMap(string filename, bool onlyLog)
        {
            string msg = String.Format("MySEQ no longer reads .map files, so {0} is not shown. Put a .txt map for the zone in the maps folder instead.", Path.GetFileName(filename));
            LogLib.WriteLine(msg, LogLevel.Warning);
            if (onlyLog)
                return;

            toldAboutOldMap = true;
            LoadFailed?.Invoke(msg);
        }

        /// <summary>Loads the same map again, after the choice of layers changed.</summary>
        public void Reload()
        {
            if (zone == null)
                return;

            string longname = eq.zoneMap.longname; // loading a file changes it to the short name
            Load();
            eq.zoneMap.longname = longname;

            // It may not be the map of the zone the player is in
            if (openedFolder != null)
                LabelFile = "";
        }

        private void Load()
        {
            LabelFile = "";

            try
            {
                if (!IsZone(zone))
                {
                    map.loadDummyMap(zone);
                    return;
                }

                string path = (openedFolder ?? settings.MapDir) + "\\" + zone;

                bool found = LoadFile(path + ".txt");
                if (settings.ShowLayer1)
                    found |= LoadFile(path + "_1.txt");
                if (settings.ShowLayer2)
                    found |= LoadFile(path + "_2.txt");
                if (settings.ShowLayer3)
                    found |= LoadFile(path + "_3.txt");

                if (found)
                {
                    LabelFile = path + "_3.txt";
                }
                else
                {
                    LogLib.WriteLine("No map found for zone: " + zone, LogLevel.Warning);
                    map.loadDummyMap(zone);
                    if (File.Exists(path + ".map"))
                        TellAboutOldMap(path + ".map", toldAboutOldMap);
                }
            }
            catch (Exception ex)
            {
                LogLib.WriteLine("Error loading the map for zone " + zone + ": ", ex);
                map.loadDummyMap(zone);
            }
        }

        /// <summary>Loads one file. The files _1, _2 and _3 are added to the map that is already there.</summary>
        private bool LoadFile(string filename)
        {
            try
            {
                bool layer = filename.EndsWith("_1.txt") || filename.EndsWith("_2.txt") || filename.EndsWith("_3.txt");
                return filename.EndsWith(".txt") && map.loadLoYMap(filename, !layer);
            }
            catch (Exception ex)
            {
                string msg = String.Format("Failed to load map {0}: {1}", filename, ex.Message);
                LogLib.WriteLine(msg);
                LoadFailed?.Invoke(msg);
                return false;
            }
        }
    }
}
