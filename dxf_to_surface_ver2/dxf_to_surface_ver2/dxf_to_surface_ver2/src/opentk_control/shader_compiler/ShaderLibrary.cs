using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface_ver2.src.opentk_control.shader_compiler
{
    public class ShaderLibrary
    {

        public enum ShaderType
        {
            LineShader,
            Draw3DLineShader,
            RegionShader,
            TextShader,

            SelectionShader,
            DrawingAxisShader,
        }


        #region "Line Shaders"

        private static string line_vert_shader()
        {
            return @"

            #version 330 core

            // Pre-computed MVP matrix on CPU for better performance
            uniform mat4 uMVP;           // Model-View-Projection matrix
            uniform vec4 lineVertexColor;
                    
            layout(location = 0) in vec2 aPosition;
                    

            out vec4 vColor;
                    
            void main()
            {
                gl_Position = uMVP * vec4(aPosition, 0.0, 1.0);
                vColor = lineVertexColor;
            }


                    ";

        }




        private static string line_frag_shader()
        {

            return @"

            #version 330 core

            in vec4 vColor;
            out vec4 fColor;
    
            void main()
            {
                // Simple color output without lighting
                fColor = vColor;
            }


                    ";

        }


        private static string draw3dline_vert_shader()
        {
            return @"

            #version 330 core

            uniform mat4 uMVP;           // Model-View-Projection matrix from C#
            uniform vec4 vertexColor;    // Color variable from C#
            uniform float isSelected; // Flag to indicate if the line is selected (1.0 for selected, 0.0 for not selected)

            layout(location = 0) in vec2 aPosition;  // FIX: vec2 matches your 2D vertex components (X, Y)
            layout(location = 1) in vec2 aTexCoord;  // vec2 matches your mapping values (U, V)

            out vec4 vColor;
            out vec2 vTexCoord;          // Passes UV data over to the Fragment Shader
            out float vIsSelected;       // Passes the selection flag to the Fragment Shader

            void main()
            {
                // Convert your vec2 coordinates safely into a 4D homogeneous vector
                gl_Position = uMVP * vec4(aPosition, 0.0, 1.0);
   
                vColor = vertexColor;
                vIsSelected = isSelected;
                vTexCoord = aTexCoord;   // Send the texture mappings down the pipe
            }

";

        }



        private static string draw3dline_frag_shader()
        {
            return @"

            #version 330 core

            in vec4 vColor;
            in vec2 vTexCoord;      // y in [-1, 1] across the line width
            in float vIsSelected;   // 1.0 = selected, 0.0 = not selected

            out vec4 FragColor;

            uniform vec4  uSelectionColor;// e.g. (1.0, 0.6, 0.0, 1.0) orange highlight

            void main()
            {
                float y = vTexCoord.y;

                // 1. Edge clipping / anti-aliasing
                float edgeMask = smoothstep(1.0, 0.95, abs(y));
                if (edgeMask <= 0.0) discard;

                // 2. Fake 3D tube normal
                float nx = 0.0;
                float ny = y;
                float nz = sqrt(max(0.0, 1.0 - y * y));
                vec3 normal = vec3(nx, ny, nz);

                // 3. Lighting
                vec3 lightDir = normalize(vec3(0.2, 0.5, 0.8));
                vec3 viewDir  = vec3(0.0, 0.0, 1.0);

                float ambient = 0.1;
                float diffuse = max(0.0, dot(normal, lightDir)) * 0.7;

                vec3 halfDir  = normalize(lightDir + viewDir);
                float specularIntensity = pow(max(0.0, dot(normal, halfDir)), 20.0);
                float specular = specularIntensity * 0.5;

                // 4. Base (unselected) color
                vec3 baseColor = (vColor.rgb * (ambient + diffuse)) + vec3(specular);

                // 5. Selected look
                //    - rim glow near the edges (|y| close to 1)
                //    - overall tint toward uSelectionColor
                //    - subtle brightness boost
                //    - optional slow pulse
                float sel = clamp(vIsSelected, 0.0, 1.0);

                // Rim: strongest at |y| == 1, zero at the centerline.
                float rim = smoothstep(0.55, 1.0, abs(y));

                // Pulse 0.85..1.15 (only matters when selected).
                // float uTime = 1.0; // Placeholder for time uniform, should be set from C#
                float pulse = 1.0; // 0.85 + 0.15 * sin(uTime * 4.0);

                // Tint: blend base toward selection color, stronger at the rim.
                vec3 tinted = mix(baseColor, uSelectionColor.rgb, 0.55 + 0.35 * rim);

                // Brighten the selected line a bit so it pops against neighbors.
                vec3 selectedColor = tinted * (1.0 + 0.35 * pulse) + uSelectionColor.rgb * rim * 0.6;

                vec3 finalColor = mix(baseColor, selectedColor, sel);

                // Boost opacity slightly when selected (optional).
                float alpha = vColor.a * edgeMask * mix(1.0, 1.15, sel);

                FragColor = vec4(finalColor, alpha);
            }


";

        }



        #endregion


        #region "Region Shaders"

        private static string region_vert_shader()
        {
            return @"

            #version 330 core

            // Pre-computed MVP matrix on CPU for better performance
            uniform mat4 uMVP;           // Model-View-Projection matrix
            uniform float vertexTransparency = 1.0f; // Transparency of the mesh
                                    
            layout(location = 0) in vec2 aPosition;
            layout(location = 1) in vec3 aColor; // Color attribute for each vertex        

            out vec4 vColor;
                    
            void main()
            {
                gl_Position = uMVP * vec4(aPosition, 0.0, 1.0);
                vColor = vec4(aColor, vertexTransparency);
            }


                    ";

        }




        private static string region_frag_shader11()
        {

            return @"

            #version 330 core
            uniform float isSelected = 0.0f; // 0.0 = False, 1.0 = True
            in vec4 vColor;
            out vec4 fColor;
    
            void main()
            {

                vec3 col = vColor.rgb;
                float a  = vColor.a;

                if (isSelected > 0.5)
                {
                    // Push toward white and make it more opaque
                    vec3 selcolor = vec3(1.0, 0.0, 0.0); // Red highlight for selected surfaces
                    col = mix(selcolor, vec3(1.0), 0.35);
                    a   = min(1.0, a * 2.0);
                }

                fColor = vec4(col, a);
            }


                    ";

        }


        private static string region_frag_shader()
        {
            return @"

            #version 330 core

            uniform float isSelected = 0.0f;   // 0.0 = False, 1.0 = True
            uniform float uStripeDensity = 5.0f;   // stripes per ~100px   12.0f is a good default for 100px wide lines
            uniform float uStripeWidth   = 0.8f;   // 0..1 duty cycle of stripe   0.45f

            in vec4 vColor;
            out vec4 fColor;

            void main()
            {
                vec3  col = vColor.rgb;
                float a   = vColor.a;

                if (isSelected > 0.5)
                {
                    // --- Screen-space diagonal stripe pattern ---
                    // Rotate pixel coords 45° and project onto one axis.
                    float diag = (gl_FragCoord.x + gl_FragCoord.y) / 100.0;
                    float phase = fract(diag * uStripeDensity);

                    // Anti-aliased stripe using fwidth (derivative of phase)
                    float fw = fwidth(phase);
                    float stripe = smoothstep(0.5 - fw, 0.5, phase)
                                 - smoothstep(uStripeWidth - fw, uStripeWidth, phase);

                    // Blend: darken/tint the base color only inside the stripes.
                    // Keeping base color visible means you can still identify the region.
                    // vec3 stripeColor = mix(col, vec3(1.0, 0.15, 0.15), 0.75);

                    vec3 stripeColor = vec3(1.0, 1.0, 1.0);
                    stripeColor = mix(stripeColor, vec3(0.0), 0.15); // slight darken for contrast
                    

                    vec3 selcolor = vec3(1.0, 0.0, 0.0); // Red highlight for selected surfaces


                    col = mix(selcolor, stripeColor, stripe);
                    a   = mix(a, min(1.0, a * 1.8), stripe);   // stripes more opaque
                }

                fColor = vec4(col, a);
            }
            ";
        }
        #endregion


        #region "Text shaders"

        public static string text_vert_shader()
        {
            return @"

            #version 330 core

            uniform mat4 uMVP;           // Model-View-Projection matrix
            uniform float zoomscale = 1.0f;

            uniform float vertexTransparency = 1.0f; // Transparency of the mesh

            layout(location = 0) in vec2 position;
            layout(location = 1) in vec2 origin;
            layout(location = 2) in vec2 textureCoord;
            layout(location = 3) in vec3 textColor;

            out vec4 v_textureColor;
            out vec2 v_textureCoord;

            void main()
            {

	            // apply Translation to the final position 
	            vec4 finalPosition =  uMVP * vec4(position,0.0f,1.0f);

	            // apply Translation to the text origin
	            vec4 finalTextorigin =  uMVP * vec4(origin,0.0f,1.0f);
    

	            // Remove the zoom scale
	            vec2 scaled_pt = vec2(finalPosition.x - finalTextorigin.x,finalPosition.y - finalTextorigin.y) / zoomscale;
		
	            // Set the final position of the vertex
	            gl_Position = vec4(scaled_pt.x + finalTextorigin.x, scaled_pt.y + finalTextorigin.y, 0.0f, 1.0f);


	            // Calculate texture coordinates for the glyph
	            v_textureCoord = textureCoord;
	
	            // Pass the texture color to the fragment shader
	            v_textureColor = vec4(textColor, vertexTransparency);
            }

                    ";

        }


        public static string text_frag_shader()
        {
            return @"

            #version 330 core
            uniform sampler2D u_Texture;

            in vec4 v_textureColor;
            in vec2 v_textureCoord;

            out vec4 f_Color; // fragment's final color (out to the fragment shader)

            void main()
            {
	            vec4 texColor = vec4(1.0, 1.0, 1.0, texture(u_Texture, v_textureCoord).r);
	            f_Color = v_textureColor * texColor;
            }

                    ";

        }

        #endregion


        #region "Selection Shader"

        private static string selrect_vert_shader()
        {
            return @"

            #version 330 core

            layout(location = 0) in vec2 node_position;

            out vec4 v_Color;

            void main()
            {
	            v_Color = vec4(0.8039f,0.3608f,0.3608f,0.5f);

	            // Final position passed to fragment shader
	            gl_Position = vec4(node_position,0.0f,1.0f);
            }

                    ";

        }



        private static string selrect_frag_shader()
        {
            return @"

            #version 330 core

            in vec4 v_Color;

            out vec4 f_Color; // fragment's final color (out to the fragment shader)

            void main()
            {
	            f_Color = v_Color;
            }

                    ";

        }


        #endregion


        #region "Drawing Axis Shader"

        private static string drawingaxis_vert_shader()
        {
            return @"

            #version 330 core

            layout(location = 0) in vec2 node_position;
            layout(location = 1) in vec3 node_color;

            out vec4 v_Color;

            void main()
            {
	            v_Color = vec4(node_color, 1.0f);

	            // Final position passed to fragment shader
	            gl_Position = vec4(node_position,0.0f,1.0f);
            }

                    ";

        }



        private static string drawingaxis_frag_shader()
        {
            return @"

            #version 330 core

            in vec4 v_Color;

            out vec4 f_Color; // fragment's final color (out to the fragment shader)

            void main()
            {
	            f_Color = v_Color;
            }

                    ";

        }


        #endregion



        public static string get_vertex_shader(ShaderType type)
        {
            // Returns the vertex shader
            switch (type)
            {
                case ShaderType.LineShader:
                    return line_vert_shader();
                case ShaderType.Draw3DLineShader:
                    return draw3dline_vert_shader();
                case ShaderType.RegionShader:
                    return region_vert_shader();
                case ShaderType.SelectionShader:
                    return selrect_vert_shader();
                case ShaderType.TextShader:
                    return text_vert_shader();
                case ShaderType.DrawingAxisShader:
                    return drawingaxis_vert_shader();
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), "Unknown shader type");

            }
        }

        public static string get_fragment_shader(ShaderType type)
        {
            // Returns the fragment shader
            switch (type)
            {
                case ShaderType.LineShader:
                    return line_frag_shader();
                case ShaderType.Draw3DLineShader:
                    return draw3dline_frag_shader();
                case ShaderType.RegionShader:
                    return region_frag_shader();
                case ShaderType.SelectionShader:
                    return selrect_frag_shader();
                case ShaderType.TextShader:
                    return text_frag_shader();
                case ShaderType.DrawingAxisShader:
                    return drawingaxis_frag_shader();
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), "Unknown shader type");

            }
        }

        //___________________

    }
}
