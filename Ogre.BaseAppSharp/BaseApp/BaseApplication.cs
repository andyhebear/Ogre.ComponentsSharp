

namespace ogre.BaseAppSharp
{
    using System;
    using System.Collections.Generic;
    using Mogre;
    using ogre.SdkTrayUISharp.MogreBites;

    //class ShutdownException : Exception { }
    /// <summary>
    /// ogre基础应用程序基类
    /// </summary>
    public abstract class BaseApplication : SdkTrayListener, IDisposable
    {
        public Root Root { get { return this.mRoot; } }
        public SceneManager SceneMgr { get { return this.mSceneMgr; } }
        public RenderWindow Window { get { return this.mWindow; } }
        public MoisManager Input { get { return this.mInput; } }
        //public MiyagiMgr MiyagiMgr { get { return this.mMiyagiMgr; } }
        public Camera Camera { get { return this.mCamera; } }
        public Viewport Viewport { get { return this.mViewport; } }

        private const string PLUGINS_CFG = "plugins.cfg";
        private const string RESOURCES_CFG = "resources.cfg";

        protected Root mRoot;
        protected SceneManager mSceneMgr;
        protected RenderWindow mWindow;
        protected MoisManager mInput;
        protected Camera mCamera;
        protected Viewport mViewport;
        protected bool mIsShutDownRequested = false;
        private int mRenderMode = 0;
        protected SdkTrayManager mTrayMgr;
        private ParamsPanel mPanel;

        //public bool OverlayVisibility { get { return this.mDebugOverlay.Visibility; } set { this.mDebugOverlay.Visibility = value; } }

