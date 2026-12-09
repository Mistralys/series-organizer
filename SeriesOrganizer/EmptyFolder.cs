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

        private string rootPath;

        public EmptyFolder(string path, string rootPath)
        {
            this.path = path;
            this.rootPath = rootPath;
        }

        public string Name
        {
            get
            {
                return Path.GetFileName(path);
            }
        }

        public string RelativePath
        {
            get
            {
                if (path.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
                {
                    return path.Substring(rootPath.Length).TrimStart('\\');
                }
                return Name;
            }
        }

        public void Delete()
        {
            try
            {
                Directory.Delete(path, true);
            }
            catch (DirectoryNotFoundException)
            {
                // Already deleted as part of a parent folder's recursive delete.
            }
        }
    }
}
