using dxf_to_surface.src.events_handler;
using dxf_to_surface.src.global_variables;
using dxf_to_surface.src.model_store.geom_objects;
using dxf_to_surface.src.opentk_control.opentk_buffer;
using dxf_to_surface.src.opentk_control.shader_compiler;
// OpenTK library
using OpenTK;
using OpenTK.Graphics;
using OpenTK.Graphics.OpenGL4;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;


namespace dxf_to_surface.src.model_store.drawing_objects
{

    public class spline_store
    {
        public int spline_id;
        public int degree;
        public List<Vector2> controlPoints;
        public List<double> weights;     // 1.0 for non-rational
        public List<double> knots;       // length == controlPoints.Count + degree + 1
        public bool isClosed;
        public bool isPeriodic;
        public bool isRational;

        public Vector2 splinestartPt;
        public Vector2 splineendPt;


        // fit-point splines (LibreCAD "spline through points"):
        // set controlPoints/weights/knots by *interpolation* at import, OR
        // keep fitPoints and interpolate lazily. Prefer the former.
        public List<Vector2> fitPoints;  // informational / fallback


        public double[] ArcLengthTableParam;   // null until built
        public double[] ArcLengthTableS;       // null until built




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

            DeBoorCore(p, dx, dy, dw, knots.ToArray(), n, uc, out xw, out yw, out w);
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
            int p = degree;
            if (p == 0) { dx = dy = 0; return; }

            // Point and its homogeneous evaluation at u (needed for the quotient rule).
            EvalHomogeneous(u, out double xw, out double yw, out double w);

            // Build the derivative NURBS in homogeneous coords, degree p-1.
            int n = controlPoints.Count - 1;
            var knots = this.knots;

