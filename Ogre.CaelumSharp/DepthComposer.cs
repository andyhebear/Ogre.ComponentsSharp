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

    public class DepthComposer : IDisposable
    {
        #region Fields

        private bool debugDepthRender;
        private bool groundFogEnabled;
        private SceneManager sceneMgr;
        private bool skyDomeHazeEnabled;
        private Dictionary<Viewport, DepthComposerInstance> viewportInstanceMap = new Dictionary<Viewport, DepthComposerInstance>();

        #endregion Fields

        #region Constructors

        public DepthComposer(SceneManager sceneMgr)
        {
            this.sceneMgr = sceneMgr;

            this.GroundFogDensity = 0.1f;
            this.GroundFogBaseLevel = 5;
            this.GroundFogVerticalDecay = 0.2f;
            this.GroundFogColour = ColourValue.Black;
        }

        #endregion Constructors

        #region Properties

        #region Public Properties

        public bool DebugDepthRender
        {
            get
            {
                return this.debugDepthRender;
            }

            set
            {
                if (this.debugDepthRender == value)
                {
                    return;
                }

                this.debugDepthRender = value;
                this.OnCompositorMaterialChanged();
            }
        }

        public float GroundFogBaseLevel
        {
            get; set;
        }

        public ColourValue GroundFogColour
        {
            get; set;
        }

        public float GroundFogDensity
        {
            get; set;
        }

        public bool GroundFogEnabled
        {
            get
            {
                return this.groundFogEnabled;
            }

            set
            {
                if (this.groundFogEnabled == value)
                {
                    return;
                }

                this.groundFogEnabled = value;
                this.OnCompositorMaterialChanged();
            }
        }

        public float GroundFogVerticalDecay
        {
            get; set;
        }

        public ColourValue HazeColour
        {
            get; set;
        }

        public bool SkyDomeHazeEnabled
        {
            get
            {
                return this.skyDomeHazeEnabled;
            }

            set
            {
                if (this.skyDomeHazeEnabled == value)
                {
                    return;
                }

                this.skyDomeHazeEnabled = value;
                this.OnCompositorMaterialChanged();
            }
        }

        public Vector3 SunDirection
        {
            get; set;
        }

        #endregion Public Properties

        #endregion Properties

        #region Methods

        #region Public Methods

        public DepthComposerInstance CreateViewportInstance(Viewport vp)
        {
            if (this.viewportInstanceMap.ContainsKey(vp))
            {
                return this.viewportInstanceMap[vp];
            }
            else
            {
                DepthComposerInstance dci = new DepthComposerInstance(this, vp);
                this.viewportInstanceMap.Add(vp, dci);
                return dci;
            }
        }

        public void DestroyAllViewportInstances()
        {
            foreach (DepthComposerInstance dci in this.viewportInstanceMap.Values)
            {
                dci.Dispose();
            }

            this.viewportInstanceMap.Clear();
        }

        public void DestroyViewportInstance(Viewport vp)
        {
            if (this.viewportInstanceMap.ContainsKey(vp))
            {
                this.viewportInstanceMap[vp].Dispose();
                this.viewportInstanceMap.Remove(vp);
            }
        }

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        public string GetCompositorName()
        {
            // Should probably build materials and compositors by hand.
            if (this.debugDepthRender)
            {
                return "Caelum/DepthComposer_DebugDepthRender";
            }
            else if (this.skyDomeHazeEnabled == false && this.groundFogEnabled == false)
            {
                return "Caelum/DepthComposer_Dummy";
            }
            else if (this.skyDomeHazeEnabled == false && this.groundFogEnabled == true)
            {
                return "Caelum/DepthComposer_ExpGroundFog";
            }
            else if (this.skyDomeHazeEnabled == true && this.groundFogEnabled == false)
            {
                return "Caelum/DepthComposer_SkyDomeHaze";
            }
            else if (this.skyDomeHazeEnabled == true && this.groundFogEnabled == true)
            {
                return "Caelum/DepthComposer_SkyDomeHaze_ExpGroundFog";
            }
            else
            {
                return "Caelum/DepthComposer_Dummy";
            }
        }

        public SceneManager GetSceneManager()
        {
            return this.sceneMgr;
        }

        public DepthComposerInstance GetViewportInstance(Viewport vp)
        {
            if (this.viewportInstanceMap.ContainsKey(vp))
            {
                return this.viewportInstanceMap[vp];
            }
            else
            {
                return null;
            }
        }

        #endregion Public Methods

        #region Internal Methods

        internal void Update()
        {
            foreach (DepthComposerInstance dci in this.viewportInstanceMap.Values)
            {
                dci.Update();
            }
        }

        #endregion Internal Methods

        #region Protected Methods

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                this.DestroyAllViewportInstances();
            }
        }

        #endregion Protected Methods

        #region Private Methods

        private void OnCompositorMaterialChanged()
        {
            foreach (DepthComposerInstance dci in this.viewportInstanceMap.Values)
            {
                dci.RemoveCompositor();
                dci.AddCompositor();
            }
        }

        #endregion Private Methods

        #endregion Methods
    }
}