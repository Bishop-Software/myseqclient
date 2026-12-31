using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Structures;

namespace myseq
{
    /// <summary>
    /// The files with names, colors and con levels. A new version replaces those in the cfg folder, so users
    /// keep their own changes in another folder. Values there are used first, and the cfg folder has the rest.
    /// </summary>
    public class CfgFiles
    {
        private readonly Settings settings;

        public CfgFiles(Settings settings)
        {
            this.settings = settings;
        }

        /// <summary>The folder with the changes of the user. It does not have to exist. Null if there is none.</summary>
        public string UserFolder { get; set; }

        /// <summary>The files with this name that exist, the one of the user first.</summary>
        public IEnumerable<string> Find(string name)
        {
            foreach (string folder in new[] { UserFolder, settings.CfgDir })
            {
                if (string.IsNullOrEmpty(folder))
                    continue;
                string file = Path.GetFullPath(Path.Combine(folder, name));
                if (File.Exists(file))
                    yield return file;
            }
        }

        public string ReadIni(string name, string section, string key, string defaultValue)
        {
            foreach (string file in Find(name))
            {
                string value = new IniFile(file).ReadValue(section, key, "");
                if (value.Length > 0)
                    return value;
            }
            return defaultValue;
        }

        /// <summary>Reads lines such as "12=Gnome". Other lines are ignored.</summary>
        public Dictionary<int, string> ReadUserNames(string name)
        {
            var names = new Dictionary<int, string>();
            string file = UserFolder == null ? null : Path.Combine(UserFolder, name);
            if (!File.Exists(file))
                return names;

            try
            {
                foreach (string line in File.ReadLines(file))
                {
                    string[] parts = line.Split('=', 2, StringSplitOptions.TrimEntries);
                    if (parts.Length == 2 && parts[1].Length > 0 &&
                        int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int number))
                        names[number] = parts[1];
                }
            }
            catch (Exception ex) { LogLib.WriteLine("Could not read " + file + ": ", ex); }
            return names;
        }
    }
}
