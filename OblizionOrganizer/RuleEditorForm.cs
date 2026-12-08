using System;
using System.Collections.Generic;
using System.Text;
using OblizionOrganizer.Models;

namespace OblizionOrganizer
{
    public class RuleEditorForm : Form
    {
        private readonly List<SortRule> _rules;

        private ListBox _lstRules = null!;
        private TextBox _txtName = null!;
        private TextBox _txtExtensions = null!;
        private TextBox _txtSubfolder = null!;
        private Button _btnSaveRule = null!;
        private Button _btnDelete = null!;
        private Button _btnNew = null!;
        private Button _btnClose = null!;

        public RuleEditorForm(List<SortRule> rules)
        {
            _rules = rules;
            BuildUI();
            RefreshList();
        }

        private void BuildUI()
        {
            Text = "Manage Sorting Rules";
            Size = new Size(560, 390);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var lblList = new Label { Text = "Current Rules (click to edit):", Location = new Point(15, 15), AutoSize = true };

            _lstRules = new ListBox
            {
                Location = new Point(15, 38),
                Size = new Size(240, 250)
            };
            _lstRules.SelectedIndexChanged += LstRules_SelectedIndexChanged;

            _btnNew = new Button { Text = "+ New Rule", Location = new Point(15, 298), Width = 115, Height = 30 };
            _btnNew.Click += (_, _) => ClearInputs();

            _btnDelete = new Button { Text = "Delete", Location = new Point(140, 298), Width = 115, Height = 30 };
            _btnDelete.Click += BtnDelete_Click;

          
            var lblName = new Label { Text = "Rule Name (e.g., Videos):", Location = new Point(275, 38), AutoSize = true };
            _txtName = new TextBox { Location = new Point(275, 60), Width = 250 };

            var lblExt = new Label { Text = "Extensions (comma-separated, e.g., .mp4, .mkv):", Location = new Point(275, 100), AutoSize = true };
            _txtExtensions = new TextBox { Location = new Point(275, 122), Width = 250 };

            var lblSub = new Label
            {
                Text = "Target Folder (e.g., Videos, ..\\Archive, or D:\\Backups):",
                Location = new Point(275, 162),
                AutoSize = true
            };
            _txtSubfolder = new TextBox { Location = new Point(275, 184), Width = 175 };

            var btnBrowseSub = new Button
            {
                Text = "Browse...",
                Location = new Point(455, 182),
                Width = 70,
                Height = 25
            };
            btnBrowseSub.Click += (_, _) =>
            {
                using var dialog = new FolderBrowserDialog();
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _txtSubfolder.Text = dialog.SelectedPath;
                }
            };

            _btnSaveRule = new Button { Text = "Save Rule", Location = new Point(275, 228), Width = 120, Height = 32 };
            _btnSaveRule.Click += BtnSaveRule_Click;

            _btnClose = new Button { Text = "Done", Location = new Point(405, 298), Width = 120, Height = 30 };
            _btnClose.Click += (_, _) => Close();

            Controls.AddRange([
                lblList, _lstRules, _btnNew, _btnDelete,
                lblName, _txtName, lblExt, _txtExtensions,
                lblSub, _txtSubfolder, btnBrowseSub, _btnSaveRule, _btnClose
            ]);
        }

        private void RefreshList()
        {
            _lstRules.Items.Clear();
            foreach (var rule in _rules)
            {
                _lstRules.Items.Add($"{rule.Name}  ->  {rule.TargetSubfolder}");
            }
        }

        private void LstRules_SelectedIndexChanged(object? sender, EventArgs e)
        {
            int idx = _lstRules.SelectedIndex;
            if (idx < 0 || idx >= _rules.Count)
                return;

            var rule = _rules[idx];
            _txtName.Text = rule.Name;
            _txtExtensions.Text = string.Join(", ", rule.Extensions);
            _txtSubfolder.Text = rule.TargetSubfolder;
        }

        private void BtnSaveRule_Click(object? sender, EventArgs e)
        {
            string name = _txtName.Text.Trim();
            string subfolder = _txtSubfolder.Text.Trim();

            
            var extensions = _txtExtensions.Text
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(ext => ext.StartsWith('.') ? ext.ToLowerInvariant() : "." + ext.ToLowerInvariant())
                .Distinct()
                .ToList();

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(subfolder) || extensions.Count == 0)
            {
                MessageBox.Show("Please fill in the rule name, at least one extension, and a target subfolder.",
                    "Missing Info", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            
            int idx = _lstRules.SelectedIndex;
            if (idx >= 0 && idx < _rules.Count)
            {
                _rules[idx].Name = name;
                _rules[idx].Extensions = extensions;
                _rules[idx].TargetSubfolder = subfolder;
            }
            else
            {
                _rules.Add(new SortRule
                {
                    Name = name,
                    Extensions = extensions,
                    TargetSubfolder = subfolder
                });
            }

            RefreshList();
            ClearInputs();
        }

        private void BtnDelete_Click(object? sender, EventArgs e)
        {
            int idx = _lstRules.SelectedIndex;
            if (idx < 0 || idx >= _rules.Count)
                return;

            _rules.RemoveAt(idx);
            RefreshList();
            ClearInputs();
        }

        private void ClearInputs()
        {
            _lstRules.ClearSelected();
            _txtName.Clear();
            _txtExtensions.Clear();
            _txtSubfolder.Clear();
            _txtName.Focus();
        }
    }
}
