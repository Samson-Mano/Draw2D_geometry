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
    public partial class edgeconstraint_frm : Form
    {

        private ModelDataStore ModelData;


        public edgeconstraint_frm(ref ModelDataStore ModelData)
        {
            InitializeComponent();
            this.ModelData = ModelData;

            dataGridView_edgedata.Columns[2].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dataGridView_edgedata.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;

            // dataGridView_edgedata.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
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
            // Refresh the DataGridView with the selected edge data
            dataGridView_edgedata.Rows.Clear();

            foreach (int lineId in model_data.drawing_data.line_data.selected_line_ids)
            {
                line_store lineData = model_data.drawing_data.line_data.lineMap[lineId];

                string lineIdString = $"Line ID: {lineData.line_id}";
                string lineDataString = $"Start Point: {lineData.lineStartPt}, End Point: {lineData.lineEndPt}";

                dataGridView_edgedata.Rows.Add("Line", lineIdString, lineDataString);

            }


            foreach (int circleId in model_data.drawing_data.circle_data.selected_circle_ids)
            {
                circle_store circleData = model_data.drawing_data.circle_data.circleMap[circleId];

                if (circleData.type == 0)
                {
                    // Full Circle
                    string circleIdString = $"Circle ID: {circleData.circle_id}";
                    string circleDataString = $"Center: {circleData.circleCenterPt}, Radius: {circleData.circleRadius}";

                    dataGridView_edgedata.Rows.Add("Circle", circleIdString, circleDataString);

                }
                else if(circleData.type == 1)
                {
                    // Arc
                    double startAngleDegrees = circleData.startAngle * (180 / Math.PI);
                    double endAngleDegrees = circleData.endAngle * (180 / Math.PI);

                    string arcIdString = $"Arc ID: {circleData.circle_id}";
                    string arcDataString = $"Center: {circleData.circleCenterPt}, " +
                        $"Radius: {circleData.circleRadius}, \n" +
                        $"Start Angle: {startAngleDegrees.ToString("F2")}, " +
                        $"End Angle: {endAngleDegrees.ToString("F2")}";

                    dataGridView_edgedata.Rows.Add("Arc", arcIdString, arcDataString);
                }

            }

            foreach (int ellipseId in model_data.drawing_data.ellipse_data.selected_ellipse_ids)
            {
                ellipse_store ellipseData = model_data.drawing_data.ellipse_data.ellipseMap[ellipseId];

                if (ellipseData.type == 0)
                {
                    double rotationAngleDegrees = ellipseData.ellipseRotationAngle * (180 / Math.PI);

                    // Full Ellipse
                    string ellipseIdString = $"Ellipse ID: {ellipseData.ellipse_id}";
                    string ellipseDataString = $"Center: {ellipseData.ellipseCenterPt}, " +
                        $"Major Axis: {ellipseData.ellipseMajorAxis}, Minor Axis: {ellipseData.ellipseMinorAxis}, " +
                        $"Rotation Angle: {rotationAngleDegrees.ToString("F2")}";
                    dataGridView_edgedata.Rows.Add("Ellipse", ellipseIdString, ellipseDataString);
                }
                else if (ellipseData.type == 1)
                {
                    double rotationAngleDegrees = ellipseData.ellipseRotationAngle * (180 / Math.PI);

                    // Arc
                    double startAngleDegrees = ellipseData.startParameter * (180 / Math.PI);
                    double endAngleDegrees = ellipseData.endParameter * (180 / Math.PI);

                    string arcIdString = $"Ellipse Arc ID: {ellipseData.ellipse_id}";
                    string arcDataString = $"Center: {ellipseData.ellipseCenterPt}, " +
                        $"Major Axis: {ellipseData.ellipseMajorAxis}, Minor Axis: {ellipseData.ellipseMinorAxis}, " +
                        $"Start Angle: {startAngleDegrees.ToString("F2")}, " +
                        $"End Angle: {endAngleDegrees.ToString("F2")}, " +
                        $"Rotation Angle: {rotationAngleDegrees.ToString("F2")}";
                    dataGridView_edgedata.Rows.Add("Ellipse Arc", arcIdString, arcDataString);
                }
            }


            foreach (int splineId in model_data.drawing_data.spline_data.selected_spline_ids)
            {
                spline_store splineData = model_data.drawing_data.spline_data.splineMap[splineId];
                string splineIdString = $"Spline ID: {splineData.spline_id}";

                string splineDataString1 = $"Degree: {splineData.degree}, " +
                    $"Closed: {splineData.isClosed}, " +
                    $"Rational: {splineData.isRational}, " +
                    $"Periodic: {splineData.isPeriodic}";


                string splineDataString2 = $"Control Points: {string.Join(", ", splineData.controlPoints.Select(p => $"({p.X}, {p.Y})"))}";
                dataGridView_edgedata.Rows.Add("Spline", splineIdString, splineDataString1 + " " + splineDataString2);
            }



            dataGridView_edgedata.Invalidate();

        }


        public void update_selected_edge_list()
        {


        }

        private void edgeconstraint_frm_FormClosing(object sender, FormClosingEventArgs e)
        {
            model_data.isEdgeConstraintUpdateInProgress = false;
            model_data.drawing_data.clear_selected_edges();

            // Call the main form
            if (this.Owner is main_frm mainForm)
            {
                mainForm.CallFrom_constraint_frms();
            }

        }


    }
}
