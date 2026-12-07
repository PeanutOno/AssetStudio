using AssetStudio;
using System;
using System.Windows.Forms;

namespace AssetStudioGUI
{
    class DebugLogControl : UserControl
    {
        private readonly RichTextBox logTextBox;
        private readonly Panel toolbar;
        private readonly Label titleLabel;
        private readonly Panel separator;

        public DebugLogControl()
        {
            Dock = DockStyle.Fill;

            var clearButton = new Button
            {
                Text = Localization.Text("Clear"),
                Dock = DockStyle.Right,
                Width = 80
            };
            clearButton.Click += (sender, args) => logTextBox.Clear();

            titleLabel = new Label
            {
                Text = Localization.Text("Debug Log"),
                Dock = DockStyle.Left,
                Width = 120,
                Height = 32,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0)
            };

            toolbar = new Panel { Dock = DockStyle.Top, Height = 32 };
            toolbar.Controls.Add(clearButton);
            toolbar.Controls.Add(titleLabel);

            separator = new Panel { Dock = DockStyle.Top, Height = 1 };

            logTextBox = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                WordWrap = false,
                BorderStyle = BorderStyle.None
            };

            Controls.Add(logTextBox);
            Controls.Add(separator);
            Controls.Add(toolbar);
        }

        public void ApplyTheme(System.Drawing.Color surface, System.Drawing.Color header, System.Drawing.Color border, System.Drawing.Color text)
        {
            BackColor = surface;
            titleLabel.BackColor = header;
            titleLabel.ForeColor = text;
            toolbar.BackColor = header;
            separator.BackColor = border;
            logTextBox.BackColor = surface;
            logTextBox.ForeColor = text;
        }

        public void AppendLog(LoggerEvent loggerEvent, string message)
        {
            logTextBox.AppendText($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{loggerEvent}] {message}{Environment.NewLine}");
            logTextBox.SelectionStart = logTextBox.TextLength;
            logTextBox.ScrollToCaret();
        }

    }
}
