using System.Collections;
using Structures;

namespace myseq
{
    /// <summary>The searches in the mob search boxes. They mark the mobs they find, or hide them on the map.</summary>
    public sealed class MobSearches
    {
        public const int Boxes = 6;

        private readonly Hashtable mobs;
        private readonly string[] texts = new string[Boxes];
        private readonly bool[] hides = new bool[Boxes];

        /// <param name="mobs">The mobs in the zone, by spawn id.</param>
        public MobSearches(Hashtable mobs)
        {
            this.mobs = mobs;
        }

        /// <summary>Changes one search, and applies them all to the mobs that are already there.</summary>
        /// <param name="text">Part of a name, a pattern, or "L:" and a level. Empty for no search.</param>
        /// <param name="hide">True to hide the mobs it finds, false to mark them.</param>
        public void Set(int box, string text, bool hide)
        {
            texts[box] = text.Replace(' ', '_');
            hides[box] = hide;
            foreach (SPAWNINFO sp in mobs.Values)
                Apply(sp);
        }

        /// <summary>Marks or hides one spawn. Call it for each new spawn, and when its name or level changes.</summary>
        public void Apply(SPAWNINFO sp)
        {
            sp.isLookup = sp.hiddenBySearch = false;
            sp.lookupNumber = "";
            // When several boxes match, the last one wins.
            for (int i = Boxes - 1; i >= 0; i--)
            {
                if (string.IsNullOrEmpty(texts[i]) || !Matches(sp, texts[i]))
                    continue;

                sp.isLookup = true;
                sp.lookupNumber = (i + 1).ToString();
                sp.hiddenBySearch = hides[i];
                return;
            }
        }

        // "L:50" finds level 50 mobs, as well as names that contain that text.
        private static bool Matches(SPAWNINFO sp, string search)
        {
            if (search.Length > 2 && search.Substring(0, 2).ToUpper() == "L:"
                && int.TryParse(search.Substring(2), out int level) && level != 0 && sp.Level == level)
                return true;
            return Alerts.isSubstring(sp.Name.Replace(' ', '_'), search);
        }
    }
}
