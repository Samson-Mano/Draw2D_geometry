using dxf_to_surface_ver2.src.events_handler;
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
using Cutear;
using dxf_to_surface_ver2.src.global_variables;


namespace dxf_to_surface_ver2.src.model_store.drawing_objects
{

    public class DrawingSurfaceStore
    {
        public int SurfaceId { get; set; } = -1;  // unique identifier for the surface
        public List<Vector2> SurfaceOuterVertices { get; set; } = new List<Vector2>();  // list of vertices defining the surface

        public List<List<Vector2>> SurfaceInnerVertices { get; set; } = new List<List<Vector2>>();  // list of lists of vertices defining holes in the surface>


        // Used for the triangulation of the surface
        public Dictionary<int, Vector2> TriangulationVertices { get; set; } = new Dictionary<int, Vector2>();  // vertices used for triangulation

        public List<int> TriangulationIndices { get; set; } = new List<int>();  // indices used for triangulation

    }


    public class DrawingSurfaceListStore
    {
        public Dictionary<int, DrawingSurfaceStore> SurfaceList { get; set; } = new Dictionary<int, DrawingSurfaceStore>();

        public int SurfaceCount { get { return SurfaceList.Count; } }


        // Rendering resources
        private VertexArray _surfaceVAO;
        private VertexBuffer _surfaceVBO;
        private IndexBuffer _surfaceIBO;
        private IndexBuffer _selectedsurfacesIBO; // Index buffer for selected surfaces


        //private VertexArray _boundaryVAO;
        //private VertexBuffer _boundaryVBO;
        //private IndexBuffer _boundaryIBO;



        const float FACE_TRANSPARENCY_SCALE = 0.6f; // Transparency for the region face color
        const int COLOR_OFFSET = 20; // Offset for color in the shader

        private Shader _surfaceShader;

        // private Shader _boundaryShader;

        public HashSet<int> selectedSurfaceIds = new HashSet<int>();



        public DrawingSurfaceListStore()
        {
            SurfaceList = new Dictionary<int, DrawingSurfaceStore>();

            // Initialize rendering resources
            InitializeShader();
            InitializeBuffers();
        }


        private void InitializeShader()
        {
            // Initialize the shader
            _surfaceShader = new Shader(ShaderLibrary.get_vertex_shader(ShaderLibrary.ShaderType.RegionShader),
                     ShaderLibrary.get_fragment_shader(ShaderLibrary.ShaderType.RegionShader));


            //_boundaryShader = new Shader(ShaderLibrary.get_vertex_shader(ShaderLibrary.ShaderType.LineShader),
            //            ShaderLibrary.get_fragment_shader(ShaderLibrary.ShaderType.LineShader));

        }


        private void InitializeBuffers()
        {
            // Initialize the VAO, VBO, and IBO
            _surfaceVAO = new VertexArray();
            _surfaceVBO = new VertexBuffer(10);
            _surfaceIBO = new IndexBuffer(10);
            _selectedsurfacesIBO = new IndexBuffer(10); // Initialize the index buffer for selected surfaces

            var surfaceLayout = new VertexBufferLayout();
            surfaceLayout.AddFloat(2);  // Surface vertex position (x, y)
            surfaceLayout.AddFloat(3);  // Surface vertex color (r, g, b)

            _surfaceVAO.Add_vertexBuffer(_surfaceVBO, surfaceLayout);


            //_boundaryVAO = new VertexArray();
            //_boundaryVBO = new VertexBuffer(10);
            //_boundaryIBO = new IndexBuffer(10);

            //var boundaryLayout = new VertexBufferLayout();
            //boundaryLayout.AddFloat(2);  // Boundary vertex position (x, y)

            //_boundaryVAO.Add_vertexBuffer(_boundaryVBO, boundaryLayout);

        }



