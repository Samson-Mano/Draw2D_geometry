namespace dxf_to_surface_ver2.other_windows
{
    partial class edgeconstraint_frm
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
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(edgeconstraint_frm));
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.rectangleSelectionToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.circleSelectionToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.dataGridView_edgedata = new System.Windows.Forms.DataGridView();
            this.Column_primitivetype = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Column_primitiveID = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Column_data = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.menuStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView_edgedata)).BeginInit();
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
            this.menuStrip1.Size = new System.Drawing.Size(786, 28);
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
            // dataGridView_edgedata
            // 
            this.dataGridView_edgedata.AllowUserToAddRows = false;
            this.dataGridView_edgedata.AllowUserToDeleteRows = false;
            this.dataGridView_edgedata.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dataGridView_edgedata.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridView_edgedata.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.Column_primitivetype,
            this.Column_primitiveID,
            this.Column_data});
            this.dataGridView_edgedata.Location = new System.Drawing.Point(12, 41);
            this.dataGridView_edgedata.Name = "dataGridView_edgedata";
            this.dataGridView_edgedata.ReadOnly = true;
            this.dataGridView_edgedata.RowHeadersWidth = 51;
            this.dataGridView_edgedata.RowTemplate.Height = 24;
            this.dataGridView_edgedata.Size = new System.Drawing.Size(762, 565);
            this.dataGridView_edgedata.TabIndex = 8;
            // 
            // Column_primitivetype
            // 
            this.Column_primitivetype.HeaderText = "Primitive Type";
            this.Column_primitivetype.MinimumWidth = 6;
            this.Column_primitivetype.Name = "Column_primitivetype";
            this.Column_primitivetype.ReadOnly = true;
            this.Column_primitivetype.Width = 125;
            // 
            // Column_primitiveID
            // 
            this.Column_primitiveID.HeaderText = "Primitive ID";
            this.Column_primitiveID.MinimumWidth = 6;
            this.Column_primitiveID.Name = "Column_primitiveID";
            this.Column_primitiveID.ReadOnly = true;
            this.Column_primitiveID.Width = 125;
            // 
            // Column_data
            // 
            dataGridViewCellStyle1.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.Column_data.DefaultCellStyle = dataGridViewCellStyle1;
            this.Column_data.HeaderText = "Data";
            this.Column_data.MinimumWidth = 6;
            this.Column_data.Name = "Column_data";
            this.Column_data.ReadOnly = true;
            this.Column_data.Width = 400;
            // 
            // edgeconstraint_frm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(11F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(786, 618);
            this.Controls.Add(this.dataGridView_edgedata);
            this.Controls.Add(this.menuStrip1);
            this.Font = new System.Drawing.Font("Verdana", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(4);
            this.MinimumSize = new System.Drawing.Size(800, 665);
            this.Name = "edgeconstraint_frm";
            this.Opacity = 0.85D;
            this.Text = "Edge Constraint";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.edgeconstraint_frm_FormClosing);
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView_edgedata)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem rectangleSelectionToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem circleSelectionToolStripMenuItem;
        private System.Windows.Forms.DataGridView dataGridView_edgedata;
        private System.Windows.Forms.DataGridViewTextBoxColumn Column_primitivetype;
        private System.Windows.Forms.DataGridViewTextBoxColumn Column_primitiveID;
        private System.Windows.Forms.DataGridViewTextBoxColumn Column_data;
    }
}