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



namespace dxf_to_surface_ver2.src.model_store.drawing_objects
{

    public class DrwaingSurfaceStore
    {
        public int SurfaceId { get; set; } = -1;  // unique identifier for the surface
        public List<Vector2> SurfaceOuterVertices { get; set; } = new List<Vector2>();  // list of vertices defining the surface

        public List<List<Vector2>> SurfaceInnerVertices { get; set; } = new List<List<Vector2>>();  // list of lists of vertices defining holes in the surface>

    }


    public class DrawingSurfaceListStore
    {
        public Dictionary<int, DrwaingSurfaceStore> SurfaceList { get; set; } = new Dictionary<int, DrwaingSurfaceStore>();

        public int SurfaceCount { get { return SurfaceList.Count; } }



        // Rendering resources
        private VertexArray _surfaceVAO;
        private VertexBuffer _surfaceVBO;
        private IndexBuffer _surfaceIBO;


        private VertexArray _boundaryVAO;
        private VertexBuffer _boundaryVBO;
        private IndexBuffer _boundaryIBO;



        const float FACE_TRANSPARENCY_SCALE = 0.6f; // Transparency for the region face color
        const int COLOR_OFFSET = 20; // Offset for color in the shader

        private Shader _surfaceShader;


        public DrawingSurfaceListStore()
        {
            SurfaceList = new Dictionary<int, DrwaingSurfaceStore>();

            // Initialize rendering resources
            InitializeShader();
            InitializeBuffers();
        }


        private void InitializeShader()
        {
            // Initialize the shader
            _surfaceShader = new Shader(ShaderLibrary.get_vertex_shader(ShaderLibrary.ShaderType.RegionShader),
                     ShaderLibrary.get_fragment_shader(ShaderLibrary.ShaderType.RegionShader));

        }


        private void InitializeBuffers()
        {
            // Initialize the VAO, VBO, and IBO
            _surfaceVAO = new VertexArray();
            _surfaceVBO = new VertexBuffer(10);
            _surfaceIBO = new IndexBuffer(10);

            var surfaceLayout = new VertexBufferLayout();
            surfaceLayout.AddFloat(2);  // Surface vertex position (x, y)

            _surfaceVAO.Add_vertexBuffer(_surfaceVBO, surfaceLayout);


            _boundaryVAO = new VertexArray();
            _boundaryVBO = new VertexBuffer(10);
            _boundaryIBO = new IndexBuffer(10);

            var boundaryLayout = new VertexBufferLayout();
            boundaryLayout.AddFloat(2);  // Boundary vertex position (x, y)

            _boundaryVAO.Add_vertexBuffer(_boundaryVBO, boundaryLayout);

        }



        public void AddSurface(int surfaceId, List<Vector2> outerVertices, List<List<Vector2>> innerVertices)
        {
            DrwaingSurfaceStore newSurface = new DrwaingSurfaceStore
            {
                SurfaceId = surfaceId,
                SurfaceOuterVertices = outerVertices,
                SurfaceInnerVertices = innerVertices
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

        }


        public void PaintSurfaces()
        {
            // Bind the shader and set uniforms
            _surfaceShader.Bind();
            _surfaceVAO.Bind();
            _surfaceIBO.Bind();

            // Draw the surfaces as triangles
            GL.DrawElements(PrimitiveType.Triangles, _surfaceIBO.BufferCount, DrawElementsType.UnsignedInt, 0);

            _surfaceShader.UnBind();
            _surfaceVAO.UnBind();
            _surfaceIBO.UnBind();

        }

        public void UpdateBuffers()
        {





        }



    }
}
