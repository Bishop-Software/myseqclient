using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Structures;

namespace myseq
{
    /// <summary>Downloads Good's Maps when the user presses Download, and says which maps were kept.</summary>
    public sealed class MapDownloadWindow : Form
    {
        public readonly Button download = Command("Download"), close = Command("Close"), change = Command("Change...");
        public readonly Label status = new Label { AutoSize = true };
        public readonly TextBox folderBox = new TextBox { ReadOnly = true, Dock = DockStyle.Fill, AccessibleName = "Maps folder" };
        public readonly TextBox details = new TextBox { ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, AccessibleName = "Details" };
        private readonly ProgressBar bar = new ProgressBar { Dock = DockStyle.Fill, Height = Dpi.ToScreen(18), Visible = false };

        private readonly MapPack pack;
        private CancellationTokenSource running;
        private bool closeWhenDone;

        /// <summary>The folder the maps go to. The user can choose another.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Folder
        {
            get { return folderBox.Text; }
            set { folderBox.Text = value; }
        }

        /// <summary>True once the maps in the folder are those of the map pack.</summary>
        public bool Installed { get; private set; }

        public MapDownloadWindow(MapPack pack, string folder)
        {
            this.pack = pack;
            Folder = Path.GetFullPath(folder);

            int width = Dpi.ToScreen(460);
            var about = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(width, 0),
                Text = "This downloads the maps of all zones made by Good, about 40 MB, and unpacks them to about 140 MB. " +
                    "Maps of your own and labels that you added are kept.",
            };
            var links = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 3, 0, Dpi.ToScreen(8)) };
            links.Controls.AddRange(new Control[] { Link("Good's Maps on GitHub", MapPack.Page), Link("Map key", MapPack.KeyPage), Link("Donate to Good", MapPack.DonationPage) });

            var place = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill, Margin = Padding.Empty };
            place.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            place.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            folderBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            place.Controls.Add(folderBox);
            place.Controls.Add(change);

            status.MaximumSize = new Size(width, 0);
            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1 };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (Control control in new Control[] { about, links, new Label { Text = "Maps folder", AutoSize = true }, place, status, bar, details })
            {
                table.RowStyles.Add(control == details ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
                table.Controls.Add(control);
            }

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
            buttons.Controls.AddRange(new Control[] { close, download });
            Controls.Add(table);
            Controls.Add(buttons);

            download.Click += async (s, e) => await Download();
            change.Click += (s, e) => ChangeFolder();
            close.Click += (s, e) =>
            {
                if (running == null)
                    Close();
                else
                    Stop();
            };
            AcceptButton = download;
            CancelButton = close;

            Text = "Download Maps";
            AutoScaleMode = AutoScaleMode.None;
            Padding = new Padding(Dpi.ToScreen(8));
            ClientSize = new Size(width + Dpi.ToScreen(24), Dpi.ToScreen(340));
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowIcon = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
        }

        private static Button Command(string text) => new Button { Text = text, AutoSize = true, MinimumSize = Dpi.ToScreen(new Size(88, 26)) };

        private static LinkLabel Link(string text, string address)
        {
            var link = new LinkLabel { AutoSize = true, Text = text, Margin = new Padding(3, 0, Dpi.ToScreen(12), 0) };
            link.LinkClicked += (s, e) => WebLink.Open(address);
            return link;
        }

        public async Task Download()
        {
            if (running != null)
                return;

            using (var cancel = new CancellationTokenSource())
            {
                running = cancel;
                download.Enabled = change.Enabled = false;
                close.Text = "Cancel";
                details.Clear();
                bar.Visible = true;
                try
                {
                    // Reports can still arrive after the download ended
                    var progress = new Progress<MapPackProgress>(p => { if (running == cancel && !cancel.IsCancellationRequested) ShowProgress(p); });
                    string folder = Folder;
                    ShowResult(await Task.Run(() => pack.Install(folder, progress, cancel.Token)));
                }
                catch (OperationCanceledException) when (cancel.IsCancellationRequested)
                {
                    status.Text = "Cancelled. Your maps were not changed.";
                }
                catch (UnauthorizedAccessException e)
                {
                    LogLib.WriteLine("Could not write to the maps folder: ", e);
                    status.Text = "MySEQ may not write to this folder. Choose another one with Change, and then press Download again.";
                    details.Text = e.Message;
                }
                catch (Exception e)
                {
                    LogLib.WriteLine("Could not download the maps: ", e);
                    status.Text = "The maps could not be downloaded.";
                    details.Text = e.Message;
                }
                finally
                {
                    running = null;
                    bar.Visible = false;
                    download.Enabled = change.Enabled = close.Enabled = true;
                    close.Text = "Close";
                }
            }
            if (closeWhenDone)
                Close();
        }

        private void ShowProgress(MapPackProgress progress)
        {
            status.Text = progress.Step;
            bar.Style = progress.Percent == null ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
            bar.Value = Math.Clamp(progress.Percent ?? 0, 0, 100);
        }

        private void ShowResult(MapPackResult result)
        {
            Installed = true;
            status.Text = result.Installed == 0 && result.Failed.Count == 0 ? "You already have the latest maps." : "Map files added or updated: " + result.Installed;

            string text = "";
            if (result.Failed.Count > 0)
                text += "These could not be replaced. Close programs that use them and download again:" + Environment.NewLine
                    + string.Join(Environment.NewLine, result.Failed) + Environment.NewLine + Environment.NewLine;
            if (result.LabelsKept.Count > 0)
                text += "These were updated, and your labels were added to them again:" + Environment.NewLine
                    + string.Join(Environment.NewLine, result.LabelsKept) + Environment.NewLine + Environment.NewLine;
            if (result.Kept.Count > 0)
                text += "These are your own or were changed, so they were kept. To get the map pack's version, delete the file and download again:"
                    + Environment.NewLine + string.Join(Environment.NewLine, result.Kept);
            details.Text = text;
        }

        private void Stop()
        {
            close.Enabled = false;
            status.Text = "Cancelling...";
            running.Cancel();
        }

        private void ChangeFolder()
        {
            using (var browser = new FolderBrowserDialog { SelectedPath = Folder, Description = "Folder for the maps", UseDescriptionForTitle = true })
                if (browser.ShowDialog(this) == DialogResult.OK)
                    Folder = browser.SelectedPath;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Close only when the files are as they should be
            if (running != null)
            {
                e.Cancel = closeWhenDone = true;
                Stop();
            }
            base.OnFormClosing(e);
        }
    }
}
