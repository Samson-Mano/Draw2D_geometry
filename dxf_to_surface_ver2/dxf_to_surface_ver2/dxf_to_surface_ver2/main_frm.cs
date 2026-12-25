using dxf_to_surface_ver2.src.global_variables;
using dxf_to_surface_ver2.src.model_store;
using dxf_to_surface_ver2.src.model_store.geom_objects;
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
using dxf_to_surface_ver2.other_windows;


namespace dxf_to_surface_ver2
{
    public partial class main_frm : Form
    {
        // main model data store
        public modeldata_store modeldata;

        // Zoom To Fit 
        private Timer zoomToFitTimer;


        // Drawing area Axis data store
        public axisdata_store axisdata;

        // Forms
        private edgeconstraint_frm edgeconstraint_Form;
        private surfaceconstraint_frm surfaceconstraint_Form;

        private nodeconstraint_frm nodeconstraint_Form;


        public main_frm()
        {
            InitializeComponent();

            modeldata = new modeldata_store();
            axisdata = new axisdata_store();


            zoomToFitTimer = new Timer();
            zoomToFitTimer.Interval = 10;
            zoomToFitTimer.Tick += ZoomToFitTimer_Tick;

            Application.Idle += OnApplicationIdle;

        }


        private void main_frm_Load(object sender, EventArgs e)
        {
            // Initialize the GLControl in the Load event
            // Fill the gcontrol panel
            glControl_main_panel.BorderStyle = BorderStyle.Fixed3D;
            glControl_main_panel.Dock = DockStyle.Fill;

            // Create the main font atlas
            modeldata.InitializeModelGeom();

            gvariables_static.main_font.CreateAtlas("Calibri");

            axisdata.InitializeAxisData(glControl_main_panel.Width, glControl_main_panel.Height);

        }


        #region "glControl Main Panel Events"
        private void glControl_main_panel_Load(object sender, EventArgs e)
        {
            glControl_main_panel.MakeCurrent();


            // Paint the background
            Color clr_bg = gvariables_static.glcontrol_background_color;
            GL.ClearColor(((float)clr_bg.R / 255.0f),
                ((float)clr_bg.G / 255.0f),
                ((float)clr_bg.B / 255.0f),
                ((float)clr_bg.A / 255.0f));


            // Refresh the controller (doesnt do much.. nothing to draw)
            glControl_main_panel.Invalidate();
        }


        private void glControl_main_panel_Paint(object sender, PaintEventArgs e)
        {
            // Paint the drawing area (glControl_main)
            // Tell OpenGL to use MyGLControl
            glControl_main_panel.MakeCurrent();

            // GL.Enable(EnableCap.Multisample);
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(0, BlendingFactorSrc.SrcAlpha, BlendingFactorDest.OneMinusSrcAlpha);

            // Clear the background
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            modeldata.paint_model();

            // Draw the axis arrows
            axisdata.draw_axis_arrows();


            // OpenTK windows are what's known as "double-buffered". In essence, the window manages two buffers.
            // One is rendered to while the other is currently displayed by the window.
            // This avoids screen tearing, a visual artifact that can happen if the buffer is modified while being displayed.
            // After drawing, call this function to swap the buffers. If you don't, it won't display what you've rendered.
            glControl_main_panel.SwapBuffers();

            // Update the zoom value
            double zm_val = modeldata.graphic_events_control.zoom_val;
            toolStripStatusLabel_zoom_value.Text = "Zoom: " + (gvariables_static.RoundOff((int)(zm_val * 100))).ToString() + "%";

        }

        private void glControl_main_panel_SizeChanged(object sender, EventArgs e)
        {
            // Note: SizeChanged can fire before the OpenGL context exists (e.g., during form initialization, Load etc).
            if (glControl_main_panel == null || modeldata == null)
                return;

            // Update the size of the drawing area
            modeldata.graphic_events_control.update_drawing_area_size(glControl_main_panel.Width,
                glControl_main_panel.Height);

            axisdata.UpdateAxisArrowCenter(glControl_main_panel.Width, glControl_main_panel.Height);

            toolStripStatusLabel_zoom_value.Text = "Zoom: " + (gvariables_static.RoundOff((int)(1.0f * 100))).ToString() + "%";

            // Refresh the painting area
            glControl_main_panel.Invalidate();

        }

