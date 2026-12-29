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

    using Mogre;

    public struct BrightStarCatalogueEntry
    {
        #region Constructors

        public BrightStarCatalogueEntry(int rah, int ram, double ras, int dd, int dm, double ds, double ma)
            : this()
        {
            this.RightAscensionHour = rah;
            this.RightAscensionMinute = ram;
            this.RightAscensionSecond = ras;
            this.DeclinationDegrees = dd;
            this.DeclinationMinutes = dm;
            this.DeclinationSeconds = ds;
            this.Magnitude = ma;
        }

        #endregion Constructors

        #region Properties

        #region Public Properties

        public int DeclinationDegrees
        {
            get; private set;
        }

        public int DeclinationMinutes
        {
            get; private set;
        }

        public double DeclinationSeconds
        {
            get; private set;
        }

        public double Magnitude
        {
            get; private set;
        }

        public int RightAscensionHour
        {
            get; private set;
        }

        public int RightAscensionMinute
        {
            get; private set;
        }

        public double RightAscensionSecond
        {
            get; private set;
        }

        #endregion Public Properties

        #endregion Properties
    }
}