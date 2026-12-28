using dxf_to_surface_ver2.src.global_variables;
using dxf_to_surface_ver2.src.model_store;
using dxf_to_surface_ver2.src.model_store.model_objects;
using dxf_to_surface_ver2.src.model_store.model_objects.Geometry_Primitives;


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


            foreach (int edgeId in ModelData.DrawingData.EdgeData.selectedEdgeIds)
            {

                PrimitiveDataStore pData = ModelData.PlanarGraph.PrimitiveDatas[edgeId];

                if (pData.PKind == PrimitiveKind.Line)
                {
                    // Line
                    string edgeIdString = $"Line ID: {pData.PId}";
                    string edgeDataString = $"Start Point: {pData.LineData.LineStartPt}, End Point: {pData.LineData.LineEndPt}";
                    dataGridView_edgedata.Rows.Add("Line", edgeIdString, edgeDataString);
                }
                else if (pData.PKind == PrimitiveKind.Circle)
                {
                    if (pData.CircleData.CurveType == ArcType.Full)
                    {
                        // Full Circle
                        string edgeIdString = $"Circle ID: {pData.PId}";
                        string edgeDataString = $"Center: {pData.CircleData.CircleCenterPt}, Radius: {pData.CircleData.CircleRadius}";
                        dataGridView_edgedata.Rows.Add("Circle", edgeIdString, edgeDataString);
                    }
                    else if (pData.CircleData.CurveType == ArcType.Arc)
                    {
                        // Circular Arc
                        double startAngleDegrees = pData.CircleData.StartAngle * (180 / Math.PI);
                        double endAngleDegrees = pData.CircleData.EndAngle * (180 / Math.PI);
                        string edgeIdString = $"Edge ID: {pData.PId}";
                        string edgeDataString = $"Center: {pData.CircleData.CircleCenterPt}, " +
                            $"Radius: {pData.CircleData.CircleRadius}, \n" +
                            $"Start Angle: {startAngleDegrees.ToString("F2")}, " +
                            $"End Angle: {endAngleDegrees.ToString("F2")}";
                        dataGridView_edgedata.Rows.Add("Circular Arc", edgeIdString, edgeDataString);

                    }
   
                }
                else if (pData.PKind == PrimitiveKind.Ellipse)
                {
                    if (pData.EllipseData.CurveType == ArcType.Full)
                    {
                        double rotationAngleDegrees = pData.EllipseData.EllipseRotationAngle * (180 / Math.PI);

                        // Full Ellipse
                        string ellipseIdString = $"Ellipse ID: {pData.PId}";
                        string ellipseDataString = $"Center: {pData.EllipseData.EllipseCenterPt}, " +
                            $"Major Axis: {pData.EllipseData.EllipseMajorRadius}, Minor Axis: {pData.EllipseData.EllipseMinorRadius}, " +
                            $"Rotation Angle: {rotationAngleDegrees.ToString("F2")}";
                        dataGridView_edgedata.Rows.Add("Ellipse", ellipseIdString, ellipseDataString);
                    }
                    else if (pData.EllipseData.CurveType == ArcType.Arc)
                    {
                        double rotationAngleDegrees = pData.EllipseData.EllipseRotationAngle * (180 / Math.PI);

                        // Elliptical Arc
                        double startAngleDegrees = pData.EllipseData.StartAngle * (180 / Math.PI);
                        double endAngleDegrees = pData.EllipseData.EndAngle * (180 / Math.PI);

                        string arcIdString = $"Ellipse Arc ID: {pData.PId}";
                        string arcDataString = $"Center: {pData.EllipseData.EllipseCenterPt}, " +
                            $"Major Axis: {pData.EllipseData.EllipseMajorRadius}, Minor Axis: {pData.EllipseData.EllipseMinorRadius}, " +
                            $"Start Angle: {startAngleDegrees.ToString("F2")}, " +
                            $"End Angle: {endAngleDegrees.ToString("F2")}, " +
                            $"Rotation Angle: {rotationAngleDegrees.ToString("F2")}";
                        dataGridView_edgedata.Rows.Add("Ellipse Arc", arcIdString, arcDataString);
                    }
                }
                else if (pData.PKind == PrimitiveKind.Spline)
                {
                    // Spline
                    string edgeIdString = $"Spline ID: {pData.PId}";
                    string edgeDataString = $"Degree: {pData.SplineData.Degree}, " +
                        $"Closed: {pData.SplineData.IsClosed}, " +
                        $"Rational: {pData.SplineData.IsRational}, " +
                        $"Periodic: {pData.SplineData.IsPeriodic}, \n" +
                        $"Control Points: {string.Join(", ", pData.SplineData.ControlPoints.Select(p => $"({p.X}, {p.Y})"))}";
                    dataGridView_edgedata.Rows.Add("Spline", edgeIdString, edgeDataString);

                }

            }


            dataGridView_edgedata.Invalidate();

        }


        public void update_selected_edge_list()
        {


        }

        private void edgeconstraint_frm_FormClosing(object sender, FormClosingEventArgs e)
        {
            ModelData.isEdgeConstraintUpdateInProgress = false;
            ModelData.DrawingData.ClearSelectedEdges();

            // Call the main form
            if (this.Owner is main_frm mainForm)
            {
                mainForm.CallFrom_constraint_frms();
            }

        }


    }
}
