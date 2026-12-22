using dxf_to_surface.src.events_handler;
using dxf_to_surface.src.global_variables;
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



namespace dxf_to_surface.src.model_store.drawing_objects
{




    public class earcutregion_store
    {
        // Earcut triangulation of a region
        private Dictionary<int, Vector2> _triangulationVertices = new Dictionary<int, Vector2>();
        private List<int> _triangulationIndices = new List<int>();


        public int regionId;

        public List<Vector2> outerVertices; // CCW, defines the region

        public List<List<Vector2>> innerVertices; // CW, each is a hole


        // Rendering resources
        private VertexArray _regionVAO;
        private VertexBuffer _regionVBO;
        private IndexBuffer _regionIBO;


        private VertexArray _boundaryVAO;
        private VertexBuffer _boundaryVBO;
        private IndexBuffer _boundaryIBO;




        const float FACE_TRANSPARENCY_SCALE = 0.6f; // Transparency for the region face color
        const int COLOR_OFFSET = 20; // Offset for color in the shader

        private Shader _regionShader;

        public bool IsSelected { get; set; } = false; // Flag to indicate if the region is selected for rendering


        public earcutregion_store()
        {
            // Initialize the lists for outer and inner vertices
            outerVertices = new List<Vector2>();
            innerVertices = new List<List<Vector2>>();


            InitializeShader();
            InitializeBuffers();

        }


        public void add_region(int regionId, List<Vector2> outerRing, List<List<Vector2>> innerRings)
        {
            this.regionId = regionId;

            // Add the outer ring vertices
            outerVertices.AddRange(outerRing);

            // Add the inner ring vertices
            foreach (var innerRing in innerRings)
            {
                innerVertices.Add(innerRing);
            }

            // Perform triangulation using the Earcut algorithm
            // Make the vertices list for triangulation

            List<Vector2> verticesForTriangulation = new List<Vector2>(outerRing);
            List<int> holeIndices = new List<int>();

            foreach (var innerRing in innerRings)
            {
                holeIndices.Add(verticesForTriangulation.Count);
                verticesForTriangulation.AddRange(innerRing);
            }


            // Flatten all vertices into a double array: outer ring first, then each hole
            double[] flattenedVertices = new double[verticesForTriangulation.Count * 2];

            for (int i = 0; i < verticesForTriangulation.Count; i++)
            {
                flattenedVertices[(i * 2) + 0] = verticesForTriangulation[i].X;
                flattenedVertices[(i * 2) + 1] = verticesForTriangulation[i].Y;
            }

            // holeIndices marks the starting vertex index of each hole in the point array
            _triangulationIndices = new List<int>();
            _triangulationIndices = Earcut.earcut(flattenedVertices, holeIndices.ToArray(), 2);
            // Every 3 indices form a triangle


            // Find the indices required for triangulation
            HashSet<int> uniqueIndices = new HashSet<int>(_triangulationIndices);
            uniqueIndices.OrderBy(i => i); // Sort the indices in ascending order


            //____________________________________________________________________________________________
            // Form the triangles from the indices and store them in _triangulationVertices

            Dictionary<int, int> indices_to_orderedid = new Dictionary<int, int>();
            int k = 0;
            foreach (int idx in uniqueIndices)
            {
                _triangulationVertices[k] = verticesForTriangulation[idx];
                indices_to_orderedid[idx] = k; // Map the original index to the ordered index

                k++;
            }


            // Update the triangulation indices to refer to the ordered indices
            for (k = 0; k < _triangulationIndices.Count; k++)
            {
                int idx = _triangulationIndices[k];
                int orderedId = indices_to_orderedid[idx];
                _triangulationIndices[k] = orderedId;
            }


            // Update the buffers for rendering
            UpdateBuffers();

        }



        private void InitializeShader()
        {
            // Create Shader
            _regionShader = new Shader(ShaderLibrary.get_vertex_shader(ShaderLibrary.ShaderType.RegionShader),
                ShaderLibrary.get_fragment_shader(ShaderLibrary.ShaderType.RegionShader));

        }


        private void InitializeBuffers()
        {
            // Region buffer
            _regionVAO = new VertexArray();
            _regionVBO = new VertexBuffer(10);
            _regionIBO = new IndexBuffer(10);

            var regionLayout = new VertexBufferLayout();
            regionLayout.AddFloat(2);  // Region vertex position (x, y)

            _regionVAO.Add_vertexBuffer(_regionVBO, regionLayout);

            // Boundary buffer
            _boundaryVAO = new VertexArray();
            _boundaryVBO = new VertexBuffer(10);
            _boundaryIBO = new IndexBuffer(10);

            var boundaryLayout = new VertexBufferLayout();
            boundaryLayout.AddFloat(2);  // Boundary vertex position (x, y)

            _boundaryVAO.Add_vertexBuffer(_boundaryVBO, boundaryLayout);

        }


