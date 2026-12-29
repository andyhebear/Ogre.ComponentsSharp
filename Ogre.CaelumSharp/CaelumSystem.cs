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
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;

    using Math = System.Math;

    using Mogre;

    public class CaelumSystem : IDisposable
    {
        #region Fields

        public const string DefaultSkyGradientsImage = "EarthClearSky2.png";
        public const string DefaultSunColoursImage = "SunGradient.png";
        public const string ResourceGroupName = "Caelum";

        private List<Viewport> attachedViewports = new List<Viewport>();

        /// Caelum scene node for camera-bound elements (most).
        private SceneNode caelumCameraNode;

        /// Caelum scene node for ground-bound elements (only clouds currently).
        private SceneNode caelumGroundNode;

        /// Cleanup requested flag.
        private bool cleanup;
        private DepthComposer depthComposer;

        /// Flag to indicate if Caelum manages standard Ogre.Scene fog.
        private bool manageSceneFog;

        /// Root of the Ogre engine.
        private Root ogreRoot;
        private PrecipitationController precipitationController;

        /// Scene manager.
        private SceneManager sceneMgr;

        /// The sky gradients image (for lookups).
        private Image skyGradientsImage;

        /// The sun gradients image (for lookups).
        private Image sunColoursImage;

        // References to sub-components
        private UniversalClock universalClock;

        #endregion Fields

        #region Constructors

        public CaelumSystem(Root root, SceneManager sceneMgr, CaelumComponent componentsToCreate)
        {
            this.ogreRoot = root;
            this.sceneMgr = sceneMgr;

            LogManager.Singleton.LogMessage("Caelum: Initialising Caelum system...");

            string uniqueId = this.GetHashCode().ToString();

            // TODO plugin
            /*
                    if (!CaelumPlugin.getSingletonPtr ()) {
                     LogManager.getSingleton().logMessage ("Caelum: Plugin not installed; installing now.");
                     new CaelumPlugin ();
                     CaelumPlugin.getSingletonPtr ().install ();
                    CaelumPlugin.getSingletonPtr ().initialise ();
                  }
             */

            this.caelumCameraNode = this.sceneMgr.RootSceneNode.CreateChildSceneNode("Caelum/CameraNode/" + uniqueId);
            this.caelumGroundNode = this.sceneMgr.RootSceneNode.CreateChildSceneNode("Caelum/GroundNode/" + uniqueId);
            this.universalClock = new UniversalClock();

            // If the "Caelum" resource group does not exist; create it.
            // This resource group is never released; which may be bad.
            // What does ogre do for it's own runtime resources?
            StringVector groups = ResourceGroupManager.Singleton.GetResourceGroups();
            bool found = false;
            foreach (string s in groups)
            {
                if (s == CaelumSystem.ResourceGroupName)
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                LogManager.Singleton.LogMessage(
                    "Caelum: Creating required internal resource group \'" + CaelumSystem.ResourceGroupName + "\'");
                ResourceGroupManager.Singleton.CreateResourceGroup(CaelumSystem.ResourceGroupName);
            }

            // Autoconfigure. Calls clear first to set defaults.
            this.AutoConfigure(componentsToCreate);
        }

        #endregion Constructors

        #region Enumerations

        [Flags]
        public enum CaelumComponent
        {
            SkyDome        = 1 << 1,
            Moon           = 1 << 3,
            Sun            = 1 << 4,
            ImageStarfield = 1 << 5,
            PointStarfield = 1 << 6,
            Clouds         = 1 << 7,
            Precipitation  = 1 << 8,
            ScreenSpaceFog = 1 << 9,

            // This has nasty dependencies on materials.
            GroundFog      = 1 << (16 + 0),

            // Groups
            None           = 0,
            Default        = 0
                | SkyDome
                | Moon
                | Sun
                | PointStarfield
                | Clouds,

            All            = 0
                | Default
                | Precipitation
                | ScreenSpaceFog
                | GroundFog,
        }

        #endregion Enumerations

        #region Properties

        #region Public Properties

        /// Automatically attach compositors to viewports
        public bool AutoAttachViewportsToComponents
        {
            get; set;
        }

        /// Automatically move the camera node.
        public bool AutoMoveCameraNode
        {
            get; set;
        }

        /// Automatically call this.notifyCameraChanged.
        public bool AutoNotifyCameraChanged
        {
            get; set;
        }

        /// Automatically set the viewport colour to black.
        public bool AutoViewportBackground
        {
            get; set;
        }

        public CloudSystem CloudSystem
        {
            get; set;
        }

        public DepthComposer DepthComposer
        {
            get
            {
                return this.depthComposer;
            }

            set
            {
                this.depthComposer = value;
                if (this.AutoAttachViewportsToComponents && value != null)
                {
                    foreach (Viewport vp in this.attachedViewports)
                    {
                        value.CreateViewportInstance(vp);
                    }
                }
            }
        }

        public bool EnsureSingleLightSource
        {
            get; set;
        }

        public bool EnsureSingleShadowSource
        {
            get; set;
        }

        public ColourValue GlobalFogColourMultiplier
        {
            get; set;
        }

        public float GlobalFogDensityMultiplier
        {
            get; set;
        }

        public GroundFog GroundFog
        {
            get; set;
        }

        public ColourValue GroundFogColourMultiplier
        {
            get; set;
        }

        public float GroundFogDensityMultiplier
        {
            get; set;
        }

        public ImageStarfield ImageStarfield
        {
            get; set;
        }

        public double JulianDay
        {
            get
            {
                return this.universalClock.JulianDay;
            }

            set
            {
                this.universalClock.JulianDay = value;
            }
        }

        public bool ManageAmbientLight
        {
            get; set;
        }

        public bool ManageSceneFog
        {
            get
            {
                return this.manageSceneFog;
            }

            set
            {
                this.manageSceneFog = value;

                // Prevent having some stale values around.
                if (!value)
                {
                    this.sceneMgr.SetFog(FogMode.FOG_NONE, ColourValue.White, 0);
                }
            }
        }

        public ColourValue MinimumAmbientLight
        {
            get; set;
        }

        public Moon Moon
        {
            get; set;
        }

        /// Observer Latitude (on the earth).
        public Degree ObserverLatitude
        {
            get; set;
        }

        /// Observer Longitude (on the earth).
        public Degree ObserverLongitude
        {
            get; set;
        }

        public PointStarfield PointStarfield
        {
            get; set;
        }

        public PrecipitationController PrecipitationController
        {
            get
            {
                return this.precipitationController;
            }

            set
            {
                if (this.precipitationController == value)
                {
                    return;
                }

                // Detach old
                if (this.AutoAttachViewportsToComponents && this.precipitationController != null)
                {
                    foreach (Viewport vp in this.attachedViewports)
                    {
                        this.precipitationController.DestroyViewportInstance(vp);
                    }
                }

                // Attach new.
                if (this.AutoAttachViewportsToComponents && value != null)
                {
                    foreach (Viewport vp in this.attachedViewports)
                    {
                        value.CreateViewportInstance(vp);
                    }
                }

                this.precipitationController = value;
            }
        }

        public ColourValue SceneFogColourMultiplier
        {
            get; set;
        }

        public float SceneFogDensityMultiplier
        {
            get; set;
        }

        public SkyDome SkyDome
        {
            get; set;
        }

        public BaseSkyLight Sun
        {
            get; set;
        }

        public float TimeScale
        {
            get
            {
                return this.universalClock.TimeScale;
            }

            set
            {
                this.universalClock.TimeScale = value;
            }
        }

        #endregion Public Properties

        #endregion Properties

        #region Methods

        #region Public Static Methods

        public static CaelumSystem FromScript(Root root, SceneManager sceneMgr, string scriptName)
        {
            CaelumSystem retValue = new CaelumSystem(root, sceneMgr, CaelumComponent.None);
            CaelumScript.Singleton.LoadCaelumSystemFromScript(retValue, scriptName);
            return retValue;
        }

        #endregion Public Static Methods

        #region Public Methods

        public void AttachViewport(Viewport vp)
        {
            if (!this.attachedViewports.Contains(vp))
            {
                this.AttachViewportImpl(vp);
                this.attachedViewports.Add(vp);
            }
        }

        public void AutoConfigure(CaelumComponent componentsToCreate)
        {
            // Clear everything; revert to default.
            this.Clear();

            if (componentsToCreate == 0)
            {
                // Nothing to do. Don't print junk if not creating anything.
                return;
            }

            LogManager.Singleton.LogMessage("Caelum: Creating caelum sub-components.");

            // Init skydome
            if (this.IsFlagSet(componentsToCreate, CaelumComponent.SkyDome))
            {
                try
                {
                    this.SkyDome = new SkyDome(this.sceneMgr, this.GetCaelumCameraNode());
                }
                catch
                {
                    LogManager.Singleton.LogMessage("Caelum: Failed to initialize skydome");
                }
            }

            // Init sun
            if (this.IsFlagSet(componentsToCreate, CaelumComponent.Sun))
            {
                try
                {
                    this.Sun = new SpriteSun(this.sceneMgr, this.GetCaelumCameraNode());
                    this.Sun.AmbientMultiplier = new ColourValue(0.5f, 0.5f, 0.5f);
                    this.Sun.DiffuseMultiplier = new ColourValue(3, 3, 2.7f);
                    this.Sun.SpecularMultiplier = new ColourValue(5, 5, 5);

                    this.Sun.AutoDisable = true;
                    this.Sun.AutoDisableThreshold = 0.05f;
                }
                catch
                {
                    LogManager.Singleton.LogMessage("Caelum: Failed to initialize sun");
                }
            }

            // Init moon
            if (this.IsFlagSet(componentsToCreate, CaelumComponent.Moon))
            {
                try
                {
                    this.Moon = new Moon(this.sceneMgr, this.GetCaelumCameraNode());
                    this.Moon.AutoDisable = true;
                    this.Moon.AutoDisableThreshold = 0.05f;
                }
                catch
                {
                    LogManager.Singleton.LogMessage("Caelum: Failed to initialize moon");
                }
            }

            if (this.IsFlagSet(componentsToCreate, CaelumComponent.ImageStarfield))
            {
                try
                {
                    this.ImageStarfield = new ImageStarfield(this.sceneMgr, this.GetCaelumCameraNode());
                }
                catch
                {
                    LogManager.Singleton.LogMessage("Caelum: Failed to initialize the old image starfield");
                }
            }

            if (this.IsFlagSet(componentsToCreate, CaelumComponent.PointStarfield))
            {
                try
                {
                    this.PointStarfield = new PointStarfield(this.sceneMgr, this.GetCaelumCameraNode());
                }
                catch
                {
                    LogManager.Singleton.LogMessage("Caelum: Failed to initialize starfield");
                }
            }

            if (this.IsFlagSet(componentsToCreate, CaelumComponent.GroundFog))
            {
                try
                {
                    this.GroundFog = new GroundFog(this.sceneMgr, this.GetCaelumCameraNode());
                }
                catch
                {
                    LogManager.Singleton.LogMessage("Caelum: Failed to initialize ground fog");
                }
            }

            if (this.IsFlagSet(componentsToCreate, CaelumComponent.Clouds))
            {
                try
                {
                    this.CloudSystem = new CloudSystem(this.sceneMgr, this.GetCaelumGroundNode());
                    this.CloudSystem.CreateLayerAtHeight(3000);
                    this.CloudSystem.GetLayer(0).CloudCover = 0.3f;
                }
                catch
                {
                    LogManager.Singleton.LogMessage("Caelum: Failed to initialize clouds");
                }
            }

            if (this.IsFlagSet(componentsToCreate, CaelumComponent.Precipitation))
            {
                try
                {
                    this.PrecipitationController = new PrecipitationController(this.sceneMgr);
                }
                catch
                {
                    LogManager.Singleton.LogMessage("Caelum: Failed to initialize precipitation");
                }
            }

            if (this.IsFlagSet(componentsToCreate, CaelumComponent.ScreenSpaceFog))
            {
                try
                {
                    this.DepthComposer = new DepthComposer(this.sceneMgr);
                }
                catch
                {
                    LogManager.Singleton.LogMessage("Caelum: Failed to initialize screen space fog");
                }
            }

            LogManager.Singleton.LogMessage("Caelum: DONE initializing");
        }

        public void Clear()
        {
            // Destroy all subcomponents first.
            this.DestroySubcomponents(false);

            // Some "magical" behaviour.
            this.AutoMoveCameraNode = true;
            this.AutoNotifyCameraChanged = true;
            this.AutoAttachViewportsToComponents = true;
            this.AutoViewportBackground = true;

            // Default lookups.
            this.SetSkyGradientsImage(DefaultSkyGradientsImage);
            this.SetSunColoursImage(DefaultSunColoursImage);

            // Fog defaults.
            this.ManageSceneFog = true;
            this.GlobalFogDensityMultiplier = 1;
            this.GlobalFogColourMultiplier = new ColourValue(1.0f, 1.0f, 1.0f, 1.0f);
            this.SceneFogDensityMultiplier = 1;
            this.SceneFogColourMultiplier = new ColourValue(0.7f, 0.7f, 0.7f, 0.7f);
            this.GroundFogDensityMultiplier = 1;
            this.GroundFogColourMultiplier = new ColourValue(1.0f, 1.0f, 1.0f, 1.0f);

            // Ambient lighting.
            this.ManageAmbientLight = true;
            this.MinimumAmbientLight  = new ColourValue(0.1f, 0.1f, 0.3f);

            // Observer time & position. J2000 is midday.
            this.ObserverLatitude = new Degree(45);
            this.ObserverLongitude = new Degree(0);
            this.universalClock.JulianDay = Astronomy.J2000;
        }

        public void DetachAllViewports()
        {
            foreach (Viewport vp in this.attachedViewports)
            {
                this.DetachViewportImpl(vp);
            }

            this.attachedViewports.Clear();
        }

        public void DetachViewport(Viewport vp)
        {
            if (this.attachedViewports.Contains(vp))
            {
                this.DetachViewportImpl(vp);
                this.attachedViewports.Remove(vp);
            }
        }

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        public void ForceSubcomponentQueryFlags(uint flags)
        {
            if (this.SkyDome != null)
            {
                this.SkyDome.QueryFlags = flags;
            }

            if (this.Sun != null)
            {
                this.Sun.QueryFlags = flags;
            }

            if (this.Moon != null)
            {
                this.Moon.QueryFlags = flags;
            }

            if (this.ImageStarfield != null)
            {
                this.ImageStarfield.QueryFlags = flags;
            }

            if (this.PointStarfield != null)
            {
                this.PointStarfield.QueryFlags = flags;
            }

            if (this.GroundFog != null)
            {
                this.GroundFog.QueryFlags = flags;
            }

            if (this.CloudSystem != null)
            {
                this.CloudSystem.ForceLayerQueryFlags(flags);
            }
        }

        public void ForceSubcomponentVisibilityFlags(uint flags)
        {
            if (this.SkyDome != null)
            {
                this.SkyDome.VisibilityFlags = flags;
            }

            if (this.Sun != null)
            {
                this.Sun.VisibilityFlags = flags;
            }

            if (this.Moon != null)
            {
                this.Moon.VisibilityFlags = flags;
            }

            if (this.ImageStarfield != null)
            {
                this.ImageStarfield.VisibilityFlags = flags;
            }

            if (this.PointStarfield != null)
            {
                this.PointStarfield.VisibilityFlags = flags;
            }

            if (this.GroundFog != null)
            {
                this.GroundFog.VisibilityFlags = flags;
            }

            if (this.CloudSystem != null)
            {
                this.CloudSystem.ForceLayerVisibilityFlags(flags);
            }
        }

        public bool FrameStarted(FrameEvent e)
        {
            if (this.cleanup)
            {
                // Delayed destruction.
                this.ogreRoot.FrameStarted -= this.FrameStarted;

                return true;
            }

            this.UpdateSubcomponents(e.timeSinceLastFrame);

            return true;
        }

        public List<Viewport> GetAttachedViewportSet()
        {
            return this.attachedViewports;
        }

        public SceneNode GetCaelumCameraNode()
        {
            return this.caelumCameraNode;
        }

        public SceneNode GetCaelumGroundNode()
        {
            return this.caelumGroundNode;
        }

        public ColourValue GetFogColour(double time, Vector3 sunDir)
        {
            if (this.skyGradientsImage == null)
            {
                return ColourValue.Black;
            }

            float elevation = (sunDir.DotProduct(Vector3.UNIT_Y) * 0.5f) + 0.5f;
            ColourValue col = InternalUtilities.GetInterpolatedColour(elevation, 1, this.skyGradientsImage, false);
            return col;
        }

        public float GetFogDensity(double time, Vector3 sunDir)
        {
            if (this.skyGradientsImage == null)
            {
                return 0;
            }

            float elevation = (sunDir.DotProduct(Vector3.UNIT_Y) * 0.5f) + 0.5f;
            ColourValue col = InternalUtilities.GetInterpolatedColour(elevation, 1, this.skyGradientsImage, false);
            return col.a;
        }

        public ColourValue GetMoonBodyColour()
        {
            return ColourValue.White;
        }

        public Vector3 GetMoonDirection(double jday)
        {
            Degree azimuth, altitude;
            Astronomy.GetHorizontalMoonPosition(jday, this.ObserverLongitude, this.ObserverLatitude, out azimuth, out altitude);

            Vector3 res = this.MakeDirection(azimuth, altitude);

            return res;
        }

        public ColourValue GetMoonLightColour(Vector3 moonDir)
        {
            if (this.skyGradientsImage == null)
            {
                return ColourValue.Blue;
            }

            // Scaled version of getSunLightColor
            float elevation = (moonDir.DotProduct(Vector3.UNIT_Y) * 0.5f) + 0.5f;
            ColourValue col = InternalUtilities.GetInterpolatedColour(elevation, elevation, this.skyGradientsImage, false);
            float val = (col.r + col.g + col.b) / 3;
            col = new ColourValue(val / 2.5f, val / 2.5f, val / 2.5f, 1);

            return col;
        }

        public double GetMoonPhase(double jday)
        {
            // Calculates julian days since January 22, 2008 13:36 (full moon)
            // and divides by the time between lunations (synodic month)
            double t = (jday - 2454488.0665) / 29.531026;

            t = Math.Abs(t % 1);
            return -Math.Abs((-4 * t) + 2) + 2;
        }

        public SceneManager GetSceneMgr()
        {
            return this.sceneMgr;
        }

        public Vector3 GetSunDirection(double jday)
        {
            Degree azimuth;
            Degree altitude;
            Astronomy.GetHorizontalSunPosition(jday, this.ObserverLongitude, this.ObserverLatitude, out azimuth, out altitude);
            Vector3 res = this.MakeDirection(azimuth, altitude);
            return res;
        }

        public ColourValue GetSunLightColour(double time, Vector3 sunDir)
        {
            if (this.skyGradientsImage == null)
            {
                // Environment.Exit(-1);
                return ColourValue.White;
            }

            float elevation = (sunDir.DotProduct(Vector3.UNIT_Y) * 0.5f) + 0.5f;

            // Hack: return averaged sky colours.
            // Don't use an alpha value for lights, this can cause nasty problems.
            ColourValue col = InternalUtilities.GetInterpolatedColour(elevation, elevation, this.skyGradientsImage, false);
            float val = (col.r + col.g + col.b) / 3;
            col = new ColourValue(val, val, val, 1);
            return col;
        }

        public ColourValue GetSunSphereColour(double time, Vector3 sunDir)
        {
            if (this.sunColoursImage == null)
            {
                return ColourValue.White;
            }

            float elevation = sunDir.DotProduct(Vector3.UNIT_Y);
            elevation = (elevation * 2) + 0.4f;
            return InternalUtilities.GetInterpolatedColour(elevation, 1, this.sunColoursImage, false);
        }

        public UniversalClock GetUniversalClock()
        {
            return this.universalClock;
        }

        public bool IsViewportAttached(Viewport vp)
        {
            return this.attachedViewports.Contains(vp);
        }

        public Vector3 MakeDirection(
            Degree azimuth, Degree altitude)
        {
            Vector3 res;
            res.z = -Mogre.Math.Cos(azimuth) * Mogre.Math.Cos(altitude);  // North
            res.x = Mogre.Math.Sin(azimuth) * Mogre.Math.Cos(altitude);  // East
            res.y = -Mogre.Math.Sin(altitude); // Zenith
            return res;
        }

        public void NotifyCameraChanged(Camera cam)
        {
            // Move camera node.
            if (this.AutoMoveCameraNode)
            {
                this.caelumCameraNode.Position = cam.DerivedPosition;
                this.caelumCameraNode.NeedUpdate();
            }

            if (this.SkyDome != null)
            {
                this.SkyDome.NotifyCameraChanged(cam);
            }

            if (this.Sun != null)
            {
                this.Sun.NotifyCameraChanged(cam);
            }

            if (this.Moon != null)
            {
                this.Moon.NotifyCameraChanged(cam);
            }

            if (this.ImageStarfield != null)
            {
                this.ImageStarfield.NotifyCameraChanged(cam);
            }

            if (this.PointStarfield != null)
            {
                this.PointStarfield.NotifyCameraChanged(cam);
            }

            if (this.GroundFog != null)
            {
                this.GroundFog.NotifyCameraChanged(cam);
            }
        }

        public void PreViewportUpdate(RenderTargetViewportEvent_NativePtr e)
        {
            Viewport viewport = e.source;
            Camera camera = viewport.Camera;

            if (this.AutoViewportBackground)
            {
                viewport.BackgroundColour = ColourValue.Black;
            }

            if (this.AutoNotifyCameraChanged)
            {
                this.NotifyCameraChanged(camera);
            }
        }

        public void SetSkyGradientsImage(string filename)
        {
            this.skyGradientsImage = new Image();
            this.skyGradientsImage.Load(filename, CaelumSystem.ResourceGroupName);
        }

        public void SetSunColoursImage(string filename)
        {
            this.sunColoursImage = new Image();
            this.sunColoursImage.Load(filename, CaelumSystem.ResourceGroupName);
        }

        public void Shutdown(bool cleanup)
        {
            LogManager.Singleton.LogMessage("Caelum: Shutting down Caelum system...");

            if (cleanup)
            {
                this.ogreRoot.FrameStarted -= this.FrameStarted;
                this.Dispose(true);
            }
            else
            {
                this.DestroySubcomponents(true);

                // We'll delete later. Make sure we're registered as a frame listener, or we'd leak.
                this.ogreRoot.FrameStarted += this.FrameStarted;
                this.cleanup = true;
            }
        }

        public void UpdateSubcomponents(float timeSinceLastFrame)
        {
            /*
            LogManager.getSingleton().getDefaultLog().logMessage(
                "updateSubcomponents: " +
                StringConverter.toString (timeSinceLastFrame, 10));
             */

            this.universalClock.Update(timeSinceLastFrame);

            // Timing variables
            double julDay = this.universalClock.JulianDay;
            double relDayTime = julDay % 1;
            double secondDiff = timeSinceLastFrame * this.universalClock.TimeScale;

            // Get astronomical parameters.
            Vector3 sunDir = this.GetSunDirection(julDay);
            Vector3 moonDir = this.GetMoonDirection(julDay);
            double moonPhase = this.GetMoonPhase(julDay);

            // Get parameters from sky colour model.
            float fogDensity = this.GetFogDensity(relDayTime, sunDir);
            ColourValue fogColour = this.GetFogColour(relDayTime, sunDir);
            ColourValue sunLightColour = this.GetSunLightColour(relDayTime, sunDir);
            ColourValue sunSphereColour = this.GetSunSphereColour(relDayTime, sunDir);
            ColourValue moonLightColour = this.GetMoonLightColour(moonDir);
            ColourValue moonBodyColour = this.GetMoonBodyColour();

            fogDensity *= this.GlobalFogDensityMultiplier;
            fogColour = fogColour * this.GlobalFogColourMultiplier;

            // Update image starfield
            if (this.ImageStarfield != null)
            {
                this.ImageStarfield.Update(relDayTime);
                this.ImageStarfield.Inclination = -this.ObserverLatitude;
            }

            // Update point starfield
            if (this.PointStarfield != null)
            {
                this.PointStarfield.ObserverLatitude = this.ObserverLatitude;
                this.PointStarfield.ObserverLongitude = this.ObserverLongitude;
                this.PointStarfield.Update(relDayTime);
            }

            // Update skydome.
            if (this.SkyDome != null)
            {
                this.SkyDome.SunDirection = sunDir;
                this.SkyDome.HazeColour = fogColour * this.SceneFogColourMultiplier;
            }

            // Update scene fog.
            if (this.ManageSceneFog)
            {
                this.sceneMgr.SetFog(FogMode.FOG_EXP2, fogColour * this.SceneFogColourMultiplier, fogDensity * this.SceneFogDensityMultiplier);
            }

            // Update ground fog.
            if (this.GroundFog != null)
            {
                this.GroundFog.Colour = fogColour * this.GroundFogColourMultiplier;
                this.GroundFog.Density = fogDensity * this.GroundFogDensityMultiplier;
            }

            // Update sun
            if (this.Sun != null)
            {
                this.Sun.Update(sunDir, sunLightColour, sunSphereColour);
            }

            // Update moon.
            if (this.Moon != null)
            {
                this.Moon.Update(moonDir, moonLightColour, moonBodyColour);
                this.Moon.SetPhase(moonPhase);
            }

            // Update clouds
            if (this.CloudSystem != null)
            {
                this.CloudSystem.Update(
                    secondDiff, sunDir, sunLightColour, fogColour, sunSphereColour);
            }

            // Update precipitation
            if (this.PrecipitationController != null)
            {
                this.PrecipitationController.Update(secondDiff, fogColour);
            }

            // Update screen space fog
            if (this.DepthComposer != null)
            {
                this.DepthComposer.Update();
                this.DepthComposer.SunDirection = sunDir;
                this.DepthComposer.HazeColour = fogColour;
                this.DepthComposer.GroundFogColour = fogColour * this.GroundFogColourMultiplier;
                this.DepthComposer.GroundFogDensity = fogDensity * this.GroundFogDensityMultiplier;
            }

            // Update ambient lighting.
            if (this.ManageAmbientLight)
            {
                ColourValue ambient = ColourValue.Black;
                if (this.Moon != null)
                {
                    ambient += this.Moon.LightColour * this.Moon.AmbientMultiplier;
                }

                if (this.Sun != null)
                {
                    ambient += this.Sun.LightColour * this.Sun.AmbientMultiplier;
                }

                ambient.r = Math.Max(ambient.r, this.MinimumAmbientLight.r);
                ambient.g = Math.Max(ambient.g, this.MinimumAmbientLight.g);
                ambient.b = Math.Max(ambient.b, this.MinimumAmbientLight.b);
                ambient.a = Math.Max(ambient.a, this.MinimumAmbientLight.a);

                this.sceneMgr.AmbientLight = ambient;
            }

            if (this.Sun != null && this.Moon != null)
            {
                float moonBrightness = moonLightColour.r + moonLightColour.g + moonLightColour.b + moonLightColour.a;
                float sunBrightness = sunLightColour.r + sunLightColour.g + sunLightColour.b + sunLightColour.a;
                bool sunBrighterThanMoon = sunBrightness > moonBrightness;

                if (this.EnsureSingleLightSource)
                {
                    this.Moon.ForceDisable = sunBrighterThanMoon;
                    this.Sun.ForceDisable = !sunBrighterThanMoon;
                }

                if (this.EnsureSingleShadowSource)
                {
                    this.Moon.MainLight.CastShadows = !sunBrighterThanMoon;
                    this.Sun.MainLight.CastShadows = sunBrighterThanMoon;
                }
            }
        }

        #endregion Public Methods

        #region Protected Methods

        protected void AttachViewportImpl(Viewport vp)
        {
            LogManager.Singleton.DefaultLog.LogMessage("CaelumSystem: Attached to viewport " + vp.ToString() + " render target " + vp.Target.Name);

            if (this.AutoAttachViewportsToComponents)
            {
                if (this.PrecipitationController != null)
                {
                    this.PrecipitationController.CreateViewportInstance(vp);
                }

                if (this.DepthComposer != null)
                {
                    this.DepthComposer.CreateViewportInstance(vp);
                }
            }
        }

        protected void DetachViewportImpl(Viewport vp)
        {
            LogManager.Singleton.DefaultLog.LogMessage(
                "CaelumSystem: Detached from " +
                " viewport " + vp.ToString() +
                " render target " + vp.Target.Name);

            if (this.AutoAttachViewportsToComponents)
            {
                if (this.PrecipitationController != null)
                {
                    this.PrecipitationController.DestroyViewportInstance(vp);
                }

                if (this.DepthComposer != null)
                {
                    this.DepthComposer.DestroyViewportInstance(vp);
                }
            }
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                this.DestroySubcomponents(true);
                LogManager.Singleton.LogMessage("Caelum: CaelumSystem destroyed.");
            }
        }

        #endregion Protected Methods

        #region Private Methods

        private void DestroySubcomponents(bool destroyEverything)
        {
            // Destroy sub-components
            if (this.SkyDome != null)
            {
                this.SkyDome.Dispose();
                this.SkyDome = null;
            }

            if (this.Sun != null)
            {
                this.Sun.Dispose();
                this.Sun = null;
            }

            if (this.ImageStarfield != null)
            {
                this.ImageStarfield.Dispose();
                this.ImageStarfield = null;
            }

            if (this.PointStarfield != null)
            {
                this.PointStarfield.Dispose();
                this.PointStarfield = null;
            }

            if (this.CloudSystem != null)
            {
                this.CloudSystem.Dispose();
                this.CloudSystem = null;
            }

            if (this.PrecipitationController != null)
            {
                this.PrecipitationController.Dispose();
                this.PrecipitationController = null;
            }

            if (this.DepthComposer != null)
            {
                this.DepthComposer.Dispose();
                this.DepthComposer = null;
            }

            if (this.GroundFog != null)
            {
                this.GroundFog.Dispose();
                this.GroundFog = null;
            }

            if (this.Moon != null)
            {
                this.Moon.Dispose();
                this.Moon = null;
            }

            if (this.skyGradientsImage != null)
            {
                this.skyGradientsImage.Dispose();
                this.skyGradientsImage = null;
            }

            if (this.skyGradientsImage != null)
            {
                this.sunColoursImage.Dispose();
                this.sunColoursImage = null;
            }

            // These things can't be rebuilt.
            if (destroyEverything)
            {
                LogManager.Singleton.LogMessage("Caelum: Delete UniversalClock");
                this.universalClock = null;
                this.caelumCameraNode = null;
                this.caelumGroundNode = null;
            }
        }

        private bool IsFlagSet(Enum input, Enum matchTo)
        {
            return (Convert.ToUInt32(input) & Convert.ToUInt32(matchTo)) != 0;
        }

        #endregion Private Methods

        #endregion Methods
    }
}