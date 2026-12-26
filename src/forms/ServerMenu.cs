using System;
using System.Windows.Forms;
using Structures;

namespace myseq
{
    /// <summary>The menu items for the server addresses in the settings. Clicking one connects to it.</summary>
    public sealed class ServerMenu
    {
        private readonly ToolStripMenuItem[] items;

        public ServerMenu(Action connect, params ToolStripMenuItem[] items)
        {
            this.items = items;

            for (int i = 0; i < items.Length; i++)
            {
                int number = i + 1;
                items[i].Click += (sender, e) =>
                {
                    Settings.Instance.CurrentIPAddress = number;
                    Update();
                    connect();
                };
            }
        }

        /// <summary>The address of the chosen server, or empty when there is none.</summary>
        public string Address
        {
            get
            {
                int number = Settings.Instance.CurrentIPAddress;
                return number >= 1 && number <= items.Length ? Addresses[number - 1] : "";
            }
        }

        private static string[] Addresses => new[]
        {
            Settings.Instance.IPAddress1, Settings.Instance.IPAddress2, Settings.Instance.IPAddress3,
            Settings.Instance.IPAddress4, Settings.Instance.IPAddress5
        };

        /// <summary>Shows the addresses in the settings and ticks the chosen one.</summary>
        public void Update()
        {
            string[] addresses = Addresses;
            for (int i = 0; i < items.Length; i++)
            {
                items[i].Text = addresses[i];
                items[i].Enabled = items[i].Visible = addresses[i].Length > 0;
                items[i].Checked = Settings.Instance.CurrentIPAddress == i + 1;
            }
        }
    }
}
