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

    public class DepthComposerInstance : IDisposable
    {
        #region Fields

        private CompositorInstance compInst;
        private DepthRenderer depthRenderer;
        private Params param = new Params();
        private DepthComposer parent;
        private Viewport viewport;

        #endregion Fields

        #region Constructors

        public DepthComposerInstance(DepthComposer parent, Viewport viewport)
        {
            this.parent = parent;
            this.viewport = viewport;

            LogManager.Singleton.LogMessage("Caelum::DepthComposer: Attaching screen-space fog instance to viewport \'" + this.GetViewport().ToString() + "\' of render target \'" + this.GetViewport().Target.Name + "\'");

            this.AddCompositor();
            this.depthRenderer = new DepthRenderer(this.viewport);
        }

        #endregion Constructors

        #region Methods

        #region Public Methods

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        public CompositorInstance GetCompositorInstance()
        {
            return this.compInst;
        }

        /** Get the underlying depth renderer.
         *  Allow the user to tweak the depth renderer.
         */
        public DepthRenderer GetDepthRenderer()
        {
            return this.depthRenderer;
        }

        public DepthComposer GetParent()
        {
            return this.parent;
        }

        public Viewport GetViewport()
        {
            return this.viewport;
        }

        public void NotifyMaterialRender(uint pass_id, Material mat)
        {
            Pass pass = mat.GetBestTechnique().GetPass(0);
            Camera camera = this.GetViewport().Camera;

            // Auto param in a compositor does not use the external camera.
            // This means that sending matrices as auto_param will not work as expected.
            // Do it manually instead.
            Matrix4 projMatrix = camera.ProjectionMatrixWithRSDepth;
            Matrix4 viewMatrix = camera.ViewMatrix;

            this.param.InvViewProjMatrix.Set(this.param.FpParams, (projMatrix * viewMatrix).Inverse());

            this.param.WorldCameraPos.Set(this.param.FpParams, camera.DerivedPosition);

            this.param.GroundFogDensity.Set(this.param.FpParams, this.GetParent().GroundFogDensity);
            this.param.GroundFogVerticalDecay.Set(this.param.FpParams, this.GetParent().GroundFogVerticalDecay);
            this.param.GroundFogBaseLevel.Set(this.param.FpParams, this.GetParent().GroundFogBaseLevel);
            this.param.GroundFogColour.Set(this.param.FpParams, this.GetParent().GroundFogColour);

            this.param.SunDirection.Set(this.param.FpParams, this.GetParent().SunDirection);
            this.param.HazeColour.Set(this.param.FpParams, this.GetParent().HazeColour);
        }

        public void NotifyMaterialSetup(uint pass_id, Material mat)
        {
            Pass pass = mat.GetBestTechnique().GetPass(0);

            TextureUnitState depthTus = pass.GetTextureUnitState(1);
            if (depthTus.TextureName != this.depthRenderer.GetDepthRenderTexture().Name)
            {
                depthTus.SetTextureName(this.depthRenderer.GetDepthRenderTexture().Name);
                LogManager.Singleton.LogMessage(
                    "Caelum::DepthComposer: Assigned depth texture in compositor material");
            }

            this.param.Setup(pass.GetFragmentProgramParameters());
        }

        #endregion Public Methods

        #region Internal Methods

        internal void AddCompositor()
        {
            CompositorManager compMgr = CompositorManager.Singleton;

            string compositorName = this.GetParent().GetCompositorName();
            this.compInst = compMgr.AddCompositor(this.viewport, compositorName);
            if (this.compInst == null)
            {
                throw new Exception("Can't add \'" + compositorName + "\' compositor. DepthComposer");
            }

            this.compInst.Enabled = true;
            this.compInst.NotifyMaterialRender += this.NotifyMaterialRender;
            this.compInst.NotifyMaterialSetup += this.NotifyMaterialSetup;
        }

        internal void RemoveCompositor()
        {
            CompositorManager compMgr = CompositorManager.Singleton;
            compMgr.RemoveCompositor(this.viewport, this.compInst.Compositor.Name);
            this.compInst = null;
        }

        internal void Update()
        {
            this.depthRenderer.Update();
        }

        #endregion Internal Methods

        #region Protected Methods

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                this.RemoveCompositor();
                this.depthRenderer.Dispose();
                this.depthRenderer = null;

                LogManager.Singleton.LogMessage("Caelum::DepthComposer: Detached screen-space fog instance from viewport \'" + this.GetViewport().ToString() + "\' of render target \'" + this.GetViewport().Target + "\'");
            }
        }

        protected bool IsCompositorEnabled()
        {
            return this.compInst != null;
        }

        #endregion Protected Methods

        #endregion Methods

        #region Nested Types

        private class Params
        {
            #region Constructors

            public Params()
            {
                this.GroundFogBaseLevel = new FastGpuParamRef();
                this.GroundFogColour = new FastGpuParamRef();
                this.GroundFogDensity  = new FastGpuParamRef();
                this.GroundFogVerticalDecay  = new FastGpuParamRef();
                this.HazeColour = new FastGpuParamRef();
                this.InvViewProjMatrix = new FastGpuParamRef();
                this.SunDirection = new FastGpuParamRef();
                this.WorldCameraPos = new FastGpuParamRef();
            }

            #endregion Constructors

            #region Properties

            #region Public Properties

            public GpuProgramParametersSharedPtr FpParams
            {
                get; set;
            }

            public FastGpuParamRef GroundFogBaseLevel
            {
                get; set;
            }

            public FastGpuParamRef GroundFogColour
            {
                get; set;
            }

            public FastGpuParamRef GroundFogDensity
            {
                get; set;
            }

            public FastGpuParamRef GroundFogVerticalDecay
            {
                get; set;
            }

            public FastGpuParamRef HazeColour
            {
                get; set;
            }

            public FastGpuParamRef InvViewProjMatrix
            {
                get; set;
            }

            public FastGpuParamRef SunDirection
            {
                get; set;
            }

            public FastGpuParamRef WorldCameraPos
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
                this.InvViewProjMatrix.Bind(fpParams, "invViewProjMatrix");
                this.WorldCameraPos.Bind(fpParams, "worldCameraPos");
                this.GroundFogDensity.Bind(fpParams, "groundFogDensity");
                this.GroundFogVerticalDecay.Bind(fpParams, "groundFogVerticalDecay");
                this.GroundFogBaseLevel.Bind(fpParams, "groundFogBaseLevel");
                this.GroundFogColour.Bind(fpParams, "groundFogColour");
                this.SunDirection.Bind(fpParams, "sunDirection");
                this.HazeColour.Bind(fpParams, "hazeColour");
            }

            #endregion Public Methods

            #endregion Methods
        }

        #endregion Nested Types
    }
}