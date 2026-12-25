using dxf_to_surface_ver2.src.global_variables;
using dxf_to_surface_ver2.src.model_store;
using dxf_to_surface_ver2.src.model_store.drawing_objects;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

// OpenTK library
using OpenTK;
using OpenTK.Graphics;
using OpenTK.Graphics.OpenGL4;


namespace dxf_to_surface_ver2.other_windows
{
    public partial class nodeconstraint_frm : Form
    {

        private ModelDataStore ModelData;

        public nodeconstraint_frm(ref ModelDataStore ModelData)
        {
            InitializeComponent();
            this.ModelData = ModelData;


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
            // Refresh the DataGridView with the selected node data
            dataGridView_nodedata.Rows.Clear();

            foreach (int nodeID in model_data.drawing_data.node_data.selected_node_ids)
            {
                Vector2 nodeData = model_data.drawing_data.node_data.nodeMap[nodeID];

                string nodeDataString = $"X: {nodeData.X}, Y: {nodeData.Y}";

                dataGridView_nodedata.Rows.Add(nodeID, nodeDataString);

            }

            dataGridView_nodedata.Invalidate();

        }



        public void update_selected_node_list()
        {


        }


        private void nodeconstraint_frm_FormClosing(object sender, FormClosingEventArgs e)
        {
            model_data.isNodeConstraintUpdateInProgress = false;
            model_data.drawing_data.clear_selected_nodes();

            // Call the main form
            if (this.Owner is main_frm mainForm)
            {
                mainForm.CallFrom_constraint_frms();
            }

        }
    }
}
