using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using D365WebResourceMapper.Models;
using D365WebResourceMapper.Services;

namespace D365WebResourceMapper.Forms
{
    public class MappingEditDialog : Form
    {
        private readonly TextBox _txtWebResourceName;
        private readonly TextBox _txtLocalFilePath;
        private readonly CheckBox _chkEnabled;

        public string WebResourceName => _txtWebResourceName.Text.Trim().TrimStart('/');
        public string LocalFilePath => _txtLocalFilePath.Text.Trim();
        public bool ItemEnabled => _chkEnabled.Checked;

        public MappingEditDialog(MappingItem? existing = null)
        {
            Text = existing == null
                ? L.T("添加 WebResource 映射", "Add WebResource Mapping")
                : L.T("编辑 WebResource 映射", "Edit WebResource Mapping");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(580, 200);
            Font = new Font("Microsoft YaHei UI", 9F);

            var lblName = new Label
            {
                Text = L.T("WebResource 名称:", "WebResource Name:"),
                Location = new Point(20, 24),
                AutoSize = true
            };
            _txtWebResourceName = new TextBox
            {
                Location = new Point(165, 21),
                Width = 390,
                Text = existing?.WebResourceName ?? string.Empty
            };

            var lblNameHint = new Label
            {
                Text = L.T("D365 中的唯一名称，例如: new_/js/account.js 或 new_account.js", "Unique name in D365, e.g. new_/js/account.js or new_account.js"),
                Location = new Point(165, 48),
                AutoSize = true,
                ForeColor = Color.DimGray,
                Font = new Font("Microsoft YaHei UI", 8F)
            };

            var lblPath = new Label
            {
                Text = L.T("本地文件路径:", "Local File Path:"),
                Location = new Point(20, 80),
                AutoSize = true
            };
            _txtLocalFilePath = new TextBox
            {
                Location = new Point(165, 77),
                Width = 300,
                Text = existing?.LocalFilePath ?? string.Empty
            };

            var btnBrowse = new Button
            {
                Text = L.T("浏览...", "Browse..."),
                Location = new Point(473, 75),
                Size = new Size(82, 27)
            };
            btnBrowse.Click += (s, e) =>
            {
                using var ofd = new OpenFileDialog
                {
                    Title = L.T("选择本地文件", "Select Local File"),
                    Filter = L.T(
                        "Web 资源文件 (*.js;*.html;*.htm;*.css;*.xml;*.json;*.svg;*.png;*.jpg;*.gif;*.ico;*.resx)|*.js;*.html;*.htm;*.css;*.xml;*.json;*.svg;*.png;*.jpg;*.gif;*.ico;*.resx|所有文件 (*.*)|*.*",
                        "Web Resources (*.js;*.html;*.htm;*.css;*.xml;*.json;*.svg;*.png;*.jpg;*.gif;*.ico;*.resx)|*.js;*.html;*.htm;*.css;*.xml;*.json;*.svg;*.png;*.jpg;*.gif;*.ico;*.resx|All Files (*.*)|*.*")
                };

                if (!string.IsNullOrWhiteSpace(_txtLocalFilePath.Text) && File.Exists(_txtLocalFilePath.Text))
                {
                    ofd.InitialDirectory = Path.GetDirectoryName(_txtLocalFilePath.Text);
                }

                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    _txtLocalFilePath.Text = ofd.FileName;
                    if (string.IsNullOrWhiteSpace(_txtWebResourceName.Text))
                    {
                        _txtWebResourceName.Text = Path.GetFileName(ofd.FileName);
                    }
                }
            };

            _chkEnabled = new CheckBox
            {
                Text = L.T("勾选启用（参与本地映射和一键 Save + Publish）", "Enabled (include in local mapping & Save + Publish)"),
                Location = new Point(165, 114),
                AutoSize = true,
                Checked = existing?.Enabled ?? true
            };

            var btnOk = new Button
            {
                Text = L.T("确定", "OK"),
                Location = new Point(385, 152),
                Size = new Size(80, 30),
                BackColor = Color.FromArgb(0, 120, 212),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnOk.FlatAppearance.BorderSize = 0;
            btnOk.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_txtWebResourceName.Text))
                {
                    MessageBox.Show(this, L.T("请填写 WebResource 名称。", "Please enter the WebResource name."), L.T("提示", "Notice"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtLocalFilePath.Text))
                {
                    MessageBox.Show(this, L.T("请选择本地文件路径。", "Please select a local file path."), L.T("提示", "Notice"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DialogResult = DialogResult.OK;
                Close();
            };

            var btnCancel = new Button
            {
                Text = L.T("取消", "Cancel"),
                DialogResult = DialogResult.Cancel,
                Location = new Point(475, 152),
                Size = new Size(80, 30)
            };

            AcceptButton = btnOk;
            CancelButton = btnCancel;

            Controls.AddRange(new Control[]
            {
                lblName, _txtWebResourceName, lblNameHint,
                lblPath, _txtLocalFilePath, btnBrowse,
                _chkEnabled, btnOk, btnCancel
            });
        }
    }
}
