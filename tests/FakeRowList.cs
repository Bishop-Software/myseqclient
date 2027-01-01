using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using myseq;

namespace MySEQ.Tests
{
    /// <summary>A list that is not in a window, for tests of the game data.</summary>
    internal sealed class FakeRow : IListRow
    {
        public readonly List<string> Columns;
        public bool Listed, Selected, Shown, Bold, Plain;
        public Color Color;

        public FakeRow(IEnumerable<string> columns) => Columns = columns.ToList();

        public string this[int column] { get => Columns[column]; set => Columns[column] = value; }
        public bool InList => Listed;
        public void SetColor(Color color) { Color = color; Plain = false; }
        public void SetPlainColor() { Color = Color.Empty; Plain = true; }
        public void Select(bool selected) => Selected = selected;
        public void Show() => Selected = Shown = true;
    }

    internal sealed class FakeRowList : IRowList
    {
        public readonly List<FakeRow> Rows = new List<FakeRow>();
        public readonly List<string> Calls = new List<string>();

        public IListRow CreateRow(IEnumerable<string> columns, Color? color = null, bool bold = false) => new FakeRow(columns) { Color = color ?? Color.Empty, Bold = bold };

        public void AddRows(IReadOnlyCollection<IListRow> rows, bool pauseDrawing)
        {
            Calls.Add($"add {rows.Count}");
            foreach (FakeRow row in rows) { row.Listed = true; Rows.Add(row); }
        }

        public void RemoveRows(IReadOnlyCollection<IListRow> rows, bool pauseDrawing)
        {
            Calls.Add($"remove {rows.Count}" + (pauseDrawing ? " paused" : ""));
            foreach (FakeRow row in rows) { row.Listed = false; Rows.Remove(row); }
        }

        public void Clear()
        {
            Calls.Add("clear");
            foreach (FakeRow row in Rows) row.Listed = false;
            Rows.Clear();
        }

        public void ChangeRows(IReadOnlyCollection<IListRow> removed, IReadOnlyCollection<IListRow> added)
        {
            Calls.Add($"change -{removed.Count} +{added.Count}");
            foreach (FakeRow row in removed) { row.Listed = false; Rows.Remove(row); }
            foreach (FakeRow row in added) { row.Listed = true; Rows.Add(row); }
        }
    }
}
