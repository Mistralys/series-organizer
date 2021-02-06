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
    public partial class Unrecognized : Form
    {
        private Main mainScreen;

        public Unrecognized(Main mainScreen)
        {
            InitializeComponent();

            this.mainScreen = mainScreen;

            foreach (string file in mainScreen.UnrecognizedSeries) {
                FilesList.Items.Add(Path.GetFileNameWithoutExtension(file));
            }
        }
    }
}
