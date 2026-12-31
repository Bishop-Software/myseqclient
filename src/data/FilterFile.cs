using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace myseq
{
    public enum FilterType { None, Hunt, Caution, Danger, Rare, Email, Primary, Offhand }

    /// <summary>One alert filter in a file.</summary>
    /// <param name="Zone">The zone it is for, or "global".</param>
    public record AlertFilter(string Zone, FilterType Type, string Name);

    /// <summary>Reads a file with alert filters, and adds and removes filters without changing its other lines.</summary>
    public class FilterFile
    {
        private readonly string path, zone;
        private readonly bool isXml;

        private FilterFile(string path, string zone, bool isXml)
        {
            this.path = path;
            this.zone = zone;
            this.isXml = isXml;
        }

        public static FilterFile Xml(string folder, string zone) => new FilterFile(Path.Combine(folder, zone.ToLower() + ".xml"), zone, true);

        /// <summary>The format before version 5, custom_zone.conf or filters_zone.conf.</summary>
        public static FilterFile Conf(string folder, string zone, bool custom) =>
            new FilterFile(Path.Combine(folder, (custom ? "custom_" : "filters_") + zone.ToLower() + ".conf"), zone, false);

        /// <summary>All files that can have filters for a zone, whether or not they exist.</summary>
        public static FilterFile[] All(string folder, string zone) =>
            new[] { Conf(folder, zone, true), Conf(folder, zone, false), Xml(folder, zone) };

        /// <summary>The filters in the file. None if there is no such file.</summary>
        public List<AlertFilter> Read() =>
            File.Exists(path) ? Parse(Lines(ReadText(out _))).Where(f => f != null).ToList() : new List<AlertFilter>();

        /// <summary>Removes filters by type and name, in upper or lower case.</summary>
        public void Remove(ICollection<AlertFilter> filters)
        {
            if (!File.Exists(path))
                return;

            string[] lines = Lines(ReadText(out Encoding encoding));
            string[] kept = lines.Zip(Parse(lines), (line, filter) => (line, filter))
                .Where(l => l.filter == null || !filters.Any(f => f.Type == l.filter.Type && f.Name.Equals(l.filter.Name, StringComparison.CurrentCultureIgnoreCase)))
                .Select(l => l.line).ToArray();
            if (kept.Length == lines.Length)
                return;

            Write(kept, encoding);
        }

        /// <summary>Adds a filter at the end of its section. The file must exist, in the format of version 5.</summary>
        public void Add(FilterType type, string name)
        {
            List<string> lines = Lines(ReadText(out Encoding encoding)).ToList();
            string lineEnd = lines.Any(l => l.EndsWith('\n')) && !lines.Any(l => l.EndsWith("\r\n")) ? "\n" : "\r\n";
            var added = new List<string> { "        <oldfilter><regex>Name:" + name + "</regex></oldfilter>" + lineEnd };

            string start = XmlSections.First(s => s.Type == type).Start;
            int section = lines.FindIndex(l => Starts(l.Trim(), start));
            int at;
            if (section == -1)
            {
                added.Insert(0, "    <section name=\"" + (type == FilterType.Rare ? "Alert" : type.ToString()) + "\">" + lineEnd);
                added.Add("    </section>" + lineEnd);
                at = lines.FindLastIndex(l => Starts(l.Trim(), "</seqfilters>"));
            }
            else
                // Some files do not close every section
                at = lines.FindIndex(section + 1, l => new[] { "</section>", "<section", "</seqfilters>" }.Any(end => Starts(l.Trim(), end)));

            if (at == -1)
                at = lines.Count;
            if (at > 0 && !lines[at - 1].EndsWith('\n') && !lines[at - 1].EndsWith('\r'))
                lines[at - 1] += lineEnd;
            lines.InsertRange(at, added);
            Write(lines, encoding);
        }

        private void Write(IEnumerable<string> lines, Encoding encoding)
        {
            // The old file stays complete if writing fails
            string copy = path + ".new";
            File.WriteAllText(copy, string.Concat(lines), encoding);
            File.Move(copy, path, true);
        }

        /// <summary>Names with odd characters are not used.</summary>
        public static bool CanUse(string name) => name.IndexOfAny(new[] { '[', ':', '^', '*' }) == -1;

        private string ReadText(out Encoding encoding)
        {
            using (var reader = new StreamReader(path, new UTF8Encoding(false), true))
            {
                string text = reader.ReadToEnd();
                encoding = reader.CurrentEncoding;
                if (!text.Contains('\uFFFD'))
                    return text;
            }
            // Not UTF-8. This keeps every byte as it is.
            encoding = Encoding.Latin1;
            return File.ReadAllText(path, encoding);
        }

        /// <summary>The lines with their line ends, so that they can be written back unchanged.</summary>
        private static string[] Lines(string text) =>
            Regex.Matches(text, @"[^\r\n]*(\r\n|\r|\n)|[^\r\n]+$").Select(m => m.Value).ToArray();

        /// <summary>The filter on each line, or null for lines without one.</summary>
        private IEnumerable<AlertFilter> Parse(string[] lines)
        {
            var type = FilterType.None;
            foreach (string line in lines)
            {
                string name = isXml ? ParseXml(line.Trim(), ref type) : ParseConf(line.TrimEnd('\r', '\n'), ref type);
                yield return name == null || !CanUse(name) ? null : new AlertFilter(zone, type, name);
            }
        }

        private static readonly (string Start, FilterType Type)[] XmlSections =
        {
            ("<section name=\"hunt\">", FilterType.Hunt), ("<section name=\"caution\">", FilterType.Caution),
            ("<section name=\"danger\">", FilterType.Danger), ("<section name=\"alert\">", FilterType.Rare),
            ("<section name=\"locate\">", FilterType.Rare), ("<section name=\"email\">", FilterType.Email),
            ("<section name=\"primary\">", FilterType.Primary), ("<section name=\"offhand\">", FilterType.Offhand),
        };

        // This format had no separate danger filters
        private static readonly (string Start, FilterType Type)[] ConfSections =
        {
            ("[hunt]", FilterType.Hunt), ("[caution]", FilterType.Caution), ("[danger]", FilterType.Caution),
            ("[rare]", FilterType.Rare), ("[locate]", FilterType.Rare), ("[alert]", FilterType.Rare),
        };

        private static string ParseXml(string line, ref FilterType type)
        {
            if (line.Length == 0 || line.StartsWith("<!") || StartsSection(line, XmlSections, ref type) || type == FilterType.None)
                return null;
            if (Starts(line, "</section>"))
            {
                type = FilterType.None;
                return null;
            }

            foreach (string tag in new[] { "<oldfilter>", "<regex>" })
                if (Starts(line, tag))
                    line = line.Substring(tag.Length);
            foreach (string tag in new[] { "</oldfilter>", "</regex>" })
                if (line.EndsWith(tag, StringComparison.OrdinalIgnoreCase))
                    line = line.Substring(0, line.Length - tag.Length);
            return WithoutLabel(line);
        }

        private static string ParseConf(string line, ref FilterType type)
        {
            if (line.Trim().Length == 0 || line.StartsWith("#") || StartsSection(line, ConfSections, ref type) || type == FilterType.None)
                return null;
            if (line.StartsWith("["))
            {
                type = FilterType.None;
                return null;
            }
            return WithoutLabel(line);
        }

        private static bool StartsSection(string line, (string Start, FilterType Type)[] sections, ref FilterType type)
        {
            foreach (var section in sections)
                if (Starts(line, section.Start))
                {
                    type = section.Type;
                    return true;
                }
            return false;
        }

        private static string WithoutLabel(string line) => Starts(line, "name:") ? line.Substring(5) : line;

        private static bool Starts(string line, string start) => line.StartsWith(start, StringComparison.OrdinalIgnoreCase);
    }
}
