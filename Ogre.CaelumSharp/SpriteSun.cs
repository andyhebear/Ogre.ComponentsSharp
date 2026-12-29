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
    using System.Diagnostics;

    using Mogre;

    public class SpriteSun : BaseSkyLight
    {
        #region Fields

        public const string SunMaterialName = "CaelumSpriteSun";

        #endregion Fields

        #region Constructors

        public SpriteSun(SceneManager sceneMgr, SceneNode caelumRootNode)
            : this(sceneMgr, caelumRootNode, "sun_disc.png", new Degree(3.77f))
        {
        }

        public SpriteSun(SceneManager sceneMgr, SceneNode caelumRootNode, string sunTextureName, Degree sunTextureAngularSize)
            : base(sceneMgr, caelumRootNode)
        {
            this.SunTextureAngularSize = sunTextureAngularSize;
             this.SceneMgr = sceneMgr;
             string uniqueSuffix = this.GetHashCode().ToString();
             this.SunMaterial = (MaterialPtr)MaterialManager.Singleton.GetByName(SunMaterialName);
             this.SunMaterial = this.SunMaterial.Clone(SunMaterialName + uniqueSuffix);
             this.SunMaterial.Load();

             this.SetSunTexture(sunTextureName);

             this.SunBillboardSet = sceneMgr.CreateBillboardSet("CaelumSpriteSun" + uniqueSuffix, 2);
#if OGRE_1_6_5
            this.SunBillboardSet.MaterialName=(this.SunMaterial.Name);
#else
            this.SunBillboardSet.SetMaterialName (this.SunMaterial.Name);
#endif
            this.SunBillboardSet.CastShadows = false;
             this.SunBillboardSet.RenderQueueGroup = (byte)CaelumRenderQueueGroupId.Sun;
             this.SunBillboardSet.SetDefaultDimensions(1.0f, 1.0f);
             this.SunBillboardSet.CreateBillboard(Vector3.ZERO);
             this.Node.AttachObject(this.SunBillboardSet);
        }

#endregion Constructors

#region Properties

#region Public Properties

        public override ColourValue BodyColour
        {
            get
             {
            return base.BodyColour;
             }

             set
             {
            base.BodyColour = value;

            if (this.SunBillboardSet != null)
            {
               this.SunBillboardSet.GetBillboard(0).Colour = value;
            }
             }
        }

        public override uint QueryFlags
        {
            get
             {
            return this.SunBillboardSet.QueryFlags;
             }

             set
             {
            this.SunBillboardSet.QueryFlags = value;
             }
        }

        public override uint VisibilityFlags
        {
            get
             {
            return this.SunBillboardSet.VisibilityFlags;
             }

             set
             {
            this.SunBillboardSet.VisibilityFlags = value;
             }
        }

#endregion Public Properties

#region Protected Properties

        protected BillboardSet SunBillboardSet
        {
            get; set;
        }

        /// Reference to the sun material.
        protected Material SunMaterial
        {
            get; set;
        }

        /// The sun sprite visible angle
        protected Degree SunTextureAngularSize
        {
            get; set;
        }

#endregion Protected Properties

#endregion Properties

#region Methods

#region Public Methods

        public override void NotifyCameraChanged(Camera cam)
        {
            // This calls setFarRadius
             base.NotifyCameraChanged(cam);

             // Set sun position.
             float sunDistance = (float)(this.Radius - (this.Radius * System.Math.Tan(this.SunTextureAngularSize.ValueRadians)));
             this.Node.Position = -this.LightDirection * sunDistance;

             // Set sun scaling in [1.0 ~ 1.2] range
             float factor = 1.2f - (this.BodyColour.b * 0.2f);
             float scale = (float)(factor * sunDistance * System.Math.Tan(this.SunTextureAngularSize.ValueRadians));
             this.Node.SetScale(Vector3.UNIT_SCALE * scale);
        }

        public void SetSunTexture(string textureName)
        {
            // Update the sun material
             this.SunMaterial.GetBestTechnique().GetPass(0).GetTextureUnitState(0).SetTextureName(textureName);
        }

        public void SetSunTextureAngularSize(float sunTextureAngularSize)
        {
            this.SunTextureAngularSize = sunTextureAngularSize;
        }

#endregion Public Methods

#region Protected Methods

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

             if (disposing)
             {
            if (this.Node != null)
            {
               this.Node.DetachObject(this.SunBillboardSet);
            }

            if (this.SunBillboardSet != null)
            {
               this.SunBillboardSet.Clear();
               this.SunBillboardSet = null;
            }

            MaterialManager.Singleton.Remove(this.SunMaterial.Handle);
             }
        }

#endregion Protected Methods

#endregion Methods
    }
}