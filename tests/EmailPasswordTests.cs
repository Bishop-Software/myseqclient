using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    [TestFixture]
    public class EmailPasswordTests
    {
        private const string Password = "p\u00e4ss word!";

        private TempFolder folder;
        private SMTPSettings original;
        private string file;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            file = folder.File("email.json");
            original = SMTPSettings.Instance;
            SMTPSettings.Instance = null; // the next use creates a new one
        }

        [TearDown]
        public void TearDown()
        {
            SMTPSettings.Instance = original;
            folder.Dispose();
        }

        private static FieldInfo Stored => typeof(SMTPSettings).GetField("smtpPassword", BindingFlags.Instance | BindingFlags.NonPublic);

        private void SaveAndLoad()
        {
            SMTPSettings.Instance.Save(file);
            SMTPSettings.Instance = null; // the next use creates a new one
            SMTPSettings.Instance.Load(file, folder.File("none.xml"));
        }

        /// <summary>Encrypts a password the way versions before 3.0.0 did.</summary>
        private static string OldEncrypt(string password)
        {
            string key = "02639d71-0935-35e8-9d1b-9dd1a2a34627";
            using (var hash = MD5.Create())
            using (var service = TripleDES.Create())
            {
                service.Key = hash.ComputeHash(Encoding.UTF8.GetBytes(key));
                service.Mode = CipherMode.ECB;
                using (ICryptoTransform encryptor = service.CreateEncryptor())
                {
                    byte[] data = Encoding.UTF8.GetBytes(password);
                    return Convert.ToBase64String(encryptor.TransformFinalBlock(data, 0, data.Length));
                }
            }
        }

        [Test]
        public void A_password_encrypted_on_dotnet_Framework_is_read()
        {
            Stored.SetValue(SMTPSettings.Instance, "P+/9zJU/hGDeWMVnZPezFQ==");
            Assert.That(SMTPSettings.Instance.SmtpPassword, Is.EqualTo(Password));
        }

        [Test]
        public void A_saved_password_is_read_back()
        {
            SMTPSettings.Instance.SavePassword = true;
            SMTPSettings.Instance.SmtpPassword = Password;
            SaveAndLoad();
            Assert.That(SMTPSettings.Instance.SmtpPassword, Is.EqualTo(Password));
        }

        [Test]
        public void The_file_holds_a_password_encrypted_by_Windows()
        {
            SMTPSettings.Instance.SavePassword = true;
            SMTPSettings.Instance.SmtpPassword = Password;
            SMTPSettings.Instance.Save(file);

            string contents = File.ReadAllText(file);
            Assert.That(contents, Does.Contain("dpapi:"));
            Assert.That(contents, Does.Not.Contain(Password));
            Assert.That(contents, Does.Not.Contain(OldEncrypt(Password)));
        }

        [Test]
        public void A_password_is_not_saved_unless_asked()
        {
            SMTPSettings.Instance.SavePassword = false;
            SMTPSettings.Instance.SmtpPassword = Password;
            SMTPSettings.Instance.Save(file);

            Assert.That(File.ReadAllText(file), Does.Not.Contain("dpapi:"));
            Assert.That(SMTPSettings.Instance.SmtpPassword, Is.EqualTo(Password), "it is kept until the client closes");
        }

        [Test]
        public void A_password_from_an_older_version_is_read_and_encrypted_again()
        {
            SMTPSettings.Instance.SavePassword = true;
            Stored.SetValue(SMTPSettings.Instance, OldEncrypt(Password));
            SaveAndLoad();

            Assert.That(SMTPSettings.Instance.SmtpPassword, Is.EqualTo(Password));
            Assert.That((string)Stored.GetValue(SMTPSettings.Instance), Does.StartWith("dpapi:"));
        }

        [TestCase("dpapi:AAAA")]
        [TestCase("dpapi:not base 64")]
        [TestCase("not base 64")]
        [TestCase("AAAA")]
        public void A_password_that_cannot_be_read_is_blank(string stored)
        {
            Stored.SetValue(SMTPSettings.Instance, stored);
            Assert.That(SMTPSettings.Instance.SmtpPassword, Is.Empty);
        }

        [Test]
        public void A_password_in_the_old_file_is_read([Values] bool encryptedByWindows)
        {
            SMTPSettings.Instance.SmtpPassword = Password;
            string stored = encryptedByWindows ? (string)Stored.GetValue(SMTPSettings.Instance) : OldEncrypt(Password);
            string old = Path.Combine(TestContext.CurrentContext.TestDirectory, "OldSettings", "myseq.xml");
            XDocument xml = XDocument.Load(old, LoadOptions.PreserveWhitespace);
            XElement password = xml.Descendants("smtpPassword").Single();
            password.RemoveAttributes();
            password.Value = stored;
            xml.Save(folder.File("myseq.xml"), SaveOptions.DisableFormatting);

            SMTPSettings.Instance = null; // the next use creates a new one
            SMTPSettings.Instance.Load(file, folder.File("myseq.xml"));

            Assert.That(SMTPSettings.Instance.SmtpPassword, Is.EqualTo(Password));
            Assert.That((string)Stored.GetValue(SMTPSettings.Instance), Does.StartWith("dpapi:"));
        }
    }
}
