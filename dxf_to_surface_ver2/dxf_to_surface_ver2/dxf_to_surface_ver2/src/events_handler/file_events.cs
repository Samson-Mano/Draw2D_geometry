// OpenTK library
using dxf_to_surface_ver2.src.global_variables;
using dxf_to_surface_ver2.src.model_store.drawing_objects;
using dxf_to_surface_ver2.src.model_store.geom_objects;
using dxf_to_surface_ver2.src.model_store.model_objects;
using dxf_to_surface_ver2.src.model_store.model_objects.Geometry_Primitives;
using OpenTK;
using OpenTK.Graphics;
using OpenTK.Graphics.OpenGL4;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;



namespace dxf_to_surface_ver2.src.events_handler
{
    public static class file_events
    {

        private static double RoundToSixDigits(double value) => Math.Round(value, 6);


        // Equivalent of dxf_lines struct
        public class DxfLine
        {
            public Vector2 StartPt = new Vector2(0);
            public Vector2 EndPt = new Vector2(0);

            public static bool IsExist(Dictionary<int, DxfLine> allLines, DxfLine thisLn)
            {
                foreach (var ln in allLines.Values)
                {
                    if (ln.StartPt == thisLn.StartPt && ln.EndPt == thisLn.EndPt)
                        return true;

                    if (ln.StartPt == thisLn.EndPt && ln.EndPt == thisLn.StartPt)
                        return true;
                }
                return false;
            }
        }


        public class DxfCircle
        {
            public Vector2 CenterPt = new Vector2(0);
            public double Radius = 0.0;
            public double startAngle = 0.0;
            public double endAngle = 0.0;
            public int type = -1; // 0 for circle, 1 for arc


            public static bool IsExist(Dictionary<int, DxfCircle> allCircles, DxfCircle thisCircle)
            {
                foreach (var circle in allCircles.Values)
                {
                    if (circle.CenterPt == thisCircle.CenterPt &&
                        circle.type == thisCircle.type &&
                        Math.Abs(circle.Radius - thisCircle.Radius) < 1e-6 &&
                        Math.Abs(circle.startAngle - thisCircle.startAngle) < 1e-6 &&
                        Math.Abs(circle.endAngle - thisCircle.endAngle) < 1e-6)
                    {
                        return true;
                    }
                }
                return false;
            }



            public void getCircleVertices(ref List<Vector2> circle_vertices, int numSamples = 100)
            {
                if (type == 0) // Circle
                {
                    for (int i = 0; i < numSamples; i++)
                    {

                        double angle = (2.0 * Math.PI * i) / (double)numSamples;

                        float x = CenterPt.X + (float)(Radius * Math.Cos(angle));
                        float y = CenterPt.Y + (float)(Radius * Math.Sin(angle));

                        circle_vertices.Add(new Vector2(x, y));
                    }
                }
                else if (type == 1) // Arc
                {

                    double startAngleRad = startAngle;
                    double endAngleRad = endAngle;

                    // DXF arcs sweep counter-clockwise from start to end
                    double sweep = endAngleRad - startAngleRad;

                    // Wrap into (0, 2π]
                    sweep = sweep % (2.0 * Math.PI);
                    if (sweep <= 0.0)
                    {
                        sweep += 2.0 * Math.PI;
                    }


                    // Vertex count proportional to sweep, with a minimum of 2 so the loop is valid
                    int arcVertexCount = Math.Max(2, (int)Math.Ceiling(numSamples * (sweep / (2.0 * Math.PI))));


                    for (int i = 0; i < arcVertexCount; i++)
                    {
                        double t = (double)i / (double)(arcVertexCount - 1);
                        double angle = startAngleRad + t * sweep;

                        float x = CenterPt.X + (float)(Radius * Math.Cos(angle));
                        float y = CenterPt.Y + (float)(Radius * Math.Sin(angle));

                        circle_vertices.Add(new Vector2(x, y));
                    }
                }

            }

        }


