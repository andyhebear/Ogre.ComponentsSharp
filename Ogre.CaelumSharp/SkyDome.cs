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

    public class SkyDome : CameraBoundElement, IDisposable
    {
        #region Fields

        public const string SkyDomeMaterialName = "CaelumSkyDomeMaterial";
        public const string SphericDomeName = "CaelumSphericDome";

        /// Reference to the sky dome entity.
        private Entity entity;

        /// If haze is enabled.
        private bool hazeEnabled;

        /// Reference to the sky dome material.
        private Material material;

        /** Control scene node.
         */
        private SceneNode node;
        private Params param = new Params();

        /// True if selected technique has shaders.
        private bool shadersEnabled;

        #endregion Fields

        #region Constructors

        public SkyDome(SceneManager sceneMgr, SceneNode caelumRootNode)
        {
            string uniquePrefix = "Caelum/SkyDome/" + this.GetHashCode().ToString() + "/";

            // First clone material
            this.material = (MaterialPtr)MaterialManager.Singleton.GetByName(SkyDomeMaterialName);
            this.material = this.material.Clone(uniquePrefix + SkyDomeMaterialName);
            this.material.Load();

            // Determine if the shader technique works.
            this.shadersEnabled = this.material.GetBestTechnique().GetPass(0).IsProgrammable;

            // Force setting haze, ensure mHazeEnabled != value.
            this.hazeEnabled = true;
            this.HazeEnabled = false;

            sceneMgr.RenderQueue.GetQueueGroup((byte)CaelumRenderQueueGroupId.SkyDome).ShadowsEnabled = false;

            // Generate dome entity.
            InternalUtilities.GenerateSphericDome(SphericDomeName, 32, InternalUtilities.DomeType.Gradients);
            this.entity = sceneMgr.CreateEntity(uniquePrefix + "Dome", SphericDomeName);
            this.entity.SetMaterialName(this.material.Name);
            this.entity.RenderQueueGroup = (byte)CaelumRenderQueueGroupId.SkyDome;
            this.entity.CastShadows = false;

            this.node = caelumRootNode.CreateChildSceneNode(uniquePrefix + "DomeNode");
            this.node.AttachObject(this.entity);
        }

        #endregion Constructors

        #region Properties

        #region Public Properties

        public string AtmosphereDepthImage
        {
            set
            {
                if (!this.shadersEnabled)
                {
                    return;
                }

                TextureUnitState atmosphereTus =
                    this.material.GetTechnique(0).GetPass(0).GetTextureUnitState(1);

                atmosphereTus.SetTextureName(value, TextureType.TEX_TYPE_1D);
                atmosphereTus.SetTextureAddressingMode(TextureUnitState.TextureAddressingMode.TAM_CLAMP, TextureUnitState.TextureAddressingMode.TAM_WRAP, TextureUnitState.TextureAddressingMode.TAM_WRAP);
            }
        }

        public ColourValue HazeColour
        {
            set
            {
                if (this.shadersEnabled && this.hazeEnabled)
                {
                    this.param.HazeColour.Set(this.param.FpParams, value);
                }
            }
        }

        public bool HazeEnabled
        {
            get
            {
                return this.hazeEnabled;
            }

            set
            {
                if (this.hazeEnabled == value)
                {
                    return;
                }

                this.hazeEnabled = value;

                if (!this.shadersEnabled)
                {
                    return;
                }

                Pass pass = this.material.GetTechnique(0).GetPass(0);
                if (value)
                {
                    pass.SetFragmentProgram("CaelumSkyDomeFP");
                }
                else
                {
                    pass.SetFragmentProgram("CaelumSkyDomeFP_NoHaze");
                }

                this.param.Setup(pass.GetVertexProgramParameters(), pass.GetFragmentProgramParameters());
            }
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

        public string SkyGradientsImage
        {
            set
            {
                TextureUnitState gradientsTus =
                    this.material.GetTechnique(0).GetPass(0).GetTextureUnitState(0);

                gradientsTus.SetTextureAddressingMode(TextureUnitState.TextureAddressingMode.TAM_CLAMP);

                gradientsTus.SetTextureName(value, TextureType.TEX_TYPE_2D);
                gradientsTus.IsAlpha = true;
            }
        }

        public Vector3 SunDirection
        {
            set
            {
                float elevation = value.DotProduct(Vector3.UNIT_Y);
                elevation = (float)((elevation * 0.5) + 0.5);
                Pass pass = this.material.GetBestTechnique().GetPass(0);
                if (this.shadersEnabled)
                {
                    this.param.SunDirection.Set(this.param.VpParams, value);
                    this.param.Offset.Set(this.param.FpParams, elevation);
                }
                else
                {
                    TextureUnitState gradientsTus = pass.GetTextureUnitState(0);
                    gradientsTus.TextureUScroll = elevation;
                }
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

        #endregion Public Methods

        #region Protected Methods

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (this.node != null)
                {
                    // Detach and destroy attached entity.
                    this.node.DetachObject(this.entity);
                    this.entity.Dispose();

                    // Destroy the node
                    this.node.ParentSceneNode.RemoveAndDestroyChild(this.node.Name);
                    this.node = null;

                    MaterialManager.Singleton.Remove(this.material.Handle);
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

        #region Nested Types

        private class Params
        {
            #region Constructors

            public Params()
            {
                this.SunDirection = new FastGpuParamRef();
                this.Offset = new FastGpuParamRef();
                this.HazeColour = new FastGpuParamRef();
            }

            #endregion Constructors

            #region Properties

            #region Public Properties

            public GpuProgramParametersSharedPtr FpParams
            {
                get; set;
            }

            public FastGpuParamRef HazeColour
            {
                get; set;
            }

            public FastGpuParamRef Offset
            {
                get; set;
            }

            public FastGpuParamRef SunDirection
            {
                get; set;
            }

            public GpuProgramParametersSharedPtr VpParams
            {
                get; set;
            }

            #endregion Public Properties

            #endregion Properties

            #region Methods

            #region Public Methods

            public void Setup(GpuProgramParametersSharedPtr vpParams, GpuProgramParametersSharedPtr fpParams)
            {
                this.FpParams = fpParams;
                this.VpParams = vpParams;
                this.SunDirection.Bind(vpParams, "sunDirection");
                this.Offset.Bind(fpParams, "offset");
                this.HazeColour.Bind(fpParams, "hazeColour");
            }

            #endregion Public Methods

            #endregion Methods
        }

        #endregion Nested Types
    }
}