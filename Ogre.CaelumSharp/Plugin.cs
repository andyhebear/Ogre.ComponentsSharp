#region Header

/*

Copyright(c) 2026 andyhebear.see https://github.com/andyhebear/Ogre.CsharpComponents
Original file header:

This file is part of Caelum.
See http://www.ogre3d.org/wiki/index.php/Caelum


 */

#endregion Header


namespace ogre.CaelumSharp
{
    #if RGiesecke_DllExport

    using System;
    using Mogre;
    using RGiesecke.DllExport;

    public class Plugin : Mogre.Plugin
    {
#region Fields

        private static Plugin instance;

#endregion Fields

#region Constructors

        private Plugin()
        {
        }

#endregion Constructors

#region Properties

#region Public Properties

        public override string Name
        {
            get
            {
                return "CaelumSharp";
            }
        }

#endregion Public Properties

#endregion Properties

#region Methods

#region Public Static Methods

        [DllExport("dllStartPlugin")]
        public static void dllStartPlugin()
        {
            if (instance == null)
            {
                instance = new Plugin();
            }

            Root.Singleton.InstallPlugin(instance);
        }

        [DllExport("dllStopPlugin")]
        public static void dllStopPlugin()
        {
            Root.Singleton.UninstallPlugin(instance);
            instance = null;
        }

#endregion Public Static Methods

#region Public Methods

        public override void Initialise()
        {
        }

        public override void Install()
        {
            LogManager.Singleton.LogMessage("CaelumSharp installed.");
            ResourceGroupManager.Singleton.ScriptParseStarted += this.ScriptParseStarted;
        }

        public override void Shutdown()
        {
        }

        public override void Uninstall()
        {
            CaelumSharp.CaelumScript.Singleton.Destroy();
            ResourceGroupManager.Singleton.ScriptParseStarted -= this.ScriptParseStarted;
            LogManager.Singleton.LogMessage("CaelumSharp uninstalled.");
        }

#endregion Public Methods

#region Private Methods

        private void ScriptParseStarted(string scriptName, out bool skipThisScript)
        {
            skipThisScript = false;

            if (scriptName.EndsWith(".os"))
            {
                CaelumSharp.CaelumScript.Singleton.LoadScript(scriptName);
                skipThisScript = true;
            }
        }

#endregion Private Methods

#endregion Methods
    }

#endif
}