        public void Go() {
            //#if !DEBUG
            try
            //#endif
            {
                if(!this.Setup()) { return; }
                this.mRoot.StartRendering();
                //this.Shutdown();
            }
#if !DEBUG
            catch (System.Runtime.InteropServices.SEHException e) {
                Console.WriteLine(e);
                LogManager.Singleton.LogMessage(LogMessageLevel.LML_CRITICAL, e.ToString());

                System.Windows.Forms.MessageBox.Show(
                "An Ogre error has occurred. Check the Ogre.log file for details", "Exception",
                System.Windows.Forms.MessageBoxButtons.OK,
                System.Windows.Forms.MessageBoxIcon.Error);
            }
            catch (Exception e) {
                Console.WriteLine(e);

                LogManager.Singleton.LogMessage(LogMessageLevel.LML_CRITICAL, e.ToString());

                System.Windows.Forms.MessageBox.Show(
                e.Message, "Error",
                System.Windows.Forms.MessageBoxButtons.OK,
                System.Windows.Forms.MessageBoxIcon.Error);
            }
#endif
            finally {
                try {
                    this.Shutdown();
                }
                catch(Exception e) {
                    Console.WriteLine(e);

                    LogManager.Singleton.LogMessage(LogMessageLevel.LML_CRITICAL, e.ToString());

                    System.Windows.Forms.MessageBox.Show(
                    e.Message, "Error",
                    System.Windows.Forms.MessageBoxButtons.OK,
                    System.Windows.Forms.MessageBoxIcon.Error);
                }
            }
        }
        /// <summary>
        /// 构建日志
        /// </summary>
        protected virtual void CreateLogManager() { }
        void setupResources() {
            // Load resource paths from config file
            var cf = new ConfigFile();
            cf.Load(RESOURCES_CFG, "\t:=", true);

            // Go through all sections & settings in the file
            var seci = cf.GetSectionIterator();
            while(seci.MoveNext()) {
                foreach(var pair in seci.Current) {
                    ResourceGroupManager.Singleton.AddResourceLocation(
                        pair.Value, pair.Key, seci.CurrentKey);
                }
            }

        }
        /// <summary>
        /// 创建合成器
        /// </summary>
        protected virtual void CreateCompositor() {
        }
        private bool Setup() {
            CreateLogManager();
            this.mRoot = new Root(PLUGINS_CFG);
            //mOverlaySystem = new Mogre.OverlaySystem();
            setupResources();
            if(!this.Configure(new IniFile("ogre.cfg")))
                return false;

            this.ChooseSceneManager();
            this.CreateCamera();
            this.CreateViewports();
            this.CreateCompositor();

            TextureManager.Singleton.DefaultNumMipmaps = 5;

            this.LoadResources();
            //
            this.mInput = new MoisManager();
            int windowHnd;
            this.mWindow.GetCustomAttribute("WINDOW", out windowHnd);
            this.mInput.Startup(windowHnd, this.mWindow.Width, this.mWindow.Height);
            //System.Windows.Forms.Control form = System.Windows.Forms.Form.FromHandle(new IntPtr(windowHnd));
            //form.MinimumSize = new System.Drawing.Size(800, 600);

            this.mTrayMgr = new SdkTrayManager("trayMgr", this.mWindow, this.mInput.Mouse, this);
            this.mTrayMgr.showFrameStats(TrayLocation.TL_BOTTOMLEFT);
            this.mTrayMgr.hideCursor();
            //this.mTrayMgr.hideFrameStats();
            //this.mTrayMgr.showFrameStats(TrayLocation.TL_BOTTOMLEFT);
            //this.mTrayMgr.showLogo(TrayLocation.TL_BOTTOMLEFT);
            //this.mTrayMgr.showOkDialog("context...", "this is a test");
            //this.mTrayMgr.showLoadingBar();


            this.mPanel = this.mTrayMgr.createParamsPanel(TrayLocation.TL_NONE, "DetailsPanel", 200, new string[] { "cam.pX", "cam.pY", "cam.pZ", "cam.oW", "cam.oX", "cam.oY", "cam.oZ", "Filtering", "Poly Mode" });
            this.mPanel.setParamValue(7, "Bilinear");
            this.mPanel.setParamValue(8, "Solid");
            this.mPanel.hide();
            MaterialManager.Singleton.SetDefaultTextureFiltering(TextureFilterOptions.TFO_NONE);
            //
            this.CreateScene();
            //
            this.mTrayMgr._HookMouseEvent();
            //
            this.AddFrameLstn(new RootLstn(RootLstn.TypeLstn.FrameRendering, this.OnFrameRendering));
            try {
                HookEvents();
            }
            catch(Exception e) {
                Console.WriteLine(e);
                LogManager.Singleton.LogMessage(LogMessageLevel.LML_CRITICAL, e.ToString());

                System.Windows.Forms.MessageBox.Show(
                e.Message, "Error",
                System.Windows.Forms.MessageBoxButtons.OK,
                System.Windows.Forms.MessageBoxIcon.Error);
            }
            return true;
        }
        /// <summary>
        /// 订阅事件
        /// </summary>
        protected virtual void HookEvents() {

        }
        /// <summary>
        /// 取消订阅事件
        /// </summary>
        protected virtual void UnHookEvents() {

        }
        // 只设置这个渲染系统确实有的配置项。不同版本的插件配置项不一样：1.6.5 的 D3D9 没有
        // FSAA、Resource Creation Policy、VSync Interval，对不存在的项调用 SetConfigOption 会抛异常。
        private static void SetOption(RenderSystem renderSys, string name, string value) {
            foreach(KeyValuePair<string, ConfigOption_NativePtr> pair in renderSys.GetConfigOptions()) {
                if(pair.Key == name) {
                    renderSys.SetConfigOption(name, value);
                    return;
                }
            }
        }

