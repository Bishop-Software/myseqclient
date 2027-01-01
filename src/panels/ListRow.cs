using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace myseq
{
    /// <summary>A row of a <see cref="ListViewPanel"/>.</summary>
    internal sealed class ListRow : ListViewItem, IListRow
    {
        private readonly ListView list;

        public ListRow(ListView list, IEnumerable<string> columns) : base(columns.ToArray())
        {
            this.list = list;
        }

        string IListRow.this[int column]
        {
            get => SubItems[column].Text;
            set => SubItems[column].Text = value;
        }

        bool IListRow.InList => ListView != null;

        public void SetColor(Color color) => ForeColor = Theme.ListText(color, list.BackColor);

        public void SetPlainColor() => ForeColor = Theme.TextOn(list.BackColor);

        void IListRow.Select(bool selected) => Selected = selected;

        void IListRow.Show()
        {
            EnsureVisible();
            Selected = true;
        }
    }
}
