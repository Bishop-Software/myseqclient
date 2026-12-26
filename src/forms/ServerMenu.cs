using System;
using System.Windows.Forms;
using Structures;

namespace myseq
{
    /// <summary>The menu items for the server addresses in the settings. Clicking one connects to it.</summary>
    public sealed class ServerMenu
    {
        private readonly ToolStripMenuItem[] items;

        private readonly Settings settings;

        public ServerMenu(Settings settings, Action connect, params ToolStripMenuItem[] items)
        {
            this.settings = settings;
            this.items = items;

            for (int i = 0; i < items.Length; i++)
            {
                int number = i + 1;
                items[i].Click += (sender, e) =>
                {
                    settings.CurrentIPAddress = number;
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
                int number = settings.CurrentIPAddress;
                return number >= 1 && number <= items.Length ? Addresses[number - 1] : "";
            }
        }

        private string[] Addresses => new[]
        {
            settings.IPAddress1, settings.IPAddress2, settings.IPAddress3,
            settings.IPAddress4, settings.IPAddress5
        };

        /// <summary>Shows the addresses in the settings and ticks the chosen one.</summary>
        public void Update()
        {
            string[] addresses = Addresses;
            for (int i = 0; i < items.Length; i++)
            {
                items[i].Text = addresses[i];
                items[i].Enabled = items[i].Visible = addresses[i].Length > 0;
                items[i].Checked = settings.CurrentIPAddress == i + 1;
            }
        }
    }
}