        public class DxfEllipse
        {
            public Vector2 CenterPt = new Vector2(0);
            public double ellipseMajorAxis = 0.0;
            public double ellipseMinorAxis = 0.0;
            public double ellipseRotationAngle = 0.0; // in radians
            public double startParameter = 0.0; // in degrees
            public double endParameter = 0.0; // in degrees
            public int type = -1; // 0 for circle, 1 for arc
            public static bool IsExist(Dictionary<int, DxfEllipse> allEllipses, DxfEllipse thisEllipse)
            {
                foreach (var ellipse in allEllipses.Values)
                {
                    if (ellipse.CenterPt == thisEllipse.CenterPt &&
                        ellipse.type == thisEllipse.type &&
                        Math.Abs(ellipse.ellipseMajorAxis - thisEllipse.ellipseMajorAxis) < 1e-6 &&
                        Math.Abs(ellipse.ellipseMinorAxis - thisEllipse.ellipseMinorAxis) < 1e-6 &&
                        Math.Abs(ellipse.ellipseRotationAngle - thisEllipse.ellipseRotationAngle) < 1e-6 &&
                        Math.Abs(ellipse.startParameter - thisEllipse.startParameter) < 1e-6 &&
                        Math.Abs(ellipse.endParameter - thisEllipse.endParameter) < 1e-6)
                    {
                        return true;
                    }
                }
                return false;
            }

            public void getEllipseVertices(ref List<Vector2> ellipse_vertices, int numSamples = 100)
            {
                if (type == 0) // Full Ellipse
                {
                    // Create the rotation matrix for the ellipse
                    double cosTheta = Math.Cos(ellipseRotationAngle);
                    double sinTheta = Math.Sin(ellipseRotationAngle);


                    for (int i = 0; i < numSamples; i++)
                    {

                        double angle = (2.0 * Math.PI * i) / (double)numSamples;

                        float x = (float)(CenterPt.X +
                            ellipseMajorAxis * Math.Cos(angle) * cosTheta - ellipseMinorAxis * Math.Sin(angle) * sinTheta);

                        float y = (float)(CenterPt.Y +
                            ellipseMajorAxis * Math.Cos(angle) * sinTheta + ellipseMinorAxis * Math.Sin(angle) * cosTheta);

                        ellipse_vertices.Add(new Vector2(x, y));

                    }
                }
                else if (type == 1) // Elliptical Arc
                {

                    // Create the rotation matrix for the ellipse
                    double cosTheta = Math.Cos(ellipseRotationAngle);
                    double sinTheta = Math.Sin(ellipseRotationAngle);


                    double startAngleRad = startParameter;
                    double endAngleRad = endParameter;

                    // DXF arcs sweep counter-clockwise from start to end
                    double sweep = endAngleRad - startAngleRad;

                    // Wrap into (0, 2π]
                    sweep = sweep % (2.0 * Math.PI);
                    if (sweep <= 0.0)
                    {
                        sweep += 2.0 * Math.PI;
                    }


                    // Vertex count proportional to sweep, with a minimum of 2 so the loop is valid
                    int arcVertexCount = Math.Max(2, (int)Math.Ceiling(numSamples * (sweep / (2.0 * Math.PI))));


                    for (int i = 0; i < arcVertexCount; i++)
                    {
                        double t = (double)i / (double)(arcVertexCount - 1);
                        double angle = startAngleRad + t * sweep;

                        float x = (float)(CenterPt.X +
                        ellipseMajorAxis * Math.Cos(angle) * cosTheta - ellipseMinorAxis * Math.Sin(angle) * sinTheta);

                        float y = (float)(CenterPt.Y +
                            ellipseMajorAxis * Math.Cos(angle) * sinTheta + ellipseMinorAxis * Math.Sin(angle) * cosTheta);

                        ellipse_vertices.Add(new Vector2(x, y));
                    }
                }
            }

        }


        public class DxfSpline
        {
            public int degree = 0;
            public int flags = 0; // Flags (bit-coded): 1 = closed, 2 = periodic, 4 = rational, 8 = planar, 16 = linear
            public bool isClosed = false;
            public bool isPeriodic = false;
            public bool isRational = false;

            public List<Vector2> controlPoints = new List<Vector2>();
            public List<double> weights = new List<double>();      // same count as controlPoints (1.0 if not rational)
            public List<double> knotVector = new List<double>();
            public List<Vector2> fitPoints = new List<Vector2>();        // used if there are no control points

