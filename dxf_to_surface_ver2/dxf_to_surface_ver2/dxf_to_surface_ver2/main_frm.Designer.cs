namespace dxf_to_surface_ver2
{
    partial class main_frm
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(main_frm));
            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.toolStripStatusLabel_zoom_value = new System.Windows.Forms.ToolStripStatusLabel();
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.fileToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.importDXFFromLibreCADToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.exportFDMSurfaceToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.exitToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.constraintToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.nodeConstraintToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.edgeConstraintToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.surfaceConstraintToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.glControl_main_panel = new OpenTK.GLControl();
            this.importFDMSurfaceToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.statusStrip1.SuspendLayout();
            this.menuStrip1.SuspendLayout();
            this.SuspendLayout();
            // 
            // statusStrip1
            // 
            this.statusStrip1.ImageScalingSize = new System.Drawing.Size(20, 20);
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.toolStripStatusLabel_zoom_value});
            this.statusStrip1.Location = new System.Drawing.Point(0, 626);
            this.statusStrip1.Name = "statusStrip1";
            this.statusStrip1.Padding = new System.Windows.Forms.Padding(1, 0, 13, 0);
            this.statusStrip1.Size = new System.Drawing.Size(1013, 26);
            this.statusStrip1.TabIndex = 2;
            this.statusStrip1.Text = "statusStrip1";
            // 
            // toolStripStatusLabel_zoom_value
            // 
            this.toolStripStatusLabel_zoom_value.Name = "toolStripStatusLabel_zoom_value";
            this.toolStripStatusLabel_zoom_value.Size = new System.Drawing.Size(92, 20);
            this.toolStripStatusLabel_zoom_value.Text = "Zoom: 100%";
            // 
            // menuStrip1
            // 
            this.menuStrip1.ImageScalingSize = new System.Drawing.Size(20, 20);
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.fileToolStripMenuItem,
            this.constraintToolStripMenuItem});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(1013, 28);
            this.menuStrip1.TabIndex = 3;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // fileToolStripMenuItem
            // 
            this.fileToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.importDXFFromLibreCADToolStripMenuItem,
            this.exportFDMSurfaceToolStripMenuItem,
            this.importFDMSurfaceToolStripMenuItem,
            this.exitToolStripMenuItem});
            this.fileToolStripMenuItem.Name = "fileToolStripMenuItem";
            this.fileToolStripMenuItem.Size = new System.Drawing.Size(46, 24);
            this.fileToolStripMenuItem.Text = "File";
            // 
            // importDXFFromLibreCADToolStripMenuItem
            // 
            this.importDXFFromLibreCADToolStripMenuItem.Name = "importDXFFromLibreCADToolStripMenuItem";
            this.importDXFFromLibreCADToolStripMenuItem.Size = new System.Drawing.Size(271, 26);
            this.importDXFFromLibreCADToolStripMenuItem.Text = "Import DXF from LibreCAD";
            this.importDXFFromLibreCADToolStripMenuItem.Click += new System.EventHandler(this.importDXFFromLibreCADToolStripMenuItem_Click);
            // 
            // exportFDMSurfaceToolStripMenuItem
            // 
            this.exportFDMSurfaceToolStripMenuItem.Name = "exportFDMSurfaceToolStripMenuItem";
            this.exportFDMSurfaceToolStripMenuItem.Size = new System.Drawing.Size(271, 26);
            this.exportFDMSurfaceToolStripMenuItem.Text = "Export FDM Surface";
            this.exportFDMSurfaceToolStripMenuItem.Click += new System.EventHandler(this.exportFDMSurfaceToolStripMenuItem_Click);
            // 
            // exitToolStripMenuItem
            // 
            this.exitToolStripMenuItem.Name = "exitToolStripMenuItem";
            this.exitToolStripMenuItem.Size = new System.Drawing.Size(271, 26);
            this.exitToolStripMenuItem.Text = "Exit";
            this.exitToolStripMenuItem.Click += new System.EventHandler(this.exitToolStripMenuItem_Click);
            // 
            // constraintToolStripMenuItem
            // 
            this.constraintToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.nodeConstraintToolStripMenuItem,
            this.edgeConstraintToolStripMenuItem,
            this.surfaceConstraintToolStripMenuItem});
            this.constraintToolStripMenuItem.Name = "constraintToolStripMenuItem";
            this.constraintToolStripMenuItem.Size = new System.Drawing.Size(90, 24);
            this.constraintToolStripMenuItem.Text = "Constraint";
            // 
            // nodeConstraintToolStripMenuItem
            // 
            this.nodeConstraintToolStripMenuItem.Name = "nodeConstraintToolStripMenuItem";
            this.nodeConstraintToolStripMenuItem.Size = new System.Drawing.Size(224, 26);
            this.nodeConstraintToolStripMenuItem.Text = "Node Constraint";
            this.nodeConstraintToolStripMenuItem.Click += new System.EventHandler(this.nodeConstraintToolStripMenuItem_Click);
            // 
            // edgeConstraintToolStripMenuItem
            // 
            this.edgeConstraintToolStripMenuItem.Name = "edgeConstraintToolStripMenuItem";
            this.edgeConstraintToolStripMenuItem.Size = new System.Drawing.Size(224, 26);
            this.edgeConstraintToolStripMenuItem.Text = "Edge Constraint";
            this.edgeConstraintToolStripMenuItem.Click += new System.EventHandler(this.edgeConstraintToolStripMenuItem_Click);
            // 
            // surfaceConstraintToolStripMenuItem
            // 
            this.surfaceConstraintToolStripMenuItem.Name = "surfaceConstraintToolStripMenuItem";
            this.surfaceConstraintToolStripMenuItem.Size = new System.Drawing.Size(224, 26);
            this.surfaceConstraintToolStripMenuItem.Text = "Surface Constraint";
            this.surfaceConstraintToolStripMenuItem.Click += new System.EventHandler(this.surfaceConstraintToolStripMenuItem_Click);
            // 
            // glControl_main_panel
            // 
            this.glControl_main_panel.BackColor = System.Drawing.Color.Black;
            this.glControl_main_panel.Location = new System.Drawing.Point(304, 189);
            this.glControl_main_panel.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.glControl_main_panel.Name = "glControl_main_panel";
            this.glControl_main_panel.Size = new System.Drawing.Size(360, 244);
            this.glControl_main_panel.TabIndex = 4;
            this.glControl_main_panel.VSync = false;
            this.glControl_main_panel.Load += new System.EventHandler(this.glControl_main_panel_Load);
            this.glControl_main_panel.SizeChanged += new System.EventHandler(this.glControl_main_panel_SizeChanged);
            this.glControl_main_panel.Paint += new System.Windows.Forms.PaintEventHandler(this.glControl_main_panel_Paint);
            this.glControl_main_panel.KeyDown += new System.Windows.Forms.KeyEventHandler(this.glControl_main_panel_KeyDown);
            this.glControl_main_panel.KeyUp += new System.Windows.Forms.KeyEventHandler(this.glControl_main_panel_KeyUp);
            this.glControl_main_panel.MouseDown += new System.Windows.Forms.MouseEventHandler(this.glControl_main_panel_MouseDown);
            this.glControl_main_panel.MouseEnter += new System.EventHandler(this.glControl_main_panel_MouseEnter);
            this.glControl_main_panel.MouseMove += new System.Windows.Forms.MouseEventHandler(this.glControl_main_panel_MouseMove);
            this.glControl_main_panel.MouseUp += new System.Windows.Forms.MouseEventHandler(this.glControl_main_panel_MouseUp);
            this.glControl_main_panel.MouseWheel += new System.Windows.Forms.MouseEventHandler(this.glControl_main_panel_MouseWheel);
            // 
            // importFDMSurfaceToolStripMenuItem
            // 
            this.importFDMSurfaceToolStripMenuItem.Name = "importFDMSurfaceToolStripMenuItem";
            this.importFDMSurfaceToolStripMenuItem.Size = new System.Drawing.Size(271, 26);
            this.importFDMSurfaceToolStripMenuItem.Text = "Import FDM Surface";
            this.importFDMSurfaceToolStripMenuItem.Click += new System.EventHandler(this.importFDMSurfaceToolStripMenuItem_Click);
            // 
            // main_frm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1013, 652);
            this.Controls.Add(this.glControl_main_panel);
            this.Controls.Add(this.statusStrip1);
            this.Controls.Add(this.menuStrip1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "main_frm";
            this.Text = "DXF to FDM Surface";
            this.Load += new System.EventHandler(this.main_frm_Load);
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.StatusStrip statusStrip1;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabel_zoom_value;
        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem fileToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem importDXFFromLibreCADToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exportFDMSurfaceToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exitToolStripMenuItem;
        private OpenTK.GLControl glControl_main_panel;
        private System.Windows.Forms.ToolStripMenuItem constraintToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem edgeConstraintToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem surfaceConstraintToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem nodeConstraintToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem importFDMSurfaceToolStripMenuItem;
    }
}

