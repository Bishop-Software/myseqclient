using System;

using System.IO;

using System.Data;

using System.Text;

using System.Media;

using System.Drawing;

using System.Threading;

using System.Threading.Tasks;

using System.Collections;

using System.Globalization;

using System.Windows.Forms;

using System.Drawing.Drawing2D;

using System.Text.RegularExpressions;


using Structures;



namespace myseq
{



    // This is the "model" part - no UI related things in here, only hard EQ data.    

    public class EQData
    {
        /// <summary>The highest level the server can send.</summary>
        public const int MaxLevel = 255;


        // player details

        public SPAWNINFO playerinfo = new SPAWNINFO();



        // Map details

        public readonly ZoneMap zoneMap = new ZoneMap();

        public readonly Alerts alerts = new Alerts();

        public readonly SpawnProcessor spawnProcessor;

        private ArrayList mobtrails = new ArrayList();//MobTrailPoint[1000];

        // Mobs

        private ArrayList items = new ArrayList();          // Hold the items that are on the ground    

        internal readonly Hashtable mobs = new Hashtable();           // Holds the details of the mobs in the current zone.

        public MobsTimers mobsTimers = new MobsTimers();   // Manages the timers

        public int selectedID = 99999;

        public float SpawnX = -1;

        public float SpawnY = -1;

        private int EQSelectedID = 0;

        public DateTime gametime = new DateTime();

        // Mobs / UI Lists        

        public ArrayList newSpawns = new ArrayList();

        public ArrayList newGroundItems = new ArrayList();

        // Items List by ID and Description loaded from file

        public Hashtable itemList = new Hashtable();



        // Mobs / Filters



        public string[] Classes = null;

        public string[] Spawntypes = { "Player", "NPC", "Corpse", "Any", "Pet" };

        public string[] Races = null;

        public string[] VisTypes = { "Visible", "Invisible", "Hidden/Stealth", "Invis to Undead", "Invis to Animals" };

        // Blech, some UI stuff... but at least it's shareable between several users

        public SolidBrush[] conColors = new SolidBrush[1000];

        public int greenRange = 0;

        public int cyanRange = 0;

        public int greyRange = 0;

        public int yellowRange = 3;

        private bool zoning = false;

        public bool Zoning { get { return zoning; } set { zoning = value; } }

        // TODO: this is to be replaced by a notification mechanism

        //public bool m_readjustRequired = false;

        private const int ditchGone = 2;



        private string search0 = "";
        private string search1 = "";
        private string search2 = "";
        private string search3 = "";
        private string search4 = "";
        private string search5 = "";
        private bool filter0 = false;
        private bool filter1 = false;
        private bool filter2 = false;
        private bool filter3 = false;
        private bool filter4 = false;
        private bool filter5 = false;
        private bool levelCheck = false;
        private int searchLevel = 0;



        public EQData()
        {
            spawnProcessor = new SpawnProcessor(this);
        }

