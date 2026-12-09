using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SeriesOrganizer
{
    public partial class Series : Form
    {
        private SeriesRegistry registry;

        private Main mainScreen;

        public Series(Main mainScreen)
        {
            InitializeComponent();

            this.mainScreen = mainScreen;
            registry = SeriesRegistry.GetInstance();
            SeriesList.SetObjects(registry.Series);
        }

        private void Handle_ButtonAdd_Click(object sender, EventArgs e)
        {
            Add();
        }

        private void Add()
        { 
            var name = FieldName.Text.Trim();
            var alias = FieldAlias.Text.Trim();

            if (name.Length < 1) {
                return;
            }

            if (name.Contains("|") || name.Contains(";") || alias.Contains("|") || alias.Contains(";"))
            {
                MessageBox.Show(
                    "Series names and aliases cannot contain the characters | or ; as these are used internally as delimiters.",
                    "Invalid Input",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (registry.Series.Any(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show(
                    string.Format("A series named \"{0}\" already exists.", name),
                    "Duplicate Series",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            // Mirrors the KnownSeries.Aliases fallback: explicit alias, else lowercased name.
            var effectiveAlias = alias.Length > 0 ? alias : name.ToLower();
            var conflicting = registry.Series.FirstOrDefault(s =>
                s.AliasList.Any(a => a.Equals(effectiveAlias, StringComparison.OrdinalIgnoreCase)));

            if (conflicting != null)
            {
                MessageBox.Show(
                    string.Format("The alias \"{0}\" conflicts with existing series \"{1}\".", effectiveAlias, conflicting.Name),
                    "Alias Conflict",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            registry.Add(name, alias);
            registry.Save();

            SeriesList.SetObjects(registry.Series);

            FieldName.Text = "";
            FieldAlias.Text = "";

            FieldName.Focus();
        }

        private void Handle_FormClosing(object sender, FormClosingEventArgs e)
        {
            mainScreen.Handle_KnownSeriesChanged();
        }

        private void Handle_FieldName_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                Add();
            }
        }

        private void Series_Load(object sender, EventArgs e)
        {
            FieldName.Focus();
        }

        private void Series_Activated(object sender, EventArgs e)
        {
            FieldName.Focus();
        }

        private void Handle_SeriesList_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (SeriesList.SelectedObjects.Count == 0)
            {
                ButtonDeleteSelected.Enabled = false;
            }
            else
            {
                ButtonDeleteSelected.Enabled = true;
            }
        }

        private void Handle_ButtonDeleteSelected_Click(object sender, EventArgs e)
        {
            var toDelete = new List<KnownSeries>();

            foreach (var item in SeriesList.SelectedObjects)
            {
                var series = item as KnownSeries;
                if (series != null) {
                    toDelete.Add(series);
                }
            }

            SeriesList.RemoveObjects(toDelete);

            registry.Remove(toDelete);
            registry.Save();
        }

        private void FieldAlias_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) {
                Add();
            }
        }

        private void ButtonClose_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
