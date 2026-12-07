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
using static System.Windows.Forms.LinkLabel;


namespace dxf_to_surface.src.model_store.drawing_objects
{

    public class line_store
    {
        public int line_id;

        public Vector2 lineStartPt;
        public Vector2 lineEndPt;


        public Vector2 GetLinePoint(double t)
        {
            // Linear interpolation between start and end points
            double x = lineStartPt.X + (lineEndPt.X - lineStartPt.X) * t;
            double y = lineStartPt.Y + (lineEndPt.Y - lineStartPt.Y) * t;
            return new Vector2((float)x, (float)y);

        }
        
        public Vector2 GetLineDerivative()
        {
            // Get the derivative (tangent vector) of the line, which is constant along the line
            Vector2 tangent = lineEndPt - lineStartPt;
            float length = tangent.Length;
            return length < 1e-12 ? new Vector2(0, 0) : tangent / length;
        }

    }



    public class linelist_store
    {

        public Dictionary<int, line_store> lineMap { get; } = new Dictionary<int, line_store>();
        private int lineCount = 0;

        // Rendering resources
        private VertexArray _lineVAO;
        private VertexBuffer _lineVBO;
        private IndexBuffer _lineIBO;

        private IndexBuffer _selectedlineIBO;

        private Shader _lineShader;


        private Vector4 lineVertexColor = new Vector4(1.0f, 1.0f, 1.0f, 1.0f);

        private Vector4 selectedLineVertexColor = new Vector4(1.0f, 0.0f, 0.0f, 1.0f);


        public HashSet<int> selected_line_ids { get; } = new HashSet<int>();

        public linelist_store()
        {
            // (Re)Initialize the data
            lineMap = new Dictionary<int, line_store>();
            lineCount = 0;

            InitializeShader();
            InitializeBuffers();

        }


        public void add_line(int t_line_id, Vector2 t_lineStartPt, Vector2 t_lineEndPt)
        {
            // Add the line to the lineMap
            line_store temp_line = new line_store
            {
                line_id = t_line_id,
                lineStartPt = t_lineStartPt,
                lineEndPt = t_lineEndPt
            };

            lineMap[temp_line.line_id] = temp_line;
            lineCount++;

            // Update the vertex buffer and index buffer
           // UpdateBuffers();
        }


        public void remove_line(int t_line_id)
        {
            // Remove the line from the lineMap
            if (lineMap.ContainsKey(t_line_id))
            {
                lineMap.Remove(t_line_id);
                lineCount--;

                // Update the vertex buffer and index buffer
               // UpdateBuffers();
            }
        }



        private void InitializeShader()
        {
            // Create Shader
            _lineShader = new Shader(ShaderLibrary.get_vertex_shader(ShaderLibrary.ShaderType.Draw3DLineShader),
                ShaderLibrary.get_fragment_shader(ShaderLibrary.ShaderType.Draw3DLineShader));

        }


        private void InitializeBuffers()
        {
            // Label buffer
            _lineVAO = new VertexArray();
            _lineVBO = new VertexBuffer(10);
            _lineIBO = new IndexBuffer(10);
            _selectedlineIBO = new IndexBuffer(10);

            var lineLayout = new VertexBufferLayout();
            lineLayout.AddFloat(2);  // Line vertex position (x, y)
            lineLayout.AddFloat(2);  // Line texture coordinates (u, v)

            _lineVAO.Add_vertexBuffer(_lineVBO, lineLayout);

        }


        public void UpdateBuffers()
        {

            // Set the buffer for index
            List<int> line_indices = new List<int>();

            // Define the vertex buffer size for a character
            List<float> line_vertices = new List<float>();

            get_line_buffers(ref line_vertices, ref line_indices);


            // Update the index buffer
            _lineIBO.ClearIndexBuffer();
            _lineIBO.AppendIndexBuffer(line_indices.ToArray());

            // Update the vertex buffer
            _lineVBO.ClearVertexBuffer();
            _lineVBO.AppendVertexBuffer(line_vertices.ToArray());

        }


        public void clear_lines()
        {
            // Clear the lineMap and reset lineCount
            lineMap.Clear();
            lineCount = 0;

            // Clear the buffers
            _lineIBO.ClearIndexBuffer();
            _lineVBO.ClearVertexBuffer();

        }


        public void update_openTK_uniforms(drawing_events graphic_events_control)
        {
            Matrix4 uMVP = graphic_events_control.projectionMatrix *
                            graphic_events_control.viewMatrix *
                            graphic_events_control.modelMatrix;

            float zoomscale = (float)graphic_events_control.zoom_val;


            // Update the openGl uniform matrices
            _lineShader.SetMatrix4("uMVP", uMVP);

            Vector3 lineColor = gvariables_static.ColorUtils.get_LineColor();
            this.lineVertexColor = new Vector4(lineColor.X, lineColor.Y, lineColor.Z, gvariables_static.geom_transparency);

            Vector3 selectedlineColor = gvariables_static.ColorUtils.get_SelectionPtColor();
            this.selectedLineVertexColor = new Vector4(selectedlineColor.X, selectedlineColor.Y, selectedlineColor.Z, 
                gvariables_static.geom_transparency);

            _lineShader.SetVector4("vertexColor", lineVertexColor);
            _lineShader.SetVector4("uSelectionColor", selectedLineVertexColor);

        }


