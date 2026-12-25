using dxf_to_surface_ver2.src.events_handler;
using dxf_to_surface_ver2.src.model_store.drawing_objects;
using dxf_to_surface_ver2.src.model_store.geom_objects;
using dxf_to_surface_ver2.src.model_store.model_objects;
using OpenTK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface_ver2.src.model_store
{
    public class ModelDataStore
    {
        public PlanarGraphStore PlanarGraph { get; set; } = null;


        public DrawingDataStore DrawingData { get; set; } = null;


        // Drawing bound data
        public Vector2 min_bounds = new Vector2(-1);
        public Vector2 max_bounds = new Vector2(1);
        public Vector2 geom_bounds = new Vector2(2);


        public selectrectangle_store selection_rectangle; // { get; }
        public selectcircle_store selection_circle; // { get; }

        // To control the drawing events
        public drawing_events graphic_events_control { get; private set; }

        // Update of drawing properties
        public bool isNodeConstraintUpdateInProgress = false;
        public bool isEdgeConstraintUpdateInProgress = false;
        // public bool isSurfaceConstraintUpdateInProgress = false;

        public bool IsModelSet = false;


        public ModelDataStore(List<PrimitiveDataStore> t_primitivedatas)
        {
            // Initialize the PlanarGraphStore with the provided primitive data
            PlanarGraph = new PlanarGraphStore(t_primitivedatas);


            // To control the drawing graphics
            graphic_events_control = new drawing_events(this);




        }



        public void update_openTK_uniforms()
        {

            if (!IsModelSet)
                return;

            // drawing_data.update_openTK_uniforms(graphic_events_control);

        }


        public void select_model_objects(Vector2 o_pt, Vector2 c_pt, bool isRightButton)
        {
            if (!IsModelSet) 
                return;

        }



    }

}
