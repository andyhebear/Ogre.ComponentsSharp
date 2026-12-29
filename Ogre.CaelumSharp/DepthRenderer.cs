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

    public class DepthRenderer : RenderQueue.RenderableListener, IDisposable
    {
        #region Fields

        private const string DefaultCustomDepthSchemeName = "CaelumDepth";

        private Material depthRenderMaterial;
        private Texture depthRenderTexture;
        private Viewport depthRenderViewport;
        private Viewport masterViewport;
        private int maxRenderGroupId;
        private int minRenderGroupId;

        #endregion Fields

        #region Constructors

        public DepthRenderer(Viewport masterViewport)
        {
            this.masterViewport = masterViewport;
            this.UseCustomDepthScheme = true;
            this.CustomDepthSchemeName = DefaultCustomDepthSchemeName;

            this.DisableRenderGroupRangeFilter();

            string uniqueId = this.GetHashCode().ToString();

            // Not cloned!
            this.depthRenderMaterial = (MaterialPtr)MaterialManager.Singleton.GetByName("Caelum/DepthRender");
            this.depthRenderMaterial.Load();
            if (this.depthRenderMaterial.GetBestTechnique() == null)
            {
                throw new Exception("Can't load depth render material: DepthComposer");
            }

            TextureManager texMgr = TextureManager.Singleton;

            int width = this.GetMasterViewport().ActualWidth;
            int height = this.GetMasterViewport().ActualHeight;
            LogManager.Singleton.LogMessage(
                "Caelum::DepthRenderer: Creating depth render texture size " +
                width +
                "x" +
                height);

            PixelFormat desiredFormat = PixelFormat.PF_FLOAT32_R;
            PixelFormat requestFormat = desiredFormat;
            if (texMgr.IsFormatSupported(TextureType.TEX_TYPE_2D, desiredFormat, (int)TextureUsage.TU_RENDERTARGET))
            {
                LogManager.Singleton.LogMessage(
                    "Caelum::DepthRenderer: RenderSystem has native support for " +
                    PixelUtil.GetFormatName(desiredFormat));
            }
            else if (texMgr.IsEquivalentFormatSupported(TextureType.TEX_TYPE_2D, desiredFormat, (int)TextureUsage.TU_RENDERTARGET))
            {
                PixelFormat equivFormat = texMgr.GetNativeFormat(TextureType.TEX_TYPE_2D, desiredFormat, (int)TextureUsage.TU_RENDERTARGET);
                LogManager.Singleton.LogMessage(
                    "Caelum::DepthRenderer: RenderSystem supports " +
                    PixelUtil.GetFormatName(equivFormat) +
                    " instead of " +
                    PixelUtil.GetFormatName(desiredFormat));
                requestFormat = equivFormat;
            }
            else
            {
                throw new Exception(
                    PixelUtil.GetFormatName(desiredFormat) + " or equivalent not supported" +
                    "DepthRenderer");
            }

            if (texMgr.IsHardwareFilteringSupported(TextureType.TEX_TYPE_2D, requestFormat, (int)TextureUsage.TU_RENDERTARGET))
            {
                LogManager.Singleton.LogMessage(
                    "Caelum::DepthRenderer: RenderSystem supports hardware filtering for " +
                    PixelUtil.GetFormatName(requestFormat));
            }
            else
            {
                LogManager.Singleton.LogMessage(
                    "Caelum::DepthRenderer: RenderSystem does not support hardware filtering for " +
                    PixelUtil.GetFormatName(requestFormat));
            }

            // Create depth texture.
            // This depends on the size of the viewport.
            this.depthRenderTexture = texMgr.CreateManual(
                "Caelum/DepthComposer/" + uniqueId + "/DepthTexture",
                CaelumSystem.ResourceGroupName,
                TextureType.TEX_TYPE_2D,
                (uint)width,
                (uint)height,
                1,
                0,
                requestFormat,
                (int)TextureUsage.TU_RENDERTARGET,
                null);

            // Should be the same format
            LogManager.Singleton.LogMessage(
                "Caelum::DepthRenderer: Created depth render texture" +
                " actual format " + PixelUtil.GetFormatName(this.GetDepthRenderTexture().Format) +
                " desired format " + PixelUtil.GetFormatName(this.GetDepthRenderTexture().DesiredFormat));

            // We do our updates by hand.
            this.GetDepthRenderTarget().IsAutoUpdated = false;

            // Viewport for the depth rtt. Don't set camera here; it can mess Camera::getViewport();
            this.depthRenderViewport = this.GetDepthRenderTarget().AddViewport(null);
            this.depthRenderViewport.ShadowsEnabled = false;
            this.depthRenderViewport.OverlaysEnabled = false;
            this.depthRenderViewport.SetClearEveryFrame(true);

            // Depth buffer values range from 0 to 1 in both OpenGL and Directx; unless depth ranges are used.
            // Clear to the maximum value.
            this.depthRenderViewport.BackgroundColour = new ColourValue(1, 1, 1, 1);
        }

        #endregion Constructors

        #region Properties

        #region Public Properties

        public string CustomDepthSchemeName
        {
            get; set;
        }

        public bool UseCustomDepthScheme
        {
            get; set;
        }

        public uint ViewportVisibilityMask
        {
            get; set;
        }

        #endregion Public Properties

        #endregion Properties

        #region Methods

        #region Public Methods

        public RenderTexture GetDepthRenderTarget()
        {
            return this.depthRenderTexture.GetBuffer().GetRenderTarget();
        }

        public Texture GetDepthRenderTexture()
        {
            return this.depthRenderTexture;
        }

        public Viewport GetDepthRenderViewport()
        {
            return this.depthRenderViewport;
        }

        public Viewport GetMasterViewport()
        {
            return this.masterViewport;
        }

        public int GetRenderGroupRangeFilterMax()
        {
            return this.maxRenderGroupId;
        }

        public int GetRenderGroupRangeFilterMin()
        {
            return this.minRenderGroupId;
        }

        public override bool RenderableQueued(IRenderable rend, byte groupID, ushort priority, out Technique ppTech, RenderQueue pQueue)
        {
            if (groupID < this.minRenderGroupId || groupID > this.maxRenderGroupId)
            {
                ppTech = null;
                return false;
            }

            // Get depth material
            Material depthMaterial = this.depthRenderMaterial;
            Technique t = depthMaterial.GetBestTechnique();

            // Replace ALL techniques.
            ppTech = t;

            return true;
        }

        public void Update()
        {
            Camera camera = this.masterViewport.Camera;
            Viewport oldCameraViewport = camera.Viewport;
            SceneManager sceneManager = camera.SceneManager;

            this.depthRenderViewport.SetVisibilityMask(this.ViewportVisibilityMask);
            this.depthRenderViewport.Camera = camera;
            if (this.UseCustomDepthScheme)
            {
                this.depthRenderViewport.MaterialScheme = this.CustomDepthSchemeName;
            }

            RenderQueue.IRenderableListener oldListener = sceneManager.RenderQueue.GetRenderableListener();
            sceneManager.RenderQueue.SetRenderableListener(this);

            this.GetDepthRenderTarget().Update();

            sceneManager.RenderQueue.SetRenderableListener(oldListener);

            // Restore the camera's viewport. Ogre compositors do the same thing.
            camera._notifyViewport(oldCameraViewport);
        }

        #endregion Public Methods

        #region Protected Methods

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                TextureManager texMgr = TextureManager.Singleton;

                // Destroy render texture.
                if (this.depthRenderTexture != null)
                {
                    texMgr.Remove(this.depthRenderTexture.Handle);
                    this.depthRenderTexture = null;
                }
            }

            base.Dispose(true);
        }

        #endregion Protected Methods

        #region Private Methods

        private void DisableRenderGroupRangeFilter()
        {
            this.SetRenderGroupRangeFilter(RenderQueueGroupID.RENDER_QUEUE_BACKGROUND, RenderQueueGroupID.RENDER_QUEUE_MAX);
        }

        private void SetRenderGroupRangeFilter(RenderQueueGroupID minGroup, RenderQueueGroupID maxGroup)
        {
            this.minRenderGroupId = (int)minGroup;
            this.maxRenderGroupId = (int)maxGroup;
        }

        #endregion Private Methods

        #endregion Methods
    }
}