        public void MarkLookups(string name, bool filterMob = false)
        {
            if (name.Length > 2 && name.Substring(2) == "Mob_Search") { name = name.Substring(0, 2); }
            if (name.Substring(0, 2) == "0:")
            {
                if (name.Length > 2)
                {
                    search0 = name.Substring(2);
                    filter0 = filterMob;
                }
                else
                { search0 = ""; }
            }
            if (name.Substring(0, 2) == "1:")
            {
                if (name.Length > 2)
                {
                    search1 = name.Substring(2);
                    filter1 = filterMob;
                }
                else
                { search1 = ""; }
            }
            if (name.Substring(0, 2) == "2:")
            {
                if (name.Length > 2)
                {
                    search2 = name.Substring(2);
                    filter2 = filterMob;
                }
                else
                { search2 = ""; }
            }
            if (name.Substring(0, 2) == "3:")
            {
                if (name.Length > 2)
                {
                    search3 = name.Substring(2);
                    filter3 = filterMob;
                }
                else
                { search3 = ""; }
            }
            if (name.Substring(0, 2) == "4:")
            {
                if (name.Length > 2)
                {
                    search4 = name.Substring(2);
                    filter4 = filterMob;
                }
                else
                { search4 = ""; }
            }
            if (name.Substring(0, 2) == "5:")
            {
                if (name.Length > 2)
                {
                    search5 = name.Substring(2);
                    filter5 = filterMob;
                }
                else
                { search5 = ""; }
            }

            foreach (Structures.SPAWNINFO sp in mobs.Values)
            {
                sp.isLookup = false;
                sp.lookupNumber = "";
                if (search0.Length > 0)
                {
                    levelCheck = false;
                    if (search0.Length > 2 && search0.Substring(0,2).ToUpper() == "L:")
                    {
                        int.TryParse(search0.Substring(2), out searchLevel);
                        if (searchLevel != 0 && (sp.Level == searchLevel))
                            {
                            levelCheck = true;
                        }
                        
                    }
                    if (levelCheck || Alerts.isSubstring(sp.Name, search0))
                    {
                        sp.isLookup = true;
                        sp.lookupNumber = "1";
                        sp.hidden = false;
                        if (filter0) { sp.hidden = true; }
                    }
                }
                if (search1.Length > 0)
                {
                    levelCheck = false;
                    if (search1.Length > 2 && search1.Substring(0, 2).ToUpper() == "L:")
                    {
                        int.TryParse(search1.Substring(2), out searchLevel);
                        if (searchLevel != 0 && (sp.Level == searchLevel))
                        {
                            levelCheck = true;
                        }

                    }
                    if (levelCheck || Alerts.isSubstring(sp.Name, search1))
                    {
                        sp.isLookup = true;
                        sp.lookupNumber = "2";
                        sp.hidden = false;
                        if (filter1) { sp.hidden = true; }
                    }
                }
                if (search2.Length > 0)
                {
                    levelCheck = false;
                    if (search2.Length > 2 && search2.Substring(0, 2).ToUpper() == "L:")
                    {
                        int.TryParse(search2.Substring(2), out searchLevel);
                        if (searchLevel != 0 && (sp.Level == searchLevel))
                        {
                            levelCheck = true;
                        }

                    }
                    if (levelCheck || Alerts.isSubstring(sp.Name, search2))
                    {
                        sp.isLookup = true;
                        sp.lookupNumber = "3";
                        sp.hidden = false;
                        if (filter2) { sp.hidden = true; }
                    }
                }
                if (search3.Length > 0)
                {
                    levelCheck = false;
                    if (search3.Length > 2 && search3.Substring(0, 2).ToUpper() == "L:")
                    {
                        int.TryParse(search3.Substring(2), out searchLevel);
                        if (searchLevel != 0 && (sp.Level == searchLevel))
                        {
                            levelCheck = true;
                        }

                    }
                    if (levelCheck || Alerts.isSubstring(sp.Name, search3))
                    {
                        sp.isLookup = true;
                        sp.lookupNumber = "4";
                        sp.hidden = false;
                        if (filter3) { sp.hidden = true; }
                    }
                }
                if (search4.Length > 0)
                {
                    levelCheck = false;
                    if (search4.Length > 2 && search4.Substring(0, 2).ToUpper() == "L:")
                    {
                        int.TryParse(search4.Substring(2), out searchLevel);
                        if (searchLevel != 0 && (sp.Level == searchLevel))
                        {
                            levelCheck = true;
                        }

                    }
                    if (levelCheck || Alerts.isSubstring(sp.Name, search4))
                    {
                        sp.isLookup = true;
                        sp.lookupNumber = "5";
                        sp.hidden = false;
                        if (filter4) { sp.hidden = true; }
                    }
                }
                if (search5.Length > 0)
                {
                    levelCheck = false;
                    if (search5.Length > 2 && search5.Substring(0, 2).ToUpper() == "L:")
                    {
                        int.TryParse(search5.Substring(2), out searchLevel);
                        if (searchLevel != 0 && (sp.Level == searchLevel))
                        {
                            levelCheck = true;
                        }

                    }
                    if (levelCheck || Alerts.isSubstring(sp.Name, search5))
                    {
                        sp.isLookup = true;
                        sp.lookupNumber = "6";
                        sp.hidden = false;
                        if (filter5) { sp.hidden = true; }
                    }
                }
            }

        }



        public void AddMobTrailPoint(MobTrailPoint work)
        {

            if (!mobtrails.Contains(work))

                mobtrails.Add(work);

        }



        // TODO: make sure it is not changed... 

        public Hashtable GetMobsReadonly()
        {

            return mobs;

        }



        // TODO: make sure it is not changed... 

        public ArrayList GetMobTrailsReadonly()
        {

            return mobtrails;

        }



        // TODO: make sure it is not changed... 

        public ArrayList GetItemsReadonly()
        {

            return items;

        }



        public bool SelectTimer(float delta, float x, float y)
        {



            SPAWNTIMER st = FindTimer(delta, x, y);



            if ((st != null))
            {
                if (Settings.Instance.AutoSelectSpawnList && st.itmSpawnTimerList != null)
                {
                    st.itmSpawnTimerList.EnsureVisible();
                    st.itmSpawnTimerList.Selected = true;
                }
                SPAWNINFO sp = FindMobTimer(st.SpawnLoc);

                if (sp == null)

                    selectedID = 99999;

                else

                    selectedID = (int)sp.SpawnID;



                SpawnX = st.X;

                SpawnY = st.Y;

                //selectedID = 99999;

                return true;

            }

            else
            {

                return false;

            }

        }


        public bool SelectGroundItem(float delta, float x, float y)
        {


            GroundItem gi = FindGroundItem(delta, x, y);

            if ((gi != null))
            {
                if (Settings.Instance.AutoSelectSpawnList)
                {

                    gi.listitem.EnsureVisible();

                    gi.listitem.Selected = true;

                }

                selectedID = 99999;

                SpawnX = gi.X;

                SpawnY = gi.Y;

                return true;

            }

            else
            {

                return false;

            }

        }


        public bool SelectMob(float delta, float x, float y)
        {

            SPAWNINFO sp = FindMobNoPet(delta, x, y);

            if (sp == null)

                sp = FindMob(delta, x, y);



            if (sp != null)
            {

                if (Settings.Instance.AutoSelectSpawnList)
                {

                    sp.listitem.EnsureVisible();

                    sp.listitem.Selected = true;

                }

                selectedID = (int)sp.SpawnID;

                SpawnX = -1.0f;

                SpawnY = -1.0f;

                return true;

            }

            else
            {

                return false;

            }

        }

