using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace MySEQ.Tests
{
    /// <summary>
    /// Keeps the windows out of the game data, alerts, map loading, server connection and settings,
    /// so they can be tested without a window and used with another GUI library.
    /// </summary>
    [TestFixture]
    public class SeparationTests
    {
        // Files in src/common that the game data needs. The others there are for the windows.
        private static readonly string[] CommonFiles =
            { "DataFolders.cs", "LogLib.cs", "NumberText.cs", "Settings.cs", "SettingsFile.cs" };

        private static readonly string[] WindowsNames =
        {
            "System.Windows", "System.Media", "System.Speech", "System.Drawing.Drawing2D", "WeifenLuo",
            "Pen", "Pens", "Brush", "Brushes", "SolidBrush", "Font", "Graphics", "Bitmap", "MessageBox"
        };

        private static string Source([CallerFilePath] string thisFile = "") =>
            Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(thisFile)), "src");

        private static string Code(string file) =>
            Regex.Replace(File.ReadAllText(file), @"//.*|/\*[\s\S]*?\*/|""(\\.|[^""\\\r\n])*""", "");

        /// <summary>The names of the classes and other types in a file, without those inside other types.</summary>
        private static IEnumerable<string> Types(string file) =>
            Regex.Matches(Code(file), @"^ {0,4}(?:\w+ +)*(?:class|interface|enum|struct) +(\w+)", RegexOptions.Multiline)
                .Select(m => m.Groups[1].Value);

        private static List<string> Uses(string code, IEnumerable<string> names) =>
            names.Where(n => Regex.IsMatch(code, @"(?<![\w.])" + Regex.Escape(n) + @"\b")).ToList();

        [Test]
        public void The_game_data_does_not_use_the_windows()
        {
            string src = Source();
            Assume.That(Directory.Exists(src), "The source is not on this computer.");
            string[] Files(string folder) => Directory.GetFiles(Path.Combine(src, folder), "*.cs");

            string[] data = Files("data").Concat(Files("network")).Concat(CommonFiles.Select(f => Path.Combine(src, "common", f))).ToArray();
            string[] windows = Files("forms").Concat(Files("panels")).Concat(Files("common")).Except(data).ToArray();
            string[] names = windows.SelectMany(Types).Concat(WindowsNames).Distinct().ToArray();
            Assert.That(names, Does.Contain("frmMain").And.Contain("MapCon").And.Contain("ListViewPanel").And.Contain("Theme"));

            var found = data.SelectMany(file => Uses(Code(file), names).Select(name => Path.GetFileName(file) + " uses " + name));
            Assert.That(found, Is.Empty);
        }

        [TestCase("using System.Windows.Forms;", true)]
        [TestCase("private Pen pen;", true)]
        [TestCase("myseq.Pencil x; int openPen;", false)]
        public void A_use_is_found(string code, bool expected) =>
            Assert.That(Uses(code, WindowsNames).Any(), Is.EqualTo(expected));
    }
}
