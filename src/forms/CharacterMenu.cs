using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Structures;

namespace myseq
{
    /// <summary>The menu that lists the running characters and switches between them.</summary>
    public sealed class CharacterMenu
    {
        private readonly ToolStripMenuItem[] items;
        private readonly EQCommunications comm;
        private readonly List<ProcessInfo> characters = new List<ProcessInfo>();
        private int received;

        /// <param name="items">One menu item per slot. Characters past the last one are not shown.</param>
        public CharacterMenu(EQCommunications comm, params ToolStripMenuItem[] items)
        {
            this.comm = comm;
            this.items = items;
            for (int i = 0; i < items.Length; i++)
            {
                int slot = i;
                items[i].Click += (sender, e) => SwitchTo(slot);
            }
        }

        /// <summary>Forgets the characters, but leaves the menu as it is.</summary>
        public void Clear()
        {
            characters.Clear();
        }

        /// <summary>Called when a new reply starts. The characters in it replace the ones listed.</summary>
        public void StartNewReply()
        {
            received = 0;
        }

        /// <summary>Adds the next character of a reply and hides the slots after it.</summary>
        public void Add(ProcessInfo character)
        {
            received++;
            int slot = Math.Min(received - 1, characters.Count);
            characters.RemoveRange(slot, characters.Count - slot);
            characters.Add(character);

            if (slot < items.Length)
            {
                items[slot].Text = character.sCharName;
                items[slot].Visible = true;
                items[slot].Checked = false;
            }
            for (int i = slot + 1; i < items.Length; i++)
            {
                Hide(i);
                items[i].Checked = false;
            }
        }

        /// <summary>Hides every slot until the next reply.</summary>
        public void HideAll()
        {
            for (int i = 0; i < items.Length; i++)
                Hide(i);
        }

        /// <summary>Ticks the character with this name.</summary>
        public void Select(string name)
        {
            foreach (ToolStripMenuItem item in items)
                item.Checked = item.Text == name;
        }

        private void Hide(int slot)
        {
            items[slot].Visible = false;
            items[slot].Text = "Char " + (slot + 1);
        }

        // A switch asked for while another is in progress, or before the list is requested, would never finish.
        private void SwitchTo(int slot)
        {
            if (slot < characters.Count && !items[slot].Checked && comm.CanSwitchChars())
                comm.SwitchCharacter(characters[slot]);
        }
    }
}
