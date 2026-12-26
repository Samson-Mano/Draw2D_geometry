using dxf_to_surface_ver2.src.events_handler;
using dxf_to_surface_ver2.src.global_variables;
using dxf_to_surface_ver2.src.model_store.drawing_objects;
using dxf_to_surface_ver2.src.model_store.geom_objects;
using dxf_to_surface_ver2.src.model_store.model_objects;
using OpenTK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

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


        public ModelDataStore()
        {
            // To control the drawing graphics
            graphic_events_control = new drawing_events(this);

            // Set a default geometry bounds
            min_bounds = new Vector2(-1);
            max_bounds = new Vector2(1);
            geom_bounds = new Vector2(2);


            IsModelSet = false;

        }

        public void ImportFile(string filePath, int fileType)
        {
            if(fileType == 0)
            {
                // Import DXF file
                List<PrimitiveDataStore> primitives = new List<PrimitiveDataStore>();
                List<Vector2> nodePtsList = new List<Vector2>();
                bool IsModelSet = false;

                file_events.import_DXF_file(filePath, ref primitives, ref nodePtsList, ref IsModelSet);

                if (IsModelSet == false)
                {
                    // Handle the case where the model is not set after importing
                   MessageBox.Show("Failed to import DXF file or no valid model data found.", 
                       "Import Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Set the mesh boundaries
                Vector2 geometry_center = gvariables_static.FindGeometricCenter(nodePtsList);
                Tuple<Vector2, Vector2> geom_extremes = gvariables_static.FindMinMaxXY(nodePtsList);


                // Set the geometry bounds
                this.min_bounds = geom_extremes.Item1; // Minimum bound
                this.max_bounds = geom_extremes.Item2; // Maximum bound

                this.geom_bounds = max_bounds - min_bounds;

                // update the global static value
                double geom_scale = this.geom_bounds.Length;
                gvariables_static.geom_size = this.geom_bounds.Length;


                // Main Initialization of the PlanarGraphStore with the imported primitives
                //___________________________________________________________________________________________________
                PlanarGraph = new PlanarGraphStore(primitives, geometry_center, geom_scale);
                
                
                IsModelSet = true;

            }
            else if (fileType == 1)
            {
                // Import Bin file
                PlanarGraph = file_events.import_FDM_surface(filePath);




            }

        }

        public void ExportFile(string filePath)
        {
          // Export the model data to Bin file
          file_events.export_FDM_surface(filePath, PlanarGraph);

        }



        public void update_openTK_uniforms()
        {
            if (!IsModelSet)
                return;


        }


        public void select_model_objects(Vector2 o_pt, Vector2 c_pt, bool isRightButton)
        {
            if (!IsModelSet) 
                return;

        }



    }

}
