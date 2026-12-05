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
    public class nodelist_store
    {
        public Dictionary<int, Vector2> nodeMap { get; } = new Dictionary<int, Vector2>();
        private int nodeCount = 0;

        private const int CIRCLE_VERTEX_COUNT = 30;


        // Rendering resources
        private VertexArray _nodeVAO;
        private VertexBuffer _nodeVBO;
        private IndexBuffer _nodeIBO;

        private IndexBuffer _selectednodeIBO;

        private Shader _nodeShader;


        private Vector4 nodeVertexColor = new Vector4(1.0f, 1.0f, 1.0f, 1.0f);

        private Vector4 selectedNodeVertexColor = new Vector4(1.0f, 0.0f, 0.0f, 1.0f);


        public HashSet<int> selected_node_ids { get; } = new HashSet<int>();


        public nodelist_store()
        {
            // (Re)Initialize the data
            nodeMap = new Dictionary<int, Vector2>();
            nodeCount = 0;

            InitializeShader();
            InitializeBuffers();

        }



        public void add_node(int t_node_id, Vector2 t_nodePosition)
        {
            // Add the node to the nodeMap
            nodeMap[t_node_id] = t_nodePosition;
            nodeCount++;

            // Update the vertex buffer and index buffer
            // UpdateBuffers();
        }


        public void remove_node(int t_node_id)  
        {
            // Remove the node from the nodeMap
            if (nodeMap.ContainsKey(t_node_id))
            {
                nodeMap.Remove(t_node_id);
                nodeCount--;

                // Update the vertex buffer and index buffer
                // UpdateBuffers();
            }
        }



        private void InitializeShader()
        {
            // Create Shader
            _nodeShader = new Shader(ShaderLibrary.get_vertex_shader(ShaderLibrary.ShaderType.Draw3DLineShader),
                ShaderLibrary.get_fragment_shader(ShaderLibrary.ShaderType.Draw3DLineShader));

        }


        private void InitializeBuffers()
        {
            // Label buffer
            _nodeVAO = new VertexArray();
            _nodeVBO = new VertexBuffer(10);
            _nodeIBO = new IndexBuffer(10);
            _selectednodeIBO = new IndexBuffer(10);

            var nodeLayout = new VertexBufferLayout();
            nodeLayout.AddFloat(2);  // Node vertex position (x, y)
            nodeLayout.AddFloat(2);  // Node texture coordinates (u, v)

            _nodeVAO.Add_vertexBuffer(_nodeVBO, nodeLayout);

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


        public void clear_nodes()
        {
            // Clear the nodeMap and reset nodeCount
            nodeMap.Clear();
            nodeCount = 0;

            // Clear the buffers
            _nodeIBO.ClearIndexBuffer();
            _nodeVBO.ClearVertexBuffer();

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




        public void paint_nodes()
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

            // Paint the selected nodes last so that they are on top of the other nodes
            paint_selected_nodes();


        }


        private void paint_selected_nodes()
        {
            if (selected_node_ids.Count == 0)
                return;

            // Paint the selected nodes first
            _nodeShader.Bind();
            _nodeVAO.Bind();
            _selectednodeIBO.Bind();

            _nodeShader.SetFloat("isSelected", 1.0f);

            // Draw the selected nodes
            GL.DrawElements(PrimitiveType.Triangles, _selectednodeIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _nodeShader.UnBind();
            _nodeVAO.UnBind();
            _selectednodeIBO.UnBind();
        }



        private void get_node_buffers(ref List<float> node_vertices, ref List<int> node_indices)
        {
            int t_id = 0;
            foreach (Vector2 nodePt in nodeMap.Values)
            {
                // Sector Start point
                Vector2 startPt = new Vector2(nodePt.X + gvariables_static.PointSize, nodePt.Y);    


                for (int i = 1; i < CIRCLE_VERTEX_COUNT; i++)
                {
                    float angle = 2.0f * (float)Math.PI * i / CIRCLE_VERTEX_COUNT;
                    float x = nodePt.X + gvariables_static.PointSize * (float)Math.Cos(angle);
                    float y = nodePt.Y + gvariables_static.PointSize * (float)Math.Sin(angle);

                    Vector2 endPt = new Vector2(x, y);


                    // Form the triangle fan for the circle
                    // 5. Add the vertices to the vertex buffer
                    float[] triVertices = new float[]
                    {
                        endPt.X, endPt.Y, 0.0f, 1.0f, // Top-left
                        nodePt.X, nodePt.Y, 0.0f, -1.0f, // Bottom-left
                        startPt.X, startPt.Y, 1.0f, 1.0f, // Top-right
                    };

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







    }
}
