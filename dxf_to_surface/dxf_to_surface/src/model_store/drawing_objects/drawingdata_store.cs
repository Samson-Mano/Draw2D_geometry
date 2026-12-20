using dxf_to_surface.src.events_handler;
using dxf_to_surface.src.global_variables;
using OpenTK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace dxf_to_surface.src.model_store.drawing_objects
{
    public class drawingdata_store
    {

        public linelist_store line_data; // { get; }
        public circlelist_store circle_data; // { get; }
        public ellipselist_store ellipse_data; // { get; }
        public splinelist_store spline_data; // { get; }

        public nodelist_store node_data; // { get; }

        // public HashSet<int> selected_edge_ids { get; } = new HashSet<int>();

        public HashSet<int> selected_surface_ids { get; } = new HashSet<int>();

        public planargraph_store planargraph;



        Vector2 geometry_center = new Vector2(0.0f, 0.0f);
        double model_scale_factor = 1.0;


        public drawingdata_store()
        {
            line_data = new linelist_store();
            circle_data = new circlelist_store();
            ellipse_data = new ellipselist_store();
            spline_data = new splinelist_store();
            node_data = new nodelist_store();
            planargraph = new planargraph_store();

        }

        public void paint_drawing_data()
        {
            // Paint the regions first, then the lines, circles, ellipses, splines, and nodes on top
            planargraph.paint_regions();

            line_data.paint_lines();
            circle_data.paint_circles();
            ellipse_data.paint_ellipses();
            spline_data.paint_splines();
            node_data.paint_nodes();

        }


        public void update_openTK_uniforms(drawing_events graphic_events_control)
        {
            // Update the drawing object uniforms
            planargraph.update_openTK_uniforms(graphic_events_control);
            line_data.update_openTK_uniforms(graphic_events_control);
            circle_data.update_openTK_uniforms(graphic_events_control);
            ellipse_data.update_openTK_uniforms(graphic_events_control);
            spline_data.update_openTK_uniforms(graphic_events_control);
            node_data.update_openTK_uniforms(graphic_events_control);

        }

        public void clear_drawing_data()
        {
            line_data.clear_lines();
            circle_data.clear_circles();
            ellipse_data.clear_ellipses();
            spline_data.clear_splines();
            node_data.clear_nodes();

        }



        public void create_regions()
        {
            // Set the model scale factor based on the geometry bounds
            SetModelScaleFactor();

            // Perform intersection and splitting for lines, circles, and ellipses
            IntersectionSplitting.Intersection_and_Splitting(ref line_data, ref circle_data, ref ellipse_data, ref spline_data, 
                this.geometry_center, this.model_scale_factor);

            line_data.UpdateBuffers();
            circle_data.UpdateBuffers();
            ellipse_data.UpdateBuffers();
            spline_data.UpdateBuffers();
            

            string line_data_str = string.Join("\n", line_data.lineMap.Values.Select(ln => $"Line ID: {ln.line_id}, Start: {ln.lineStartPt}, End: {ln.lineEndPt}"));

            create_node_data();


           // Create the planar graph halfedges and regions from the line, circle, ellipse, and spline data
           planargraph = new planargraph_store(line_data, circle_data, ellipse_data, spline_data, 
              this.geometry_center, this.model_scale_factor);



        }



        public void SetModelScaleFactor()
        {

            List<Vector2> scalingPoints = new List<Vector2>();

            line_data.getModelScalingPoints(ref scalingPoints);
            circle_data.getModelScalingPoints(ref scalingPoints);
            ellipse_data.getModelScalingPoints(ref scalingPoints);
            spline_data.getModelScalingPoints(ref scalingPoints);



            // Set the mesh boundaries
            this.geometry_center = gvariables_static.FindGeometricCenter(scalingPoints);
            Tuple<Vector2, Vector2> geom_extremes = gvariables_static.FindMinMaxXY(scalingPoints);


            // Set the geometry bounds
            Vector2 min_bounds = geom_extremes.Item1; // Minimum bound
            Vector2 max_bounds = geom_extremes.Item2; // Maximum bound

            Vector2 geom_bounds = max_bounds - min_bounds;

            double max_dimension = Math.Max(geom_bounds.X, geom_bounds.Y);


            // Scale the model to 100 x 100 units for intersection and splitting
            this.model_scale_factor = 100.0 / max_dimension;

        }




        private void create_node_data()
        {
            // Create node data from line, circle, ellipse, and spline data

            node_data.clear_nodes();

            // Line end points
            foreach (line_store line in line_data.lineMap.Values)
            {
                node_data.add_node(line.lineStartPt);
                node_data.add_node(line.lineEndPt);
            }
            

            // Circular arc end points
            foreach (circle_store circle in circle_data.circleMap.Values)
            {
                if (circle.type == 1)
                {
                    // Circular arc
                    node_data.add_node(circle.arcStartPt);
                    node_data.add_node(circle.arcEndPt);
                }
            }


            // Elliptical arc end points
            foreach (ellipse_store ellipse in ellipse_data.ellipseMap.Values)
            {
                if (ellipse.type == 1)
                {
                    // Elliptical arc
                    node_data.add_node(ellipse.arcStartPt);
                    node_data.add_node(ellipse.arcEndPt);
                }
            }


            // Spline end points
            foreach (spline_store spline in spline_data.splineMap.Values)
            {
                node_data.add_node(spline.splinestartPt);
                node_data.add_node(spline.splineendPt);
            }

            // Update the vertex buffer and index buffer for node data
            node_data.UpdateBuffers();


        }


        public void select_edges(Vector2 corner_pt1, Vector2 corner_pt2, bool isRightButton, drawing_events graphic_events_control)
        {
            // Select the edges for load or constraint update
            List<int> selected_edge_ids = new List<int>();

            // Pre-compute MVP matrix
            Matrix4 mvp = graphic_events_control.projectionMatrix *
                          graphic_events_control.viewMatrix *
                          graphic_events_control.modelMatrix;


            Matrix4 invMVP = Matrix4.Invert(mvp);

            // Transform rectangle corners from screen space to model space
            Vector2 modelCorner1 = TransformToModelSpace(corner_pt1, invMVP);
            Vector2 modelCorner2 = TransformToModelSpace(corner_pt2, invMVP);


            this.line_data.add_selected_lines(modelCorner1, modelCorner2, isRightButton);
            this.circle_data.add_selected_circles(modelCorner1, modelCorner2, isRightButton);
            this.ellipse_data.add_selected_ellipses(modelCorner1, modelCorner2, isRightButton);
            this.spline_data.add_selected_splines(modelCorner1, modelCorner2, isRightButton);

        }

        public void select_nodes(Vector2 corner_pt1, Vector2 corner_pt2, bool isRightButton, drawing_events graphic_events_control)
        {
            // Select the nodes for node constraint update
            List<int> selected_node_ids = new List<int>();

            // Pre-compute MVP matrix
            Matrix4 mvp = graphic_events_control.projectionMatrix *
                          graphic_events_control.viewMatrix *
                          graphic_events_control.modelMatrix;


            Matrix4 invMVP = Matrix4.Invert(mvp);

            // Transform rectangle corners from screen space to model space
            Vector2 modelCorner1 = TransformToModelSpace(corner_pt1, invMVP);
            Vector2 modelCorner2 = TransformToModelSpace(corner_pt2, invMVP);

            this.node_data.add_selected_nodes(modelCorner1, modelCorner2, isRightButton);
        }


        public void clear_selected_edges()
        {
            this.line_data.clear_selected_lines();
            this.circle_data.clear_selected_circles();
            this.ellipse_data.clear_selected_ellipses();
            this.spline_data.clear_selected_splines();

        }

        public void clear_selected_nodes()
        {
            this.node_data.clear_selected_nodes();
        }


        public void select_surfaces(Vector2 corner_pt1, Vector2 corner_pt2, bool isRightButton, drawing_events graphic_events_control)
        {
            // Select the surface for material properties update
            List<int> selected_surface_ids = new List<int>();

            // Pre-compute MVP matrix
            Matrix4 mvp = graphic_events_control.projectionMatrix *
                          graphic_events_control.viewMatrix *
                          graphic_events_control.modelMatrix;


            Matrix4 invMVP = Matrix4.Invert(mvp);

            // Transform rectangle corners from screen space to model space
            Vector2 modelCorner1 = TransformToModelSpace(corner_pt1, invMVP);
            Vector2 modelCorner2 = TransformToModelSpace(corner_pt2, invMVP);


            //// Select tri element for mesh
            //foreach (elementtri_store tri in fe_tris.elementtriMap.Values)
            //{
            //    Vector2 node_pt1 = new Vector2((float)fe_nodes.nodeMap[tri.nodeid1].node_pt_x_coord,
            //        (float)fe_nodes.nodeMap[tri.nodeid1].node_pt_y_coord);
            //    Vector2 node_pt2 = new Vector2((float)fe_nodes.nodeMap[tri.nodeid2].node_pt_x_coord,
            //        (float)fe_nodes.nodeMap[tri.nodeid2].node_pt_y_coord);
            //    Vector2 node_pt3 = new Vector2((float)fe_nodes.nodeMap[tri.nodeid3].node_pt_x_coord,
            //        (float)fe_nodes.nodeMap[tri.nodeid3].node_pt_y_coord);


            //    if (gvariables_static.isEdgeSelected(modelCorner1, modelCorner2, node_pt1, node_pt2) == true ||
            //        gvariables_static.isEdgeSelected(modelCorner1, modelCorner2, node_pt2, node_pt3) == true ||
            //        gvariables_static.isEdgeSelected(modelCorner1, modelCorner2, node_pt3, node_pt1) == true)
            //    {
            //        selected_tri_ids.Add(tri.tri_id);
            //    }

            //}



            if (selected_surface_ids.Count > 0)
            {
                add_selected_surface(selected_surface_ids, isRightButton);
            }

        }


        private void add_selected_surface(List<int> selected_surface_ids, bool IsRemove)
        {
            bool is_selection_changed = false;

            if (IsRemove == false)
            {
                // Add to the selected tri or selected quad list
                // Add all tri and all quad at once
                int initialCount = this.selected_surface_ids.Count;
                this.selected_surface_ids.UnionWith(selected_surface_ids);

                is_selection_changed = this.selected_surface_ids.Count != initialCount;

            }
            else
            {
                // Remove from the selected node list
                // Remove all tri and all quad at once
                int initialCount = this.selected_surface_ids.Count;
                this.selected_surface_ids.ExceptWith(selected_surface_ids);

                is_selection_changed = this.selected_surface_ids.Count != initialCount;

            }


            if (is_selection_changed == true)
            {
                // // Add the selected surfaces
                // meshdrawingdata.add_selected_surface(this.selected_surface_ids.ToList());
            }
            //
        }


        public void clear_selected_surfaces()
        {
            this.selected_surface_ids.Clear();

            // meshdrawingdata.clear_selected_surfaces();

        }



        // Helper method to transform screen point to model space
        private Vector2 TransformToModelSpace(Vector2 screenPoint, Matrix4 invMVP)
        {
            // Convert to homogeneous coordinates
            Vector4 clipPoint = new Vector4(screenPoint.X, screenPoint.Y, 0.0f, 1.0f);

            // Transform to model space
            Vector4 modelPoint = invMVP * clipPoint;

            // Perspective division (if using perspective projection)
            if (Math.Abs(modelPoint.W) > float.Epsilon)
            {
                modelPoint.X /= modelPoint.W;
                modelPoint.Y /= modelPoint.W;
            }

            return new Vector2(modelPoint.X, modelPoint.Y);
        }



    }
}
