using System;
using System.Collections.Generic;
using System.IO;

namespace SeriesOrganizer
{
    public class Episode
    {
        private string name;
        private string sourceFile;
        private short season;
        private short episode;

        public Episode(string sourceFile, string name, short season, short episode)
        {
            this.sourceFile = sourceFile;
            this.season = season;
            this.episode = episode;
            this.name = name;
        }

        public string Name {
            get {
                return name;
            }
        }

        public short EpisodeNumber {
            get {
                return episode;
            }
        }

        public short SeasonNumber {
            get {
                return season;
            }
        }

        /// <summary>
        /// The file name without extension nor path
        /// </summary>
        public string FileName {
            get {
                return Path.GetFileNameWithoutExtension(sourceFile);
            }
        }

        /// <summary>
        /// The file name with extension, without the path
        /// </summary>
        public string File {
            get {
                return Path.GetFileName(sourceFile);
            }
        }

        /// <summary>
        /// The full path to the file
        /// </summary>
        public string FilePath {
            get {
                return sourceFile;
            }
        }

        private List<string> trailingParts = new List<string>();

        public List<string> TrailingParts {
            get {
                return trailingParts;
            }
            set {
                trailingParts = value;
            }
        }

        public string PrettyFilename
        {
            get {
                var parts = new List<string>();
                parts.Add(Name);
                parts.Add(SeasonString+EpisodeString);
                parts.AddRange(TrailingParts);

                return string.Join(" ", parts.ToArray()).Replace(" ", ".");
            }
        }

        public string EpisodeString {
            get {
                return "E" + EpisodeNumber.ToString("D2");
            }
        }

        public string SeasonString {
            get {
                return "S" + SeasonNumber.ToString("D2");
            }
        }

        public string GetTargetPath(string targetFolder)
        {
            return targetFolder + "\\" + Name + "\\" + SeasonString + "\\" + File;
        }
    }
}
