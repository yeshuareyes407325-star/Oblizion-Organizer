using System;
using System.Collections.Generic;
using System.Text;
using OblizionOrganizer.Models;

namespace OblizionOrganizer.Services
{
    public class FileOrganizerService
    {
        public static string ResolveDestinationFolder(string targetFolder, string ruleTarget)
        {
            return Path.GetFullPath(Path.Combine(targetFolder, ruleTarget));
        }

        public static bool IsInsideFolder(string filePath, string folderPath)
        {
            string fullFileDir = Path.GetFullPath(Path.GetDirectoryName(filePath) ?? "")
                .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string fullFolder = Path.GetFullPath(folderPath)
                .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

            return fullFileDir.StartsWith(fullFolder, StringComparison.OrdinalIgnoreCase);
        }
        private readonly Stack<List<MoveRecord>> _undoHistory = new();

        public List<MoveRecord> OrganizeFolder(string folderPath, List<SortRule> rules, bool isDryRun, bool includeSubfolders = false)
        {
            var plannedMoves = new List<MoveRecord>();

            if (!Directory.Exists(folderPath))
                return plannedMoves;

            var searchOption = includeSubfolders ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            var files = Directory.GetFiles(folderPath, "*.*", searchOption);

            var allDestinations = rules
                .Select(r => ResolveDestinationFolder(folderPath, r.TargetSubfolder))
                .ToList();

            foreach (var filePath in files)
            {
                if (allDestinations.Any(dest => IsInsideFolder(filePath, dest)))
                    continue;
                string ext = Path.GetExtension(filePath).ToLowerInvariant();

                if (ext is ".crdownload" or ".part" or ".tmp")
                    continue;

                var matchingRule = rules.FirstOrDefault(r =>
                    r.Extensions.Any(e => e.Equals(ext, StringComparison.OrdinalIgnoreCase)));

                if (matchingRule == null)
                    continue;

                string targetDir = ResolveDestinationFolder(folderPath, matchingRule.TargetSubfolder);
                string fileName = Path.GetFileName(filePath);
                string destPath = GetSafeDestinationPath(targetDir, fileName);

                var record = new MoveRecord
                {
                    SourcePath = filePath,
                    DestinationPath = destPath
                };

                if (!isDryRun)
                {
                    Directory.CreateDirectory(targetDir);
                    File.Move(filePath, destPath);
                }

                plannedMoves.Add(record);
            }

            if (!isDryRun && plannedMoves.Count > 0)
            {
                _undoHistory.Push(plannedMoves);
            }

            return plannedMoves;
        }

        public int UndoLastRun()
        {
            if (_undoHistory.Count == 0)
                return 0;

            var lastBatch = _undoHistory.Pop();
            int restoredCount = 0;

            foreach (var record in lastBatch)
            {
                if (File.Exists(record.DestinationPath))
                {
                    string safeOriginal = GetSafeDestinationPath(
                        Path.GetDirectoryName(record.SourcePath)!,
                        Path.GetFileName(record.SourcePath));

                    File.Move(record.DestinationPath, safeOriginal);
                    restoredCount++;
                }
            }

            return restoredCount;
        }

        private string GetSafeDestinationPath(string targetDir, string fileName)
        {
            string fullPath = Path.Combine(targetDir, fileName);
            if (!File.Exists(fullPath))
                return fullPath;

            string nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
            string ext = Path.GetExtension(fileName);
            int counter = 1;

            while (File.Exists(fullPath))
            {
                fullPath = Path.Combine(targetDir, $"{nameWithoutExt} ({counter}){ext}");
                counter++;
            }

            return fullPath;
        }
        public MoveRecord? OrganizeSingleFile(string filePath, List<SortRule> rules, string? rootFolder = null)
        {
            if (!File.Exists(filePath))
                return null;

            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (ext is ".crdownload" or ".part" or ".tmp")
                return null;

            var matchingRule = rules.FirstOrDefault(r =>
                r.Extensions.Any(e => e.Equals(ext, StringComparison.OrdinalIgnoreCase)));

            if (matchingRule == null)
                return null;

            string baseFolder = string.IsNullOrWhiteSpace(rootFolder)
                    ? Path.GetDirectoryName(filePath)!
                    : rootFolder;
            string targetDir = ResolveDestinationFolder(baseFolder, matchingRule.TargetSubfolder);
            string fileName = Path.GetFileName(filePath);
            string destPath = GetSafeDestinationPath(targetDir, fileName);

            Directory.CreateDirectory(targetDir);
            File.Move(filePath, destPath);

            var record = new MoveRecord
            {
                SourcePath = filePath,
                DestinationPath = destPath
            };

            _undoHistory.Push([record]);
            return record;
        }
    }
}
