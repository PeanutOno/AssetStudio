using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AssetStudioGUI
{
    internal sealed class AssetMapResultsForm : Form
    {
        public AssetMapResultsForm(IEnumerable<AssetMapResult> results)
        {
            Text = "AssetMap comparison";
            Width = 1100;
            Height = 650;
            StartPosition = FormStartPosition.CenterParent;
            var list = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                Sorting = SortOrder.None
            };
            list.Columns.Add("Status", 90);
            list.Columns.Add("Type", 130);
            list.Columns.Add("Name", 220);
            list.Columns.Add("Source / SerializedFile", 420);
            list.Columns.Add("PathID", 110);
            list.Columns.Add("大小", 90);
            foreach (var result in results.OrderBy(x => x.Status).ThenBy(x => (x.Current ?? x.Before).Name))
            {
                var entry = result.Current ?? result.Before;
                var item = new ListViewItem(Localization.Text(result.Status));
                item.SubItems.Add(entry.Type);
                item.SubItems.Add(entry.Name);
                item.SubItems.Add((entry.SourceRelativePath ?? entry.SourceAbsolutePath) + " / " + entry.SerializedFile);
                item.SubItems.Add(entry.PathId.ToString());
                item.SubItems.Add(entry.Size.ToString());
                list.Items.Add(item);
            }
            Controls.Add(list);
            var summary = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 28,
                TextAlign = ContentAlignment.MiddleLeft,
                Text = Localization.Format("Results: {0} (Missing {1} / Changed {2} / Added {3})", list.Items.Count, results.Count(x => x.Status == "Missing"), results.Count(x => x.Status == "Changed"), results.Count(x => x.Status == "Added"))
            };
            Controls.Add(summary);
            Localization.Apply(this);
        }
    }
}