        private bool Configure(IniFile ogrecfg) {
            bool foundit = false;
            if(!ogrecfg.Load()) {
                System.Diagnostics.Debug.Assert(false, "ogre.cfg is not exist or format is wrong");
            }
            else {
                // 客户端目录里的定制版 Mogre.dll（8801280）没有 GetAvailableRenderers() 这个托管签名
                //（2026-12-15 实测：加载它后调用即 MissingMethodException），但有 GetRenderSystemByName
                //（水立方探针在客户端二进制上实测过）。所以按 ogre.cfg 里配置的名字直接取那一个渲染系统；
                // 名字没配对（取到 null）时跳过全部分支，走下面的 ShowConfigDialog 兜底，行为与原来一致
                string str = ogrecfg.ReadString("", "Render System", "Direct3D9 Rendering Subsystem");
                RenderSystem renderSys = this.mRoot.GetRenderSystemByName(str);
                if(renderSys != null) {
                    if(str == "OpenGL Rendering Subsystem") {
                        if(renderSys.Name == "OpenGL Rendering Subsystem") {
                            SetOption(renderSys, "Colour Depth", "32");//16
                            SetOption(renderSys, "Display Frequency", "N/A");//40
                            SetOption(renderSys, "FSAA", "0");
                            SetOption(renderSys, "Full Screen", "No");
                            SetOption(renderSys, "RTT Preferred Mode", "FBO");
                            SetOption(renderSys, "VSync", "No");
                            SetOption(renderSys, "VSync Interval", "1");
                            SetOption(renderSys, "Video Mode", "1024 x 768");
                            SetOption(renderSys, "sRGB Gamma Conversion", "No");

                            this.mRoot.RenderSystem = renderSys;
                            foundit = true;
                        }
                    }
                    else if(str == "Direct3D9 Rendering Subsystem") {
                        if(renderSys.Name == "Direct3D9 Rendering Subsystem") {
                            SetOption(renderSys, "Allow NVPerfHUD", "No");
                            //SetOption(renderSys, "Display Frequency", "60");                  
                            SetOption(renderSys, "FSAA", "0");
                            SetOption(renderSys, "Floating-point mode", "Fastest");
                            SetOption(renderSys, "Full Screen", "No");
                            //SetOption(renderSys, "RTT Preferred Mode", "FBO");
                            //SetOption(renderSys, "Rendering Device", "");
                            SetOption(renderSys, "Resource Creation Policy", "Create on all devices");
                            SetOption(renderSys, "VSync", "No");
                            SetOption(renderSys, "VSync Interval", "1");
                            SetOption(renderSys, "Video Mode", "800 x 600 @ 32-bit colour");
                            SetOption(renderSys, "sRGB Gamma Conversion", "No");

                            this.mRoot.RenderSystem = renderSys;
                            foundit = true;
                        }
                    }
                    else if(str == "Direct3D10 Rendering Subsystem") {
                        if(renderSys.Name == "Direct3D10 Rendering Subsystem") {
                            SetOption(renderSys, "Allow NVPerfHUD", "No");
                            //SetOption(renderSys, "Display Frequency", "60");                  
                            SetOption(renderSys, "FSAA", "0");
                            SetOption(renderSys, "Floating-point mode", "Fastest");
                            SetOption(renderSys, "Full Screen", "No");
                            //SetOption(renderSys, "RTT Preferred Mode", "FBO");
                            //SetOption(renderSys, "Rendering Device", "");
                            SetOption(renderSys, "Resource Creation Policy", "Create on all devices");
                            SetOption(renderSys, "VSync", "No");
                            SetOption(renderSys, "VSync Interval", "1");
                            SetOption(renderSys, "Video Mode", "800 x 600 @ 32-bit colour");
                            SetOption(renderSys, "sRGB Gamma Conversion", "No");

                            this.mRoot.RenderSystem = renderSys;
                            foundit = true;
                        }
                    }
                    else if(str == "Direct3D11 Rendering Subsystem") {
                        if(renderSys.Name == "Direct3D11 Rendering Subsystem") {
                            SetOption(renderSys, "Allow NVPerfHUD", "No");
                            //SetOption(renderSys, "Display Frequency", "60");                  
                            SetOption(renderSys, "FSAA", "0");
                            SetOption(renderSys, "Floating-point mode", "Fastest");
                            SetOption(renderSys, "Full Screen", "No");
                            //SetOption(renderSys, "RTT Preferred Mode", "FBO");
                            //SetOption(renderSys, "Rendering Device", "");
                            SetOption(renderSys, "Resource Creation Policy", "Create on all devices");
                            SetOption(renderSys, "VSync", "No");
                            SetOption(renderSys, "VSync Interval", "1");
                            SetOption(renderSys, "Video Mode", "800 x 600 @ 32-bit colour");
                            SetOption(renderSys, "sRGB Gamma Conversion", "No");
                            SetOption(renderSys, "Anti aliasing", "Level 2");
                            this.mRoot.RenderSystem = renderSys;
                            foundit = true;
                        }
                    }
                    else if(str == "Direct3D12 Rendering Subsystem") {
                        if(renderSys.Name == "Direct3D12 Rendering Subsystem") {
                            SetOption(renderSys, "Allow NVPerfHUD", "No");
                            //SetOption(renderSys, "Display Frequency", "60");                  
                            SetOption(renderSys, "FSAA", "0");
                            SetOption(renderSys, "Floating-point mode", "Fastest");
                            SetOption(renderSys, "Full Screen", "No");
                            //SetOption(renderSys, "RTT Preferred Mode", "FBO");
                            //SetOption(renderSys, "Rendering Device", "");
                            SetOption(renderSys, "Resource Creation Policy", "Create on all devices");
                            SetOption(renderSys, "VSync", "No");
                            SetOption(renderSys, "VSync Interval", "1");
                            SetOption(renderSys, "Video Mode", "800 x 600 @ 32-bit colour");
                            SetOption(renderSys, "sRGB Gamma Conversion", "No");
                            SetOption(renderSys, "Anti aliasing", "Level 2");
                            this.mRoot.RenderSystem = renderSys;
                            foundit = true;
                        }
                    }
                    //else {

                    //}

                }
            }


            if(!foundit) {
                //this.mRoot.RenderSystem = mRoot.GetAvailableRenderers()[0];
                //return; //we didn't find it... Raise exception?
                if(!this.mRoot.ShowConfigDialog()) { return false; }
            }
            //ConfigOptionMap com = RenderRoot.RenderSystem.GetConfigOptions();
            //using (System.IO.StreamWriter sw = new System.IO.StreamWriter("OgreConfigOption.txt")) {
            //    foreach (var v in com) {
            //        foreach (var val in v.Value.possibleValues) {
            //            sw.WriteLine(v.Key + "\t\t" + val);
            //        }
            //    }
            //}

            //检测审核配置项
            var ret = this.mRoot.RenderSystem.ValidateConfigOptions();
            this.mWindow = this.mRoot.Initialise(true, "Simple Mogre Form Window");
            return true;
            //RenderSystem renderSys = mRoot.GetRenderSystemByName("OpenGL Rendering Subsystem");
            //SetOption(renderSys, "Colour Depth", "16");
            //SetOption(renderSys, "Display Frequency", "40");
            //SetOption(renderSys, "FSAA", "0");
            //SetOption(renderSys, "Full Screen", "No");
            //SetOption(renderSys, "RTT Preferred Mode", "FBO");
            //SetOption(renderSys, "VSync", "Yes");
            //SetOption(renderSys, "VSync Interval", "1");
            //SetOption(renderSys, "Video Mode", "1024 x 768");
            //SetOption(renderSys, "sRGB Gamma Conversion", "No");

            //mRoot.RenderSystem = renderSys;
            //this.mWindow = this.mRoot.Initialise(true, "Simple Mogre Form Window");

            //return true;

            //if(!this.mRoot.ShowConfigDialog()) { return false; }
            //this.mWindow = this.mRoot.Initialise(true, "Simple Mogre Form Window");
            //return true;
        }

