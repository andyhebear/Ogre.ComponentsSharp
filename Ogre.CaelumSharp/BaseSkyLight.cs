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

    using Mogre;

    public class BaseSkyLight : CameraBoundElement, IDisposable
    {
        #region Fields

        public const float DefaultAutoDisableThreshold = 0.1f;

        /// The latest normalised sun direction.
        private Vector3 direction;

        /// Sun light colour, as set by setLightColour
        private ColourValue lightColour;

        #endregion Fields

        #region Constructors

        public BaseSkyLight(SceneManager sceneMgr, SceneNode caelumRootNode)
        {
            this.direction = Vector3.ZERO;
             this.BodyColour = ColourValue.White;
             this.SceneMgr = sceneMgr;

             this.DiffuseMultiplier = new ColourValue(1, 1, 0.9f);
             this.SpecularMultiplier = new ColourValue(1, 1, 1);
             this.AmbientMultiplier = new ColourValue(0.2f, 0.2f, 0.2f);

             this.AutoDisableThreshold = DefaultAutoDisableThreshold;

             string lightName = "CaelumSkyLight" + this.GetHashCode().ToString();

             this.MainLight = sceneMgr.CreateLight(lightName);
             this.MainLight.Type = Light.LightTypes.LT_DIRECTIONAL;
             this.LightColour = ColourValue.White;

             this.SceneMgr.RenderQueue.GetQueueGroup((byte)CaelumRenderQueueGroupId.Sun).ShadowsEnabled = false;

             this.Node = caelumRootNode.CreateChildSceneNode();
        }

        #endregion Constructors

        #region Properties

        #region Public Properties

        public ColourValue AmbientMultiplier
        {
            get; set;
        }

        public bool AutoDisable
        {
            get; set;
        }

        public float AutoDisableThreshold
        {
            get; set;
        }

        public virtual ColourValue BodyColour
        {
            get; set;
        }

        public ColourValue DiffuseMultiplier
        {
            get; set;
        }

        public bool ForceDisable
        {
            get; set;
        }

        public virtual ColourValue LightColour
        {
            get
             {
            return this.lightColour;
             }

             set
             {
            // Store this last colour
            this.lightColour = value;

            // Apply change
            this.SetMainLightColour(value);
             }
        }

        public virtual Vector3 LightDirection
        {
            get
             {
            return this.direction;
             }

             set
             {
            this.direction = value;
            if (this.MainLight != null)
            {
               this.MainLight.Direction = this.Node._getDerivedOrientation() * value;
            }
             }
        }

        public Light MainLight
        {
            get; protected set;
        }

        /// The sun scene node.
        public SceneNode Node
        {
            get; set;
        }

        public virtual uint QueryFlags
        {
            get; set;
        }

        public ColourValue SpecularMultiplier
        {
            get; set;
        }

        public virtual uint VisibilityFlags
        {
            get; set;
        }

        #endregion Public Properties

        #region Protected Properties

        /// Base distance of the light.
        protected float Radius
        {
            get; set;
        }

        protected SceneManager SceneMgr
        {
            get; set;
        }

        #endregion Protected Properties

        #endregion Properties

        #region Methods

        #region Public Methods

        public void Dispose()
        {
            this.Dispose(true);
             GC.SuppressFinalize(this);
        }

        public virtual void Update(Vector3 direction, ColourValue lightColour, ColourValue bodyColour)
        {
            this.LightDirection = direction;
             this.LightColour = lightColour;
             this.BodyColour = bodyColour;
        }

        #endregion Public Methods

        #region Protected Methods

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
             {
            if (this.Node != null)
            {
               this.Node.ParentSceneNode.RemoveAndDestroyChild(this.Node.Name);
               this.Node = null;
            }

            if (this.MainLight != null)
            {
               this.SceneMgr.DestroyLight(this.MainLight);
               this.MainLight = null;
            }
             }
        }

        protected override void SetFarRadius(float radius)
        {
            base.SetFarRadius(radius);
             this.Radius = radius;
        }

        protected void SetMainLightColour(ColourValue colour)
        {
            // Set light colours.
             bool enable = this.ShouldEnableLight(colour);
             if (enable)
             {
            this.MainLight.Visible = true;
            this.MainLight.DiffuseColour = colour * this.DiffuseMultiplier;
            this.MainLight.SpecularColour = colour * this.SpecularMultiplier;
             }
             else
             {
            this.MainLight.Visible = false;
             }
        }

        protected bool ShouldEnableLight(ColourValue colour)
        {
            if (this.ForceDisable)
             {
            return false;
             }

             if (this.AutoDisable)
             {
            float sum = colour.r + colour.g + colour.b;
            return sum >= this.AutoDisableThreshold;
             }
             else
             {
            return true;
             }
        }

        #endregion Protected Methods

        #endregion Methods
    }
}