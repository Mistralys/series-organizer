namespace SeriesOrganizer
{
    partial class Copy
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
            this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
            this.LabelCopyTo = new System.Windows.Forms.Label();
            this.FieldTargetFolder = new System.Windows.Forms.TextBox();
            this.BtnBrowse = new System.Windows.Forms.Button();
            this.LabelFrom = new System.Windows.Forms.Label();
            this.TextFromFolder = new System.Windows.Forms.Label();
            this.BtnCopy = new System.Windows.Forms.Button();
            this.FolderBrowser = new System.Windows.Forms.FolderBrowserDialog();
            this.label1 = new System.Windows.Forms.Label();
            this.tableLayoutPanel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // tableLayoutPanel1
            // 
            this.tableLayoutPanel1.ColumnCount = 3;
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 28F));
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 72F));
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 106F));
            this.tableLayoutPanel1.Controls.Add(this.LabelCopyTo, 0, 2);
            this.tableLayoutPanel1.Controls.Add(this.FieldTargetFolder, 1, 2);
            this.tableLayoutPanel1.Controls.Add(this.BtnBrowse, 2, 2);
            this.tableLayoutPanel1.Controls.Add(this.LabelFrom, 0, 3);
            this.tableLayoutPanel1.Controls.Add(this.TextFromFolder, 1, 3);
            this.tableLayoutPanel1.Controls.Add(this.BtnCopy, 1, 5);
            this.tableLayoutPanel1.Controls.Add(this.label1, 1, 1);
            this.tableLayoutPanel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel1.Location = new System.Drawing.Point(0, 0);
            this.tableLayoutPanel1.Name = "tableLayoutPanel1";
            this.tableLayoutPanel1.RowCount = 6;
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 10F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 27F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 27F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tableLayoutPanel1.Size = new System.Drawing.Size(450, 134);
            this.tableLayoutPanel1.TabIndex = 0;
            // 
            // LabelCopyTo
            // 
            this.LabelCopyTo.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.LabelCopyTo.AutoSize = true;
            this.LabelCopyTo.Location = new System.Drawing.Point(50, 47);
            this.LabelCopyTo.Name = "LabelCopyTo";
            this.LabelCopyTo.Size = new System.Drawing.Size(43, 13);
            this.LabelCopyTo.TabIndex = 0;
            this.LabelCopyTo.Text = "Copy to";
            // 
            // FieldTargetFolder
            // 
            this.FieldTargetFolder.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.FieldTargetFolder.Location = new System.Drawing.Point(99, 43);
            this.FieldTargetFolder.Name = "FieldTargetFolder";
            this.FieldTargetFolder.Size = new System.Drawing.Size(241, 20);
            this.FieldTargetFolder.TabIndex = 1;
            // 
            // BtnBrowse
            // 
            this.BtnBrowse.Location = new System.Drawing.Point(346, 43);
            this.BtnBrowse.Name = "BtnBrowse";
            this.BtnBrowse.Size = new System.Drawing.Size(75, 21);
            this.BtnBrowse.TabIndex = 2;
            this.BtnBrowse.Text = "Browse...";
            this.BtnBrowse.UseVisualStyleBackColor = true;
            this.BtnBrowse.Click += new System.EventHandler(this.BtnBrowse_Click);
            // 
            // LabelFrom
            // 
            this.LabelFrom.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.LabelFrom.AutoSize = true;
            this.LabelFrom.Location = new System.Drawing.Point(63, 74);
            this.LabelFrom.Name = "LabelFrom";
            this.LabelFrom.Size = new System.Drawing.Size(30, 13);
            this.LabelFrom.TabIndex = 3;
            this.LabelFrom.Text = "From";
            // 
            // TextFromFolder
            // 
            this.TextFromFolder.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.TextFromFolder.AutoSize = true;
            this.TextFromFolder.Location = new System.Drawing.Point(99, 74);
            this.TextFromFolder.Name = "TextFromFolder";
            this.TextFromFolder.Size = new System.Drawing.Size(21, 13);
            this.TextFromFolder.TabIndex = 4;
            this.TextFromFolder.Text = "{0}";
            // 
            // BtnCopy
            // 
            this.BtnCopy.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.BtnCopy.Enabled = false;
            this.BtnCopy.Location = new System.Drawing.Point(99, 107);
            this.BtnCopy.Name = "BtnCopy";
            this.BtnCopy.Size = new System.Drawing.Size(241, 23);
            this.BtnCopy.TabIndex = 5;
            this.BtnCopy.Text = "Copy now";
            this.BtnCopy.UseVisualStyleBackColor = true;
            this.BtnCopy.Click += new System.EventHandler(this.BtnCopy_Click);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(99, 10);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(233, 26);
            this.label1.TabIndex = 6;
            this.label1.Text = "Choose the target Series folder to copy to using robocopy (opens in a command win" +
    "dow).";
            // 
            // Copy
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(450, 134);
            this.Controls.Add(this.tableLayoutPanel1);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedToolWindow;
            this.Name = "Copy";
            this.Text = "Copy series";
            this.tableLayoutPanel1.ResumeLayout(false);
            this.tableLayoutPanel1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel1;
        private System.Windows.Forms.Label LabelCopyTo;
        private System.Windows.Forms.TextBox FieldTargetFolder;
        private System.Windows.Forms.Button BtnBrowse;
        private System.Windows.Forms.Label LabelFrom;
        private System.Windows.Forms.Label TextFromFolder;
        private System.Windows.Forms.Button BtnCopy;
        private System.Windows.Forms.FolderBrowserDialog FolderBrowser;
        private System.Windows.Forms.Label label1;
    }
}