        protected virtual void ChooseSceneManager() {
            this.mSceneMgr = this.mRoot.CreateSceneManager(SceneType.ST_GENERIC);
        }

        protected virtual void CreateCamera() {
            this.mCamera = this.mSceneMgr.CreateCamera("MainCamera");
            this.mCamera.NearClipDistance = 0.1f;
            this.mCamera.FarClipDistance = 1000f;
            //
            // Position it at 500 in Z direction
            mCamera.SetPosition(0, 0, 80);
            // Look back along -Z
            mCamera.LookAt(new Vector3(0f, 0f, -300f));
            mCamera.NearClipDistance = (0.5f);

            mSceneMgr.ShadowFarDistance = (100.0f);
            //#if OGRE_VERSION < ((2 << 16) | (0 << 8) | 0)
            mSceneMgr.ShadowTechnique = (ShadowTechnique.SHADOWTYPE_TEXTURE_MODULATIVE);
            mSceneMgr.SetShadowTextureSize(1024);
            //#endif
            mSceneMgr.AmbientLight = new ColourValue(0.1f, 0.1f, 0.1f); //(ColourValue.Black);
            // Setup camera and light
            setCameraPosDefault();
        }

        private void setCameraPosDefault() {
            mCamera.SetPosition(0, 50, -50);
            mCamera.LookAt(0, 0, 0);
        }