        public void AddSurface(int surfaceId, List<Vector2> outerVertices, List<List<Vector2>> innerVertices)
        {

            List<Vector2> outerRing = outerVertices;
            List<List<Vector2>> innerRings = innerVertices;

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


            // Perform triangulation using Earcut
            List<int> triangulationIndices = new List<int>();
            triangulationIndices = Cutear.Cutear.Tessellate(flattenedVertices, holeIndices.ToArray(), 2);


            // Find the indices required for triangulation
            HashSet<int> uniqueIndices = new HashSet<int>(triangulationIndices);
            uniqueIndices.OrderBy(i => i); // Sort the indices in ascending order

            //____________________________________________________________________________________________
            // Form the triangles from the indices and store them in _triangulationVertices
            Dictionary<int, Vector2> triangulationVertices = new Dictionary<int, Vector2>();


            Dictionary<int, int> indices_to_orderedid = new Dictionary<int, int>();
            int k = 0;
            foreach (int idx in uniqueIndices)
            {
                triangulationVertices[k] = verticesForTriangulation[idx];
                indices_to_orderedid[idx] = k; // Map the original index to the ordered index

                k++;
            }


            // Update the triangulation indices to refer to the ordered indices
            for (k = 0; k < triangulationIndices.Count; k++)
            {
                int idx = triangulationIndices[k];
                int orderedId = indices_to_orderedid[idx];
                triangulationIndices[k] = orderedId;
            }




            DrawingSurfaceStore newSurface = new DrawingSurfaceStore
            {
                SurfaceId = surfaceId,
                SurfaceOuterVertices = outerVertices,
                SurfaceInnerVertices = innerVertices,
                TriangulationVertices = triangulationVertices,
                TriangulationIndices = triangulationIndices,
            };

            SurfaceList.Add(surfaceId, newSurface);
        }


        public void update_openTK_uniforms(drawing_events graphic_events_control)
        {
            Matrix4 uMVP = graphic_events_control.projectionMatrix *
                            graphic_events_control.viewMatrix *
                            graphic_events_control.modelMatrix;

            float zoomscale = (float)graphic_events_control.zoom_val;


            // Update the openGl uniform matrices
            _surfaceShader.SetMatrix4("uMVP", uMVP);

            // _boundaryShader.SetMatrix4("uMVP", uMVP);

        }


