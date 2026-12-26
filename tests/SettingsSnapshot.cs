using System;
using System.Linq;
using System.Reflection;
using Structures;

namespace MySEQ.Tests
{
    /// <summary>Puts every setting back to its earlier value when the test ends.</summary>
    internal sealed class SettingsSnapshot : IDisposable
    {
        private static readonly FieldInfo[] Fields = typeof(Settings)
            .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(f => !f.IsInitOnly).ToArray();

        private readonly Settings settings = Settings.Instance;
        private readonly object[] values;

        public SettingsSnapshot() => values = Fields.Select(f => f.GetValue(settings)).ToArray();

        public void Dispose()
        {
            for (int i = 0; i < Fields.Length; i++)
                Fields[i].SetValue(settings, values[i]);
        }
    }
}
