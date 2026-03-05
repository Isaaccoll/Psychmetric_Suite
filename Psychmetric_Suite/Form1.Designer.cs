namespace Psychmetric_Suite
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            menuStrip1 = new MenuStrip();
            fileToolStripMenuItem = new ToolStripMenuItem();
            exitToolStripMenuItem = new ToolStripMenuItem();
            toolsToolStripMenuItem = new ToolStripMenuItem();
            groupBourdonTestToolStripMenuItem = new ToolStripMenuItem();
            tEAOccTestToolStripMenuItem = new ToolStripMenuItem();
            sCAATTestToolStripMenuItem = new ToolStripMenuItem();
            wAFVVigiToolStripMenuItem = new ToolStripMenuItem();
            systemToolStripMenuItem = new ToolStripMenuItem();
            menuStrip1.SuspendLayout();
            SuspendLayout();
            // 
            // menuStrip1
            // 
            menuStrip1.Items.AddRange(new ToolStripItem[] { fileToolStripMenuItem, toolsToolStripMenuItem, systemToolStripMenuItem });
            menuStrip1.Location = new Point(0, 0);
            menuStrip1.Name = "menuStrip1";
            menuStrip1.Size = new Size(800, 24);
            menuStrip1.TabIndex = 0;
            menuStrip1.Text = "menuStrip1";
            // 
            // fileToolStripMenuItem
            // 
            fileToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { exitToolStripMenuItem });
            fileToolStripMenuItem.Name = "fileToolStripMenuItem";
            fileToolStripMenuItem.Size = new Size(37, 20);
            fileToolStripMenuItem.Text = "File";
            // 
            // exitToolStripMenuItem
            // 
            exitToolStripMenuItem.Name = "exitToolStripMenuItem";
            exitToolStripMenuItem.Size = new Size(92, 22);
            exitToolStripMenuItem.Text = "Exit";
            // 
            // toolsToolStripMenuItem
            // 
            toolsToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { groupBourdonTestToolStripMenuItem, tEAOccTestToolStripMenuItem, sCAATTestToolStripMenuItem, wAFVVigiToolStripMenuItem });
            toolsToolStripMenuItem.Name = "toolsToolStripMenuItem";
            toolsToolStripMenuItem.Size = new Size(45, 20);
            toolsToolStripMenuItem.Text = "Tests";
            toolsToolStripMenuItem.Click += toolsToolStripMenuItem_Click;
            // 
            // groupBourdonTestToolStripMenuItem
            // 
            groupBourdonTestToolStripMenuItem.Name = "groupBourdonTestToolStripMenuItem";
            groupBourdonTestToolStripMenuItem.Size = new Size(180, 22);
            groupBourdonTestToolStripMenuItem.Text = "Group Bourdon Test";
            groupBourdonTestToolStripMenuItem.Click += groupBourdonTestToolStripMenuItem_Click;
            // 
            // tEAOccTestToolStripMenuItem
            // 
            tEAOccTestToolStripMenuItem.Name = "tEAOccTestToolStripMenuItem";
            tEAOccTestToolStripMenuItem.Size = new Size(180, 22);
            tEAOccTestToolStripMenuItem.Text = "TEA-Occ Test";
            tEAOccTestToolStripMenuItem.Click += tEAOccTestToolStripMenuItem_Click;
            // 
            // sCAATTestToolStripMenuItem
            // 
            sCAATTestToolStripMenuItem.Name = "sCAATTestToolStripMenuItem";
            sCAATTestToolStripMenuItem.Size = new Size(180, 22);
            sCAATTestToolStripMenuItem.Text = "SCAAT Test";
            sCAATTestToolStripMenuItem.Click += sCAATTestToolStripMenuItem_Click;
            // 
            // wAFVVigiToolStripMenuItem
            // 
            wAFVVigiToolStripMenuItem.Name = "wAFVVigiToolStripMenuItem";
            wAFVVigiToolStripMenuItem.Size = new Size(180, 22);
            wAFVVigiToolStripMenuItem.Text = "WAFV Vigi";
            wAFVVigiToolStripMenuItem.Click += wAFVVigiToolStripMenuItem_Click;
            // 
            // systemToolStripMenuItem
            // 
            systemToolStripMenuItem.Name = "systemToolStripMenuItem";
            systemToolStripMenuItem.Size = new Size(57, 20);
            systemToolStripMenuItem.Text = "System";
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(menuStrip1);
            MainMenuStrip = menuStrip1;
            Name = "Form1";
            Text = "Psychmetric Tests";
            Load += Form1_Load;
            menuStrip1.ResumeLayout(false);
            menuStrip1.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private MenuStrip menuStrip1;
        private ToolStripMenuItem fileToolStripMenuItem;
        private ToolStripMenuItem exitToolStripMenuItem;
        private ToolStripMenuItem toolsToolStripMenuItem;
        private ToolStripMenuItem groupBourdonTestToolStripMenuItem;
        private ToolStripMenuItem tEAOccTestToolStripMenuItem;
        private ToolStripMenuItem sCAATTestToolStripMenuItem;
        private ToolStripMenuItem wAFVVigiToolStripMenuItem;
        private ToolStripMenuItem systemToolStripMenuItem;
    }
}
