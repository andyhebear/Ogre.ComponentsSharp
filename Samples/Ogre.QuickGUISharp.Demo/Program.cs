using Mogre;
using System;
using System.Collections.Generic;

using System.Windows.Forms;

namespace Ogre.QuickGUISharp_Demo
{
    static class Program
    {
        //    /// <summary>
        //    /// 应用程序的主入口点。
        //    /// </summary>
        //    [STAThread]
        //    static void Main() {
        //        Application.EnableVisualStyles();
        //        Application.SetCompatibleTextRenderingDefault(false);
        //        Application.Run(new Form1());
        //    }

        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        [STAThread]
        static void Main(string[] args) {
            //Application.EnableVisualStyles();
            //Application.SetCompatibleTextRenderingDefault(false);
            //Application.Run(new Form1());
#if !DEBUG
            try {
#endif
                Demo_QuickGUISharp app = new Demo_QuickGUISharp();
                app.Go();

                //MogreForm mf = new MogreForm();
                //Demo_MogreProcedural app = new Demo_MogreProcedural(new System.Drawing.Point(30, 30), mf.Handle);
                //mf.OgreWindowSet(app);
                //mf.Show();
#if !DEBUG
            }
            catch(System.Runtime.InteropServices.SEHException) {
                // Check if it's an Ogre Exception
                if(OgreException.IsThrown)
                    ShowOgreException();
                else
                    throw;
            }
#endif
        }
        public static void ShowOgreException() {
            if(OgreException.IsThrown)
                System.Windows.Forms.MessageBox.Show(OgreException.LastException.FullDescription, "An exception has occured!", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error);
        }
    }
}
