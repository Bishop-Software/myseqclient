using System;
using System.Collections.Generic;
using System.Linq;
using Structures;

namespace myseq
{
    public enum SpawnKind { Any, NPC, Player, Corpse, Pet, Mercenary }

    /// <summary>
    /// Which spawns the spawn list shows. It is not saved, and a zone change clears it.
    /// Call EQData.ApplySpawnFilter after a change.
    /// </summary>
    public class SpawnFilter
    {
        private readonly EQData eq;

        public SpawnFilter(EQData eq)
        {
            this.eq = eq;
        }

        /// <summary>The name of a race, or empty for any. Several race numbers can have the same name.</summary>
        public string Race { get; set; } = "";

        /// <summary>The name of a class, or empty for any.</summary>
        public string Class { get; set; } = "";

        public int? LowestLevel { get; set; }

        public int? HighestLevel { get; set; }

        public SpawnKind Kind { get; set; }

        public bool IsOn => Race.Length > 0 || Class.Length > 0 || LowestLevel != null || HighestLevel != null || Kind != SpawnKind.Any;

        public void Clear()
        {
            Race = Class = "";
            LowestLevel = HighestLevel = null;
            Kind = SpawnKind.Any;
        }

        public bool Matches(SPAWNINFO sp) =>
            (LowestLevel == null || sp.Level >= LowestLevel) &&
            (HighestLevel == null || sp.Level <= HighestLevel) &&
            (Kind == SpawnKind.Any || KindOf(sp) == Kind) &&
            (Race.Length == 0 || eq.raceNumtoString(sp.Race) == Race) &&
            (Class.Length == 0 || eq.classNumToString(sp.Class) == Class);

        /// <summary>The races in the zone, without spawns that the View menu hides.</summary>
        public string[] Races() => Names(sp => eq.raceNumtoString(sp.Race));

        /// <summary>The classes in the zone. Only those of the chosen race, if there is one.</summary>
        public string[] Classes() => Names(sp =>
            Race.Length == 0 || eq.raceNumtoString(sp.Race) == Race ? eq.classNumToString(sp.Class) : "");

        private string[] Names(Func<SPAWNINFO, string> name) =>
            eq.GetMobsReadonly().Values.Cast<SPAWNINFO>().Where(sp => !sp.hidden).Select(name)
                .Where(n => !string.IsNullOrEmpty(n)).Distinct().OrderBy(n => n, StringComparer.CurrentCulture).ToArray();

        private static SpawnKind KindOf(SPAWNINFO sp)
        {
            if (sp.isCorpse)
                return SpawnKind.Corpse;
            if (sp.IsPlayer())
                return SpawnKind.Player;
            if (sp.isMerc)
                return SpawnKind.Mercenary;
            // As for "Show Pets", only pets of players count.
            return sp.isPet || sp.isFamiliar ? SpawnKind.Pet : SpawnKind.NPC;
        }
    }
}
