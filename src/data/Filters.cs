using System;


using System.IO;

using System.Drawing;

using System.Collections;

using System.Collections.Generic;

using System.Linq;

using System.Diagnostics;

using System.Windows.Forms;

using System.ComponentModel;

using System.Text.RegularExpressions;

using System.Runtime.InteropServices;



// Class Files

using Structures;



namespace myseq 

{   



    public class Filters

    {
        private readonly Settings settings;

        public Filters(Settings settings)
        {
            this.settings = settings;
        }


        // keep global and zone alerts seperate, so can write them out easier

        public ArrayList hunt = new ArrayList(); // hunts

        public ArrayList globalHunt = new ArrayList(); // global hunts

        public ArrayList caution = new ArrayList(); // caution

        public ArrayList globalCaution = new ArrayList(); // global caution

        public ArrayList danger = new ArrayList();

        public ArrayList globalDanger = new ArrayList();

        public ArrayList alert = new ArrayList(); // rare

        public ArrayList globalAlert = new ArrayList(); // global rare

        public ArrayList emailAlert = new ArrayList(); // email alert - not global

        public ArrayList primaryItem = new ArrayList(); // item in primary hand.

        public ArrayList offhandItem = new ArrayList(); // item in offhand hand.


        public void ClearArrays()

        {

            this.hunt.Clear();

            this.caution.Clear();

            this.danger.Clear();

            this.alert.Clear();

            this.globalHunt.Clear();

            this.globalCaution.Clear();

            this.globalDanger.Clear();

            this.globalAlert.Clear();

            this.emailAlert.Clear();

            this.primaryItem.Clear();

            this.offhandItem.Clear();

        }

        public void AddToAlerts(ArrayList list, string additem)

        {

            // only add to list, if not in list already

            try

            {

                foreach (string item in list)

                    if (string.Compare(item, additem,true) == 0)

                        return;

                list.Add(additem);

            }

            catch (Exception ex)

            {

                LogLib.WriteLine(String.Format("Error Adding Alert for {0}: ", additem), ex);

                return;

            }

        }

        /// <summary>The list with the filters of a type, or null if there is none.</summary>
        private ArrayList ListOf(FilterType type, bool global) => type switch
        {
            FilterType.Hunt => global ? globalHunt : hunt,
            FilterType.Caution => global ? globalCaution : caution,
            FilterType.Danger => global ? globalDanger : danger,
            FilterType.Rare => global ? globalAlert : alert,
            FilterType.Email when !global => emailAlert,
            FilterType.Primary when !global => primaryItem,
            FilterType.Offhand when !global => offhandItem,
            _ => null,
        };

        /// <summary>The filters in the files of a zone, or of all zones for "global", whether or not they are loaded.</summary>
        public List<AlertFilter> Read(string zoneName) =>
            FilterFile.All(settings.FilterDir, zoneName).SelectMany(file => file.Read())
                .Where(filter => ListOf(filter.Type, IsGlobal(zoneName)) != null)
                .DistinctBy(filter => (filter.Type, filter.Name.ToLower())).ToList();

        /// <summary>Removes filters from the files. Everything else in the files stays. Load the alerts again to use the change.</summary>
        public void Remove(IEnumerable<AlertFilter> filters)
        {
            foreach (var zone in filters.GroupBy(filter => filter.Zone))
                foreach (FilterFile file in FilterFile.All(settings.FilterDir, zone.Key))
                    file.Remove(zone.ToList());
        }

        private static bool IsGlobal(string zoneName) => zoneName.ToLower() == "global";

        private void Load(FilterFile file, string zoneName)
        {
            try
            {
                foreach (AlertFilter filter in file.Read())
                    if (ListOf(filter.Type, IsGlobal(zoneName)) is ArrayList list)
                        AddToAlerts(list, filter.Name);
            }
            catch (Exception ex) { LogLib.WriteLine(String.Format("Error reading the alert file for {0}: ", zoneName), ex); }
        }

        /// <summary>Loads the alerts of version 4.</summary>
        public void ReadAlertFile(string zoneName, bool loadCustomAlerts) =>
            Load(FilterFile.Conf(settings.FilterDir, zoneName, loadCustomAlerts), zoneName);

