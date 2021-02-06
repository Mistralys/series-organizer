namespace SeriesOrganizer
{
    partial class Series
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Series));
            this.MainTable = new System.Windows.Forms.TableLayoutPanel();
            this.MainToolbar = new System.Windows.Forms.ToolStrip();
            this.ButtonDeleteSelected = new System.Windows.Forms.ToolStripButton();
            this.SeriesList = new BrightIdeasSoftware.ObjectListView();
            this.ColName = ((BrightIdeasSoftware.OLVColumn)(new BrightIdeasSoftware.OLVColumn()));
            this.ColAliases = ((BrightIdeasSoftware.OLVColumn)(new BrightIdeasSoftware.OLVColumn()));
            this.FormTable = new System.Windows.Forms.TableLayoutPanel();
            this.LabelName = new System.Windows.Forms.Label();
            this.LabelAlias = new System.Windows.Forms.Label();
            this.FieldName = new System.Windows.Forms.TextBox();
            this.FieldAlias = new System.Windows.Forms.TextBox();
            this.ButtonAdd = new System.Windows.Forms.Button();
            this.flowLayoutPanel1 = new System.Windows.Forms.FlowLayoutPanel();
            this.ButtonClose = new System.Windows.Forms.Button();
            this.MainTable.SuspendLayout();
            this.MainToolbar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.SeriesList)).BeginInit();
            this.FormTable.SuspendLayout();
            this.flowLayoutPanel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // MainTable
            // 
            this.MainTable.ColumnCount = 1;
            this.MainTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.MainTable.Controls.Add(this.MainToolbar, 0, 0);
            this.MainTable.Controls.Add(this.SeriesList, 0, 1);
            this.MainTable.Controls.Add(this.FormTable, 0, 2);
            this.MainTable.Dock = System.Windows.Forms.DockStyle.Fill;
            this.MainTable.Location = new System.Drawing.Point(0, 0);
            this.MainTable.Name = "MainTable";
            this.MainTable.RowCount = 3;
            this.MainTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 26F));
            this.MainTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.MainTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 120F));
            this.MainTable.Size = new System.Drawing.Size(528, 445);
            this.MainTable.TabIndex = 0;
            // 
            // MainToolbar
            // 
            this.MainToolbar.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
            this.MainToolbar.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.ButtonDeleteSelected});
            this.MainToolbar.Location = new System.Drawing.Point(0, 0);
            this.MainToolbar.Name = "MainToolbar";
            this.MainToolbar.Size = new System.Drawing.Size(528, 25);
            this.MainToolbar.TabIndex = 0;
            this.MainToolbar.Text = "toolStrip1";
            // 
            // ButtonDeleteSelected
            // 
            this.ButtonDeleteSelected.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.ButtonDeleteSelected.Enabled = false;
            this.ButtonDeleteSelected.Image = ((System.Drawing.Image)(resources.GetObject("ButtonDeleteSelected.Image")));
            this.ButtonDeleteSelected.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.ButtonDeleteSelected.Name = "ButtonDeleteSelected";
            this.ButtonDeleteSelected.Size = new System.Drawing.Size(90, 22);
            this.ButtonDeleteSelected.Text = "Delete selected";
            this.ButtonDeleteSelected.Click += new System.EventHandler(this.Handle_ButtonDeleteSelected_Click);
            // 
            // SeriesList
            // 
            this.SeriesList.AllColumns.Add(this.ColName);
            this.SeriesList.AllColumns.Add(this.ColAliases);
            this.SeriesList.CellEditUseWholeCell = false;
            this.SeriesList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.ColName,
            this.ColAliases});
            this.SeriesList.Cursor = System.Windows.Forms.Cursors.Default;
            this.SeriesList.Dock = System.Windows.Forms.DockStyle.Fill;
            this.SeriesList.FullRowSelect = true;
            this.SeriesList.GridLines = true;
            this.SeriesList.HasCollapsibleGroups = false;
            this.SeriesList.Location = new System.Drawing.Point(3, 29);
            this.SeriesList.Name = "SeriesList";
            this.SeriesList.ShowGroups = false;
            this.SeriesList.Size = new System.Drawing.Size(522, 293);
            this.SeriesList.Sorting = System.Windows.Forms.SortOrder.Ascending;
            this.SeriesList.TabIndex = 1;
            this.SeriesList.UseCompatibleStateImageBehavior = false;
            this.SeriesList.View = System.Windows.Forms.View.Details;
            this.SeriesList.SelectedIndexChanged += new System.EventHandler(this.Handle_SeriesList_SelectedIndexChanged);
            // 
            // ColName
            // 
            this.ColName.AspectName = "Name";
            this.ColName.Text = "Name";
            this.ColName.Width = 181;
            // 
            // ColAliases
            // 
            this.ColAliases.AspectName = "Aliases";
            this.ColAliases.Text = "Aliases";
            this.ColAliases.Width = 184;
            // 
            // FormTable
            // 
            this.FormTable.ColumnCount = 3;
            this.FormTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 120F));
            this.FormTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.FormTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 20F));
            this.FormTable.Controls.Add(this.LabelName, 0, 0);
            this.FormTable.Controls.Add(this.LabelAlias, 0, 1);
            this.FormTable.Controls.Add(this.FieldName, 1, 0);
            this.FormTable.Controls.Add(this.FieldAlias, 1, 1);
            this.FormTable.Controls.Add(this.flowLayoutPanel1, 1, 2);
            this.FormTable.Dock = System.Windows.Forms.DockStyle.Fill;
            this.FormTable.Location = new System.Drawing.Point(3, 328);
            this.FormTable.Name = "FormTable";
            this.FormTable.RowCount = 4;
            this.FormTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 33F));
            this.FormTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 33F));
            this.FormTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 33F));
            this.FormTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.FormTable.Size = new System.Drawing.Size(522, 114);
            this.FormTable.TabIndex = 2;
            // 
            // LabelName
            // 
            this.LabelName.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.LabelName.AutoSize = true;
            this.LabelName.Location = new System.Drawing.Point(78, 10);
            this.LabelName.Name = "LabelName";
            this.LabelName.Size = new System.Drawing.Size(39, 13);
            this.LabelName.TabIndex = 0;
            this.LabelName.Text = "Name*";
            // 
            // LabelAlias
            // 
            this.LabelAlias.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.LabelAlias.AutoSize = true;
            this.LabelAlias.Location = new System.Drawing.Point(77, 43);
            this.LabelAlias.Name = "LabelAlias";
            this.LabelAlias.Size = new System.Drawing.Size(40, 13);
            this.LabelAlias.TabIndex = 1;
            this.LabelAlias.Text = "Aliases";
            // 
            // FieldName
            // 
            this.FieldName.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.FieldName.Location = new System.Drawing.Point(123, 6);
            this.FieldName.Name = "FieldName";
            this.FieldName.Size = new System.Drawing.Size(376, 20);
            this.FieldName.TabIndex = 2;
            this.FieldName.KeyUp += new System.Windows.Forms.KeyEventHandler(this.Handle_FieldName_KeyUp);
            // 
            // FieldAlias
            // 
            this.FieldAlias.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.FieldAlias.Location = new System.Drawing.Point(123, 39);
            this.FieldAlias.Name = "FieldAlias";
            this.FieldAlias.Size = new System.Drawing.Size(376, 20);
            this.FieldAlias.TabIndex = 3;
            this.FieldAlias.KeyUp += new System.Windows.Forms.KeyEventHandler(this.FieldAlias_KeyUp);
            // 
            // ButtonAdd
            // 
            this.ButtonAdd.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.ButtonAdd.AutoSize = true;
            this.ButtonAdd.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.ButtonAdd.Location = new System.Drawing.Point(3, 3);
            this.ButtonAdd.Name = "ButtonAdd";
            this.ButtonAdd.Padding = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.ButtonAdd.Size = new System.Drawing.Size(48, 23);
            this.ButtonAdd.TabIndex = 4;
            this.ButtonAdd.Text = "Add";
            this.ButtonAdd.UseVisualStyleBackColor = true;
            this.ButtonAdd.Click += new System.EventHandler(this.Handle_ButtonAdd_Click);
            // 
            // flowLayoutPanel1
            // 
            this.flowLayoutPanel1.Controls.Add(this.ButtonAdd);
            this.flowLayoutPanel1.Controls.Add(this.ButtonClose);
            this.flowLayoutPanel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flowLayoutPanel1.Location = new System.Drawing.Point(120, 66);
            this.flowLayoutPanel1.Margin = new System.Windows.Forms.Padding(0);
            this.flowLayoutPanel1.Name = "flowLayoutPanel1";
            this.flowLayoutPanel1.Size = new System.Drawing.Size(382, 33);
            this.flowLayoutPanel1.TabIndex = 5;
            // 
            // ButtonClose
            // 
            this.ButtonClose.AutoSize = true;
            this.ButtonClose.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.ButtonClose.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.ButtonClose.Location = new System.Drawing.Point(57, 3);
            this.ButtonClose.Name = "ButtonClose";
            this.ButtonClose.Padding = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.ButtonClose.Size = new System.Drawing.Size(55, 23);
            this.ButtonClose.TabIndex = 5;
            this.ButtonClose.Text = "Close";
            this.ButtonClose.UseVisualStyleBackColor = true;
            this.ButtonClose.Click += new System.EventHandler(this.ButtonClose_Click);
            // 
            // Series
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.ButtonClose;
            this.ClientSize = new System.Drawing.Size(528, 445);
            this.Controls.Add(this.MainTable);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.SizableToolWindow;
            this.Name = "Series";
            this.Text = "Known Series";
            this.Activated += new System.EventHandler(this.Series_Activated);
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.Handle_FormClosing);
            this.Load += new System.EventHandler(this.Series_Load);
            this.MainTable.ResumeLayout(false);
            this.MainTable.PerformLayout();
            this.MainToolbar.ResumeLayout(false);
            this.MainToolbar.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.SeriesList)).EndInit();
            this.FormTable.ResumeLayout(false);
            this.FormTable.PerformLayout();
            this.flowLayoutPanel1.ResumeLayout(false);
            this.flowLayoutPanel1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel MainTable;
        private System.Windows.Forms.ToolStrip MainToolbar;
        private System.Windows.Forms.ToolStripButton ButtonDeleteSelected;
        private BrightIdeasSoftware.ObjectListView SeriesList;
        private BrightIdeasSoftware.OLVColumn ColName;
        private BrightIdeasSoftware.OLVColumn ColAliases;
        private System.Windows.Forms.TableLayoutPanel FormTable;
        private System.Windows.Forms.Label LabelName;
        private System.Windows.Forms.Label LabelAlias;
        private System.Windows.Forms.TextBox FieldName;
        private System.Windows.Forms.TextBox FieldAlias;
        private System.Windows.Forms.Button ButtonAdd;
        private System.Windows.Forms.FlowLayoutPanel flowLayoutPanel1;
        private System.Windows.Forms.Button ButtonClose;
    }
}