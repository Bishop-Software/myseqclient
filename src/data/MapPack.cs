using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Structures;

namespace myseq
{
    public readonly record struct MapPackProgress(string Step, int? Percent);

    public sealed class MapPackResult
    {
        /// <summary>The files that were added or replaced.</summary>
        public int Installed { get; internal set; }

        /// <summary>The files that were replaced, with the labels that the user had added put back in.</summary>
        public List<string> LabelsKept { get; } = new List<string>();

        /// <summary>The files that are not from this map pack, or that the user changed in another way than adding labels. They are as they were.</summary>
        public List<string> Kept { get; } = new List<string>();

        /// <summary>The files that could not be replaced, for example because another program uses them.</summary>
        public List<string> Failed { get; } = new List<string>();
    }

    /// <summary>
    /// Downloads Good's Maps from GitHub into a maps folder, and updates them later. It sends nothing about the user.
    /// A file in the maps folder lists the installed files with their hashes, so that maps the user changed are kept.
    /// The hashes are those of the files in the map pack, without the labels that the user added to the end.
    /// They leave out carriage returns, because the same map has other line ends depending on where it was downloaded.
    /// </summary>
    public sealed class MapPack
    {
        public const string Page = "https://github.com/RedGuides/goodurden-maps", KeyPage = Page + "#key", DonationPage = "https://www.paypal.me/goodurden";

        /// <summary>The list of installed files. It is in the maps folder, because that folder can be changed.</summary>
        public const string RecordFile = "goods-maps.json";

        /// <summary>New files go here first. It is in the maps folder, so that moving them to their place can't run out of space.</summary>
        public const string NewFilesFolder = "goods-maps-download";

        private const long MostDownloaded = 300_000_000, MostUnpacked = 1_000_000_000;

        private readonly Uri latest;
        private readonly Func<string, Uri> zip;

        public MapPack() : this(new Uri("https://api.github.com/repos/RedGuides/goodurden-maps/commits?path=Good%27s%20Maps&per_page=1"),
            version => new Uri(Page + "/archive/" + version + ".zip"))
        {
        }

        /// <param name="latest">Where to ask for the latest version. Tests use a server of their own.</param>
        /// <param name="zip">Where to get the files of a version.</param>
        public MapPack(Uri latest, Func<string, Uri> zip)
        {
            this.latest = latest;
            this.zip = zip;
        }

        /// <summary>How long the server may send nothing before the download fails.</summary>
        public TimeSpan Patience { get; set; } = TimeSpan.FromSeconds(30);

        private sealed class Record
        {
            public string Version { get; set; }
            public Dictionary<string, string> Files { get; set; } = new Dictionary<string, string>();

            /// <summary>What the files become. Only there if installing them was interrupted.</summary>
            public Dictionary<string, string> Pending { get; set; } = new Dictionary<string, string>();
        }

        /// <summary>False if the folder has no maps but the one that comes with MySEQ.</summary>
        public static bool HasZoneMaps(string folder) => Directory.Exists(folder) && Directory.EnumerateFiles(folder).Any(file =>
            file.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) &&
            !Path.GetFileName(file).Equals("default.txt", StringComparison.OrdinalIgnoreCase));

        /// <summary>The version that was downloaded into the folder, or null.</summary>
        public static string InstalledVersion(string folder) => ReadRecord(folder).Version;

        /// <summary>The latest version if the folder has an older one, or null. Also null when there is no usable answer.</summary>
        public async Task<string> FindNewer(string folder)
        {
            try
            {
                string installed = InstalledVersion(folder);
                if (installed == null)
                    return null;

                using (HttpClient client = Client())
                {
                    string version = await FindLatest(client, CancellationToken.None).ConfigureAwait(false);
                    return version == installed ? null : version;
                }
            }
            catch (Exception e)
            {
                // Being offline is not an error
                LogLib.WriteLine("Could not look for new maps: " + e.Message, LogLevel.Info);
                return null;
            }
        }

