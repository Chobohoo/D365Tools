using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using D365WebResourceMapper.Models;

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
            Text = existing == null ? "添加 WebResource 映射" : "编辑 WebResource 映射";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 200);
            Font = new Font("Microsoft YaHei UI", 9F);

            var lblName = new Label
            {
                Text = "WebResource 名称:",
                Location = new Point(20, 24),
                AutoSize = true
            };
            _txtWebResourceName = new TextBox
            {
                Location = new Point(155, 21),
                Width = 380,
                Text = existing?.WebResourceName ?? string.Empty
            };

            var lblNameHint = new Label
            {
                Text = "D365 中的唯一名称，例如: new_/js/account.js 或 new_account.js",
                Location = new Point(155, 48),
                AutoSize = true,
                ForeColor = Color.DimGray,
                Font = new Font("Microsoft YaHei UI", 8F)
            };

            var lblPath = new Label
            {
                Text = "本地文件路径:",
                Location = new Point(20, 80),
                AutoSize = true
            };
            _txtLocalFilePath = new TextBox
            {
                Location = new Point(155, 77),
                Width = 295,
                Text = existing?.LocalFilePath ?? string.Empty
            };

            var btnBrowse = new Button
            {
                Text = "浏览...",
                Location = new Point(458, 75),
                Size = new Size(77, 27)
            };
            btnBrowse.Click += (s, e) =>
            {
                using var ofd = new OpenFileDialog
                {
                    Title = "选择本地文件",
                    Filter = "Web 资源文件 (*.js;*.html;*.htm;*.css;*.xml;*.json;*.svg;*.png;*.jpg;*.gif;*.ico;*.resx)|*.js;*.html;*.htm;*.css;*.xml;*.json;*.svg;*.png;*.jpg;*.gif;*.ico;*.resx|所有文件 (*.*)|*.*"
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
                Text = "勾选启用（参与本地映射和一键 Save + Publish）",
                Location = new Point(155, 114),
                AutoSize = true,
                Checked = existing?.Enabled ?? true
            };

            var btnOk = new Button
            {
                Text = "确定",
                Location = new Point(365, 152),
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
                    MessageBox.Show(this, "请填写 WebResource 名称。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtLocalFilePath.Text))
                {
                    MessageBox.Show(this, "请选择本地文件路径。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DialogResult = DialogResult.OK;
                Close();
            };

            var btnCancel = new Button
            {
                Text = "取消",
                DialogResult = DialogResult.Cancel,
                Location = new Point(455, 152),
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
