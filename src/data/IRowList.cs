using System.Collections.Generic;
using System.Drawing;

namespace myseq
{
    /// <summary>A row of a list in the window.</summary>
    public interface IListRow
    {
        /// <summary>The text of a column.</summary>
        string this[int column] { get; set; }

        /// <summary>False before the row is added, and after it is removed.</summary>
        bool InList { get; }

        /// <summary>The list may show another color, to keep it readable on its background.</summary>
        void SetColor(Color color);

        /// <summary>Uses black or white, whichever is easier to read on the background.</summary>
        void SetPlainColor();

        void Select(bool selected);

        /// <summary>Selects the row and scrolls to it.</summary>
        void Show();
    }

    /// <summary>A list in the window. It keeps the rows in its own order.</summary>
    public interface IRowList
    {
        /// <summary>Makes a row without adding it to the list.</summary>
        /// <param name="color">Null uses the text color of the list.</param>
        IListRow CreateRow(IEnumerable<string> columns, Color? color = null, bool bold = false);

        /// <param name="pauseDrawing">Draw the list only once, after all rows.</param>
        void AddRows(IReadOnlyCollection<IListRow> rows, bool pauseDrawing);

        /// <param name="pauseDrawing">Draw the list only once, after all rows.</param>
        void RemoveRows(IReadOnlyCollection<IListRow> rows, bool pauseDrawing);

        void Clear();

        /// <summary>Removes and adds many rows quickly. The selection and the scroll position stay.</summary>
        void ChangeRows(IReadOnlyCollection<IListRow> removed, IReadOnlyCollection<IListRow> added);
    }
}
