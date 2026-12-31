using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using Structures;

namespace myseq
{
    /// <summary>Handles each spawn the server sends: keeps the known spawns and their list rows up to date.</summary>
    public class SpawnProcessor
    {
        private readonly EQData eq;
        private readonly Random rnd = new Random();

        private readonly Settings settings;

        /// <summary>The texts in the mob search boxes. Spawns that match one are marked. Empty texts are ignored.</summary>
        public Func<IEnumerable<string>> MobSearches = Enumerable.Empty<string>;

        /// <summary>True while the map is not zoomed. It then grows to show spawns outside of it.</summary>
        public Func<bool> ShowsWholeMap = () => false;

        public SpawnProcessor(EQData eq, Settings settings)
        {
            this.settings = settings;
            this.eq = eq;
        }

        public void ProcessSpawns(SPAWNINFO si, IRowList SpawnList, Filters filters, RegexHelper reh, bool update_hidden)
        {
            eq.alerts.CorpseAlerts = settings.CorpseAlerts;

            if (si.Name.Contains("a_tainted_egg"))
            {
                si.Class = 1;
            }

            try
            {
                // Converted mob collection to a hashtable so we can do
                // a fast lookup to see if a mob already exists
                if (eq.mobs.ContainsKey(si.SpawnID))
                    UpdateSpawn(si, SpawnList, update_hidden);
                else if (si.Name.Length > 0)
                    AddSpawn(si, SpawnList, filters, reh);
            }
            catch (Exception ex) { LogLib.WriteLine("Error in ProcessSpawns(): ", ex); }
        }

