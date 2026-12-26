using System;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Structures;

namespace myseq
{
    /// <summary>Handles each spawn the server sends: keeps the known spawns and their list rows up to date.</summary>
    public class SpawnProcessor
    {
        private readonly EQData eq;
        private readonly Random rnd = new Random();

        public SpawnProcessor(EQData eq)
        {
            this.eq = eq;
        }

        public void ProcessSpawns(SPAWNINFO si, frmMain f1, ListViewPanel SpawnList, Filters filters, MapPane mapPane, RegexHelper reh, bool update_hidden)
        {
            eq.alerts.CorpseAlerts = Settings.Instance.CorpseAlerts;

            if (si.Name.Contains("a_tainted_egg"))
            {
                si.Class = 1;
            }

            try
            {
                // Converted mob collection to a hashtable so we can do
                // a fast lookup to see if a mob already exists
                if (eq.mobs.ContainsKey(si.SpawnID))
                    UpdateSpawn(si, f1, SpawnList, mapPane, update_hidden);
                else if (si.Name.Length > 0)
                    AddSpawn(si, f1, SpawnList, filters, mapPane, reh);
            }
            catch (Exception ex) { LogLib.WriteLine("Error in ProcessSpawns(): ", ex); }
        }

        private void UpdateSpawn(SPAWNINFO si, frmMain f1, ListViewPanel SpawnList, MapPane mapPane, bool update_hidden)
        {
            bool listReAdd = false;

            SPAWNINFO mob = (SPAWNINFO)eq.mobs[si.SpawnID];
            mob.gone = 0;
            if (update_hidden)
                mob.refresh = 100;
            // keep a reference to the listview item to speed up lookups.
            ListViewItem li = mob.listitem;
            // some of these should not change often, so only check every 10 times through
            if (mob.refresh > 10)
            {
                // Update Hidden flags
                if (update_hidden)
                {
                    if (mob.isCorpse)
                    {
                        if (mob.m_isPlayer)
                        {
                            // My Corpse
                            if (mob.m_isMyCorpse)
                            {
                                if (!Settings.Instance.ShowMyCorpse)
                                    si.hidden = true;
                                else
                                    si.hidden = false;
                            }
                            else
                            {
                                // Other Players Corpses
                                if (!Settings.Instance.ShowPCCorpses)
                                    si.hidden = true;
                                else
                                    si.hidden = false;
                            }
                        }
                        else
                        {
                            if (!Settings.Instance.ShowCorpses)
                                si.hidden = true;
                            else
                                si.hidden = false;
                        }
                    }
                    else if (mob.m_isPlayer)
                    {
                        if (!Settings.Instance.ShowPlayers)
                            si.hidden = true;
                        else
                            si.hidden = false;
                    }
                    else
                    {
                        // non-corpse, non-player spawn (aka NPC)
                        if (!Settings.Instance.ShowNPCs) // hides all NPCs
                            si.hidden = true;
                        else
                        {
                            si.hidden = false;
                            if (mob.isEventController && !Settings.Instance.ShowInvis) // Invis Men
                                si.hidden = true;
                            else if (mob.isMount && !Settings.Instance.ShowMounts) // Mounts
                                si.hidden = true;
                            else if (mob.isPet && !Settings.Instance.ShowPets) // Pets
                                si.hidden = true;
                            else if (mob.isFamiliar && !Settings.Instance.ShowFamiliars) // Familiars
                                si.hidden = true;
                        }
                    }
                    if (si.hidden && !mob.hidden) mob.delFromList = true;
                    if (!si.hidden && mob.hidden) listReAdd = true;
                    mob.hidden = si.hidden;
                } // end update_hidden
                // Update mob types
                if (mob.Type != si.Type)
                {
                    mob.Type = si.Type;
                    li.SubItems[8].Text = eq.typeToString(si.Type);
                    if (si.Type == 2 || si.Type == 3)
                    {
                        li.ForeColor = Color.Gray;
                        mob.isCorpse = true;
                        if (!eq.alerts.CorpseAlerts)
                        {
                            mob.isHunt = false;
                            mob.isCaution = false;
                            mob.isDanger = false;
                            mob.isAlert = false;
                        }
                    }
                    else if ((si.Race == 127) && ((si.Name.IndexOf("_") == 0) || (si.Level < 2) || (si.Class == 62))) // Invisible Man Race
                    {
                        li.ForeColor = Color.DarkOrchid;
                        si.isEventController = true;
                    }
                    else if (si.Class == 62)
                    {
                        li.ForeColor = Color.Gray;
                        si.isLDONObject = true;
                    }
                    else
                    {
                        li.ForeColor = eq.conColors[si.Level].Color;
                        if (li.ForeColor == Color.Maroon)
                            li.ForeColor = Color.Red;
                        else if (SpawnList.listView.BackColor == Color.White)
                        {
                            // Change the colors to be more visible on white if the background is white
                            if (li.ForeColor == Color.White)
                                li.ForeColor = Color.Black;
                            else if (li.ForeColor == Color.Yellow)
                                li.ForeColor = Color.Goldenrod;
                        }
                    }
                }
                // check if the mob name has changed - eg when a mob dies.
                if ((si.Name.Length > 0) && (string.Compare(mob.Name, si.Name) != 0))
                {
                    string newname = EQData.FixMobName(si.Name);
                    string oldname = EQData.FixMobName(mob.Name);
                    // use replace so that we dont loose the alert prefixes.
                    li.Text = li.Text.Replace(oldname, newname);
                    if (!si.IsPlayer())
                    {
                        if ((si.Type == 2 || si.Type == 3))
                        {
                            // Corpses - lose alerts on map
                            si.isCorpse = true;
                            si.isHunt = false;
                            si.isCaution = false;
                            si.isDanger = false;
                            si.isAlert = false;
                            // moved the type change before this.  So now only trigger kills
                            // for name changes of corpses.
                            eq.mobsTimers.Kill(mob);
                        }
                    }
                    mob.Name = si.Name;
                }
                if (mob.Level != si.Level)
                {
                    mob.Level = si.Level;
                    li.SubItems[1].Text = si.Level.ToString();
                    // update forecolor
                    if (mob.Type == 2 || mob.Type == 3 || mob.isLDONObject)
                    {
                        li.ForeColor = Color.Gray;
                    }
                    else if (mob.isEventController)
                    {
                        li.ForeColor = Color.DarkOrchid;
                    }
                    else
                    {
                        li.ForeColor = eq.conColors[mob.Level].Color;
                        if (li.ForeColor == Color.Maroon)
                            li.ForeColor = Color.Red;
                        else if (SpawnList.listView.BackColor == Color.White)
                        {
                            // Change the colors to be more visible on white if the background is white
                            if (li.ForeColor == Color.White)
                                li.ForeColor = Color.Black;
                            else if (li.ForeColor == Color.Yellow)
                                li.ForeColor = Color.Goldenrod;
                        }
                    }
                }
                if (mob.Class != si.Class)
                {
                    mob.Class = si.Class;
                    li.SubItems[2].Text = eq.classNumToString(si.Class);
                }
                if (mob.Primary != si.Primary)
                {
                    mob.Primary = si.Primary;
                    if (si.Primary > 0)
                        li.SubItems[3].Text = eq.itemNumToString(si.Primary);
                    else
                        li.SubItems[3].Text = "";
                }
                if (mob.Offhand != si.Offhand)
                {
                    mob.Offhand = si.Offhand;
                    if (si.Offhand > 0)
                        li.SubItems[4].Text = eq.itemNumToString(si.Offhand);
                    else
                        li.SubItems[4].Text = "";
                }
                if (mob.Race != si.Race)
                {
                    mob.Race = si.Race;
                    li.SubItems[5].Text = eq.raceNumtoString(si.Race);
                }
                if (mob.OwnerID != si.OwnerID)
                {
                    mob.OwnerID = si.OwnerID;
                    if (mob.OwnerID == 0)
                    {
                        li.SubItems[6].Text = "";
                        mob.isPet = false;
                    }
                    else if (eq.mobs.ContainsKey(mob.OwnerID))
                    {
                        SPAWNINFO owner = (SPAWNINFO)eq.mobs[mob.OwnerID];
                        if (owner.IsPlayer())
                        {
                            mob.isPet = true;
                            li.ForeColor = Color.Gray;
                        }
                        else
                        {
                            mob.isPet = false;
                        }
                        li.SubItems[6].Text = EQData.FixMobName(owner.Name);
                    }
                    else
                    {
                        li.SubItems[6].Text = mob.OwnerID.ToString();
                        mob.isPet = false;
                    }
                }
                if (mob.Hide != si.Hide)
                {
                    mob.Hide = si.Hide;
                    li.SubItems[9].Text = eq.hideNumToString(si.Hide);
                }
                mob.refresh = 0;
            } // end refresh > 10
            mob.refresh++;
            // Set variables we dont want to trigger list update
            if ((eq.selectedID != (int)mob.SpawnID))
            {
                if (mob.X != si.X)
                {
                    // ensure that map is big enough to show all spawns.
                    if (mapPane != null && mapPane.scale.Value == 100M)
                        CheckMapMinMax(si);
                    mob.X = si.X;
                    if (mob.Y != si.Y)
                    {
                        mob.Y = si.Y;
                    }
                }
                else if (mob.Y != si.Y)
                {
                    mob.Y = si.Y;
                }
                // update these for all but selected mob, so they do not refresh for all mobs
                mob.Z = si.Z;
            }
            mob.Heading = si.Heading;
            mob.SpeedRun = si.SpeedRun;

            // Only the selected mob shows every change. The others change with their
            // details above (refresh is then 1), so the list is not redrawn all the time.
            string speed = si.SpeedRun.ToString();
            if ((eq.selectedID == (int)mob.SpawnID || mob.refresh == 1) && li.SubItems[10].Text != speed)
                li.SubItems[10].Text = speed;

            if ((mob.X != si.X) || (mob.Y != si.Y) || (mob.Z != si.Z))
            {
                // this should be the selected id
                // ensure that map is big enough to show all spawns.
                if (mapPane != null && mapPane.scale.Value == 100M)
                    CheckMapMinMax(si);
                mob.X = si.X;
                li.SubItems[14].Text = si.Y.ToString();

                mob.Y = si.Y;
                li.SubItems[13].Text = si.X.ToString();

                mob.Z = si.Z;
                li.SubItems[15].Text = si.Z.ToString();
                float sd = (float)Math.Sqrt(((si.X - eq.playerinfo.X) * ((si.X - eq.playerinfo.X))) +
                    ((si.Y - eq.playerinfo.Y) * (si.Y - eq.playerinfo.Y)) +
                    ((si.Z - eq.playerinfo.Z) * (si.Z - eq.playerinfo.Z)));

                if (Settings.Instance.FollowOption == FollowOption.Target)
                    f1.ReAdjust();
                li.SubItems[16].Text = sd.ToString("#.000");
            }
            if (listReAdd) eq.newSpawns.Add(li);
        }