        public void PaintSurfaces()
        {
            // Bind the shader and set uniforms
            _surfaceShader.Bind();
            _surfaceVAO.Bind();
            _surfaceIBO.Bind();


            _surfaceShader.SetFloat("isSelected", 0.0f); // Set the uniform to indicate selected surfaces
            _surfaceShader.SetFloat("vertexTransparency", FACE_TRANSPARENCY_SCALE); // Set the uniform for transparency

            // Draw the surfaces as triangles
            GL.DrawElements(PrimitiveType.Triangles, _surfaceIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _surfaceShader.UnBind();
            _surfaceVAO.UnBind();
            _surfaceIBO.UnBind();


            PaintSelectedSurfaces();

            // PaintSelectedSurfacesBoundaries();
        }


        private void PaintSelectedSurfaces()
        {
            if (selectedSurfaceIds.Count == 0)
                return;

            // Bind the shader and set uniforms
            _surfaceShader.Bind();
            _surfaceVAO.Bind();
            _selectedsurfacesIBO.Bind();

            _surfaceShader.SetFloat("isSelected", 1.0f); // Set the uniform to indicate selected surfaces
            _surfaceShader.SetFloat("vertexTransparency", 1.0f); // Set the uniform for transparency

            // Draw the selected surfaces as triangles
            GL.DrawElements(PrimitiveType.Triangles, _selectedsurfacesIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _surfaceShader.UnBind();
            _surfaceVAO.UnBind();
            _selectedsurfacesIBO.UnBind();
        }


        /*
        private void PaintSelectedSurfacesBoundaries()
        {
            if (selectedSurfaceIds.Count == 0)
                return;

            // Bind the shader and set uniforms
            _boundaryShader.Bind();
            _boundaryVAO.Bind();
            _boundaryIBO.Bind();

            Vector3 BndryLineColor = gvariables_static.ColorUtils.get_LineColor(); // Get the color for the selected surfaces (you can customize this)

            _boundaryShader.SetVector4("lineVertexColor", new Vector4(BndryLineColor.X, BndryLineColor.Y, BndryLineColor.Z, 1.0f)); // Set the color for the inner boundaries

            // Draw the selected surfaces' inner boundaries as lines
            GL.DrawElements(PrimitiveType.Lines, _boundaryIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _boundaryShader.UnBind();
            _boundaryVAO.UnBind();
            _boundaryIBO.UnBind();
        }
        */



        public void UpdateBuffers()
        {
            // Set the buffer for index
            List<int> tri_indices = new List<int>();

            // Set the buffer for vertex
            List<float> tri_vertices = new List<float>();

            int IndexOffset = 0;
            foreach (var surface in SurfaceList.Values)
            {
                int surfaceId = surface.SurfaceId;

                for (int i = 0; i < surface.TriangulationVertices.Count; i++)
                {
                    Vector2 vertex = surface.TriangulationVertices[i];

                    // Vertex position
                    tri_vertices.Add(vertex.X);
                    tri_vertices.Add(vertex.Y);

                    // Surface Color based on surface ID (for visualization)
                    System.Drawing.Color surfaceClr = gvariables_static.ColorUtils.GetRandomColor(surfaceId + COLOR_OFFSET);
                    Vector3 surfaceColor = new Vector3(surfaceClr.R / 255.0f, surfaceClr.G / 255.0f, surfaceClr.B / 255.0f);

                    tri_vertices.Add(surfaceColor.X);
                    tri_vertices.Add(surfaceColor.Y);
                    tri_vertices.Add(surfaceColor.Z);

                }


                for (int i = 0; i < surface.TriangulationIndices.Count; i++)
                {
                    int idx = surface.TriangulationIndices[i];
                    tri_indices.Add(idx + IndexOffset);
                }

                IndexOffset += surface.TriangulationVertices.Count;
            }


            // Update the index buffer
            _surfaceIBO.ClearIndexBuffer();
            _surfaceIBO.AppendIndexBuffer(tri_indices.ToArray());

            // Update the vertex buffer
            _surfaceVBO.ClearVertexBuffer();
            _surfaceVBO.AppendVertexBuffer(tri_vertices.ToArray());

        }


        public void UpdateSelectedSurfaceBuffers()
        {
            // Set the buffer for index
            List<int> selected_surface_indices = new List<int>();
            int IndexOffset = 0;

            foreach (int surfaceId in SurfaceList.Keys)
            {
                bool IsSelected = this.selectedSurfaceIds.Contains(surfaceId);
                get_selected_surface_buffers(IsSelected, surfaceId, ref selected_surface_indices, ref IndexOffset);
            }


            // Update the index buffer for selected surfaces
            _selectedsurfacesIBO.ClearIndexBuffer();
            _selectedsurfacesIBO.AppendIndexBuffer(selected_surface_indices.ToArray());

            //___________________________________________________________________________________________
            // Update the boundary buffer for the inner boundaries of selected surfaces
            // UpdateSelectedSurfaceBoundaryBuffers();

        }



        #region "Unused Function: UpdateSelectedSurfaceBoundaryBuffers"
        /*
         * NOT USED: This function is not used in the current implementation, but it can be useful for future enhancements or debugging purposes.
        private void UpdateSelectedSurfaceBoundaryBuffers()
        {
            // Set the buffer for index
            List<float> boundary_vertices = new List<float>();
            List<int> boundary_indices = new List<int>();
            int t_id = 0;



            float BoundaryOffset = gvariables_static.LineThickness * 5.0f;
            float line_thickness = gvariables_static.geom_size * BoundaryOffset * 0.5f;


            Vector2 prevstartPt = new Vector2(0, 0);
            Vector2 startPt = new Vector2(0, 0);
            Vector2 endPt = new Vector2(0, 0);
            Vector2 nextendPt = new Vector2(0, 0);

            foreach (int surfaceId in SurfaceList.Keys)
            {
                bool IsSelected = this.selectedSurfaceIds.Contains(surfaceId);

                if (!IsSelected)
                    continue;

                // Get the selected surface
                DrawingSurfaceStore surface = SurfaceList[surfaceId];

                List<Vector2> SurfaceOuterVertices = surface.SurfaceOuterVertices;

                prevstartPt = SurfaceOuterVertices[SurfaceOuterVertices.Count - 1];
                startPt = SurfaceOuterVertices[0];

                for (int i = 1; i < SurfaceOuterVertices.Count + 1; i++)
                {
                    // Outer vertices are connected in counter clockwise (CCW) direction
                    endPt = SurfaceOuterVertices[i % SurfaceOuterVertices.Count];
                    nextendPt = SurfaceOuterVertices[(i + 1) % SurfaceOuterVertices.Count];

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

                    // CCW direction for outer vertices, so we use Top Right (tr) and Top Left (tl) for the line segment's top edge
                    boundary_vertices.Add(tr.X);
                    boundary_vertices.Add(tr.Y);
                    boundary_vertices.Add(tl.X);
                    boundary_vertices.Add(tl.Y);

                    // Add the indices for the line segment's bottom edge
                    boundary_indices.Add((t_id * 2) + 0); // Bottom-right
                    boundary_indices.Add((t_id * 2) + 1); // Bottom-left

                    // Increment the index for the next segment
                    t_id++;

                    // Update the previous start point for the next segment
                    prevstartPt = startPt;
                    startPt = endPt;
                }

                List<List<Vector2>> SurfaceInnerVertices = surface.SurfaceInnerVertices;

                foreach (List<Vector2> innerRingVertices in SurfaceInnerVertices)
                {
                    prevstartPt = innerRingVertices[innerRingVertices.Count - 1];
                    startPt = innerRingVertices[0];

                    for (int i = 1; i < innerRingVertices.Count; i++)
                    {
                        // Inner vertices are connected in clockwise (CW) direction
                        endPt = innerRingVertices[i];
                        nextendPt = innerRingVertices[(i + 1) % innerRingVertices.Count];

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

                        // CW direction for inner vertices, so we use Top Left (tl) and Top Right (tr) for the line segment's top edge
                        boundary_vertices.Add(bl.X);
                        boundary_vertices.Add(bl.Y);
                        boundary_vertices.Add(br.X);
                        boundary_vertices.Add(br.Y);

                        // Add the indices for the line segment's bottom edge
                        boundary_indices.Add((t_id * 2) + 0); // Top-right
                        boundary_indices.Add((t_id * 2) + 1); // Top-left

                        // Increment the index for the next segment
                        t_id++;

                        // Update the previous start point for the next segment
                        prevstartPt = startPt;
                        startPt = endPt;

                    }
                }
                // End of Selected Surface processing
            }

            // Update the boundary vertex buffer
            // Update the index buffer
            _boundaryIBO.ClearIndexBuffer();
            _boundaryIBO.AppendIndexBuffer(boundary_indices.ToArray());

            // Update the vertex buffer
            _boundaryVBO.ClearVertexBuffer();
            _boundaryVBO.AppendVertexBuffer(boundary_vertices.ToArray());

        }
        */
        #endregion



        private void get_selected_surface_buffers(bool IsSelected, int surfaceId,
            ref List<int> selected_surface_indices, ref int IndexOffset)
        {


            DrawingSurfaceStore surface = SurfaceList[surfaceId];

            if (IsSelected)
            {
                for (int i = 0; i < surface.TriangulationIndices.Count; i++)
                {
                    int idx = surface.TriangulationIndices[i];
                    selected_surface_indices.Add(idx + IndexOffset);
                }
            }

            IndexOffset += surface.TriangulationVertices.Count;


        }






    }
}
