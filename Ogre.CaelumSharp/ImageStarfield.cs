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

    public class ImageStarfield : CameraBoundElement, IDisposable
    {
        #region Fields

        public const string DefaultTextureName = "Starfield.jpg";
        public const string StarfieldDomeName = "CaelumStarfieldDome";
        public const string StarfieldMaterialName = "CaelumStarfieldMaterial";

        /// Reference to the dome entity.
        private Entity entity;

        /// Reference to the dome node.
        private SceneNode node;

        /// Reference to the (cloned) starfield material.
        private Material starfieldMaterial;

        #endregion Fields

        #region Constructors

        public ImageStarfield(SceneManager sceneMgr, SceneNode caelumRootNode)
            : this(sceneMgr, caelumRootNode, DefaultTextureName)
        {
        }

        public ImageStarfield(SceneManager sceneMgr, SceneNode caelumRootNode, string textureName)
        {
            string uniqueId = this.GetHashCode().ToString();

             this.starfieldMaterial = (MaterialPtr)MaterialManager.Singleton.GetByName(StarfieldMaterialName);
             this.starfieldMaterial = this.starfieldMaterial.Clone(StarfieldMaterialName + uniqueId);
             this.starfieldMaterial.Load();
             this.SetTexture(textureName);

             sceneMgr.RenderQueue.GetQueueGroup((byte)CaelumRenderQueueGroupId.StarField).ShadowsEnabled = false;

             InternalUtilities.GenerateSphericDome(StarfieldDomeName, 32, InternalUtilities.DomeType.Starfield);

             this.entity = sceneMgr.CreateEntity("Caelum/StarfieldDome/" + uniqueId, StarfieldDomeName);
             this.entity.SetMaterialName(this.starfieldMaterial.Name);
             this.entity.RenderQueueGroup = (byte)CaelumRenderQueueGroupId.StarField;
             this.entity.CastShadows  = false;

             this.node = caelumRootNode.CreateChildSceneNode();
             this.node.AttachObject(this.entity);
        }

        #endregion Constructors

        #region Properties

        #region Public Properties

        public Degree Inclination
        {
            get; set;
        }

        public uint QueryFlags
        {
            get
             {
            return this.entity.QueryFlags;
             }

             set
             {
            this.entity.QueryFlags = value;
             }
        }

        public uint VisibilityFlags
        {
            get
             {
            return this.entity.VisibilityFlags;
             }

             set
             {
            this.entity.VisibilityFlags = value;
             }
        }

        #endregion Public Properties

        #endregion Properties

        #region Methods

        #region Public Methods

        public void Dispose()
        {
            this.Dispose(true);
             GC.SuppressFinalize(this);
        }

        public override void NotifyCameraChanged(Camera cam)
        {
            base.NotifyCameraChanged(cam);
        }

        public void SetTexture(string mapName)
        {
            // Update the starfield material
             this.starfieldMaterial.GetBestTechnique().GetPass(0).GetTextureUnitState(0).SetTextureName(mapName);
        }

        public void Update(double time)
        {
            Quaternion orientation = Quaternion.IDENTITY;
             orientation = orientation * new Quaternion(new Radian(this.Inclination + new Degree(90)), Vector3.UNIT_X);
             orientation = orientation * new Quaternion(new Radian((float)(-time * 2 * System.Math.PI)), Vector3.UNIT_Y);

             this.node.Orientation = orientation;
        }

        #endregion Public Methods

        #region Protected Methods

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
             {
            if (this.entity != null)
            {
               this.entity.Dispose();
               this.entity = null;
            }

            if (this.node != null)
            {
               this.node.Creator.DestroySceneNode(this.node.Name);
               this.node = null;
            }

            if (this.starfieldMaterial != null)
            {
               MaterialManager.Singleton.Remove(this.starfieldMaterial.Handle);
               this.starfieldMaterial = null;
            }
             }
        }

        protected override void SetFarRadius(float radius)
        {
            base.SetFarRadius(radius);
             this.node.SetScale(Vector3.UNIT_SCALE * radius);
        }

        #endregion Protected Methods

        #endregion Methods
    }
}