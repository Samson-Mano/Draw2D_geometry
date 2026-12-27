using dxf_to_surface_ver2.src.events_handler;
using dxf_to_surface_ver2.src.global_variables;
using dxf_to_surface_ver2.src.opentk_control.opentk_buffer;
using dxf_to_surface_ver2.src.opentk_control.shader_compiler;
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
    public class DrawingPointStore
    {
        public int PointId { get; set; } = -1;  // unique identifier for the point

        public Vector2 PointCoord { get; set; } = new Vector2(0.0f, 0.0f);  // coordinates of the point

    }


    public class DrawingPointListStore
    {
        public Dictionary<int, DrawingPointStore> PointList { get; set; } = new Dictionary<int, DrawingPointStore>();

        public int PointCount { get { return PointList.Count; } }

        private const int CIRCLE_VERTEX_COUNT = 30;


        // Rendering resources
        private VertexArray _nodeVAO;
        private VertexBuffer _nodeVBO;
        private IndexBuffer _nodeIBO;

        private IndexBuffer _selectednodeIBO;

        private Shader _nodeShader;


        private Vector4 nodeVertexColor = new Vector4(1.0f, 1.0f, 1.0f, 1.0f);

        private Vector4 selectedNodeVertexColor = new Vector4(1.0f, 0.0f, 0.0f, 1.0f);

        public HashSet<int> selectedNodeIds = new HashSet<int>();


        public DrawingPointListStore()
        {
            PointList = new Dictionary<int, DrawingPointStore>();

            // Initialize rendering resources
            InitializeShader();
            InitializeBuffers();
        }


        private void InitializeShader()
        {
            // Create Shader
            _nodeShader = new Shader(ShaderLibrary.get_vertex_shader(ShaderLibrary.ShaderType.Draw3DLineShader),
                ShaderLibrary.get_fragment_shader(ShaderLibrary.ShaderType.Draw3DLineShader));

        }


        private void InitializeBuffers()
        {
            _nodeVAO = new VertexArray();
            _nodeVBO = new VertexBuffer(10);
            _nodeIBO = new IndexBuffer(10);
            _selectednodeIBO = new IndexBuffer(10);

            VertexBufferLayout nodeLayout = new VertexBufferLayout();
            nodeLayout.AddFloat(2);  // Node vertex position (x, y)
            nodeLayout.AddFloat(2);  // Node texture coordinates (u, v)

            _nodeVAO.Add_vertexBuffer(_nodeVBO, nodeLayout);
        }


        public void AddPoint(int pointId, Vector2 pointCoord)
        {

            DrawingPointStore newPoint = new DrawingPointStore
            {
                PointId = pointId,
                PointCoord = pointCoord
            };

            PointList.Add(pointId, newPoint);

        }



        public void update_openTK_uniforms(drawing_events graphic_events_control)
        {
            Matrix4 uMVP = graphic_events_control.projectionMatrix *
                            graphic_events_control.viewMatrix *
                            graphic_events_control.modelMatrix;

            float zoomscale = (float)graphic_events_control.zoom_val;


            // Update the openGl uniform matrices
            _nodeShader.SetMatrix4("uMVP", uMVP);

            Vector3 nodeColor = gvariables_static.ColorUtils.get_PtColor();
            this.nodeVertexColor = new Vector4(nodeColor.X, nodeColor.Y, nodeColor.Z, gvariables_static.geom_transparency);

            Vector3 selectedNodeColor = gvariables_static.ColorUtils.get_SelectionPtColor();
            this.selectedNodeVertexColor = new Vector4(selectedNodeColor.X, selectedNodeColor.Y, selectedNodeColor.Z,
                gvariables_static.geom_transparency);

            _nodeShader.SetVector4("vertexColor", nodeVertexColor);
            _nodeShader.SetVector4("uSelectionColor", selectedNodeVertexColor);

        }


        public void PaintPoints()
        {
            // Bind the shader
            _nodeShader.Bind();
            _nodeVAO.Bind();
            _nodeIBO.Bind();

            _nodeShader.SetFloat("isSelected", 0.0f);

            // Draw the nodes as quads (two triangles per node)
            GL.DrawElements(PrimitiveType.Triangles, _nodeIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _nodeShader.UnBind();
            _nodeVAO.UnBind();
            _nodeIBO.UnBind();

            // Paint the selected points
            PaintSelectedPoints();
        }

        private void PaintSelectedPoints()
        {
            if (selectedNodeIds.Count == 0)
                return; 

            // Bind the shader
            _nodeShader.Bind();
            _nodeVAO.Bind();
            _selectednodeIBO.Bind();

            _nodeShader.SetFloat("isSelected", 1.0f);

            // Draw the selected nodes as quads (two triangles per node)
            GL.DrawElements(PrimitiveType.Triangles, _selectednodeIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _nodeShader.UnBind();
            _nodeVAO.UnBind();
            _selectednodeIBO.UnBind();
        }



        public void UpdateBuffers()
        {

            // Set the buffer for index
            List<int> node_indices = new List<int>();

            // Define the vertex buffer size for a character
            List<float> node_vertices = new List<float>();

            get_node_buffers(ref node_vertices, ref node_indices);


            // Update the index buffer
            _nodeIBO.ClearIndexBuffer();
            _nodeIBO.AppendIndexBuffer(node_indices.ToArray());

            // Update the vertex buffer
            _nodeVBO.ClearVertexBuffer();
            _nodeVBO.AppendVertexBuffer(node_vertices.ToArray());

        }



        private void get_node_buffers(ref List<float> node_vertices, ref List<int> node_indices)
        {
            int t_id = 0;
            float pointSize = gvariables_static.geom_size * gvariables_static.PointSize * 0.5f;


            foreach (DrawingPointStore Pt in PointList.Values)
            {
                Vector2 nodePt = Pt.PointCoord;

                // Sector Start point
                Vector2 startPt = new Vector2(nodePt.X + pointSize, nodePt.Y);


                for (int i = 1; i < CIRCLE_VERTEX_COUNT + 1; i++)
                {

                    int i_step = i % CIRCLE_VERTEX_COUNT;

                    float angle = ((2.0f * (float)Math.PI * i_step) / CIRCLE_VERTEX_COUNT);
                    float x = nodePt.X + pointSize * (float)Math.Cos(angle);
                    float y = nodePt.Y + pointSize * (float)Math.Sin(angle);

                    Vector2 endPt = new Vector2(x, y);

                    // Form the triangle fan for the circle
                    // 5. Add the vertices to the vertex buffer
                    float[] triVertices = new float[]
                    {
                        endPt.X, endPt.Y, 0.0f, 1.0f, // Top-left
                        nodePt.X, nodePt.Y, 0.0f, -1.0f, // Bottom-left
                        startPt.X, startPt.Y, 1.0f, 1.0f, // Top-right
                    };


                    node_vertices.AddRange(triVertices);

                    // 6. Add the indices for the triangle (single triangle)
                    int[] triIndices = new int[]
                    {
                        (t_id * 3) + 0, (t_id * 3) + 1, (t_id * 3) + 2 // Single triangle
                    };

                    node_indices.AddRange(triIndices);

                    t_id++;

                    startPt = endPt; // Update the start point for the next segment

                }
            }

        }


        public void UpdateSelectedNodeBuffers()
        {
            // Set the buffer for index
            List<int> selected_node_indices = new List<int>();
            int t_id = 0;

            foreach (int nodeId in PointList.Keys)
            {
                bool IsSelected = this.selectedNodeIds.Contains(nodeId);
                get_selected_node_buffers(IsSelected, ref selected_node_indices, ref t_id);
            }
           
            
            // Update the index buffer for selected nodes
            _selectednodeIBO.ClearIndexBuffer();
            _selectednodeIBO.AppendIndexBuffer(selected_node_indices.ToArray());
        }



        private void get_selected_node_buffers(bool IsSelected, ref List<int> selected_node_indices, ref int t_id)
        {
            if (IsSelected == true)
            {
                for (int i = 1; i < CIRCLE_VERTEX_COUNT + 1; i++)
                {
                    // 6. Add the indices for the triangle (single triangle)
                    int[] triIndices = new int[]
                    {
                        (t_id * 3) + 0, (t_id * 3) + 1, (t_id * 3) + 2 // Single triangle
                    };

                    selected_node_indices.AddRange(triIndices);

                    t_id++;


                }
            }
            else
            {
                t_id += CIRCLE_VERTEX_COUNT; // Skip the indices for unselected nodes
            }



        }


    }
}