using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Structures;

namespace myseq
{
    /// <summary>Asks for a map label, shows it on the map and adds it to the map file.</summary>
    public sealed class MapLabels
    {
        private readonly EQData eq;
        private readonly MapLoader maps;
        private Point windowLocation;

        private readonly Settings settings;

        public MapLabels(EQData eq, MapLoader maps, Settings settings)
        {
            this.settings = settings;
            this.eq = eq;
            this.maps = maps;
        }

        public bool Add(string text, float x, float y, float z)
        {
            string file = maps.LabelFile;
            if (file.Length == 0)
                return false;

            using (frmAddMapText mapBox = new frmAddMapText())
            {
                text = text.Replace("#", "");
                mapBox.txtAdd = text.Length > 0 ? text : "Enter Text Label";
                mapBox.txtColr = settings.SelectedAddMapText;
                mapBox.txtBkg = settings.BackColor;
                mapBox.mapName = "Add to Map: " + Path.GetFileName(file);
                mapBox.updateColorBoxes();

                if (!windowLocation.IsEmpty)
                {
                    mapBox.StartPosition = FormStartPosition.Manual;
                    mapBox.Location = windowLocation;
                }

                DialogResult result = mapBox.ShowDialog();
                windowLocation = mapBox.Location;
                if (result != DialogResult.OK)
                    return false;

                settings.SelectedAddMapText = mapBox.txtColr;

                text = mapBox.txtAdd.TrimEnd('_', ' ');
                if (text.Length == 0)
                    return false;

                MapText label = new MapText
                {
                    text = text,
                    x = (int)x,
                    y = (int)y,
                    z = (int)z,
                    color = new SolidBrush(mapBox.txtColr)
                };
                if (!file.EndsWith(".map"))
                    label.size = mapBox.txtSize; // .map files have no label sizes
                label.draw_color = MapColors.GetDistinctColor(label.color, settings.BackColor);
                eq.zoneMap.AddMapText(label);

                string line = FileLine(file, text, mapBox.txtColr, mapBox.txtSize, x, y, z);
                string question = "Do you want to write the label to " + mapBox.mapName + "?"
                    + Environment.NewLine + Environment.NewLine + line;
                if (MessageBox.Show(question, "Write label to map file?", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    AppendLine(file, line);
                    return true;
                }

                eq.zoneMap.DeleteMapText(label);
                return false;
            }
        }

        /// <summary>The line that stores a label in a .map or .txt map file.</summary>
        public static string FileLine(string file, string text, Color color, int size, float x, float y, float z)
        {
            // Map files always use a decimal point, whatever the language of Windows
            if (file.EndsWith(".map"))
                return String.Format(CultureInfo.InvariantCulture, "P,{0},{1},{2},{3},{4}", text, color.Name,
                    NumberText.Fixed(x, 0, CultureInfo.InvariantCulture), NumberText.Fixed(y, 0, CultureInfo.InvariantCulture), NumberText.Fixed(z, 0, CultureInfo.InvariantCulture));

            return String.Format(CultureInfo.InvariantCulture, "P {0:f4}, {1:f4}, {2:f4}, {3}, {4}, {5}, {6}, {7}",
                x * -1, y * -1, z, color.R, color.G, color.B, size, text.Replace(" ", "_"));
        }

        /// <summary>Adds a line to a map file, on a new line even when the file does not end with one.</summary>
        public static void AppendLine(string file, string line)
        {
            using (FileStream stream = new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite))
            {
                bool newLine = true;
                if (stream.Length > 0)
                {
                    stream.Seek(-1, SeekOrigin.End);
                    newLine = stream.ReadByte() == '\n';
                }

                stream.Seek(0, SeekOrigin.End);
                using (StreamWriter writer = new StreamWriter(stream))
                    writer.Write((newLine ? "" : "\n") + line + "\n");
            }
        }
    }
}
