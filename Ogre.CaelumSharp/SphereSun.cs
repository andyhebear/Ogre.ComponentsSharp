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

    [Obsolete("Sphere Sun is deprecated, use Sprite Sun instead.")]
    public class SphereSun : BaseSkyLight, IDisposable
    {
        #region Fields

        public const string SunMaterialName = "CaelumSphereSun";

        /// The sun entity.
        private Entity sunEntity;

        /// Reference to the sun material.
        private Material sunMaterial;

        #endregion Fields

        #region Constructors

        public SphereSun(SceneManager sceneMgr, SceneNode caelumRootNode)
            : this(sceneMgr, caelumRootNode, "sphere.mesh")
        {
        }

        public SphereSun(SceneManager sceneMgr, SceneNode caelumRootNode, string meshName)
            : base(sceneMgr, caelumRootNode)
        {
            this.SceneMgr = sceneMgr;
             this.sunMaterial = (MaterialPtr)MaterialManager.Singleton.GetByName(SunMaterialName);
             this.sunMaterial = this.sunMaterial.Clone(SunMaterialName + this.GetHashCode().ToString());
             this.sunMaterial.Load();
             this.sunEntity = sceneMgr.CreateEntity("CaelumSun", meshName);
             this.sunEntity.SetMaterialName(this.sunMaterial.Name);
             this.sunEntity.CastShadows = false;
             this.sunEntity.RenderQueueGroup = (byte)CaelumRenderQueueGroupId.Sun;
             this.Node.AttachObject(this.sunEntity);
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

            if (this.sunMaterial != null)
            {
               this.sunMaterial.SetSelfIllumination(value);
            }
             }
        }

        public override uint QueryFlags
        {
            get
             {
            return this.sunEntity.QueryFlags;
             }

             set
             {
            this.sunEntity.QueryFlags = value;
             }
        }

        public override uint VisibilityFlags
        {
            get
             {
            return this.sunEntity.VisibilityFlags;
             }

             set
             {
            this.sunEntity.VisibilityFlags = value;
             }
        }

        #endregion Public Properties

        #endregion Properties

        #region Methods

        #region Public Methods

        public override void NotifyCameraChanged(Camera cam)
        {
            base.NotifyCameraChanged(cam);

             // Set sun position.
             float sunDistance = (float)(this.Radius - (this.Radius * System.Math.Tan(new Degree(0.01f).ValueRadians)));
             this.Node.Position = -this.LightDirection * sunDistance;

             // Set sun scaling  in [1.6(6) ~ 2.0] range.
             float factor = 2 - (this.BodyColour.b / 3);
             float scale = (float)(factor * sunDistance * System.Math.Tan(new Degree(0.01f).ValueRadians));
             this.Node.SetScale(Vector3.UNIT_SCALE * scale);
        }

        #endregion Public Methods

        #region Protected Methods

        protected override void Dispose(bool disposing)
        {
            if (disposing)
             {
            if (this.Node != null)
            {
               this.Node.DetachObject(this.sunEntity);
            }

            if (this.sunEntity != null)
            {
               this.SceneMgr.DestroyEntity(this.sunEntity);
               this.sunEntity.Dispose();
               this.sunEntity = null;
            }

            MaterialManager.Singleton.Remove(this.sunMaterial.Handle);
             }

             base.Dispose(disposing);
        }

        #endregion Protected Methods

        #endregion Methods
    }
}