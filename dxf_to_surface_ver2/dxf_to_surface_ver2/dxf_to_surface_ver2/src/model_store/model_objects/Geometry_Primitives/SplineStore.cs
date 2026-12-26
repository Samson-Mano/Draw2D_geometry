using OpenTK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface_ver2.src.model_store.model_objects.Geometry_Primitives
{

    public class SplineStore
    {
        public int SplineId { get; private set; }

        public int Degree { get; private set; }

        public List<Vector2> ControlPoints { get; private set; } = new List<Vector2>();

        public List<double> Knots { get; private set; } = new List<double>(); // Length = ControlPoints.Count + Degree + 1

        public List<double> Weights { get; private set; } = new List<double>(); // 1.0 for non-rational splines

        public bool IsClosed { get; private set; } = false;

        public bool IsPeriodic { get; private set; } = false;

        public bool IsRational { get; private set; } = false;


        // fit-point splines (LibreCAD "spline through points"):
        // set controlPoints/weights/knots by *interpolation* at import, OR
        // keep fitPoints and interpolate lazily. Prefer the former.
        public List<Vector2> FitPoints { get; private set; } = new List<Vector2>();  // informational / fallback


        public double[] ArcLengthTableParam { get; private set; }   // null until built
        public double[] ArcLengthTableS { get; private set; }       // null until built

        public SplineStore(int splineID, int degree, List<Vector2> controlPoints, List<double> weights,
            List<double> knots, bool isClosed, bool isPeriodic, bool isRational, List<Vector2> fitPoints)
        {
            SplineId = splineID;
            Degree = degree;
            ControlPoints = controlPoints;
            Weights = weights;
            Knots = knots;
            IsClosed = isClosed;
            IsPeriodic = isPeriodic;
            IsRational = isRational;
            FitPoints = fitPoints;
        
            // Build the Arc-length table for the spline
            BuildArcLengthTable();
        }



        // Evaluate this spline's homogeneous coords at u (clamps/wraps u first).
        private void EvalHomogeneous(double u, out double xw, out double yw, out double w)
        {
            int p = Degree;
            int n = ControlPoints.Count - 1;

            double uc = ClampParam(u);

            // Pack control points + weights into homogeneous arrays.
            int count = ControlPoints.Count;
            var dx = new double[count];
            var dy = new double[count];
            var dw = new double[count];
            for (int i = 0; i < count; i++)
            {
                double wi = IsRational ? Weights[i] : 1.0;
                dx[i] = ControlPoints[i].X * wi;
                dy[i] = ControlPoints[i].Y * wi;
                dw[i] = wi;
            }

            DeBoorCore(p, dx, dy, dw, Knots.ToArray(), n, uc, out xw, out yw, out w);
        }


        // Evaluate an arbitrary homogeneous NURBS at u. `u` must already be in
        // the domain of `knots` — callers are responsible for clamping/wrapping.
        private void EvalHomogeneousArbitrary(
            int p, double[] dx, double[] dy, double[] dw,
            double[] knots, int n, double u,
            out double xw, out double yw, out double w)
        {
            DeBoorCore(p, dx, dy, dw, knots, n, u, out xw, out yw, out w);
        }



        // Pure De Boor recursion on the arrays. No `this` access.
        private static void DeBoorCore(
            int p, double[] dx, double[] dy, double[] dw,
            double[] knots, int n, double u,
            out double xw, out double yw, out double w)
        {
            int k;
            if (u >= knots[n + 1]) k = n;
            else
            {
                int lo = p, hi = n + 1;
                while (hi - lo > 1)
                {
                    int mid = (lo + hi) >> 1;
                    if (u < knots[mid]) hi = mid; else lo = mid;
                }
                k = lo;
            }

            int m = p + 1;
            var bx = new double[m];
            var by = new double[m];
            var bw = new double[m];
            for (int j = 0; j < m; j++)
            {
                int idx = k - p + j;
                bx[j] = dx[idx];
                by[j] = dy[idx];
                bw[j] = dw[idx];
            }

            for (int r = 1; r <= p; r++)
            {
                for (int j = p; j >= r; j--)
                {
                    int i = j + k - p;
                    double denom = knots[i + p - r + 1] - knots[i];
                    double alpha = denom == 0.0 ? 0.0 : (u - knots[i]) / denom;
                    bx[j] = (1.0 - alpha) * bx[j - 1] + alpha * bx[j];
                    by[j] = (1.0 - alpha) * by[j - 1] + alpha * by[j];
                    bw[j] = (1.0 - alpha) * bw[j - 1] + alpha * bw[j];
                }
            }
            xw = bx[p]; yw = by[p]; w = bw[p];
        }



        // First derivative of the NURBS at u, in double.
        private void GetSplineDerivativeD(double u, out double dx, out double dy)
        {
            int p = Degree;
            if (p == 0) { dx = dy = 0; return; }

            // Point and its homogeneous evaluation at u (needed for the quotient rule).
            EvalHomogeneous(u, out double xw, out double yw, out double w);

            // Build the derivative NURBS in homogeneous coords, degree p-1.
            int n = ControlPoints.Count - 1;
            var knots = this.Knots;

            // Derivative control points: Q_i = p * (Pw_{i+1} - Pw_i) / (U_{i+p+1} - U_{i+1})
            // where Pw_i = w_i * P_i (homogeneous).
            int dCount = n;   // one fewer control point
            var qx = new double[dCount];
            var qy = new double[dCount];
            var qw = new double[dCount];
            for (int i = 0; i < dCount; i++)
            {
                double wi = IsRational ? Weights[i] : 1.0;
                double wi1 = IsRational ? Weights[i + 1] : 1.0;
                double denom = knots[i + p + 1] - knots[i + 1];
                if (Math.Abs(denom) < 1e-12)
                {
                    qx[i] = qy[i] = 0;
                    qw[i] = 0;
                    continue;
                }
                qx[i] = p * (ControlPoints[i + 1].X * wi1 - ControlPoints[i].X * wi) / denom;
                qy[i] = p * (ControlPoints[i + 1].Y * wi1 - ControlPoints[i].Y * wi) / denom;
                qw[i] = p * (wi1 - wi) / denom;
            }

            // Derivative knot vector: drop first and last.
            var dKnots = new double[knots.Count - 2];
            for (int i = 0; i < dKnots.Length; i++) dKnots[i] = knots[i + 1];

            // Evaluate the derivative NURBS at u. This is a De Boor call with:
            //   degree = p-1, controlPoints = (qx, qy, qw), knots = dKnots.
            double uClamped = ClampParam(u);
            EvalHomogeneousArbitrary(p - 1, qx, qy, qw, dKnots, qx.Length - 1, uClamped,
                      out double xwPrime, out double ywPrime, out double wPrime);

            // Rational quotient rule:
            //   d/du (xw/w) = (xw' * w - xw * w') / w^2
            //   d/du (yw/w) = (yw' * w - yw * w') / w^2
            if (IsRational && Math.Abs(w) > 1e-12)
            {
                double w2 = w * w;
                dx = (xwPrime * w - xw * wPrime) / w2;
                dy = (ywPrime * w - yw * wPrime) / w2;
            }
            else
            {
                dx = xwPrime;
                dy = ywPrime;
            }
        }


        /// <summary>
        /// Clamps or wraps u into the valid parameter domain of this spline.
        /// For a clamped (non-periodic) spline, the domain is [knots[p], knots[n+1]];
        /// For a periodic spline, u is wrapped into that same interval by modular
        /// arithmetic, so the returned value is always in [knots[p], knots[n+1]).
        /// </summary>
        private double ClampParam(double u)
        {
            int p = Degree;
            int n = ControlPoints.Count - 1;
            double uMin = Knots[p];
            double uMax = Knots[p + n];  // Knots[n + 1]; ??????????? Check this, it should be Knots[Degree + ControlPoints.Count] for the last knot of the spline domain.

            if (IsPeriodic)
            {
                double span = uMax - uMin;
                if (span <= 0.0)
                    return uMin;                       // degenerate periodic: collapse to uMin
                                                       // Wrap into [uMin, uMin + span). The double-mod handles negative u.
                return uMin + ((u - uMin) % span + span) % span;
            }

            if (u < uMin) return uMin;
            if (u > uMax) return uMax;
            return u;
        }

        private void GetSplinePointD(double u, out double x, out double y)
        {
            EvalHomogeneous(u, out double xw, out double yw, out double w);
            if (IsRational && Math.Abs(w) > 1e-12) { x = xw / w; y = yw / w; }
            else { x = xw; y = yw; }
        }


        private void GetSplineSecondDerivativeD(double u, out double ddx, out double ddy)
        {
            int p = Degree;
            if (p < 2) { ddx = ddy = 0; return; }       // linear/constant → zero 2nd deriv

            // --- Pack homogeneous control points once ---
            int count = ControlPoints.Count;
            var dx = new double[count];
            var dy = new double[count];
            var dw = new double[count];
            for (int i = 0; i < count; i++)
            {
                double wi = IsRational ? Weights[i] : 1.0;
                dx[i] = ControlPoints[i].X * wi;
                dy[i] = ControlPoints[i].Y * wi;
                dw[i] = wi;
            }
            var knots = Knots.ToArray();

            // --- First derivative NURBS (degree p-1) ---
            BuildDerivativeNurbs(p, dx, dy, dw, knots,
                out var dx1, out var dy1, out var dw1, out var k1);

            // --- Second derivative NURBS (degree p-2) ---
            BuildDerivativeNurbs(p - 1, dx1, dy1, dw1, k1,
                out var dx2, out var dy2, out var dw2, out var k2);

            // --- Evaluate point, 1st and 2nd homogeneous derivatives at the same u ---
            double uClamped = ClampParam(u);
            int n2 = dx2.Length - 1;
            EvalHomogeneousArbitrary(p - 2, dx2, dy2, dw2, k2, n2, uClamped,
                out double xw2, out double yw2, out double w2);

            // Need w, w', w'' for the rational quotient rule on the 2nd derivative:
            //   P = xw / w
            //   P' = (xw' - P w') / w
            //   P'' = (xw'' - 2 P' w' - P w'') / w        (standard formula)
            EvalHomogeneous(uClamped, out double xw, out double yw, out double w);

            // w' and xw', yw' are the 1st-derivative NURBS evaluated at u:
            int n1 = dx1.Length - 1;
            EvalHomogeneousArbitrary(p - 1, dx1, dy1, dw1, k1, n1, uClamped,
                out double xw1, out double yw1, out double w1);

            if (IsRational && Math.Abs(w) > 1e-12)
            {
                double invW = 1.0 / w;
                // First derivatives (needed for the 2nd-derivative quotient rule)
                double Px = xw * invW;
                double Py = yw * invW;
                double Pdx = (xw1 - Px * w1) * invW;
                double Pdy = (yw1 - Py * w1) * invW;

                // Second derivatives:
                //   P'' = (Pw'' - 2 P' w' - P w'') / w
                ddx = (xw2 - 2.0 * Pdx * w1 - Px * w2) * invW;
                ddy = (yw2 - 2.0 * Pdy * w1 - Py * w2) * invW;
            }
            else
            {
                // Non-rational: w ≡ 1, so P'' = xw''
                ddx = xw2;
                ddy = yw2;
            }
        }


        // Build the derivative NURBS of a (possibly rational) NURBS.
        // Input:  degree p, homogeneous control points (dx, dy, dw), knot vector knots.
        // Output: degree p-1, control points (qx, qy, qw), knot vector dKnots.
        private void BuildDerivativeNurbs(
            int p, double[] dx, double[] dy, double[] dw, double[] knots,
            out double[] qx, out double[] qy, out double[] qw, out double[] dKnots)
        {
            int dCount = dx.Length - 1;                 // one fewer control point
            qx = new double[dCount];
            qy = new double[dCount];
            qw = new double[dCount];

            for (int i = 0; i < dCount; i++)
            {
                double denom = knots[i + p + 1] - knots[i + 1];
                if (Math.Abs(denom) < 1e-12) { qx[i] = qy[i] = qw[i] = 0; continue; }
                qx[i] = p * (dx[i + 1] - dx[i]) / denom;
                qy[i] = p * (dy[i + 1] - dy[i]) / denom;
                qw[i] = p * (dw[i + 1] - dw[i]) / denom;
            }

            dKnots = new double[knots.Length - 2];
            for (int i = 0; i < dKnots.Length; i++) dKnots[i] = knots[i + 1];
        }


        public Vector2 GetSplinePoint(double u)
        {
            GetSplinePointD(u, out double x, out double y);
            return new Vector2((float)x, (float)y);
        }




        public Vector2 GetSplineDerivative(double u)
        {
            // Evaluate the first derivative of the spline at parameter u
            // using De Boor's algorithm for derivatives
            GetSplineDerivativeD(u, out double dx, out double dy);
            return new Vector2((float)dx, (float)dy);
        }


        public Vector2 GetSplineSecondDerivative(double u)
        {
            // Evaluate the second derivative of the spline at parameter u
            // using De Boor's algorithm for second derivatives
            GetSplineSecondDerivativeD(u, out double ddx, out double ddy);
            return new Vector2((float)ddx, (float)ddy);
        }


        public float EstimateMinCurvatureRadius(int samples = 64)
        {
            // Used for the Visualization of the spline, to determine how finely to tessellate it.
            // Not used in solver

            double uMin = Knots[Degree];
            double uMax = Knots[Degree + ControlPoints.Count - 1];  // Knots[ControlPoints.Count - 1 + 1];   // knots[n+1] ???????? Check this, it should be Knots[Degree + ControlPoints.Count] for the last knot of the spline domain.
            double minR = double.PositiveInfinity;

            for (int i = 0; i <= samples; i++)
            {
                double u = uMin + (uMax - uMin) * i / samples;

                Vector2 d1 = GetSplineDerivative(u);
                Vector2 d2 = GetSplineSecondDerivative(u);

                double cross = Math.Abs(d1.X * d2.Y - d1.Y * d2.X);
                double speed = d1.Length;
                if (speed < 1e-9) continue;            // stationary point: κ undefined, skip

                double kappa = cross / (speed * speed * speed);   // |P'×P''| / |P'|³
                if (kappa > 1e-12)
                {
                    double R = 1.0 / kappa;
                    if (R < minR) minR = R;
                }
            }

            return float.IsInfinity((float)minR) ? float.PositiveInfinity : (float)minR;
        }




        private (double[] Params, double[] S) BuildArcLengthTable(int samples = 64)
        {
            double uMin = Knots[Degree];
            double uMax = Knots[Degree + ControlPoints.Count - 1];  // Knots[ControlPoints.Count - 1 + 1];   // knots[n+1] ???????? Check this, it should be Knots[Degree + ControlPoints.Count] for the last knot of the spline domain.
            if (IsPeriodic)
            {
                // For a periodic spline, the domain is one period; the table covers it.
                uMax = Knots[ControlPoints.Count];
            }

            if (uMax <= uMin) { ArcLengthTableParam = new[] { uMin }; ArcLengthTableS = new[] { 0.0 }; return (ArcLengthTableParam, ArcLengthTableS); }

            var ps = new double[samples + 1];
            var ss = new double[samples + 1];
            ps[0] = uMin; ss[0] = 0.0;
            double du = (uMax - uMin) / samples;

            for (int i = 1; i <= samples; i++)
            {
                double u0 = uMin + (i - 1) * du;
                double u1 = uMin + i * du;
                ps[i] = u1;

                // 4-point Gauss-Legendre on [u0, u1] for ∫|dP/du| du.
                double half = 0.5 * (u1 - u0), mid = 0.5 * (u1 + u0);
                double[] gx = { -0.861136311594053, -0.339981043584856, 0.339981043584856, 0.861136311594053 };
                double[] gw = { 0.347854845137454, 0.652145154862546, 0.652145154862546, 0.347854845137454 };
                double sum = 0.0;
                for (int k = 0; k < 4; k++)
                {
                    double u = mid + half * gx[k];
                    GetSplineDerivativeD(u, out double dx, out double dy);
                    sum += gw[k] * Math.Sqrt(dx * dx + dy * dy);
                }
                ss[i] = ss[i - 1] + half * sum;
            }
            ArcLengthTableParam = ps;
            ArcLengthTableS = ss;
            return (ps, ss);
        }

        public double GetArcLength()
        {
            if (ArcLengthTableS == null || ArcLengthTableS.Length == 0) BuildArcLengthTable();
            return ArcLengthTableS[ArcLengthTableS.Length - 1];
        }

    }


}