        private void AddSpawn(SPAWNINFO si, frmMain f1, ListViewPanel SpawnList, Filters filters, MapPane mapPane, RegexHelper reh)
        {
            // LogLib.WriteLine(String.Format("Spawninfo Name: {0} Type: {1} Class {2} Race {3}",si.Name,si.Type,si.Class,si.Race), LogLevel.Info);
            bool alert = false;
            // ensure that map is big enough to show all spawns.
            if (mapPane != null && mapPane.scale.Value == 100M)
                CheckMapMinMax(si);
            // Set mob type info
            if (si.Type == 0)
            {
                // Players
                si.m_isPlayer = true;
                if (!Settings.Instance.ShowPlayers) si.hidden = true;
            }
            else
            {
                if (si.Type == 2 || si.Type == 3)
                {
                    // Corpses
                    si.isCorpse = true;
                    if (!eq.alerts.CorpseAlerts)
                    {
                        si.isHunt = false;
                        si.isCaution = false;
                        si.isDanger = false;
                        si.isAlert = false;
                    }
                    if ((si.Name.IndexOf("_") == -1) && (si.Name.IndexOf("a ") != 0) && (si.Name.IndexOf("an ") != 0))
                    {
                        si.m_isPlayer = true;
                        if (!Settings.Instance.ShowPCCorpses) si.hidden = true;
                        if (si.Name.Length > 0 && CheckMyCorpse(si.Name))
                        {
                            si.m_isMyCorpse = true;
                            if (!Settings.Instance.ShowMyCorpse)
                                si.hidden = true;
                            else
                                si.hidden = false;
                        }
                    }
                    else
                    {
                        if (!Settings.Instance.ShowCorpses) si.hidden = true;
                    }
                }
                else
                {
                    // non-corpse, non-player spawn (aka NPC)
                    if (!Settings.Instance.ShowNPCs) si.hidden = true;
                    if (si.OwnerID > 0)
                    {
                        SPAWNINFO owner;
                        if (eq.mobs.ContainsKey(si.OwnerID))
                        {
                            owner = (SPAWNINFO)eq.mobs[si.OwnerID];
                            if (owner.IsPlayer())
                            {
                                si.isPet = true;
                                if (!Settings.Instance.ShowPets) si.hidden = true;
                            }
                        }
                        else
                        {
                            // we didnt find owner, so set to 0
                            // so we can check again next update
                            si.OwnerID = 0;
                        }
                    }

                    if ((si.Race == 127) && ((si.Name.IndexOf("_") == 0) || (si.Level < 2) || (si.Class == 62))) // Invisible Man Race
                    {
                        si.isEventController = true;
                        if (!Settings.Instance.ShowInvis)
                            si.hidden = true;
                    }
                    else if (si.Class == 62)
                    {
                        si.isLDONObject = true;
                    }
                    // Mercenary Identification - Only do it once now
                    if ((si.Lastname != null) && (si.Lastname.Length > 0))
                    {
                        if (reh.IsMerc(si.Lastname))
                            si.isMerc = true;
                    }
                    else if (reh.IsMount(si.Name)) // Mounts
                    {
                        si.isMount = true;
                        if (!Settings.Instance.ShowMounts) si.hidden = true;
                    }
                    else if (reh.IsFamiliar(si.Name))
                    {
                        // reset these, if match a familiar
                        si.isPet = false;
                        si.hidden = false;
                        si.isFamiliar = true;
                        if (!Settings.Instance.ShowFamiliars) si.hidden = true;
                    }
                }
            }
            eq.mobsTimers.Spawn(si);
            if (si.Name.Length > 0)
            {
                string mobname;
                string matchmobname;

                if (si.isMerc)
                    mobname = eq.FixMobNameToo(si.Name);
                else
                    mobname = EQData.FixMobName(si.Name);
                matchmobname = FixMobNameMatch(mobname);
                if (matchmobname.Length < 2)
                    matchmobname = mobname;
                // The name with its punctuation, for filters such as "Bo`bark".
                string fullmobname = Regex.Replace(mobname, "[0-9]", "");
                string mobnameWithInfo = mobname;
                string primaryName = "";
                if (si.Primary > 0)
                    primaryName = eq.itemNumToString(si.Primary);
                string offhandName = "";
                if (si.Offhand > 0)
                    offhandName = eq.itemNumToString(si.Offhand);
                string loc = String.Format("{0:f3},{1:f3},{2:f3}", si.Y, si.X, si.Z);

                // Don't do alert matches for controllers, Ldon objects, pets, mercs, mounts, or familiars
                if (!si.isLDONObject && !si.isEventController && !si.isFamiliar && !si.isMount && !si.isMerc && si.OwnerID == 0)
                {
                    alert = eq.alerts.CheckSpawn(si, filters, matchmobname, fullmobname, primaryName, offhandName, ref mobnameWithInfo);

                    si.isLookup = false;
                    foreach (ToolStripTextBox box in new[] { f1.toolStripLookupBox, f1.toolStripLookupBox1, f1.toolStripLookupBox2,
                        f1.toolStripLookupBox3, f1.toolStripLookupBox4, f1.toolStripLookupBox5 })
                    {
                        if (box.Text.Length > 0 && box.Text != "Mob Search" &&
                            (Alerts.isSubstring(matchmobname, box.Text) || Alerts.isSubstring(fullmobname, box.Text)))
                            si.isLookup = true;
                    }
                }

                ListViewItem item1 = new ListViewItem(mobnameWithInfo);
                item1.SubItems.Add(si.Level.ToString());
                item1.SubItems.Add(eq.classNumToString(si.Class));
                if (si.Primary > 0)
                    item1.SubItems.Add(eq.itemNumToString(si.Primary));
                else
                    item1.SubItems.Add("");
                if (si.Offhand > 0)
                    item1.SubItems.Add(eq.itemNumToString(si.Offhand));
                else
                    item1.SubItems.Add("");
                item1.SubItems.Add(eq.raceNumtoString(si.Race));
                if (si.OwnerID > 0)
                {
                    if (eq.mobs.ContainsKey(si.OwnerID))
                    {
                        SPAWNINFO owner = (SPAWNINFO)eq.mobs[si.OwnerID];
                        item1.SubItems.Add(EQData.FixMobName(owner.Name));
                    }
                    else
                    {
                        item1.SubItems.Add(si.OwnerID.ToString());
                    }
                }
                else
                {
                    item1.SubItems.Add("");
                }
                item1.SubItems.Add(si.Lastname);
                item1.SubItems.Add(eq.typeToString(si.Type));
                item1.SubItems.Add(eq.hideNumToString(si.Hide));
                item1.SubItems.Add(si.SpeedRun.ToString());
                item1.SubItems.Add(si.SpawnID.ToString());
                item1.SubItems.Add(DateTime.Now.ToLongTimeString());
                item1.SubItems.Add(si.X.ToString("#.000"));
                item1.SubItems.Add(si.Y.ToString("#.000"));
                item1.SubItems.Add(si.Z.ToString("#.000"));

                float sd = (float)Math.Sqrt((si.X - eq.playerinfo.X) * (si.X - eq.playerinfo.X) +
                    (si.Y - eq.playerinfo.Y) * (si.Y - eq.playerinfo.Y) +
                    (si.Z - eq.playerinfo.Z) * (si.Z - eq.playerinfo.Z));

                item1.SubItems.Add(sd.ToString("#.000"));
                item1.SubItems.Add(EQData.FixMobName(si.Name));

                if (si.Type == 2 || si.Type == 3 || si.isLDONObject)
                    item1.ForeColor = Color.Gray;
                else if (si.isEventController)
                    item1.ForeColor = Color.DarkOrchid;
                else
                {
                    item1.ForeColor = eq.conColors[si.Level].Color;
                    if (item1.ForeColor == Color.Maroon)
                        item1.ForeColor = Color.Red;
                    // Change the colors to be more visible on white if the background is white
                    if (SpawnList.listView.BackColor == Color.White)
                    {
                        if (item1.ForeColor == Color.White)
                            item1.ForeColor = Color.Black;
                        else if (item1.ForeColor == Color.Yellow)
                            item1.ForeColor = Color.Goldenrod;
                    }
                }

                if (alert)
                    item1.Font = new Font(Settings.Instance.ListFontName, Settings.Instance.ListFontSize, FontStyle.Bold);

                //si.lvi = item1;
                si.gone = 0;

                si.refresh = rnd.Next(0, 10);
                si.listitem = item1;
                try { eq.mobs.Add(si.SpawnID, si); }
                catch (Exception ex) { LogLib.WriteLine("Error adding " + si.Name + " to mobs hashtable: ", ex); }

                // Add it to the spawn list if it's not supposed to be hidden
                if (!si.hidden) eq.newSpawns.Add(item1);
            }
        }

        private void CheckMapMinMax(SPAWNINFO si)
        {
            if (Settings.Instance.AutoExpand)
                eq.zoneMap.ExpandTo(si.X, si.Y);
        }

        private bool CheckMyCorpse(string mobname)
        {
            if ((mobname.Length < (eq.playerinfo.Name.Length + 14)) && (mobname.IndexOf(eq.playerinfo.Name) == 0))
                return true;
            else
                return false;
        }

        private static string FixMobNameMatch(string name)
        {
            return Regex.Replace(name, "^*[^a-zA-Z #]", "");
        }
    }
}
