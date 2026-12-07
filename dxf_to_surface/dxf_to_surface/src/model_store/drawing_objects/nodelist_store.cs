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


        private label_list_store node_labels;

        //_________________________________________________________________________________________________________________
        // Tolerance in model units. Make this configurable in real code.
        private const float NodeSnapTol = 1e-4f;
        private const float CellSize = NodeSnapTol * 2f;

        private static (int, int) CellOf(Vector2 p) =>
            ((int)Math.Floor(p.X / CellSize),
             (int)Math.Floor(p.Y / CellSize));

        private static long KeyOf(int ix, int iy) =>
            ((long)ix << 32) ^ (uint)iy;


        private Dictionary<long, List<int>> grid = new Dictionary<long, List<int>>();
        private float tolSq = NodeSnapTol * NodeSnapTol;


        public nodelist_store()
        {
            // (Re)Initialize the data
            nodeMap = new Dictionary<int, Vector2>();
            nodeCount = 0;

            InitializeShader();
            InitializeBuffers();

            node_labels = new label_list_store();

        }



        public void add_node(Vector2 t_nodePosition)
        {

            (int cx, int cy) = CellOf(t_nodePosition);


            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    long key1 = KeyOf(cx + dx, cy + dy);

                    if (!grid.TryGetValue(key1, out List<int> bucket))
                    {
                        continue;
                    }
                        
                    foreach (int idx in bucket)
                    {
                        if (Vector2.DistanceSquared(nodeMap[idx], t_nodePosition) < tolSq)
                        {
                            // Node already exists, do not add
                            return; 
                        }
                    }
                }
            }



            // Add the node to the nodeMap
            int newIdx = nodeCount; // Increment index for new node
            nodeMap[newIdx] = t_nodePosition;
            nodeCount++;

            long key = KeyOf(cx, cy);

            if (!grid.TryGetValue(key, out List<int> b))
            {
                grid[key] = b = new List<int>(2);
            }
                
            b.Add(newIdx);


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

            //__________________________________________________________________________________________________________________
            float font_size = 14.0f;

            float font_scale = gvariables_static.geom_size * 0.01f * (font_size / 12.0f) * 0.025f;
            float pointSize = gvariables_static.geom_size * gvariables_static.PointSize * 0.5f;

            //______________________________________________________________
            // Create the node id labels
            node_labels.clear_labels();

            foreach (var node in nodeMap)
            {
                string labelText = node.Key.ToString();
                Vector2 labelPosition = node.Value + new Vector2(pointSize + 2.0f * labelText.Length * font_scale,
                    pointSize); // Offset the label position
                Vector3 labelColor = gvariables_static.ColorUtils.get_PtColor();

                node_labels.add_label(node.Key, labelText, labelPosition, labelColor);
            }

            node_labels.update_buffer(gvariables_static.geom_size);

        }


        public void clear_nodes()
        {
            // Clear the nodeMap and reset nodeCount
            nodeMap.Clear();
            nodeCount = 0;

            // Clear the buffers
            _nodeIBO.ClearIndexBuffer();
            _nodeVBO.ClearVertexBuffer();


            node_labels.clear_labels();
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


            //__________________________________________________________________________________________________________________
            node_labels.update_openTK_uniforms(uMVP, zoomscale, gvariables_static.geom_transparency);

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


            node_labels.paint_static_labels();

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
            float pointSize = gvariables_static.geom_size * gvariables_static.PointSize * 0.5f;


            foreach (Vector2 nodePt in nodeMap.Values)
            {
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




        // Object selection 
        #region "Object Selection"

        public void add_selected_nodes(Vector2 corner_pt1, Vector2 corner_pt2, bool IsRemove)
        {
            bool is_selection_changed = false;
            List<int> t_selected_node_ids = new List<int>();

            foreach (var node in nodeMap)
            {
                bool isNodeSelected = false;

                if (gvariables_static.is_RectangleSelection)
                {
                    // Check if the node is within the selection rectangle
                    isNodeSelected = gvariables_static.isPointSelected(corner_pt1, corner_pt2, node.Value);
                }
                else
                {
                    // Check if the node is within the selection circle
                    isNodeSelected = gvariables_static.isPointSelected(corner_pt1, corner_pt2, node.Value);
                }


                // Check if the node is within the selection rectangle
                if (isNodeSelected)
                {
                    t_selected_node_ids.Add(node.Key);
                }
            }


            if (IsRemove == false)
            {
                // Add to the selected node list
                int initialCount = selected_node_ids.Count;
                this.selected_node_ids.UnionWith(t_selected_node_ids);
                is_selection_changed = this.selected_node_ids.Count != initialCount;
            }
            else
            {
                // Remove from the selected node list
                int initialCount = selected_node_ids.Count;
                this.selected_node_ids.ExceptWith(t_selected_node_ids);
                is_selection_changed = this.selected_node_ids.Count != initialCount;
            }


            if (is_selection_changed)
            {
                // Update the selected node index buffer
                List<int> selected_node_indices = new List<int>();

                int t_id = 0;
                foreach (var node in nodeMap)
                {
                    bool isSelected = selected_node_ids.Contains(node.Key);
                    get_selectednode_index_buffer(node.Value, isSelected, ref selected_node_indices, ref t_id);
                }

                // Update the selected node index buffer
                _selectednodeIBO.ClearIndexBuffer();
                _selectednodeIBO.AppendIndexBuffer(selected_node_indices.ToArray());
            }

        }


        private void get_selectednode_index_buffer(Vector2 node, bool isSelected, ref List<int> selected_node_indices, ref int t_id)
        {
            if (isSelected == true)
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



        public void clear_selected_nodes()
        {
            selected_node_ids.Clear();

            // Clear the selected node index buffer
            _selectednodeIBO.ClearIndexBuffer();
        }


        #endregion



    }
}
