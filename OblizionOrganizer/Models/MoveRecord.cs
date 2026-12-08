using System;
using System.Collections.Generic;
using System.Text;

namespace OblizionOrganizer.Models
{
    public class MoveRecord
    {
        public string SourcePath { get; set; } = string.Empty;

        public string DestinationPath { get; set; } = string.Empty;

        public DateTime Timestamp { get; set; } = DateTime.Now;

    }
}
