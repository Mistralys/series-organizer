using SeriesOrganizer.Properties;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SeriesOrganizer
{
    public partial class Copy : Form
    {
        public Copy()
        {
            InitializeComponent();

            if (SelectedFolder != "" && !Directory.Exists(SelectedFolder)) {
                SelectedFolder = "";
            }

            FieldTargetFolder.Text = SelectedFolder;
            TextFromFolder.Text = Settings.Default.last_target_folder;

            RefreshButtons();
        }

        private string SelectedFolder
        {
            get
            {
                return Settings.Default.last_copyto_folder;
            }

            set
            {
                Settings.Default.last_copyto_folder = value;
                Settings.Default.Save();

                FieldTargetFolder.Text = value;
            }
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            if (FolderBrowser.ShowDialog() == DialogResult.OK)
            {
                SelectedFolder = FolderBrowser.SelectedPath;
            }
            else
            {
                SelectedFolder = "";
            }

            RefreshButtons();
        }

        private void RefreshButtons()
        {
            BtnCopy.Enabled = false;

            if (FieldTargetFolder.Text.Length > 0) {
                BtnCopy.Enabled = true;
            }
        }

        private void BtnCopy_Click(object sender, EventArgs e)
        {
            var cmd = string.Format(
                "robocopy /S /E \"{0}\" \"{1}\"",
                Settings.Default.last_target_folder,
                SelectedFolder
            );

            System.Diagnostics.Process.Start("cmd.exe", "/C " + cmd);

            Close();
        }
    }
}
