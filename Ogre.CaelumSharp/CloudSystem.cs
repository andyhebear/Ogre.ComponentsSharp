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

    public class CloudSystem : IDisposable
    {
        #region Fields

        private SceneNode cloudRoot;
        private List<FlatCloudLayer> layers = new List<FlatCloudLayer>();
        private SceneManager sceneMgr;

        #endregion Fields

        #region Constructors

        public CloudSystem(SceneManager sceneMgr, SceneNode cloudRoot)
        {
            this.sceneMgr = sceneMgr;
             this.cloudRoot = cloudRoot;
        }

        #endregion Constructors

        #region Methods

        #region Public Methods

        public void AddLayer(FlatCloudLayer layer)
        {
            this.layers.Add(layer);
        }

        public void ClearLayers()
        {
            for (int i = 0; i < this.layers.Count; i++)
             {
            this.layers[i].Dispose();
             }

             this.layers.Clear();
        }

        public FlatCloudLayer CreateLayer()
        {
            FlatCloudLayer layer = new FlatCloudLayer(this.sceneMgr, this.cloudRoot);
             this.layers.Add(layer);
             return layer;
        }

        public FlatCloudLayer CreateLayerAtHeight(float height)
        {
            FlatCloudLayer layer = this.CreateLayer();
             layer.Height = height;
             return layer;
        }

        public void Dispose()
        {
            this.Dispose(true);
             GC.SuppressFinalize(this);
        }

        public virtual void ForceLayerQueryFlags(uint flags)
        {
            for (int i = 0; i < this.layers.Count; i++)
             {
            this.layers[i].QueryFlags = flags;
             }
        }

        public virtual void ForceLayerVisibilityFlags(uint flags)
        {
            for (int i = 0; i < this.layers.Count; i++)
             {
            this.layers[i].VisibilityFlags = flags;
             }
        }

        /// Get a pointer to a certain layer.
        public FlatCloudLayer GetLayer(int index)
        {
            return this.layers[index];
        }

        public int GetLayerCount()
        {
            return this.layers.Count;
        }

        public List<FlatCloudLayer> GetLayerVector()
        {
            return this.layers;
        }

        public void Update(
            double timePassed,
            Vector3 sunDirection,
            ColourValue sunLightColour,
            ColourValue fogColour,
            ColourValue sunSphereColour)
        {
            for (int i = 0; i < this.layers.Count; i++)
             {
            this.layers[i].Update(timePassed, sunDirection, sunLightColour, fogColour, sunSphereColour);
             }
        }

        #endregion Public Methods

        #region Protected Methods

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
             {
            this.ClearLayers();
             }
        }

        #endregion Protected Methods

        #endregion Methods
    }
}