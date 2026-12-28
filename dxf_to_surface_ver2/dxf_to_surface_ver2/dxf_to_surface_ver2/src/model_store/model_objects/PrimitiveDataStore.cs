using OpenTK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using dxf_to_surface_ver2.src.model_store.model_objects.Geometry_Primitives;
//using static System.Windows.Forms.LinkLabel;
//using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace dxf_to_surface_ver2.src.model_store.model_objects
{
   

    public enum PrimitiveKind { Line, Circle, Ellipse, Spline }

    public enum ArcType { Full, Arc }




    public static class PrimitiveUtils
    {
        /// <summary>
        /// Normalizes an angle in radians into [0, 2π).
        /// Negative inputs wrap into the positive range (e.g. -0.1 → 2π - 0.1).
        /// </summary>
        public static double NormalizeAngle(double angle)
        {
            // one modulo, one conditional add, with a strict [0, 2π) guarantee.
            const double TWO_PI = 2.0 * Math.PI;
            double a = angle % TWO_PI;          // (-2π, 2π)
            if (a < 0.0) a += TWO_PI;           // [0, 2π)
            return a;
        }


        public static double CCWSweep(double from, double to)
        {
            const double TWO_PI = 2.0 * Math.PI;
            const double ANG_EPS = 1e-6;   // angular tolerance, radians

            double rawSweep = (double)to - (double)from;

            double sweep;
            if (Math.Abs(rawSweep) >= TWO_PI - ANG_EPS)
            {
                // One full turn (or more) — a closed loop.
                sweep = TWO_PI;
            }
            else
            {
                sweep = rawSweep % TWO_PI; // (-2π, 2π)
                if (sweep <= 0.0) sweep += TWO_PI;// (0, 2π]
            }

            return sweep;
        }


        const int MAX_TESSELATION_SEGMENTS = 256;

        const int MIN_TESSELATION_SEGMENTS = 10; // Ensure at least 4 segments for recognizability


        private const float SAGITTA_TOLERANCE_PX = 0.04f; // 0.05f; 0.1f

        private const float SAGITTA_TOLERANCE_PX_ELLIPSE = 0.01f; // 0.05f; 0.1f


        // maxChordLength = sqrt(8 * R * tolerance), computed by caller or here.
        // tolerance is the maximum allowed sagitta (distance from true curve to chord),
        // in the same world units as radius.
        public static int TessalateCircularArc(double radius, double sweepAngle)
        {
            // Compute the number of segments needed to approximate a circular arc
            // with the given radius and sweep angle, such that no segment exceeds
            // maxSegmentLength in length.
            if (radius <= 0.0 || sweepAngle <= 0.0)
                throw new ArgumentException("Invalid parameters for tessellation.");


            if(SAGITTA_TOLERANCE_PX >= radius) return 1;

            double maxAngle = 2.0 * Math.Acos(1.0 - (SAGITTA_TOLERANCE_PX / radius));


            int numSegments = (int)Math.Ceiling(sweepAngle / maxAngle);

            if (numSegments > MAX_TESSELATION_SEGMENTS)
                numSegments = MAX_TESSELATION_SEGMENTS;

            return Math.Max(numSegments, MIN_TESSELATION_SEGMENTS); // At least one segment
        }


        public static int TessalateEllipticalArc(double majorRadius, double minorRadius, double sweepAngle)
        {
            // Compute the number of segments needed to approximate an elliptical arc
            // with the given major and minor radii and sweep angle, such that no segment
            // exceeds maxSegmentLength in length.
            if (majorRadius <= 0.0 || minorRadius <= 0.0 || sweepAngle <= 0.0)
                throw new ArgumentException("Invalid parameters for tessellation.");

            // Conservative: use the *minimum* radius of curvature (at major-axis ends),
            // R_min = b^2 / a, so the tightest part of the arc is within tolerance.
            double rMin = (minorRadius * minorRadius) / majorRadius;

            double a = Math.Max(majorRadius, minorRadius);

            // Worst chord error is at the tightest point (curvature radius b^2/a, speed b):
            // error = a * (1 - cos(dt / 2))
            double cosHalf = Math.Max(1.0 - SAGITTA_TOLERANCE_PX_ELLIPSE / a, -1.0);
            double maxStep = 2.0 * Math.Acos(cosHalf);

            // Keep the shape recognisable for tiny ellipses: at most 90 degrees per segment
            maxStep = Math.Min(maxStep, Math.PI / 2.0);

            int numSegments = (int)Math.Ceiling(sweepAngle / maxStep);

            if (numSegments > MAX_TESSELATION_SEGMENTS)
                numSegments = MAX_TESSELATION_SEGMENTS;

            return Math.Max(numSegments, MIN_TESSELATION_SEGMENTS); // At least four segments
        }


        public static int TessalateSplineArc(double arcLength, double worstCaseRadiusOfCurvature)
        {
            // Compute the number of segments needed to approximate a spline arc
            // with the given arc length, such that no segment exceeds maxSegmentLength in length.
            if (arcLength <= 0.0 || worstCaseRadiusOfCurvature <= 0.0)
                throw new ArgumentException("Invalid parameters for tessellation.");

            double maxChord = Math.Sqrt(8.0 * worstCaseRadiusOfCurvature * SAGITTA_TOLERANCE_PX);

            int numSegments = (int)Math.Ceiling(arcLength / maxChord);

            if (numSegments > MAX_TESSELATION_SEGMENTS)
                numSegments = MAX_TESSELATION_SEGMENTS;

            return Math.Max(numSegments, MIN_TESSELATION_SEGMENTS); // At least one segment
        }


    }


    public class PrimitiveDataStore
    {
        private const double LEN_EPS = 1e-8;  // tolerance for zero-length derivatives

        public int PId { get; private set; } = -1;  // unique identifier for the primitive

        public PrimitiveKind PKind { get; private set; }
        public LineStore LineData { get; private set; }
        public CircleStore CircleData { get; private set; }
        public EllipseStore EllipseData { get; private set; }
        public SplineStore SplineData { get; private set; }


        public PrimitiveDataStore(int p_id, Vector2 t_lineStartPt, Vector2 t_lineEndPt)
        {
            // Constructor for a line primitive
            PId = p_id;
            PKind = PrimitiveKind.Line;
            LineData = new LineStore(p_id, t_lineStartPt, t_lineEndPt);
        }


        public PrimitiveDataStore(int p_id, Vector2 t_circleCenterPt, double t_circleRadius,
            double t_startAngle, double t_endAngle, ArcType arcType)
        {
            // Constructor for a circle primitive
            PId = p_id;
            PKind = PrimitiveKind.Circle;
            CircleData = new CircleStore(p_id, t_circleCenterPt, t_circleRadius, t_startAngle, t_endAngle, arcType);
        }



        public PrimitiveDataStore(int p_id, Vector2 t_ellipseCenterPt, double t_majorRadius, double t_minorRadius,
            double t_rotationAngle, double t_startAngle, double t_endAngle, ArcType arcType)
        {
            // Constructor for an ellipse primitive
            PId = p_id;
            PKind = PrimitiveKind.Ellipse;
            EllipseData = new EllipseStore(p_id, t_ellipseCenterPt, t_majorRadius, t_minorRadius,
                t_rotationAngle, t_startAngle, t_endAngle, arcType);
            
        }



        public PrimitiveDataStore(int p_id, int t_degree, List<Vector2> t_controlPoints, List<double> t_weights,
            List<double> t_knots, bool t_isClosed, bool t_isPeriodic, bool t_isRational, List<Vector2> t_fitPoints)
        {
            // Constructor for a spline primitive
            PId = p_id;
            PKind = PrimitiveKind.Spline;
            SplineData = new SplineStore(p_id, t_degree, t_controlPoints, t_weights, t_knots, 
                t_isClosed, t_isPeriodic, t_isRational, t_fitPoints);
        }


        // --- Evaluation ---

        public Vector2 PointAt(double s, bool IsReversed)       // s in [0,1] by arc-length fraction
        {
            double p = ParamFromFraction(s, IsReversed);
            switch (PKind)
            {
                case PrimitiveKind.Line: return LineData.GetLinePoint(p);
                case PrimitiveKind.Circle: return CircleData.GetCirclePoint(p);
                case PrimitiveKind.Ellipse: return EllipseData.GetEllipsePoint(p);
                case PrimitiveKind.Spline: return SplineData.GetSplinePoint(p);
                default: throw new InvalidOperationException();
            }
        }

        public Vector2 TangentAt(double s, bool IsReversed)
        {
            double p = ParamFromFraction(s, IsReversed);
            Vector2 d;
            switch (PKind)
            {
                case PrimitiveKind.Line: d = LineData.GetLineDerivative(); break;
                case PrimitiveKind.Circle: d = CircleData.GetCircleDerivative(p); break;
                case PrimitiveKind.Ellipse: d = EllipseData.GetEllipseDerivative(p); break;
                case PrimitiveKind.Spline: d = SplineData.GetSplineDerivative(p); break;
                default: throw new InvalidOperationException();
            }
            if (IsReversed) d = -d;
            double len = Math.Sqrt(d.X * d.X + d.Y * d.Y);
            return len < LEN_EPS ? new Vector2(0, 0) : new Vector2((float)(d.X / len), (float)(d.Y / len));
        }


        public double CurvatureAt(double s, bool IsReversed)
        {
            double p = ParamFromFraction(s, IsReversed);
            Vector2 d1, d2;
            switch (PKind)
            {
                case PrimitiveKind.Line:
                    return 0.0;
                case PrimitiveKind.Circle:
                    d1 = CircleData.GetCircleDerivative(p);
                    d2 = CircleData.GetCircleSecondDerivative(p);
                    break;
                case PrimitiveKind.Ellipse:
                    d1 = EllipseData.GetEllipseDerivative(p);
                    d2 = EllipseData.GetEllipseSecondDerivative(p);
                    break;
                case PrimitiveKind.Spline:
                    d1 = SplineData.GetSplineDerivative(p);
                    d2 = SplineData.GetSplineSecondDerivative(p);
                    break;
                default: throw new InvalidOperationException();
            }
            if (IsReversed) d1 = -d1;
            double cross = d1.X * d2.Y - d1.Y * d2.X;
            double speed = Math.Sqrt(d1.X * d1.X + d1.Y * d1.Y);
            return speed < LEN_EPS ? 0.0 : cross / (speed * speed * speed);
        }


        private double ParamFromFraction(double s, bool IsReversed)
        {
            // Reversed half-edge: fraction s along the reversed traversal is
            // fraction (1 - s) along the primitive's native parameterization.
            double sEff = IsReversed ? 1.0 - s : s;

            switch (PKind)
            {
                case PrimitiveKind.Line:
                    {
                        return sEff;
                    }
                case PrimitiveKind.Circle:
                    {
                        double sweep = PrimitiveUtils.CCWSweep(CircleData.StartAngle, CircleData.EndAngle);
                        return CircleData.StartAngle + sEff * sweep;
                    }
                case PrimitiveKind.Ellipse:
                    {
                        return LookupByArcLength(
                            EllipseData.ArcLengthTableS,
                            EllipseData.ArcLengthTableParam,
                            sEff * EllipseData.ArcLengthTableS[EllipseData.ArcLengthTableS.Length - 1]);
                    }
                case PrimitiveKind.Spline:
                    {
                        return LookupByArcLength(
                            SplineData.ArcLengthTableS,
                            SplineData.ArcLengthTableParam,
                            sEff * SplineData.ArcLengthTableS[SplineData.ArcLengthTableS.Length - 1]);
                    }
                default:
                    throw new InvalidOperationException();
            }
        }

        // Given cumulative arc-length array S and parameter array P (same length,
        // both ascending), return the parameter at the given target arc length,
        // linearly interpolated between the bracketing samples.
        private static double LookupByArcLength(double[] S, double[] P, double target)
        {
            int i = BinarySearchInterval(S, target);
            int j = Math.Min(i + 1, S.Length - 1);
            double span = S[j] - S[i];
            double frac = span > 1e-15 ? (target - S[i]) / span : 0.0;
            return P[i] + frac * (P[j] - P[i]);
        }


        /// <summary>
        /// Returns the largest index i with arr[i] <= target, clamped to [0, arr.Length - 2].
        /// Assumes arr is sorted ascending with arr.Length >= 2.
        /// For target < arr[0], returns 0.
        /// For target >= arr[arr.Length - 1], returns arr.Length - 2.
        /// </summary>
        private static int BinarySearchInterval(double[] arr, double target)
        {
            int n = arr.Length;
            if (n < 2) return 0;

            if (target <= arr[0]) return 0;
            if (target >= arr[n - 1]) return n - 2;

            int lo = 0, hi = n - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (arr[mid] <= target) lo = mid;
                else hi = mid;
            }
            return lo;   // arr[lo] <= target < arr[lo + 1], so lo <= n - 2
        }


    }
}
