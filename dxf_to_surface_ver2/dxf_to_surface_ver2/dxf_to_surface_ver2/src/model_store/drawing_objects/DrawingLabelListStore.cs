using dxf_to_surface_ver2.src.events_handler;
using dxf_to_surface_ver2.src.global_variables;
using dxf_to_surface_ver2.src.model_store.geom_objects;
using OpenTK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface_ver2.src.model_store.drawing_objects
{

    public class DrawingLabelStore
    {
        public int LabelId { get; set; } = -1;  // unique identifier for the label
        public string LabelText { get; set; } = "";  // text of the label
        public Vector2 LabelPosition { get; set; } = new Vector2(0.0f, 0.0f);  // position of the label
        public Vector3 LabelColor { get; set; } = new Vector3(1.0f, 1.0f, 1.0f);  // color of the label
    }


    public class DrawingLabelListStore
    {
        private Dictionary<int, DrawingLabelStore> LabelList = new Dictionary<int, DrawingLabelStore>();


        private label_list_store drawLabels;


        public DrawingLabelListStore()
        {
            drawLabels = new label_list_store();
        }

        public void AddDrawingLabel(string labelText, Vector2 labelPosition, Vector3 labelColor)
        {
            // Add the label to the dictionary
            int labelId = LabelList.Count + 1; // Generate a unique label ID
            DrawingLabelStore ndLabel = new DrawingLabelStore
            {
                LabelId = labelId,
                LabelText = labelText,
                LabelPosition = labelPosition,
                LabelColor = labelColor
            };

            LabelList.Add(labelId, ndLabel);

        }


        public void PaintLabels()
        {
            // Paint the drawing labels
            drawLabels.paint_static_labels();
        }


        public void UpdateBuffers()
        {

            //__________________________________________________________________________________________________________________
            float font_size = 14.0f;

            float font_scale = gvariables_static.geom_size * 0.01f * (font_size / 12.0f) * 0.025f;
            float pointSize = gvariables_static.geom_size * gvariables_static.PointSize * 0.5f;

            //______________________________________________________________
            // Create the drawing labels
            drawLabels.clear_labels();

            foreach (var label in LabelList)
            {
                //string labelText = node.Key.ToString();
                Vector2 labelPosition = label.Value.LabelPosition + 
                    new Vector2(pointSize + 2.0f * label.Value.LabelText.Length * font_scale, pointSize); // Offset the label position
                //Vector3 labelColor = gvariables_static.ColorUtils.get_PtColor();

                drawLabels.add_label(label.Key, label.Value.LabelText, labelPosition, label.Value.LabelColor);
            }

            drawLabels.update_buffer(gvariables_static.geom_size);


        }


        public void update_openTK_uniforms(drawing_events graphic_events_control)
        {
            Matrix4 uMVP = graphic_events_control.projectionMatrix *
                 graphic_events_control.viewMatrix *
                 graphic_events_control.modelMatrix;

            float zoomscale = (float)graphic_events_control.zoom_val;

            drawLabels.update_openTK_uniforms(uMVP, zoomscale, gvariables_static.geom_transparency);


        }



    }
}
