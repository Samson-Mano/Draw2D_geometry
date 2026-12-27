using dxf_to_surface_ver2.src.global_variables;
using dxf_to_surface_ver2.src.model_store;
using dxf_to_surface_ver2.src.model_store.model_objects;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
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

            IReadOnlyDictionary<int, RegionStore> regionDict = ModelData.PlanarGraph.RegionDatas;
            IReadOnlyDictionary<int, HalfEdgeStore> halfEdgeDict = ModelData.PlanarGraph.HalfEdgeDatas;
            IReadOnlyDictionary<int, PrimitiveDataStore> primitiveDict = ModelData.PlanarGraph.PrimitiveDatas;

            foreach (RegionStore surface in regionDict.Values)
            {
                int surfaceId = surface.RegionId;

                // Get the Node Pt IDs for the surface
                List<int> nodePtIds = new List<int>();
                List<int> halfEdgeIds = new List<int>();
                foreach (int halfEdgeId in surface.OuterRingHalfEdgeIds)
                {
                    HalfEdgeStore halfEdge = halfEdgeDict[halfEdgeId];
                    nodePtIds.Add(halfEdge.StartPtId);
                    halfEdgeIds.Add(halfEdge.HalfEdgeId);
                }

                string nodePtIdsStr = string.Join(", ", nodePtIds);

                if(nodePtIds.Count == 1 & nodePtIds[0] == -1)
                {
                    HalfEdgeStore he = halfEdgeDict[surface.OuterRingHalfEdgeIds[0]];
                    PrimitiveDataStore pData = primitiveDict[he.EdgePrimitiveId];

                    if (pData.PKind == PrimitiveKind.Circle)
                    {
                        nodePtIdsStr = "Circle";
                    }
                    else if (pData.PKind == PrimitiveKind.Ellipse)
                    {
                        nodePtIdsStr = "Ellipse";
                    }
                }


                // Get the Nested Surface IDs and Nested Half edge IDs
                List<int> nestedSurfaceIds = new List<int>();
                List<List<int>> nestedHalfEdgeIds = new List<List<int>>();


                foreach (int childId in surface.ChildRegionIds)
                {
                    if (regionDict.TryGetValue(childId, out RegionStore childSurface))
                    {
                        nestedSurfaceIds.Add(childSurface.RegionId);
                        List<int> childHalfEdgeIds = new List<int>();
                        foreach (int childHalfEdgeId in childSurface.OuterRingHalfEdgeIds)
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

                double surfaceArea = ModelData.PlanarGraph.GetRegionArea(surface.RegionId);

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
            ModelData.DrawingData.ClearSelectedSurfaces(); // Clear the selected surfaces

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
            ModelData.DrawingData.AddSelectedSurface(selectedSurfaceIds);

            // Call the main form
            if (this.Owner is main_frm mainForm)
            {
                mainForm.CallFrom_constraint_frms();
            }

        }
    }
}
