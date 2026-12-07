using AssetStudio;
using System;

namespace AssetStudioGUI
{
    class GUILogger : ILogger
    {
        private Action<string> statusAction;
        private Action<LoggerEvent, string> logAction;

        public GUILogger(Action<string> statusAction, Action<LoggerEvent, string> logAction)
        {
            this.statusAction = statusAction;
            this.logAction = logAction;
        }

        public void Log(LoggerEvent loggerEvent, string message)
        {
            logAction(loggerEvent, message);
            if (loggerEvent != LoggerEvent.Error)
            {
                statusAction(message);
            }
        }
    }
}
