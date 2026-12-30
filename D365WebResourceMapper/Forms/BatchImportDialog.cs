using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using D365WebResourceMapper.Models;
using D365WebResourceMapper.Services;

namespace D365WebResourceMapper.Forms
{
    public class BatchImportDialog : Form
    {
        private class PreviewRow
        {
            public bool Selected { get; set; } = true;
            public string WebResourceName { get; set; } = string.Empty;
            public string LocalFilePath { get; set; } = string.Empty;
            public string RelativePath { get; set; } = string.Empty;
        }

        private readonly ComboBox _cmbFolder;
        private readonly TextBox _txtPrefix;
        private readonly TextBox _txtExtensions;
        private readonly CheckBox _chkIncludeSubfolders;
        private readonly DataGridView _gridPreview;
        private readonly Label _lblCount;
        private readonly BindingList<PreviewRow> _previewRows = new BindingList<PreviewRow>();
        private bool _suppressEvents;

        public string SelectedFolder => _cmbFolder.Text.Trim();
        public string UsedPrefix => _txtPrefix.Text.Trim();
        public List<MappingItem> ImportedItems { get; } = new List<MappingItem>();

        public BatchImportDialog(IReadOnlyList<string> recentFolders, string? initialPrefix)
        {
            Text = L.T("按目录批量添加映射", "Batch Import from Folder");
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new Size(760, 480);
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(840, 520);
            Font = new Font("Microsoft YaHei UI", 9F);

            var lblFolder = new Label
            {
                Text = L.T("本地目录:", "Local Folder:"),
                Location = new Point(20, 22),
                AutoSize = true
            };
            _cmbFolder = new ComboBox
            {
                Location = new Point(165, 19),
                Width = 545,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                DropDownStyle = ComboBoxStyle.DropDown
            };
            foreach (var folder in recentFolders.Take(10))
            {
                if (!string.IsNullOrWhiteSpace(folder))
                {
                    _cmbFolder.Items.Add(folder);
                }
            }

            var btnBrowse = new Button
            {
                Text = L.T("选择目录...", "Browse..."),
                Location = new Point(720, 17),
                Size = new Size(100, 27),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            var lblRecentHint = new Label
            {
                Text = L.T("提示：下拉可快速选择最近 10 次目录；选中后点「选择目录...」会直接打开该路径", "Tip: Dropdown lists the 10 most recent folders; Browse opens the selected path directly"),
                Location = new Point(165, 47),
                AutoSize = true,
                ForeColor = Color.DimGray,
                Font = new Font("Microsoft YaHei UI", 8F)
            };

            var lblPrefix = new Label
            {
                Text = L.T("WebResource 前缀:", "WebResource Prefix:"),
                Location = new Point(20, 76),
                AutoSize = true
            };
            _txtPrefix = new TextBox
            {
                Location = new Point(165, 73),
                Width = 260,
                Text = string.IsNullOrWhiteSpace(initialPrefix) ? "new_/" : initialPrefix
            };
            var lblPrefixHint = new Label
            {
                Text = L.T("修改前缀将实时刷新下方预览（如 asia_/ 或 asia_/script/）", "Updates preview live (e.g. new_/ or new_/scripts/)"),
                Location = new Point(435, 76),
                AutoSize = true,
                ForeColor = Color.DimGray
            };

            var lblExt = new Label
            {
                Text = L.T("文件后缀过滤:", "Extensions Filter:"),
                Location = new Point(20, 112),
                AutoSize = true
            };
            _txtExtensions = new TextBox
            {
                Location = new Point(165, 109),
                Width = 400,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Text = ".js;.html;.htm;.css;.xml;.json;.svg;.png;.jpg;.gif;.ico;.resx"
            };

            _chkIncludeSubfolders = new CheckBox
            {
                Text = L.T("包含子目录", "Subfolders"),
                Location = new Point(580, 111),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Checked = true
            };

            var btnRescan = new Button
            {
                Text = L.T("重新扫描", "Rescan"),
                Location = new Point(720, 107),
                Size = new Size(100, 27),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            var lblPreview = new Label
            {
                Text = L.T("将要导入的映射预览（可直接双击修改 WebResource 名称，或取消勾选不需要的文件）:", "Import Preview (edit WebResource names inline or uncheck unwanted files):"),
                Location = new Point(20, 146),
                AutoSize = true
            };

            _lblCount = new Label
            {
                Text = L.T("共 0 个文件", "0 files"),
                Location = new Point(700, 146),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                ForeColor = Color.FromArgb(0, 90, 158)
            };

            _gridPreview = new DataGridView
            {
                Location = new Point(20, 170),
                Size = new Size(800, 290),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EditMode = DataGridViewEditMode.EditOnEnter,
                RowTemplate = { Height = 26 }
            };

            _gridPreview.Columns.Add(new DataGridViewCheckBoxColumn
            {
                DataPropertyName = nameof(PreviewRow.Selected),
                HeaderText = L.T("导入", "Import"),
                FillWeight = 8,
                MinimumWidth = 48
            });
            _gridPreview.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(PreviewRow.WebResourceName),
                HeaderText = L.T("WebResource 名称（可编辑）", "WebResource Name (Editable)"),
                ReadOnly = false,
                FillWeight = 42
            });
            _gridPreview.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(PreviewRow.LocalFilePath),
                HeaderText = L.T("本地文件路径", "Local File Path"),
                ReadOnly = true,
                FillWeight = 50
            });
            _gridPreview.DataSource = _previewRows;

