using System;
using System.Linq;
using Structures;

namespace myseq
{
    /// <summary>
    /// Which spawns the spawn list shows. It is not saved, and a zone change clears it.
    /// Call EQData.ApplySpawnFilter after a change.
    /// </summary>
    public class SpawnFilter : SpawnConditions
    {
        private readonly EQData eq;

        public SpawnFilter(EQData eq)
        {
            this.eq = eq;
        }

        public bool IsOn => !IsEmpty();

        public void Clear()
        {
            Name = Race = Class = "";
            LowestLevel = HighestLevel = null;
            Kind = SpawnKind.Any;
        }

        public bool Matches(SPAWNINFO sp) => Matches(sp, eq);

        /// <summary>The races in the zone, without spawns that the View menu hides.</summary>
        public string[] Races() => Names(sp => eq.raceNumtoString(sp.Race));

        /// <summary>The classes in the zone. Only those of the chosen race, if there is one.</summary>
        public string[] Classes() => Names(sp =>
            Race.Length == 0 || eq.raceNumtoString(sp.Race) == Race ? eq.classNumToString(sp.Class) : "");

        private string[] Names(Func<SPAWNINFO, string> name) =>
            eq.GetMobsReadonly().Values.Cast<SPAWNINFO>().Where(sp => !sp.hidden).Select(name)
                .Where(n => !string.IsNullOrEmpty(n)).Distinct().OrderBy(n => n, StringComparer.CurrentCulture).ToArray();
    }
}
