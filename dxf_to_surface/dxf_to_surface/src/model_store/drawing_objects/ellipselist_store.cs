using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using dxf_to_surface.src.events_handler;
using dxf_to_surface.src.global_variables;
using dxf_to_surface.src.model_store.geom_objects;
using dxf_to_surface.src.opentk_control.opentk_buffer;
using dxf_to_surface.src.opentk_control.shader_compiler;
// OpenTK library
using OpenTK;
using OpenTK.Graphics;
using OpenTK.Graphics.OpenGL4;

namespace dxf_to_surface.src.model_store.drawing_objects
{
    public class ellipse_store
    {
        public int ellipse_id;
        public Vector2 ellipseCenterPt;
        public double ellipseMajorAxis;
        public double ellipseMinorAxis;
        public double ellipseRotationAngle;

        public int type; // 0 for full ellipse, 1 for elliptical arc


        // Note that the start and end parameters are in radians. For a full ellipse, startParameter = 0 and endParameter = 2π.
        public double startParameter;
        public double endParameter;

        // When type is 1 (arc), we can use the following properties to store the start and end points of the arc
        public Vector2 arcStartPt;
        public Vector2 arcEndPt;


        // Arc-length table (populated by BuildArcLengthTable, used by the half-edge).
        public double[] ArcLengthTableParam;
        public double[] ArcLengthTableS;


        public Vector2 GetEllipsePoint(double u)
        {
            // Calculate the point on the ellipse using the parametric equations
            double cosT = Math.Cos(ellipseRotationAngle);
            double sinT = Math.Sin(ellipseRotationAngle);
            double x = ellipseCenterPt.X + ellipseMajorAxis * Math.Cos(u) * cosT
                                         - ellipseMinorAxis * Math.Sin(u) * sinT;
            double y = ellipseCenterPt.Y + ellipseMajorAxis * Math.Cos(u) * sinT
                                         + ellipseMinorAxis * Math.Sin(u) * cosT;
            return new Vector2((float)x, (float)y);
        }

        public Vector2 GetEllipseDerivative(double u)
        {
            // Calculate the derivative of the ellipse at parameter u
            double cosT = Math.Cos(ellipseRotationAngle);
            double sinT = Math.Sin(ellipseRotationAngle);
            double dx = -ellipseMajorAxis * Math.Sin(u) * cosT - ellipseMinorAxis * Math.Cos(u) * sinT;
            double dy = -ellipseMajorAxis * Math.Sin(u) * sinT + ellipseMinorAxis * Math.Cos(u) * cosT;

            return new Vector2((float)dx, (float)dy);
        }

        public Vector2 GetEllipseSecondDerivative(double u)
        {
            // Calculate the second derivative of the ellipse at parameter u
            double cosT = Math.Cos(ellipseRotationAngle);
            double sinT = Math.Sin(ellipseRotationAngle);
            double ddx = -ellipseMajorAxis * Math.Cos(u) * cosT + ellipseMinorAxis * Math.Sin(u) * sinT;
            double ddy = -ellipseMajorAxis * Math.Cos(u) * sinT - ellipseMinorAxis * Math.Sin(u) * cosT;

            return new Vector2((float)ddx, (float)ddy);
        }


        // --- Arc length ---

        public (double[] Params, double[] S) BuildArcLengthTable(int samples = 32)
        {
            double startU = ((startParameter % (2 * Math.PI)) + 2 * Math.PI) % (2 * Math.PI);
            double sweep = CCWSweep(startU, endParameter);
            if (sweep <= 1e-12) { ArcLengthTableParam = new[] { startU }; ArcLengthTableS = new[] { 0.0 }; return (ArcLengthTableParam, ArcLengthTableS); }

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
                double sp = Math.Sqrt(ellipseMajorAxis * ellipseMajorAxis * Math.Sin(u) * Math.Sin(u)
                                    + ellipseMinorAxis * ellipseMinorAxis * Math.Cos(u) * Math.Cos(u));
                sum += w[k] * sp;
            }
            return half * sum;
        }

