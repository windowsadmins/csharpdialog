namespace csharpDialog.Core
{
    /// <summary>How a dialog is presented, and what the caller is told when it closes.</summary>
    public static class DialogLaunch
    {
        public enum Surface { Window, Console, Refused }

        /// <summary>
        /// A window is the default. The console menu has to be asked for, and neither is
        /// started when nobody could answer it.
        /// </summary>
        public static Surface Choose(DialogConfiguration configuration, bool userInteractive, bool inputRedirected)
        {
            var metadata = configuration.Metadata;
            if (configuration.EnableCommandFile ||
                metadata.ContainsKey("FullscreenMode") || metadata.ContainsKey("KioskMode") ||
                metadata.ContainsKey("FirstRunMode") || metadata.ContainsKey("WindowMode"))
            {
                return Surface.Window;
            }

            if (metadata.ContainsKey("InteractiveMode"))
                return inputRedirected ? Surface.Refused : Surface.Console;

            return userInteractive ? Surface.Window : Surface.Refused;
        }

        /// <summary>0 for button 1 or OK, 2 for button 2, 1 for anything else.</summary>
        public static int ExitCodeFor(string? buttonPressed) => buttonPressed switch
        {
            "ok" or "button1" => 0,
            "button2" => 2,
            _ => 1
        };
    }
}
