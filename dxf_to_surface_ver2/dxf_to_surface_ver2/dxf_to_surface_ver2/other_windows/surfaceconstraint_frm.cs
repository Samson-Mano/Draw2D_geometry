using dxf_to_surface_ver2.src.global_variables;
using dxf_to_surface_ver2.src.model_store;
// using dxf_to_surface_ver2.src.model_store.drawing_objects;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace dxf_to_surface_ver2.other_windows
{
    public partial class surfaceconstraint_frm : Form
    {

        private ModelDataStore ModelData;


        public surfaceconstraint_frm(ref ModelDataStore ModelData)
        {
            InitializeComponent();
            this.ModelData = ModelData;


            dataGridView_surfacedata.Columns[2].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dataGridView_surfacedata.Columns[3].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dataGridView_surfacedata.Columns[4].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dataGridView_surfacedata.Columns[5].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dataGridView_surfacedata.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;

        }

        private void rectangleSelectionToolStripMenuItem_Click(object sender, EventArgs e) => SetSelectionMode(true);


        private void circleSelectionToolStripMenuItem_Click(object sender, EventArgs e) => SetSelectionMode(false);


        private void SetSelectionMode(bool isRectangle)
        {

            gvariables_static.is_RectangleSelection = isRectangle;

            rectangleSelectionToolStripMenuItem.Checked = isRectangle;
            circleSelectionToolStripMenuItem.Checked = !isRectangle;


            rectangleSelectionToolStripMenuItem.BackColor = isRectangle ? Color.LightBlue : SystemColors.Control;
            circleSelectionToolStripMenuItem.BackColor = !isRectangle ? Color.LightBlue : SystemColors.Control;

        }


        public void update_dataGridView()
        {

            // Surface ID, Node Pt IDs, Outer Half edge IDs, Nested Surface IDs, Nested Half edge IDs, Surface Area
            dataGridView_surfacedata.Rows.Clear();

            Dictionary<int, region_store> regionDict = model_data.drawing_data.planargraph.Regions;
            Dictionary<int, halfedge_store> halfEdgeDict = model_data.drawing_data.planargraph.HalfEdges;

            foreach (region_store surface in regionDict.Values)
            {
                int surfaceId = surface.RegionId;

                // Get the Node Pt IDs for the surface
                List<int> nodePtIds = new List<int>();
                List<int> halfEdgeIds = new List<int>();
                foreach (int halfEdgeId in surface.OuterRingIds)
                {
                    halfedge_store halfEdge = halfEdgeDict[halfEdgeId];
                    nodePtIds.Add(halfEdge.startPtId);
                    halfEdgeIds.Add(halfEdge.HalfEdgeId);
                }

                string nodePtIdsStr = string.Join(", ", nodePtIds);

                if(nodePtIds.Count == 1 & nodePtIds[0] == -1)
                {
                    halfedge_store he = halfEdgeDict[surface.OuterRingIds[0]];

                    if (he.Kind == PrimitiveKind.Circle)
                    {
                        nodePtIdsStr = "Circle";
                    }
                    else if (he.Kind == PrimitiveKind.Ellipse)
                    {
                        nodePtIdsStr = "Ellipse";
                    }
                }


                // Get the Nested Surface IDs and Nested Half edge IDs
                List<int> nestedSurfaceIds = new List<int>();
                List<List<int>> nestedHalfEdgeIds = new List<List<int>>();


                foreach (int childId in surface.ChildrenRegionIds)
                {
                    if (regionDict.TryGetValue(childId, out region_store childSurface))
                    {
                        nestedSurfaceIds.Add(childSurface.RegionId);
                        List<int> childHalfEdgeIds = new List<int>();
                        foreach (int childHalfEdgeId in childSurface.OuterRingIds)
                        {
                            childHalfEdgeIds.Add(childHalfEdgeId);
                        }
                        nestedHalfEdgeIds.Add(childHalfEdgeIds);
                    }
                }



                //foreach (region_store childSurface in surface.Children)
                //{
                //    nestedSurfaceIds.Add(childSurface.RegionId);
                //    List<int> childHalfEdgeIds = new List<int>();
                //    foreach (halfedge_store childHalfEdge in childSurface.OuterRing)
                //    {
                //        childHalfEdgeIds.Add(childHalfEdge.HalfEdgeId);
                //    }
                //    nestedHalfEdgeIds.Add(childHalfEdgeIds);
                //}

                double surfaceArea = surface.SignedAreaOfRegion(regionDict, halfEdgeDict);

                // Write the data to the DataGridView
                dataGridView_surfacedata.Rows.Add(surfaceId,
                            nodePtIdsStr,
                            string.Join(", ", halfEdgeIds),
                            string.Join(", ", nestedSurfaceIds),
                            string.Join(", ", nestedHalfEdgeIds.Select(ids => $"[{string.Join(", ", ids)}]")),
                            surfaceArea);

            }


            dataGridView_surfacedata.Invalidate();

        }

        private void surfaceconstraint_frm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // model_data.isSurfaceConstraintUpdateInProgress = false;
            model_data.drawing_data.add_selected_surface(new List<int>()); // Clear the selected surfaces

            // Call the main form
            if (this.Owner is main_frm mainForm)
            {
                mainForm.CallFrom_constraint_frms();
            }

        }

        private void dataGridView_surfacedata_SelectionChanged(object sender, EventArgs e)
        {
            // Get the selected surface IDs from the DataGridView
            List<int> selectedSurfaceIds = new List<int>();

            foreach (DataGridViewRow row in dataGridView_surfacedata.SelectedRows)
            {
                if (row.Cells[0].Value != null && int.TryParse(row.Cells[0].Value.ToString(), out int surfaceId))
                {
                    selectedSurfaceIds.Add(surfaceId);
                }
            }

            // Update the selected surfaces in the model data
            model_data.drawing_data.add_selected_surface(selectedSurfaceIds);

            // Call the main form
            if (this.Owner is main_frm mainForm)
            {
                mainForm.CallFrom_constraint_frms();
            }

        }
    }
}