        /// <summary>Loads the alerts of version 5 and later. Creates an empty file if there is none.</summary>
        public void ReadNewAlertFile(string zoneName)
        {
            string file = Path.Combine(settings.FilterDir, zoneName.ToLower() + ".xml");
            if (File.Exists(file))
            {
                Load(FilterFile.Xml(settings.FilterDir, zoneName), zoneName);
                return;
            }

            LogLib.WriteLine("Alert file not found for " + zoneName + ", creating empty one.", LogLevel.Warning);
            try { createAlertFile(file); }
            catch (Exception ex) { LogLib.WriteLine(String.Format("Error creating the alert file for {0}: ", zoneName), ex); }
        }

        /// <summary>Adds a filter to the file of a zone, or of all zones for "global". Load the alerts again to use the change.</summary>
        public void Add(string zoneName, FilterType type, string name)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(name) || !FilterFile.CanUse(name))
                {
                    LogLib.WriteLine(String.Format("The alert filter \"{0}\" is not added, because its name cannot be used.", name), LogLevel.Warning);
                    return;
                }
                if (Read(zoneName).Any(filter => filter.Type == type && string.Compare(filter.Name, name, true) == 0))
                    return;

                string file = Path.Combine(settings.FilterDir, zoneName.ToLower() + ".xml");
                if (!File.Exists(file))
                    createAlertFile(file);
                FilterFile.Xml(settings.FilterDir, zoneName).Add(type, name);
            }
            catch (Exception ex) { LogLib.WriteLine(String.Format("Error adding an alert filter for {0}: ", zoneName), ex); }
        }

        public void loadAlerts(string zoneName) 

        {

            if (zoneName.Length > 0)

            {

                // read in old 4.xx alerts

                ReadAlertFile("global", true);

                ReadAlertFile("global", false);

                ReadAlertFile(zoneName, true);

                ReadAlertFile(zoneName, false);

                // read in new 5.xx alerts

                ReadNewAlertFile(zoneName);

                ReadNewAlertFile("global");

            }

        }



        private void createAlertFile(string fileName)

        {

            StreamWriter sw = new StreamWriter(fileName);

            bool isglobal = false;

            if (fileName.EndsWith("global.xml"))
                isglobal = true;

            sw.WriteLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");

            sw.WriteLine("<!DOCTYPE seqfilters SYSTEM \"seqfilters.dtd\">");

            sw.WriteLine("<seqfilters>");

            sw.WriteLine("    <section name=\"Hunt\">");

            sw.WriteLine("    </section>");

            sw.WriteLine("    <section name=\"Caution\">");

            sw.WriteLine("    </section>");

            sw.WriteLine("    <section name=\"Danger\">");

            sw.WriteLine("    </section>");

            sw.WriteLine("    <section name=\"Locate\">"); // Not Used in MySEQ

            sw.WriteLine("    </section>");

            sw.WriteLine("    <section name=\"Alert\">");  // Rares

            sw.WriteLine("    </section>");

            sw.WriteLine("    <section name=\"Filtered\">");

            sw.WriteLine("    </section>");

            if (isglobal == false)
            {
                sw.WriteLine("    <section name=\"Email\">");

                sw.WriteLine("    </section>");

                sw.WriteLine("    <section name=\"Primary\">");

                sw.WriteLine("    </section>");

                sw.WriteLine("    <section name=\"Offhand\">");

                sw.WriteLine("    </section>");
            }

            sw.WriteLine("</seqfilters>");

            sw.Close();

        }



        public void editAlertFile(string zoneName)

        {

            string filterFile;

            string filterDir = settings.FilterDir;



            if (zoneName == string.Empty)

                return;

            

            zoneName = zoneName.ToLower();

                

            filterFile = Path.Combine(filterDir, String.Format("{0}.xml", zoneName));

                

            if ( !File.Exists(filterFile) )

                createAlertFile(filterFile);



            Process.Start("notepad.exe", filterFile);

        }

    }

}