            public static bool IsExist(Dictionary<int, DxfSpline> all, DxfSpline s)
            {
                foreach (var e in all.Values)
                {
                    if (e.degree != s.degree ||
                        e.isClosed != s.isClosed ||
                        e.controlPoints.Count != s.controlPoints.Count ||
                        e.fitPoints.Count != s.fitPoints.Count ||
                        e.knotVector.Count != s.knotVector.Count)
                        continue;

                    bool same = true;
                    for (int i = 0; i < e.controlPoints.Count && same; i++)
                        same = e.controlPoints[i] == s.controlPoints[i] &&
                               Math.Abs(e.weights[i] - s.weights[i]) < 1e-6;
                    for (int i = 0; i < e.fitPoints.Count && same; i++)
                        same = e.fitPoints[i] == s.fitPoints[i];
                    for (int i = 0; i < e.knotVector.Count && same; i++)
                        same = Math.Abs(e.knotVector[i] - s.knotVector[i]) < 1e-6;

                    if (same) return true;
                }
                return false;
            }

            // Evaluate this spline's homogeneous coords at u (clamps/wraps u first).
            private void EvalHomogeneous(double u, out double xw, out double yw, out double w)
            {
                int p = degree;
                int n = controlPoints.Count - 1;

                double uc = ClampParam(u);

                // Pack control points + weights into homogeneous arrays.
                int count = controlPoints.Count;
                var dx = new double[count];
                var dy = new double[count];
                var dw = new double[count];
                for (int i = 0; i < count; i++)
                {
                    double wi = isRational ? weights[i] : 1.0;
                    dx[i] = controlPoints[i].X * wi;
                    dy[i] = controlPoints[i].Y * wi;
                    dw[i] = wi;
                }

                DeBoorCore(p, dx, dy, dw, knotVector.ToArray(), n, uc, out xw, out yw, out w);
            }