        private void CreateViewports() {
            this.mViewport = this.mWindow.AddViewport(this.mCamera);
            this.mViewport.BackgroundColour = ColourValue.Black;
            this.mCamera.AspectRatio = (this.mViewport.ActualWidth / this.mViewport.ActualHeight);

        }

        protected abstract void CreateScene();

        protected abstract void Update(FrameEvent evt);

        private void LoadResources() {

            ResourceGroupManager.Singleton.InitialiseAllResourceGroups();
        }

        protected void ReloadAllTextures() { TextureManager.Singleton.ReloadAll(); }

        private void ProcessInput(FrameEvent evt) {
            this.mInput.Update();
            this.HandleInput(evt);
        }
        /// <summary>
        /// 处理按键鼠标
        /// </summary>
        /// <param name="evt"></param>
        protected virtual void HandleInput(FrameEvent evt) {
            if(mInput.WasKeyPressed(MOIS.KeyCode.KC_F11)) { this.CycleTextureFilteringMode(); }
            if(mInput.WasKeyPressed(MOIS.KeyCode.KC_F12)) { this.CyclePolygonMode(); }
            if(mInput.WasKeyPressed(MOIS.KeyCode.KC_F5)) { this.ReloadAllTextures(); }
            if(mInput.WasKeyPressed(MOIS.KeyCode.KC_SYSRQ)) { this.TakeScreenshot(); }
            if(mInput.WasKeyPressed(MOIS.KeyCode.KC_G)) { this.mPanel.show(); }
            if(mInput.WasKeyPressed(MOIS.KeyCode.KC_H)) { this.setCameraPosDefault(); }
            //
            if(mInput.WasKeyPressed(MOIS.KeyCode.KC_ESCAPE)) { this.Dispose(); }
        }
        protected void CycleTextureFilteringMode() {
            //MaterialManager.Singleton.SetDefaultTextureFiltering(TextureFilterOptions.TFO_NONE);
            string newVal;
            TextureFilterOptions tfo;
            uint aniso;

            switch(this.mPanel.getParamValue(7).ToUpper()[0]) {
                case 'B':
                    newVal = "Trilinear";
                    tfo = TextureFilterOptions.TFO_TRILINEAR;
                    aniso = 1;
                    break;
                case 'T':
                    newVal = "Anisotropic";
                    tfo = TextureFilterOptions.TFO_ANISOTROPIC;
                    aniso = 8;
                    break;
                case 'A':
                    newVal = "None";
                    tfo = TextureFilterOptions.TFO_NONE;
                    aniso = 1;
                    break;
                default:
                    newVal = "Bilinear";
                    tfo = TextureFilterOptions.TFO_BILINEAR;
                    aniso = 1;
                    break;
            }

            MaterialManager.Singleton.SetDefaultTextureFiltering(tfo);
            MaterialManager.Singleton.DefaultAnisotropy = aniso;
            this.mPanel.setParamValue(7, newVal);
        }

