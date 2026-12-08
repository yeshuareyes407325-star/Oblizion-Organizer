using System;
using System.Collections.Generic;
using System.Text;

namespace OblizionOrganizer.Models
{
    public class AppConfig
    {
        public string TargetFolder { get; set; } = string.Empty;
        public bool IncludeSubfolders { get; set; } = false;
        public bool AutoWatchEnabled { get; set; } = false;
        public List<SortRule> Rules { get; set; } = new();
    }
}
