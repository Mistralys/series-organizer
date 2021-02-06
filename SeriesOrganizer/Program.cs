using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SeriesOrganizer
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Main());
        }

        private static List<string> extensions;

        public static List<string> VideoExtensions
        {
            get
            {
                if (extensions == null)
                {
                    extensions = new List<string>();
                    extensions.Add("mkv");
                    extensions.Add("avi");
                    extensions.Add("mpg");
                    extensions.Add("mp4");
                    extensions.Add("wmv");
                    extensions.Add("mpeg");
                    extensions.Add("divx");
                }

                return extensions;
            }
        }
    }
}