            private double ClampParam(double u)
            {
                int p = degree;
                int n = controlPoints.Count - 1;
                double uMin = knotVector[p];
                double uMax = knotVector[p + n]; // knotVector[n + 1];

                if (isPeriodic)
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


            private Vector2 GetSplinePoint(double u)
            {
                double x, y;

                EvalHomogeneous(u, out double xw, out double yw, out double w);
                if (isRational && Math.Abs(w) > 1e-12)
                {
                    x = xw / w;
                    y = yw / w;
                }
                else
                {
                    x = xw;
                    y = yw;
                }

                return new Vector2((float)x, (float)y);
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


            public void getSplineVertices(ref List<Vector2> splineVertices, int numSamples = 100)
            {

                int p = degree;
                int n = controlPoints.Count - 1;
                double uMin = knotVector[p];
                double uMax = knotVector[p + n]; // knotVector[n + 1];
                double span = uMax - uMin;

                if (span <= 0.0)
                {
                    // Degenerate: emit a single point repeated (or just the point once).
                    var pt = controlPoints[0];
                    splineVertices.Add(pt);
                    return;
                }

                // For a closed *non-periodic* spline (isClosed && !isPeriodic) the curve
                // still stops at uMax; the caller is responsible for closing the loop by
                // connecting the last vertex to the first. For periodic splines the seam
                // is already continuous, so we sample [uMin, uMax) to avoid duplicating.
                bool sampleHalfOpen = isPeriodic;
                int count = numSamples;

                int endExclusive = sampleHalfOpen ? count : count; // same count either way
                for (int i = 0; i < endExclusive; i++)
                {
                    double t = (double)i / (count - 1);     // 0..1 inclusive
                    if (sampleHalfOpen && i == count - 1) t = 1.0 - 1e-9; // avoid exact seam dup
                    double u = uMin + t * span;

                    Vector2 pt = GetSplinePoint(u);
                    splineVertices.Add(pt);
                }

            }



        }


        private static bool IsPointEqual(Vector2 pt1, Vector2 pt2, double tolerance = 1e-6)
        {
            return (Math.Abs(pt1.X - pt2.X) < tolerance) && (Math.Abs(pt1.Y - pt2.Y) < tolerance);
        }



        public static void import_DXF_file(string filePath, ref List<PrimitiveDataStore> primitives, 
            ref List<Vector2> scalingPoints, ref bool IsModelSet)
        {

            // Read the entire file into a string
            string fileContents = File.ReadAllText(filePath);

            // Split the string into lines
            var lines = new List<string>(fileContents.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None));

            Dictionary<int, DxfLine> allDxfLines = new Dictionary<int, DxfLine>();
            Dictionary<int, DxfCircle> allDxfCircles = new Dictionary<int, DxfCircle>();
            Dictionary<int, DxfEllipse> allDxfEllipses = new Dictionary<int, DxfEllipse>();
            Dictionary<int, DxfSpline> allDxfSplines = new Dictionary<int, DxfSpline>();

            int j = 0;

            int LineID = 0; // Unique ID for each drawing object
            int CircleID = 0;
            int EllipseID = 0;
            int SplineID = 0;

            // Process the lines
            while (j < lines.Count)
            {
                // Read the LINE Data
                if (lines[j] == "LINE")
                {
                    Vector2 lnStartPt = new Vector2(0);
                    Vector2 lnEndPt = new Vector2(0);

                    j = j + 5; // Move to the next five lines
                    while (j < lines.Count && lines[j] != "  0")
                    {
                        if (lines[j] == " 10")
                        {
                            lnStartPt.X = float.Parse(lines[j + 1], CultureInfo.InvariantCulture);
                        }
                        else if (lines[j] == " 20")
                        {
                            lnStartPt.Y = float.Parse(lines[j + 1], CultureInfo.InvariantCulture);
                        }
                        else if (lines[j] == " 11")
                        {
                            lnEndPt.X = float.Parse(lines[j + 1], CultureInfo.InvariantCulture);
                        }
                        else if (lines[j] == " 21")
                        {
                            lnEndPt.Y = float.Parse(lines[j + 1], CultureInfo.InvariantCulture);
                        }

                        j++;
                    }

                    // Add line
                    if (!IsPointEqual(lnStartPt, lnEndPt))
                    {
                        var lineSegment = new DxfLine
                        {
                            StartPt = lnStartPt,
                            EndPt = lnEndPt
                        };

                        if (!DxfLine.IsExist(allDxfLines, lineSegment))
                        {
                            allDxfLines.Add(LineID, lineSegment);
                            LineID++;
                        }
                    }
                }

                // Read the POLYLINE / LWPOLYLINE Data
                if (j < lines.Count && (lines[j].Trim() == "POLYLINE" || lines[j].Trim() == "LWPOLYLINE"))
                {
                    bool isLwPolyline = lines[j].Trim() == "LWPOLYLINE";
                    bool isClosed = false;
                    bool inVertex = false;          // true while inside a VERTEX of an old-style POLYLINE
                    int vertexFlags = 0;
                    var polylinePoints = new List<Vector2>();

                    double curX = 0.0, curY = 0.0;
                    bool haveX = false, haveY = false;

                    j++; // Move to the first group code of the entity

                    while (j + 1 < lines.Count)
                    {
                        string code = lines[j].Trim();
                        string value = lines[j + 1].Trim();

                        if (code == "0")
                        {
                            // Store the finished VERTEX (skip spline frame control points, flag 16)
                            if (inVertex && haveX && haveY && (vertexFlags & 16) == 0)
                                polylinePoints.Add(new Vector2((float)curX, (float)curY));

                            inVertex = false;
                            haveX = haveY = false;
                            vertexFlags = 0;

                            if (!isLwPolyline && value == "VERTEX")
                            {
                                inVertex = true;
                                j += 2;
                                continue;
                            }

                            break; // SEQEND or the next entity
                        }

                        switch (code)
                        {
                            case "70":
                                int flags = int.Parse(value, CultureInfo.InvariantCulture);
                                if (inVertex)
                                    vertexFlags = flags;
                                else
                                    isClosed = (flags & 1) != 0;
                                break;

                            case "10":
                                if (isLwPolyline || inVertex) // ignore the POLYLINE header's dummy point
                                {
                                    curX = double.Parse(value, CultureInfo.InvariantCulture);
                                    haveX = true;
                                }
                                break;

                            case "20":
                                if (isLwPolyline || inVertex)
                                {
                                    curY = double.Parse(value, CultureInfo.InvariantCulture);
                                    haveY = true;

                                    if (isLwPolyline && haveX)
                                    {
                                        polylinePoints.Add(new Vector2((float)curX, (float)curY));
                                        haveX = haveY = false;
                                    }
                                }
                                break;
                        }

                        j += 2; // Always advance by a full code/value pair
                    }

                    // Closed: n segments (last wraps to first). Open: n-1 segments.
                    int n = polylinePoints.Count;
                    int segCount = isClosed ? n : n - 1;

                    for (int i = 0; i < segCount; i++)
                    {
                        Vector2 lnStartPt = polylinePoints[i];
                        Vector2 lnEndPt = polylinePoints[(i + 1) % n];

                        if (IsPointEqual(lnStartPt, lnEndPt))
                            continue;

                        var lineSegment = new DxfLine { StartPt = lnStartPt, EndPt = lnEndPt };

                        if (!DxfLine.IsExist(allDxfLines, lineSegment))
                        {
                            allDxfLines.Add(LineID, lineSegment);
                            LineID++;
                        }
                    }
                }


                // Read the CIRCLE Data
                if (j < lines.Count && lines[j].Trim() == "CIRCLE")
                {
                    Vector2 centerPt = new Vector2(0);
                    double radius = 0.0;

                    j++; // move to the first group code line
                         // Read (code, value) pairs until the next entity starts ("0")
                    while (j + 1 < lines.Count && lines[j].Trim() != "0")
                    {
                        string code = lines[j].Trim();
                        string value = lines[j + 1].Trim();

                        if (code == "10") centerPt.X = float.Parse(value, CultureInfo.InvariantCulture);
                        else if (code == "20") centerPt.Y = float.Parse(value, CultureInfo.InvariantCulture);
                        else if (code == "40") radius = double.Parse(value, CultureInfo.InvariantCulture);

                        j += 2;
                    }

                    DxfCircle circle = new DxfCircle
                    {
                        CenterPt = centerPt,
                        Radius = radius,
                        startAngle = 0.0,
                        endAngle = 2.0 * Math.PI,
                        type = 0 // Mark as circle
                    };

                    if (!DxfCircle.IsExist(allDxfCircles, circle))
                    {
                        allDxfCircles.Add(CircleID, circle);
                        CircleID++;
                    }
                }

                // Read the ARC Data
                if (j < lines.Count && lines[j].Trim() == "ARC")
                {
                    Vector2 centerPt = new Vector2(0);
                    double radius = 0.0, startAng = 0.0, endAng = 0.0;

                    j++;
                    while (j + 1 < lines.Count && lines[j].Trim() != "0")
                    {
                        string code = lines[j].Trim();
                        string value = lines[j + 1].Trim();

                        if (code == "10") centerPt.X = float.Parse(value, CultureInfo.InvariantCulture);
                        else if (code == "20") centerPt.Y = float.Parse(value, CultureInfo.InvariantCulture);
                        else if (code == "40") radius = double.Parse(value, CultureInfo.InvariantCulture);
                        else if (code == "50") startAng = double.Parse(value, CultureInfo.InvariantCulture);
                        else if (code == "51") endAng = double.Parse(value, CultureInfo.InvariantCulture);

                        j += 2;
                    }

                    // DXF circle angles are in degrees, convert to radians for internal representation
                    DxfCircle arc = new DxfCircle
                    {
                        CenterPt = centerPt,
                        Radius = radius,
                        startAngle = startAng * (Math.PI / 180.0),
                        endAngle = endAng * (Math.PI / 180.0),
                        type = 1 // Mark as arc
                    };

                    if (!DxfCircle.IsExist(allDxfCircles, arc))
                    {
                        allDxfCircles.Add(CircleID, arc);
                        CircleID++;
                    }
                }


                // Read the ELLIPSE data (covers both full ellipses and elliptical arcs)
                if (j < lines.Count && lines[j].Trim() == "ELLIPSE")
                {
                    Vector2 centerPt = new Vector2(0);
                    double majorX = 0.0, majorY = 0.0;
                    double ratio = 1.0;
                    double startParam = 0.0;
                    double endParam = 2.0 * Math.PI; // defaults describe a full ellipse

                    j++; // move to the first group code line
                    while (j + 1 < lines.Count && lines[j].Trim() != "0")
                    {
                        string code = lines[j].Trim();
                        string value = lines[j + 1].Trim();

                        switch (code)
                        {
                            case "10": centerPt.X = float.Parse(value, CultureInfo.InvariantCulture); break;
                            case "20": centerPt.Y = float.Parse(value, CultureInfo.InvariantCulture); break;
                            case "11": majorX = double.Parse(value, CultureInfo.InvariantCulture); break;
                            case "21": majorY = double.Parse(value, CultureInfo.InvariantCulture); break;
                            case "40": ratio = double.Parse(value, CultureInfo.InvariantCulture); break;
                            case "41": startParam = double.Parse(value, CultureInfo.InvariantCulture); break;
                            case "42": endParam = double.Parse(value, CultureInfo.InvariantCulture); break;
                        }

                        j += 2;
                    }

                    // DXF elliptial start and end parameters are in radians, so no conversion needed

                    double majorLen = Math.Sqrt(majorX * majorX + majorY * majorY);
                    double minorLen = majorLen * ratio;
                    double rotation = Math.Atan2(majorY, majorX); // radians

                    // Full ellipse if the sweep is 0..2π (or any start == end modulo 2π)
                    double sweep = endParam - startParam;
                    bool isFull = Math.Abs(sweep) < 1e-9
                               || Math.Abs(Math.Abs(sweep) - 2.0 * Math.PI) < 1e-6;


                    DxfEllipse ellipse = new DxfEllipse
                    {
                        CenterPt = centerPt,
                        ellipseMajorAxis = majorLen,
                        ellipseMinorAxis = minorLen,
                        ellipseRotationAngle = rotation,
                        startParameter = isFull ? 0.0 : startParam,
                        endParameter = isFull ? 2.0 * Math.PI : endParam,
                        type = isFull ? 0 : 1 // 0 = full ellipse, 1 = elliptical arc
                    };

                    if (!DxfEllipse.IsExist(allDxfEllipses, ellipse))
                    {
                        allDxfEllipses.Add(EllipseID, ellipse);
                        EllipseID++;
                    }
                }


                // Read the SPLINE data
                if (j < lines.Count && lines[j].Trim() == "SPLINE")
                {
                    int flags = 0, degree = 0;
                    var knots = new List<double>();
                    var weights = new List<double>();
                    var ctrlX = new List<double>();
                    var ctrlY = new List<double>();
                    var fitX = new List<double>();
                    var fitY = new List<double>();

                    j++; // move to the first group code line
                    while (j + 1 < lines.Count && lines[j].Trim() != "0")
                    {
                        string code = lines[j].Trim();
                        string value = lines[j + 1].Trim();

                        switch (code)
                        {
                            case "70": flags = int.Parse(value, CultureInfo.InvariantCulture); break;
                            case "71": degree = int.Parse(value, CultureInfo.InvariantCulture); break;

                            case "40": knots.Add(double.Parse(value, CultureInfo.InvariantCulture)); break;
                            case "41": weights.Add(double.Parse(value, CultureInfo.InvariantCulture)); break;

                            // 10 starts a new control point, 20 fills in its Y
                            case "10": ctrlX.Add(double.Parse(value, CultureInfo.InvariantCulture)); ctrlY.Add(0.0); break;
                            case "20": if (ctrlY.Count > 0) ctrlY[ctrlY.Count - 1] = double.Parse(value, CultureInfo.InvariantCulture); break;

                            // 11 starts a new fit point, 21 fills in its Y
                            case "11": fitX.Add(double.Parse(value, CultureInfo.InvariantCulture)); fitY.Add(0.0); break;
                            case "21": if (fitY.Count > 0) fitY[fitY.Count - 1] = double.Parse(value, CultureInfo.InvariantCulture); break;

                                // 72/73/74 (counts), 42-44 (tolerances), 12/13 (tangents), 30/31/32... are ignored
                        }

                        j += 2;
                    }

                    DxfSpline spline = new DxfSpline
                    {
                        degree = degree,
                        flags = flags,
                        isClosed = (flags & 1) != 0,
                        isPeriodic = (flags & 2) != 0,
                        isRational = (flags & 4) != 0,
                        knotVector = knots
                    };

                    for (int i = 0; i < ctrlX.Count; i++)
                    {
                        spline.controlPoints.Add(new Vector2((float)ctrlX[i], (float)ctrlY[i]));
                        spline.weights.Add(i < weights.Count ? weights[i] : 1.0);
                    }

                    for (int i = 0; i < fitX.Count; i++)
                    {
                        spline.fitPoints.Add(new Vector2((float)fitX[i], (float)fitY[i]));
                    }

                    if (!DxfSpline.IsExist(allDxfSplines, spline))
                    {
                        allDxfSplines.Add(SplineID, spline);
                        SplineID++;
                    }
                }

                j++;
            }

            scalingPoints = new List<Vector2>();

            foreach (DxfLine ln in allDxfLines.Values)
            {
                scalingPoints.Add(ln.StartPt);
                scalingPoints.Add(ln.EndPt);
            }


            foreach (DxfCircle circle in allDxfCircles.Values)
            {
                circle.getCircleVertices(ref scalingPoints);
            }


            foreach (DxfEllipse ellipse in allDxfEllipses.Values)
            {
                ellipse.getEllipseVertices(ref scalingPoints);
            }

            foreach (DxfSpline spline in allDxfSplines.Values)
            {
                spline.getSplineVertices(ref scalingPoints);
            }


            Vector2 GeometryCenter = gvariables_static.FindGeometricCenter(scalingPoints);
            Tuple<Vector2, Vector2> geom_extremes = gvariables_static.FindMinMaxXY(scalingPoints);


            // Set the geometry bounds
            Vector2 min_bounds = geom_extremes.Item1; // Minimum bound
            Vector2 max_bounds = geom_extremes.Item2; // Maximum bound

            Vector2 geom_bounds = max_bounds - min_bounds;

            double max_dimension = geom_bounds.Length; // Math.Max(geom_bounds.X, geom_bounds.Y);


            // Scale the model to 100 x 100 units for intersection and splitting
            double model_scale_factor = 100.0 / max_dimension;


            // Perform Planar Graph Transformation of Geometry objects by Intersection and Splitting
            IntersectionSplitting.Intersection_and_Splitting(ref allDxfLines, ref allDxfCircles, 
                ref allDxfEllipses, ref allDxfSplines, GeometryCenter, model_scale_factor);


            // Create PrimitiveDataStore objects from the transformed geometry
            int GeomObjectID = 0; // Unique ID for each geometric object

            foreach (DxfLine ln in allDxfLines.Values)
            {
                // Create a PrimitiveDataStore for the line segment
                PrimitiveDataStore primitive = new PrimitiveDataStore(GeomObjectID, ln.StartPt, ln.EndPt);
                
                primitives.Add(primitive);
                GeomObjectID++; 
            }

            foreach (DxfCircle circle in allDxfCircles.Values)
            {
                // Create a PrimitiveDataStore for the circle or circular arc
                ArcType type = circle.type == 0 ? ArcType.Full : ArcType.Arc;

                PrimitiveDataStore primitive = new PrimitiveDataStore(GeomObjectID, 
                    circle.CenterPt, circle.Radius,circle.startAngle,circle.endAngle, type); 
                
                primitives.Add(primitive);
                GeomObjectID++;
            }

            foreach (DxfEllipse ellipse in allDxfEllipses.Values)
            {
                // Create a PrimitiveDataStore for the ellipse or elliptical arc
                ArcType type = ellipse.type == 0 ? ArcType.Full : ArcType.Arc;

                PrimitiveDataStore primitive = new PrimitiveDataStore(GeomObjectID,
                    ellipse.CenterPt, ellipse.ellipseMajorAxis, ellipse.ellipseMinorAxis,
                    ellipse.ellipseRotationAngle, ellipse.startParameter, ellipse.endParameter, type);

                primitives.Add(primitive);
                GeomObjectID++;
            }

            foreach (DxfSpline spline in allDxfSplines.Values)
            {
                // Create a PrimitiveDataStore for the spline
                PrimitiveDataStore primitive = new PrimitiveDataStore(GeomObjectID, spline.degree, spline.controlPoints,
                    spline.weights, spline.knotVector, spline.isClosed,
                    spline.isPeriodic, spline.isRational, spline.fitPoints);
             
                primitives.Add(primitive);
                 GeomObjectID++;
            }


            if(primitives.Count == 0)
            {
                IsModelSet = false;
                return;
            }

            IsModelSet = true;

        }



        public static void export_FDM_surface(string filePath, PlanarGraphStore planargraph)
        {
            // Write the planargraph to a binary file using the serializer
            planargraph_serializer.export_FDM_surface(filePath, planargraph);

        }


        public static PlanarGraphStore import_FDM_surface(string filePath)
        {
            // Read the planargraph from a binary file using the serializer
            return planargraph_serializer.import_FDM_surface(filePath);

        }

        //_____



    }
}
