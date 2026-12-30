using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using D365WebResourceMapper.Models;

namespace D365WebResourceMapper.Forms
{
    public class GroupEditDialog : Form
    {
        private readonly TextBox _txtName;
        private readonly ComboBox _cmbEnv;

        public string GroupName => _txtName.Text.Trim();
        public string EnvironmentUrl => _cmbEnv.Text.Trim();

        public GroupEditDialog(IReadOnlyList<string> savedEnvironments, MappingGroup? existing = null)
        {
            Text = existing == null ? "新建映射分组" : "编辑映射分组";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 185);
            Font = new Font("Microsoft YaHei UI", 9F);

            var lblName = new Label
            {
                Text = "分组名称:",
                Location = new Point(20, 24),
                AutoSize = true
            };
            _txtName = new TextBox
            {
                Location = new Point(125, 21),
                Width = 370,
                Text = existing?.Name ?? string.Empty
            };

            var lblEnv = new Label
            {
                Text = "对应环境:",
                Location = new Point(20, 66),
                AutoSize = true
            };
            _cmbEnv = new ComboBox
            {
                Location = new Point(125, 63),
                Width = 370,
                DropDownStyle = ComboBoxStyle.DropDown
            };
            foreach (var env in savedEnvironments)
            {
                if (!string.IsNullOrWhiteSpace(env))
                {
                    _cmbEnv.Items.Add(env);
                }
            }
            _cmbEnv.Text = existing?.EnvironmentUrl ?? (savedEnvironments.Count > 0 ? savedEnvironments[0] : string.Empty);

            var lblHint = new Label
            {
                Text = "示例: https://yourorg.crm5.dynamics.com（可从下拉框选已有环境或直接输入）",
                Location = new Point(125, 92),
                AutoSize = true,
                ForeColor = Color.DimGray,
                Font = new Font("Microsoft YaHei UI", 8F)
            };

            var btnOk = new Button
            {
                Text = "确定",
                Location = new Point(325, 134),
                Size = new Size(80, 32),
                BackColor = Color.FromArgb(0, 120, 212),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnOk.FlatAppearance.BorderSize = 0;
            btnOk.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_txtName.Text))
                {
                    MessageBox.Show(this, "请输入分组名称。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!string.IsNullOrWhiteSpace(_cmbEnv.Text))
                {
                    var raw = _cmbEnv.Text.Trim();
                    if (!Uri.TryCreate(
                        raw.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? raw : "https://" + raw,
                        UriKind.Absolute,
                        out _))
                    {
                        MessageBox.Show(this, "对应环境 URL 格式不正确。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }

                DialogResult = DialogResult.OK;
                Close();
            };

            var btnCancel = new Button
            {
                Text = "取消",
                DialogResult = DialogResult.Cancel,
                Location = new Point(415, 134),
                Size = new Size(80, 32)
            };

            AcceptButton = btnOk;
            CancelButton = btnCancel;

            Controls.AddRange(new Control[]
            {
                lblName, _txtName,
                lblEnv, _cmbEnv, lblHint,
                btnOk, btnCancel
            });
        }
    }
}