            var btnSelectAll = new Button
            {
                Text = L.T("全选", "Select All"),
                Location = new Point(20, 474),
                Size = new Size(78, 30),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            var btnUnselectAll = new Button
            {
                Text = L.T("全不选", "Select None"),
                Location = new Point(106, 474),
                Size = new Size(88, 30),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };

            var btnOk = new Button
            {
                Text = L.T("导入勾选文件", "Import Checked"),
                Location = new Point(590, 472),
                Size = new Size(138, 32),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                BackColor = Color.FromArgb(0, 120, 212),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnOk.FlatAppearance.BorderSize = 0;

            var btnCancel = new Button
            {
                Text = L.T("取消", "Cancel"),
                DialogResult = DialogResult.Cancel,
                Location = new Point(740, 472),
                Size = new Size(80, 32),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };

            btnBrowse.Click += (s, e) =>
            {
                using var fbd = new FolderBrowserDialog
                {
                    Description = L.T("选择包含 WebResource 本地文件的目录", "Select local folder containing WebResource files")
                };

                var currentPath = _cmbFolder.Text.Trim();
                if (!string.IsNullOrWhiteSpace(currentPath) && Directory.Exists(currentPath))
                {
                    fbd.SelectedPath = currentPath;
                }

                if (fbd.ShowDialog(this) == DialogResult.OK)
                {
                    _suppressEvents = true;
                    _cmbFolder.Text = fbd.SelectedPath;
                    _suppressEvents = false;
                    ScanFolder();
                }
            };

            _cmbFolder.SelectedIndexChanged += (s, e) =>
            {
                if (!_suppressEvents)
                {
                    ScanFolder();
                }
            };
            _cmbFolder.TextChanged += (s, e) =>
            {
                if (!_suppressEvents && Directory.Exists(_cmbFolder.Text.Trim()))
                {
                    ScanFolder();
                }
            };

            _txtPrefix.TextChanged += (s, e) =>
            {
                if (!_suppressEvents)
                {
                    ApplyPrefixToPreviewRows();
                }
            };

            _txtExtensions.TextChanged += (s, e) =>
            {
                if (!_suppressEvents)
                {
                    ScanFolder();
                }
            };

            _chkIncludeSubfolders.CheckedChanged += (s, e) =>
            {
                if (!_suppressEvents)
                {
                    ScanFolder();
                }
            };

            btnRescan.Click += (s, e) => ScanFolder();

            btnSelectAll.Click += (s, e) => SetAllSelected(true);
            btnUnselectAll.Click += (s, e) => SetAllSelected(false);

            _gridPreview.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (_gridPreview.IsCurrentCellDirty && _gridPreview.CurrentCell is DataGridViewCheckBoxCell)
                {
                    _gridPreview.CommitEdit(DataGridViewDataErrorContexts.Commit);
                    UpdateCountLabel();
                }
            };

            btnOk.Click += (s, e) =>
            {
                _gridPreview.EndEdit();
                ImportedItems.Clear();

                foreach (var row in _previewRows)
                {
                    if (!row.Selected)
                    {
                        continue;
                    }

                    var wrName = (row.WebResourceName ?? string.Empty).Trim().TrimStart('/');
                    if (string.IsNullOrWhiteSpace(wrName))
                    {
                        continue;
                    }

                    ImportedItems.Add(new MappingItem
                    {
                        Enabled = true,
                        WebResourceName = wrName,
                        LocalFilePath = row.LocalFilePath
                    });
                }

                if (ImportedItems.Count == 0)
                {
                    MessageBox.Show(this, L.T("请至少勾选一条有效的映射记录。", "Please check at least one valid mapping."), L.T("提示", "Notice"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DialogResult = DialogResult.OK;
                Close();
            };

            CancelButton = btnCancel;

            Controls.AddRange(new Control[]
            {
                lblFolder, _cmbFolder, btnBrowse, lblRecentHint,
                lblPrefix, _txtPrefix, lblPrefixHint,
                lblExt, _txtExtensions, _chkIncludeSubfolders, btnRescan,
                lblPreview, _lblCount, _gridPreview,
                btnSelectAll, btnUnselectAll, btnOk, btnCancel
            });

            // Initialize with last used folder if available
            if (_cmbFolder.Items.Count > 0)
            {
                _suppressEvents = true;
                _cmbFolder.SelectedIndex = 0;
                _suppressEvents = false;
                ScanFolder();
            }
        }

        private string NormalizePrefix()
        {
            var prefix = _txtPrefix.Text.Trim().TrimStart('/');
            if (!string.IsNullOrEmpty(prefix) && !prefix.EndsWith("/") && !prefix.EndsWith("_"))
            {
                prefix += "/";
            }
            return prefix;
        }

        private void ApplyPrefixToPreviewRows()
        {
            if (_previewRows.Count == 0)
            {
                return;
            }

            var prefix = NormalizePrefix();
            foreach (var row in _previewRows)
            {
                row.WebResourceName = prefix + row.RelativePath;
            }

            _gridPreview.Refresh();
        }

        private void ScanFolder()
        {
            _previewRows.Clear();

            var folder = _cmbFolder.Text.Trim();
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                UpdateCountLabel();
                return;
            }

            var allowedExts = new HashSet<string>(
                _txtExtensions.Text
                    .Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => x.StartsWith(".") ? x : "." + x),
                StringComparer.OrdinalIgnoreCase);

            var prefix = NormalizePrefix();
            var option = _chkIncludeSubfolders.Checked
                ? SearchOption.AllDirectories
                : SearchOption.TopDirectoryOnly;

            var baseUri = new Uri(folder.EndsWith(Path.DirectorySeparatorChar.ToString())
                ? folder
                : folder + Path.DirectorySeparatorChar);

            try
            {
                foreach (var file in Directory.GetFiles(folder, "*.*", option))
                {
                    var ext = Path.GetExtension(file);
                    if (allowedExts.Count > 0 && !allowedExts.Contains(ext))
                    {
                        continue;
                    }

                    var relativePath = Uri.UnescapeDataString(baseUri.MakeRelativeUri(new Uri(file)).ToString())
                        .Replace('\\', '/');

                    _previewRows.Add(new PreviewRow
                    {
                        Selected = true,
                        RelativePath = relativePath,
                        WebResourceName = prefix + relativePath,
                        LocalFilePath = file
                    });
                }
            }
            catch
            {
                // Ignore inaccessible subfolders
            }

            UpdateCountLabel();
        }

        private void SetAllSelected(bool selected)
        {
            foreach (var row in _previewRows)
            {
                row.Selected = selected;
            }
            _gridPreview.Refresh();
            UpdateCountLabel();
        }

        private void UpdateCountLabel()
        {
            var selectedCount = _previewRows.Count(r => r.Selected);
            _lblCount.Text = L.T($"已选 {selectedCount} / 共 {_previewRows.Count} 个文件", $"Selected {selectedCount} / {_previewRows.Count} files");
        }
    }
}
