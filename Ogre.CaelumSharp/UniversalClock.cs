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

    public class UniversalClock
    {
        #region Fields

        public const double SecondsPerDay = 86400.0;

        /// Seconds since mJulianDayBase.
        private double currentTime;

        /// Astronomical julian day at mCurrentTime = 0;
        private double julianDayBase;

        /// Seconds since mJulianDayBase at last update.
        private double lastUpdateTime;

        #endregion Fields

        #region Constructors

        public UniversalClock()
        {
            this.JulianDay = Astronomy.J2000;
            this.TimeScale = 1.0f;
        }

        #endregion Constructors

        #region Properties

        #region Public Properties

        public double JulianDay
        {
            get
            {
                double res = this.julianDayBase + (this.currentTime / SecondsPerDay);
                return res;
            }

            set
            {
                this.julianDayBase = value;
                this.currentTime = 0;
                this.lastUpdateTime = 0;
            }
        }

        public float TimeScale
        {
            get; set;
        }

        #endregion Public Properties

        #endregion Properties

        #region Methods

        #region Public Methods

        public double GetJulianDayDifference()
        {
            return (this.currentTime - this.lastUpdateTime) / SecondsPerDay;
        }

        public double GetJulianSecond()
        {
            return (this.julianDayBase * SecondsPerDay) + this.currentTime;
        }

        public double GetJulianSecondDifference()
        {
            return this.currentTime - this.lastUpdateTime;
        }

        public void SetGregorianDateTime(int year, int month, int day, int hour, int minute, double second)
        {
            this.JulianDay = Astronomy.GetJulianDayFromGregorianDateTime(year, month, day, hour, minute, second);
        }

        public void Update(float time)
        {
            this.lastUpdateTime = this.currentTime;
            this.currentTime += time * this.TimeScale;
        }

        #endregion Public Methods

        #endregion Methods
    }
}