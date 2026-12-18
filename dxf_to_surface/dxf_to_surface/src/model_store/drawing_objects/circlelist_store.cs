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
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface.src.model_store.drawing_objects
{
    public class circle_store
    {
        public int circle_id;
        public Vector2 circleCenterPt;
        public double circleRadius;

        // Note : startAngle and endAngle are in radians, measured counter-clockwise from the positive X-axis.
        // For a full circle, startAngle = 0 and endAngle = 2π.
        public double startAngle;// radians, CCW from +X, [0, 2π)
        public double endAngle; // radians, CCW from +X, [0, 2π)
        public int type; // 0 for circle, 1 for arc

        // When type is 1 (arc), we can use the following properties to store the start and end points of the arc
        public Vector2 arcStartPt;
        // public Vector2 arcMidPt; // Optional: midpoint of the arc, can be calculated if needed
        public Vector2 arcEndPt;

        // P(θ), θ in radians
        public Vector2 GetCirclePoint(double angle)
        {
            double x = circleCenterPt.X + circleRadius * Math.Cos(angle);
            double y = circleCenterPt.Y + circleRadius * Math.Sin(angle);
            return new Vector2((float)x, (float)y);
        }

        // dP/dθ, unnormalized. Not the unit tangent.
        public Vector2 GetCircleDerivative(double angle)
        {
            double dx = -circleRadius * Math.Sin(angle);
            double dy = circleRadius * Math.Cos(angle);
            return new Vector2((float)dx, (float)dy);
        }

        // d²P/dθ², unnormalized.
        public Vector2 GetCircleSecondDerivative(double angle)
        {
            double ddx = -circleRadius * Math.Cos(angle);
            double ddy = -circleRadius * Math.Sin(angle);
            return new Vector2((float)ddx, (float)ddy);
        }

        // Arc length of the sweep [startAngle, endAngle] in CCW direction.
        // For a full circle (type == 0), this is 2πr.
        public double GetCircleArcLength(double fromAngle, double toAngle)
        {
            double sweep = CCWSweep(fromAngle, toAngle);
            return circleRadius * sweep;
        }

        // Keep this for code that wants the unit tangent directly; it's just
        // GetCircleDerivative normalized. Useful in tests.
        public Vector2 GetCircleTangent(double angle)
        {
            Vector2 d = GetCircleDerivative(angle);
            double len = Math.Sqrt(d.X * d.X + d.Y * d.Y);
            return len < 1e-12 ? new Vector2(0, 0) : new Vector2((float)(d.X / len), (float)(d.Y / len));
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
    }


    public class circlelist_store
    {

        public Dictionary<int, circle_store> circleMap { get; } = new Dictionary<int, circle_store>();
        private int circleCount = 0;

        private const int CIRCLE_VERTEX_COUNT = 100; // Number of vertices to approximate a circle or arc

        // Rendering resources
        private VertexArray _circleVAO;
        private VertexBuffer _circleVBO;
        private IndexBuffer _circleIBO;

        private IndexBuffer _selectedcircleIBO; // Index buffer for selected circles

        private Shader _circleShader;


        private Vector4 circleVertexColor = new Vector4(1.0f, 1.0f, 1.0f, 1.0f);

        private Vector4 selectedcircleVertexColor = new Vector4(1.0f, 0.0f, 0.0f, 1.0f);


        public HashSet<int> selected_circle_ids { get; } = new HashSet<int>();

        public circlelist_store()
        {
            circleMap = new Dictionary<int, circle_store>();
            circleCount = 0;

            InitializeShader();
            InitializeBuffers();

        }


        public void add_circle(int circleID, Vector2 centerPt, double radius, double startAngle, double endAngle, int type)
        {
            Vector2 startPt = new Vector2(0);
            Vector2 endPt = new Vector2(0);

            if (type == 0) // Circle
            {
                startAngle = 0.0;
                endAngle = 2.0 * Math.PI;

                startPt = new Vector2(centerPt.X + (float)radius, centerPt.Y);
                endPt = new Vector2(centerPt.X + (float)radius, centerPt.Y); // same as start point for a full circle
            }
            else if (type == 1) // Arc
            {
                // Calculate the start and end points of the arc based on the center point, radius, and angles
                startPt = new Vector2(centerPt.X + (float)(radius * Math.Cos(startAngle)),
                                              centerPt.Y + (float)(radius * Math.Sin(startAngle)));
                endPt = new Vector2(centerPt.X + (float)(radius * Math.Cos(endAngle)),
                                            centerPt.Y + (float)(radius * Math.Sin(endAngle)));
            }


            var circle = new circle_store
            {
                circle_id = circleID,
                circleCenterPt = centerPt,
                circleRadius = radius,
                startAngle = startAngle,
                endAngle = endAngle,
                type = type,
                arcStartPt = startPt,
                arcEndPt = endPt
            };

            circleMap.Add(circleID, circle);
            circleCount++;
        }


        public void remove_circle(int circleID)
        {
            if (circleMap.ContainsKey(circleID))
            {
                circleMap.Remove(circleID);
                circleCount--;
            }


        }


        private void InitializeShader()
        {
            // Create Shader
            _circleShader = new Shader(ShaderLibrary.get_vertex_shader(ShaderLibrary.ShaderType.Draw3DLineShader),
                ShaderLibrary.get_fragment_shader(ShaderLibrary.ShaderType.Draw3DLineShader));
        }



        private void InitializeBuffers()
        {
            // Label buffer
            _circleVAO = new VertexArray();
            _circleVBO = new VertexBuffer(10);
            _circleIBO = new IndexBuffer(10);
            _selectedcircleIBO = new IndexBuffer(10);

            var circleLayout = new VertexBufferLayout();
            circleLayout.AddFloat(2);  // Circle line segment vertex position (x, y)
            circleLayout.AddFloat(2);  // Circle line segment texture coordinates (u, v)


            _circleVAO.Add_vertexBuffer(_circleVBO, circleLayout);
        }


        public void UpdateBuffers()
        {
            // Set the buffer for index
            List<int> circlelinesegment_indices = new List<int>();

            // Define the vertex buffer size for a character
            List<float> circlelinesegment_vertices = new List<float>();

            get_circle_buffers(ref circlelinesegment_vertices, ref circlelinesegment_indices);


            // Update the index buffer
            _circleIBO.ClearIndexBuffer();
            _circleIBO.AppendIndexBuffer(circlelinesegment_indices.ToArray());

            // Update the vertex buffer
            _circleVBO.ClearVertexBuffer();
            _circleVBO.AppendVertexBuffer(circlelinesegment_vertices.ToArray());

        }


        public void clear_circles()
        {
            // clear the circleMap and reset the count
            circleMap.Clear();
            circleCount = 0;

            // clear the buffers
            _circleVBO.ClearVertexBuffer();
            _circleIBO.ClearIndexBuffer();

        }

        public void update_openTK_uniforms(drawing_events graphic_events_control)
        {
            Matrix4 uMVP = graphic_events_control.projectionMatrix *
                            graphic_events_control.viewMatrix *
                            graphic_events_control.modelMatrix;

            float zoomscale = (float)graphic_events_control.zoom_val;


            // Update the openGl uniform matrices
            _circleShader.SetMatrix4("uMVP", uMVP);

            Vector3 circleColor = gvariables_static.ColorUtils.get_CircleColor();
            this.circleVertexColor = new Vector4(circleColor.X, circleColor.Y, circleColor.Z, gvariables_static.geom_transparency);

            Vector3 selectedcircleColor = gvariables_static.ColorUtils.get_SelectionPtColor();
            this.selectedcircleVertexColor = new Vector4(selectedcircleColor.X, selectedcircleColor.Y, selectedcircleColor.Z,
                gvariables_static.geom_transparency);

            _circleShader.SetVector4("vertexColor", circleVertexColor);
            _circleShader.SetVector4("uSelectionColor", selectedcircleVertexColor);

        }

        public void paint_circles()
        {

            // Bind the shader
            _circleShader.Bind();
            _circleVAO.Bind();
            _circleIBO.Bind();

            // _circleShader.SetVector4("vertexColor", circleVertexColor);
            _circleShader.SetFloat("isSelected", 0.0f);

            // Draw the lines
            GL.DrawElements(PrimitiveType.Triangles, _circleIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _circleShader.UnBind();
            _circleVAO.UnBind();
            _circleIBO.UnBind();

            // Paint the selected circles last so that they are on top of the other circles
            paint_selected_circles();

        }



        private void paint_selected_circles()
        {
            if (selected_circle_ids.Count == 0)
                return;

            // Paint the selected circles first
            _circleShader.Bind();
            _circleVAO.Bind();
            _selectedcircleIBO.Bind();

            _circleShader.SetFloat("isSelected", 1.0f);

            // Draw the selected circles
            GL.DrawElements(PrimitiveType.Triangles, _selectedcircleIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _circleShader.UnBind();
            _circleVAO.UnBind();
            _selectedcircleIBO.UnBind();
        }


        private void get_circle_buffers(ref List<float> circle_vertices, ref List<int> circle_indices)
        {
            int t_id = 0;
            double x_loc = 0.0, y_loc = 0.0;
            float line_thickness = gvariables_static.geom_size * gvariables_static.LineThickness * 0.5f;

            foreach (circle_store circle in circleMap.Values)
            {

                if (circle.type == 0) // Circle
                {
                    double angle_step_rad = (2.0 * Math.PI) / (double)CIRCLE_VERTEX_COUNT;

                    x_loc = circle.circleCenterPt.X + (float)(circle.circleRadius * Math.Cos((CIRCLE_VERTEX_COUNT - 1) * angle_step_rad));
                    y_loc = circle.circleCenterPt.Y + (float)(circle.circleRadius * Math.Sin((CIRCLE_VERTEX_COUNT - 1) * angle_step_rad));

                    // Calculate the previous start point for the first segment
                    Vector2 prevstartPt = new Vector2((float)x_loc, (float)y_loc);

                    Vector2 startPt = new Vector2((float)(circle.circleCenterPt.X + circle.circleRadius), (float)circle.circleCenterPt.Y);

                    for (int i = 1; i < CIRCLE_VERTEX_COUNT + 1; i++)
                    {

                        int i_step = i % CIRCLE_VERTEX_COUNT; // Wrap around to 0 after reaching CIRCLE_VERTEX_COUNT

                        x_loc = circle.circleCenterPt.X + (float)(circle.circleRadius * Math.Cos(i_step * angle_step_rad));
                        y_loc = circle.circleCenterPt.Y + (float)(circle.circleRadius * Math.Sin(i_step * angle_step_rad));

                        Vector2 endPt = new Vector2((float)x_loc, (float)y_loc);

                        int i_step_next = (i + 1) % CIRCLE_VERTEX_COUNT; // Wrap around to 0 after reaching CIRCLE_VERTEX_COUNT

                        x_loc = circle.circleCenterPt.X + (float)(circle.circleRadius * Math.Cos(i_step_next * angle_step_rad));
                        y_loc = circle.circleCenterPt.Y + (float)(circle.circleRadius * Math.Sin(i_step_next * angle_step_rad));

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


                        circle_vertices.AddRange(quadVertices);

                        // 6. Add the indices for the quad (two triangles)
                        int[] quadIndices = new int[]
                        {
                            (t_id * 4) + 0, (t_id * 4) + 1, (t_id * 4) + 2, // First triangle
                            (t_id * 4) + 2, (t_id * 4) + 1, (t_id * 4) + 3  // Second triangle
                        };

                        circle_indices.AddRange(quadIndices);

                        t_id++;

                        // Update the previous start point for the next segment
                        prevstartPt = startPt;
                        startPt = endPt;
                    }
                }
                else if (circle.type == 1) // Arc
                {

                    double startAngleRad = circle.startAngle;
                    double endAngleRad = circle.endAngle;

                    // DXF arcs sweep counter-clockwise from start to end
                    double sweep = endAngleRad - startAngleRad;

                    // Wrap into (0, 2π]
                    sweep = sweep % (2.0 * Math.PI);
                    if (sweep <= 0.0)
                    {
                        sweep += 2.0 * Math.PI;
                    }

                    // Vertex count proportional to sweep, with a minimum of 2 so the loop is valid
                    int arcVertexCount = Math.Max(2, (int)Math.Ceiling(CIRCLE_VERTEX_COUNT * (sweep / (2.0 * Math.PI))));

                    //________________________________________________________________________________________________________________

                    double angle_step_rad = (double)(sweep) / (double)(arcVertexCount - 1);
                    double angle_at_i = startAngleRad - angle_step_rad;

                    x_loc = circle.circleCenterPt.X + (float)(circle.circleRadius * Math.Cos(angle_at_i));
                    y_loc = circle.circleCenterPt.Y + (float)(circle.circleRadius * Math.Sin(angle_at_i));

                    // Calculate the previous start point for the first segment
                    Vector2 prevstartPt = new Vector2((float)x_loc, (float)y_loc);

                    angle_at_i = startAngleRad;

                    x_loc = circle.circleCenterPt.X + (float)(circle.circleRadius * Math.Cos(angle_at_i));
                    y_loc = circle.circleCenterPt.Y + (float)(circle.circleRadius * Math.Sin(angle_at_i));

                    Vector2 startPt = new Vector2((float)x_loc, (float)y_loc);

                    for (int i = 0; i < arcVertexCount - 1; i++)
                    {

                        double t = (double)(i + 1) / (double)(arcVertexCount - 1);
                        angle_at_i = startAngleRad + t * sweep;

                        x_loc = circle.circleCenterPt.X + (float)(circle.circleRadius * Math.Cos(angle_at_i));
                        y_loc = circle.circleCenterPt.Y + (float)(circle.circleRadius * Math.Sin(angle_at_i));

                        Vector2 endPt = new Vector2((float)x_loc, (float)y_loc);


                        t = (double)(i + 2) / (double)(arcVertexCount - 1);
                        angle_at_i = startAngleRad + t * sweep;

                        x_loc = circle.circleCenterPt.X + (float)(circle.circleRadius * Math.Cos(angle_at_i));
                        y_loc = circle.circleCenterPt.Y + (float)(circle.circleRadius * Math.Sin(angle_at_i));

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


                        circle_vertices.AddRange(quadVertices);

                        // 6. Add the indices for the quad (two triangles)
                        int[] quadIndices = new int[]
                        {
                            (t_id * 4) + 0, (t_id * 4) + 1, (t_id * 4) + 2, // First triangle
                            (t_id * 4) + 2, (t_id * 4) + 1, (t_id * 4) + 3  // Second triangle
                        };

                        circle_indices.AddRange(quadIndices);

                        t_id++;

                        // Update the previous start point for the next segment
                        prevstartPt = startPt;
                        startPt = endPt;
                    }

                }

            }

        }


        private void get_circle_vertices(circle_store circle, ref List<Vector2> circle_vertices)
        {
            if (circle.type == 0) // Circle
            {
                for (int i = 0; i < CIRCLE_VERTEX_COUNT; i++)
                {

                    double angle = (2.0 * Math.PI * i) / (double)CIRCLE_VERTEX_COUNT;

                    float x = circle.circleCenterPt.X + (float)(circle.circleRadius * Math.Cos(angle));
                    float y = circle.circleCenterPt.Y + (float)(circle.circleRadius * Math.Sin(angle));

                    circle_vertices.Add(new Vector2(x, y));
                }
            }
            else if (circle.type == 1) // Arc
            {

                double startAngleRad = circle.startAngle;
                double endAngleRad = circle.endAngle;

                // DXF arcs sweep counter-clockwise from start to end
                double sweep = endAngleRad - startAngleRad;

                // Wrap into (0, 2π]
                sweep = sweep % (2.0 * Math.PI);
                if (sweep <= 0.0)
                {
                    sweep += 2.0 * Math.PI;
                }


                // Vertex count proportional to sweep, with a minimum of 2 so the loop is valid
                int arcVertexCount = Math.Max(2, (int)Math.Ceiling(CIRCLE_VERTEX_COUNT * (sweep / (2.0 * Math.PI))));


                for (int i = 0; i < arcVertexCount; i++)
                {
                    double t = (double)i / (double)(arcVertexCount - 1);
                    double angle = startAngleRad + t * sweep;

                    float x = circle.circleCenterPt.X + (float)(circle.circleRadius * Math.Cos(angle));
                    float y = circle.circleCenterPt.Y + (float)(circle.circleRadius * Math.Sin(angle));

                    circle_vertices.Add(new Vector2(x, y));
                }
            }

        }



        public void getModelScalingPoints(ref List<Vector2> scalingPoints)
        {
            foreach (var circle in circleMap.Values)
            {
                get_circle_vertices(circle, ref scalingPoints);
            }

        }


        // Object selection 
        #region "Object Selection"



        public void add_selected_circles(Vector2 corner_pt1, Vector2 corner_pt2, bool IsRemove)
        {
            bool is_selection_changed = false;
            List<int> t_selected_circle_ids = new List<int>();

            foreach (var circle in circleMap.Values)
            {
                List<Vector2> circle_vertices = new List<Vector2>();
                get_circle_vertices(circle, ref circle_vertices);


                // Convert float vertices to Vector2 points
                Vector2 StartPt = circle_vertices[0];
                
                bool isCircleSelected = false;
                for (int i = 1; i < circle_vertices.Count; i++)
                {
                    Vector2 EndPt = circle_vertices[i];

                    if (gvariables_static.is_RectangleSelection)
                    {
                        // Check if the circle is within the selection rectangle
                        isCircleSelected = gvariables_static.isEdgeIntersectRectangle(corner_pt1, corner_pt2, StartPt, EndPt);
                    }
                    else
                    {
                        // Check if the circle is within the selection circle
                        isCircleSelected = gvariables_static.isEdgeIntersectCircle(corner_pt1, corner_pt2, StartPt, EndPt);
                    }

                    // Check if the circle is within the selection rectangle
                    if (isCircleSelected)
                    {
                        t_selected_circle_ids.Add(circle.circle_id);
                        break; // No need to check further segments if one is already selected
                    }

                    StartPt = EndPt;
                }   

            }


            if (IsRemove == false)
            {
                // Add to the selected circle list
                int initialCount = selected_circle_ids.Count;
                this.selected_circle_ids.UnionWith(t_selected_circle_ids);
                is_selection_changed = this.selected_circle_ids.Count != initialCount;
            }
            else
            {
                // Remove from the selected circle list
                int initialCount = selected_circle_ids.Count;
                this.selected_circle_ids.ExceptWith(t_selected_circle_ids);
                is_selection_changed = this.selected_circle_ids.Count != initialCount;
            }


            if (is_selection_changed)
            {
                // Update the selected circle index buffer
                List<int> selected_circle_indices = new List<int>();

                int t_id = 0;
                foreach (var circle in circleMap)
                {
                    bool isSelected = selected_circle_ids.Contains(circle.Key);
                    get_selectedcircle_index_buffer(circle.Value, isSelected, ref selected_circle_indices, ref t_id);
                }

                // Update the selected circle index buffer
                _selectedcircleIBO.ClearIndexBuffer();
                _selectedcircleIBO.AppendIndexBuffer(selected_circle_indices.ToArray());
            }

        }





        private void get_selectedcircle_index_buffer(circle_store circle, bool isSelected, ref List<int> circle_indices, ref int t_id)
        {

            if (circle.type == 0) // Circle
            {
                if (isSelected == true)
                {
                    for (int i = 0; i < CIRCLE_VERTEX_COUNT - 1; i++)
                    {
                        int[] quadIndices1 = new int[]
                        {
                            (t_id * 4) +  0, (t_id * 4)  + 1, (t_id * 4) + 2, // First triangle
                            (t_id * 4) +  2, (t_id * 4)  + 1, (t_id * 4) + 3  // Second triangle
                        };

                        circle_indices.AddRange(quadIndices1);
                        t_id++;
                    }

                    // Last index to first index to close the circle
                    int[] quadIndices = new int[]
                        {
                            (t_id * 4) + 0, (t_id * 4) + 1, (t_id * 4) + 2, // First triangle
                            (t_id * 4) + 2, (t_id * 4) + 1, (t_id * 4) + 3  // Second triangle
                        };

                    circle_indices.AddRange(quadIndices);
                    t_id++;
                }
                else
                {
                    // If not selected, we still need to increment t_id for the circle's vertices
                    t_id += CIRCLE_VERTEX_COUNT;
                }

            }
            else if (circle.type == 1) // Arc
            {
                double startAngleRad = circle.startAngle;
                double endAngleRad = circle.endAngle;

                // DXF arcs sweep counter-clockwise from start to end
                double sweep = endAngleRad - startAngleRad;

                // Wrap into (0, 2π]
                sweep = sweep % (2.0 * Math.PI);
                if (sweep <= 0.0)
                {
                    sweep += 2.0 * Math.PI;
                }


                // Vertex count proportional to sweep, with a minimum of 2 so the loop is valid
                int arcVertexCount = Math.Max(2, (int)Math.Ceiling(CIRCLE_VERTEX_COUNT * (sweep / (2.0 * Math.PI))));

                if (isSelected == true)
                {
                    for (int i = 0; i < arcVertexCount - 1; i++)
                    {
                        int[] quadIndices = new int[]
                        {
                            (t_id * 4) +  0, (t_id * 4) +  1, (t_id * 4) + 2, // First triangle
                            (t_id * 4) +  2, (t_id * 4) +  1, (t_id * 4) + 3  // Second triangle
                        };

                        circle_indices.AddRange(quadIndices);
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



        public void clear_selected_circles()
        {
            selected_circle_ids.Clear();

            // Clear the selected circle index buffer
            _selectedcircleIBO.ClearIndexBuffer();
        }


        #endregion





    }
}