            // Derivative control points: Q_i = p * (Pw_{i+1} - Pw_i) / (U_{i+p+1} - U_{i+1})
            // where Pw_i = w_i * P_i (homogeneous).
            int dCount = n;   // one fewer control point
            var qx = new double[dCount];
            var qy = new double[dCount];
            var qw = new double[dCount];
            for (int i = 0; i < dCount; i++)
            {
                double wi = isRational ? weights[i] : 1.0;
                double wi1 = isRational ? weights[i + 1] : 1.0;
                double denom = knots[i + p + 1] - knots[i + 1];
                if (Math.Abs(denom) < 1e-12) { qx[i] = qy[i] = 0; qw[i] = 0; continue; }
                qx[i] = p * (controlPoints[i + 1].X * wi1 - controlPoints[i].X * wi) / denom;
                qy[i] = p * (controlPoints[i + 1].Y * wi1 - controlPoints[i].Y * wi) / denom;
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
            if (isRational && Math.Abs(w) > 1e-12)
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
            int p = degree;
            int n = controlPoints.Count - 1;
            double uMin = knots[p];
            double uMax = knots[p + n]; // knots[n + 1];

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

        private void GetSplinePointD(double u, out double x, out double y)
        {
            EvalHomogeneous(u, out double xw, out double yw, out double w);
            if (isRational && Math.Abs(w) > 1e-12) { x = xw / w; y = yw / w; }
            else { x = xw; y = yw; }
        }


        public void GetSplineSecondDerivativeD(double u, out double ddx, out double ddy)
        {
            double h = 1e-4 * (knots[controlPoints.Count - 1] - knots[degree]);
            if (h < 1e-10) h = 1e-10;

            GetSplineDerivativeD(u + h, out double dxp, out double dyp);
            GetSplineDerivativeD(u - h, out double dxm, out double dym);
            ddx = (dxp - dxm) / (2 * h);
            ddy = (dyp - dym) / (2 * h);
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



        public (double[] Params, double[] S) BuildArcLengthTable(int samples = 64)
        {
            double uMin = knots[degree];
            double uMax = knots[degree + controlPoints.Count - 1]; // knots[controlPoints.Count - 1 + 1];   // knots[n+1]
            if (isPeriodic)
            {
                // For a periodic spline, the domain is one period; the table covers it.
                uMax = knots[controlPoints.Count];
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


    public class splinelist_store
    {

        public Dictionary<int, spline_store> splineMap { get; } = new Dictionary<int, spline_store>();
        private int splineCount = 0;

        private const int SPLINE_VERTEX_COUNT = 100; // Number of vertices to approximate a spline

        // Rendering resources
        private VertexArray _splineVAO;
        private VertexBuffer _splineVBO;
        private IndexBuffer _splineIBO;

        private IndexBuffer _selectedsplineIBO; // Index buffer for selected splines
        private Shader _splineShader;



        private Vector4 splineVertexColor = new Vector4(1.0f, 1.0f, 1.0f, 1.0f);

        private Vector4 selectedsplineVertexColor = new Vector4(1.0f, 0.0f, 0.0f, 1.0f);


        public HashSet<int> selected_spline_ids { get; } = new HashSet<int>();


        public splinelist_store()
        {
            splineMap = new Dictionary<int, spline_store>();
            splineCount = 0;

            InitializeShader();
            InitializeBuffers();

        }


        public void add_spline(int splineID, int degree, List<Vector2> controlPoints, List<double> weights,
            List<double> knots, bool isClosed, bool isPeriodic, bool isRational, List<Vector2> fitPoints)
        {
            var spline = new spline_store
            {
                spline_id = splineID,
                degree = degree,
                controlPoints = controlPoints,
                weights = weights,
                knots = knots,
                isClosed = isClosed,
                isPeriodic = isPeriodic,
                isRational = isRational,
                fitPoints = fitPoints
            };

            // Set the end points of the spline based on the control points
            int p = spline.degree;
            int n = spline.controlPoints.Count - 1;
            double uMin = spline.knots[p];
            double uMax = spline.knots[n + 1];

            Vector2 splinestartPt = spline.GetSplinePoint(uMin);
            Vector2 splineendPt = spline.GetSplinePoint(uMax);

            spline.splinestartPt = splinestartPt;
            spline.splineendPt = splineendPt;


            splineMap.Add(splineID, spline);
            splineCount++;
        }



        public void remove_spline(int splineID)
        {
            if (splineMap.ContainsKey(splineID))
            {
                splineMap.Remove(splineID);
                splineCount--;
            }
        }



        private void InitializeShader()
        {
            // Create Shader
            _splineShader = new Shader(ShaderLibrary.get_vertex_shader(ShaderLibrary.ShaderType.Draw3DLineShader),
                ShaderLibrary.get_fragment_shader(ShaderLibrary.ShaderType.Draw3DLineShader));
        }



        private void InitializeBuffers()
        {
            // Label buffer
            _splineVAO = new VertexArray();
            _splineVBO = new VertexBuffer(10);
            _splineIBO = new IndexBuffer(10);
            _selectedsplineIBO = new IndexBuffer(10); // Initialize the selected spline index buffer

            var splineLayout = new VertexBufferLayout();
            splineLayout.AddFloat(2);  // Spline vertex position (x, y)
            splineLayout.AddFloat(2);  // Spline line segment texture coordinates (u, v)

            _splineVAO.Add_vertexBuffer(_splineVBO, splineLayout);
        }


        public void UpdateBuffers()
        {
            // Set the buffer for index
            List<int> splinelinesegment_indices = new List<int>();

            // Define the vertex buffer size for a character
            List<float> splinelinesegment_vertices = new List<float>();

            get_spline_buffers(ref splinelinesegment_vertices, ref splinelinesegment_indices);

            // Update the index buffer
            _splineIBO.ClearIndexBuffer();
            _splineIBO.AppendIndexBuffer(splinelinesegment_indices.ToArray());

            // Update the vertex buffer
            _splineVBO.ClearVertexBuffer();
            _splineVBO.AppendVertexBuffer(splinelinesegment_vertices.ToArray());

        }


        public void clear_splines()
        {
            // clear the splineMap and reset the count
            splineMap.Clear();
            splineCount = 0;

            // clear the buffers
            _splineVBO.ClearVertexBuffer();
            _splineIBO.ClearIndexBuffer();

        }

        public void update_openTK_uniforms(drawing_events graphic_events_control)
        {
            Matrix4 uMVP = graphic_events_control.projectionMatrix *
                            graphic_events_control.viewMatrix *
                            graphic_events_control.modelMatrix;

            float zoomscale = (float)graphic_events_control.zoom_val;


            // Update the openGl uniform matrices
            _splineShader.SetMatrix4("uMVP", uMVP);

            Vector3 splineColor = gvariables_static.ColorUtils.get_SplineColor();
            this.splineVertexColor = new Vector4(splineColor.X, splineColor.Y, splineColor.Z, gvariables_static.geom_transparency);


            Vector3 selectedsplineColor = gvariables_static.ColorUtils.get_SelectionPtColor();
            this.selectedsplineVertexColor = new Vector4(selectedsplineColor.X, selectedsplineColor.Y, selectedsplineColor.Z,
                gvariables_static.geom_transparency);

            _splineShader.SetVector4("vertexColor", splineVertexColor);
            _splineShader.SetVector4("uSelectionColor", selectedsplineVertexColor);
        }


        public void paint_splines()
        {
            // Bind the shader
            _splineShader.Bind();
            _splineVAO.Bind();
            _splineIBO.Bind();

            // _splineShader.SetVector4("lineVertexColor", splineVertexColor);
            _splineShader.SetFloat("isSelected", 0.0f);

            // Draw the lines
            GL.DrawElements(PrimitiveType.Triangles, _splineIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _splineShader.UnBind();
            _splineVAO.UnBind();
            _splineIBO.UnBind();

            // Paint the selected splines last so that they are on top of the other splines
            paint_selected_splines();

        }



        private void paint_selected_splines()
        {
            if (selected_spline_ids.Count == 0)
                return;

            // Paint the selected splines first
            _splineShader.Bind();
            _splineVAO.Bind();
            _selectedsplineIBO.Bind();

            // _splineShader.SetVector4("lineVertexColor", selectedsplineVertexColor);
            _splineShader.SetFloat("isSelected", 1.0f);

            // Draw the selected splines
            GL.DrawElements(PrimitiveType.Triangles, _selectedsplineIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _splineShader.UnBind();
            _splineVAO.UnBind();
            _selectedsplineIBO.UnBind();

        }


        private void get_spline_buffers(ref List<float> spline_vertices, ref List<int> spline_indices)
        {
            int t_id = 0;
            float line_thickness = gvariables_static.geom_size * gvariables_static.LineThickness * 0.5f;

            foreach (spline_store spline in splineMap.Values)
            {

                if (spline == null || spline.controlPoints == null || spline.controlPoints.Count == 0)
                    return;
                if (spline.knots == null || spline.knots.Count != spline.controlPoints.Count + spline.degree + 1)
                {
                    // Malformed spline — skip rather than emit garbage.
                    return;
                }

                int p = spline.degree;
                int n = spline.controlPoints.Count - 1;
                double uMin = spline.knots[p];
                double uMax = spline.knots[n + 1];
                double span = uMax - uMin;

                if (span <= 0.0)
                {
                    // Degenerate: emit a single point repeated (or just the point once).
                    var pt = spline.controlPoints[0];
                    // spline_vertices.Add(pt);
                    return;
                }

                // For a closed *non-periodic* spline (isClosed && !isPeriodic) the curve
                // still stops at uMax; the caller is responsible for closing the loop by
                // connecting the last vertex to the first. For periodic splines the seam
                // is already continuous, so we sample [uMin, uMax) to avoid duplicating.
                bool sampleHalfOpen = spline.isPeriodic;
                int count = SPLINE_VERTEX_COUNT;

                int endExclusive = sampleHalfOpen ? count : count; // same count either way

                double t = 0.0, u = 0.0;
                t = - 0.001; // Start slightly before 0 to ensure we get the first point correctly
                u = uMin + t * span;

                Vector2 prevstartPt = spline.GetSplinePoint(u); // Assume the first point is at uMin, but we will sample it in the loop below

                u = uMin + 0 * span;
                Vector2 startPt = spline.GetSplinePoint(u);


                for (int i = 1; i < endExclusive; i++)
                {
                    t = (double)i / (count - 1);     // 0..1 inclusive
                    if (sampleHalfOpen && i == count - 1) t = 1.0 - 1e-9; // avoid exact seam dup

                    u = uMin + t * span;

                    Vector2 endPt = spline.GetSplinePoint(u);

                    t = (double)(i + 1) / (count - 1);     // 0..1 inclusive

                    if ((sampleHalfOpen && (i + 1) >= count - 1) || (i + 1) >= endExclusive - 1)
                    {
                        t = 1.0 + 0.001; 
                    }
                    
                    u = uMin + t * span;

                    Vector2 nextendPt = spline.GetSplinePoint(u);

                    //__________________________________________________________________________________
                    // 1. Compute the direction vector of the line segment
                    Vector2 directionprev = startPt - prevstartPt;
                    Vector2 direction = endPt - startPt;
                    Vector2 directionnext = nextendPt - endPt;

                    Vector2 resultantDir_startPt = directionprev + direction;
                    Vector2 resultantDir_endPt = direction + directionnext;

                    Vector2 normalizedDir_startPt = resultantDir_startPt.Normalized();
                    Vector2 normalizedDir_endPt = resultantDir_endPt.Normalized();

                    // 2. Compute the perpendicular vector (normal) to the direction
                    Vector2 perpendicular_startPt = new Vector2(-normalizedDir_startPt.Y, normalizedDir_startPt.X);
                    Vector2 perpendicular_endPt = new Vector2(-normalizedDir_endPt.Y, normalizedDir_endPt.X);

                    // 3. Offset the start and end points by half the line width in the direction of the perpendicular vector
                    Vector2 startoffset = perpendicular_startPt * line_thickness;
                    Vector2 endoffset = perpendicular_endPt * line_thickness;

                    // 4. Generate te 4 corner points of the quad representing the line segment
                    Vector2 tl = startPt + startoffset; // Top-left
                    Vector2 bl = startPt - startoffset; // Bottom-left
                    Vector2 tr = endPt + endoffset;   // Top-right
                    Vector2 br = endPt - endoffset;   // Bottom-right

                    // 5. Add the vertices to the list
                    float[] quadVertices = new float[]
                    {
                            tl.X, tl.Y, 0.0f, 1.0f, // Top-left
                            bl.X, bl.Y, 0.0f, -1.0f, // Bottom-left
                            tr.X, tr.Y, 1.0f, 1.0f, // Top-right
                            br.X, br.Y, 1.0f, -1.0f // Bottom-right 
                    };


                    spline_vertices.AddRange(quadVertices);

                    // 6. Add the indices for the quad (two triangles)
                    int[] quadIndices = new int[]
                    {
                            (t_id * 4) + 0, (t_id * 4) + 1, (t_id * 4) + 2, // First triangle
                            (t_id * 4) + 2, (t_id * 4) + 1, (t_id * 4) + 3  // Second triangle
                    };

                    spline_indices.AddRange(quadIndices);

                    t_id++;

                    // Update the previous start point for the next segment
                    prevstartPt = startPt;
                    startPt = endPt;
                }
            }

        }



        private void get_spline_vertices(spline_store spline, ref List<Vector2> spline_vertices)
        {

            if (spline == null || spline.controlPoints == null || spline.controlPoints.Count == 0)
                return;
            if (spline.knots == null || spline.knots.Count != spline.controlPoints.Count + spline.degree + 1)
            {
                // Malformed spline — skip rather than emit garbage.
                return;
            }

            int p = spline.degree;
            int n = spline.controlPoints.Count - 1;
            double uMin = spline.knots[p];
            double uMax = spline.knots[n + 1];
            double span = uMax - uMin;

            if (span <= 0.0)
            {
                // Degenerate: emit a single point repeated (or just the point once).
                var pt = spline.controlPoints[0];
                spline_vertices.Add(pt);
                return;
            }

            // For a closed *non-periodic* spline (isClosed && !isPeriodic) the curve
            // still stops at uMax; the caller is responsible for closing the loop by
            // connecting the last vertex to the first. For periodic splines the seam
            // is already continuous, so we sample [uMin, uMax) to avoid duplicating.
            bool sampleHalfOpen = spline.isPeriodic;
            int count = SPLINE_VERTEX_COUNT;

            int endExclusive = sampleHalfOpen ? count : count; // same count either way
            for (int i = 0; i < endExclusive; i++)
            {
                double t = (double)i / (count - 1);     // 0..1 inclusive
                if (sampleHalfOpen && i == count - 1) t = 1.0 - 1e-9; // avoid exact seam dup
                double u = uMin + t * span;

                Vector2 pt = spline.GetSplinePoint(u);
                spline_vertices.Add(pt);
            }

        }


        public void getModelScalingPoints(ref List<Vector2> scalingPoints)
        {

            foreach (var spline in splineMap.Values)
            {
                get_spline_vertices(spline, ref scalingPoints);
            }

        }


        // Object selection 
        #region "Object Selection"


        public void add_selected_splines(Vector2 corner_pt1, Vector2 corner_pt2, bool IsRemove)
        {
            bool is_selection_changed = false;
            List<int> t_selected_spline_ids = new List<int>();

            foreach (var spline in splineMap.Values)
            {
                List<Vector2> spline_vertices = new List<Vector2>();
                get_spline_vertices(spline, ref spline_vertices);


                // Convert float vertices to Vector2 points
                Vector2 StartPt = spline_vertices[0];

                bool isSplineSelected = false;
                for (int i = 1; i < spline_vertices.Count; i++)
                {
                    Vector2 EndPt = spline_vertices[i];

                    if (gvariables_static.is_RectangleSelection)
                    {
                        // Check if the spline is within the selection rectangle
                        isSplineSelected = gvariables_static.isEdgeIntersectRectangle(corner_pt1, corner_pt2, StartPt, EndPt);
                    }
                    else
                    {
                        // Check if the spline is within the selection circle
                        isSplineSelected = gvariables_static.isEdgeIntersectCircle(corner_pt1, corner_pt2, StartPt, EndPt);
                    }

                    // Check if the spline is within the selection rectangle
                    if (isSplineSelected)
                    {
                        t_selected_spline_ids.Add(spline.spline_id);
                        break; // No need to check further segments if one is already selected
                    }

                    StartPt = EndPt;
                }

            }


            if (IsRemove == false)
            {
                // Add to the selected spline list
                int initialCount = selected_spline_ids.Count;
                this.selected_spline_ids.UnionWith(t_selected_spline_ids);
                is_selection_changed = this.selected_spline_ids.Count != initialCount;
            }
            else
            {
                // Remove from the selected spline list
                int initialCount = selected_spline_ids.Count;
                this.selected_spline_ids.ExceptWith(t_selected_spline_ids);
                is_selection_changed = this.selected_spline_ids.Count != initialCount;
            }


            if (is_selection_changed)
            {
                // Update the selected spline index buffer
                List<int> selected_spline_indices = new List<int>();

                int t_id = 0;
                foreach (var spline in splineMap)
                {
                    bool isSelected = selected_spline_ids.Contains(spline.Key);
                    get_selectedspline_index_buffer(spline.Value, isSelected, ref selected_spline_indices, ref t_id);
                }

                // Update the selected spline index buffer
                _selectedsplineIBO.ClearIndexBuffer();
                _selectedsplineIBO.AppendIndexBuffer(selected_spline_indices.ToArray());
            }

        }

        private void get_selectedspline_index_buffer(spline_store spline, bool isSelected, ref List<int> spline_indices, ref int t_id)
        {
            int count = SPLINE_VERTEX_COUNT;

            bool sampleHalfOpen = spline.isPeriodic;
            int endExclusive = sampleHalfOpen ? count : count; // same count either way

            if (isSelected == true)
            {
                for (int i = 1; i < endExclusive; i++)
                {
                    int[] quadIndices = new int[]
                    {
                            (t_id * 4) + 0, (t_id * 4) + 1, (t_id * 4) + 2, // First triangle
                            (t_id * 4) + 2, (t_id * 4) + 1, (t_id * 4) + 3  // Second triangle
                    };

                    spline_indices.AddRange(quadIndices);

                    t_id++;
                }
            }
            else
            {
                // If not selected, just increment the t_id to skip this spline's indices
                t_id += endExclusive - 1;
            }
        }



        public void clear_selected_splines()
        {
            selected_spline_ids.Clear();

            // Clear the selected spline index buffer
            _selectedsplineIBO.ClearIndexBuffer();
        }


        #endregion


    }
}
