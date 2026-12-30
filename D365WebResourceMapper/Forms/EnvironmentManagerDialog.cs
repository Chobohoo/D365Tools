using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using D365WebResourceMapper.Services;

namespace D365WebResourceMapper.Forms
{
    public class EnvironmentManagerDialog : Form
    {
        private readonly TextBox _txtNewEnv;
        private readonly ListBox _lstEnvs;

        public List<string> Environments { get; }

        public EnvironmentManagerDialog(IEnumerable<string> existingEnvironments)
        {
            Environments = existingEnvironments
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            Text = L.T("管理 D365 环境列表", "Manage D365 Environments");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(580, 360);
            Font = new Font("Microsoft YaHei UI", 9F);

            var lblAdd = new Label
            {
                Text = L.T("新增环境地址:", "New Environment URL:"),
                Location = new Point(20, 22),
                AutoSize = true
            };

            _txtNewEnv = new TextBox
            {
                Location = new Point(160, 19),
                Width = 305
            };

            var btnAdd = new Button
            {
                Text = L.T("+ 添加", "+ Add"),
                Location = new Point(473, 17),
                Size = new Size(85, 27),
                BackColor = Color.FromArgb(0, 120, 212),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnAdd.FlatAppearance.BorderSize = 0;

            var lblHint = new Label
            {
                Text = L.T("示例: https://org-dev.crm5.dynamics.com（可连续添加多个环境，供各分组下拉选择）", "e.g. https://org-dev.crm5.dynamics.com (add multiple environments for groups)"),
                Location = new Point(160, 47),
                AutoSize = true,
                ForeColor = Color.DimGray,
                Font = new Font("Microsoft YaHei UI", 8F)
            };

            var lblList = new Label
            {
                Text = L.T("已保存的环境列表:", "Saved Environments:"),
                Location = new Point(20, 76),
                AutoSize = true
            };

            _lstEnvs = new ListBox
            {
                Location = new Point(20, 98),
                Size = new Size(445, 198),
                SelectionMode = SelectionMode.MultiExtended
            };

            var btnDelete = new Button
            {
                Text = L.T("删除选中", "Remove"),
                Location = new Point(473, 98),
                Size = new Size(85, 28)
            };

            var btnMoveUp = new Button
            {
                Text = L.T("上移", "Move Up"),
                Location = new Point(473, 134),
                Size = new Size(85, 28)
            };

            var btnMoveDown = new Button
            {
                Text = L.T("下移", "Move Down"),
                Location = new Point(473, 170),
                Size = new Size(85, 28)
            };

            var btnOk = new Button
            {
                Text = L.T("保存", "Save"),
                Location = new Point(385, 312),
                Size = new Size(80, 32),
                BackColor = Color.FromArgb(0, 120, 212),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnOk.FlatAppearance.BorderSize = 0;

            var btnCancel = new Button
            {
                Text = L.T("取消", "Cancel"),
                DialogResult = DialogResult.Cancel,
                Location = new Point(473, 312),
                Size = new Size(85, 32)
            };

            btnAdd.Click += (s, e) => AddEnvironmentFromInput();
            _txtNewEnv.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    AddEnvironmentFromInput();
                }
            };

            btnDelete.Click += (s, e) =>
            {
                var selected = _lstEnvs.SelectedItems.Cast<string>().ToList();
                if (selected.Count == 0)
                {
                    return;
                }

                foreach (var item in selected)
                {
                    Environments.Remove(item);
                }
                RefreshList();
            };

            btnMoveUp.Click += (s, e) =>
            {
                var idx = _lstEnvs.SelectedIndex;
                if (idx <= 0)
                {
                    return;
                }

                var item = Environments[idx];
                Environments.RemoveAt(idx);
                Environments.Insert(idx - 1, item);
                RefreshList();
                _lstEnvs.SelectedIndex = idx - 1;
            };

            btnMoveDown.Click += (s, e) =>
            {
                var idx = _lstEnvs.SelectedIndex;
                if (idx < 0 || idx >= Environments.Count - 1)
                {
                    return;
                }

                var item = Environments[idx];
                Environments.RemoveAt(idx);
                Environments.Insert(idx + 1, item);
                RefreshList();
                _lstEnvs.SelectedIndex = idx + 1;
            };

            btnOk.Click += (s, e) =>
            {
                if (!string.IsNullOrWhiteSpace(_txtNewEnv.Text))
                {
                    if (!AddEnvironmentFromInput())
                    {
                        return;
                    }
                }

                DialogResult = DialogResult.OK;
                Close();
            };

            CancelButton = btnCancel;

            Controls.AddRange(new Control[]
            {
                lblAdd, _txtNewEnv, btnAdd, lblHint,
                lblList, _lstEnvs, btnDelete, btnMoveUp, btnMoveDown,
                btnOk, btnCancel
            });

            RefreshList();
        }

        private bool AddEnvironmentFromInput()
        {
            var raw = _txtNewEnv.Text.Trim();
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            string normalized;
            try
            {
                normalized = D365AuthService.NormalizeEnvironmentUrl(raw);
            }
            catch
            {
                MessageBox.Show(this, L.T("环境地址格式不正确，例如: https://org.crm5.dynamics.com", "Invalid environment URL, e.g. https://org.crm5.dynamics.com"), L.T("提示", "Notice"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (Environments.Any(e => string.Equals(e, normalized, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show(this, L.T($"环境 {normalized} 已在列表中。", $"Environment {normalized} already exists."), L.T("提示", "Notice"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                _txtNewEnv.Clear();
                return true;
            }

            Environments.Add(normalized);
            _txtNewEnv.Clear();
            RefreshList();
            _lstEnvs.SelectedIndex = _lstEnvs.Items.Count - 1;
            return true;
        }

        private void RefreshList()
        {
            _lstEnvs.Items.Clear();
            foreach (var env in Environments)
            {
                _lstEnvs.Items.Add(env);
            }
        }
    }
}
