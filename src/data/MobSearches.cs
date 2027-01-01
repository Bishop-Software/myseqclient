using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Structures;

namespace myseq
{
    /// <summary>The list of mob searches. They mark the mobs they find, or hide them. When several find a mob, the last one wins.</summary>
    public sealed class MobSearches
    {
        // Not the colors of the rings for hunt, caution, danger and rare mobs
        private static readonly Color[] Colors =
            { Color.DeepSkyBlue, Color.Orange, Color.Violet, Color.Turquoise, Color.HotPink, Color.SandyBrown, Color.White };

        private readonly EQData eq;
        private readonly Settings settings;

        public MobSearches(EQData eq, Settings settings)
        {
            this.eq = eq;
            this.settings = settings;
        }

        /// <summary>The searches changed, and were applied to all mobs.</summary>
        public event Action Changed;

        /// <summary>In the order of the list. Call Refresh after changing one of them.</summary>
        public IReadOnlyList<MobSearch> All => settings.MobSearches;

        public void Add(MobSearch search)
        {
            if (search.Color.IsEmpty)
                search.Color = NextColor();
            Set(All.Append(search));
        }

        /// <summary>Adds a search for the text. If it is in the list already, that one is turned on.</summary>
        public void AddText(string text)
        {
            MobSearch search = MobSearch.FromText(text);
            if (search.IsEmpty())
                return;

            MobSearch same = All.FirstOrDefault(search.IsSameAs);
            if (same == null)
            {
                Add(search);
                return;
            }
            same.On = true;
            Refresh();
        }

        /// <summary>Adds a search that marks what the filter shows. If it is in the list already, that one is turned on and marks.</summary>
        public void AddFilter(SpawnFilter filter)
        {
            if (!filter.IsOn)
                return;

            MobSearch search = MobSearch.FromFilter(filter), same = All.FirstOrDefault(search.IsSameAs);
            if (same == null)
            {
                Add(search);
                return;
            }
            same.On = true;
            same.Hide = false;
            Refresh();
        }

        public void Remove(IEnumerable<MobSearch> searches) => Set(All.Except(searches));

        public void Replace(MobSearch search, MobSearch by) => Set(All.Select(s => s == search ? by : s));

        /// <summary>Moves a search to a place in the list. Places outside of it are the first or last one.</summary>
        public void Move(MobSearch search, int index)
        {
            List<MobSearch> list = All.Where(s => s != search).ToList();
            list.Insert(Math.Clamp(index, 0, list.Count), search);
            Set(list);
        }

        private void Set(IEnumerable<MobSearch> searches)
        {
            settings.MobSearches = searches.ToList();
            Refresh();
        }

        /// <summary>A ring color that no search uses yet, if there is one.</summary>
        public Color NextColor()
        {
            var used = All.Select(s => s.Color.ToArgb()).ToHashSet();
            Color free = Colors.FirstOrDefault(c => !used.Contains(c.ToArgb()));
            return free.IsEmpty ? Colors[All.Count % Colors.Length] : free;
        }

        /// <summary>Applies the searches to all mobs again.</summary>
        public void Refresh()
        {
            foreach (SPAWNINFO sp in eq.GetMobsReadonly().Values)
                Apply(sp);
            Changed?.Invoke();
        }

        /// <summary>Marks or hides one spawn. Call it for each new spawn, and when something a search can look for changes.</summary>
        public void Apply(SPAWNINFO sp)
        {
            sp.isLookup = sp.hiddenBySearch = false;
            sp.lookupNumber = "";
            sp.foundBy = null;
            for (int i = 0; i < All.Count; i++)
            {
                MobSearch search = All[i];
                if (!search.On || search.IsEmpty() || !search.Matches(sp, eq))
                    continue;

                (sp.foundBy ??= new List<MobSearch>()).Add(search);
                sp.isLookup = true;
                sp.lookupNumber = (i + 1).ToString();
                sp.lookupColor = search.Color;
                sp.hiddenBySearch = search.Hide;
            }
        }

        /// <summary>How many mobs each search finds, also when a later search wins. Searches that find none are not in it.</summary>
        public Dictionary<MobSearch, int> Found()
        {
            var found = new Dictionary<MobSearch, int>();
            foreach (SPAWNINFO sp in eq.GetMobsReadonly().Values)
                if (sp.foundBy != null)
                    foreach (MobSearch search in sp.foundBy)
                        found[search] = found.GetValueOrDefault(search) + 1;
            return found;
        }
    }
}
