using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SeriesOrganizer
{
    class KnownSeries
    {
        private string name;

        private string aliases;

        public KnownSeries(string name, string aliases)
        {
            this.name = name;
            this.aliases = aliases;
        }

        public string Name {
            get {
                return name;
            }
        }

        public string Aliases {
            get {
                if (aliases.Length == 0) {
                    return Name.ToLower();
                }

                return aliases;
            }
        }

        public string[] AliasList {
            get {
                return Aliases.Split('|');
            }
        }
    }
}
