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
    public partial class Cleanup : Form
    {
        private string folder;

        private List<EmptyFolder> emptyFolders = new List<EmptyFolder>();

        private List<string> excludeExtensions = new List<string> {
            "iso",
            "zip",
            "rar",
            "7z",
            "msi"
        };

        public Cleanup()
        {
            InitializeComponent();

            folder = Settings.Default.last_root_folder;

            CheckFolders(folder);

            ListFolders.SetObjects(emptyFolders);

            BtnDelete.Enabled = emptyFolders.Count > 0;
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            foreach (var folder in emptyFolders)
            {
                folder.Delete();
            }
        }

        private void CheckFolders(string rootFolder)
        {
            string[] entries = Directory.GetDirectories(rootFolder);

            // check subfolders first, so they are the topmost entries
            foreach (string sub in entries)
            {
                // recurse into subfolders again
                CheckFolders(sub);

                var subvideos = GetFilesToKeep(sub);

                if (subvideos.Count == 0)
                {
                    emptyFolders.Add(new EmptyFolder(sub, folder));
                }
            }
        }

        private List<string> GetFilesToKeep(string folder)
        {
            var result = new List<string>();

            var files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories);

            foreach (string file in files)
            {
                var ext = Path.GetExtension(file).ToLower().TrimStart('.');

                if (IsKeepExtension(ext))
                {
                    result.Add(file);
                }
            }

            return result;
        }

        private bool IsKeepExtension(string ext)
        {
            return Program.VideoExtensions.Contains(ext) || excludeExtensions.Contains(ext);
        }
    }
}
