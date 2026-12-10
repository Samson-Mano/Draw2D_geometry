using dxf_to_surface.src.global_variables;
using dxf_to_surface.src.model_store;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace dxf_to_surface.other_windows
{
    public partial class surfaceconstraint_frm : Form
    {

        private modeldata_store model_data;


        public surfaceconstraint_frm(ref modeldata_store model_data)
        {
            InitializeComponent();
            this.model_data = model_data;


            dataGridView_surfacedata.Columns[2].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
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



        }

        private void surfaceconstraint_frm_FormClosing(object sender, FormClosingEventArgs e)
        {
            model_data.isSurfaceConstraintUpdateInProgress = false;
            model_data.drawing_data.clear_selected_surfaces();

            // Call the main form
            if (this.Owner is main_frm mainForm)
            {
                mainForm.CallFrom_constraint_frms();
            }

        }
    }
}
