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

    using Math = System.Math;

    using Mogre;

    public class Astronomy
    {
        #region Fields

        public const double J2000 = 2451545.0;
        public const double PI = 3.1415926535897932384626433832795029;

        #endregion Fields

        #region Methods

        #region Public Static Methods

        public static void ConvertEclipticToEquatorialRad(double lon, double lat, out double rasc, out double decl)
        {
            double ecl = DegToRad(23.439281);

            double x = Math.Cos(lon) * Math.Cos(lat);
            double y = (Math.Cos(ecl) * Math.Sin(lon) * Math.Cos(lat)) - (Math.Sin(ecl) * Math.Sin(lat));
            double z = (Math.Sin(ecl) * Math.Sin(lon) * Math.Cos(lat)) + (Math.Cos(ecl) * Math.Sin(lat));

            double r = Math.Sqrt((x * x) + (y * y));
            rasc = Math.Atan2(y, x);
            decl = Math.Atan2(z, r);
        }

        public static void ConvertEquatorialToHorizontal(double jday, double longitude, double latitude, double rasc, double decl, out float azimuth, out float altitude)
        {
            double d = jday - 2451543.5;
            double w = 282.9404 + (4.70935E-5 * d);
            double m = 356.0470 + (0.9856002585 * d);

            // Sun's mean longitude
            double l = w + m;

            // Universal time of day in degrees.
            double ut = (d % 1) * 360;
            double hourAngle = longitude + l + 180 + ut - rasc;

            double x = CosDeg(hourAngle) * CosDeg(decl);
            double y = SinDeg(hourAngle) * CosDeg(decl);
            double z = SinDeg(decl);

            double xhor = (x * SinDeg(latitude)) - (z * CosDeg(latitude));
            double yhor = y;
            double zhor = (x * CosDeg(latitude)) + (z * SinDeg(latitude));

            azimuth = (float)Atan2Deg(yhor, xhor) + 180;
            altitude = (float)Atan2Deg(zhor, Math.Sqrt((xhor * xhor) + (yhor * yhor)));
        }

        public static void ConvertRectangularToSpherical(double x, double y, double z, out float rasc, out float decl, out float dist)
        {
            dist = (float)Math.Sqrt((x * x) + (y * y) + (z * z));
            rasc = (float)Atan2Deg(y, x);
            decl = (float)Atan2Deg(z, Math.Sqrt((x * x) + (y * y)));
        }

        public static void ConvertSphericalToRectangular(double rasc, double decl, double dist, out double x, out double y, out double z)
        {
            x = dist * CosDeg(rasc) * CosDeg(decl);
            y = dist * SinDeg(rasc) * CosDeg(decl);
            z = dist * SinDeg(decl);
        }

        public static void GetEclipticMoonPositionRad(double jday, out double lon, out double lat)
        {
            // Julian centuries Math.Since January 1, 2000
            double t = (jday - 2451545.0) / 36525.0;
            double lprim = 3.8104 + (8399.7091 * t);
            double mprim = 2.3554 + (8328.6911 * t);
            double m = 6.2300 + (648.3019 * t);
            double d = 5.1985 + (7771.3772 * t);
            double f = 1.6280 + (8433.4663 * t);
            lon = lprim
                + (0.1098 * Math.Sin(mprim))
                + (0.0222 * Math.Sin((2.0 * d) - mprim))
                + (0.0115 * Math.Sin(2.0 * d))
                + (0.0037 * Math.Sin(2.0 * mprim))
                - (0.0032 * Math.Sin(m))
                - (0.0020 * Math.Sin(2.0 * f))
                + (0.0010 * Math.Sin((2.0 * d) - (2.0 * mprim)))
                + (0.0010 * Math.Sin((2.0 * d) - m - mprim))
                + (0.0009 * Math.Sin((2.0 * d) + mprim))
                + (0.0008 * Math.Sin((2.0 * d) - m))
                + (0.0007 * Math.Sin(mprim - m))
                - (0.0006 * Math.Sin(d))
                - (0.0005 * Math.Sin(m + mprim));
            lat =
                (0.0895 * Math.Sin(f))
                + (0.0049 * Math.Sin(mprim + f))
                + (0.0048 * Math.Sin(mprim - f))
                + (0.0030 * Math.Sin((2.0 * d) - f))
                + (0.0010 * Math.Sin((2.0 * d) + f - mprim))
                + (0.0008  * Math.Sin((2.0 * d) - f - mprim))
                + (0.0006 * Math.Sin((2.0 * d) + f));
        }

        public static void GetGregorianDateFromJulianDay(
            int julianDay, out int year, out int month, out int day)
        {
            // From http://en.wikipedia.org/wiki/Julian_day
            int jd = julianDay;
            int j = jd + 32044;
            int g = j / 146097;
            int dg = j % 146097;
            int c = ((dg / 36524) + 1) * 3 / 4;
            int dc = dg - (c * 36524);
            int b = dc / 1461;
            int db = dc % 1461;
            int a = ((db / 365) + 1) * 3 / 4;
            int da = db - (a * 365);
            int y = (g * 400) + (c * 100) + (b * 4) + a;
            int m = (((da * 5) + 308) / 153) - 2;
            int d = da - (((m + 4) * 153) / 5) + 122;
            year = y - 4800 + ((m + 2) / 12);
            month = ((m + 2) % 12) + 1;
            day = d + 1;
        }

        public static void GetGregorianDateFromJulianDay(
            double julianDay, out int year, out int month, out int day)
        {
            int hour;
            int minute;
            double second;
            GetGregorianDateTimeFromJulianDay(julianDay, out year, out month, out day, out hour, out minute, out second);
        }

        public static void GetGregorianDateTimeFromJulianDay(double julianDay, out int year, out int month, out int day, out int hour, out int minute, out double second)
        {
            // Integer julian days are at noon.
            // static_cast<int)(floor( is more precise than Ogre::Math::IFloor.
            // Yes, it does matter.
            int ijd = (int)Math.Floor(julianDay + 0.5);

            GetGregorianDateFromJulianDay(ijd, out year, out month, out day);

            double s = (julianDay + 0.5 - ijd) * 86400.0;
            hour = (int)Math.Floor(s / 3600);
            s -= hour * 3600;
            minute = (int)Math.Floor(s / 60);
            s -= minute * 60;
            second = s;
        }

        public static void GetHorizontalMoonPosition(double jday, Degree longitude, Degree latitude, out Degree azimuth, out Degree altitude)
        {
            float az, al;
            GetHorizontalMoonPosition(jday, longitude.ValueDegrees, latitude.ValueDegrees, out az, out al);
            azimuth = new Degree(az);
            altitude = new Degree(al);
        }

        public static void GetHorizontalMoonPosition(double jday, double longitude, double latitude, out float azimuth, out float altitude)
        {
            // Ecliptic spherical
            double lonecl, latecl;
            GetEclipticMoonPositionRad(jday, out lonecl, out latecl);

            // Equatorial spherical
            double rasc, decl;
            ConvertEclipticToEquatorialRad(lonecl, latecl, out rasc, out decl);

            // Radians to degrees(all angles are in radians up to this point)
            rasc = RadToDeg(rasc);
            decl = RadToDeg(decl);

            // Equatorial to horizontal
            ConvertEquatorialToHorizontal(
                jday, longitude, latitude, rasc, decl, out azimuth, out altitude);
        }

        public static void GetHorizontalSunPosition(double jday, Degree longitude, Degree latitude, out Degree azimuth, out Degree altitude)
        {
            float az, al;
            GetHorizontalSunPosition(jday, longitude.ValueDegrees, latitude.ValueDegrees, out az, out al);
            azimuth = new Degree(az);
            altitude = new Degree(al);
        }

        public static void GetHorizontalSunPosition(double jday, double longitude, double latitude, out float azimuth, out float altitude)
        {
            // 2451544.5 == getJulianDayFromGregorianDateTime(2000, 1, 1, 0, 0, 0));
            // 2451543.5 == getJulianDayFromGregorianDateTime(1999, 12, 31, 0, 0, 0));
            double d = jday - 2451543.5;

            // Sun's Orbital elements:
            // argument of perihelion
            double w = 282.9404 + (4.70935E-5 * d);

            // eccentricity(0=circle, 0-1=ellipse, 1=parabola)
            double e = 0.016709 - (1.151E-9 * d);

            // mean anomaly(0 at perihelion; increases uniformly with time)
            double ma = 356.0470 + (0.9856002585 * d);

            // Obliquity of the ecliptic.
            // double oblecl = double(23.4393 - 3.563E-7 * d);

            // Eccentric anomaly
            double ea = ma + RadToDeg(e * SinDeg(ma) * (1 + (e * CosDeg(ma))));

            // Sun's Distance(R) and true longitude(L)
            double xv = CosDeg(ea) - e;
            double yv = SinDeg(ea) * Math.Sqrt(1 - (e * e));

            // double r = Math.Sqrt(xv * xv + yv * yv);
            double lon = Atan2Deg(yv, xv) + w;
            double lat = 0;

            double lambda = DegToRad(lon);
            double beta = DegToRad(lat);
            double rasc, decl;
            ConvertEclipticToEquatorialRad(lambda, beta, out rasc, out decl);
            rasc = RadToDeg(rasc);
            decl = RadToDeg(decl);

            // Horizontal spherical.
            ConvertEquatorialToHorizontal(
                jday, longitude, latitude, rasc, decl, out azimuth, out altitude);
        }

        public static int GetJulianDayFromGregorianDate(int year, int month, int day)
        {
            // Formulas from http://en.wikipedia.org/wiki/Julian_day
            // These are all integer divisions, but I'm not sure it works
            // correctly for negative values.
            int a = (14 - month) / 12;
            int y = year + 4800 - a;
            int m = month + (12 * a) - 3;
            return day + (((153 * m) + 2) / 5) + (365 * y) + (y / 4) - (y / 100) + (y / 400) - 32045;
        }

        public static double GetJulianDayFromGregorianDateTime(int year, int month, int day, int hour, int minute, double second)
        {
            int jdn = GetJulianDayFromGregorianDate(year, month, day);

            // These are NOT integer divisions.
            double jd = jdn + ((hour - 12) / 24.0) + (minute / 1440.0) + (second / 86400.0);

            return jd;
        }

        public static double GetJulianDayFromGregorianDateTime(int year, int month, int day, double secondsFromMidnight)
        {
            int jdn = GetJulianDayFromGregorianDate(year, month, day);
            double jd = jdn + (secondsFromMidnight / 86400.0) - 0.5;
            return jd;
        }

        #endregion Public Static Methods

        #region Private Static Methods

        private static double Atan2Deg(double y, double x)
        {
            return RadToDeg(Math.Atan2(y, x));
        }

        private static double CosDeg(double x)
        {
            return Math.Cos(DegToRad(x));
        }

        private static double DegToRad(double value)
        {
            return value * PI / 180;
        }

        private static double NormalizeDegrees(double value)
        {
            value = value % 360;

            if (value < 0)
            {
                value += 360;
            }

            return value;
        }

        private static double RadToDeg(double value)
        {
            return value * 180 / PI;
        }

        private static double SinDeg(double x)
        {
            return Math.Sin(DegToRad(x));
        }

        #endregion Private Static Methods

        #endregion Methods
    }
}