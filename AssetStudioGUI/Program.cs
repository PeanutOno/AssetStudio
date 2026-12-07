using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AssetStudioGUI
{
    static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // 深浅主题在 UI 创建前确定：Win11 才有深色渲染，且不能在高对比度模式下使用
            Application.SetColorMode(GetColorMode(Properties.Settings.Default.colorMode));
            Application.Run(new AssetStudioGUIForm());
        }

        private static SystemColorMode GetColorMode(string value)
        {
            switch (value)
            {
                case "Dark": return SystemColorMode.Dark;
                case "Light": return SystemColorMode.Classic;
                default: return SystemColorMode.System;
            }
        }
    }
}
