using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using myseq;
using NUnit.Framework;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Loads settings into the options window, changes them and saves them, without showing it.</summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class OptionsWindowTests
    {
        private TempFolder folder;
        private SettingsSnapshot settings;
        private frmOptions window;

        [SetUp]
        public void SetUp()
        {
            folder = new TempFolder();
            settings = new SettingsSnapshot();
            Settings.Instance.MapDir = Settings.Instance.CfgDir = Settings.Instance.LogDir =
                Settings.Instance.FilterDir = Settings.Instance.TimerDir = folder.Path;
            window = new frmOptions(Settings.Instance);
        }

        [TearDown]
        public void TearDown()
        {
            window.Dispose();
            settings.Dispose();
            folder.Dispose();
        }

        /// <summary>Every control in the window that has a setting: control, setting, first value, second value.</summary>
        private static IEnumerable<TestCaseData> Options()
        {
            var options = new List<object[]>();
            void Add(string control, string setting, object first, object second) =>
                options.Add(new[] { control, setting, first, second });

            for (int i = 1; i <= 5; i++)
                Add("txtIPAddress" + i, "IPAddress" + i, "10.0.0." + i, "10.0.1." + i);
            Add("txtPortNo", "Port", 5555, 6001);
            Add("spnOverrideLevel", "LevelOverride", -1, 60);
            Add("spnUpdateDelay", "UpdateDelay", 200, 450);
            Add("spnRangeCircle", "RangeCircle", 150, 320);
            Add("spnSpawnSize", "SpawnDrawSize", 3, 7);
            Add("FadedLines", "FadedLines", 10, 35);
            Add("pvpLevels", "PVPLevels", 10, 8);
            Add("numMinAlertLevel", "MinAlertLevel", -1, 44);
            Add("spnLogLevel", "MaxLogLevel", LogLevel.Off, LogLevel.Info);

            foreach (string[] type in new[] { new[] { "Hunt", "H" }, new[] { "Caution", "C" }, new[] { "Danger", "D" }, new[] { "Alert", "A" } })
            {
                Add($"txt{type[0]}Prefix", type[0] + "Prefix", "a" + type[1], "b" + type[1]);
                Add($"txt{type[0]}AudioFile", type[0] + "AudioFile", type[0] + "1.wav", type[0] + "2.wav");
                Add($"chk{type[0]}Discord", "DiscordOn" + type[0], false, true);
                Add($"chk{type[0]}MatchFull", "MatchFullText" + type[1], false, true);
                Add($"opt{type[0]}None", "NoneOn" + type[0], false, true);
                Add($"opt{type[0]}Beep", "BeepOn" + type[0], false, true);
                Add($"opt{type[0]}Speak", "TalkOn" + type[0], false, true);
                Add($"opt{type[0]}Play", "PlayOn" + type[0], false, true);
            }

            foreach (string[] check in new[]
            {
                new[] { "chkSaveOnExit", "SaveOnExit" }, new[] { "chkCheckForUpdates", "CheckForUpdates" },
                new[] { "chkCheckForNewMaps", "CheckForNewMaps" },
                new[] { "chkPrefixAlerts", "PrefixStars" },
                new[] { "chkAffixAlerts", "AffixStars" }, new[] { "chkCorpsesAlerts", "CorpseAlerts" },
                new[] { "chkColorRangeCircle", "ColorRangeCircle" }, new[] { "chkDrawFoV", "DrawFoV" },
                new[] { "chkShowZoneName", "ShowZoneName" }, new[] { "chkShowCharName", "ShowCharName" },
                new[] { "chkShowTargetInfo", "ShowTargetInfo" }, new[] { "chkSelectSpawnList", "AutoSelectSpawnList" },
            })
                Add(check[0], check[1], false, true);

            Add("txtWindowName", "TitleBar", "Title one", "Title two");
            Add("txtSearchString", "SearchString", "http://one/", "http://two/");
            Add("picMapBackgroundColor", "BackColor", Color.White, Color.Navy);
            Add("picPlayerBorder", "PCBorderColor", Color.Fuchsia, Color.Lime);
            Add("cmbAlertSound", "AlertSound", "Beep", "Hand");
            Add("cmbHatch", "HatchIndex", "Percent05", "Cross");
            foreach (string dir in new[] { "MapDir", "FilterDir", "CfgDir", "LogDir", "TimerDir" })
                Add("txt" + dir, dir, @"C:\one\" + dir, @"C:\two\" + dir);

            return options.Select(o => new TestCaseData(o).SetName("Option_" + o[1]));
        }

        [TestCaseSource(nameof(Options))]
        public void Option_is_shown_and_saved(string control, string setting, object first, object second)
        {
            foreach (object[] pair in new[] { new[] { first, second }, new[] { second, first } })
            {
                Set(setting, pair[0]);
                window.LoadSettings();
                Assert.That(Shown(control), Is.EqualTo(AsShown(pair[0])), "shown in the window");

                Change(control, pair[1]);
                window.SaveSettings();
                Assert.That(Get(setting), Is.EqualTo(pair[1]), "saved");
            }
        }

        [Test]
        public void Saving_without_a_change_changes_no_setting()
        {
            // One different value for each setting, so that two mixed up controls are noticed.
            foreach (object[] option in Options().Select(o => o.Arguments))
                Set((string)option[1], option[3]);
            foreach (string type in new[] { "Hunt", "Caution", "Danger", "Alert" })
                foreach (string kind in new[] { "NoneOn", "BeepOn", "TalkOn" })
                    Set(kind + type, false); // only one of the four can be chosen
            Settings.Instance.CurrentIPAddress = 3;
            window.LoadSettings();
            Settings.Instance.OptionsWindowsLocation = window.Location;
            Settings.Instance.OptionsWindowsSize = window.Size;
            Dictionary<string, object> before = AllSettings();

            window.SaveSettings();

            Assert.That(AllSettings(), Is.EqualTo(before));
        }

        [TestCase(0, "10.0.0.1", 1)]
        [TestCase(0, "", 0)]
        [TestCase(4, "10.0.0.1", 4)]
        public void First_address_is_chosen_when_none_was(int current, string address, int expected)
        {
            window.LoadSettings();
            Settings.Instance.CurrentIPAddress = current;
            window.txtIPAddress1.Text = address;

            window.SaveSettings();

            Assert.That(Settings.Instance.CurrentIPAddress, Is.EqualTo(expected));
        }

        [Test]
        public void Each_drawing_option_is_shown_and_saved()
        {
            foreach (int bit in Enumerable.Range(0, 12))
            {
                var option = (DrawOptions)(1 << bit);
                Settings.Instance.DrawOptions = option;
                window.LoadSettings();
                Settings.Instance.DrawOptions = DrawOptions.DrawNone;

                window.SaveSettings();

                Assert.That(Settings.Instance.DrawOptions, Is.EqualTo(option));
            }
        }

        [Test]
        public void Window_opens_where_it_was_closed()
        {
            Settings.Instance.OptionsWindowsLocation = new Point(120, 90);

            window.LoadSettings();

            Assert.That(window.StartPosition, Is.EqualTo(FormStartPosition.Manual));
            Assert.That(window.Location, Is.EqualTo(new Point(120, 90)));
        }

        [TestCase("")]
        [TestCase("abc")]
        [TestCase("0")]
        [TestCase("70000")]
        [TestCase("99999999999")]
        public void Unusable_port_keeps_the_old_one_and_saves_the_rest(string port)
        {
            Settings.Instance.Port = 5555;
            window.LoadSettings();
            window.txtPortNo.Text = port;
            window.txtWindowName.Text = "New title";

            window.SaveSettings();

            Assert.That(Settings.Instance.Port, Is.EqualTo(5555));
            Assert.That(Settings.Instance.TitleBar, Is.EqualTo("New title"));
        }

        [TestCase("cmbAlertSound", "AlertSound", "Hand")]
        [TestCase("cmbHatch", "HatchIndex", "Cross")]
        public void Text_that_is_not_in_the_list_keeps_the_old_choice(string control, string setting, string old)
        {
            Set(setting, old);
            window.LoadSettings();
            var box = (ComboBox)Control(control);
            box.SelectedIndex = -1;
            box.Text = "nothing like this";

            window.SaveSettings();

            Assert.That(Get(setting), Is.EqualTo(old));
        }

        [Test]
        public void Every_option_can_be_seen()
        {
            window.LoadSettings();
            foreach (TabPage page in AllControls(window).OfType<TabPage>())
            {
                ((TabControl)page.Parent).SelectedTab = page;
                window.PerformLayout();
                foreach (Control control in AllControls(page))
                    for (Control inside = control; inside != page; inside = inside.Parent)
                        Assert.That(inside.Parent.ClientRectangle.Contains(inside.Bounds), Is.True, $"{control.Name} '{control.Text}' on {page.Text}");
            }
        }

        [Test]
        public void Window_has_its_own_icon()
        {
            using (var plain = new Form())
                Assert.That(window.Icon, Is.Not.SameAs(plain.Icon));
        }

        [Test]
        public void No_option_is_missing_from_the_window()
        {
            Control[] shown = AllControls(window).ToArray();
            foreach (FieldInfo field in typeof(frmOptions).GetFields(Any | BindingFlags.DeclaredOnly))
                if (field.GetValue(window) is Control control)
                    Assert.That(shown, Does.Contain(control), field.Name);
        }

        [Test]
        public void Only_the_cancel_button_cancels()
        {
            Button[] cancelling = AllControls(window).OfType<Button>().Where(b => b.DialogResult == DialogResult.Cancel).ToArray();

            Assert.That(cancelling.Select(b => b.Name), Is.EqualTo(new[] { "cmdCancel" }));
        }

        [Test]
        public void Escape_presses_the_cancel_button()
        {
            Assert.That(((Button)window.CancelButton).Name, Is.EqualTo("cmdCancel"));
        }

        [Test]
        public void Cancelling_puts_back_everything_changed_while_the_window_was_open()
        {
            SMTPSettings email = SMTPSettings.Instance;
            string discord = DiscordSettings.Instance.DiscordWebhookUrl;
            try
            {
                SMTPSettings.Instance = null; // the next use creates a new one
                SMTPSettings.Instance.SmtpPassword = "secret";
                SMTPSettings.Instance.SmtpPort = 2525;
                DiscordSettings.Instance.DiscordWebhookUrl = "https://old.example/";
                Settings.Instance.SpawnDrawSize = 5;
                Settings.Instance.PVPLevels = 12;
                Settings.Instance.AlertSound = "Beep";
                Settings.Instance.HatchIndex = "Percent05";
                using (var options = new frmOptions(Settings.Instance))
                {
                    Dictionary<string, object> before = AllSettings();
                    Dictionary<string, object> emailBefore = EmailSettings();
                    options.LoadSettings();

                    // These controls and buttons change the settings before OK is pressed.
                    options.spnSpawnSize.Value = 9;
                    options.pvpLevels.Value = 3;
                    options.cmbHatch.SelectedItem = "Cross";
                    Run(options, "cmbHatch_SelectionChangeCommitted");
                    Settings.Instance.AlertSound = "Hand"; // the real event also plays the sound
                    Settings.Instance.ListBackColor = Settings.Instance.GridColor =
                        Settings.Instance.GridLabelColor = Settings.Instance.RangeCircleColor = Color.Olive;
                    Run(options, "checkBoxSMTPUseNetworkCredentials_Click");
                    Run(options, "checkBoxSavePassword_Click");
                    Run(options, "checkBoxSMTPUseSecureAuthentication_Click");
                    ((TextBox)Field("textSMTPPassword").GetValue(options)).Text = "other";
                    ((TextBox)Field("textDiscordWebhookUrl").GetValue(options)).Text = "https://new.example/";
                    typeof(frmOptions).GetMethod("UpdateSMTPSettings", Any).Invoke(options, null);
                    typeof(frmOptions).GetMethod("UpdateDiscordSettings", Any).Invoke(options, null);
                    Assert.That(Settings.Instance.SpawnDrawSize, Is.EqualTo(9), "shown on the map straight away");
                    Assert.That(SMTPSettings.Instance.SmtpPassword, Is.EqualTo("other"));

                    options.UndoChanges();

                    Assert.That(AllSettings(), Is.EqualTo(before));
                    Assert.That(EmailSettings(), Is.EqualTo(emailBefore));
                    Assert.That(DiscordSettings.Instance.DiscordWebhookUrl, Is.EqualTo("https://old.example/"));
                }
            }
            finally
            {
                SMTPSettings.Instance = email;
                DiscordSettings.Instance.DiscordWebhookUrl = discord;
            }
        }

        [Test]
        public void Discord_address_is_hidden_until_asked()
        {
            var address = (TextBox)Field("textDiscordWebhookUrl").GetValue(window);
            var show = (CheckBox)Field("checkBoxShowDiscordWebhookUrl").GetValue(window);
            Assert.That(address.UseSystemPasswordChar, Is.True);
            show.Checked = true;
            Assert.That(address.UseSystemPasswordChar, Is.False);
            show.Checked = false;
            Assert.That(address.UseSystemPasswordChar, Is.True);
        }

        [TestCase(false, DialogResult.None)]
        [TestCase(true, DialogResult.OK)]
        public void Window_stays_open_when_a_missing_folder_is_not_created(bool create, DialogResult expected)
        {
            window.LoadSettings();
            string missing = System.IO.Path.Combine(folder.Path, "missing");
            window.txtMapDir.Text = missing;

            // A question fails to open when the active window was disposed by an earlier test.
            SetActiveWindow(window.Handle);

            bool answered = false;
            using (var timer = new System.Windows.Forms.Timer { Interval = 50 })
            {
                timer.Tick += (s, e) =>
                {
                    IntPtr question = FindWindow(null, "Directory Not Found");
                    if (question != IntPtr.Zero && IsOurs(question))
                        answered |= PostMessage(question, WM_COMMAND, (IntPtr)(create ? DialogResult.Yes : DialogResult.No), IntPtr.Zero);
                };
                timer.Start();
                typeof(Button).GetMethod("OnClick", Any).Invoke(Control("cmdCommand"), new object[] { EventArgs.Empty });
            }

            Assert.That(answered, Is.True);
            Assert.That(window.DialogResult, Is.EqualTo(expected));
            Assert.That(System.IO.Directory.Exists(missing), Is.EqualTo(create));
        }

        #region Helpers

        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const int WM_COMMAND = 0x111;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern IntPtr FindWindow(string className, string title);

        [DllImport("user32.dll")]
        private static extern int GetWindowThreadProcessId(IntPtr window, out int process);

        /// <summary>False for a window of another test run on the same computer.</summary>
        internal static bool IsOurs(IntPtr window)
        {
            GetWindowThreadProcessId(window, out int process);
            using (var current = System.Diagnostics.Process.GetCurrentProcess())
                return process == current.Id;
        }

        [DllImport("user32.dll")]
        internal static extern IntPtr SetActiveWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        private static PropertyInfo Property(string setting) => typeof(Settings).GetProperty(setting);
        private static object Get(string setting) => Property(setting).GetValue(Settings.Instance);
        private static void Set(string setting, object value) => Property(setting).SetValue(Settings.Instance, value);

        private static Dictionary<string, object> AllSettings() => typeof(Settings).GetFields(Any)
            .ToDictionary(f => f.Name, f => f.GetValue(Settings.Instance));

        private static Dictionary<string, object> EmailSettings() => typeof(SMTPSettings).GetFields(Any)
            .ToDictionary(f => f.Name, f => f.GetValue(SMTPSettings.Instance));

        private static FieldInfo Field(string name) => typeof(frmOptions).GetField(name, Any);
        private static void Run(frmOptions options, string handler) =>
            typeof(frmOptions).GetMethod(handler, Any).Invoke(options, new object[] { options, EventArgs.Empty });

        private Control Control(string name) => (Control)Field(name).GetValue(window);

        private static IEnumerable<Control> AllControls(Control parent) =>
            parent.Controls.Cast<Control>().SelectMany(c => new[] { c }.Concat(AllControls(c)));

        private object Shown(string name)
        {
            switch (Control(name))
            {
                case CheckBox box: return box.Checked;
                case RadioButton button: return button.Checked;
                case NumericUpDown number: return number.Value;
                case ComboBox list: return list.SelectedItem;
                case PictureBox picture: return picture.BackColor;
                case TextBox text: return text.Text;
                default: throw new NotSupportedException(name);
            }
        }

        /// <summary>The value a control shows for a setting: numbers are decimals, or text for the port.</summary>
        private static object AsShown(object value) =>
            value is int number ? (number > 5000 ? (object)number.ToString() : (decimal)number)
            : value is LogLevel level ? (decimal)(int)level
            : value;

        private void Change(string name, object value)
        {
            switch (Control(name))
            {
                case CheckBox box: box.Checked = (bool)value; break;
                case RadioButton button: button.Checked = (bool)value; break;
                case NumericUpDown number: number.Value = (decimal)AsShown(value); break;
                case ComboBox list: list.SelectedItem = value; break;
                case PictureBox picture: picture.BackColor = (Color)value; break;
                case TextBox text: text.Text = value.ToString(); break;
                default: throw new NotSupportedException(name);
            }
        }

        #endregion
    }
}
