namespace SeriesOrganizer
{
    partial class Main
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Main));
            this.MainTable = new System.Windows.Forms.TableLayoutPanel();
            this.MainMenu = new System.Windows.Forms.MenuStrip();
            this.MenuFile = new System.Windows.Forms.ToolStripMenuItem();
            this.MenuExit = new System.Windows.Forms.ToolStripMenuItem();
            this.MenuSeries = new System.Windows.Forms.ToolStripMenuItem();
            this.ButtonManageSeries = new System.Windows.Forms.ToolStripMenuItem();
            this.panel1 = new System.Windows.Forms.Panel();
            this.ButtonCopySeries = new System.Windows.Forms.Button();
            this.ButtonOrganize = new System.Windows.Forms.Button();
            this.ButtonBrowseTarget = new System.Windows.Forms.Button();
            this.FieldTargetFolder = new System.Windows.Forms.TextBox();
            this.LabelTargetFolder = new System.Windows.Forms.Label();
            this.ButtonScan = new System.Windows.Forms.Button();
            this.ButtonBrowseRoot = new System.Windows.Forms.Button();
            this.FieldRootFolder = new System.Windows.Forms.TextBox();
            this.LabelRootFolder = new System.Windows.Forms.Label();
            this.SeriesList = new BrightIdeasSoftware.ObjectListView();
            this.ColName = ((BrightIdeasSoftware.OLVColumn)(new BrightIdeasSoftware.OLVColumn()));
            this.ColSeason = ((BrightIdeasSoftware.OLVColumn)(new BrightIdeasSoftware.OLVColumn()));
            this.ColEpisode = ((BrightIdeasSoftware.OLVColumn)(new BrightIdeasSoftware.OLVColumn()));
            this.ColFile = ((BrightIdeasSoftware.OLVColumn)(new BrightIdeasSoftware.OLVColumn()));
            this.ColPrettyFilename = ((BrightIdeasSoftware.OLVColumn)(new BrightIdeasSoftware.OLVColumn()));
            this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
            this.ButtonUnrecognized = new System.Windows.Forms.Button();
            this.LabelStatus = new System.Windows.Forms.Label();
            this.FolderBrowser = new System.Windows.Forms.FolderBrowserDialog();
            this.BtnCleanUp = new System.Windows.Forms.Button();
            this.MainTable.SuspendLayout();
            this.MainMenu.SuspendLayout();
            this.panel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.SeriesList)).BeginInit();
            this.tableLayoutPanel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // MainTable
            // 
            this.MainTable.ColumnCount = 1;
            this.MainTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.MainTable.Controls.Add(this.MainMenu, 0, 0);
            this.MainTable.Controls.Add(this.panel1, 0, 1);
            this.MainTable.Controls.Add(this.SeriesList, 0, 2);
            this.MainTable.Controls.Add(this.tableLayoutPanel1, 0, 3);
            this.MainTable.Dock = System.Windows.Forms.DockStyle.Fill;
            this.MainTable.Location = new System.Drawing.Point(0, 0);
            this.MainTable.Name = "MainTable";
            this.MainTable.RowCount = 4;
            this.MainTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 26F));
            this.MainTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 80F));
            this.MainTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.MainTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.MainTable.Size = new System.Drawing.Size(1015, 410);
            this.MainTable.TabIndex = 0;
            // 
            // MainMenu
            // 
            this.MainMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.MenuFile,
            this.MenuSeries});
            this.MainMenu.Location = new System.Drawing.Point(0, 0);
            this.MainMenu.Name = "MainMenu";
            this.MainMenu.Size = new System.Drawing.Size(1015, 24);
            this.MainMenu.TabIndex = 0;
            this.MainMenu.Text = "menuStrip1";
            // 
            // MenuFile
            // 
            this.MenuFile.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.MenuExit});
            this.MenuFile.Name = "MenuFile";
            this.MenuFile.Size = new System.Drawing.Size(37, 20);
            this.MenuFile.Text = "&File";
            // 
            // MenuExit
            // 
            this.MenuExit.Name = "MenuExit";
            this.MenuExit.Size = new System.Drawing.Size(93, 22);
            this.MenuExit.Text = "E&xit";
            this.MenuExit.Click += new System.EventHandler(this.Handle_MenuExitClick);
            // 
            // MenuSeries
            // 
            this.MenuSeries.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.ButtonManageSeries});
            this.MenuSeries.Name = "MenuSeries";
            this.MenuSeries.Size = new System.Drawing.Size(49, 20);
            this.MenuSeries.Text = "Series";
            // 
            // ButtonManageSeries
            // 
            this.ButtonManageSeries.Name = "ButtonManageSeries";
            this.ButtonManageSeries.Size = new System.Drawing.Size(150, 22);
            this.ButtonManageSeries.Text = "Manage Series";
            this.ButtonManageSeries.Click += new System.EventHandler(this.ButtonManageSeries_Click);
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.BtnCleanUp);
            this.panel1.Controls.Add(this.ButtonCopySeries);
            this.panel1.Controls.Add(this.ButtonOrganize);
            this.panel1.Controls.Add(this.ButtonBrowseTarget);
            this.panel1.Controls.Add(this.FieldTargetFolder);
            this.panel1.Controls.Add(this.LabelTargetFolder);
            this.panel1.Controls.Add(this.ButtonScan);
            this.panel1.Controls.Add(this.ButtonBrowseRoot);
            this.panel1.Controls.Add(this.FieldRootFolder);
            this.panel1.Controls.Add(this.LabelRootFolder);
            this.panel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel1.Location = new System.Drawing.Point(3, 29);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1009, 74);
            this.panel1.TabIndex = 1;
            // 
            // ButtonCopySeries
            // 
            this.ButtonCopySeries.Enabled = false;
            this.ButtonCopySeries.Location = new System.Drawing.Point(643, 8);
            this.ButtonCopySeries.Name = "ButtonCopySeries";
            this.ButtonCopySeries.Size = new System.Drawing.Size(90, 48);
            this.ButtonCopySeries.TabIndex = 7;
            this.ButtonCopySeries.Text = "3) Copy...";
            this.ButtonCopySeries.UseVisualStyleBackColor = true;
            this.ButtonCopySeries.Click += new System.EventHandler(this.ButtonCopySeries_Click);
            // 
            // ButtonOrganize
            // 
            this.ButtonOrganize.Enabled = false;
            this.ButtonOrganize.Location = new System.Drawing.Point(531, 34);
            this.ButtonOrganize.Name = "ButtonOrganize";
            this.ButtonOrganize.Size = new System.Drawing.Size(82, 23);
            this.ButtonOrganize.TabIndex = 0;
            this.ButtonOrganize.Text = "2) Organize";
            this.ButtonOrganize.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.ButtonOrganize.UseVisualStyleBackColor = true;
            this.ButtonOrganize.Click += new System.EventHandler(this.Handle_ButtonOrganize_Click);
            // 
            // ButtonBrowseTarget
            // 
            this.ButtonBrowseTarget.Location = new System.Drawing.Point(451, 34);
            this.ButtonBrowseTarget.Name = "ButtonBrowseTarget";
            this.ButtonBrowseTarget.Size = new System.Drawing.Size(75, 23);
            this.ButtonBrowseTarget.TabIndex = 6;
            this.ButtonBrowseTarget.Text = "Browse...";
            this.ButtonBrowseTarget.UseVisualStyleBackColor = true;
            this.ButtonBrowseTarget.Click += new System.EventHandler(this.Handle_ButtonBrowseTarget_Click);
            // 
            // FieldTargetFolder
            // 
            this.FieldTargetFolder.Location = new System.Drawing.Point(106, 36);
            this.FieldTargetFolder.Name = "FieldTargetFolder";
            this.FieldTargetFolder.Size = new System.Drawing.Size(339, 20);
            this.FieldTargetFolder.TabIndex = 5;
            // 
            // LabelTargetFolder
            // 
            this.LabelTargetFolder.AutoSize = true;
            this.LabelTargetFolder.Location = new System.Drawing.Point(26, 38);
            this.LabelTargetFolder.Name = "LabelTargetFolder";
            this.LabelTargetFolder.Size = new System.Drawing.Size(67, 13);
            this.LabelTargetFolder.TabIndex = 4;
            this.LabelTargetFolder.Text = "Target folder";
            // 
            // ButtonScan
            // 
            this.ButtonScan.Enabled = false;
            this.ButtonScan.Location = new System.Drawing.Point(531, 8);
            this.ButtonScan.Name = "ButtonScan";
            this.ButtonScan.Size = new System.Drawing.Size(82, 23);
            this.ButtonScan.TabIndex = 3;
            this.ButtonScan.Text = "1) Scan";
            this.ButtonScan.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.ButtonScan.UseVisualStyleBackColor = true;
            this.ButtonScan.Click += new System.EventHandler(this.Handle_ButtonScan_Click);
            // 
            // ButtonBrowseRoot
            // 
            this.ButtonBrowseRoot.Location = new System.Drawing.Point(451, 8);
            this.ButtonBrowseRoot.Name = "ButtonBrowseRoot";
            this.ButtonBrowseRoot.Size = new System.Drawing.Size(75, 23);
            this.ButtonBrowseRoot.TabIndex = 2;
            this.ButtonBrowseRoot.Text = "Browse...";
            this.ButtonBrowseRoot.UseVisualStyleBackColor = true;
            this.ButtonBrowseRoot.Click += new System.EventHandler(this.Handle_ButtonBrowse_Click);
            // 
            // FieldRootFolder
            // 
            this.FieldRootFolder.Location = new System.Drawing.Point(106, 10);
            this.FieldRootFolder.Name = "FieldRootFolder";
            this.FieldRootFolder.Size = new System.Drawing.Size(339, 20);
            this.FieldRootFolder.TabIndex = 1;
            // 
            // LabelRootFolder
            // 
            this.LabelRootFolder.AutoSize = true;
            this.LabelRootFolder.Location = new System.Drawing.Point(34, 13);
            this.LabelRootFolder.Name = "LabelRootFolder";
            this.LabelRootFolder.Size = new System.Drawing.Size(59, 13);
            this.LabelRootFolder.TabIndex = 0;
            this.LabelRootFolder.Text = "Root folder";
            // 
            // SeriesList
            // 
            this.SeriesList.AllColumns.Add(this.ColName);
            this.SeriesList.AllColumns.Add(this.ColSeason);
            this.SeriesList.AllColumns.Add(this.ColEpisode);
            this.SeriesList.AllColumns.Add(this.ColFile);
            this.SeriesList.AllColumns.Add(this.ColPrettyFilename);
            this.SeriesList.CellEditUseWholeCell = false;
            this.SeriesList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.ColName,
            this.ColSeason,
            this.ColEpisode,
            this.ColFile,
            this.ColPrettyFilename});
            this.SeriesList.Cursor = System.Windows.Forms.Cursors.Default;
            this.SeriesList.Dock = System.Windows.Forms.DockStyle.Fill;
            this.SeriesList.GridLines = true;
            this.SeriesList.Location = new System.Drawing.Point(3, 109);
            this.SeriesList.Name = "SeriesList";
            this.SeriesList.Size = new System.Drawing.Size(1009, 262);
            this.SeriesList.TabIndex = 2;
            this.SeriesList.UseCompatibleStateImageBehavior = false;
            this.SeriesList.View = System.Windows.Forms.View.Details;
            // 
            // ColName
            // 
            this.ColName.AspectName = "Name";
            this.ColName.Text = "Name";
            this.ColName.Width = 237;
            // 
            // ColSeason
            // 
            this.ColSeason.AspectName = "SeasonNumber";
            this.ColSeason.Text = "Season";
            // 
            // ColEpisode
            // 
            this.ColEpisode.AspectName = "EpisodeNumber";
            this.ColEpisode.Text = "Episode";
            this.ColEpisode.Width = 63;
            // 
            // ColFile
            // 
            this.ColFile.AspectName = "FileName";
            this.ColFile.Text = "Filename";
            this.ColFile.Width = 287;
            // 
            // ColPrettyFilename
            // 
            this.ColPrettyFilename.AspectName = "PrettyFilename";
            this.ColPrettyFilename.Text = "Prettified";
            this.ColPrettyFilename.Width = 288;
            // 
            // tableLayoutPanel1
            // 
            this.tableLayoutPanel1.ColumnCount = 2;
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tableLayoutPanel1.Controls.Add(this.ButtonUnrecognized, 1, 0);
            this.tableLayoutPanel1.Controls.Add(this.LabelStatus, 0, 0);
            this.tableLayoutPanel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel1.Location = new System.Drawing.Point(3, 377);
            this.tableLayoutPanel1.Name = "tableLayoutPanel1";
            this.tableLayoutPanel1.RowCount = 1;
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel1.Size = new System.Drawing.Size(1009, 30);
            this.tableLayoutPanel1.TabIndex = 4;
            // 
            // ButtonUnrecognized
            // 
            this.ButtonUnrecognized.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.ButtonUnrecognized.AutoSize = true;
            this.ButtonUnrecognized.Enabled = false;
            this.ButtonUnrecognized.Location = new System.Drawing.Point(886, 3);
            this.ButtonUnrecognized.Name = "ButtonUnrecognized";
            this.ButtonUnrecognized.RightToLeft = System.Windows.Forms.RightToLeft.No;
            this.ButtonUnrecognized.Size = new System.Drawing.Size(120, 23);
            this.ButtonUnrecognized.TabIndex = 1;
            this.ButtonUnrecognized.Text = "Show unrecognized...";
            this.ButtonUnrecognized.UseVisualStyleBackColor = true;
            this.ButtonUnrecognized.Click += new System.EventHandler(this.Handle_ButtonUnrecognized_Click);
            // 
            // LabelStatus
            // 
            this.LabelStatus.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.LabelStatus.AutoSize = true;
            this.LabelStatus.Location = new System.Drawing.Point(3, 8);
            this.LabelStatus.Name = "LabelStatus";
            this.LabelStatus.Size = new System.Drawing.Size(65, 13);
            this.LabelStatus.TabIndex = 2;
            this.LabelStatus.Text = "{Status text}";
            // 
            // BtnCleanUp
            // 
            this.BtnCleanUp.Location = new System.Drawing.Point(753, 8);
            this.BtnCleanUp.Name = "BtnCleanUp";
            this.BtnCleanUp.Size = new System.Drawing.Size(99, 23);
            this.BtnCleanUp.TabIndex = 8;
            this.BtnCleanUp.Text = "4) Clean up";
            this.BtnCleanUp.UseVisualStyleBackColor = true;
            this.BtnCleanUp.Click += new System.EventHandler(this.Handle_BtnCleanUp_Click);
            // 
            // Main
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1015, 410);
            this.Controls.Add(this.MainTable);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MainMenuStrip = this.MainMenu;
            this.Name = "Main";
            this.Text = "Series organizer";
            this.MainTable.ResumeLayout(false);
            this.MainTable.PerformLayout();
            this.MainMenu.ResumeLayout(false);
            this.MainMenu.PerformLayout();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.SeriesList)).EndInit();
            this.tableLayoutPanel1.ResumeLayout(false);
            this.tableLayoutPanel1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel MainTable;
        private System.Windows.Forms.MenuStrip MainMenu;
        private System.Windows.Forms.ToolStripMenuItem MenuFile;
        private System.Windows.Forms.ToolStripMenuItem MenuExit;
        private System.Windows.Forms.FolderBrowserDialog FolderBrowser;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Button ButtonBrowseRoot;
        private System.Windows.Forms.TextBox FieldRootFolder;
        private System.Windows.Forms.Label LabelRootFolder;
        private System.Windows.Forms.Button ButtonScan;
        private BrightIdeasSoftware.ObjectListView SeriesList;
        private BrightIdeasSoftware.OLVColumn ColName;
        private BrightIdeasSoftware.OLVColumn ColEpisode;
        private System.Windows.Forms.Button ButtonOrganize;
        private BrightIdeasSoftware.OLVColumn ColSeason;
        private BrightIdeasSoftware.OLVColumn ColFile;
        private System.Windows.Forms.ToolStripMenuItem MenuSeries;
        private System.Windows.Forms.ToolStripMenuItem ButtonManageSeries;
        private System.Windows.Forms.Button ButtonUnrecognized;
        private System.Windows.Forms.Button ButtonBrowseTarget;
        private System.Windows.Forms.TextBox FieldTargetFolder;
        private System.Windows.Forms.Label LabelTargetFolder;
        private BrightIdeasSoftware.OLVColumn ColPrettyFilename;
        private System.Windows.Forms.Button ButtonCopySeries;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel1;
        private System.Windows.Forms.Label LabelStatus;
        private System.Windows.Forms.Button BtnCleanUp;
    }
}

