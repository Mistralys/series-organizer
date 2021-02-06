using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SeriesOrganizer
{
    class EmptyFolder
    {
        private string path;

        public EmptyFolder(string path)
        {
            this.path = path;
        }

        public string Name
        {
            get
            {
                return Path.GetFileName(path);
            }
        }

        public void Delete()
        {
            Directory.Delete(path, true);
        }
    }
}