        /// <summary>Gets the latest maps. If this fails or is cancelled, the maps in the folder are as they were.</summary>
        public async Task<MapPackResult> Install(string folder, IProgress<MapPackProgress> progress, CancellationToken cancel)
        {
            string temp = Path.Combine(folder, NewFilesFolder), archive = Path.Combine(temp, "maps.zip"), unpacked = Path.Combine(temp, "maps");
            progress?.Report(new MapPackProgress("Looking for the latest maps...", null));
            Directory.CreateDirectory(folder);
            DeleteFolder(temp);
            try
            {
                Directory.CreateDirectory(unpacked); // before the download, as this fails if the folder is read-only
                string version;
                using (HttpClient client = Client())
                {
                    version = await FindLatest(client, cancel).ConfigureAwait(false);
                    await Download(client, zip(version), archive, progress, cancel).ConfigureAwait(false);
                }
                return await Task.Run(() =>
                {
                    Dictionary<string, string> files = Unpack(archive, unpacked, progress, cancel);
                    cancel.ThrowIfCancellationRequested();
                    progress?.Report(new MapPackProgress("Installing the maps...", null));
                    return Replace(folder, unpacked, version, files);
                }, CancellationToken.None).ConfigureAwait(false);
            }
            finally { DeleteFolder(temp); }
        }

        private HttpClient Client()
        {
            var client = new HttpClient { Timeout = Patience };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("MySEQ-Client"); // GitHub refuses requests without a name
            return client;
        }

        private async Task<string> FindLatest(HttpClient client, CancellationToken cancel)
        {
            string answer;
            try { answer = await client.GetStringAsync(latest, cancel).ConfigureAwait(false); }
            catch (OperationCanceledException) when (!cancel.IsCancellationRequested) { throw new IOException("The server did not answer."); }

            using (JsonDocument json = JsonDocument.Parse(answer))
            {
                string version = json.RootElement.ValueKind == JsonValueKind.Array && json.RootElement.GetArrayLength() > 0
                    && json.RootElement[0].TryGetProperty("sha", out JsonElement sha) ? sha.ToString() : "";
                // It becomes part of an address
                return Regex.IsMatch(version, "^[0-9a-f]{40}\\z") ? version : throw new InvalidDataException("The server did not say which maps are the latest.");
            }
        }