        private void UpdateSpawn(SPAWNINFO si, IRowList SpawnList, bool update_hidden)
        {
            bool listReAdd = false;

            SPAWNINFO mob = (SPAWNINFO)eq.mobs[si.SpawnID];
            mob.gone = 0;
            if (update_hidden)
                mob.refresh = 100;
            // keep a reference to the listview item to speed up lookups.
            IListRow li = mob.row;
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
                                if (!settings.ShowMyCorpse)
                                    si.hidden = true;
                                else
                                    si.hidden = false;
                            }
                            else
                            {
                                // Other Players Corpses
                                if (!settings.ShowPCCorpses)
                                    si.hidden = true;
                                else
                                    si.hidden = false;
                            }
                        }
                        else
                        {
                            if (!settings.ShowCorpses)
                                si.hidden = true;
                            else
                                si.hidden = false;
                        }
                    }
                    else if (mob.m_isPlayer)
                    {
                        if (!settings.ShowPlayers)
                            si.hidden = true;
                        else
                            si.hidden = false;
                    }
                    else
                    {
                        // non-corpse, non-player spawn (aka NPC)
                        if (!settings.ShowNPCs) // hides all NPCs
                            si.hidden = true;
                        else
                        {
                            si.hidden = false;
                            if (mob.isEventController && !settings.ShowInvis) // Invis Men
                                si.hidden = true;
                            else if (mob.isMount && !settings.ShowMounts) // Mounts
                                si.hidden = true;
                            else if (mob.isPet && !settings.ShowPets) // Pets
                                si.hidden = true;
                            else if (mob.isFamiliar && !settings.ShowFamiliars) // Familiars
                                si.hidden = true;
                        }
                    }
                    if (si.hidden != mob.hidden)
                    {
                        if (mob.filteredOut)
                            mob.rowHeldBack = !si.hidden;
                        else if (si.hidden)
                            mob.delFromList = true;
                        else
                            listReAdd = true;
                    }
                    mob.hidden = si.hidden;
                } // end update_hidden
                // Update mob types
                if (mob.Type != si.Type)
                {
                    mob.Type = si.Type;
                    li[8] = eq.typeToString(si.Type);
                    if (si.Type == 2 || si.Type == 3)
                    {
                        li.SetColor(Color.Gray);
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
                        li.SetColor(Color.DarkOrchid);
                        si.isEventController = true;
                    }
                    else if (si.Class == 62)
                    {
                        li.SetColor(Color.Gray);
                        si.isLDONObject = true;
                    }
                    else
                    {
                        li.SetColor(eq.conColors[si.Level].Color);
                    }
                }
                // check if the mob name has changed - eg when a mob dies.
                if ((si.Name.Length > 0) && (string.Compare(mob.Name, si.Name) != 0))
                {
                    string newname = EQData.FixMobName(si.Name);
                    string oldname = EQData.FixMobName(mob.Name);
                    // use replace so that we dont loose the alert prefixes.
                    li[0] = li[0].Replace(oldname, newname);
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
                    li[1] = si.Level.ToString();
                    // update forecolor
                    if (mob.Type == 2 || mob.Type == 3 || mob.isLDONObject)
                    {
                        li.SetColor(Color.Gray);
                    }
                    else if (mob.isEventController)
                    {
                        li.SetColor(Color.DarkOrchid);
                    }
                    else
                    {
                        li.SetColor(eq.conColors[mob.Level].Color);
                    }
                }
                if (mob.Class != si.Class)
                {
                    mob.Class = si.Class;
                    li[2] = eq.classNumToString(si.Class);
                }
                if (mob.Primary != si.Primary)
                {
                    mob.Primary = si.Primary;
                    if (si.Primary > 0)
                        li[3] = eq.itemNumToString(si.Primary);
                    else
                        li[3] = "";
                }
                if (mob.Offhand != si.Offhand)
                {
                    mob.Offhand = si.Offhand;
                    if (si.Offhand > 0)
                        li[4] = eq.itemNumToString(si.Offhand);
                    else
                        li[4] = "";
                }
                if (mob.Race != si.Race)
                {
                    mob.Race = si.Race;
                    li[5] = eq.raceNumtoString(si.Race);
                }
                if (mob.OwnerID != si.OwnerID)
                {
                    mob.OwnerID = si.OwnerID;
                    if (mob.OwnerID == 0)
                    {
                        li[6] = "";
                        mob.isPet = false;
                    }
                    else if (eq.mobs.ContainsKey(mob.OwnerID))
                    {
                        SPAWNINFO owner = (SPAWNINFO)eq.mobs[mob.OwnerID];
                        if (owner.IsPlayer())
                        {
                            mob.isPet = true;
                            li.SetColor(Color.Gray);
                        }
                        else
                        {
                            mob.isPet = false;
                        }
                        li[6] = EQData.FixMobName(owner.Name);
                    }
                    else
                    {
                        li[6] = mob.OwnerID.ToString();
                        mob.isPet = false;
                    }
                }
                if (mob.Hide != si.Hide)
                {
                    mob.Hide = si.Hide;
                    li[9] = eq.hideNumToString(si.Hide);
                }
                bool filteredOut = !eq.spawnFilter.Matches(mob);
                if (filteredOut != mob.filteredOut)
                {
                    mob.filteredOut = filteredOut;
                    if (!filteredOut)
                    {
                        listReAdd = mob.rowHeldBack;
                        mob.rowHeldBack = false;
                    }
                    else if (listReAdd)
                    {
                        listReAdd = false;
                        mob.rowHeldBack = true;
                    }
                    else if (li.InList && !mob.delFromList)
                        mob.rowHeldBack = mob.delFromList = true;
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
                    if (ShowsWholeMap())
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
            string speed = si.SpeedRun.ToString("g7");
            if ((eq.selectedID == (int)mob.SpawnID || mob.refresh == 1) && li[10] != speed)
                li[10] = speed;

            if ((mob.X != si.X) || (mob.Y != si.Y) || (mob.Z != si.Z))
            {
                // this should be the selected id
                // ensure that map is big enough to show all spawns.
                if (ShowsWholeMap())
                    CheckMapMinMax(si);
                mob.X = si.X;
                li[14] = si.Y.ToString("g7");

                mob.Y = si.Y;
                li[13] = si.X.ToString("g7");

                mob.Z = si.Z;
                li[15] = si.Z.ToString("g7");
                float sd = (float)Math.Sqrt(((si.X - eq.playerinfo.X) * ((si.X - eq.playerinfo.X))) +
                    ((si.Y - eq.playerinfo.Y) * (si.Y - eq.playerinfo.Y)) +
                    ((si.Z - eq.playerinfo.Z) * (si.Z - eq.playerinfo.Z)));

                if (settings.FollowOption == FollowOption.Target)
                    eq.OnFollowedSpawnMoved();
                li[16] = sd.ToString("#.000");
            }
            if (listReAdd) eq.newSpawns.Add(li);
        }

        private void AddSpawn(SPAWNINFO si, IRowList SpawnList, Filters filters, RegexHelper reh)
        {
            // LogLib.WriteLine(String.Format("Spawninfo Name: {0} Type: {1} Class {2} Race {3}",si.Name,si.Type,si.Class,si.Race), LogLevel.Info);
            bool alert = false;
            // ensure that map is big enough to show all spawns.
            if (ShowsWholeMap())
                CheckMapMinMax(si);
            // Set mob type info
            if (si.Type == 0)
            {
                // Players
                si.m_isPlayer = true;
                if (!settings.ShowPlayers) si.hidden = true;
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
                        if (!settings.ShowPCCorpses) si.hidden = true;
                        if (si.Name.Length > 0 && CheckMyCorpse(si.Name))
                        {
                            si.m_isMyCorpse = true;
                            if (!settings.ShowMyCorpse)
                                si.hidden = true;
                            else
                                si.hidden = false;
                        }
                    }
                    else
                    {
                        if (!settings.ShowCorpses) si.hidden = true;
                    }
                }
                else
                {
                    // non-corpse, non-player spawn (aka NPC)
                    if (!settings.ShowNPCs) si.hidden = true;
                    if (si.OwnerID > 0)
                    {
                        SPAWNINFO owner;
                        if (eq.mobs.ContainsKey(si.OwnerID))
                        {
                            owner = (SPAWNINFO)eq.mobs[si.OwnerID];
                            if (owner.IsPlayer())
                            {
                                si.isPet = true;
                                if (!settings.ShowPets) si.hidden = true;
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
                        if (!settings.ShowInvis)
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
                        if (!settings.ShowMounts) si.hidden = true;
                    }
                    else if (reh.IsFamiliar(si.Name))
                    {
                        // reset these, if match a familiar
                        si.isPet = false;
                        si.hidden = false;
                        si.isFamiliar = true;
                        if (!settings.ShowFamiliars) si.hidden = true;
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
                string loc = NumberText.Fixed(si.Y, 3) + "," + NumberText.Fixed(si.X, 3) + "," + NumberText.Fixed(si.Z, 3);

                // Don't do alert matches for controllers, Ldon objects, pets, mercs, mounts, or familiars
                if (!si.isLDONObject && !si.isEventController && !si.isFamiliar && !si.isMount && !si.isMerc && si.OwnerID == 0)
                {
                    alert = eq.alerts.CheckSpawn(si, filters, matchmobname, fullmobname, primaryName, offhandName, ref mobnameWithInfo);

                    si.isLookup = false;
                    foreach (string search in MobSearches())
                    {
                        if (search.Length > 0 &&
                            (Alerts.isSubstring(matchmobname, search) || Alerts.isSubstring(fullmobname, search)))
                            si.isLookup = true;
                    }
                }

                var columns = new List<string> { mobnameWithInfo };
                columns.Add(si.Level.ToString());
                columns.Add(eq.classNumToString(si.Class));
                if (si.Primary > 0)
                    columns.Add(eq.itemNumToString(si.Primary));
                else
                    columns.Add("");
                if (si.Offhand > 0)
                    columns.Add(eq.itemNumToString(si.Offhand));
                else
                    columns.Add("");
                columns.Add(eq.raceNumtoString(si.Race));
                if (si.OwnerID > 0)
                {
                    if (eq.mobs.ContainsKey(si.OwnerID))
                    {
                        SPAWNINFO owner = (SPAWNINFO)eq.mobs[si.OwnerID];
                        columns.Add(EQData.FixMobName(owner.Name));
                    }
                    else
                    {
                        columns.Add(si.OwnerID.ToString());
                    }
                }
                else
                {
                    columns.Add("");
                }
                columns.Add(si.Lastname);
                columns.Add(eq.typeToString(si.Type));
                columns.Add(eq.hideNumToString(si.Hide));
                columns.Add(si.SpeedRun.ToString("g7"));
                columns.Add(si.SpawnID.ToString());
                columns.Add(DateTime.Now.ToLongTimeString());
                columns.Add(si.X.ToString("#.000"));
                columns.Add(si.Y.ToString("#.000"));
                columns.Add(si.Z.ToString("#.000"));

                float sd = (float)Math.Sqrt((si.X - eq.playerinfo.X) * (si.X - eq.playerinfo.X) +
                    (si.Y - eq.playerinfo.Y) * (si.Y - eq.playerinfo.Y) +
                    (si.Z - eq.playerinfo.Z) * (si.Z - eq.playerinfo.Z));

                columns.Add(sd.ToString("#.000"));
                columns.Add(EQData.FixMobName(si.Name));

                Color rowColor;
                if (si.Type == 2 || si.Type == 3 || si.isLDONObject)
                    rowColor = Color.Gray;
                else if (si.isEventController)
                    rowColor = Color.DarkOrchid;
                else
                {
                    rowColor = eq.conColors[si.Level].Color;
                }

                IListRow item1 = SpawnList.CreateRow(columns, rowColor, alert);

                //si.lvi = item1;
                si.gone = 0;

                si.refresh = rnd.Next(0, 10);
                si.row = item1;
                try { eq.mobs.Add(si.SpawnID, si); }
                catch (Exception ex) { LogLib.WriteLine("Error adding " + si.Name + " to mobs hashtable: ", ex); }

                // Add it to the spawn list if it's not supposed to be hidden
                si.filteredOut = !eq.spawnFilter.Matches(si);
                si.rowHeldBack = si.filteredOut && !si.hidden;
                if (!si.hidden && !si.filteredOut) eq.newSpawns.Add(item1);
            }
        }

        private void CheckMapMinMax(SPAWNINFO si)
        {
            if (settings.AutoExpand)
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
