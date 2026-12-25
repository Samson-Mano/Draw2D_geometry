namespace dxf_to_surface_ver2.other_windows
{
    partial class surfaceconstraint_frm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(surfaceconstraint_frm));
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.rectangleSelectionToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.circleSelectionToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.dataGridView_surfacedata = new System.Windows.Forms.DataGridView();
            this.Column_surfaceids = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Column_nodeptids = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Column_halfedgeids = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Column_nestedsurfaceids = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Column_nestedhalfedgeids = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Column_surfacearea = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.menuStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView_surfacedata)).BeginInit();
            this.SuspendLayout();
            // 
            // menuStrip1
            // 
            this.menuStrip1.ImageScalingSize = new System.Drawing.Size(20, 20);
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.rectangleSelectionToolStripMenuItem,
            this.circleSelectionToolStripMenuItem});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(862, 28);
            this.menuStrip1.TabIndex = 7;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // rectangleSelectionToolStripMenuItem
            // 
            this.rectangleSelectionToolStripMenuItem.Checked = true;
            this.rectangleSelectionToolStripMenuItem.CheckState = System.Windows.Forms.CheckState.Checked;
            this.rectangleSelectionToolStripMenuItem.Name = "rectangleSelectionToolStripMenuItem";
            this.rectangleSelectionToolStripMenuItem.Size = new System.Drawing.Size(154, 24);
            this.rectangleSelectionToolStripMenuItem.Text = "Rectangle Selection";
            this.rectangleSelectionToolStripMenuItem.Click += new System.EventHandler(this.rectangleSelectionToolStripMenuItem_Click);
            // 
            // circleSelectionToolStripMenuItem
            // 
            this.circleSelectionToolStripMenuItem.Name = "circleSelectionToolStripMenuItem";
            this.circleSelectionToolStripMenuItem.Size = new System.Drawing.Size(125, 24);
            this.circleSelectionToolStripMenuItem.Text = "Circle Selection";
            this.circleSelectionToolStripMenuItem.Click += new System.EventHandler(this.circleSelectionToolStripMenuItem_Click);
            // 
            // dataGridView_surfacedata
            // 
            this.dataGridView_surfacedata.AllowUserToAddRows = false;
            this.dataGridView_surfacedata.AllowUserToDeleteRows = false;
            this.dataGridView_surfacedata.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dataGridView_surfacedata.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridView_surfacedata.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.Column_surfaceids,
            this.Column_nodeptids,
            this.Column_halfedgeids,
            this.Column_nestedsurfaceids,
            this.Column_nestedhalfedgeids,
            this.Column_surfacearea});
            this.dataGridView_surfacedata.Location = new System.Drawing.Point(12, 40);
            this.dataGridView_surfacedata.Name = "dataGridView_surfacedata";
            this.dataGridView_surfacedata.ReadOnly = true;
            this.dataGridView_surfacedata.RowHeadersWidth = 51;
            this.dataGridView_surfacedata.RowTemplate.Height = 24;
            this.dataGridView_surfacedata.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dataGridView_surfacedata.Size = new System.Drawing.Size(838, 544);
            this.dataGridView_surfacedata.TabIndex = 8;
            this.dataGridView_surfacedata.SelectionChanged += new System.EventHandler(this.dataGridView_surfacedata_SelectionChanged);
            // 
            // Column_surfaceids
            // 
            this.Column_surfaceids.HeaderText = "Surface ID";
            this.Column_surfaceids.MinimumWidth = 6;
            this.Column_surfaceids.Name = "Column_surfaceids";
            this.Column_surfaceids.ReadOnly = true;
            this.Column_surfaceids.Width = 125;
            // 
            // Column_nodeptids
            // 
            this.Column_nodeptids.HeaderText = "Node Pt IDs";
            this.Column_nodeptids.MinimumWidth = 6;
            this.Column_nodeptids.Name = "Column_nodeptids";
            this.Column_nodeptids.ReadOnly = true;
            this.Column_nodeptids.Width = 125;
            // 
            // Column_halfedgeids
            // 
            this.Column_halfedgeids.HeaderText = "Outer Halfedge IDs";
            this.Column_halfedgeids.MinimumWidth = 6;
            this.Column_halfedgeids.Name = "Column_halfedgeids";
            this.Column_halfedgeids.ReadOnly = true;
            this.Column_halfedgeids.Width = 125;
            // 
            // Column_nestedsurfaceids
            // 
            this.Column_nestedsurfaceids.HeaderText = "Nested Surface IDs";
            this.Column_nestedsurfaceids.MinimumWidth = 6;
            this.Column_nestedsurfaceids.Name = "Column_nestedsurfaceids";
            this.Column_nestedsurfaceids.ReadOnly = true;
            this.Column_nestedsurfaceids.Width = 125;
            // 
            // Column_nestedhalfedgeids
            // 
            this.Column_nestedhalfedgeids.HeaderText = "Nested Halfedge IDs";
            this.Column_nestedhalfedgeids.MinimumWidth = 6;
            this.Column_nestedhalfedgeids.Name = "Column_nestedhalfedgeids";
            this.Column_nestedhalfedgeids.ReadOnly = true;
            this.Column_nestedhalfedgeids.Width = 125;
            // 
            // Column_surfacearea
            // 
            this.Column_surfacearea.HeaderText = "Surface Area";
            this.Column_surfacearea.MinimumWidth = 6;
            this.Column_surfacearea.Name = "Column_surfacearea";
            this.Column_surfacearea.ReadOnly = true;
            this.Column_surfacearea.Width = 125;
            // 
            // surfaceconstraint_frm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(11F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(862, 596);
            this.Controls.Add(this.dataGridView_surfacedata);
            this.Controls.Add(this.menuStrip1);
            this.Font = new System.Drawing.Font("Verdana", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(4);
            this.MaximumSize = new System.Drawing.Size(880, 900);
            this.MinimumSize = new System.Drawing.Size(880, 500);
            this.Name = "surfaceconstraint_frm";
            this.Opacity = 0.85D;
            this.Text = "Surface Constraint";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.surfaceconstraint_frm_FormClosing);
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView_surfacedata)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem rectangleSelectionToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem circleSelectionToolStripMenuItem;
        private System.Windows.Forms.DataGridView dataGridView_surfacedata;
        private System.Windows.Forms.DataGridViewTextBoxColumn Column_surfaceids;
        private System.Windows.Forms.DataGridViewTextBoxColumn Column_nodeptids;
        private System.Windows.Forms.DataGridViewTextBoxColumn Column_halfedgeids;
        private System.Windows.Forms.DataGridViewTextBoxColumn Column_nestedsurfaceids;
        private System.Windows.Forms.DataGridViewTextBoxColumn Column_nestedhalfedgeids;
        private System.Windows.Forms.DataGridViewTextBoxColumn Column_surfacearea;
    }
}