        public SPAWNINFO FindMobNoPet(float delta, float x, float y)
        {

            try
            {

                foreach (SPAWNINFO sp in mobs.Values)
                {

                    if (!sp.filtered && !sp.hidden && !sp.isFamiliar && !sp.isPet && !sp.isFamiliar && !sp.isMerc)
                    {

                        if (sp.X < x + delta && sp.X > x - delta && sp.Y < y + delta && sp.Y > y - delta)
                        {

                            return sp;

                        }

                    }

                }

                return null;

            }

            catch (Exception ex)
            {

                LogLib.WriteLine("Error in FindMobNoPet(): ", ex);

                return null;

            }

        }

        public SPAWNINFO FindMobNoPetNoPlayerNoCorpse(float delta, float x, float y)
        {

            try
            {

                foreach (SPAWNINFO sp in mobs.Values)
                {

                    if (!sp.hidden && !sp.isFamiliar && !sp.isPet && !sp.isFamiliar && !sp.isMerc && !sp.m_isPlayer && !sp.isCorpse)
                    {

                        if (sp.X < x + delta && sp.X > x - delta && sp.Y < y + delta && sp.Y > y - delta)
                        {

                            return sp;

                        }

                    }

                }

                return null;

            }

            catch (Exception ex)
            {

                LogLib.WriteLine("Error in FindMobNoPetNoPlayerNoCorpse(): ", ex);

                return null;

            }

        }

        public SPAWNINFO FindMobNoPetNoPlayer(float delta, float x, float y)
        {

            try
            {

                foreach (SPAWNINFO sp in mobs.Values)
                {

                    if (!sp.hidden && !sp.isFamiliar && !sp.isPet && !sp.isFamiliar && !sp.isMerc && !sp.isCorpse)
                    {

                        if (sp.X < x + delta && sp.X > x - delta && sp.Y < y + delta && sp.Y > y - delta)
                        {

                            return sp;

                        }

                    }

                }

                return null;

            }

            catch (Exception ex)
            {

                LogLib.WriteLine("Error in FindMobNoPetNoPlayer(): ", ex);

                return null;

            }

        }

        public SPAWNINFO FindMob(float delta, float x, float y)
        {

            try
            {

                foreach (SPAWNINFO sp in mobs.Values)
                {

                    if (!sp.hidden && !sp.filtered)
                    {

                        if (sp.X < x + delta && sp.X > x - delta && sp.Y < y + delta && sp.Y > y - delta)
                        {

                            return sp;

                        }

                    }

                }

                return null;

            }

            catch (Exception ex)
            {

                LogLib.WriteLine("Error in FindMob(): ", ex);

                return null;

            }

        }

        public SPAWNINFO FindMobTimer(string spawnLoc)
        {

            try
            {

                foreach (SPAWNINFO sp in mobs.Values)
                {

                    if ((sp.SpawnLoc == spawnLoc) && (sp.Type == 1))
                    {

                        return sp;

                    }

                }

                return null;

            }

            catch (Exception ex)
            {

                LogLib.WriteLine("Error in FindMobTimer(): ", ex);

                return null;

            }

        }

        public SPAWNTIMER FindListViewTimer(ListViewItem listItem)
        {
            try
            {
                // This returns mobsTimer2
                foreach (SPAWNTIMER st in mobsTimers.GetRespawned().Values)
                {
                    if (st.itmSpawnTimerList == listItem)
                        return st;
                }
                return null;

            }

            catch (Exception ex)
            {

                LogLib.WriteLine("Error in SPAWNTIMER FindTimer(): ", ex);

                return null;

            }

        }


        public SPAWNTIMER FindTimer(float delta, float x, float y)
        {

            try
            {
                // This returns mobsTimer2
                foreach (SPAWNTIMER st in mobsTimers.GetRespawned().Values)
                {

                    if (st.X < x + delta && st.X > x - delta && st.Y < y + delta && st.Y > y - delta)

                        return st;

                }

                return null;

            }

            catch (Exception ex)
            {

                LogLib.WriteLine("Error in SPAWNTIMER FindTimer(): ", ex);

                return null;

            }

        }

        public SPAWNINFO FindSpawnTimer(float delta, float x, float y)
        {

            try
            {

                foreach (SPAWNINFO st in mobsTimers.GetRespawned().Values)
                {

                    if (st.X < x + delta && st.X > x - delta && st.Y < y + delta && st.Y > y - delta)

                        return st;

                }

                return null;

            }

            catch (Exception ex)
            {

                LogLib.WriteLine("Error in SPAWNINFO FindTimer(): ", ex);

                return null;

            }

        }



        public GroundItem FindGroundItem(float delta, float x, float y)
        {

            foreach (GroundItem gi in items)
            {

                if (!gi.filtered && gi.X < x + delta && gi.X > x - delta && gi.Y < y + delta && gi.Y > y - delta)
                {

                    return gi;

                }

            }

            return null;

        }

        public GroundItem FindGroundItemNoFilter(float delta, float x, float y)
        {

            foreach (GroundItem gi in items)
            {

                if (gi.X < x + delta && gi.X > x - delta && gi.Y < y + delta && gi.Y > y - delta)
                {

                    return gi;

                }

            }

            return null;

        }

        public SPAWNINFO GetSelectedMob()
        {

            return (SPAWNINFO)mobs[(uint)selectedID];

        }





        public void InitLookups()
        {

            Classes = GetStrArrayFromTextFile(Path.Combine(Settings.Instance.CfgDir, "Classes.txt"));

            Races = GetStrArrayFromTextFile(Path.Combine(Settings.Instance.CfgDir, "Races.txt"));

            itemList.Clear();

            ReadItemList(Path.Combine(Settings.Instance.CfgDir, "GroundItems.ini"));

            zoneMap.ColorChart.Initialise(Path.Combine(Settings.Instance.CfgDir, "RGB.txt"));

        }



