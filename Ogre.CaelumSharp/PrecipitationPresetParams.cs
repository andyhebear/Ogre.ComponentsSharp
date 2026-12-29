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

    public struct PrecipitationPresetParams
    {
        #region Constructors

        public PrecipitationPresetParams(ColourValue colour, float speed, string name)
            : this()
        {
            this.Color = colour;
            this.Speed = speed;
            this.Name = name;
        }

        #endregion Constructors

        #region Properties

        #region Public Properties

        public ColourValue Color
        {
            get; private set;
        }

        public string Name
        {
            get; private set;
        }

        public float Speed
        {
            get; private set;
        }

        #endregion Public Properties

        #endregion Properties
    }
}