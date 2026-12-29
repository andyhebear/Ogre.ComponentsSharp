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

    using Mogre;

    public class GroundFog : CameraBoundElement, IDisposable
    {
        #region Fields

        private const string DefaultPassName = "CaelumGroundFog";

        /// Cached Density
        private float density;

        /// Sky dome entity
        private Entity domeEntity;

        /// Sky dome material
        private Material domeMaterial;

        /// Sky dome mesh
        private SceneNode domeNode;
        private DomeFogParams domeParams = new DomeFogParams();

        /// Fog colour
        private ColourValue fogColour;

        /// Cached GroundLevel
        private float groundLevel;

        /// The passes to control.
        private List<Pass> passes = new List<Pass>();
        private List<PassFogParams> passFogParams = new List<PassFogParams>();

        /// The scene to control fog in.
        private SceneManager sceneMgr;

        /// Cached VerticalDecay
        private float verticalDecay;

        #endregion Fields

        #region Constructors

        public GroundFog(SceneManager sceneMgr, SceneNode caelumRootNode)
            : this(sceneMgr, caelumRootNode, "CaelumGroundFogDome", "CaelumGroundFogDome")
        {
        }

        public GroundFog(SceneManager sceneMgr, SceneNode caelumRootNode, string domeMaterialName, string domeEntityName)
        {
            this.sceneMgr = sceneMgr;
            this.domeMaterial = (MaterialPtr)MaterialManager.Singleton.GetByName(domeMaterialName);
            this.domeMaterial = this.domeMaterial.Clone(domeMaterialName + this.GetHashCode().ToString());
            this.domeMaterial.Load();

            if (this.domeMaterial.GetBestTechnique() == null)
            {
                throw new Exception("GroundFog dome material not supported. GroundFog");
            }

            this.domeParams.Setup(this.domeMaterial.GetTechnique(0).GetPass(0).GetFragmentProgramParameters());

            // Create dome entity, using a prefab sphere.
            // The prefab sphere has a radius of 50 units.
            // If this changes in future version of ogre this might break.
            this.domeEntity = this.sceneMgr.CreateEntity(domeEntityName, SceneManager.PrefabType.PT_SPHERE);
            this.domeEntity.SetMaterialName(this.domeMaterial.Name);
            this.domeEntity.CastShadows = false;
            this.domeEntity.RenderQueueGroup = (byte)CaelumRenderQueueGroupId.GroundFog;
            sceneMgr.RenderQueue.GetQueueGroup((byte)CaelumRenderQueueGroupId.GroundFog).ShadowsEnabled = false;

            // Create dome node
            this.domeNode = caelumRootNode.CreateChildSceneNode();
            this.domeNode.AttachObject(this.domeEntity);

            // Initialize default fog parameters
            this.density = 0.1f;
            this.verticalDecay = 0.2f;
            this.groundLevel = 5;
            this.fogColour = ColourValue.Black;

            this.ForceUpdate();
        }

        #endregion Constructors

        #region Properties

        #region Public Properties

        public ColourValue Colour
        {
            get
            {
                return this.fogColour;
            }

            set
            {
                bool different =
                    System.Math.Abs(this.fogColour.r - value.r) > 0.001f ||
                    System.Math.Abs(this.fogColour.g - value.g) > 0.001f ||
                    System.Math.Abs(this.fogColour.b - value.b) > 0.001f ||
                    System.Math.Abs(this.fogColour.a - value.a) > 0.001f;

                if (different)
                {
                    for (int i = 0; i < this.passFogParams.Count; i++)
                    {
                        this.passFogParams[i].FogColour.Set(this.passFogParams[i].FpParams, value);
                    }

                    this.fogColour = value;
                    this.UpdateSkyFogging();
                }
            }
        }

        public float Density
        {
            get
            {
                return this.density;
            }

            set
            {
                if (System.Math.Abs(this.density - value) > 0.000001f)
                {
                    for (int i = 0; i < this.passFogParams.Count; i++)
                    {
                        this.passFogParams[i].FogDensity.Set(this.passFogParams[i].FpParams, value);
                    }

                    this.density = value;
                }

                this.UpdateSkyFogging();
            }
        }

        public float GroundLevel
        {
            get
            {
                return this.groundLevel;
            }

            set
            {
                if (System.Math.Abs(this.groundLevel - value) > 0.000001)
                {
                    for (int i = 0; i < this.passFogParams.Count; i++)
                    {
                        this.passFogParams[i].FogGroundLevel.Set(this.passFogParams[i].FpParams, value);
                    }

                    this.groundLevel = value;
                }

                this.UpdateSkyFogging();
            }
        }

        public uint QueryFlags
        {
            get
            {
                return this.domeEntity.QueryFlags;
            }

            set
            {
                this.domeEntity.QueryFlags = value;
            }
        }

        public float VerticalDecay
        {
            get
            {
                return this.verticalDecay;
            }

            set
            {
                if (System.Math.Abs(this.verticalDecay - value) > 0.000001f)
                {
                    for (int i = 0; i < this.passFogParams.Count; i++)
                    {
                        this.passFogParams[i].FogVerticalDecay.Set(this.passFogParams[i].FpParams, value);
                    }

                    this.verticalDecay = value;
                }

                this.UpdateSkyFogging();
            }
        }

        public uint VisibilityFlags
        {
            get
            {
                return this.domeEntity.VisibilityFlags;
            }

            set
            {
                this.domeEntity.VisibilityFlags = value;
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

        public void FindFogPassesByName()
        {
            this.FindFogPassesByName(DefaultPassName);
        }

        public void FindFogPassesByName(string passName)
        {
            MaterialManager matManager = MaterialManager.Singleton;
            foreach (ResourcePtr r in matManager.GetResourceIterator())
            {
                Material mat = (MaterialPtr)r;
                for (ushort i = 0; i < mat.NumTechniques; i++)
                {
                    Technique tech = mat.GetTechnique(i);

                    for (ushort j = 0; j < tech.NumPasses; j++)
                    {
                        Pass pass = tech.GetPass(j);
                        if (pass.Name == passName)
                        {
                            this.passes.Add(pass);
                        }
                    }
                }
            }

            this.ForceUpdate();
        }

        public void ForceUpdate()
        {
            this.UpdatePassFogParams();

            for (int i = 0; i < this.passFogParams.Count; i++)
            {
                PassFogParams param = this.passFogParams[i];
                param.FogDensity.Set(param.FpParams, this.density);
                param.FogVerticalDecay.Set(param.FpParams, this.verticalDecay);
                param.FogGroundLevel.Set(param.FpParams, this.groundLevel);
                param.FogColour.Set(param.FpParams, this.fogColour);
            }

            this.UpdateSkyFogging();
        }

        public List<Pass> GetPasses()
        {
            return this.passes;
        }

        public override void NotifyCameraChanged(Camera cam)
        {
            base.NotifyCameraChanged(cam);

            // Send camera height to shader.
            float cameraHeight = cam.DerivedPosition.DotProduct(this.domeNode._getDerivedOrientation() * Vector3.UNIT_Y);
            this.domeParams.CameraHeight.Set(this.domeParams.FpParams, cameraHeight);
        }

        #endregion Public Methods

        #region Protected Methods

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                // Disable passes.
                this.Density = 0;
                this.domeNode.DetachObject(this.domeEntity);
                this.sceneMgr.DestroyEntity(this.domeEntity);
                this.domeEntity = null;
                this.domeNode.ParentSceneNode.RemoveAndDestroyChild(this.domeNode.Name);
                this.domeNode = null;
                this.sceneMgr = null;
                MaterialManager.Singleton.Remove(this.domeMaterial.Handle);
            }
        }

        protected override void SetFarRadius(float radius)
        {
            base.SetFarRadius(radius);
            this.domeNode.SetScale(Vector3.UNIT_SCALE * radius / 50.0f);
        }

        #endregion Protected Methods

        #region Private Methods

        private void UpdatePassFogParams()
        {
            this.passFogParams = new List<PassFogParams>();
            for (int i = 0; i < this.passes.Count; i++)
            {
                PassFogParams pfp = new PassFogParams(this.passes[i].GetFragmentProgramParameters());
                if (!this.passFogParams.Contains(pfp))
                {
                    this.passFogParams.Add(pfp);
                }
            }

            // TODO: sort and unique
            //  std::sort(mPassFogParams.begin(), mPassFogParams.end(), PassFogParams::lessThanByParams);
            //  std::unique(mPassFogParams.begin(), mPassFogParams.end(), PassFogParams::equalByParams);
        }

        private void UpdateSkyFogging()
        {
            this.domeParams.FogDensity.Set(this.domeParams.FpParams, this.density);
            this.domeParams.FogVerticalDecay.Set(this.domeParams.FpParams, this.verticalDecay);
            this.domeParams.FogGroundLevel.Set(this.domeParams.FpParams, this.groundLevel);
            this.domeParams.FogColour.Set(this.domeParams.FpParams, this.fogColour);
        }

        #endregion Private Methods

        #endregion Methods

        #region Nested Types

        private class DomeFogParams : FogParamsBase
        {
            #region Constructors

            public DomeFogParams()
            {
                this.CameraHeight = new FastGpuParamRef();
            }

            #endregion Constructors

            #region Properties

            #region Public Properties

            public FastGpuParamRef CameraHeight
            {
                get; set;
            }

            #endregion Public Properties

            #endregion Properties

            #region Methods

            #region Public Methods

            public override void Setup(GpuProgramParametersSharedPtr fpParams)
            {
                base.Setup(fpParams);
                this.CameraHeight.Bind(fpParams, "cameraHeight");
            }

            #endregion Public Methods

            #endregion Methods
        }

        private class FogParamsBase
        {
            #region Constructors

            public FogParamsBase()
            {
                this.FogColour = new FastGpuParamRef();
                this.FogDensity = new FastGpuParamRef();
                this.FogGroundLevel = new FastGpuParamRef();
                this.FogVerticalDecay = new FastGpuParamRef();
            }

            #endregion Constructors

            #region Properties

            #region Public Properties

            public FastGpuParamRef FogColour
            {
                get; set;
            }

            public FastGpuParamRef FogDensity
            {
                get; set;
            }

            public FastGpuParamRef FogGroundLevel
            {
                get; set;
            }

            public FastGpuParamRef FogVerticalDecay
            {
                get; set;
            }

            public GpuProgramParametersSharedPtr FpParams
            {
                get; set;
            }

            #endregion Public Properties

            #endregion Properties

            #region Methods

            #region Public Methods

            public virtual void Setup(GpuProgramParametersSharedPtr fpParams)
            {
                this.FpParams = fpParams;
                this.FogDensity.Bind(fpParams, "fogDensity");
                this.FogVerticalDecay.Bind(fpParams, "fogVerticalDecay");
                this.FogGroundLevel.Bind(fpParams, "fogGroundLevel");
                this.FogColour.Bind(fpParams, "fogColour");
            }

            #endregion Public Methods

            #endregion Methods
        }

        private class PassFogParams : FogParamsBase
        {
            #region Constructors

            public PassFogParams(GpuProgramParametersSharedPtr fpParams)
            {
                Setup(fpParams);
            }

            #endregion Constructors

            #region Other

            /*
            public static bool equalByParams(PassFogParams a, PassFogParams b)
            {
                return a.fpParams == b.fpParams;
            }

            public static bool lessThanByParams(PassFogParams a, PassFogParams b)
            {
                return a.fpParams <= b.fpParams;
            }
             */

            #endregion Other
        }

        #endregion Nested Types
    }
}