using System.IO;
using Structures;

namespace myseq
{
    /// <summary>The map, filter, config, log and timer folders in the settings.</summary>
    public static class DataFolders
    {
        /// <summary>Uses the folders next to the program for those that are not set or do not exist.</summary>
        public static void ReplaceMissing(string programFolder)
        {
            Settings s = Settings.Instance;
            s.MapDir = ExistingFolder(s.MapDir, programFolder, "maps");
            s.FilterDir = ExistingFolder(s.FilterDir, programFolder, "filters");
            s.CfgDir = ExistingFolder(s.CfgDir, programFolder, "cfg");
            s.LogDir = ExistingFolder(s.LogDir, programFolder, "logs");
            s.TimerDir = ExistingFolder(s.TimerDir, programFolder, "timers");
        }

        private static string ExistingFolder(string folder, string programFolder, string defaultName)
        {
            if (Directory.Exists(folder))
                return folder;

            // A full path, because the working folder changes when a map is opened by hand
            return Directory.CreateDirectory(Path.Combine(programFolder, defaultName)).FullName;
        }
    }
}
