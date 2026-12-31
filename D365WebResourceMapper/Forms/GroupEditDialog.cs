using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using D365WebResourceMapper.Models;
using D365WebResourceMapper.Services;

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
            Text = existing == null
                ? L.T("新建映射分组", "New Mapping Group")
                : L.T("编辑映射分组", "Edit Mapping Group");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(540, 185);
            Font = new Font("Microsoft YaHei UI", 9F);

            var lblName = new Label
            {
                Text = L.T("分组名称:", "Group Name:"),
                Location = new Point(20, 24),
                AutoSize = true
            };
            _txtName = new TextBox
            {
                Location = new Point(145, 21),
                Width = 370,
                Text = existing?.DisplayName ?? string.Empty
            };

            var lblEnv = new Label
            {
                Text = L.T("对应环境:", "Environment URL:"),
                Location = new Point(20, 66),
                AutoSize = true
            };
            _cmbEnv = new ComboBox
            {
                Location = new Point(145, 63),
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
                Text = L.T("示例: https://yourorg.crm5.dynamics.com（可从下拉框选已有环境或直接输入）", "e.g. https://yourorg.crm5.dynamics.com (pick from dropdown or enter manually)"),
                Location = new Point(145, 92),
                AutoSize = true,
                ForeColor = Color.DimGray,
                Font = new Font("Microsoft YaHei UI", 8F)
            };

            var btnOk = new Button
            {
                Text = L.T("确定", "OK"),
                Location = new Point(345, 134),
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
                    MessageBox.Show(this, L.T("请输入分组名称。", "Please enter a group name."), L.T("提示", "Notice"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                        MessageBox.Show(this, L.T("对应环境 URL 格式不正确。", "Invalid environment URL format."), L.T("提示", "Notice"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }

                DialogResult = DialogResult.OK;
                Close();
            };

            var btnCancel = new Button
            {
                Text = L.T("取消", "Cancel"),
                DialogResult = DialogResult.Cancel,
                Location = new Point(435, 134),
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
