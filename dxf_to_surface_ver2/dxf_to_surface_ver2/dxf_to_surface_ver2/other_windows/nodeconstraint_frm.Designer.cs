namespace dxf_to_surface_ver2.other_windows
{
    partial class nodeconstraint_frm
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(nodeconstraint_frm));
            this.rectangleSelectionToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.circleSelectionToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.dataGridView_nodedata = new System.Windows.Forms.DataGridView();
            this.Column_nodeid = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Column_nodecoord = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.menuStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView_nodedata)).BeginInit();
            this.SuspendLayout();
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
            // menuStrip1
            // 
            this.menuStrip1.ImageScalingSize = new System.Drawing.Size(20, 20);
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.rectangleSelectionToolStripMenuItem,
            this.circleSelectionToolStripMenuItem});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Padding = new System.Windows.Forms.Padding(11, 2, 0, 2);
            this.menuStrip1.Size = new System.Drawing.Size(543, 28);
            this.menuStrip1.TabIndex = 8;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // dataGridView_nodedata
            // 
            this.dataGridView_nodedata.AllowUserToAddRows = false;
            this.dataGridView_nodedata.AllowUserToDeleteRows = false;
            this.dataGridView_nodedata.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dataGridView_nodedata.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridView_nodedata.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.Column_nodeid,
            this.Column_nodecoord});
            this.dataGridView_nodedata.Location = new System.Drawing.Point(13, 42);
            this.dataGridView_nodedata.Margin = new System.Windows.Forms.Padding(4);
            this.dataGridView_nodedata.Name = "dataGridView_nodedata";
            this.dataGridView_nodedata.ReadOnly = true;
            this.dataGridView_nodedata.RowHeadersWidth = 51;
            this.dataGridView_nodedata.RowTemplate.Height = 24;
            this.dataGridView_nodedata.Size = new System.Drawing.Size(517, 349);
            this.dataGridView_nodedata.TabIndex = 9;
            // 
            // Column_nodeid
            // 
            this.Column_nodeid.HeaderText = "Node ID";
            this.Column_nodeid.MinimumWidth = 6;
            this.Column_nodeid.Name = "Column_nodeid";
            this.Column_nodeid.ReadOnly = true;
            this.Column_nodeid.Width = 125;
            // 
            // Column_nodecoord
            // 
            this.Column_nodecoord.HeaderText = "Node Coordinates";
            this.Column_nodecoord.MinimumWidth = 6;
            this.Column_nodecoord.Name = "Column_nodecoord";
            this.Column_nodecoord.ReadOnly = true;
            this.Column_nodecoord.Width = 250;
            // 
            // nodeconstraint_frm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(11F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(543, 404);
            this.Controls.Add(this.dataGridView_nodedata);
            this.Controls.Add(this.menuStrip1);
            this.Font = new System.Drawing.Font("Verdana", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(4);
            this.MaximumSize = new System.Drawing.Size(561, 451);
            this.MinimumSize = new System.Drawing.Size(560, 450);
            this.Name = "nodeconstraint_frm";
            this.Opacity = 0.85D;
            this.Text = "Node Constraint";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.nodeconstraint_frm_FormClosing);
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView_nodedata)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.ToolStripMenuItem rectangleSelectionToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem circleSelectionToolStripMenuItem;
        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.DataGridView dataGridView_nodedata;
        private System.Windows.Forms.DataGridViewTextBoxColumn Column_nodeid;
        private System.Windows.Forms.DataGridViewTextBoxColumn Column_nodecoord;
    }
}