        protected void CyclePolygonMode() {
            this.mRenderMode = (this.mRenderMode + 1) % 3;
            switch(mRenderMode) {
                case 0: mCamera.PolygonMode = PolygonMode.PM_SOLID; break;
                case 1: mCamera.PolygonMode = PolygonMode.PM_WIREFRAME; break;
                case 2: mCamera.PolygonMode = PolygonMode.PM_POINTS; break;
            }
        }

        protected void TakeScreenshot() { mWindow.WriteContentsToTimestampedFile("screenshot", ".png"); }

        public void AddFrameLstn(RootLstn listener) { listener.AddListener(this.mRoot); }
        public void RemoveFrameLstn(RootLstn listener) { listener.RemoveListener(this.mRoot); }

        private bool OnFrameRendering(FrameEvent evt) {
            if(this.mWindow.IsClosed || this.mIsShutDownRequested) { return false; }
            try {
                this.ProcessInput(evt);
                this.Update(evt);
                this.mTrayMgr.frameRenderingQueued(evt);

                //this.mDebugOverlay.Update(evt.timeSinceLastFrame);
                return true;
            }
            catch(ShutdownException) {
                this.mIsShutDownRequested = true;
                return false;
            }
        }
        /// <summary>
        /// 关机退出
        /// </summary>
        protected virtual void Shutdown() {
            try {
                UnHookEvents();
            }
            catch(Exception e) {
                Console.WriteLine(e);
                LogManager.Singleton.LogMessage(LogMessageLevel.LML_CRITICAL, e.ToString());

                System.Windows.Forms.MessageBox.Show(
                e.Message, "Error",
                System.Windows.Forms.MessageBoxButtons.OK,
                System.Windows.Forms.MessageBoxIcon.Error);

            }
            try {
                OnDestory();
            }
            catch(Exception e) {
                LogManager.Singleton.LogMessage( LogMessageLevel.LML_CRITICAL,e.ToString());

                System.Windows.Forms.MessageBox.Show(
                e.Message, "Error",
                System.Windows.Forms.MessageBoxButtons.OK,
                System.Windows.Forms.MessageBoxIcon.Error);

            }
            LogManager.Singleton.LogMessage("[Shutdown] begin");
            if(mInput != null) {
                mInput.Shutdown();
                mInput = null;
            }
            LogManager.Singleton.LogMessage("[Shutdown] input done");
            if(this.mTrayMgr != null) {
                this.mTrayMgr.destroyAllWidgets();
                //this.mTrayMgr.closeDialog();
                //this.mTrayMgr.clearAllTrays();
                this.mTrayMgr = null;
            }
            LogManager.Singleton.LogMessage("[Shutdown] tray done");

            if(mRoot != null) {
                mRoot.Shutdown();
                // P9.3：GL 下必须禁止终结器线程 delete Root——包装对象交给 CLR 终结器后，
                // 进程退出阶段二次 OGRE Shutdown 时 GL 上下文已不存在，AV 0xC0000005
                //（实测 Root.Dispose 在 GL 的析构流程会卡死在 Material RM 注销，两种顺序均不可行，
                // 故只 Shutdown 并禁终结器，native 由进程退出统一回收，demo 测试设施可接受）
                GC.SuppressFinalize(mRoot);
            }
            LogManager.Singleton.LogMessage("[Shutdown] root.Shutdown done");
            mRoot = null;
            LogManager.Singleton.LogMessage("[Shutdown] all done");
        }
        /// <summary>
        /// 销毁资源
        /// </summary>
        protected abstract void OnDestory();

        #region IDisposable 成员
        /// <summary>
        /// 标记关机退出
        /// </summary>
        public override void Dispose() {
            mIsShutDownRequested = true;
        }

        #endregion
    }
}


