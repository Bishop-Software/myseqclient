using System;
using System.IO;

namespace MySEQ.Tests
{
    /// <summary>A folder that is deleted when the test ends.</summary>
    internal sealed class TempFolder : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "myseq-tests-" + Guid.NewGuid().ToString("N"));

        public TempFolder() => Directory.CreateDirectory(Path);

        public string File(string name) => System.IO.Path.Combine(Path, name);

        public string Write(string name, params string[] lines)
        {
            string file = File(name);
            System.IO.File.WriteAllLines(file, lines);
            return file;
        }

        public void Dispose() => Directory.Delete(Path, true);
    }
}
