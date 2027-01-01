using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Structures;

namespace myseq
{
    public enum SpawnKind { Any, NPC, Player, Corpse, Pet, Mercenary }

    /// <summary>What a spawn must be like to match the spawn list filter or a mob search. Everything that is set must match.</summary>
    public class SpawnConditions
    {
        private string name = "";
        private Regex pattern; // null when the name is not a valid pattern

        /// <summary>Part of a name or a pattern, or empty for any.</summary>
        public string Name
        {
            get => name;
            set
            {
                name = value ?? "";
                try { pattern = new Regex(name.Replace(' ', '_'), RegexOptions.IgnoreCase); }
                catch (ArgumentException) { pattern = null; }
            }
        }

        /// <summary>The name of a race, or empty for any. Several race numbers can have the same name.</summary>
        public string Race { get; set; } = "";

        /// <summary>The name of a class, or empty for any.</summary>
        public string Class { get; set; } = "";

        public int? LowestLevel { get; set; }

        public int? HighestLevel { get; set; }

        public SpawnKind Kind { get; set; }

        // A method, because properties are saved with the settings
        public bool IsEmpty() => Name.Length == 0 && string.IsNullOrEmpty(Race) && string.IsNullOrEmpty(Class)
            && LowestLevel == null && HighestLevel == null && Kind == SpawnKind.Any;

        /// <summary>True if both look for the same.</summary>
        public bool IsSameAs(SpawnConditions other) =>
            Name.Equals(other.Name, StringComparison.OrdinalIgnoreCase) && (Race ?? "") == (other.Race ?? "") && (Class ?? "") == (other.Class ?? "") &&
            LowestLevel == other.LowestLevel && HighestLevel == other.HighestLevel && Kind == other.Kind;

        public bool Matches(SPAWNINFO sp, EQData eq) =>
            (LowestLevel == null || sp.Level >= LowestLevel) &&
            (HighestLevel == null || sp.Level <= HighestLevel) &&
            (Kind == SpawnKind.Any || KindOf(sp) == Kind) &&
            (string.IsNullOrEmpty(Race) || eq.raceNumtoString(sp.Race) == Race) &&
            (string.IsNullOrEmpty(Class) || eq.classNumToString(sp.Class) == Class) &&
            (Name.Length == 0 || NameMatches(sp.Name.Replace(' ', '_')));

        private bool NameMatches(string spawn) =>
            pattern?.IsMatch(spawn) ?? spawn.Contains(Name.Replace(' ', '_'), StringComparison.OrdinalIgnoreCase);

        /// <summary>For example "Cleric, level 50-55".</summary>
        public override string ToString()
        {
            var parts = new List<string>();
            foreach (string text in new[] { Name, Race, Class, Kind == SpawnKind.Any ? "" : Kind.ToString() })
                if (!string.IsNullOrEmpty(text))
                    parts.Add(text);

            if (LowestLevel != null && LowestLevel == HighestLevel)
                parts.Add("level " + LowestLevel);
            else if (LowestLevel != null && HighestLevel != null)
                parts.Add("level " + LowestLevel + "-" + HighestLevel);
            else if (LowestLevel != null)
                parts.Add("level " + LowestLevel + " and up");
            else if (HighestLevel != null)
                parts.Add("up to level " + HighestLevel);
            return string.Join(", ", parts);
        }

        protected static SpawnKind KindOf(SPAWNINFO sp)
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