        private string[] GetStrArrayFromTextFile(string filePath)
        {

            ArrayList al = new ArrayList();

            string line;

            if (File.Exists(filePath))
            {

                FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);

                StreamReader sr = new StreamReader(fs);
                do
                {

                    line = sr.ReadLine();

                    if (line != null)
                    {

                        line = line.Trim();

                        if (line != "" && line.Substring(0, 1) != "#")

                            al.Add(line);

                    }

                } while (line != null);



                sr.Close();

                fs.Close();
            }

            string[] retArray = (string[])al.ToArray(Type.GetType("System.String"));

            return retArray;

        }

        private void ReadItemList(string filePath)
        {

            string tok = "";

            string line = "";

            IFormatProvider NumFormat = new CultureInfo("en-US");

            if (!File.Exists(filePath))
            {

                // we did not find the GroundItems file

                LogLib.WriteLine("GroundItems.ini file not found", LogLevel.Warning);

                return;

            }



            FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);

            StreamReader sr = new StreamReader(fs);



            do
            {

                line = sr.ReadLine();

                if (line != null)
                {

                    line = line.Trim();

                    if (line.Length > 0 && (!line.StartsWith("[") && !line.StartsWith("#")))
                    {

                        ListItem thisitem = new ListItem();

                        if ((tok = ZoneMap.getnexttoken(ref line, '=')) != null)
                        {

                            thisitem.ActorDef = tok.ToUpper();

                            if ((tok = ZoneMap.getnexttoken(ref line, ',')) != null)
                            {

                                thisitem.Name = tok;

                                // Remove the starting IT to get at ID number

                                string temp = thisitem.ActorDef.Remove(0, 2);

                                if ((tok = ZoneMap.getnexttoken(ref temp, '_')) != null)
                                {

                                    thisitem.ID = int.Parse(tok, NumFormat);

                                    // We got this far, so we have a valid item to add

                                    if (!itemList.ContainsKey(thisitem.ID))
                                    {

                                        try { itemList.Add(thisitem.ID, thisitem); }

                                        catch (Exception ex) { LogLib.WriteLine("Error adding " + thisitem.ID + " to items hashtable: ", ex); }

                                    }

                                }

                            }

                        }

                    }

                }

            } while (line != null);



            sr.Close();

            fs.Close();

            //string[] retArray = (string[])al.ToArray(Type.GetType("System.String"));

