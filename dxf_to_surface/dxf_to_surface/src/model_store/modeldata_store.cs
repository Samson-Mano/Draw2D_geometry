// OpenTK library
using OpenTK;
using OpenTK.Graphics;
using OpenTK.Graphics.OpenGL4;
using dxf_to_surface.src.events_handler;
using dxf_to_surface.src.global_variables;
using dxf_to_surface.src.model_store.drawing_objects;
using dxf_to_surface.src.model_store.geom_objects;
// using dxf_to_surface.src.model_store.rslt_objects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dxf_to_surface.src.model_store
{
    public class modeldata_store
    {

        // Main Drawing data store
        public drawingdata_store drawing_data;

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



        public modeldata_store()
        {

            // To control the drawing graphics
            graphic_events_control = new drawing_events(this);

            // Set a default geometry bounds
            min_bounds = new Vector2(-1);
            max_bounds = new Vector2(1);
            geom_bounds = new Vector2(2);


            IsModelSet = false;
        }


        public void InitializeModelGeom()
        {
            // Set the selection rectangle  & selection circle
            selection_rectangle = new selectrectangle_store();
            selection_circle = new selectcircle_store();

            drawing_data = new drawingdata_store();

        }


        public void importFile(string filePath)
        {
            List<Vector2> nodePtsList = new List<Vector2>();
            IsModelSet = false;

            drawing_data = new drawingdata_store();
            //fe_data = new fedata_store();
            //rslt_data = new rsltdata_store();


            // Import type is DXF file DXF 2007
            file_events.import_DXF_file(filePath, ref drawing_data, ref nodePtsList, ref IsModelSet);


            if (IsModelSet == false)
                return;

            // Set the mesh boundaries
            Vector2 geometry_center = gvariables_static.FindGeometricCenter(nodePtsList);
            Tuple<Vector2, Vector2> geom_extremes = gvariables_static.FindMinMaxXY(nodePtsList);


            // Set the geometry bounds
            this.min_bounds = geom_extremes.Item1; // Minimum bound
            this.max_bounds = geom_extremes.Item2; // Maximum bound

            this.geom_bounds = max_bounds - min_bounds;

            // update the global static value
            gvariables_static.geom_size = this.geom_bounds.Length;

            drawing_data.create_regions();

            update_openTK_uniforms();

        }


        public void exportBINFile(string filePath)
        {
            if (!IsModelSet)
                return;

            // Export the bindary mesh
            file_events.export_FDM_surface(filePath, drawing_data.planargraph);

        }


        public void importBINFile(string filePath)
        {
            IsModelSet = false;
            drawing_data = new drawingdata_store();

            // Import the bindary mesh
            planargraph_store pg = null;
            file_events.import_FDM_surface(filePath, ref pg);

            if (pg == null)
            {
                return;
            }
               
            drawing_data.planargraph = pg;

            // Create the Primitives from the imported planargraph
            Dictionary<int, halfedge_store> halfEdgesDict = drawing_data.planargraph.HalfEdges;

            int primitiveIdCounter = 0; // Start primitive IDs from 1
            for (int i = 0; i < halfEdgesDict.Count; i+=2)
            {
                // Only process one half-edge from each pair of half-edges
                halfedge_store he = halfEdgesDict.Values.ElementAt(i);
                
                if (he.Kind == PrimitiveKind.Line)
                {
                    drawing_data.line_data.add_line(primitiveIdCounter, he.Line.lineStartPt, he.Line.lineEndPt);
                    primitiveIdCounter++;
                }
                else if (he.Kind == PrimitiveKind.Circle)
                {
                    drawing_data.circle_data.add_circle(primitiveIdCounter, he.Circle.circleCenterPt, he.Circle.circleRadius,
                        he.Circle.startAngle, he.Circle.endAngle, he.Circle.type);
                    primitiveIdCounter++;
                }
                else if (he.Kind == PrimitiveKind.Ellipse)
                {
                    drawing_data.ellipse_data.add_ellipse(primitiveIdCounter, he.Ellipse.ellipseCenterPt,
                        he.Ellipse.ellipseMajorAxis, he.Ellipse.ellipseMinorAxis, he.Ellipse.ellipseRotationAngle, he.Ellipse.type,
                        he.Ellipse.startParameter, he.Ellipse.endParameter);
                    primitiveIdCounter++;
                }
                else if (he.Kind == PrimitiveKind.Spline)
                {
                    drawing_data.spline_data.add_spline(primitiveIdCounter, he.Spline.degree, he.Spline.controlPoints, 
                        he.Spline.weights, he.Spline.knots, he.Spline.isClosed,
                        he.Spline.isPeriodic, he.Spline.isRational, he.Spline.fitPoints);
                    primitiveIdCounter++;
                }
            }

            List<Vector2> nodePtsList = new List<Vector2>();

            drawing_data.line_data.getModelScalingPoints(ref nodePtsList);
            drawing_data.circle_data.getModelScalingPoints(ref nodePtsList);
            drawing_data.ellipse_data.getModelScalingPoints(ref nodePtsList);
            drawing_data.spline_data.getModelScalingPoints(ref nodePtsList);


            // Set the mesh boundaries
            Vector2 geometry_center = gvariables_static.FindGeometricCenter(nodePtsList);
            Tuple<Vector2, Vector2> geom_extremes = gvariables_static.FindMinMaxXY(nodePtsList);


            // Set the geometry bounds
            this.min_bounds = geom_extremes.Item1; // Minimum bound
            this.max_bounds = geom_extremes.Item2; // Maximum bound

            this.geom_bounds = max_bounds - min_bounds;

            // update the global static value
            gvariables_static.geom_size = this.geom_bounds.Length;

            IsModelSet = true;

            drawing_data.create_node_data();
           
            drawing_data.line_data.UpdateBuffers();
            drawing_data.circle_data.UpdateBuffers();
            drawing_data.ellipse_data.UpdateBuffers();
            drawing_data.spline_data.UpdateBuffers();

           

            update_openTK_uniforms();
        }


        public void paint_model()
        {

            if (!IsModelSet)
                return;


            drawing_data.paint_drawing_data();

            if (isEdgeConstraintUpdateInProgress == true || isNodeConstraintUpdateInProgress == true)
            {
                if (gvariables_static.is_RectangleSelection == true)
                {
                    // Paint the selection rectangle
                    selection_rectangle.draw_selection_rectangle();
                }
                else
                {
                    // Paint the selection circle
                    selection_circle.draw_selection_circle();
                }
            }

        }



        public void update_openTK_uniforms()
        {

            if (!IsModelSet)
                return;

            drawing_data.update_openTK_uniforms(graphic_events_control);

            //fe_data.update_openTK_uniforms(graphic_events_control);
            //rslt_data.update_openTK_uniforms(graphic_events_control);


        }


        public void select_model_objects(Vector2 o_pt, Vector2 c_pt, bool isRightButton)
        {
            if (!IsModelSet) return;

            // Perform the select option
            if(isEdgeConstraintUpdateInProgress == true)
            {
                // Select the edges for edge constraint update
                drawing_data.select_edges(o_pt, c_pt, isRightButton, graphic_events_control);
            }

            //if (isSurfaceConstraintUpdateInProgress == true)
            //{
            //    // Select the surfaces for surface constraint update
            //    drawing_data.select_surfaces(o_pt, c_pt, isRightButton, graphic_events_control);
            //}

            if(isNodeConstraintUpdateInProgress == true)
            {
                // Select the nodes for node constraint update
                drawing_data.select_nodes(o_pt, c_pt, isRightButton, graphic_events_control);
            }

        }



    }
}
