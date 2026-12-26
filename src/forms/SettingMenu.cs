using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using Structures;

namespace myseq
{
    /// <summary>
    /// The menu items that turn a setting on or off. The same setting can have an item in the
    /// main menu and in the right-click menu, and both always show what the setting is.
    /// </summary>
    public sealed class SettingMenu
    {
        private readonly List<Action> updates = new List<Action>();

        /// <param name="setting">The name of an on/off property of Settings.</param>
        /// <param name="changed">Called after a click changed the setting. May be null.</param>
        public void Add(string setting, Action changed, params ToolStripMenuItem[] items)
        {
            PropertyInfo property = typeof(Settings).GetProperty(setting);
            Add(() => (bool)property.GetValue(Settings.Instance), on => property.SetValue(Settings.Instance, on), changed, items);
        }

        /// <param name="option">What the map draws when the items are ticked.</param>
        /// <param name="changed">Called after a click changed the setting. May be null.</param>
        public void Add(DrawOptions option, Action changed, params ToolStripMenuItem[] items)
        {
            Add(() => (Settings.Instance.DrawOptions & option) != DrawOptions.DrawNone, on =>
            {
                if (on)
                    Settings.Instance.DrawOptions |= option;
                else
                    Settings.Instance.DrawOptions &= ~option;
            }, changed, items);
        }

        private void Add(Func<bool> get, Action<bool> set, Action changed, ToolStripMenuItem[] items)
        {
            Action update = () =>
            {
                foreach (ToolStripMenuItem item in items)
                    item.Checked = get();
            };
            updates.Add(update);

            foreach (ToolStripMenuItem item in items)
                item.Click += (sender, e) =>
                {
                    set(!get());
                    update();
                    changed?.Invoke();
                };
        }

        /// <summary>Ticks every item whose setting is on.</summary>
        public void Update()
        {
            foreach (Action update in updates)
                update();
        }
    }
}
