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

    public class CameraBoundElement
    {
        #region Fields

        public const float CameraNearDistanceMultiplier = 10;

        private bool autoRadius = true;

        #endregion Fields

        #region Properties

        #region Public Properties

        public bool AutoRadius
        {
            get
             {
            return this.autoRadius;
             }
        }

        #endregion Public Properties

        #endregion Properties

        #region Methods

        #region Public Methods

        public void ForceFarRadius(float radius)
        {
            if (radius > 0)
             {
            this.autoRadius = false;
            this.SetFarRadius(radius);
             }
             else
             {
            this.autoRadius = true;
             }
        }

        public virtual void NotifyCameraChanged(Camera cam)
        {
            if (this.autoRadius)
             {
            if (cam.FarClipDistance > 0)
            {
               this.SetFarRadius((cam.FarClipDistance + cam.NearClipDistance) / 2);
            }
            else
            {
               this.SetFarRadius(cam.NearClipDistance * CameraNearDistanceMultiplier);
            }
             }
        }

        public void SetAutoRadius()
        {
            this.ForceFarRadius(-1);
        }

        #endregion Public Methods

        #region Protected Methods

        protected virtual void SetFarRadius(float radius)
        {
        }

        #endregion Protected Methods

        #endregion Methods
    }
}