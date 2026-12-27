using OpenTK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface_ver2.src.model_store.model_objects.Geometry_Primitives
{

    public class EllipseStore
    {
        public int EllipseId { get; private set; }

        public Vector2 EllipseCenterPt { get; private set; }

        public double EllipseMajorRadius { get; private set; }

        public double EllipseMinorRadius { get; private set; }

        public double EllipseRotationAngle { get; private set; } // radians, CCW from +X

        public double StartAngle { get; private set; } // radians, CCW from +X, [0, 2π)

        public double EndAngle { get; private set; } // radians, CCW from +X, [0, 2π)

        public ArcType CurveType { get; private set; } // 0 for ellipse, 1 for Elliptical arc


        //_____________________________________________________________________________________
        // Arc-length table (populated by BuildArcLengthTable, used by the half-edge).
        public double[] ArcLengthTableParam { get; private set; }
        public double[] ArcLengthTableS { get; private set; }


        public EllipseStore(int ellipseId, Vector2 centerPt, double majorRadius, double minorRadius,
            double rotationAngle, double startAngle, double endAngle, ArcType curveType)
        {
            EllipseId = ellipseId;
            EllipseCenterPt = centerPt;
            EllipseMajorRadius = majorRadius;
            EllipseMinorRadius = minorRadius;
            EllipseRotationAngle = rotationAngle;
            StartAngle = startAngle;
            EndAngle = endAngle;
            CurveType = curveType;

            // Build the Arc-length table for the ellipse or elliptical arc
            BuildArcLengthTable();
        }


        public Vector2 GetEllipsePoint(double u)
        {
            // Calculate the point on the ellipse using the parametric equations
            double cosT = Math.Cos(EllipseRotationAngle);
            double sinT = Math.Sin(EllipseRotationAngle);
            double x = EllipseCenterPt.X + EllipseMajorRadius * Math.Cos(u) * cosT
                                         - EllipseMinorRadius * Math.Sin(u) * sinT;
            double y = EllipseCenterPt.Y + EllipseMajorRadius * Math.Cos(u) * sinT
                                         + EllipseMinorRadius * Math.Sin(u) * cosT;
            return new Vector2((float)x, (float)y);
        }

        public Vector2 GetEllipseDerivative(double u)
        {
            // Calculate the derivative of the ellipse at parameter u
            double cosT = Math.Cos(EllipseRotationAngle);
            double sinT = Math.Sin(EllipseRotationAngle);
            double dx = -EllipseMajorRadius * Math.Sin(u) * cosT - EllipseMinorRadius * Math.Cos(u) * sinT;
            double dy = -EllipseMajorRadius * Math.Sin(u) * sinT + EllipseMinorRadius * Math.Cos(u) * cosT;

            return new Vector2((float)dx, (float)dy);
        }

        public Vector2 GetEllipseSecondDerivative(double u)
        {
            // Calculate the second derivative of the ellipse at parameter u
            double cosT = Math.Cos(EllipseRotationAngle);
            double sinT = Math.Sin(EllipseRotationAngle);
            double ddx = -EllipseMajorRadius * Math.Cos(u) * cosT + EllipseMinorRadius * Math.Sin(u) * sinT;
            double ddy = -EllipseMajorRadius * Math.Cos(u) * sinT - EllipseMinorRadius * Math.Sin(u) * cosT;

            return new Vector2((float)ddx, (float)ddy);
        }


        // --- Arc length ---

        private (double[] Params, double[] S) BuildArcLengthTable(int samples = 32)
        {

            double startU = PrimitiveUtils.NormalizeAngle(StartAngle);
            double endU = PrimitiveUtils.NormalizeAngle(EndAngle);
            double sweep = PrimitiveUtils.CCWSweep(startU, endU);

            if (sweep <= 1e-12)
            {
                ArcLengthTableParam = new[] { startU };
                ArcLengthTableS = new[] { 0.0 };
                return (ArcLengthTableParam, ArcLengthTableS);
            }

            var ps = new double[samples + 1];
            var ss = new double[samples + 1];
            ps[0] = startU; ss[0] = 0.0;
            double du = sweep / samples;
            for (int i = 1; i <= samples; i++)
            {
                double u = startU + i * du;
                ps[i] = u;
                ss[i] = ss[i - 1] + IntegrateSpeed(startU + (i - 1) * du, u);
            }
            ArcLengthTableParam = ps;
            ArcLengthTableS = ss;
            return (ps, ss);
        }

        public double GetArcLength()   // total length of this sub-arc
        {
            if (ArcLengthTableS == null || ArcLengthTableS.Length == 0) BuildArcLengthTable();
            return ArcLengthTableS[ArcLengthTableS.Length - 1];
        }

        private double IntegrateSpeed(double u0, double u1)
        {
            double[] x = { -0.861136311594053, -0.339981043584856, 0.339981043584856, 0.861136311594053 };
            double[] w = { 0.347854845137454, 0.652145154862546, 0.652145154862546, 0.347854845137454 };
            double half = 0.5 * (u1 - u0), mid = 0.5 * (u1 + u0);
            double sum = 0.0;
            for (int k = 0; k < 4; k++)
            {
                double u = mid + half * x[k];
                double sp = Math.Sqrt(EllipseMajorRadius * EllipseMajorRadius * Math.Sin(u) * Math.Sin(u)
                                    + EllipseMinorRadius * EllipseMinorRadius * Math.Cos(u) * Math.Cos(u));
                sum += w[k] * sp;
            }
            return half * sum;
        }


    }


}
