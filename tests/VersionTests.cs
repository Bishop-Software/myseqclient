using System.Diagnostics;
using myseq;
using NUnit.Framework;

namespace MySEQ.Tests
{
    public class VersionTests
    {
        [Test]
        public void FilePropertiesShowTheThreePartVersion()
        {
            var assembly = typeof(frmMain).Assembly;
            var file = FileVersionInfo.GetVersionInfo(assembly.Location);
            string version = assembly.GetName().Version.ToString(3);

            Assert.That(file.FileVersion, Is.EqualTo(version));
            Assert.That(file.ProductVersion, Is.EqualTo(version));
        }
    }
}