            return;

        }


        public string GetItemDescription(string ActorDef)
        {

            // Get description from list made using GroundItems.txt

            string tok = "";

            // Remove the starting IT to get at ID number

            string temp = ActorDef.Remove(0, 2);

            if ((tok = ZoneMap.getnexttoken(ref temp, '_')) != null)
            {

                IFormatProvider NumFormat = new CultureInfo("en-US");

                int lookupid = int.Parse(tok, NumFormat);

                // We got this far, so we have a valid item to add

                if (itemList.ContainsKey(lookupid))
                {

                    ListItem lis = (ListItem)itemList[lookupid];

                    return lis.Name.ToString();
                }
            }
            return ActorDef;
        }


        private string ArrayIndextoStr(string[] source, int index)
        {

            if (index < source.GetLowerBound(0) || index > source.GetUpperBound(0))

                return (String.Format("{0}: Unknown", index));

            else

                return source[index];

        }

        public void checkMobs(ListViewPanel SpawnList, ListViewPanel GroundItemList)
        {

            ArrayList deletedItems = new ArrayList();

            ArrayList delListItems = new ArrayList();



            // Increment the remove timers on all the ground spawns

            foreach (GroundItem sp in items)
            {

                if (sp.gone >= ditchGone) deletedItems.Add(sp);

                else sp.gone++;

            }

            // Remove any that have been marked for deletion
            if (deletedItems.Count > 0)
            {
                if (zoning || deletedItems.Count > 5)
                    GroundItemList.listView.BeginUpdate();

                foreach (GroundItem gi in deletedItems)
                {

                    GroundItemList.listView.Items.Remove(gi.listitem);

                    gi.listitem = null;

                    items.Remove(gi);

                }

                if (zoning || deletedItems.Count > 5)

                    GroundItemList.listView.EndUpdate();

            }

            deletedItems.Clear();

            // Increment the remove timers on all the mobs

            foreach (SPAWNINFO sp in mobs.Values)
            {

                if (sp.delFromList)
                {

                    sp.delFromList = false;

                    delListItems.Add(sp);

                }

                else if (sp.gone >= ditchGone) deletedItems.Add(sp);

                else sp.gone++;

                //if (sp.gone != ditchGone) sp.gone++;

                //else deletedItems.Add(sp);

            }

            // Remove any that have been marked for deletion

            if (deletedItems.Count > 0 || delListItems.Count > 0)
            {
                if (zoning || deletedItems.Count > 5 || delListItems.Count > 5)
                    SpawnList.listView.BeginUpdate();

                foreach (SPAWNINFO sp in deletedItems)
                {

                    SpawnList.listView.Items.Remove(sp.listitem);

                    sp.listitem = null;

                    mobs.Remove(sp.SpawnID);

                }

                foreach (SPAWNINFO sp in delListItems)
                {

                    SpawnList.listView.Items.Remove(sp.listitem);

                }

                if (zoning || deletedItems.Count > 5 || delListItems.Count > 5)
                    SpawnList.listView.EndUpdate();

                delListItems.Clear();

                deletedItems.Clear();

            }

        }



        public void ProcessGroundItems(SPAWNINFO si, Filters filters, ListViewPanel GroundItemList)
        {

            LogLib.WriteLine("Entering ProcessGroundItems()", LogLevel.Trace);

            try
            {

                bool found = false;



                foreach (GroundItem gi in items)

                    if (gi.Name == si.Name && gi.X == si.X && gi.Y == si.Y && gi.Z == si.Z)
                    {

                        found = true;

                        gi.gone = 0;

                        break;

                    }



                if (!found)
                {

                    GroundItem gi = new GroundItem();

                    gi.X = si.X;

                    gi.Y = si.Y;

                    gi.Z = si.Z;

                    gi.Name = si.Name;

                    gi.Desc = GetItemDescription(si.Name);

                    string itemname = gi.Desc.ToLower();

                    alerts.CheckGroundItem(gi, filters, itemname);



                    ListViewItem item1 = new ListViewItem(gi.Desc);

                    item1.SubItems.Add(si.Name);

                    DateTime dt = DateTime.Now;

                    item1.SubItems.Add(dt.ToLongTimeString());

                    item1.SubItems.Add(si.X.ToString("#.000"));

                    item1.SubItems.Add(si.Y.ToString("#.000"));

                    item1.SubItems.Add(si.Z.ToString("#.000"));

                    gi.listitem = item1;

                    items.Add(gi);


                    // Add it to the ground item list
                    newGroundItems.Add(item1);

                }

            }

            catch (Exception ex) { LogLib.WriteLine("Error in ProcessGroundItems(): ", ex); }

            LogLib.WriteLine("Exiting ProcessGroundItems()", LogLevel.Trace);

        }



        public void ProcessTarget(SPAWNINFO si)
        {

            LogLib.WriteLine("Entering ProcessTarget()", LogLevel.Trace);

            try
            {

                if (Settings.Instance.AutoSelectEQTarget)
                {

                    if ((EQSelectedID != (int)si.SpawnID))
                    {

                        EQSelectedID = (int)si.SpawnID;

                        selectedID = (int)si.SpawnID;



                        SpawnX = -1.0f;

                        SpawnY = -1.0f;



                        foreach (SPAWNINFO sp in mobs.Values)
                        {

                            if (sp.SpawnID == EQSelectedID)
                            {

                                if (Settings.Instance.AutoSelectSpawnList)
                                {

                                    sp.listitem.EnsureVisible();

                                    sp.listitem.Selected = true;

                                }

                                break;

                            }

                        }

                    }

                }

            }

            catch (Exception ex) { LogLib.WriteLine("Error in ProcessTarget(): ", ex); }

            LogLib.WriteLine("Exiting ProcessTarget()", LogLevel.Trace);

        }

        public void ProcessWorld(SPAWNINFO si)
        {

            LogLib.WriteLine("Entering ProcessWorld()", LogLevel.Trace);

            try
            {

                int gameDay = (int)si.Level;

                int gameHour = (int)si.Type - 1;

                int gameMin = (int)si.Class;

                int gameMonth = (int)si.Hide;

                int gameYear = (int)si.Race;

                gametime = new DateTime(gameYear, gameMonth, gameDay, gameHour, gameMin, 0);

            }

            catch (Exception ex) { LogLib.WriteLine("Error in ProcessWorld(): ", ex); }

            LogLib.WriteLine("Exiting ProcessWorld()", LogLevel.Trace);

        }

        public void UpdateMobListColors()
        {

            if (mobs != null)
            {

                foreach (SPAWNINFO si in mobs.Values)
                {

                    ListViewItem li = si.listitem;

                    if (li != null)
                    {

                        if (si.Type == 2 || si.Type == 3 || si.isLDONObject)

                            li.ForeColor = Color.Gray;

                        else if (si.isEventController)

                            li.ForeColor = Color.DarkOrchid;

                        else
                        {

                            li.ForeColor = conColors[si.Level].Color;

                            if (li.ForeColor == Color.Maroon)

                                li.ForeColor = Color.Red;

                            // Change the colors to be more visible on white if the background is white

                            if (Settings.Instance.ListBackColor == Color.White)
                            {

                                if (li.ForeColor == Color.White)

                                    li.ForeColor = Color.Black;

                                else if (li.ForeColor == Color.Yellow)

                                    li.ForeColor = Color.Goldenrod;

                            }

                            if (Settings.Instance.ListBackColor == Color.Black)
                            {

                                if (li.ForeColor == Color.Black)

                                    li.ForeColor = Color.White;

                            }

                        }

                    }

                }

            }

        }

        public void SaveMobs()
        {



            DateTime dt = DateTime.Now;



            string filename = zoneMap.shortname + " - ";

            filename += dt.Month.ToString() + "-" + dt.Day + "-" + dt.Year + " " + dt.Hour + "-" + dt.Minute + ".txt";



            StreamWriter sw = new StreamWriter(filename, false);



            sw.Write("Name\tLevel\tClass\tRace\tLastname\tType\tInvis\tRun Speed\tSpawnID\tX\tY\tZ\tHeading");



            foreach (SPAWNINFO si in mobs.Values)
            {

                sw.WriteLine("{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\t{9}\t{10}\t{11}\t{12}", si.Name, si.Level, classNumToString(si.Class),

                    raceNumtoString(si.Race), si.Lastname, typeToString(si.Type), hideNumToString(si.Hide), si.SpeedRun, si.SpawnID, si.Y, si.X, si.Z, CalcRealHeading(si));

            }



            sw.Close();

        }



        public void SetSelectedID(int id)
        {

            selectedID = id;

            SpawnX = -1.0f;

            SpawnY = -1.0f;



            // TODO: notify/invalidate listeners

        }

        public void SetSelectedTimer(float x, float y)
        {

            SPAWNTIMER st = FindTimer(1.0f, x, y);



            if ((st != null))
            {

                SPAWNINFO sp = FindMobTimer(st.SpawnLoc);

                if (sp == null)

                    selectedID = 99999;

                else

                    selectedID = (int)sp.SpawnID;



                SpawnX = st.X;

                SpawnY = st.Y;

            }

        }

        public void SetSelectedGroundItem(float x, float y)
        {

            GroundItem gi = FindGroundItemNoFilter(1.0f, x, y);

            if ((gi != null))
            {

                selectedID = 99999;

                SpawnX = gi.X;

                SpawnY = gi.Y;

            }

        }

        public static string FixMobName(string name)
        {

            // if first char is "_" dont replace

            if (name.IndexOf("_") == 0)

                return name;

            else

                return name.Replace("_", " ");

        }

        public string FixMobNameToo(string name)
        {
            return Regex.Replace(name, "^*[^a-zA-Z ]", "");
        }

        public string classNumToString(int num)
        {

            return ArrayIndextoStr(Classes, num);

        }



        public string itemNumToString(int num)
        {

            if (itemList.ContainsKey(num))
            {

                ListItem lis = (ListItem)itemList[num];

                return lis.Name.ToString();

            }

            else
            {

                return num.ToString();

            }

        }



        public string raceNumtoString(int num)
        {
            if (num == 2250)
                return "Interactive Object";

            return ArrayIndextoStr(Races, (int)num);
        }


        public string typeToString(byte num)
        {

            return ArrayIndextoStr(Spawntypes, (int)num);

        }


        public string hideNumToString(byte num)
        {

            return ArrayIndextoStr(VisTypes, (int)num);

        }

        public void BeginProcessPacket()
        {

            newSpawns.Clear();

            newGroundItems.Clear();

        }

        public void ProcessSpawnList(ListViewPanel SpawnList)
        {

            LogLib.WriteLine("Entering ProcessSpawnList()", LogLevel.Trace);

            try
            {

                if (newSpawns.Count > 0)
                {
                    if (zoning)
                        SpawnList.listView.BeginUpdate();
                    ListViewItem[] items = new ListViewItem[newSpawns.Count];

                    int d = 0;

                    foreach (ListViewItem i in newSpawns) items[d++] = i;

                    try
                    {
                        SpawnList.listView.Items.AddRange(items);
                    }

                    catch (Exception ex) { LogLib.WriteLine("Error Loading SpawnList: ", ex); }

                    newSpawns.Clear();
                    if (zoning)
                        SpawnList.listView.EndUpdate();
                }

            }

            catch (Exception ex) { LogLib.WriteLine("Error in ProcessSpawnList(): ", ex); }

            LogLib.WriteLine("Exiting ProcessSpawnList()", LogLevel.Trace);

        }

        public void ProcessGroundItemList(ListViewPanel GroundItemList)
        {

            LogLib.WriteLine("Entering ProcessGroundItemList()", LogLevel.Trace);

            try
            {

                if (newGroundItems.Count > 0)
                {

                    ListViewItem[] items = new ListViewItem[newGroundItems.Count];

                    int d = 0;

                    foreach (ListViewItem i in newGroundItems) items[d++] = i;

                    try
                    {

                        GroundItemList.listView.Items.AddRange(items);

                    }

                    catch (Exception ex) { LogLib.WriteLine("Error Loading GroundItem: ", ex); }

                    newGroundItems.Clear();

                }

            }

            catch (Exception ex) { LogLib.WriteLine("Error in ProcessGroundItemList(): ", ex); }

            LogLib.WriteLine("Exiting ProcessGroundItemList()", LogLevel.Trace);

        }

        public float CalcRealHeading(SPAWNINFO sp)
        {

            try
            {

                if (sp.Heading >= 0 && sp.Heading < 512)

                    return (sp.Heading / 512 * 360);

                else

                    return 0;

            }

            catch (Exception ex)
            {

                LogLib.WriteLine("Error with CalcRealHeading: ", ex);

                return 0;

            }

        }



        #region ProcessPlayer

        public void ProcessPlayer(SPAWNINFO si, myseq.frmMain f1)
        {

            LogLib.WriteLine("Entering ProcessPlayer()", LogLevel.Trace);

            try
            {

                playerinfo.SpawnID = si.SpawnID;

                if (playerinfo.Name != si.Name || playerinfo.Name.ToString() == string.Empty)
                {
                    playerinfo.Name = si.Name;
                    f1.SetCharSelection(playerinfo.Name.ToString());
                    f1.SetTitle();

                }
                else
                {
                    // needed? doubt it...
                    playerinfo.Name = si.Name;

                }

                playerinfo.Lastname = si.Lastname;

                if ((playerinfo.X != si.X) || (playerinfo.Y != si.Y))
                {

                    playerinfo.X = si.X;

                    playerinfo.Y = si.Y;

                    if (Settings.Instance.FollowOption == FollowOption.Player)

                        f1.ReAdjust();

                }

                playerinfo.Z = si.Z;

                playerinfo.Heading = si.Heading;

                playerinfo.Hide = si.Hide;

                playerinfo.SpeedRun = si.SpeedRun;

                if (playerinfo.Level != si.Level)
                {
                    if (f1.gConBaseName.Length > 0)
                    {
                        if (si.Level > playerinfo.Level)
                        {
                            int diff = si.Level - playerinfo.Level;
                            f1.gconLevel += diff;
                        }
                        else
                        {
                            int diff = playerinfo.Level - si.Level;
                            f1.gconLevel -= diff;
                        }
                        if (f1.gconLevel > MaxLevel)
                            f1.gconLevel = MaxLevel;
                        if (f1.gconLevel < 1)
                            f1.gconLevel = -1;
                        if (f1.gconLevel == -1)
                        {
                            f1.gConBaseName = "";
                        }
                        f1.gLastconLevel = f1.gconLevel;
                        Settings.Instance.LevelOverride = f1.gconLevel;
                    }
                    playerinfo.Level = si.Level;
                    fillConColors(f1);

                    // update mob list con colors

                    UpdateMobListColors();

                }
                if (f1.gLastconLevel != f1.gconLevel)
                {
                    f1.gLastconLevel = f1.gconLevel;
                    fillConColors(f1);
                    UpdateMobListColors();
                }

            }

            catch (Exception ex) { LogLib.WriteLine("Error in ProcessPlayer(): ", ex); }

            LogLib.WriteLine("Exiting ProcessPlayer()", LogLevel.Trace);

        }

        #endregion



        // TODO: this is to be replaced by a notification mechanism        

        //public void MustReadjust()

        //{

        //    m_readjustRequired = true;

        //}



        public void fillConColors(frmMain f1)
        {

            try
            {

                int c = 0;

                int level;



                if (Settings.Instance.LevelOverride == -1)
                {
                    f1.toolStripLevel.Text = "Auto";
                    level = playerinfo.Level;
                }
                else
                {
                    level = Settings.Instance.LevelOverride;
                    f1.toolStripLevel.Text = level.ToString();
                }
                yellowRange = 3;

                cyanRange = -5;

                greenRange = (-1) * level;

                greyRange = (-1) * level;



                String ConColorsFile = Path.Combine(Settings.Instance.CfgDir, "ConLevels.Ini");

                // If using SoD/Titanium Con Colors

                if (Settings.Instance.SoDCon)
                {

                    yellowRange = 2;

                    greyRange = (-1) * level;

                    if (level < 9)
                    {

                        greenRange = -3;

                        cyanRange = -7;

                    }
                    else if (level < 13)
                    {

                        greenRange = -5;

                        cyanRange = -3;

                    }
                    else if (level < 17)
                    {

                        greenRange = -6;

                        cyanRange = -4;

                    }
                    else if (level < 21)
                    {

                        greenRange = -7;

                        cyanRange = -5;

                    }
                    else if (level < 25)
                    {

                        greenRange = -8;

                        cyanRange = -6;

                    }
                    else if (level < 29)
                    {

                        greenRange = -9;

                        cyanRange = -7;

                    }
                    else if (level < 31)
                    {

                        greenRange = -10;

                        cyanRange = -8;

                    }
                    else if (level < 33)
                    {

                        greenRange = -11;

                        cyanRange = -8;

                    }
                    else if (level < 37)
                    {

                        greenRange = -12;

                        cyanRange = -9;

                    }
                    else if (level < 41)
                    {

                        greenRange = -13;

                        cyanRange = -10;

                    }
                    else if (level < 45)
                    {

                        greenRange = -15;

                        cyanRange = -11;

                    }
                    else if (level < 49)
                    {

                        greenRange = -16;

                        cyanRange = -12;

                    }
                    else if (level < 53)
                    {

                        greenRange = -17;

                        cyanRange = -13;

                    }
                    else if (level < 55)
                    {

                        greenRange = -18;

                        cyanRange = -14;

                    }
                    else if (level < 57)
                    {

                        greenRange = -19;

                        cyanRange = -14;

                    }

                    else
                    {

                        greenRange = -20;

                        cyanRange = -15;

                    }

                }

                // If using SoF Con Colors

                else if (Settings.Instance.SoFCon)
                {

                    yellowRange = 3;

                    cyanRange = -5;

                    if (level < 9)
                    {

                        greyRange = -3;

                        greenRange = -7;

                    }

                    else if (level < 10)
                    {

                        greyRange = -4;

                        greenRange = -3;

                    }

                    else if (level < 13)
                    {

                        greyRange = -5;

                        greenRange = -3;

                    }

                    else if (level < 17)
                    {

                        greyRange = -6;

                        greenRange = -4;

                    }

                    else if (level < 21)
                    {

                        greyRange = -7;

                        greenRange = -5;

                    }

                    else if (level < 25)
                    {

                        greyRange = -8;

                        greenRange = -6;

                    }

                    else if (level < 29)
                    {

                        greyRange = -9;

                        greenRange = -7;

                    }

                    else if (level < 31)
                    {

                        greyRange = -10;

                        greenRange = -8;

                    }

                    else if (level < 33)
                    {

                        greyRange = -11;

                        greenRange = -8;

                    }

                    else if (level < 37)
                    {

                        greyRange = -12;

                        greenRange = -9;

                    }

                    else if (level < 41)
                    {

                        greyRange = -13;

                        greenRange = -10;

                    }

                    else if (level < 45)
                    {

                        greyRange = -15;

                        greenRange = -11;

                    }

                    else if (level < 49)
                    {

                        greyRange = -16;

                        greenRange = -12;

                    }

                    else if (level < 53)
                    {

                        greyRange = -17;

                        greenRange = -13;

                    }

                    else if (level < 55)
                    {

                        greyRange = -18;

                        greenRange = -14;

                    }

                    else if (level < 57)
                    {

                        greyRange = -19;

                        greenRange = -14;

                    }

                    else
                    {

                        greyRange = -20;

                        greenRange = -15;

                    }

                }

                else if (File.Exists(ConColorsFile))
                {

                    IniFile Ini = new IniFile(ConColorsFile);

                    string sIniValue = "";

                    sIniValue = Ini.ReadValue("Con Levels", level.ToString(), "0/0/0");

                    string yellowLevels = "";

                    yellowLevels = Ini.ReadValue("Con Levels", "0", "3");

                    string[] ConLevels = sIniValue.Split('/');



                    greyRange = Convert.ToInt32(ConLevels[0]) - level + 1;

                    greenRange = Convert.ToInt32(ConLevels[1]) - level + 1;

                    cyanRange = Convert.ToInt32(ConLevels[2]) - level + 1;

                    yellowRange = Convert.ToInt32(yellowLevels);

                }

                else if (Settings.Instance.DefaultCon)
                {

                    // Using Default Con Colors

                    cyanRange = -5;

                    if (level < 16) // verified
                    {

                        greyRange = -5;

                        greenRange = -5;

                    }

                    else if (level < 19) // verified
                    {

                        greyRange = -6;

                        greenRange = -5;

                    }

                    else if (level < 21) // verified
                    {

                        greyRange = -7;

                        greenRange = -5;

                    }

                    else if (level < 22) // verified
                    {

                        greyRange = -7;

                        greenRange = -6;

                    }

                    else if (level < 25) // verified
                    {

                        greyRange = -8;

                        greenRange = -6;

                    }

                    else if (level < 28) // verified
                    {

                        greyRange = -9;

                        greenRange = -7;

                    }

                    else if (level < 29) // verified
                    {

                        greyRange = -10;

                        greenRange = -7;

                    }

                    else if (level < 31) // verified
                    {

                        greyRange = -10;

                        greenRange = -8;

                    }

                    else if (level < 33) // verified
                    {

                        greyRange = -11;

                        greenRange = -8;

                    }

                    else if (level < 34) // verified
                    {

                        greyRange = -11;

                        greenRange = -9;

                    }

                    else if (level < 37) // verified
                    {

                        greyRange = -12;

                        greenRange = -9;

                    }

                    else if (level < 40) // verified
                    {

                        greyRange = -13;

                        greenRange = -10;

                    }

                    else if (level < 41) // Verified
                    {

                        greyRange = -14;

                        greenRange = -10;

                    }

                    else if (level < 43) // Verified
                    {

                        greyRange = -14;

                        greenRange = -11;

                    }

                    else if (level < 45)  // Verified
                    {

                        greyRange = -15;

                        greenRange = -11;

                    }

                    else if (level < 46)  // Verified
                    {

                        greyRange = -15;

                        greenRange = -12;

                    }

                    else if (level < 49)  // Verified
                    {

                        greyRange = -16;

                        greenRange = -12;

                    }

                    else if (level < 51) // Verified at 50
                    {

                        greyRange = -17;

                        greenRange = -13;

                    }

                    else if (level < 53)
                    {

                        greyRange = -18;

                        greenRange = -14;

                    }

                    else if (level < 57)
                    {

                        greyRange = -20;

                        greenRange = -15;

                    }

                    else
                    {

                        greyRange = -21;

                        greenRange = -16;

                    }
                }



                // Set the Grey Cons

                for (c = 0; c < (greyRange + level); c++)
                {

                    conColors[c] = new SolidBrush(Color.Gray);

                }

                // Set the Green Cons

                for (; c < (greenRange + level); c++)
                {

                    conColors[c] = new SolidBrush(Color.Lime);

                }



                // Set the Light Blue Cons

                for (; c < (cyanRange + level); c++)
                {

                    conColors[c] = new SolidBrush(Color.Aqua);

                }



                // Set the Dark Blue Cons

                for (; c < level; c++)
                {

                    conColors[c] = new SolidBrush(Color.Blue);

                }



                // Set the Same Level Con

                conColors[c++] = new SolidBrush(Color.White);



                // Yellow Cons

                for (; c < (level + yellowRange + 1); c++)
                {

                    conColors[c] = new SolidBrush(Color.Yellow);

                }



                // 4 levels of bright red

                conColors[c++] = new SolidBrush(Color.Red);

                conColors[c++] = new SolidBrush(Color.Red);

                conColors[c++] = new SolidBrush(Color.Red);

                conColors[c++] = new SolidBrush(Color.Red);



                // Set the remaining levels to dark red

                for (; c < 1000; c++)
                {

                    conColors[c] = new SolidBrush(Color.Maroon);

                }

            }

            catch { }

        }



        public void Clear()
        {

            mobs.Clear();

            items.Clear();

            mobtrails.Clear();

        }

    }


}

