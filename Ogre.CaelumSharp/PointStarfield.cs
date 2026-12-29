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

    public class PointStarfield : CameraBoundElement, IDisposable
    {
        #region Fields

        public const int BrightStarCatalogueSize = 9110;
        public const string StarfieldMaterialName = "Caelum/StarPoint";

        public static readonly Degree DefaultObserverPositionRebuildDelta = new Degree(0.1f);

        /// Manual object for drawing.
        private ManualObject manualObj;

        /// Cloned material
        private Material material;

        /// Node for the starfield
        private SceneNode node;
        private Degree observerLatitude, observerLongitude;
        private Degree observerPositionRebuildDelta;
        private Params param = new Params();

        /// Star data.
        private List<Star> stars = new List<Star>();
        private bool validGeometry;

        #endregion Fields

        #region Constructors

        public PointStarfield(SceneManager sceneMgr, SceneNode caelumRootNode)
            : this(sceneMgr, caelumRootNode, true)
        {
        }

        public PointStarfield(SceneManager sceneMgr, SceneNode caelumRootNode, bool initWithCatalogue)
        {
            this.Mag0PixelSize = 16;
            this.MinPixelSize = 4;
            this.MaxPixelSize = 6;
            this.MagnitudeScale = (float)System.Math.Pow(100, 0.2);
            this.observerLatitude = 45;
            this.observerLongitude = 0;
            this.observerPositionRebuildDelta = DefaultObserverPositionRebuildDelta;

            string uniqueId = this.GetHashCode().ToString();

            Material scriptMaterial = (MaterialPtr)MaterialManager.Singleton.GetByName(StarfieldMaterialName);

            if (scriptMaterial == null)
            {
                throw new Exception("Can't find point starfield material: PointStarfield");
            }

            this.material = scriptMaterial.Clone(StarfieldMaterialName + uniqueId);
            this.material.Load();
            if (this.material.GetBestTechnique() == null)
            {
                throw new Exception("Can't load point starfield material: PointStarfield");
            }

            this.param.Setup(this.material.GetTechnique(0).GetPass(0).GetVertexProgramParameters());

            // We use a separate data source.
            string objName = "Caelum/PointStarfield/" + uniqueId;
            this.manualObj = sceneMgr.CreateManualObject(objName);
            this.manualObj.Dynamic = false;
            this.manualObj.RenderQueueGroup = (byte)CaelumRenderQueueGroupId.StarField;
            sceneMgr.RenderQueue.GetQueueGroup((byte)CaelumRenderQueueGroupId.StarField).ShadowsEnabled = false;
            this.manualObj.CastShadows = false;

            this.node = caelumRootNode.CreateChildSceneNode();
            this.node.AttachObject(this.manualObj);

            if (initWithCatalogue)
            {
                this.AddBrightStarCatalogue();
            }
        }

        #endregion Constructors

        #region Properties

        #region Public Properties

        public float Mag0PixelSize
        {
            get; set;
        }

        public float MagnitudeScale
        {
            get; set;
        }

        public float MaxPixelSize
        {
            get; set;
        }

        public float MinPixelSize
        {
            get; set;
        }

        public Degree ObserverLatitude
        {
            get
            {
                return this.observerLatitude;
            }

            set
            {
                if (!Mogre.Math.RealEqual(this.observerLatitude.ValueDegrees, value.ValueDegrees, this.ObserverPositionRebuildDelta.ValueDegrees))
                {
                    this.observerLatitude = value;
                    this.InvalidateGeometry();
                }
            }
        }

        public Degree ObserverLongitude
        {
            get
            {
                return this.observerLongitude;
            }

            set
            {
                if (!Mogre.Math.RealEqual(this.observerLongitude.ValueDegrees, value.ValueDegrees, this.ObserverPositionRebuildDelta.ValueDegrees))
                {
                    this.observerLongitude = value;
                    this.InvalidateGeometry();
                }
            }
        }

        public Degree ObserverPositionRebuildDelta
        {
            get
            {
                return this.observerPositionRebuildDelta;
            }

            set
            {
                this.observerPositionRebuildDelta = value;
            }
        }

        public uint QueryFlags
        {
            get
            {
                return this.manualObj.QueryFlags;
            }

            set
            {
                this.manualObj.QueryFlags = value;
            }
        }

        public uint VisibilityFlags
        {
            get
            {
                return this.manualObj.VisibilityFlags;
            }

            set
            {
                this.manualObj.VisibilityFlags = value;
            }
        }

        #endregion Public Properties

        #endregion Properties

        #region Methods

        #region Public Methods

        public void AddBrightStarCatalogue()
        {
            this.AddBrightStarCatalogue(BrightStarCatalogueSize);
        }

        public void AddBrightStarCatalogue(int count)
        {
            if (count < BrightStarCatalogueSize)
            {
                // Only sort if we don't add everything.
                // It would be lovely if the catalogue was already sorted.
                List<KeyValuePair<double, int>> vec = new List<KeyValuePair<double, int>>(BrightStarCatalogueSize);
                for (int i = 0; i < BrightStarCatalogueSize; i++)
                {
                    vec.Add(new KeyValuePair<double, int>(StarCatalogue.BrightStarCatalogue[i].Magnitude, i));
                }

                vec.Sort();

                for (int i = 0; i < count; i++)
                {
                    this.AddStar(StarCatalogue.BrightStarCatalogue[vec[i].Value]);
                }
            }
            else
            {
                for (int i = 0; i < BrightStarCatalogueSize; i++)
                {
                    this.AddStar(StarCatalogue.BrightStarCatalogue[i]);
                }
            }

            this.NotifyStarVectorChanged();
        }

        public void AddRandomStars(int count)
        {
            for (int i = 0; i < count; ++i)
            {
                // Generate a vector inside a sphere
                Vector3 pos;
                do
                {
                    pos.x = this.RandFloat(-1, 1);
                    pos.y = this.RandFloat(-1, 1);
                    pos.z = this.RandFloat(-1, 1);
                }
                while (pos.SquaredLength >= 1);

                // Convert to rasc/decl angles.
                float rasc, decl, dist;
                Astronomy.ConvertRectangularToSpherical(pos.x, pos.y, pos.z, out rasc, out decl, out dist);

                // This mag. distribution is wrong.
                Star s = new Star(new Degree(decl), (float)((6 * pos.SquaredLength) + 1.5), new Degree(rasc));
                this.stars.Add(s);
            }

            this.NotifyStarVectorChanged();
        }

        public void AddStar(BrightStarCatalogueEntry entry)
        {
            Degree ra = new Degree((float)((360 / 24.0f) * (Math.Abs(entry.RightAscensionHour) + (entry.RightAscensionMinute / 60.0f) + (entry.RightAscensionSecond / 3600.0f))));
            Degree dc = new Degree((float)(Math.Sign(entry.DeclinationDegrees) * (Math.Abs(entry.DeclinationDegrees) + (entry.DeclinationMinutes / 60.0f) + (entry.DeclinationSeconds / 3600.0f))));
            Star s = new Star(dc, (float)entry.Magnitude, ra);
            this.stars.Add(s);

            this.NotifyStarVectorChanged();
        }

        public void ClearAllStars()
        {
            this.stars.Clear();
            this.NotifyStarVectorChanged();
        }

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        public void EnsureGeometry()
        {
            if (this.validGeometry)
            {
                return;
            }

            LogManager.Singleton.LogMessage("Caelum: Recomputing starfield geometry.");

            int starCount = this.stars.Count;

            this.manualObj.Clear();
            this.manualObj.EstimateVertexCount((uint)(6 * starCount));
            this.manualObj.Begin(this.material.Name, RenderOperation.OperationTypes.OT_TRIANGLE_LIST);

            for (int i = 0; i < starCount; ++i)
            {
                Star star = this.stars[i];

                // Determine position at J2000
                float azm, alt;
                Astronomy.ConvertEquatorialToHorizontal(
                    Astronomy.J2000,
                    this.observerLatitude.ValueDegrees,
                    this.observerLongitude.ValueDegrees,
                    star.RightAscension.ValueDegrees,
                    star.Declination.ValueDegrees,
                    out azm,
                    out alt);

                Vector3 pos;
                pos.z = -Mogre.Math.Cos(new Degree(azm)) * Mogre.Math.Cos(new Degree(alt));
                pos.x = Mogre.Math.Sin(new Degree(azm)) * Mogre.Math.Cos(new Degree(alt));
                pos.y = -Mogre.Math.Sin(new Degree(alt));

                // mManualObj->colour (ColourValue::White);
                this.manualObj.Position(pos);
                this.manualObj.TextureCoord(+1, -1, star.Magnitude);
                this.manualObj.Position(pos);
                this.manualObj.TextureCoord(+1, +1, star.Magnitude);
                this.manualObj.Position(pos);
                this.manualObj.TextureCoord(-1, -1, star.Magnitude);

                this.manualObj.Position(pos);
                this.manualObj.TextureCoord(-1, -1, star.Magnitude);
                this.manualObj.Position(pos);
                this.manualObj.TextureCoord(+1, +1, star.Magnitude);
                this.manualObj.Position(pos);
                this.manualObj.TextureCoord(-1, +1, star.Magnitude);
            }

            this.manualObj.End();

            // Set infinite bounds on the starfield.
            AxisAlignedBox box = new AxisAlignedBox();
            box.SetInfinite();
            this.manualObj.BoundingBox = box;

            this.validGeometry = true;
        }

        public void InvalidateGeometry()
        {
            this.validGeometry = false;
        }

        public override void NotifyCameraChanged(Camera cam)
        {
            base.NotifyCameraChanged(cam);

            // Shader params are changed for every camera.
            Pass pass = this.material.GetBestTechnique().GetPass(0);
            GpuProgramParameters fpparams = pass.GetFragmentProgramParameters();
            GpuProgramParameters vpparams = pass.GetVertexProgramParameters();

            int height = cam.Viewport.ActualHeight;
            int width = cam.Viewport.ActualWidth;
            float pixFactor = 1.0f / width;
            float magScale = (float)(-System.Math.Log(this.MagnitudeScale) / 2);
            float mag0Size = this.Mag0PixelSize * pixFactor;
            float minSize = this.MinPixelSize * pixFactor;
            float maxSize = this.MaxPixelSize * pixFactor;
            float aspectRatio = (float)width / height;

            // These params are relative to the size of the screen.
            this.param.Mag_scale.Set(this.param.VpParams, magScale);
            this.param.Mag0_size.Set(this.param.VpParams, mag0Size);
            this.param.Min_size.Set(this.param.VpParams, minSize);
            this.param.Max_size.Set(this.param.VpParams, maxSize);
            this.param.Aspect_ratio.Set(this.param.VpParams, aspectRatio);
        }

        public void NotifyStarVectorChanged()
        {
            this.InvalidateGeometry();
        }

        public float RandFloat()
        {
            return (float)(new Random().NextDouble() / double.MaxValue);
        }

        public float RandFloat(float min, float max)
        {
            float f = this.RandFloat();
            return (min * (1 - f)) + (max * f);
        }

        public void Update(double time)
        {
            // This is probably wrong.
            Quaternion orientation = Quaternion.IDENTITY;
            orientation *= new Quaternion(new Radian(-this.observerLatitude + new Degree(90)), Vector3.UNIT_X);
            orientation *= new Quaternion(new Radian((float)(-time * 2 * Math.PI)), Vector3.UNIT_Y);
            this.node.Orientation = orientation;
            this.EnsureGeometry();
        }

        #endregion Public Methods

        #region Protected Methods

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (this.node != null)
                {
                    this.node.DetachObject(this.manualObj);
                }

                if (this.manualObj != null)
                {
                    this.manualObj.Dispose();
                    this.manualObj = null;
                }

                MaterialManager.Singleton.Remove(this.material.Handle);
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

        public struct Star
        {
            #region Constructors

            public Star(Degree declination, float magnitude, Degree rightAscension)
                : this()
            {
                this.Declination = declination;
                this.Magnitude = magnitude;
                this.RightAscension = rightAscension;
            }

            #endregion Constructors

            #region Properties

            #region Public Properties

            public Degree Declination
            {
                get; private set;
            }

            public float Magnitude
            {
                get; private set;
            }

            public Degree RightAscension
            {
                get; private set;
            }

            #endregion Public Properties

            #endregion Properties
        }

        public class Params
        {
            #region Constructors

            public Params()
            {
                this.Mag_scale = new FastGpuParamRef();
                this.Mag0_size = new FastGpuParamRef();
                this.Min_size = new FastGpuParamRef();
                this.Max_size = new FastGpuParamRef();
                this.Aspect_ratio = new FastGpuParamRef();
            }

            #endregion Constructors

            #region Properties

            #region Public Properties

            public FastGpuParamRef Aspect_ratio
            {
                get; set;
            }

            public FastGpuParamRef Mag0_size
            {
                get; set;
            }

            public FastGpuParamRef Mag_scale
            {
                get; set;
            }

            public FastGpuParamRef Max_size
            {
                get; set;
            }

            public FastGpuParamRef Min_size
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

            public void Setup(GpuProgramParametersSharedPtr vpParams)
            {
                this.VpParams = vpParams;
                this.Mag_scale.Bind(vpParams, "mag_scale");
                this.Mag0_size.Bind(vpParams, "mag0_size");
                this.Min_size.Bind(vpParams, "min_size");
                this.Max_size.Bind(vpParams, "max_size");
                this.Aspect_ratio.Bind(vpParams, "aspect_ratio");
            }

            #endregion Public Methods

            #endregion Methods
        }

        #endregion Nested Types
    }
}