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

    using Math = System.Math;

    using Mogre;

    public class Moon : BaseSkyLight, IDisposable
    {
        #region Fields

        public const string MoonBackgroundMaterialName = "Caelum/MoonBackground";
        public const string MoonMaterialName = "Caelum/PhaseMoon";

        /// The moon sprite visible angle
        private Degree angularSize;

        /// The moon's background; used to block the stars.
        private BillboardSet backBB;

        /// Material for mBackBB
        private Material backMaterial;

        /// The moon sprite.
        private BillboardSet moonBB;

        /// Material for MoonBB
        private Material moonMaterial;
        private Params param = new Params();

        #endregion Fields

        #region Constructors

        public Moon(SceneManager sceneMgr, SceneNode caelumRootNode)
            : this(sceneMgr, caelumRootNode, "moon_disc.dds", new Degree(3.77f)) {
        }

        public Moon(SceneManager sceneMgr, SceneNode caelumRootNode, string moonTextureName, Degree angularSize)
            : base(sceneMgr, caelumRootNode) {
            this.angularSize = angularSize;

            // Clone moon face material.
            this.moonMaterial = (MaterialPtr)MaterialManager.Singleton.GetByName(MoonMaterialName);
            if(this.moonMaterial == null) {
                throw new Exception("Can't find moon material Moon");
            }

            this.moonMaterial = this.moonMaterial.Clone(this.moonMaterial.Name + this.GetHashCode().ToString());
            this.moonMaterial.Load();

            if(this.moonMaterial.GetBestTechnique() == null) {
                throw new Exception("Moon material not supported: Moon");
            }

            // Clone moon back material.
            this.backMaterial = (MaterialPtr)MaterialManager.Singleton.GetByName(MoonBackgroundMaterialName);
            if(this.backMaterial == null) {
                throw new Exception("Can't find moon background material Moon");
            }

            this.backMaterial = this.backMaterial.Clone(this.backMaterial.Name + this.GetHashCode().ToString());
            this.backMaterial.Load();
            if(this.backMaterial.GetBestTechnique() == null) {
                throw new Exception("Moon background material not supported: Moon");
            }

            Technique t = this.moonMaterial.GetBestTechnique();
            if(t != null) {
                Pass p = t.GetPass(0);
                if(p != null) {
                    if(p.HasFragmentProgram) {
                        this.param.Setup(p.GetFragmentProgramParameters());
                    }
                }
            }

            this.SetMoonTexture(moonTextureName);

            this.moonBB = sceneMgr.CreateBillboardSet(
                "Caelum/Moon/MoonBB/" + this.GetHashCode().ToString(), 1);
#if OGRE_1_6_5
            this.moonBB.MaterialName=(this.moonMaterial.Name);
#else
            this.moonBB.SetMaterialName(this.moonMaterial.Name);
#endif
            this.moonBB.CastShadows = false;
            this.moonBB.RenderQueueGroup = (byte)CaelumRenderQueueGroupId.Moon;
            this.moonBB.SetDefaultDimensions(1.0f, 1.0f);
            this.moonBB.CreateBillboard(Vector3.ZERO);

            this.backBB = sceneMgr.CreateBillboardSet(
                "Caelum/Moon/BackBB/" + this.GetHashCode().ToString(), 1);
#if OGRE_1_6_5
            this.backBB.MaterialName=(this.backMaterial.Name);
#else
            this.backBB.SetMaterialName(this.backMaterial.Name);
#endif
            this.backBB.CastShadows = false;
            this.backBB.RenderQueueGroup = (byte)CaelumRenderQueueGroupId.MoonBackground;
            this.backBB.SetDefaultDimensions(1.0f, 1.0f);
            this.backBB.CreateBillboard(Vector3.ZERO);

            this.Node.AttachObject(this.moonBB);
            this.Node.AttachObject(this.backBB);
        }

        #endregion Constructors

        #region Properties

        #region Public Properties

        public override ColourValue BodyColour {
            get {
                return base.BodyColour;
            }

            set {
                base.BodyColour = value;
                if(this.moonBB != null) {
                    this.moonBB.GetBillboard(0).Colour = value;
                }
            }
        }

        public override uint QueryFlags {
            get {
                return this.moonBB.QueryFlags;
            }

            set {
                this.moonBB.QueryFlags = value;
                this.backBB.QueryFlags = value;
                base.QueryFlags = value;
            }
        }

        public override uint VisibilityFlags {
            get {
                return this.moonBB.VisibilityFlags;
            }

            set {
                this.moonBB.VisibilityFlags = value;
                this.backBB.VisibilityFlags = value;
                base.VisibilityFlags = value;
            }
        }

        #endregion Public Properties

        #endregion Properties

        #region Methods

        #region Public Methods

        public override void NotifyCameraChanged(Camera cam) {
            base.NotifyCameraChanged(cam);

            // Set moon position.
            float moonDistance = (float)(this.Radius - (this.Radius * Math.Tan(this.angularSize.ValueRadians)));
            this.Node.Position = -this.LightDirection * moonDistance;

            // Set moon scaling in [1.0 ~ 1.2] range
            float factor = 1.2f - (this.BodyColour.b * 0.2f);
            float scale = (float)(factor * moonDistance * Math.Tan(this.angularSize.ValueRadians));
            this.Node.SetScale(Vector3.UNIT_SCALE * scale);
        }

        public void SetMoonTexture(string textureName) {
            // Update the moon material
            this.moonMaterial.GetBestTechnique().GetPass(0).GetTextureUnitState(0).SetTextureName(textureName);
            this.backMaterial.GetBestTechnique().GetPass(0).GetTextureUnitState(0).SetTextureName(textureName);
        }

        public void SetMoonTextureAngularSize(float moonTextureAngularSize) {
            this.angularSize = moonTextureAngularSize;
        }

        public void SetPhase(double phase) {
            this.param.Phase.Set(this.param.FpParams, (float)phase);
        }

        #endregion Public Methods

        #region Protected Methods

        protected override void Dispose(bool disposing) {
            if(disposing) {
                if(this.moonBB != null) {
                    this.moonBB.Clear();
                    this.SceneMgr.DestroyBillboardSet(this.moonBB);
                    this.moonBB = null;
                }

                if(this.backBB != null) {
                    this.backBB.Clear();
                    this.SceneMgr.DestroyBillboardSet(this.backBB);
                    this.backBB = null;
                }

                MaterialManager.Singleton.Remove(this.moonMaterial.Handle);
                MaterialManager.Singleton.Remove(this.backMaterial.Handle);
            }

            base.Dispose(disposing);
        }

        #endregion Protected Methods

        #endregion Methods

        #region Nested Types

        private class Params
        {
            #region Constructors

            public Params() {
                this.Phase = new FastGpuParamRef();
            }

            #endregion Constructors

            #region Properties

            #region Public Properties

            public GpuProgramParametersSharedPtr FpParams {
                get; set;
            }

            public FastGpuParamRef Phase {
                get; set;
            }

            #endregion Public Properties

            #endregion Properties

            #region Methods

            #region Public Methods

            public void Setup(GpuProgramParametersSharedPtr fpParams) {
                this.FpParams = fpParams;
                this.Phase.Bind(fpParams, "phase");
            }

            #endregion Public Methods

            #endregion Methods
        }

        #endregion Nested Types
    }
}