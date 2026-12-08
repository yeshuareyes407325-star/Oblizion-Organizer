using System;
using System.Collections.Generic;
using System.Text;

namespace OblizionOrganizer.Models
{
    public class SortRule
    {
        public string Name { get; set; } = String.Empty;

        public List<string> Extensions { get; set; } = new();

        public string TargetSubfolder { get; set; } = string.Empty;
    } 
}
