using OblizionOrganizer.Models;
using OblizionOrganizer.Services;

namespace OblizionOrganizer
{
    public partial class Form1 : Form
    {
        private readonly FileOrganizerService _organizer = new();
        private readonly ConfigService _configService = new();
        private AppConfig _config = null!;

        private TextBox _txtFolder = null!;
        private Button _btnBrowse = null!;
        private Button _btnPreview = null!;
        private Button _btnOrganize = null!;
        private readonly FolderWatcherService _watcher;
        private Button _btnToggleWatch = null!;
        private Button _btnUndo = null!;
        private ListBox _lstLog = null!;
        private Button _btnRules = null!;
        private Button _btnExit = null!;

        private CheckBox _chkIncludeSubfolders = null!;

        private NotifyIcon _trayIcon = null!;
        private ToolStripMenuItem _trayWatchItem = null!;
        private bool _isExiting = false;

        private readonly StartupService _startupService = new();
        private CheckBox _chkStartWithWindows = null!;
        private bool _allowVisible = true;
        public Form1()
        {
            InitializeComponent();

            if (Environment.GetCommandLineArgs().Contains("--minimized"))
            {
                _allowVisible = false;
            }

            _config = _configService.Load();
            _watcher = new FolderWatcherService(_organizer);
            _watcher.OnStatusMessage += Log;
            FormClosing += Form1_FormClosing;

            BuildUI();
            BuildTrayIcon();
            ApplySavedConfig();
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        }

        private void UpdateWatchLabels(bool isWatching)
        {
            string label = isWatching ? "Stop Auto-Watch" : "Start Auto-Watch";
            _btnToggleWatch.Text = label;
            _trayWatchItem.Text = label;
        }

        private void ApplySavedConfig()
        {
            if (!string.IsNullOrWhiteSpace(_config.TargetFolder) && Directory.Exists(_config.TargetFolder))
            {
                _txtFolder.Text = _config.TargetFolder;
                Log($"[CONFIG] Restored folder: {_config.TargetFolder}");

                if (_config.AutoWatchEnabled)
                {
                    _watcher.Start(_config.TargetFolder, _config.Rules, _config.IncludeSubfolders);
                    UpdateWatchLabels(true);
                }
            }
        }

        

        private void BuildTrayIcon()
        {
            var trayMenu = new ContextMenuStrip();

            var openItem = new ToolStripMenuItem("Open Oblizion Organizer", null, (_, _) => ShowMainWindow());
            var organizeItem = new ToolStripMenuItem("Organize Now", null, (_, _) => RunOrganizer(isDryRun: false));
            _trayWatchItem = new ToolStripMenuItem("Start Auto-Watch", null, BtnToggleWatch_Click);
            var exitItem = new ToolStripMenuItem("Exit", null, (_, _) => ExitApplication());

            trayMenu.Items.AddRange([openItem, organizeItem, _trayWatchItem, new ToolStripSeparator(), exitItem]);

            _trayIcon = new NotifyIcon
            {
                Text = "Oblizion Organizer",
                Icon = Icon ?? SystemIcons.Application,
                ContextMenuStrip = trayMenu,
                Visible = true
            };

            _trayIcon.DoubleClick += (_, _) => ShowMainWindow();
        }

        protected override void SetVisibleCore(bool value)
        {
            if (!_allowVisible)
            {
                value = false;
                if (!IsHandleCreated) CreateHandle();
            }
            base.SetVisibleCore(value);
        }

