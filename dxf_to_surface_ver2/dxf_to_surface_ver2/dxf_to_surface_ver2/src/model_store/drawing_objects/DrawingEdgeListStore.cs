using dxf_to_surface_ver2.src.events_handler;
using dxf_to_surface_ver2.src.global_variables;
using dxf_to_surface_ver2.src.opentk_control.opentk_buffer;
using dxf_to_surface_ver2.src.opentk_control.shader_compiler;
using MathNet.Numerics.Integration;
using OpenTK;
using OpenTK.Graphics;
using OpenTK.Graphics.OpenGL4;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface_ver2.src.model_store.drawing_objects
{

    public class DrawingLineListStore
    {
        public int LineListId { get; set; } = -1;  // unique identifier for the line list

        public List<Vector2> LinePoints { get; set; } = new List<Vector2>();  // list of lines (each line represented by two points)

    }


    public class DrawingEdgeListStore
    {

        // dictionary of line lists, keyed by unique identifier
        public Dictionary<int, DrawingLineListStore> EdgeList { get; set; } = new Dictionary<int, DrawingLineListStore>();

        public int EdgeCount { get { return EdgeList.Count; } }  // number of line lists in the dictionary

        // Rendering resources
        private VertexArray _edgesVAO;
        private VertexBuffer _edgesVBO;
        private IndexBuffer _edgesIBO;

        private IndexBuffer _selectededgesIBO; // Index buffer for selected edges

        private Shader _edgesShader;


        private Vector4 edgeVertexColor = new Vector4(1.0f, 1.0f, 1.0f, 1.0f);

        private Vector4 selectedEdgeVertexColor = new Vector4(1.0f, 0.0f, 0.0f, 1.0f);

        public HashSet<int> selectedEdgeIds = new HashSet<int>();



        public DrawingEdgeListStore()
        {
            EdgeList = new Dictionary<int, DrawingLineListStore>();

            // Initialize rendering resources
            InitializeShader();
            InitializeBuffers();

        }


        private void InitializeShader()
        {
            // Create Shader
            _edgesShader = new Shader(ShaderLibrary.get_vertex_shader(ShaderLibrary.ShaderType.Draw3DLineShader),
                ShaderLibrary.get_fragment_shader(ShaderLibrary.ShaderType.Draw3DLineShader));
        }


        private void InitializeBuffers()
        {
            // Drawing buffers for edges
            _edgesVAO = new VertexArray();
            _edgesVBO = new VertexBuffer(10);
            _edgesIBO = new IndexBuffer(10);
            _selectededgesIBO = new IndexBuffer(10);

            VertexBufferLayout edgesLayout = new VertexBufferLayout();
            edgesLayout.AddFloat(2);  // Edge vertex position (x, y)
            edgesLayout.AddFloat(2);  // Edge line segment texture coordinates (u, v)


            _edgesVAO.Add_vertexBuffer(_edgesVBO, edgesLayout);

        }


        public void AddEdge(int edgeId, List<Vector2> edgePoints)
        {
            DrawingLineListStore lineList = new DrawingLineListStore
            {
                LineListId = edgeId,
                LinePoints = edgePoints
            };

            EdgeList.Add(edgeId, lineList);

        }


        public void update_openTK_uniforms(drawing_events graphic_events_control)
        {
            Matrix4 uMVP = graphic_events_control.projectionMatrix *
                            graphic_events_control.viewMatrix *
                            graphic_events_control.modelMatrix;

            float zoomscale = (float)graphic_events_control.zoom_val;


            // Update the openGl uniform matrices
            _edgesShader.SetMatrix4("uMVP", uMVP);

            Vector3 edgeColor = gvariables_static.ColorUtils.get_LineColor();
            this.edgeVertexColor = new Vector4(edgeColor.X, edgeColor.Y, edgeColor.Z, gvariables_static.geom_transparency);

            Vector3 selectedEdgeColor = gvariables_static.ColorUtils.get_SelectionPtColor();
            this.selectedEdgeVertexColor = new Vector4(selectedEdgeColor.X, selectedEdgeColor.Y, selectedEdgeColor.Z,
                gvariables_static.geom_transparency);

            _edgesShader.SetVector4("vertexColor", edgeVertexColor);
            _edgesShader.SetVector4("uSelectionColor", selectedEdgeVertexColor);

        }


        public void PaintEdges()
        {
            // Bind the shader and vertex array object
            _edgesShader.Bind();
            _edgesVAO.Bind();
            _edgesIBO.Bind();

            _edgesShader.SetFloat("isSelected", 0.0f);

            // Draw the edges as lines
            GL.DrawElements(PrimitiveType.Triangles, _edgesIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _edgesShader.UnBind();
            _edgesVAO.UnBind();
            _edgesIBO.UnBind();

            // Paint selected edges
            PaintSelectedEdges();

        }


        private void PaintSelectedEdges()
        {
            if(selectedEdgeIds.Count == 0)
                return;


            // Bind the shader and vertex array object
            _edgesShader.Bind();
            _edgesVAO.Bind();
            _selectededgesIBO.Bind();

            _edgesShader.SetFloat("isSelected", 1.0f);

            // Draw the selected edges as lines
            GL.DrawElements(PrimitiveType.Triangles, _selectededgesIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _edgesShader.UnBind();
            _edgesVAO.UnBind();
            _selectededgesIBO.UnBind();
        }


        public void UpdateBuffers()
        {
            // Set the buffer for index (2 indices per line)
            List<int> edgelinesegment_indices = new List<int>();

            // Define the vertex buffer size for a character
            List<float> edgelinesegment_vertices = new List<float>();


            get_edge_buffers(ref edgelinesegment_vertices, ref edgelinesegment_indices);

            // Update the index buffer
            _edgesIBO.ClearIndexBuffer();
            _edgesIBO.AppendIndexBuffer(edgelinesegment_indices.ToArray());

            // Update the vertex buffer
            _edgesVBO.ClearVertexBuffer();
            _edgesVBO.AppendVertexBuffer(edgelinesegment_vertices.ToArray());

        }


        private void get_edge_buffers(ref List<float> edge_vertices, ref List<int> edge_indices)
        {
            int t_id = 0;
            float line_thickness = gvariables_static.geom_size * gvariables_static.LineThickness * 0.5f;


            foreach (var edge in EdgeList.Values)
            {
                List<Vector2> points = edge.LinePoints;

                Vector2 prevstartPt = RotatePoint(points[1], points[0], Math.PI);
                Vector2 startPt = points[0];

                for (int i = 1; i < points.Count; i++)
                {
                    Vector2 endPt = points[i];
                    Vector2 nextendPt = new Vector2(0);

                    if (i == points.Count - 1)
                    {
                        // Last segment, rotate the previous point around the end point
                        nextendPt = RotatePoint(points[i - 1], endPt, Math.PI);
                    }
                    else
                    {
                        nextendPt = points[i + 1];
                    }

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


                    edge_vertices.AddRange(quadVertices);

                    // 6. Add the indices for the quad (two triangles)
                    int[] quadIndices = new int[]
                    {
                            (t_id * 4) + 0, (t_id * 4) + 1, (t_id * 4) + 2, // First triangle
                            (t_id * 4) + 2, (t_id * 4) + 1, (t_id * 4) + 3  // Second triangle
                    };

                    edge_indices.AddRange(quadIndices);

                    t_id++;

                    // Update the previous start point for the next segment
                    prevstartPt = startPt;
                    startPt = endPt;

                }
                // End of the edge segments loop
            }
        }


        private static Vector2 RotatePoint(Vector2 point, Vector2 pivot, double angleRadians)
        {
            double cos = Math.Cos(angleRadians);
            double sin = Math.Sin(angleRadians);
            double dx = point.X - pivot.X;
            double dy = point.Y - pivot.Y;
            double rx = dx * cos - dy * sin;
            double ry = dx * sin + dy * cos;
            return new Vector2((float)(rx + pivot.X), (float)(ry + pivot.Y));
        }



        public void UpdateSelectedEdgeBuffers()
        {
            // Set the buffer for index
            List<int> selected_edge_indices = new List<int>();
            int t_id = 0;

            foreach (int edgeId in EdgeList.Keys)
            {
                bool IsSelected = this.selectedEdgeIds.Contains(edgeId);
                get_selected_edge_buffers(IsSelected, edgeId, ref selected_edge_indices, ref t_id);
            }


            // Update the index buffer for selected edges
            _selectededgesIBO.ClearIndexBuffer();
            _selectededgesIBO.AppendIndexBuffer(selected_edge_indices.ToArray());
        }



        private void get_selected_edge_buffers(bool IsSelected, int edgeId,
            ref List<int> selected_edge_indices, ref int t_id)
        {

            List<Vector2> points = EdgeList[edgeId].LinePoints;


            for (int i = 1; i < points.Count; i++)
            {
                if (IsSelected == true)
                {
                    // 6. Add the indices for the quad (two triangles)
                    int[] quadIndices = new int[]
                    {
                            (t_id * 4) + 0, (t_id * 4) + 1, (t_id * 4) + 2, // First triangle
                            (t_id * 4) + 2, (t_id * 4) + 1, (t_id * 4) + 3  // Second triangle
                    };

                    selected_edge_indices.AddRange(quadIndices);

                }

                t_id++;

            }
            // End of the edge segments loop

        }




    }
}