        public void paint_lines()
        {

            // Bind the shader
            _lineShader.Bind();
            _lineVAO.Bind();
            _lineIBO.Bind();

            _lineShader.SetFloat("isSelected", 0.0f);

            // Draw the lines as quads (two triangles per line)
            GL.DrawElements(PrimitiveType.Triangles, _lineIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _lineShader.UnBind();
            _lineVAO.UnBind();
            _lineIBO.UnBind();

            // Paint the selected lines last so that they are on top of the other lines
            paint_selected_lines();


        }


        private void paint_selected_lines()
        {
            if(selected_line_ids.Count == 0)
                return;

            // Paint the selected lines first
            _lineShader.Bind();
            _lineVAO.Bind();
            _selectedlineIBO.Bind();

            _lineShader.SetFloat("isSelected", 1.0f);

            // Draw the selected lines
            GL.DrawElements(PrimitiveType.Triangles, _selectedlineIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _lineShader.UnBind();
            _lineVAO.UnBind();
            _selectedlineIBO.UnBind();
        }


        private void get_line_buffers(ref List<float> line_vertices, ref List<int> line_indices)
        {
            int t_id = 0;
            float line_thickness = gvariables_static.geom_size * gvariables_static.LineThickness * 0.5f;

            foreach (line_store line in lineMap.Values)
            {
                // Get the start and end points of the line
                Vector2 startPt = line.lineStartPt;
                Vector2 endPt = line.lineEndPt;

                // 1. Coumpute the direction vector of the line
                Vector2 direction = endPt - startPt;
                Vector2 normalizedDir = direction.Normalized();

                // 2. Compute the perpendicular vector to the line
                Vector2 perpendicular = new Vector2(-normalizedDir.Y, normalizedDir.X);

                // 3. Offset the distance (half distance) along the perpendicular vector to create a "thick" line
                Vector2 offset = perpendicular * line_thickness;

                // 4. Generate hte 4 corner points of our thick line quad container
                Vector2 tl = startPt + offset; // Top-left corner
                Vector2 bl = startPt - offset; // Bottom-left corner
                Vector2 tr = endPt + offset; // Top-right corner
                Vector2 br = endPt - offset; // Bottom-right corner

                // 5. Add the vertices to the vertex buffer
                float[] quadVertices = new float[]
                {
                    tl.X, tl.Y, 0.0f, 1.0f, // Top-left
                    bl.X, bl.Y, 0.0f, -1.0f, // Bottom-left
                    tr.X, tr.Y, 1.0f, 1.0f, // Top-right
                    br.X, br.Y, 1.0f, -1.0f // Bottom-right 
                };

                line_vertices.AddRange(quadVertices);


                // 6. Add the indices for the quad (two triangles)
                int[] quadIndices = new int[]
                {
                    (t_id * 4) + 0, (t_id * 4) + 1, (t_id * 4) + 2, // First triangle
                    (t_id * 4) + 2, (t_id * 4) + 1, (t_id * 4) + 3 // Second triangle
                };
                
                line_indices.AddRange(quadIndices);

                t_id++;

            }
        }   


        public void getModelScalingPoints(ref List<Vector2> scalingPoints)
        {
            foreach (var line in lineMap.Values)
            {
                scalingPoints.Add(line.lineStartPt);
                scalingPoints.Add(line.lineEndPt);
            }
        }


        // Object selection 
        #region "Object Selection"

        public void add_selected_lines(Vector2 corner_pt1, Vector2 corner_pt2, bool IsRemove)
        {
            bool is_selection_changed = false;
            List<int> t_selected_line_ids = new List<int>();

            foreach (var line in lineMap.Values)
            {
                bool isLineSelected = false;

                if (gvariables_static.is_RectangleSelection)
                {
                    // Check if the line is within the selection rectangle
                    isLineSelected = gvariables_static.isEdgeIntersectRectangle(corner_pt1, corner_pt2, line.lineStartPt, line.lineEndPt);
                }
                else
                {
                    // Check if the line is within the selection circle
                    isLineSelected = gvariables_static.isEdgeIntersectCircle(corner_pt1, corner_pt2, line.lineStartPt, line.lineEndPt);
                }


                // Check if the line is within the selection rectangle
                if (isLineSelected)
                {
                   t_selected_line_ids.Add(line.line_id);
                }
            }


            if (IsRemove == false)
            {
                // Add to the selected line list
                int initialCount = selected_line_ids.Count;
                this.selected_line_ids.UnionWith(t_selected_line_ids);
                is_selection_changed = this.selected_line_ids.Count != initialCount;
            }
            else
            {
                // Remove from the selected line list
                int initialCount = selected_line_ids.Count;
                this.selected_line_ids.ExceptWith(t_selected_line_ids);
                is_selection_changed = this.selected_line_ids.Count != initialCount;
            }
            

            if(is_selection_changed)
            {
                // Update the selected line index buffer
                List<int> selected_line_indices = new List<int>();

                int t_id = 0;
                foreach (var line in lineMap)
                {
                    bool isSelected = selected_line_ids.Contains(line.Key);
                    get_selectedline_index_buffer(line.Value, isSelected, ref selected_line_indices, ref t_id);
                }

                // Update the selected line index buffer
                _selectedlineIBO.ClearIndexBuffer();
                _selectedlineIBO.AppendIndexBuffer(selected_line_indices.ToArray());
            }

        }


        private void get_selectedline_index_buffer(line_store line, bool isSelected, ref List<int> selected_line_indices, ref int t_id)
        {
            if (isSelected == true)
            {
                int[] quadIndices = new int[]
                    {
                    (t_id * 4) + 0, (t_id * 4) + 1, (t_id * 4) + 2, // First triangle
                    (t_id * 4) + 2, (t_id * 4) + 1, (t_id * 4) + 3 // Second triangle
                    };

                selected_line_indices.AddRange(quadIndices);

            }

            t_id++;

        }



        public void clear_selected_lines()
        {
            selected_line_ids.Clear();

            // Clear the selected line index buffer
            _selectedlineIBO.ClearIndexBuffer();
        }


        #endregion

    }
}