        private void glControl_main_panel_MouseEnter(object sender, EventArgs e)
        {
            // set the focus to enable zoom/ pan & zoom to fit
            glControl_main_panel.Focus();

        }

        private void glControl_main_panel_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                // Left button down
                modeldata.graphic_events_control.handleMouseLeftButtonClick(true, e.X, e.Y);

            }
            else if (e.Button == MouseButtons.Right)
            {
                // Right button down
                modeldata.graphic_events_control.handleMouseRightButtonClick(true, e.X, e.Y);

            }

            glControl_main_panel.Invalidate();
        }


        private void glControl_main_panel_MouseWheel(object sender, System.Windows.Forms.MouseEventArgs e)
        {
            // Mouse wheel
            modeldata.graphic_events_control.handleMouseScroll(e.Delta, e.X, e.Y);

            glControl_main_panel.Invalidate();

        }

        private void glControl_main_panel_MouseMove(object sender, MouseEventArgs e)
        {
            // Mouse move 
            modeldata.graphic_events_control.handleMouseMove(e.X, e.Y);

            glControl_main_panel.Invalidate();
        }

        private void glControl_main_panel_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                // Left button up
                modeldata.graphic_events_control.handleMouseLeftButtonClick(false, e.X, e.Y);

            }
            else if (e.Button == MouseButtons.Right)
            {
                // Right button up
                modeldata.graphic_events_control.handleMouseRightButtonClick(false, e.X, e.Y);

            }

            glControl_main_panel.Invalidate();


            // Update the Edge Constraint Form data
            if (modeldata.isEdgeConstraintUpdateInProgress == true)
            {
                edgeconstraint_Form.update_dataGridView();
                edgeconstraint_Form.update_selected_edge_list();
            }


            // Update the Node Constraint Form data
            if (modeldata.isNodeConstraintUpdateInProgress == true)
            {
                nodeconstraint_Form.update_dataGridView();
                nodeconstraint_Form.update_selected_node_list();
            }


            //// Update the Material Property Form data
            //if (modeldata.isMaterialUpdateInProgress == true)
            //{
            //    matprop_Form.update_selected_element_list();

            //}

            //// Update the Load Form data
            //if (modeldata.isLoadUpdateInProgress == true)
            //{
            //    load_Form.update_selected_node_list();

            //}

            //// Update the Nodal Constraint Form data
            //if (modeldata.isConstraintUpdateInProgress == true)
            //{
            //    constraint_Form.update_selected_node_list();

            //}

            //// Update the Result Annotation Form data
            //if (modeldata.isAnnotateResultInProgress == true)
            //{
            //    // Update the selected result points
            //    annotate_Form.updateSelectedResultPointsDataGridView();

            //}
        }


        private void glControl_main_panel_KeyDown(object sender, KeyEventArgs e)
        {
            // Keyboard Key Down
            modeldata.graphic_events_control.handleKeyboardAction(true, e.KeyValue);

            glControl_main_panel.Invalidate();

        }


        private void glControl_main_panel_KeyUp(object sender, KeyEventArgs e)
        {
            // Keyboard Key Up
            modeldata.graphic_events_control.handleKeyboardAction(false, e.KeyValue);

            glControl_main_panel.Invalidate();

            // If zoom-to-fit started, start the timer
            if (modeldata.graphic_events_control.isZoomToFitInProgress == true)
            {
                // Start the zoomToFit timer
                if (!zoomToFitTimer.Enabled)
                    zoomToFitTimer.Start();

            }

        }

        private void ZoomToFitTimer_Tick(object sender, EventArgs e)
        {
            glControl_ZoomToFitOperation();

        }

        private void glControl_ZoomToFitOperation()
        {
            // Refresh the glControl_main_panel as the zoom to fit operation in progress
            glControl_main_panel.Invalidate();

            if (modeldata.graphic_events_control.isZoomToFitInProgress == false)
            {
                // End the zoom to fit operation
                // Stop zoom-to-fit operation once done
                zoomToFitTimer.Stop();

            }

        }


        private bool IsApplicationIdle()
        {
            Message msg;
            return !gvariables_static.PeekMessage(out msg, IntPtr.Zero, 0, 0, 0);
        }

        private void OnApplicationIdle(object sender, EventArgs e)
        {
            while (IsApplicationIdle())
            {
                // modeldata.update_result_animation();   // Update animation
                glControl_main_panel.Invalidate(); // Redraw
            }
        }

        #endregion


        #region "Menu Events"

        private void importDXFFromLibreCADToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Title = "Import Model File",
                Filter = "DXF Files (*.dxf)|*.dxf|All Files (*.*)|*.*",
                // InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                string filePath = openFileDialog.FileName;

                try
                {

                    modeldata.importFile(filePath);

                    // Do something with the file content, e.g., parse the model
                    // MessageBox.Show("Model file loaded successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error reading binary file: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

            glControl_main_panel_SizeChanged(sender, e);

            glControl_main_panel.Refresh();
            glControl_main_panel.Invalidate();

        }

        private void exportFDMSurfaceToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if(modeldata.IsModelSet == false)
            {
                // MessageBox.Show("No model data to export. Please import a model first.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }


            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Title = "Export Model File",
                Filter = "FDMSurface Files (*.fdms)|*.fdms|All Files (*.*)|*.*",
                // InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };

            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                string filePath = saveFileDialog.FileName;
                try
                {
                    modeldata.exportBINFile(filePath);
                    // Do something with the file content, e.g., parse the model
                    // MessageBox.Show("Model file exported successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error writing binary file: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

        }



        private void importFDMSurfaceToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Title = "Import Model File",
                Filter = "FDMSurface Files (*.fdms)|*.fdms|All Files (*.*)|*.*",
                // InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                string filePath = openFileDialog.FileName;
                try
                {
                    modeldata.importBINFile(filePath);

                    modeldata.graphic_events_control.update_drawing_area_size(glControl_main_panel.Width,
                glControl_main_panel.Height);

                    // Do something with the file content, e.g., parse the model
                    // MessageBox.Show("Model file loaded successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error reading binary file: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }


        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Exit application
            this.Close();

        }


        private void nodeConstraintToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (modeldata.IsModelSet == false)
                return;


            // Check if nodeconstraint_Form is null or disposed
            if (nodeconstraint_Form == null || nodeconstraint_Form.IsDisposed)
            {
                nodeconstraint_Form = new nodeconstraint_frm(ref modeldata);

                // Make it behave like a tool window
                nodeconstraint_Form.FormBorderStyle = FormBorderStyle.SizableToolWindow;
                nodeconstraint_Form.ShowInTaskbar = false;
                nodeconstraint_Form.TopLevel = true;
                nodeconstraint_Form.Owner = this;


                // Set the start position to manual so we can control placement
                nodeconstraint_Form.StartPosition = FormStartPosition.Manual;

                // Center the form on the parent
                CenterFormOnParent(nodeconstraint_Form);
            }

            // Turn on Flag Node Constraint update form is open
            modeldata.isNodeConstraintUpdateInProgress = true;
            modeldata.drawing_data.clear_selected_nodes();

            // Show the form
            if (!nodeconstraint_Form.Visible)
            {
                nodeconstraint_Form.update_dataGridView();
                nodeconstraint_Form.update_selected_node_list();
                nodeconstraint_Form.Show(this);
            }

            nodeconstraint_Form.BringToFront();

            glControl_main_panel.Invalidate();


        }


        private void edgeConstraintToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (modeldata.IsModelSet == false)
                return;


            // Check if edgeconstraint_Form is null or disposed
            if (edgeconstraint_Form == null || edgeconstraint_Form.IsDisposed)
            {
                edgeconstraint_Form = new edgeconstraint_frm(ref modeldata);

                // Make it behave like a tool window
                edgeconstraint_Form.FormBorderStyle = FormBorderStyle.SizableToolWindow;
                edgeconstraint_Form.ShowInTaskbar = false;
                edgeconstraint_Form.TopLevel = true;
                edgeconstraint_Form.Owner = this;


                // Set the start position to manual so we can control placement
                edgeconstraint_Form.StartPosition = FormStartPosition.Manual;

                // Center the form on the parent
                CenterFormOnParent(edgeconstraint_Form);
            }

            // Turn on Flag Edge Constraint update form is open
            modeldata.isEdgeConstraintUpdateInProgress = true;
            modeldata.drawing_data.clear_selected_edges();

            // Show the form
            if (!edgeconstraint_Form.Visible)
            {
                edgeconstraint_Form.update_dataGridView();
                edgeconstraint_Form.update_selected_edge_list();
                edgeconstraint_Form.Show(this);
            }

            edgeconstraint_Form.BringToFront();

            glControl_main_panel.Invalidate();


        }


        private void surfaceConstraintToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (modeldata.IsModelSet == false)
                return;


            // Check if surfaceconstraint_Form is null or disposed
            if (surfaceconstraint_Form == null || surfaceconstraint_Form.IsDisposed)
            {
                surfaceconstraint_Form = new surfaceconstraint_frm(ref modeldata);

                // Make it behave like a tool window
                surfaceconstraint_Form.FormBorderStyle = FormBorderStyle.SizableToolWindow;
                surfaceconstraint_Form.ShowInTaskbar = false;
                surfaceconstraint_Form.TopLevel = true;
                surfaceconstraint_Form.Owner = this;


                // Set the start position to manual so we can control placement
                surfaceconstraint_Form.StartPosition = FormStartPosition.Manual;

                // Center the form on the parent
                CenterFormOnParent(surfaceconstraint_Form);
            }

            // Turn on Flag Surface Constraint update form is open
            // modeldata.isSurfaceConstraintUpdateInProgress = true;
            modeldata.drawing_data.add_selected_surface(new List<int>()); // Clear the selected surfaces

            // Show the form
            if (!surfaceconstraint_Form.Visible)
            {
                surfaceconstraint_Form.update_dataGridView();
                // surfaceconstraint_Form.update_selected_surface_list();
                surfaceconstraint_Form.Show(this);
            }

            surfaceconstraint_Form.BringToFront();

            glControl_main_panel.Invalidate();


        }



        private void CenterFormOnParent(Form childForm)
        {
            // Helper method to center a form on its owner
            if (childForm.Owner == null)
                return;

            // Get the screen bounds of the parent form
            Screen parentScreen = Screen.FromControl(childForm.Owner);
            Rectangle parentBounds = childForm.Owner.Bounds;

            // Calculate center position relative to the parent form
            int x = parentBounds.X + (parentBounds.Width - childForm.Width) / 2;
            int y = parentBounds.Y + (parentBounds.Height - childForm.Height) / 2;

            // Ensure the form stays within the screen bounds
            Rectangle screenBounds = parentScreen.WorkingArea;

            // Adjust if the form would go off-screen
            if (x < screenBounds.Left)
                x = screenBounds.Left;
            if (y < screenBounds.Top)
                y = screenBounds.Top;
            if (x + childForm.Width > screenBounds.Right)
                x = screenBounds.Right - childForm.Width;
            if (y + childForm.Height > screenBounds.Bottom)
                y = screenBounds.Bottom - childForm.Height;

            childForm.Location = new Point(x, y);
        }




        #endregion



        #region "Call from Child Forms"

        public void CallFrom_constraint_frms()
        {
            modeldata.update_openTK_uniforms();

            glControl_main_panel.Invalidate();
        }



        #endregion

    }
}