        private static double CCWSweep(double from, double to)
        {
            double twoPi = 2.0 * Math.PI;
            double d = ((to % twoPi) + twoPi) % twoPi - ((from % twoPi) + twoPi) % twoPi;
            return d < 0 ? d + twoPi : d;
        }

    }



    public class ellipselist_store
    {

        public Dictionary<int, ellipse_store> ellipseMap { get; } = new Dictionary<int, ellipse_store>();

        private int ellipseCount = 0;

        private const int ELLIPSE_VERTEX_COUNT = 100; // Number of vertices to approximate a circle or arc

        // Rendering resources
        private VertexArray _ellipseVAO;
        private VertexBuffer _ellipseVBO;
        private IndexBuffer _ellipseIBO;

        private IndexBuffer _selectedellipseIBO; // Index buffer for selected ellipses

        private Shader _ellipseShader;



        private Vector4 ellipseVertexColor = new Vector4(1.0f, 1.0f, 1.0f, 1.0f);

        private Vector4 selectedellipseVertexColor = new Vector4(1.0f, 0.0f, 0.0f, 1.0f);


        public HashSet<int> selected_ellipse_ids { get; } = new HashSet<int>();


        public ellipselist_store()
        {
            ellipseMap = new Dictionary<int, ellipse_store>();
            ellipseCount = 0;

            InitializeShader();
            InitializeBuffers();

        }


        public void add_ellipse(int t_ellipse_id, Vector2 t_ellipseCenterPt, double t_ellipseMajorAxis, double t_ellipseMinorAxis,
            double t_ellipseRotationAngle, int t_type, double t_startParameter = 0.0, double t_endParameter = 0.0)
        {
            Vector2 startPt = new Vector2(0);
            Vector2 endPt = new Vector2(0);

            if (t_type == 0)
            {
                // Create the rotation matrix for the ellipse
                double cosTheta = Math.Cos(t_ellipseRotationAngle);
                double sinTheta = Math.Sin(t_ellipseRotationAngle);

                // Calculate the start and end points of the ellipse
                startPt = new Vector2(
                    (float)(t_ellipseCenterPt.X + t_ellipseMajorAxis * cosTheta),
                    (float)(t_ellipseCenterPt.Y + t_ellipseMajorAxis * sinTheta)
                );

                endPt = startPt; // For a full ellipse, the start and end points are the same


            }
            else if (t_type == 1)
            {
                // Create the rotation matrix for the ellipse
                double cosTheta = Math.Cos(t_ellipseRotationAngle);
                double sinTheta = Math.Sin(t_ellipseRotationAngle);


                // Calculate the start and end points of the arc based on the parameters
                double startAngleRad = t_startParameter;
                double endAngleRad = t_endParameter;

                // Calculate the start and end points of the arc
                startPt = new Vector2(
                    (float)(t_ellipseCenterPt.X + t_ellipseMajorAxis * Math.Cos(startAngleRad) * cosTheta - t_ellipseMinorAxis * Math.Sin(startAngleRad) * sinTheta),
                    (float)(t_ellipseCenterPt.Y + t_ellipseMajorAxis * Math.Cos(startAngleRad) * sinTheta + t_ellipseMinorAxis * Math.Sin(startAngleRad) * cosTheta)
                );
                endPt = new Vector2(
                    (float)(t_ellipseCenterPt.X + t_ellipseMajorAxis * Math.Cos(endAngleRad) * cosTheta - t_ellipseMinorAxis * Math.Sin(endAngleRad) * sinTheta),
                    (float)(t_ellipseCenterPt.Y + t_ellipseMajorAxis * Math.Cos(endAngleRad) * sinTheta + t_ellipseMinorAxis * Math.Sin(endAngleRad) * cosTheta)
                );
            }


            // Add the ellipse to the ellipseMap
            ellipse_store temp_ellipse = new ellipse_store
            {
                ellipse_id = t_ellipse_id,
                ellipseCenterPt = t_ellipseCenterPt,
                ellipseMajorAxis = t_ellipseMajorAxis,
                ellipseMinorAxis = t_ellipseMinorAxis,
                ellipseRotationAngle = t_ellipseRotationAngle,
                type = t_type,
                startParameter = t_startParameter,
                endParameter = t_endParameter,
                arcStartPt = startPt,
                arcEndPt = endPt
            };


            ellipseMap.Add(t_ellipse_id, temp_ellipse);
            ellipseCount++;

        }



        public void remove_ellipse(int t_ellipse_id)
        {
            // Remove the ellipse from the ellipseMap
            if (ellipseMap.ContainsKey(t_ellipse_id))
            {
                ellipseMap.Remove(t_ellipse_id);
                ellipseCount--;
            }
        }


        private void InitializeShader()
        {
            // Create Shader
            _ellipseShader = new Shader(ShaderLibrary.get_vertex_shader(ShaderLibrary.ShaderType.Draw3DLineShader),
                ShaderLibrary.get_fragment_shader(ShaderLibrary.ShaderType.Draw3DLineShader));
        }

        private void InitializeBuffers()
        {
            // Label buffer
            _ellipseVAO = new VertexArray();
            _ellipseVBO = new VertexBuffer(10);
            _ellipseIBO = new IndexBuffer(10);
            _selectedellipseIBO = new IndexBuffer(10); // Initialize the selected ellipse index buffer

            var ellipseLayout = new VertexBufferLayout();
            ellipseLayout.AddFloat(2);  // Ellipse vertex position (x, y)
            ellipseLayout.AddFloat(2);  // Ellipse line segment texture coordinates (u, v)


            _ellipseVAO.Add_vertexBuffer(_ellipseVBO, ellipseLayout);
        }


        public void UpdateBuffers()
        {
            // Set the buffer for index (2 indices per line)
            List<int> ellipselinesegment_indices = new List<int>();

            // Define the vertex buffer size for a character
            List<float> ellipselinesegment_vertices = new List<float>();


            get_ellipse_buffers(ref ellipselinesegment_vertices, ref ellipselinesegment_indices);


            //// Set the line index buffers
            //int t_id = 0;
            //foreach (var ellipse in ellipseMap)
            //{
            //    get_ellipse_index_buffer(ellipse.Value, ref ellipselinesegment_indices, ref t_id);
            //}

            // Update the index buffer
            _ellipseIBO.ClearIndexBuffer();
            _ellipseIBO.AppendIndexBuffer(ellipselinesegment_indices.ToArray());



            //// Set the line vertex buffers
            //foreach (var ellipse in ellipseMap)
            //{
            //    // Add vertex buffers
            //    get_ellipse_vertex_buffer(ellipse.Value, ref ellipselinesegment_vertices);
            //}


            // Update the vertex buffer
            _ellipseVBO.ClearVertexBuffer();
            _ellipseVBO.AppendVertexBuffer(ellipselinesegment_vertices.ToArray());

        }


        public void clear_ellipses()
        {
            // clear the ellipseMap and reset the count
            ellipseMap.Clear();
            ellipseCount = 0;

            // clear the buffers
            _ellipseVBO.ClearVertexBuffer();
            _ellipseIBO.ClearIndexBuffer();

        }

        public void update_openTK_uniforms(drawing_events graphic_events_control)
        {
            Matrix4 uMVP = graphic_events_control.projectionMatrix *
                            graphic_events_control.viewMatrix *
                            graphic_events_control.modelMatrix;

            float zoomscale = (float)graphic_events_control.zoom_val;


            // Update the openGl uniform matrices
            _ellipseShader.SetMatrix4("uMVP", uMVP);

            Vector3 ellipseColor = gvariables_static.ColorUtils.get_EllipseColor();
            this.ellipseVertexColor = new Vector4(ellipseColor.X, ellipseColor.Y, ellipseColor.Z, gvariables_static.geom_transparency);

            Vector3 selectedellipseColor = gvariables_static.ColorUtils.get_SelectionPtColor();
            this.selectedellipseVertexColor = new Vector4(selectedellipseColor.X, selectedellipseColor.Y, selectedellipseColor.Z,
                gvariables_static.geom_transparency);

            _ellipseShader.SetVector4("vertexColor", ellipseVertexColor);
            _ellipseShader.SetVector4("uSelectionColor", selectedellipseVertexColor);

        }


        public void paint_ellipses()
        {
            // Bind the shader
            _ellipseShader.Bind();
            _ellipseVAO.Bind();
            _ellipseIBO.Bind();

            // _ellipseShader.SetVector4("lineVertexColor", ellipseVertexColor);
            _ellipseShader.SetFloat("isSelected", 0.0f);

            // Draw the lines
            GL.DrawElements(PrimitiveType.Triangles, _ellipseIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _ellipseShader.UnBind();
            _ellipseVAO.UnBind();
            _ellipseIBO.UnBind();

            // Paint the selected ellipses last so that they are on top of the other ellipses
            paint_selected_ellipses();

        }



        private void paint_selected_ellipses()
        {
            if (selected_ellipse_ids.Count == 0)
                return;

            // Paint the selected ellipses first
            _ellipseShader.Bind();
            _ellipseVAO.Bind();
            _selectedellipseIBO.Bind();

            //_ellipseShader.SetVector4("lineVertexColor", selectedellipseVertexColor);
            _ellipseShader.SetFloat("isSelected", 1.0f);

            // Draw the selected ellipses
            GL.DrawElements(PrimitiveType.Triangles, _selectedellipseIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _ellipseShader.UnBind();
            _ellipseVAO.UnBind();
            _selectedellipseIBO.UnBind();
        }


        private void get_ellipse_buffers(ref List<float> ellipse_vertices, ref List<int> ellipse_indices)
        {
            int t_id = 0;
            double x_loc = 0.0, y_loc = 0.0;

            foreach (ellipse_store ellipse in ellipseMap.Values)
            {

                if (ellipse.type == 0) // Full ellipse
                {
                    // Create the rotation matrix for the ellipse
                    double cosTheta = Math.Cos(ellipse.ellipseRotationAngle);
                    double sinTheta = Math.Sin(ellipse.ellipseRotationAngle);

                    double angle_step_rad = (2.0 * Math.PI) / (double)ELLIPSE_VERTEX_COUNT;
                    double angle_rad = (ELLIPSE_VERTEX_COUNT - 1) * angle_step_rad;

                    x_loc = (float)(ellipse.ellipseCenterPt.X +
                            ellipse.ellipseMajorAxis * Math.Cos(angle_rad) * cosTheta - ellipse.ellipseMinorAxis * Math.Sin(angle_rad) * sinTheta);
                    y_loc = (float)(ellipse.ellipseCenterPt.Y +
                            ellipse.ellipseMajorAxis * Math.Cos(angle_rad) * sinTheta + ellipse.ellipseMinorAxis * Math.Sin(angle_rad) * cosTheta);

                    // Calculate the previous start point for the first segment
                    Vector2 prevstartPt = new Vector2((float)x_loc, (float)y_loc);

                    x_loc = (float)(ellipse.ellipseCenterPt.X + ellipse.ellipseMajorAxis * cosTheta);
                    y_loc = (float)(ellipse.ellipseCenterPt.Y + ellipse.ellipseMajorAxis * sinTheta);


                    Vector2 startPt = new Vector2((float)x_loc, (float)y_loc);

                    for (int i = 1; i < ELLIPSE_VERTEX_COUNT + 1; i++)
                    {

                        int i_step = i % ELLIPSE_VERTEX_COUNT; // Wrap around to 0 after reaching ELLIPSE_VERTEX_COUNT
                        angle_rad = (2.0 * Math.PI * i_step) / (double)ELLIPSE_VERTEX_COUNT;

                        x_loc = (float)(ellipse.ellipseCenterPt.X +
                                ellipse.ellipseMajorAxis * Math.Cos(angle_rad) * cosTheta - ellipse.ellipseMinorAxis * Math.Sin(angle_rad) * sinTheta);
                        y_loc = (float)(ellipse.ellipseCenterPt.Y +
                                ellipse.ellipseMajorAxis * Math.Cos(angle_rad) * sinTheta + ellipse.ellipseMinorAxis * Math.Sin(angle_rad) * cosTheta);

                        Vector2 endPt = new Vector2((float)x_loc, (float)y_loc);

                        int i_step_next = (i + 1) % ELLIPSE_VERTEX_COUNT; // Wrap around to 0 after reaching ELLIPSE_VERTEX_COUNT
                        angle_rad = (2.0 * Math.PI * i_step_next) / (double)ELLIPSE_VERTEX_COUNT;

                        x_loc = (float)(ellipse.ellipseCenterPt.X +
                                ellipse.ellipseMajorAxis * Math.Cos(angle_rad) * cosTheta - ellipse.ellipseMinorAxis * Math.Sin(angle_rad) * sinTheta);
                        y_loc = (float)(ellipse.ellipseCenterPt.Y +
                                ellipse.ellipseMajorAxis * Math.Cos(angle_rad) * sinTheta + ellipse.ellipseMinorAxis * Math.Sin(angle_rad) * cosTheta);

                        Vector2 nextendPt = new Vector2((float)x_loc, (float)y_loc);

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
                        Vector2 startoffset = perpendicular_startPt * (gvariables_static.LineThickness * 0.5f);
                        Vector2 endoffset = perpendicular_endPt * (gvariables_static.LineThickness * 0.5f);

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


                        ellipse_vertices.AddRange(quadVertices);

                        // 6. Add the indices for the quad (two triangles)
                        int[] quadIndices = new int[]
                        {
                            (t_id * 4) + 0, (t_id * 4) + 1, (t_id * 4) + 2, // First triangle
                            (t_id * 4) + 2, (t_id * 4) + 1, (t_id * 4) + 3  // Second triangle
                        };

                        ellipse_indices.AddRange(quadIndices);

                        t_id++;

                        // Update the previous start point for the next segment
                        prevstartPt = startPt;
                        startPt = endPt;
                    }

                }
                else if (ellipse.type == 1) // Elliptical arc
                {

                    // Create the rotation matrix for the ellipse
                    double cosTheta = Math.Cos(ellipse.ellipseRotationAngle);
                    double sinTheta = Math.Sin(ellipse.ellipseRotationAngle);


                    double startAngleRad = ellipse.startParameter;
                    double endAngleRad = ellipse.endParameter;

                    // DXF arcs sweep counter-clockwise from start to end
                    double sweep = endAngleRad - startAngleRad;

                    // Wrap into (0, 2π]
                    sweep = sweep % (2.0 * Math.PI);
                    if (sweep <= 0.0)
                    {
                        sweep += 2.0 * Math.PI;
                    }


                    // Vertex count proportional to sweep, with a minimum of 2 so the loop is valid
                    int arcVertexCount = Math.Max(2, (int)Math.Ceiling(ELLIPSE_VERTEX_COUNT * (sweep / (2.0 * Math.PI))));

                    //________________________________________________________________________________________________________________


                    double angle_step_rad = (double)(sweep) / (double)(arcVertexCount - 1);
                    double angle_at_i = startAngleRad - angle_step_rad;


                    x_loc = (float)(ellipse.ellipseCenterPt.X +
                               ellipse.ellipseMajorAxis * Math.Cos(angle_at_i) * cosTheta - ellipse.ellipseMinorAxis * Math.Sin(angle_at_i) * sinTheta);
                    y_loc = (float)(ellipse.ellipseCenterPt.Y +
                            ellipse.ellipseMajorAxis * Math.Cos(angle_at_i) * sinTheta + ellipse.ellipseMinorAxis * Math.Sin(angle_at_i) * cosTheta);


                    // Calculate the previous start point for the first segment
                    Vector2 prevstartPt = new Vector2((float)x_loc, (float)y_loc);

                    angle_at_i = startAngleRad;


                    x_loc = (float)(ellipse.ellipseCenterPt.X +
                               ellipse.ellipseMajorAxis * Math.Cos(angle_at_i) * cosTheta - ellipse.ellipseMinorAxis * Math.Sin(angle_at_i) * sinTheta);
                    y_loc = (float)(ellipse.ellipseCenterPt.Y +
                            ellipse.ellipseMajorAxis * Math.Cos(angle_at_i) * sinTheta + ellipse.ellipseMinorAxis * Math.Sin(angle_at_i) * cosTheta);


                    Vector2 startPt = new Vector2((float)x_loc, (float)y_loc);

                    for (int i = 0; i < arcVertexCount - 1; i++)
                    {

                        double t = (double)(i + 1) / (double)(arcVertexCount - 1);
                        angle_at_i = startAngleRad + t * sweep;


                        x_loc = (float)(ellipse.ellipseCenterPt.X +
                                   ellipse.ellipseMajorAxis * Math.Cos(angle_at_i) * cosTheta - ellipse.ellipseMinorAxis * Math.Sin(angle_at_i) * sinTheta);
                        y_loc = (float)(ellipse.ellipseCenterPt.Y +
                                ellipse.ellipseMajorAxis * Math.Cos(angle_at_i) * sinTheta + ellipse.ellipseMinorAxis * Math.Sin(angle_at_i) * cosTheta);


                        Vector2 endPt = new Vector2((float)x_loc, (float)y_loc);


                        t = (double)(i + 2) / (double)(arcVertexCount - 1);
                        angle_at_i = startAngleRad + t * sweep;


                        x_loc = (float)(ellipse.ellipseCenterPt.X +
                                   ellipse.ellipseMajorAxis * Math.Cos(angle_at_i) * cosTheta - ellipse.ellipseMinorAxis * Math.Sin(angle_at_i) * sinTheta);
                        y_loc = (float)(ellipse.ellipseCenterPt.Y +
                                ellipse.ellipseMajorAxis * Math.Cos(angle_at_i) * sinTheta + ellipse.ellipseMinorAxis * Math.Sin(angle_at_i) * cosTheta);


                        Vector2 nextendPt = new Vector2((float)x_loc, (float)y_loc);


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
                        Vector2 startoffset = perpendicular_startPt * (gvariables_static.LineThickness * 0.5f);
                        Vector2 endoffset = perpendicular_endPt * (gvariables_static.LineThickness * 0.5f);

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


                        ellipse_vertices.AddRange(quadVertices);

                        // 6. Add the indices for the quad (two triangles)
                        int[] quadIndices = new int[]
                        {
                            (t_id * 4) + 0, (t_id * 4) + 1, (t_id * 4) + 2, // First triangle
                            (t_id * 4) + 2, (t_id * 4) + 1, (t_id * 4) + 3  // Second triangle
                        };

                        ellipse_indices.AddRange(quadIndices);

                        t_id++;

                        // Update the previous start point for the next segment
                        prevstartPt = startPt;
                        startPt = endPt;
                    }


                }

            }

        }



        private void get_ellipse_vertices(ellipse_store ellipse, ref List<Vector2> ellipse_vertices)
        {
            if (ellipse.type == 0) // Full Ellipse
            {
                // Create the rotation matrix for the ellipse
                double cosTheta = Math.Cos(ellipse.ellipseRotationAngle);
                double sinTheta = Math.Sin(ellipse.ellipseRotationAngle);


                for (int i = 0; i < ELLIPSE_VERTEX_COUNT; i++)
                {

                    double angle = (2.0 * Math.PI * i) / (double)ELLIPSE_VERTEX_COUNT;

                    float x = (float)(ellipse.ellipseCenterPt.X +
                        ellipse.ellipseMajorAxis * Math.Cos(angle) * cosTheta - ellipse.ellipseMinorAxis * Math.Sin(angle) * sinTheta);

                    float y = (float)(ellipse.ellipseCenterPt.Y +
                        ellipse.ellipseMajorAxis * Math.Cos(angle) * sinTheta + ellipse.ellipseMinorAxis * Math.Sin(angle) * cosTheta);


                    ellipse_vertices.Add(new Vector2(x, y));

                }
            }
            else if (ellipse.type == 1) // Elliptical Arc
            {

                // Create the rotation matrix for the ellipse
                double cosTheta = Math.Cos(ellipse.ellipseRotationAngle);
                double sinTheta = Math.Sin(ellipse.ellipseRotationAngle);


                double startAngleRad = ellipse.startParameter;
                double endAngleRad = ellipse.endParameter;

                // DXF arcs sweep counter-clockwise from start to end
                double sweep = endAngleRad - startAngleRad;

                // Wrap into (0, 2π]
                sweep = sweep % (2.0 * Math.PI);
                if (sweep <= 0.0)
                {
                    sweep += 2.0 * Math.PI;
                }


                // Vertex count proportional to sweep, with a minimum of 2 so the loop is valid
                int arcVertexCount = Math.Max(2, (int)Math.Ceiling(ELLIPSE_VERTEX_COUNT * (sweep / (2.0 * Math.PI))));


                for (int i = 0; i < arcVertexCount; i++)
                {
                    double t = (double)i / (double)(arcVertexCount - 1);
                    double angle = startAngleRad + t * sweep;

                    float x = (float)(ellipse.ellipseCenterPt.X +
                    ellipse.ellipseMajorAxis * Math.Cos(angle) * cosTheta - ellipse.ellipseMinorAxis * Math.Sin(angle) * sinTheta);

                    float y = (float)(ellipse.ellipseCenterPt.Y +
                        ellipse.ellipseMajorAxis * Math.Cos(angle) * sinTheta + ellipse.ellipseMinorAxis * Math.Sin(angle) * cosTheta);

                    ellipse_vertices.Add(new Vector2(x, y));
                }
            }

        }




        private void get_ellipse_vertex_buffer(ellipse_store ellipse, ref List<float> ellipse_vertices)
        {
            if (ellipse.type == 0) // Circle
            {
                // Create the rotation matrix for the ellipse
                double cosTheta = Math.Cos(ellipse.ellipseRotationAngle);
                double sinTheta = Math.Sin(ellipse.ellipseRotationAngle);


                for (int i = 0; i < ELLIPSE_VERTEX_COUNT; i++)
                {

                    double angle = (2.0 * Math.PI * i) / (double)ELLIPSE_VERTEX_COUNT;

                    float x = (float)(ellipse.ellipseCenterPt.X +
                        ellipse.ellipseMajorAxis * Math.Cos(angle) * cosTheta - ellipse.ellipseMinorAxis * Math.Sin(angle) * sinTheta);

                    float y = (float)(ellipse.ellipseCenterPt.Y +
                        ellipse.ellipseMajorAxis * Math.Cos(angle) * sinTheta + ellipse.ellipseMinorAxis * Math.Sin(angle) * cosTheta);


                    ellipse_vertices.Add(x);
                    ellipse_vertices.Add(y);
                }
            }
            else if (ellipse.type == 1) // Arc
            {

                // Create the rotation matrix for the ellipse
                double cosTheta = Math.Cos(ellipse.ellipseRotationAngle);
                double sinTheta = Math.Sin(ellipse.ellipseRotationAngle);


                double startAngleRad = ellipse.startParameter;
                double endAngleRad = ellipse.endParameter;

                // DXF arcs sweep counter-clockwise from start to end
                double sweep = endAngleRad - startAngleRad;

                // Wrap into (0, 2π]
                sweep = sweep % (2.0 * Math.PI);
                if (sweep <= 0.0)
                {
                    sweep += 2.0 * Math.PI;
                }


                // Vertex count proportional to sweep, with a minimum of 2 so the loop is valid
                int arcVertexCount = Math.Max(2, (int)Math.Ceiling(ELLIPSE_VERTEX_COUNT * (sweep / (2.0 * Math.PI))));


                for (int i = 0; i < arcVertexCount; i++)
                {
                    double t = (double)i / (double)(arcVertexCount - 1);
                    double angle = startAngleRad + t * sweep;

                    float x = (float)(ellipse.ellipseCenterPt.X +
                    ellipse.ellipseMajorAxis * Math.Cos(angle) * cosTheta - ellipse.ellipseMinorAxis * Math.Sin(angle) * sinTheta);

                    float y = (float)(ellipse.ellipseCenterPt.Y +
                        ellipse.ellipseMajorAxis * Math.Cos(angle) * sinTheta + ellipse.ellipseMinorAxis * Math.Sin(angle) * cosTheta);

                    ellipse_vertices.Add(x);
                    ellipse_vertices.Add(y);
                }
            }

        }



        private void get_ellipse_index_buffer(ellipse_store ellipse, ref List<int> ellipse_indices, ref int t_id)
        {

            if (ellipse.type == 0) // Ellipse
            {

                for (int i = 0; i < ELLIPSE_VERTEX_COUNT - 1; i++)
                {
                    ellipse_indices.Add(t_id + i);
                    ellipse_indices.Add(t_id + (i + 1));

                }

                // Last index to first index to close the ellipse
                ellipse_indices.Add(t_id + ELLIPSE_VERTEX_COUNT - 1);
                ellipse_indices.Add(t_id);

                t_id += ELLIPSE_VERTEX_COUNT;

            }
            else if (ellipse.type == 1) // Elliptical Arc
            {
                double startAngleRad = ellipse.startParameter;
                double endAngleRad = ellipse.endParameter;

                // DXF arcs sweep counter-clockwise from start to end
                double sweep = endAngleRad - startAngleRad;

                // Wrap into (0, 2π]
                sweep = sweep % (2.0 * Math.PI);
                if (sweep <= 0.0)
                {
                    sweep += 2.0 * Math.PI;
                }


                // Vertex count proportional to sweep, with a minimum of 2 so the loop is valid
                int arcVertexCount = Math.Max(2, (int)Math.Ceiling(ELLIPSE_VERTEX_COUNT * (sweep / (2.0 * Math.PI))));

                for (int i = 0; i < arcVertexCount - 1; i++)
                {
                    ellipse_indices.Add(t_id + i);
                    ellipse_indices.Add(t_id + (i + 1));

                }

                t_id += arcVertexCount;

            }
        }


        public void getModelScalingPoints(ref List<Vector2> scalingPoints)
        {

            foreach (var ellipse in ellipseMap.Values)
            {
                get_ellipse_vertices(ellipse, ref scalingPoints);
            }

        }



        // Object selection 
        #region "Object Selection"


        public void add_selected_ellipses(Vector2 corner_pt1, Vector2 corner_pt2, bool IsRemove)
        {
            bool is_selection_changed = false;
            List<int> t_selected_ellipse_ids = new List<int>();

            foreach (var ellipse in ellipseMap.Values)
            {
                List<Vector2> ellipse_vertices = new List<Vector2>();
                get_ellipse_vertices(ellipse, ref ellipse_vertices);


                // Convert float vertices to Vector2 points
                Vector2 StartPt = ellipse_vertices[0];

                bool isEllipseSelected = false;
                for (int i = 1; i < ellipse_vertices.Count; i++)
                {
                    Vector2 EndPt = ellipse_vertices[i];

                    if (gvariables_static.is_RectangleSelection)
                    {
                        // Check if the ellipse is within the selection rectangle
                        isEllipseSelected = gvariables_static.isEdgeIntersectRectangle(corner_pt1, corner_pt2, StartPt, EndPt);
                    }
                    else
                    {
                        // Check if the ellipse is within the selection circle
                        isEllipseSelected = gvariables_static.isEdgeIntersectCircle(corner_pt1, corner_pt2, StartPt, EndPt);
                    }

                    // Check if the ellipse is within the selection rectangle
                    if (isEllipseSelected)
                    {
                        t_selected_ellipse_ids.Add(ellipse.ellipse_id);
                        break; // No need to check further segments if one is already selected
                    }

                    StartPt = EndPt;
                }

            }


            if (IsRemove == false)
            {
                // Add to the selected ellipse list
                int initialCount = selected_ellipse_ids.Count;
                this.selected_ellipse_ids.UnionWith(t_selected_ellipse_ids);
                is_selection_changed = this.selected_ellipse_ids.Count != initialCount;
            }
            else
            {
                // Remove from the selected ellipse list
                int initialCount = selected_ellipse_ids.Count;
                this.selected_ellipse_ids.ExceptWith(t_selected_ellipse_ids);
                is_selection_changed = this.selected_ellipse_ids.Count != initialCount;
            }


            if (is_selection_changed)
            {
                // Update the selected ellipse index buffer
                List<int> selected_ellipse_indices = new List<int>();

                int t_id = 0;
                foreach (var ellipse in ellipseMap)
                {
                    bool isSelected = selected_ellipse_ids.Contains(ellipse.Key);
                    get_selectedellipse_index_buffer(ellipse.Value, isSelected, ref selected_ellipse_indices, ref t_id);
                }

                // Update the selected ellipse index buffer
                _selectedellipseIBO.ClearIndexBuffer();
                _selectedellipseIBO.AppendIndexBuffer(selected_ellipse_indices.ToArray());
            }

        }





        private void get_selectedellipse_index_buffer(ellipse_store ellipse, bool isSelected, ref List<int> ellipse_indices, ref int t_id)
        {

            if (ellipse.type == 0) // Full Ellipse
            {
                if (isSelected == true)
                {
                    for (int i = 0; i < ELLIPSE_VERTEX_COUNT - 1; i++)
                    {
                        int[] quadIndices1 = new int[]
                        {
                            (t_id * 4) +  0, (t_id * 4)  + 1, (t_id * 4) + 2, // First triangle
                            (t_id * 4) +  2, (t_id * 4)  + 1, (t_id * 4) + 3  // Second triangle
                        };

                        ellipse_indices.AddRange(quadIndices1);
                        t_id++;
                    }

                    // Last index to first index to close the ellipse
                    int[] quadIndices = new int[]
                        {
                            (t_id * 4) + 0, (t_id * 4) + 1, (t_id * 4) + 2, // First triangle
                            (t_id * 4) + 2, (t_id * 4) + 1, (t_id * 4) + 3  // Second triangle
                        };

                    ellipse_indices.AddRange(quadIndices);
                    t_id++;
                }
                else
                {
                    // If not selected, we still need to increment t_id for the ellipse's vertices
                    t_id += ELLIPSE_VERTEX_COUNT;
                }

            }
            else if (ellipse.type == 1) // Elliptical Arc
            {
                double startAngleRad = ellipse.startParameter;
                double endAngleRad = ellipse.endParameter;

                // DXF arcs sweep counter-clockwise from start to end
                double sweep = endAngleRad - startAngleRad;

                // Wrap into (0, 2π]
                sweep = sweep % (2.0 * Math.PI);
                if (sweep <= 0.0)
                {
                    sweep += 2.0 * Math.PI;
                }


                // Vertex count proportional to sweep, with a minimum of 2 so the loop is valid
                int arcVertexCount = Math.Max(2, (int)Math.Ceiling(ELLIPSE_VERTEX_COUNT * (sweep / (2.0 * Math.PI))));

                if (isSelected == true)
                {
                    for (int i = 0; i < arcVertexCount - 1; i++)
                    {
                        int[] quadIndices = new int[]
                        {
                            (t_id * 4) +  0, (t_id * 4) +  1, (t_id * 4) + 2, // First triangle
                            (t_id * 4) +  2, (t_id * 4) +  1, (t_id * 4) + 3  // Second triangle
                        };

                        ellipse_indices.AddRange(quadIndices);
                        t_id++;
                    }
                }
                else
                {
                    // If not selected, we still need to increment t_id for the arc's vertices
                    t_id += (arcVertexCount - 1);
                }


            }
        }




        public void clear_selected_ellipses()
        {
            selected_ellipse_ids.Clear();

            // Clear the selected ellipse index buffer
            _selectedellipseIBO.ClearIndexBuffer();
        }


        #endregion


    }

}
