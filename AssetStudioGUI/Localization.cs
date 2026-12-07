using System;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Linq;
using System.Windows.Forms;

namespace AssetStudioGUI
{
    internal static class Localization
    {
        private static readonly Dictionary<Control, string> controlTexts = new Dictionary<Control, string>();
        private static readonly Dictionary<ToolStripItem, string> itemTexts = new Dictionary<ToolStripItem, string>();
        private static readonly Dictionary<ToolStripItem, string> itemToolTips = new Dictionary<ToolStripItem, string>();
        private static readonly Dictionary<ColumnHeader, string> columnTexts = new Dictionary<ColumnHeader, string>();
        private static Dictionary<string, string> translations = new Dictionary<string, string>();
        public static string Language { get; private set; } = "en-US";

        public static void SetLanguage(string language)
        {
            var resourcePath = Path.Combine(AppContext.BaseDirectory, "Localization", language + ".json");
            if (!File.Exists(resourcePath))
            {
                language = "en-US";
                resourcePath = Path.Combine(AppContext.BaseDirectory, "Localization", language + ".json");
            }
            Language = language;
            translations = File.Exists(resourcePath)
                ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(resourcePath)) ?? new Dictionary<string, string>()
                : new Dictionary<string, string>();
            translations.Remove("__languageName");
        }

        public static IEnumerable<(string Code, string Name)> AvailableLanguages()
        {
            var directory = Path.Combine(AppContext.BaseDirectory, "Localization");
            if (!Directory.Exists(directory))
            {
                return new[] { ("en-US", "English") };
            }
            return Directory.GetFiles(directory, "*.json")
                .Select(path =>
                {
                    var code = Path.GetFileNameWithoutExtension(path);
                    using var document = JsonDocument.Parse(File.ReadAllText(path));
                    var name = document.RootElement.TryGetProperty("__languageName", out var value) ? value.GetString() : code;
                    return (Code: code, Name: name ?? code);
                })
                .OrderBy(language => language.Code)
                .ToArray();
        }

        public static string Text(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }
            return translations.TryGetValue(value, out var translation) ? translation : value;
        }

        public static string Format(string format, params object[] arguments)
        {
            return string.Format(CultureInfo.CurrentCulture, Text(format), arguments);
        }

        public static void Apply(Control control)
        {
            if (!controlTexts.TryGetValue(control, out var originalText))
            {
                originalText = control.Text;
                controlTexts.Add(control, originalText);
            }
            control.Text = Text(originalText);
            foreach (Control child in control.Controls)
            {
                Apply(child);
            }
            if (control is ListView list)
            {
                foreach (ColumnHeader column in list.Columns)
                {
                    if (!columnTexts.TryGetValue(column, out var originalColumnText))
                    {
                        originalColumnText = column.Text;
                        columnTexts.Add(column, originalColumnText);
                    }
                    column.Text = Text(originalColumnText);
                }
            }
            if (control.ContextMenuStrip != null)
            {
                Apply(control.ContextMenuStrip);
            }
        }

        public static void Apply(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items)
            {
                if (item is ToolStripMenuItem && item.Tag is AssetStudio.ClassIDType)
                {
                    continue;
                }
                if (!itemTexts.TryGetValue(item, out var originalText))
                {
                    originalText = item.Text;
                    itemTexts.Add(item, originalText);
                }
                item.Text = Text(originalText);
                if (!itemToolTips.TryGetValue(item, out var originalToolTip))
                {
                    originalToolTip = item.ToolTipText;
                    itemToolTips.Add(item, originalToolTip);
                }
                item.ToolTipText = Text(originalToolTip);
                if (item is ToolStripMenuItem menuItem)
                {
                    Apply(menuItem.DropDownItems);
                }
            }
        }
    }
}