        public void paint_region()
        {

            // Bind the shader
            _regionShader.Bind();
            _regionVAO.Bind();
            _regionIBO.Bind();

            if(IsSelected == false)
            {
                System.Drawing.Color faceColor = gvariables_static.ColorUtils.GetRandomColor(this.regionId + COLOR_OFFSET);
                Vector4 faceVertexColor = new Vector4(faceColor.R/ 255.0f, faceColor.G/ 255.0f, faceColor.B/ 255.0f
                    , gvariables_static.geom_transparency * FACE_TRANSPARENCY_SCALE);

                _regionShader.SetVector4("vertexColor", faceVertexColor);
                _regionShader.SetFloat("IsSelected", 0.0f); // Not selected
            }
            else
            {
                Vector3 selectedColor = gvariables_static.ColorUtils.get_SelectionPtColor();

                Vector4 faceSelectedVertexColor = new Vector4(selectedColor.X, selectedColor.Y, selectedColor.Z, 
                    gvariables_static.geom_transparency * 1.0f);

                _regionShader.SetVector4("vertexColor", faceSelectedVertexColor);
                _regionShader.SetFloat("IsSelected", 1.0f); // Selected

            }

            // Draw the regions as triangles
            GL.DrawElements(PrimitiveType.Triangles, _regionIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _regionShader.UnBind();
            _regionVAO.UnBind();
            _regionIBO.UnBind();

            
        }

        public void paint_selected_region_boundary()
        {
            // Paint the boundary of the selected region
            if (IsSelected == false)
                return;


            // Bind the shader
            _regionShader.Bind();
            _boundaryVAO.Bind();
            _boundaryIBO.Bind();

            // Vector3 selectedColor = gvariables_static.ColorUtils.get_SelectionPtColor();
            System.Drawing.Color sysColor = System.Drawing.Color.White;
            Vector3 selectedColor = new Vector3(sysColor.R / 255.0f, sysColor.G / 255.0f, sysColor.B / 255.0f);
            Vector4 boundarySelectedVertexColor = new Vector4(selectedColor.X, selectedColor.Y, selectedColor.Z,
                   gvariables_static.geom_transparency * 1.0f);

            _regionShader.SetVector4("vertexColor", boundarySelectedVertexColor);
            _regionShader.SetFloat("IsSelected", 1.0f); // Selected

            GL.LineWidth(3.0f); // Set the line width for the boundary
            // Draw the boundary as lines
            GL.DrawElements(PrimitiveType.Lines, _boundaryIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            GL.LineWidth(1.0f); // Reset the line width to default

            _regionShader.UnBind();
            _boundaryVAO.UnBind();
            _boundaryIBO.UnBind();

        }


        public void update_openTK_uniforms(drawing_events graphic_events_control)
        {
            Matrix4 uMVP = graphic_events_control.projectionMatrix *
                            graphic_events_control.viewMatrix *
                            graphic_events_control.modelMatrix;

            float zoomscale = (float)graphic_events_control.zoom_val;


            // Update the openGl uniform matrices
            _regionShader.SetMatrix4("uMVP", uMVP);

            //Vector3 lineColor = gvariables_static.ColorUtils.get_LineColor();
            //this.lineVertexColor = new Vector4(lineColor.X, lineColor.Y, lineColor.Z, gvariables_static.geom_transparency);

            //Vector3 selectedlineColor = gvariables_static.ColorUtils.get_SelectionPtColor();
            //this.selectedLineVertexColor = new Vector4(selectedlineColor.X, selectedlineColor.Y, selectedlineColor.Z,
            //    gvariables_static.geom_transparency);

            //_lineShader.SetVector4("vertexColor", lineVertexColor);
            //_lineShader.SetVector4("uSelectionColor", selectedLineVertexColor);

        }



        private void UpdateBuffers()
        {
            // Set the buffer for index
            List<int> tri_indices = new List<int>(_triangulationIndices);

            // Set the buffer for vertex
            List<float> tri_vertices = new List<float>();

            for (int i = 0; i < _triangulationVertices.Count; i++)
            {
    
                Vector2 vertex = _triangulationVertices[i];
                tri_vertices.Add(vertex.X);
                tri_vertices.Add(vertex.Y);
            }


            // Update the index buffer
            _regionIBO.ClearIndexBuffer();
            _regionIBO.AppendIndexBuffer(tri_indices.ToArray());

            // Update the vertex buffer
            _regionVBO.ClearVertexBuffer();
            _regionVBO.AppendVertexBuffer(tri_vertices.ToArray());

            //___________________________________________________________________________________________
            // Update the boundary buffer for the outer ring

            List<float> boundary_vertices = new List<float>();

            foreach (Vector2 vertex in outerVertices)
            {
                boundary_vertices.Add(vertex.X);
                boundary_vertices.Add(vertex.Y);
            }

            // Add the internal holes to the boundary vertices
            foreach (List<Vector2> hole in innerVertices)
            {
                foreach (Vector2 vertex in hole)
                {
                    boundary_vertices.Add(vertex.X);
                    boundary_vertices.Add(vertex.Y);
                }
            }


            List<int> boundary_indices = new List<int>();

            int td_id = 0;

            for (int i = 0; i < outerVertices.Count; i++)
            {
                boundary_indices.Add(td_id);
                boundary_indices.Add((td_id + 1) % outerVertices.Count);
                td_id++;                    
            }

            // Add the internal holes to the boundary indices
            foreach (List<Vector2> hole in innerVertices)
            {
                int holeStartId = td_id;
                for (int i = 0; i < hole.Count; i++)
                {
                    boundary_indices.Add(td_id);
                    boundary_indices.Add(holeStartId + (i + 1) % hole.Count);
                    td_id++;
                }
            }


            // Update the boundary index buffer
            _boundaryIBO.ClearIndexBuffer();    
            _boundaryIBO.AppendIndexBuffer(boundary_indices.ToArray());

            // Update the boundary vertex buffer
            _boundaryVBO.ClearVertexBuffer();
            _boundaryVBO.AppendVertexBuffer(boundary_vertices.ToArray());

        }




    }
}
