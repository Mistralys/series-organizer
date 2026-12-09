using SeriesOrganizer.Properties;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace SeriesOrganizer
{
    public partial class Main : Form
    {
        private SeriesRegistry registry;

        public Main()
        {
            InitializeComponent();

            registry = SeriesRegistry.GetInstance();

            FieldRootFolder.Text = SelectedFolder;
            FieldTargetFolder.Text = TargetFolder;
            LabelStatus.Text = "";

            RefreshButtons();
        }

        private string SelectedFolder
        {
            get
            {
                return Settings.Default.last_root_folder;
            }

            set
            {
                Settings.Default.last_root_folder = value;
                Settings.Default.Save();

                FieldRootFolder.Text = value;
            }
        }

        private string TargetFolder
        {
            get {
                return Settings.Default.last_target_folder;
            }

            set {
                Settings.Default.last_target_folder = value;
                Settings.Default.Save();

                FieldTargetFolder.Text = value;
            }
        }

        private void Handle_MenuExitClick(object sender, EventArgs e)
        {
            Close();
        }

        public void Handle_KnownSeriesChanged()
        {
            Debug.Print("Series have changed, resetting the collection.");

            ResetCollection();

            Scan();
        }

        private void ResetCollection()
        { 
            SeriesList.ClearObjects();

            scanned = false;

            RefreshButtons();
        }

        private void Handle_ButtonBrowse_Click(object sender, EventArgs e)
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
            ButtonScan.Enabled = false;
            ButtonUnrecognized.Enabled = false;
            ButtonOrganize.Enabled = false;
            ButtonCopySeries.Enabled = false;

            if (SelectedFolder.Length > 0)
            {
                ButtonScan.Enabled = true;
            }
            
            if (scanned && unrecognized.Count > 0)
            {
                ButtonUnrecognized.Enabled = true;
            }

            if (scanned && episodes.Count > 0 && TargetFolder.Length > 0)
            {
                ButtonOrganize.Enabled = true;
            }

            if (TargetFolder.Length > 0)
            {
                ButtonCopySeries.Enabled = true;
            }
        }

        private void Handle_ButtonScan_Click(object sender, EventArgs e)
        {
            Scan();
        }

        private List<Episode> episodes = new List<Episode>();

        private List<string> unrecognized = new List<string>();

        private bool scanned = false;

        private bool scanning = false;

        private void Scan()
        {
            if (scanning) {
                return;
            }

            scanning = true;

            episodes.Clear();
            unrecognized.Clear();

            var files = Directory.GetFiles(SelectedFolder, "*", SearchOption.AllDirectories);

            foreach (string file in files)
            {
                var ext = Path.GetExtension(file).ToLower().TrimStart('.');
                if (!Program.VideoExtensions.Contains(ext)) {
                    continue;
                }

                var basename = Path.GetFileNameWithoutExtension(file);
                    var search = basename.Replace(".", " ").ToLower();
                    KnownSeries found = null;

                    foreach (KnownSeries item in registry.Series) {
                        foreach (string alias in item.AliasList) {
                            int pos = 0;
                            while ((pos = search.IndexOf(alias, pos)) >= 0)
                            {
                                bool startOk = pos == 0 || search[pos - 1] == ' ';
                                bool endOk = (pos + alias.Length) == search.Length || search[pos + alias.Length] == ' ';
                                if (startOk && endOk)
                                {
                                    found = item;
                                    break;
                                }
                                pos += alias.Length;
                            }
                            if (found != null) break;
                        }
                        if (found != null) break;
                    }

                    if (found==null)
                    {
                        Debug.Print("Not recognized: {0}", basename);
                        unrecognized.Add(file);
                        continue;
                    }

                    // strip the name from the string, we already know that
                    foreach (string alias in found.AliasList)
                    {
                        int pos = 0;
                        while ((pos = search.IndexOf(alias, pos)) >= 0)
                        {
                            bool startOk = pos == 0 || search[pos - 1] == ' ';
                            bool endOk = (pos + alias.Length) == search.Length || search[pos + alias.Length] == ' ';
                            if (startOk && endOk)
                            {
                                search = search.Remove(pos, alias.Length);
                            }
                            else
                            {
                                pos += alias.Length;
                            }
                        }
                    }

                    // remove any year numbers that may be present
                    var endYear = DateTime.Now.Year;
                    var span = 20;
                    var startYear = endYear - span;
                    for (var i = startYear; i <= endYear; i++) {
                        search = search.Replace(i.ToString(), "");
                    }

                    search = search.Trim();

                    Debug.Print("Searching in: {0}", search);

                    var searchParts = search.Split(' ');
                    Regex regexObj = new Regex(@"\A[s]([0-9]+)[e]([0-9]+)\z|\A([0-9]{3})\z", RegexOptions.IgnoreCase);
                    var keepParts = new List<string>();

                    Episode matchedEpisode = null;
                    foreach (string searchPart in searchParts)
                    {
                        Match matchResult = regexObj.Match(searchPart);

                        if (matchedEpisode == null && matchResult.Success)
                        {
                            Debug.Print("Match result");

                            var season = matchResult.Groups[1].Value;
                            var episode = matchResult.Groups[2].Value;

                            if (matchResult.Groups[3].Length > 0)
                            {
                                season = matchResult.Groups[3].Value;
                                episode = season.Substring(1);
                                season = season.Substring(0, 1);
                            }

                            matchedEpisode = new Episode(file, found.Name, Convert.ToInt16(season), Convert.ToInt16(episode));
                            episodes.Add(matchedEpisode);

                            Debug.Print("-------------------------------------------");
                            Debug.Print("File: {0}", basename);
                            Debug.Print("Search in: {0}", search);
                            Debug.Print("Season: {0}", Convert.ToInt16(season));
                            Debug.Print("Episode: {0}", Convert.ToInt16(episode));
                        }
                        else
                        {
                            keepParts.Add(searchPart);
                        }
                    }

                    if (matchedEpisode != null) {
                        matchedEpisode.TrailingParts = keepParts;
                    }

            }

            var msg = string.Format("Scan completed at {0}.", DateTime.Now.ToString("H:mm:ss")) + " ";

            if (episodes.Count == 0)
            {
                msg += "No episodes found.";
            }
            else
            {
                msg += string.Format("{0} episodes found.", episodes.Count);
            }

            if (unrecognized.Count > 0)
            {
                msg += " " + string.Format("{0} files could not be recognized.", unrecognized.Count);
            }

            LabelStatus.Text = msg;

            SeriesList.SetObjects(episodes);

            scanned = true;
            scanning = false;

            RefreshButtons();
        }

        private void ButtonManageSeries_Click(object sender, EventArgs e)
        {
            var dialog = new Series(this);
            dialog.Show();
        }

        public List<string> UnrecognizedSeries{
            get{
                return unrecognized;
            }    
        }

        private void Handle_ButtonUnrecognized_Click(object sender, EventArgs e)
        {
            var dialog = new Unrecognized(this);
            dialog.Show();
        }

        private void Handle_ButtonBrowseTarget_Click(object sender, EventArgs e)
        {
            if (FolderBrowser.ShowDialog() == DialogResult.OK) {
                TargetFolder = FolderBrowser.SelectedPath;
            }
        }

        private void Handle_ButtonOrganize_Click(object sender, EventArgs e)
        {
            Organize();
        }

        private void Organize()
        {
            foreach (var episode in episodes)
            {
                var target = episode.GetTargetPath(TargetFolder);

                if (File.Exists(target))
                {
                    continue;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Move(episode.FilePath, target);
            }

            MessageBox.Show("The files have been moved successfully.");

            ResetCollection();
            Scan();
        }

        private void ButtonCopySeries_Click(object sender, EventArgs e)
        {
            var dialog = new Copy();
            dialog.ShowDialog();
        }

        private void Handle_BtnCleanUp_Click(object sender, EventArgs e)
        {
            if (SelectedFolder != "")
            {
                var dialog = new Cleanup();
                dialog.ShowDialog();
            }
        }
    }
}
