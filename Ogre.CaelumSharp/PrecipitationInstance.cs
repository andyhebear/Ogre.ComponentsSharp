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

    public class PrecipitationInstance : IDisposable
    {
        #region Fields

        private bool autoCameraSpeed;
        private Vector3 cameraSpeed;
        private CompositorInstance compInst;
        private Camera lastCamera;
        private Vector3 lastCameraPosition;
        private Params param = new Params();
        private PrecipitationController parent;
        private Viewport viewport;

        #endregion Fields

        #region Constructors

        public PrecipitationInstance(PrecipitationController parent, Viewport viewport)
        {
            this.parent = parent;
            this.viewport = viewport;
            this.autoCameraSpeed = true;

            this.CreateCompositor();
        }

        #endregion Constructors

        #region Methods

        #region Public Methods

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        public bool GetAutoCameraSpeed()
        {
            return this.autoCameraSpeed;
        }

        public Vector3 GetCameraSpeed()
        {
            return this.cameraSpeed;
        }

        public CompositorInstance GetCompositorInstance()
        {
            return this.compInst;
        }

        public PrecipitationController GetParent()
        {
            return this.parent;
        }

        public Viewport GetViewport()
        {
            return this.viewport;
        }

        public void NotifyMaterialRender(uint pass_id, Material mat)
        {
            if (this.autoCameraSpeed)
            {
                Camera cam = this.viewport.Camera;
                Vector3 camPos = cam.DerivedPosition;
                if (cam != this.lastCamera)
                {
                    this.cameraSpeed = Vector3.ZERO;
                }
                else
                {
                    double timeDiff = this.parent.GetSecondsSinceLastFrame();
                    Vector3 posDiff = camPos - this.lastCameraPosition;

                    // Avoid division by 0 and keep old camera speed.
                    if (timeDiff > 1e-10)
                    {
                        this.cameraSpeed = posDiff / (float)timeDiff;
                    }
                    else
                    {
                        // Keep old camera speed.
                    }
                }

                this.lastCamera = cam;
                this.lastCameraPosition = camPos;
            }

            this.UpdateMaterialParams(mat, this.viewport.Camera, this.cameraSpeed);
        }

        public void NotifyMaterialSetup(uint pass_id, Material mat)
        {
            this.param.Setup(mat.GetTechnique(0).GetPass(0).GetFragmentProgramParameters());
        }

        public void SetAutoCameraSpeed()
        {
            this.autoCameraSpeed = true;
            this.cameraSpeed = Vector3.ZERO;
            this.lastCamera = null;
        }

        public void SetManualCameraSpeed(Vector3 value)
        {
            this.autoCameraSpeed = false;
            this.cameraSpeed = value;
        }

        public void UpdateMaterialParams(Material mat, Camera cam, Vector3 camSpeed)
        {
            // 4523.893416f is divisible with all the sine periods in the shader
            double appTime = this.parent.InternalTime % 4523.893416;

            ColourValue sceneColour = this.parent.SceneColour;
            float sceneLum = (sceneColour.r + sceneColour.g + sceneColour.b) / 3;
            this.param.PrecColor.Set(this.param.FpParams, ColourValue.White * sceneLum * this.parent.Colour);
            this.param.Intensity.Set(this.param.FpParams, this.parent.Intensity);
            this.param.DropSpeed.Set(this.param.FpParams, 0);

            Vector3 corner1, corner2, corner3, corner4;

            corner1 = cam.GetCameraToViewportRay(0, 0).Direction;
            corner2 = cam.GetCameraToViewportRay(1, 0).Direction;
            corner3 = cam.GetCameraToViewportRay(0, 1).Direction;
            corner4 = cam.GetCameraToViewportRay(1, 1).Direction;

            Vector3 precDir = (this.parent.Speed * this.parent.FallingDirection)
                + this.parent.WindSpeed
                - (camSpeed * this.parent.CameraSpeedScale);
            Quaternion quat = precDir.GetRotationTo(new Vector3(0, -1, 0));

            corner1 = quat * corner1;
            corner2 = quat * corner2;
            corner3 = quat * corner3;
            corner4 = quat * corner4;

            this.param.Corner1.Set(this.param.FpParams, corner1);
            this.param.Corner2.Set(this.param.FpParams, corner2);
            this.param.Corner3.Set(this.param.FpParams, corner3);
            this.param.Corner4.Set(this.param.FpParams, corner4);

            float fallSpeed = precDir.Length;

            this.param.DeltaX.Set(this.param.FpParams, new Vector3((float)Math.Sin(appTime) + 4.33f, (float)Math.Cos(appTime * 1.5) + 5.26f, (float)Math.Cos(appTime * 2.5)) * ((fallSpeed / 10) + 88.001f));
            this.param.DeltaY.Set(this.param.FpParams, new Vector3(0.6f, 1.0f, 1.4f) * fallSpeed * (float)appTime);

            if (mat.GetTechnique(0).GetPass(0).GetTextureUnitState(1).TextureName != this.parent.TextureName)
            {
                mat.GetTechnique(0).GetPass(0).GetTextureUnitState(1).SetTextureName(this.parent.TextureName);
            }
        }

        #endregion Public Methods

        #region Internal Methods

        internal void Update()
        {
            this.compInst.Enabled = this.ShouldBeEnabled();
        }

        #endregion Internal Methods

        #region Protected Methods

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                this.DestroyCompositor();
            }
        }

        #endregion Protected Methods

        #region Private Methods

        private void CreateCompositor()
        {
            // Check if nothing to do.
            if (this.compInst != null)
            {
                return;
            }

            CompositorManager compMgr = CompositorManager.Singleton;

            // Create the precipitation compositor.
            this.compInst = compMgr.AddCompositor(this.viewport, PrecipitationController.CompositorName);
            this.compInst.Enabled = false;
            this.compInst.NotifyMaterialRender += this.NotifyMaterialRender;
            this.compInst.NotifyMaterialSetup += this.NotifyMaterialSetup;
        }

        private void DestroyCompositor()
        {
            // Check if nothing to do.
            if (this.compInst == null)
            {
                return;
            }

            CompositorManager compMgr = CompositorManager.Singleton;

            // Remove the precipitation compositor.
            this.compInst.NotifyMaterialRender -= this.NotifyMaterialRender;
            this.compInst.NotifyMaterialSetup -= this.NotifyMaterialSetup;

            compMgr.RemoveCompositor(this.viewport, PrecipitationController.CompositorName);
            this.compInst = null;
        }

        private bool ShouldBeEnabled()
        {
            return this.parent.AutoDisableThreshold < 0 || this.parent.Intensity > this.parent.AutoDisableThreshold;
        }

        #endregion Private Methods

        #endregion Methods

        #region Nested Types

        private class Params
        {
            #region Constructors

            public Params()
            {
                this.PrecColor = new FastGpuParamRef();
                this.Intensity = new FastGpuParamRef();
                this.DropSpeed = new FastGpuParamRef();
                this.Corner1 = new FastGpuParamRef();
                this.Corner2 = new FastGpuParamRef();
                this.Corner3 = new FastGpuParamRef();
                this.Corner4 = new FastGpuParamRef();
                this.DeltaX = new FastGpuParamRef();
                this.DeltaY = new FastGpuParamRef();
            }

            #endregion Constructors

            #region Properties

            #region Public Properties

            public FastGpuParamRef Corner1
            {
                get; set;
            }

            public FastGpuParamRef Corner2
            {
                get; set;
            }

            public FastGpuParamRef Corner3
            {
                get; set;
            }

            public FastGpuParamRef Corner4
            {
                get; set;
            }

            public FastGpuParamRef DeltaX
            {
                get; set;
            }

            public FastGpuParamRef DeltaY
            {
                get; set;
            }

            public FastGpuParamRef DropSpeed
            {
                get; set;
            }

            public GpuProgramParametersSharedPtr FpParams
            {
                get; set;
            }

            public FastGpuParamRef Intensity
            {
                get; set;
            }

            public FastGpuParamRef PrecColor
            {
                get; set;
            }

            #endregion Public Properties

            #endregion Properties

            #region Methods

            #region Public Methods

            public void Setup(GpuProgramParametersSharedPtr fpParams)
            {
                this.FpParams = fpParams;
                this.PrecColor.Bind(fpParams, "precColor");
                this.Intensity.Bind(fpParams, "intensity");
                this.DropSpeed.Bind(fpParams, "dropSpeed");
                this.Corner1.Bind(fpParams, "corner1");
                this.Corner2.Bind(fpParams, "corner2");
                this.Corner3.Bind(fpParams, "corner3");
                this.Corner4.Bind(fpParams, "corner4");
                this.DeltaX.Bind(fpParams, "deltaX");
                this.DeltaY.Bind(fpParams, "deltaY");
            }

            #endregion Public Methods

            #endregion Methods
        }

        #endregion Nested Types
    }
}