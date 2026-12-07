using AssetStudio;
using System;
using System.Windows.Forms;

namespace AssetStudioGUI
{
    class DebugLogControl : UserControl
    {
        private readonly RichTextBox logTextBox;

        public DebugLogControl()
        {
            Dock = DockStyle.Fill;

            var clearButton = new Button
            {
                Text = "Clear",
                Dock = DockStyle.Right,
                Width = 80
            };
            clearButton.Click += (sender, args) => logTextBox.Clear();

            var toolbar = new Panel { Dock = DockStyle.Top, Height = 32 };
            toolbar.Controls.Add(clearButton);

            logTextBox = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                WordWrap = false
            };

            Controls.Add(logTextBox);
            Controls.Add(toolbar);
        }

        public void AppendLog(LoggerEvent loggerEvent, string message)
        {
            logTextBox.AppendText($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{loggerEvent}] {message}{Environment.NewLine}");
            logTextBox.SelectionStart = logTextBox.TextLength;
            logTextBox.ScrollToCaret();
        }

    }
}
