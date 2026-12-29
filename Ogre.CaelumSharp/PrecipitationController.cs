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

    using Math = System.Math;

    using Mogre;

    #region Enumerations

    /** An enumeration of the available precipitation presets.
     *  @see getPrecipitationPreset
     */
    public enum PrecipitationType
    {
        Drizzle = 0,
        Rain = 1,
        Snow = 2,
        SnowGrains = 3,
        IceCrystals = 4,
        IcePellets = 5,
        Hail = 6,
        SmallHail = 7,
        Custom = 8,
    }

    #endregion Enumerations

    public class PrecipitationController : IDisposable
    {
        #region Fields

        public const string CompositorName = "Caelum/PrecipitationCompositor";
        public const string MaterialName = "Caelum/PrecipitationMaterial";

        public static readonly PrecipitationPresetParams[] PrecipitationPresets = new PrecipitationPresetParams[]
        {
            new PrecipitationPresetParams(new ColourValue(0.8f, 0.8f, 0.8f, 1), 0.95f, "precipitation_drizzle.png"),
            new PrecipitationPresetParams(new ColourValue(0.8f, 0.8f, 0.8f, 1), 0.85f, "precipitation_rain.png"),
            new PrecipitationPresetParams(new ColourValue(0.8f, 0.8f, 0.8f, 1), 0.12f, "precipitation_snow.png"),
            new PrecipitationPresetParams(new ColourValue(0.8f, 0.8f, 0.8f, 1), 0.33f, "precipitation_snowgrains.png"),
            new PrecipitationPresetParams(new ColourValue(0.8f, 0.8f, 0.8f, 1), 0.70f, "precipitation_icecrystals.png"),
            new PrecipitationPresetParams(new ColourValue(0.8f, 0.8f, 0.8f, 1), 0.78f, "precipitation_icepellets.png"),
            new PrecipitationPresetParams(new ColourValue(0.8f, 0.8f, 0.8f, 1), 0.74f, "precipitation_hail.png"),
            new PrecipitationPresetParams(new ColourValue(0.8f, 0.8f, 0.8f, 1), 0.70f, "precipitation_smallhail.png")
        };

        private ColourValue colour;
        private double internalTime;
        private PrecipitationType presetType;
        private ColourValue sceneColour;
        private SceneManager sceneMgr;

        // Only meant for the instance ctl in auto-camera-speed mode.
        private double secondsSinceLastFrame;
        private float speed;
        private string textureName;
        private Dictionary<Viewport, PrecipitationInstance> viewportInstanceMap = new Dictionary<Viewport, PrecipitationInstance>();

        #endregion Fields

        #region Constructors

        public PrecipitationController(SceneManager sceneMgr)
        {
            string uniqueId = this.GetHashCode().ToString();
            this.sceneMgr = sceneMgr;

            this.AutoDisableThreshold = 0.001f;
            this.CameraSpeedScale = Vector3.UNIT_SCALE;

            this.Intensity = 0;
            this.WindSpeed  = new Vector3(0, 0, 0);
            this.internalTime = 0;
            this.secondsSinceLastFrame = 0;
            this.FallingDirection = Vector3.NEGATIVE_UNIT_Y;

            this.PresetType = PrecipitationType.Rain;

            this.Update(0, new ColourValue(0, 0, 0, 0));
            InternalUtilities.CheckCompositorSupported(CompositorName);
        }

        #endregion Constructors

        #region Properties

        #region Public Properties

        public float AutoDisableThreshold
        {
            get; set;
        }

        public Vector3 CameraSpeedScale
        {
            get; set;
        }

        public ColourValue Colour
        {
            get
            {
                return this.colour;
            }

            set
            {
                this.presetType = PrecipitationType.Custom;
                this.colour = value;
            }
        }

        public Vector3 FallingDirection
        {
            get; set;
        }

        public float Intensity
        {
            get; set;
        }

        public PrecipitationType PresetType
        {
            get
            {
                return this.presetType;
            }

            set
            {
                this.SetParams(this.GetPresetParams(value));
                this.presetType = value;
            }
        }

        public float Speed
        {
            get
            {
                return this.speed;
            }

            set
            {
                this.presetType = PrecipitationType.Custom;
                this.speed = value;
            }
        }

        public string TextureName
        {
            get
            {
                return this.textureName;
            }

            set
            {
                this.presetType = PrecipitationType.Custom;
                this.textureName = value;
            }
        }

        public Vector3 WindSpeed
        {
            get; set;
        }

        #endregion Public Properties

        #region Internal Properties

        internal double InternalTime
        {
            get { return this.internalTime; }
            set { this.internalTime = value; }
        }

        internal ColourValue SceneColour
        {
            get { return this.sceneColour; }
            set { this.sceneColour = value; }
        }

        #endregion Internal Properties

        #endregion Properties

        #region Methods

        #region Public Static Methods

        public static bool IsPresetType(PrecipitationType type)
        {
            return PrecipitationType.Drizzle <= type && type <= PrecipitationType.SmallHail;
        }

        #endregion Public Static Methods

        #region Public Methods

        public PrecipitationInstance CreateViewportInstance(Viewport vp)
        {
            PrecipitationInstance pi = new PrecipitationInstance(this, vp);
            this.viewportInstanceMap.Add(vp, pi);
            return pi;
        }

        public void DestroyAllViewportInstances()
        {
            foreach (PrecipitationInstance pi in this.viewportInstanceMap.Values)
            {
                pi.Dispose();
            }

            this.viewportInstanceMap.Clear();
        }

        public void DestroyViewportInstance(Viewport vp)
        {
            if (this.viewportInstanceMap.ContainsKey(vp))
            {
                this.viewportInstanceMap[vp].Dispose();
                this.viewportInstanceMap.Remove(vp);
            }
        }

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        public PrecipitationPresetParams GetPresetParams(PrecipitationType type)
        {
            return PrecipitationPresets[(int)type];
        }

        public PrecipitationInstance GetViewportInstance(Viewport vp)
        {
            return this.viewportInstanceMap[vp];
        }

        public void SetAutoCameraSpeed()
        {
            foreach (PrecipitationInstance pi in this.viewportInstanceMap.Values)
            {
                pi.SetAutoCameraSpeed();
            }
        }

        /** Set an equal camera speed scale in all dimensions.
         */
        public void SetCameraSpeedScale(float value)
        {
            this.CameraSpeedScale = Vector3.UNIT_SCALE * value;
        }

        public void SetManualCameraSpeed(Vector3 value)
        {
            foreach (PrecipitationInstance pi in this.viewportInstanceMap.Values)
            {
                pi.SetManualCameraSpeed(value);
            }
        }

        public void SetParams(PrecipitationPresetParams param)
        {
            this.Colour = param.Color;
            this.Speed = param.Speed;
            this.TextureName = param.Name;
        }

        public void Update(double secondsSinceLastFrame, ColourValue colour)
        {
            this.secondsSinceLastFrame = secondsSinceLastFrame;
            this.internalTime += this.secondsSinceLastFrame;
            this.sceneColour = colour;

            foreach (PrecipitationInstance pi in this.viewportInstanceMap.Values)
            {
                pi.Update();
            }
        }

        #endregion Public Methods

        #region Internal Methods

        internal double GetSecondsSinceLastFrame()
        {
            return this.secondsSinceLastFrame;
        }

        #endregion Internal Methods

        #region Protected Methods

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                this.DestroyAllViewportInstances();
            }
        }

        #endregion Protected Methods

        #endregion Methods
    }
}