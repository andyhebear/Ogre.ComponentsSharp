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

    public class FlatCloudLayer : IDisposable
    {
        #region Fields

        /// Current cloud blend position; from 0 to mNoiseTextureNames.size()
        private double cloudBlendPos;

        /// Value passed to setCloudCover (before lookup).
        private float cloudCover;
        private Image cloudCoverLookup;

        /// Filename of mCloudCoverLookup
        private string cloudCoverLookupFileName;
        private float cloudCoverVisibilityThreshold;
        private Vector2 cloudDetailOffset;
        private Vector2 cloudMassOffset;
        private float cloudUVFactor;

        /// Current index in the set of textures.
        /// Cached to avoid setting textures every frame.
        private int currentTextureIndex;
        private Entity entity;
        private Vector3 fadeDistMeasurementVector;
        private float farFadeDist;
        private ColourValue fogColour;
        private float height;
        private float heightRedFactor;

        // Note: objects are destroyed in reverse order of declaration.
        // This means that objects must be ordered by dependency.
        // Cloned cloud material.
        private Material material;
        private Mesh mesh;

        // Mesh parameters.
        private bool meshDirty;
        private float meshWidth, meshHeight;
        private int meshWidthSegments, meshHeightSegments;
        private float nearFadeDist;
        private SceneNode node;

        /// Names of noise textures.
        private List<string> noiseTextureNames = new List<string>();
        private Params param = new Params();

        /// Pointer to scene manager.
        private SceneManager sceneMgr;
        private Vector3 sunDirection;
        private ColourValue sunLightColour;
        private ColourValue sunSphereColour;

        #endregion Fields

        #region Constructors

        public FlatCloudLayer(SceneManager sceneMgr, SceneNode cloudRoot)
            : this(sceneMgr, cloudRoot, true)
        {
        }

        public FlatCloudLayer(SceneManager sceneMgr, SceneNode cloudRoot, bool ensureGeo)
        {
            string uniqueId = this.GetHashCode().ToString();
            string materialName = "Caelum/FlatCloudLayer/Material/" + uniqueId;

            // Clone material
            Material originalMaterial = ((MaterialPtr)MaterialManager.Singleton.GetByName("CaelumLayeredClouds")).Target;

            if (originalMaterial == null)
            {
                throw new Exception("Can't find material resource \"CaelumLayeredClouds\" FlatCloudLayer");
            }

            this.material = originalMaterial.Clone(materialName);
            this.material.Load();

            if (this.material.GetBestTechnique() == null)
            {
                throw new Exception("Can't load flat cloud layer material: FlatCloudLayer");
            }

            // Ignore missing shader parameters in clones material.
            this.param.Setup(
                this.material.GetTechnique(0).GetPass(0).GetVertexProgramParameters(),
                this.material.GetTechnique(0).GetPass(0).GetFragmentProgramParameters());

            // Create the scene node.
            this.sceneMgr = sceneMgr;
            this.node = cloudRoot.CreateChildSceneNode();
            this.node.Position = Vector3.ZERO;

            // Noise texture names are fixed.
            this.noiseTextureNames = new List<string>();
            this.noiseTextureNames.Add("noise1.dds");
            this.noiseTextureNames.Add("noise2.dds");
            this.noiseTextureNames.Add("noise3.dds");
            this.noiseTextureNames.Add("noise4.dds");

            // Invalid; will reset on first opportunity.
            this.currentTextureIndex = -1;

            // By default height is 0; the user is expected to change this.
            this.Height = 0;

            // Reset parameters. This is relied upon to initialize most fields.
            this.Reset();

            // Ensure geometry; don't wait for first update.
            if (ensureGeo)
            {
                this.EnsureGeometry();
            }
        }

        #endregion Constructors

        #region Properties

        #region Public Properties

        public double CloudBlendPos
        {
            get
            {
                return this.cloudBlendPos;
            }

            set
            {
                this.cloudBlendPos = value;
                int textureCount = this.noiseTextureNames.Count;

                // Convert to int and bring to [0, textureCount)
                int currentTextureIndex = (int)System.Math.Floor(this.cloudBlendPos);
                currentTextureIndex = ((currentTextureIndex % textureCount) + textureCount) % textureCount;

                // Check if we have to change textures.
                if (this.currentTextureIndex != currentTextureIndex)
                {
                    string texture1 = this.noiseTextureNames[currentTextureIndex];
                    string texture2 = this.noiseTextureNames[(currentTextureIndex + 1) % textureCount];

                    Pass pass = this.material.GetBestTechnique().GetPass(0);
                    pass.GetTextureUnitState(0).SetTextureName(texture1);
                    pass.GetTextureUnitState(1).SetTextureName(texture2);
                    this.currentTextureIndex = currentTextureIndex;
                }

                double cloudMassBlend = this.cloudBlendPos % 1;
                this.param.CloudMassBlend.Set(this.param.FpParams, (float)cloudMassBlend);
            }
        }

        public float CloudBlendTime
        {
            get; set;
        }

        public float CloudCover
        {
            get
            {
                return this.cloudCover;
            }

            set
            {
                this.cloudCover = value;
                float cloudCoverageThreshold = 0;
                if (this.cloudCoverLookup != null)
                {
                    cloudCoverageThreshold = InternalUtilities.GetInterpolatedColour(value, 1, this.cloudCoverLookup, false).r;
                }
                else
                {
                    cloudCoverageThreshold = 1 - value;
                }

                this.param.CloudCoverageThreshold.Set(this.param.FpParams, cloudCoverageThreshold);
                this.UpdateVisibilityThreshold();
            }
        }

        public string CloudCoverLookup
        {
            get
            {
                return this.cloudCoverLookupFileName;
            }

            set
            {
                this.cloudCoverLookup = new Image();
                this.cloudCoverLookup.Load(value, CaelumSystem.ResourceGroupName);
                this.cloudCoverLookupFileName = value;
            }
        }

        public float CloudCoverVisibilityThreshold
        {
            get
            {
                return this.cloudCoverVisibilityThreshold;
            }

            set
            {
                this.cloudCoverVisibilityThreshold = value;
                this.UpdateVisibilityThreshold();
            }
        }

        public Vector2 CloudSpeed
        {
            get; set;
        }

        public float CloudUVFactor
        {
            get
            {
                return this.cloudUVFactor;
            }

            set
            {
                this.param.CloudUVFactor.Set(this.param.FpParams, this.cloudUVFactor = value);
            }
        }

        public Vector3 FadeDistMeasurementVector
        {
            get
            {
                return this.fadeDistMeasurementVector;
            }

            set
            {
                this.param.FadeDistMeasurementVector.Set(this.param.FpParams, this.fadeDistMeasurementVector = value);
            }
        }

        public float FarFadeDist
        {
            get
            {
                return this.farFadeDist;
            }

            set
            {
                this.param.FarFadeDist.Set(this.param.FpParams, this.farFadeDist = value);
            }
        }

        public ColourValue FogColour
        {
            get
            {
                return this.fogColour;
            }

            set
            {
                this.param.FogColour.Set(this.param.FpParams, this.fogColour = value);
            }
        }

        public float Height
        {
            get
            {
                return this.height;
            }

            set
            {
                this.node.Position = new Vector3(0, value, 0);
                this.height = value;
                this.param.LayerHeight.Set(this.param.FpParams, value);
            }
        }

        public float HeightRedFactor
        {
            get
            {
                return this.heightRedFactor;
            }

            set
            {
                this.param.HeightRedFactor.Set(this.param.FpParams, this.heightRedFactor = value);
            }
        }

        public float MeshHeight
        {
            get
            {
                return this.meshHeight;
            }

            set
            {
                this.meshHeight = value;
                this.InvalidateGeometry();
            }
        }

        public int MeshHeightSegments
        {
            get
            {
                return this.meshHeightSegments;
            }

            set
            {
                this.meshHeightSegments = value;
                this.InvalidateGeometry();
            }
        }

        public float MeshWidth
        {
            get
            {
                return this.meshWidth;
            }

            set
            {
                this.meshWidth = value;
                this.InvalidateGeometry();
            }
        }

        public int MeshWidthSegments
        {
            get
            {
                return this.meshWidthSegments;
            }

            set
            {
                this.meshWidthSegments = value;
                this.InvalidateGeometry();
            }
        }

        public float NearFadeDist
        {
            get
            {
                return this.nearFadeDist;
            }

            set
            {
                this.param.NearFadeDist.Set(this.param.FpParams, this.nearFadeDist = value);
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

        public Vector3 SunDirection
        {
            get
            {
                return this.sunDirection;
            }

            set
            {
                this.sunDirection = value;
                this.param.VpSunDirection.Set(this.param.VpParams, value);
                this.param.FpSunDirection.Set(this.param.FpParams, value);
            }
        }

        public ColourValue SunLightColour
        {
            get
            {
                return this.sunLightColour;
            }

            set
            {
                this.param.SunLightColour.Set(this.param.FpParams, this.sunLightColour = value);
            }
        }

        public ColourValue SunSphereColour
        {
            get
            {
                return this.sunSphereColour;
            }

            set
            {
                this.param.SunSphereColour.Set(this.param.FpParams, this.sunSphereColour = value);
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

        public void AdvanceAnimation(double timePassed)
        {
            // Move clouds.
            this.SetCloudMassOffset(this.cloudMassOffset + ((float)timePassed * this.CloudSpeed));
            this.SetCloudDetailOffset(this.cloudDetailOffset - ((float)timePassed * this.CloudSpeed));

            // Animate cloud blending.
            this.CloudBlendPos += timePassed / this.CloudBlendTime;
        }

        public void DisableCloudCoverLookup()
        {
            this.cloudCoverLookup.Dispose();
            this.cloudCoverLookupFileName = string.Empty;
        }

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        public void EnsureGeometry()
        {
            if (!this.meshDirty)
            {
                return;
            }

            // Generate unique names based on pointer.
            string uniqueId = this.GetHashCode().ToString();
            string planeMeshName = "Caelum/FlatCloudLayer/Plane/" + uniqueId;
            string entityName = "Caelum/FlatCloudLayer/Entity/" + uniqueId;

            /*
            LogManager::getSingleton().logMessage(
                "Creating cloud layer mesh " +
                StringConverter::toString(mMeshWidthSegments) + "x" +
                StringConverter::toString(mMeshHeightSegments) + " segments");
             */

            // Recreate mesh.
            Plane meshPlane = new Plane(new Vector3(1, 1, 0), new Vector3(1, 1, 1), new Vector3(0, 1, 1));
            this.mesh = MeshManager.Singleton.CreatePlane(
                planeMeshName,
                CaelumSystem.ResourceGroupName,
                meshPlane,
                this.meshWidth,
                this.meshHeight,
                this.meshWidthSegments,
                this.meshHeightSegments,
                false,
                1,
                1.0f,
                1.0f,
                Vector3.UNIT_X);

            // Recreate entity.
            this.entity = this.sceneMgr.CreateEntity(entityName, this.mesh.Name);
            this.entity.SetMaterialName(this.material.Name);

            // Reattach entity.
            this.node.AttachObject(this.entity);

            // Mark done.
            this.meshDirty = false;
        }

        public void InvalidateGeometry()
        {
            this.meshDirty = true;
        }

        public void Reset()
        {
            this.InvalidateGeometry();
            this.SetMeshParameters(10000000, 10000000, 10, 10);

            this.CloudCoverLookup = "CloudCoverLookup.png";
            this.CloudCover = 0.3f;
            this.CloudCoverVisibilityThreshold = 0.001f;

            this.SetCloudMassOffset(new Vector2(0, 0));
            this.SetCloudDetailOffset(new Vector2(0, 0));
            this.CloudBlendTime = 3600 * 24;
            this.CloudBlendPos = 0.5f;

            this.CloudSpeed = new Vector2(0.000005f, -0.000009f);

            this.CloudUVFactor = 150;
            this.HeightRedFactor = 100000;

            this.SetFadeDistances(10000, 140000);
            this.FadeDistMeasurementVector = new Vector3(0, 1, 1);

            this.SunDirection = Vector3.UNIT_Y;
            this.FogColour = ColourValue.Black;
            this.SunLightColour = ColourValue.White;
            this.SunSphereColour = ColourValue.White;
        }

        public void SetFadeDistances(float nearValue, float farValue)
        {
            this.NearFadeDist = nearValue;
            this.FarFadeDist = farValue;
        }

        public void SetMeshParameters(float meshWidth, float meshHeight, int meshWidthSegments, int meshHeightSegments)
        {
            bool invalidate =
                (this.meshWidthSegments != meshWidthSegments) ||
                (this.meshHeightSegments != meshHeightSegments) ||
                (Math.Abs(meshWidth - meshWidth) > 0.001) ||
                (Math.Abs(meshHeight - meshHeight) > 0.001);

            this.meshWidth = meshWidth;
            this.meshHeight = meshHeight;
            this.meshWidthSegments = meshWidthSegments;
            this.meshHeightSegments = meshHeightSegments;
            if (invalidate)
            {
                this.InvalidateGeometry();
            }
        }

        public void Update(
            double timePassed,
            Vector3 sunDirection,
            ColourValue sunLightColour,
            ColourValue fogColour,
            ColourValue sunSphereColour)
        {
            // Advance animation
            this.AdvanceAnimation(timePassed);

            // Set parameters.
            this.SunDirection = sunDirection;
            this.SunLightColour = sunLightColour;
            this.SunSphereColour = sunSphereColour;
            this.FogColour = fogColour;

            this.EnsureGeometry();

            this.UpdateVisibilityThreshold();
        }

        #endregion Public Methods

        #region Protected Methods

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (this.node != null)
                {
                    this.node.DetachObject(this.entity);
                }

                if (this.mesh != null)
                {
                    MeshManager.Singleton.Remove(this.mesh.Handle);
                    this.mesh.Dispose();
                    this.mesh = null;
                }

                if (this.entity != null)
                {
                    this.sceneMgr.DestroyEntity(this.entity);
                    this.entity.Dispose();
                    this.entity = null;
                }

                MaterialManager.Singleton.Remove(this.material.Handle);
                this.DisableCloudCoverLookup();
            }
        }

        #endregion Protected Methods

        #region Private Methods

        private void SetCloudDetailOffset(Vector2 cloudDetailOffset)
        {
            this.cloudDetailOffset = cloudDetailOffset;
            this.param.CloudDetailOffset.Set(this.param.FpParams, new Vector3(cloudDetailOffset.x, cloudDetailOffset.y, 0));
        }

        private void SetCloudMassOffset(Vector2 cloudMassOffset)
        {
            this.cloudMassOffset = cloudMassOffset;
            this.param.CloudMassOffset.Set(this.param.FpParams, new Vector3(cloudMassOffset.x, cloudMassOffset.y, 0));
        }

        private void UpdateVisibilityThreshold()
        {
            if (this.entity != null)
            {
                this.entity.Visible = this.CloudCover > this.CloudCoverVisibilityThreshold;
            }
        }

        #endregion Private Methods

        #endregion Methods

        #region Nested Types

        private class Params
        {
            #region Constructors

            public Params()
            {
                this.CloudCoverageThreshold = new FastGpuParamRef();
                this.CloudDetailOffset = new FastGpuParamRef();
                this.CloudMassBlend = new FastGpuParamRef();
                this.CloudMassOffset = new FastGpuParamRef();
                this.CloudUVFactor = new FastGpuParamRef();
                this.FadeDistMeasurementVector = new FastGpuParamRef();
                this.FarFadeDist = new FastGpuParamRef();
                this.FogColour = new FastGpuParamRef();
                this.FpSunDirection = new FastGpuParamRef();
                this.HeightRedFactor = new FastGpuParamRef();
                this.LayerHeight = new FastGpuParamRef();
                this.NearFadeDist = new FastGpuParamRef();
                this.SunLightColour = new FastGpuParamRef();
                this.SunSphereColour = new FastGpuParamRef();
                this.VpSunDirection = new FastGpuParamRef();
            }

            #endregion Constructors

            #region Properties

            #region Public Properties

            public FastGpuParamRef CloudCoverageThreshold
            {
                get; set;
            }

            public FastGpuParamRef CloudDetailOffset
            {
                get; set;
            }

            public FastGpuParamRef CloudMassBlend
            {
                get; set;
            }

            public FastGpuParamRef CloudMassOffset
            {
                get; set;
            }

            public FastGpuParamRef CloudUVFactor
            {
                get; set;
            }

            public FastGpuParamRef FadeDistMeasurementVector
            {
                get; set;
            }

            public FastGpuParamRef FarFadeDist
            {
                get; set;
            }

            public FastGpuParamRef FogColour
            {
                get; set;
            }

            public GpuProgramParametersSharedPtr FpParams
            {
                get; set;
            }

            public FastGpuParamRef FpSunDirection
            {
                get; set;
            }

            public FastGpuParamRef HeightRedFactor
            {
                get; set;
            }

            public FastGpuParamRef LayerHeight
            {
                get; set;
            }

            public FastGpuParamRef NearFadeDist
            {
                get; set;
            }

            public FastGpuParamRef SunLightColour
            {
                get; set;
            }

            public FastGpuParamRef SunSphereColour
            {
                get; set;
            }

            public GpuProgramParametersSharedPtr VpParams
            {
                get; set;
            }

            public FastGpuParamRef VpSunDirection
            {
                get; set;
            }

            #endregion Public Properties

            #endregion Properties

            #region Methods

            #region Public Methods

            public void Setup(GpuProgramParametersSharedPtr vpParams, GpuProgramParametersSharedPtr fpParams)
            {
                this.VpParams = vpParams;
                this.FpParams = fpParams;
                this.CloudCoverageThreshold.Bind(fpParams, "cloudCoverageThreshold");
                this.CloudMassOffset.Bind(fpParams, "cloudMassOffset");
                this.CloudDetailOffset.Bind(fpParams, "cloudDetailOffset");
                this.CloudMassBlend.Bind(fpParams, "cloudMassBlend");
                this.VpSunDirection.Bind(vpParams, "sunDirection");
                this.FpSunDirection.Bind(fpParams, "sunDirection");
                this.SunLightColour.Bind(fpParams, "sunLightColour");
                this.SunSphereColour.Bind(fpParams, "sunSphereColour");
                this.FogColour.Bind(fpParams, "fogColour");
                this.LayerHeight.Bind(fpParams, "layerHeight");
                this.CloudUVFactor.Bind(fpParams, "cloudUVFactor");
                this.HeightRedFactor.Bind(fpParams, "heightRedFactor");
                this.NearFadeDist.Bind(fpParams, "nearFadeDist");
                this.FarFadeDist.Bind(fpParams, "farFadeDist");
                this.FadeDistMeasurementVector.Bind(fpParams, "fadeDistMeasurementVector");
            }

            #endregion Public Methods

            #endregion Methods
        }

        #endregion Nested Types
    }
}