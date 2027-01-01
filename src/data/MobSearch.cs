using System.Drawing;
using System.Text.RegularExpressions;

namespace myseq
{
    /// <summary>One search in the list of mob searches. Its properties are saved with the settings, so do not rename them.</summary>
    public sealed class MobSearch : SpawnConditions
    {
        public bool On { get; set; } = true;

        /// <summary>True to hide the mobs it finds, false to mark them with a ring.</summary>
        public bool Hide { get; set; }

        /// <summary>The color of the ring.</summary>
        public Color Color { get; set; }

        public MobSearch Copy() => (MobSearch)MemberwiseClone();

        /// <summary>A search that marks what the filter shows.</summary>
        public static MobSearch FromFilter(SpawnFilter filter) => new MobSearch
        {
            Name = filter.Name, Race = filter.Race, Class = filter.Class, Kind = filter.Kind,
            LowestLevel = filter.LowestLevel, HighestLevel = filter.HighestLevel
        };

        /// <summary>The search for a text in the box on the toolbar: a name, or "L:50" or "L:50-55" for levels.</summary>
        public static MobSearch FromText(string text)
        {
            text = text.Trim();
            Match levels = Regex.Match(text, @"^L:0*([1-9]\d{0,2})(?:-0*([1-9]\d{0,2}))?$", RegexOptions.IgnoreCase);
            if (!levels.Success)
                return new MobSearch { Name = text };

            int first = int.Parse(levels.Groups[1].Value);
            int last = levels.Groups[2].Success ? int.Parse(levels.Groups[2].Value) : first;
            return new MobSearch { LowestLevel = System.Math.Min(first, last), HighestLevel = System.Math.Max(first, last) };
        }
    }
}