        private async Task Download(HttpClient client, Uri address, string file, IProgress<MapPackProgress> progress, CancellationToken cancel)
        {
            using (var wait = CancellationTokenSource.CreateLinkedTokenSource(cancel))
            {
                try
                {
                    using (HttpResponseMessage response = await client.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, wait.Token).ConfigureAwait(false))
                    {
                        response.EnsureSuccessStatusCode();
                        long? size = response.Content.Headers.ContentLength;
                        long done = 0;
                        var buffer = new byte[81920];
                        var sinceReport = Stopwatch.StartNew();
                        using (Stream from = await response.Content.ReadAsStreamAsync(wait.Token).ConfigureAwait(false))
                        using (FileStream to = File.Create(file))
                        {
                            while (true)
                            {
                                wait.CancelAfter(Patience);
                                int read = await from.ReadAsync(buffer, wait.Token).ConfigureAwait(false);
                                if (read == 0)
                                    break;
                                if ((done += read) > MostDownloaded)
                                    throw new InvalidDataException("The download is much larger than expected.");
                                await to.WriteAsync(buffer.AsMemory(0, read), cancel).ConfigureAwait(false);

                                if (sinceReport.ElapsedMilliseconds < 100)
                                    continue;
                                sinceReport.Restart();
                                progress?.Report(new MapPackProgress($"Downloading: {done / 1e6:0.0} MB", size > 0 ? (int)(done * 100 / size) : null));
                            }
                        }
                    }
                }
                catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
                {
                    throw new IOException("The server stopped answering.");
                }
            }
        }

        /// <summary>Unpacks the maps and returns their hashes. Everything else in the file is ignored.</summary>
        private static Dictionary<string, string> Unpack(string archive, string folder, IProgress<MapPackProgress> progress, CancellationToken cancel)
        {
            var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using (ZipArchive content = ZipFile.OpenRead(archive))
            {
                // The names become files, so only take those that can't lead out of the folder
                var maps = content.Entries.Select(e => (Entry: e, Name: Regex.Match(e.FullName, "^[^/\\\\]+/Good's Maps/([A-Za-z0-9_-]+\\.txt)\\z").Groups[1].Value))
                    .Where(m => m.Name.Length > 0 && !Regex.IsMatch(m.Name, "^(con|prn|aux|nul|com[0-9]|lpt[0-9])\\.", RegexOptions.IgnoreCase)).ToList();
                if (maps.Count == 0)
                    throw new InvalidDataException("The download has no maps in it.");

                long total = 0;
                var buffer = new byte[81920];
                foreach ((ZipArchiveEntry entry, string name) in maps)
                {
                    cancel.ThrowIfCancellationRequested();
                    long size = 0;
                    using (IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                    {
                        using (Stream from = entry.Open())
                        using (FileStream to = File.Create(Path.Combine(folder, name)))
                            for (int read; (read = from.Read(buffer)) > 0;)
                            {
                                size += read;
                                if ((total += read) > MostUnpacked)
                                    throw new InvalidDataException("The maps are much larger than expected.");
                                hash.AppendData(WithoutReturns(buffer.AsSpan(0, read)));
                                to.Write(buffer, 0, read);
                            }
                        if (size != entry.Length)
                            throw new InvalidDataException("The download is damaged.");
                        files[name] = Convert.ToHexString(hash.GetHashAndReset());
                    }
                    if (files.Count % 50 == 0)
                        progress?.Report(new MapPackProgress($"Unpacking: {files.Count} of {maps.Count} files", files.Count * 100 / maps.Count));
                }
            }
            return files;
        }

        private static MapPackResult Replace(string folder, string unpacked, string version, Dictionary<string, string> files)
        {
            var result = new MapPackResult();
            Record record = ReadRecord(folder);
            var install = new List<string>();
            foreach ((string name, string hash) in files)
            {
                string file = Path.Combine(folder, name), installed = record.Files.GetValueOrDefault(name), pending = record.Pending.GetValueOrDefault(name);
                if (!File.Exists(file))
                {
                    install.Add(name);
                    continue;
                }

                string original = FindOriginal(WithoutReturns(File.ReadAllBytes(file)), new[] { hash, installed, pending }, out List<string> added);
                if (original == null)
                    result.Kept.Add(name);
                else if (original == hash)
                    record.Files[name] = hash;
                else
                {
                    // Before the file is moved to its place, so that the labels are never missing there
                    if (AddLabels(Path.Combine(unpacked, name), added))
                        result.LabelsKept.Add(name);
                    install.Add(name);
                }
            }

            // If this is interrupted, the next time still knows that the files are not the user's own
            foreach (string name in install)
                record.Pending[name] = files[name];
            WriteRecord(folder, record);

            foreach (string name in install)
            {
                try
                {
                    File.Move(Path.Combine(unpacked, name), Path.Combine(folder, name), true);
                    record.Files[name] = files[name];
                    result.Installed++;
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    LogLib.WriteLine("Could not replace the map " + name + ": " + e.Message);
                    result.LabelsKept.Remove(name);
                    result.Failed.Add(name);
                }
            }
            record.Pending.Clear();
            // Otherwise it would seem to be up to date
            record.Version = result.Failed.Count == 0 ? version : record.Version ?? "";
            WriteRecord(folder, record);
            result.LabelsKept.Sort(StringComparer.OrdinalIgnoreCase);
            result.Kept.Sort(StringComparer.OrdinalIgnoreCase);
            result.Failed.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        private static byte[] WithoutReturns(ReadOnlySpan<byte> text)
        {
            var result = new byte[text.Length];
            int length = 0;
            foreach (byte b in text)
                if (b != '\r')
                    result[length++] = b;
            return result.AsSpan(0, length).ToArray();
        }

        /// <summary>
        /// Finds which version of a map the file is, and the labels that were added to the end of it.
        /// Returns null if it is none of them, or was changed in another way.
        /// </summary>
        private static string FindOriginal(byte[] file, string[] hashes, out List<string> added)
        {
            added = new List<string>();

            // Where the added labels can start, from the end of the file to the last line that is not a label
            var starts = new List<(int Length, int Labels)> { (file.Length, 0) };
            var labels = new List<string>();
            for (int end = file.Length, start; end > 0; end = start)
            {
                start = end - 1;
                while (start > 0 && file[start - 1] != '\n')
                    start--;
                // Latin1, because it gives back the same bytes whatever the encoding is
                string line = Encoding.Latin1.GetString(file, start, end - start).TrimEnd('\n');
                if (line.Length > 0)
                {
                    if (ReadLabel(line) == null)
                        break;
                    labels.Add(line);
                }
                starts.Add((start, labels.Count));
                // MapLabels first adds a line break if the map does not end with one
                if (start > 0)
                    starts.Add((start - 1, labels.Count));
            }

            // Hash the file once, and look at the hash at each of these places
            string found = null;
            int hashed = 0, count = 0;
            using (IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                for (int i = starts.Count - 1; i >= 0; i--)
                {
                    hash.AppendData(file, hashed, starts[i].Length - hashed);
                    hashed = starts[i].Length;
                    string now = Convert.ToHexString(hash.GetCurrentHash());
                    if (hashes.Contains(now))
                        (found, count) = (now, starts[i].Labels); // the longest, so that the fewest lines count as added
                }
            }
            if (found != null)
            {
                added.AddRange(labels.Take(count));
                added.Reverse();
            }
            return found;
        }

        /// <summary>Adds labels to the end of a map, except those it already has. Returns false when there are none to add.</summary>
        private static bool AddLabels(string file, List<string> labels)
        {
            if (labels.Count == 0)
                return false;

            string map = File.ReadAllText(file, Encoding.Latin1);
            var there = map.Split('\n').Select(ReadLabel).Where(l => l != null).ToList();
            labels = labels.Where(line =>
            {
                var label = ReadLabel(line).Value;
                // The positions in the map pack sometimes change by 0.0001
                return !there.Any(l => l.Value.Text == label.Text && Math.Abs(l.Value.X - label.X) < 0.01 && Math.Abs(l.Value.Y - label.Y) < 0.01 && Math.Abs(l.Value.Z - label.Z) < 0.01);
            }).ToList();
            if (labels.Count == 0)
                return false;

            File.AppendAllText(file, (map.Length == 0 || map.EndsWith('\n') ? "" : "\n") + string.Join("\n", labels) + "\n", Encoding.Latin1);
            return true;
        }

        /// <summary>The text and position of a line like "P 1.0, 2.0, 3.0, 255, 0, 0, 2, Some_text", or null if it is something else.</summary>
        private static (string Text, double X, double Y, double Z)? ReadLabel(string line)
        {
            string[] parts = line.Trim().Split(',', 8);
            if (parts.Length != 8 || !parts[0].StartsWith("P ") || parts[7].Trim().Length == 0 ||
                !Number(parts[0].Substring(2), out double x) || !Number(parts[1], out double y) || !Number(parts[2], out double z) ||
                !parts.Skip(3).Take(4).All(p => int.TryParse(p, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)))
                return null;
            return (parts[7].Trim(), x, y, z);

            bool Number(string text, out double value) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static Record ReadRecord(string folder)
        {
            var record = new Record();
            string file = Path.Combine(folder ?? "", RecordFile);
            try
            {
                if (File.Exists(file))
                    record = JsonSerializer.Deserialize<Record>(File.ReadAllText(file)) ?? record;
            }
            catch (Exception e) { LogLib.WriteLine("Could not read " + file + ": " + e.Message); } // all maps count as the user's own

            // Windows ignores the case of file names
            record.Files = new Dictionary<string, string>(record.Files ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
            record.Pending = new Dictionary<string, string>(record.Pending ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
            return record;
        }

        private static void WriteRecord(string folder, Record record) =>
            SettingsFile.Write(Path.Combine(folder, RecordFile), JsonSerializer.SerializeToUtf8Bytes(record));

        private static void DeleteFolder(string folder)
        {
            try
            {
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                LogLib.WriteLine("Could not delete " + folder + ": " + e.Message);
            }
        }
    }
}
