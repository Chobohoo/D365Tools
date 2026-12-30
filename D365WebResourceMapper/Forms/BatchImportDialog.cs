using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using D365WebResourceMapper.Models;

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
            Text = "按目录批量添加映射";
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new Size(760, 480);
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(820, 520);
            Font = new Font("Microsoft YaHei UI", 9F);

            var lblFolder = new Label
            {
                Text = "本地目录:",
                Location = new Point(20, 22),
                AutoSize = true
            };
            _cmbFolder = new ComboBox
            {
                Location = new Point(155, 19),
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
                Text = "选择目录...",
                Location = new Point(710, 17),
                Size = new Size(90, 27),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            var lblRecentHint = new Label
            {
                Text = "提示：下拉可快速选择最近 10 次目录；选中后点「选择目录...」会直接打开该路径",
                Location = new Point(155, 47),
                AutoSize = true,
                ForeColor = Color.DimGray,
                Font = new Font("Microsoft YaHei UI", 8F)
            };

            var lblPrefix = new Label
            {
                Text = "WebResource 前缀:",
                Location = new Point(20, 76),
                AutoSize = true
            };
            _txtPrefix = new TextBox
            {
                Location = new Point(155, 73),
                Width = 280,
                Text = string.IsNullOrWhiteSpace(initialPrefix) ? "new_/" : initialPrefix
            };
            var lblPrefixHint = new Label
            {
                Text = "修改前缀将实时刷新下方预览（如 asia_/ 或 asia_/script/）",
                Location = new Point(445, 76),
                AutoSize = true,
                ForeColor = Color.DimGray
            };

            var lblExt = new Label
            {
                Text = "文件后缀过滤:",
                Location = new Point(20, 112),
                AutoSize = true
            };
            _txtExtensions = new TextBox
            {
                Location = new Point(155, 109),
                Width = 420,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Text = ".js;.html;.htm;.css;.xml;.json;.svg;.png;.jpg;.gif;.ico;.resx"
            };

            _chkIncludeSubfolders = new CheckBox
            {
                Text = "包含子目录",
                Location = new Point(590, 111),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Checked = true
            };

            var btnRescan = new Button
            {
                Text = "重新扫描",
                Location = new Point(710, 107),
                Size = new Size(90, 27),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            var lblPreview = new Label
            {
                Text = "将要导入的映射预览（可直接双击修改 WebResource 名称，或取消勾选不需要的文件）:",
                Location = new Point(20, 146),
                AutoSize = true
            };

            _lblCount = new Label
            {
                Text = "共 0 个文件",
                Location = new Point(700, 146),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                ForeColor = Color.FromArgb(0, 90, 158)
            };

            _gridPreview = new DataGridView
            {
                Location = new Point(20, 170),
                Size = new Size(780, 290),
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
                HeaderText = "导入",
                FillWeight = 8,
                MinimumWidth = 48
            });
            _gridPreview.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(PreviewRow.WebResourceName),
                HeaderText = "WebResource 名称（可编辑）",
                ReadOnly = false,
                FillWeight = 42
            });
            _gridPreview.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(PreviewRow.LocalFilePath),
                HeaderText = "本地文件路径",
                ReadOnly = true,
                FillWeight = 50
            });
            _gridPreview.DataSource = _previewRows;

            var btnSelectAll = new Button
            {
                Text = "全选",
                Location = new Point(20, 474),
                Size = new Size(68, 30),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            var btnUnselectAll = new Button
            {
                Text = "全不选",
                Location = new Point(96, 474),
                Size = new Size(74, 30),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };

            var btnOk = new Button
            {
                Text = "导入勾选文件",
                Location = new Point(576, 472),
                Size = new Size(132, 32),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                BackColor = Color.FromArgb(0, 120, 212),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnOk.FlatAppearance.BorderSize = 0;

            var btnCancel = new Button
            {
                Text = "取消",
                DialogResult = DialogResult.Cancel,
                Location = new Point(720, 472),
                Size = new Size(80, 32),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };

            btnBrowse.Click += (s, e) =>
            {
                using var fbd = new FolderBrowserDialog
                {
                    Description = "选择包含 WebResource 本地文件的目录"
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
                    MessageBox.Show(this, "请至少勾选一条有效的映射记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            _lblCount.Text = $"已选 {selectedCount} / 共 {_previewRows.Count} 个文件";
        }
    }
}