        private void ShowMainWindow()
        {
            _allowVisible = true;
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void ExitApplication()
        {
            _isExiting = true;
            _watcher.Dispose();
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            Application.Exit();
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            
            if (!_isExiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                _trayIcon.ShowBalloonTip(
                    1500,
                    "Oblizion Organizer",
                    "Still running in the background. Right-click the tray icon to exit.",
                    ToolTipIcon.Info);
            }
            else
            {
                _watcher.Dispose();
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
        }

        private void BuildUI()
        {
            Text = "Oblizion Organizer (MVP)";
            Size = new Size(650, 460);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(550, 400);

            var lblFolder = new Label
            {
                Text = "Target Folder:",
                Location = new Point(20, 20),
                AutoSize = true
            };

            _txtFolder = new TextBox
            {
                Location = new Point(20, 42),
                Width = 490,
                ReadOnly = true,
                PlaceholderText = "Select your test folder..."
            };

            _btnBrowse = new Button
            {
                Text = "Browse...",
                Location = new Point(520, 40),
                Width = 90,
                Height = 27
            };
            _btnBrowse.Click += BtnBrowse_Click;

            _btnPreview = new Button
            {
                Text = "Preview (Dry Run)",
                Location = new Point(20, 80),
                Width = 140,
                Height = 32
            };
            _btnPreview.Click += (_, _) => RunOrganizer(isDryRun: true);

            _btnOrganize = new Button
            {
                Text = "Organize Now",
                Location = new Point(170, 80),
                Width = 130,
                Height = 32
            };
            _btnOrganize.Click += (_, _) => RunOrganizer(isDryRun: false);

            _btnUndo = new Button
            {
                Text = "Undo Last Run",
                Location = new Point(310, 80),
                Width = 130,
                Height = 32
            };
            _btnUndo.Click += BtnUndo_Click;

            _btnToggleWatch = new Button
            {
                Text = "Start Auto-Watch",
                Location = new Point(450, 80),
                Width = 160,
                Height = 32
            };
            _btnToggleWatch.Click += BtnToggleWatch_Click;

            var lblLog = new Label
            {
                Text = "Activity Log:",
                Location = new Point(20, 128),
                AutoSize = true
            };

            _lstLog = new ListBox
            {
                Location = new Point(20, 150),
                Size = new Size(590, 215),
                HorizontalScrollbar = true
            };

            _chkStartWithWindows = new CheckBox
            {
                Text = "Start with Windows (minimized to tray)",
                Location = new Point(360, 126),
                AutoSize = true,
                Checked = _startupService.IsEnabled()
            };
            _chkStartWithWindows.CheckedChanged += (_, _) =>
            {
                _startupService.SetEnabled(_chkStartWithWindows.Checked);
                Log(_chkStartWithWindows.Checked
                    ? "[STARTUP] Enabled Start with Windows."
                    : "[STARTUP] Disabled Start with Windows.");
            };

            _btnRules = new Button
            {
                Text = "Manage Rules...",
                Location = new Point(220, 122),
                Width = 120,
                Height = 26
            };
            _btnRules.Click += BtnRules_Click;

            _btnExit = new Button
            {
                Text = "Exit App",
                Location = new Point(510, 375),
                Width = 100,
                Height = 30
            };
            _btnExit.Click += (_, _) => ExitApplication();

            _chkIncludeSubfolders = new CheckBox
            {
                Text = "Include subfolders (recursive)",
                Location = new Point(220, 380),
                AutoSize = true,
                Checked = _config.IncludeSubfolders
            };
            _chkIncludeSubfolders.CheckedChanged += (_, _) =>
            {
                _config.IncludeSubfolders = _chkIncludeSubfolders.Checked;
                _configService.Save(_config);
                Log(_config.IncludeSubfolders
                    ? "[CONFIG] Recursive subfolder scanning enabled."
                    : "[CONFIG] Recursive subfolder scanning disabled.");
            };


            Controls.AddRange([lblFolder, _txtFolder, _btnBrowse, _btnPreview, _btnOrganize, _btnUndo, _btnToggleWatch, lblLog, _lstLog, _chkStartWithWindows, _btnRules, _btnExit, _chkIncludeSubfolders]);
        }

        private void BtnRules_Click(object? sender, EventArgs e)
        {
            using var editor = new RuleEditorForm(_config.Rules);
            editor.ShowDialog(this);

            _configService.Save(_config);
            Log($"[RULES] Saved {_config.Rules.Count} sorting rule(s).");
        }

        private void BtnToggleWatch_Click(object? sender, EventArgs e)
        {
            if (_watcher.IsWatching)
            {
                _watcher.Stop();
                _config.AutoWatchEnabled = false;
                _configService.Save(_config);
                UpdateWatchLabels(false);
                return;
            }

            string folder = _txtFolder.Text;
            if (string.IsNullOrWhiteSpace(folder))
            {
                MessageBox.Show("Select a folder first.", "No Folder Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _watcher.Start(folder, _config.Rules, _config.IncludeSubfolders);
            _config.AutoWatchEnabled = true;
            _configService.Save(_config);
            UpdateWatchLabels(true);
        }

        private void BtnBrowse_Click(object? sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog();
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                _txtFolder.Text = dialog.SelectedPath;
                Log($"Selected folder: {dialog.SelectedPath}");

                _config.TargetFolder = dialog.SelectedPath;
                _configService.Save(_config);
            }
        }

        private void RunOrganizer(bool isDryRun)
        {
            string folder = _txtFolder.Text;
            if (string.IsNullOrWhiteSpace(folder))
            {
                MessageBox.Show("Select a folder first.", "No Folder Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var moves = _organizer.OrganizeFolder(folder, _config.Rules, isDryRun, _config.IncludeSubfolders);

                if (moves.Count == 0)
                {
                    Log(isDryRun ? "[PREVIEW] No matching files found." : "[ORGANIZE] No matching files to move.");
                    return;
                }

                string tag = isDryRun ? "[PREVIEW]" : "[MOVED]";
                foreach (var move in moves)
                {
                    string file = Path.GetFileName(move.SourcePath);
                    string targetSub = Path.GetFileName(Path.GetDirectoryName(move.DestinationPath));
                    Log($"{tag} {file} -> {targetSub}\\{Path.GetFileName(move.DestinationPath)}");
                }

                Log(isDryRun
                    ? $"--- Preview complete: {moves.Count} file(s) would be moved. ---"
                    : $"--- Done: {moves.Count} file(s) moved. ---");
            }
            catch (Exception ex)
            {
                Log($"[ERROR] {ex.Message}");
            }
        }

        private void BtnUndo_Click(object? sender, EventArgs e)
        {
            try
            {
                int restored = _organizer.UndoLastRun();
                Log(restored > 0
                    ? $"[UNDO] Restored {restored} file(s) to their original locations."
                    : "[UNDO] Nothing to undo.");
            }
            catch (Exception ex)
            {
                Log($"[ERROR] Undo failed: {ex.Message}");
            }
        }

        private void Log(string message)
        {
            if (InvokeRequired)
            {
                BeginInvoke(() => Log(message));
                return;
            }

            _lstLog.Items.Add($"[{DateTime.Now:HH:mm:ss}] {message}");
            _lstLog.TopIndex = _lstLog.Items.Count - 1;
        }
    }
}