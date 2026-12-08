using System.Collections.Concurrent;
using OblizionOrganizer.Models;

namespace OblizionOrganizer.Services
{
    public class FolderWatcherService : IDisposable
    {
        private readonly FileOrganizerService _organizer;
        private FileSystemWatcher? _watcher;
        private List<SortRule> _rules = new();

        
        private readonly ConcurrentDictionary<string, byte> _inFlightFiles = new(StringComparer.OrdinalIgnoreCase);

        public event Action<string>? OnStatusMessage;
        public bool IsWatching => _watcher?.EnableRaisingEvents == true;

        public FolderWatcherService(FileOrganizerService organizer)
        {
            _organizer = organizer;
        }

        public void Start(string folderPath, List<SortRule> rules, bool includeSubfolders = false)
        {
            Stop();

            _rules = rules;
            _watcher = new FileSystemWatcher(folderPath)
            {

                IncludeSubdirectories = includeSubfolders,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.CreationTime

            };

            _watcher.Created += OnFileDetected;
            _watcher.Renamed += OnFileDetected;
            _watcher.Error += (_, e) => OnStatusMessage?.Invoke($"[WATCHER ERROR] {e.GetException().Message}");
            

            _watcher.EnableRaisingEvents = true;
            OnStatusMessage?.Invoke($"[WATCHER] Started monitoring: {folderPath}");
        }

        public void Stop()
        {
            if (_watcher == null)
                return;

            _watcher.EnableRaisingEvents = false;
            _watcher.Dispose();
            _watcher = null;
            OnStatusMessage?.Invoke("[WATCHER] Stopped.");
        }

        private void OnFileDetected(object sender, FileSystemEventArgs e)
        {
            string filePath = e.FullPath;

            
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (string.IsNullOrEmpty(ext) || ext is ".crdownload" or ".part" or ".tmp")
                return;

            string rootFolder = _watcher?.Path ?? string.Empty;
            if (_rules.Any(r => FileOrganizerService.IsInsideFolder(
                    filePath,
                    FileOrganizerService.ResolveDestinationFolder(rootFolder, r.TargetSubfolder))))
            {
                return;
            }


            if (!_inFlightFiles.TryAdd(filePath, 0))
                return;

            _ = ProcessFileSafelyAsync(filePath);
        }

        private async Task ProcessFileSafelyAsync(string filePath)
        {
            try
            {
                
                bool isReady = await WaitForFileReadyAsync(filePath, maxRetries: 15, delayMs: 400);
                if (!isReady)
                {
                    OnStatusMessage?.Invoke($"[SKIPPED] File remained locked: {Path.GetFileName(filePath)}");
                    return;
                }

                var move = _organizer.OrganizeSingleFile(filePath, _rules, _watcher?.Path);
                if (move != null)
                {
                    string targetSub = Path.GetFileName(Path.GetDirectoryName(move.DestinationPath));
                    OnStatusMessage?.Invoke($"[AUTO-MOVED] {Path.GetFileName(move.SourcePath)} -> {targetSub}\\{Path.GetFileName(move.DestinationPath)}");
                }
            }
            catch (Exception ex)
            {
                OnStatusMessage?.Invoke($"[ERROR] {Path.GetFileName(filePath)}: {ex.Message}");
            }
            finally
            {
                _inFlightFiles.TryRemove(filePath, out _);
            }
        }

        private static async Task<bool> WaitForFileReadyAsync(string filePath, int maxRetries, int delayMs)
        {
            for (int i = 0; i < maxRetries; i++)
            {
                if (!File.Exists(filePath))
                    return false;

                try
                {
                    using var stream = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                    return true;
                }
                catch (IOException)
                {
                    await Task.Delay(delayMs);
                }
                catch (UnauthorizedAccessException)
                {
                    await Task.Delay(delayMs);
                }
            }

            return false;
        }

        public void Dispose() => Stop();
    }
}