using SeriesOrganizer.Properties;
using System;
using System.Collections.Generic;

namespace SeriesOrganizer
{
    class SeriesRegistry
    {
        private static SeriesRegistry instance;

        private List<KnownSeries> series = new List<KnownSeries>();

        private SeriesRegistry()
        {
            var stored = Settings.Default.series_names;
            if (stored.Length == 0) {
                return;
            }

            var parts = stored.Split('|');
            foreach (string part in parts) {
                var tokens = part.Split(';');
                var name = tokens[0];
                var alias = tokens.Length > 1 ? tokens[1] : "";

                if (name.Length > 0)
                {
                    Add(name, alias);
                }
            }

            // Detect and repair pre-existing entries corrupted by embedded delimiters or missing separators.
            var rebuilt = Serialize();
            if (rebuilt != stored)
            {
                Save();
            }
        }

        public KnownSeries Add(string name, string alias)
        {
            var item = new KnownSeries(name, alias);
            series.Add(item);
            return item;
        }

        public List<KnownSeries> Series {
            get {
                return series;
            }
        }

        public static SeriesRegistry GetInstance()
        {
            if (instance == null) {
                instance = new SeriesRegistry();
            }

            return instance;
        }

        public void Save()
        {
            Settings.Default.series_names = Serialize();
            Settings.Default.Save();
        }

        private string Serialize()
        {
            var items = new List<string>();
            foreach (var item in series) {
                items.Add(string.Format("{0};{1}", item.Name, item.Aliases));
            }

            return string.Join("|", items.ToArray());
        }

        public void Remove(List<KnownSeries> toDelete)
        {
            foreach (var series in toDelete) {
                Remove(series);
            }
        }

        public void Remove(KnownSeries series)
        {
            this.series.Remove(series);
        }
    }
}
