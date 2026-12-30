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

            Text = "管理 D365 环境列表";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 360);
            Font = new Font("Microsoft YaHei UI", 9F);

            var lblAdd = new Label
            {
                Text = "新增环境地址:",
                Location = new Point(20, 22),
                AutoSize = true
            };

            _txtNewEnv = new TextBox
            {
                Location = new Point(120, 19),
                Width = 330
            };

            var btnAdd = new Button
            {
                Text = "+ 添加",
                Location = new Point(458, 17),
                Size = new Size(80, 27),
                BackColor = Color.FromArgb(0, 120, 212),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnAdd.FlatAppearance.BorderSize = 0;

            var lblHint = new Label
            {
                Text = "示例: https://org-dev.crm5.dynamics.com（可连续添加多个环境，供各分组下拉选择）",
                Location = new Point(120, 47),
                AutoSize = true,
                ForeColor = Color.DimGray,
                Font = new Font("Microsoft YaHei UI", 8F)
            };

            var lblList = new Label
            {
                Text = "已保存的环境列表:",
                Location = new Point(20, 76),
                AutoSize = true
            };

            _lstEnvs = new ListBox
            {
                Location = new Point(20, 98),
                Size = new Size(430, 198),
                SelectionMode = SelectionMode.MultiExtended
            };

            var btnDelete = new Button
            {
                Text = "删除选中",
                Location = new Point(458, 98),
                Size = new Size(80, 28)
            };

            var btnMoveUp = new Button
            {
                Text = "上移",
                Location = new Point(458, 134),
                Size = new Size(80, 28)
            };

            var btnMoveDown = new Button
            {
                Text = "下移",
                Location = new Point(458, 170),
                Size = new Size(80, 28)
            };

            var btnOk = new Button
            {
                Text = "保存",
                Location = new Point(370, 312),
                Size = new Size(80, 32),
                BackColor = Color.FromArgb(0, 120, 212),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnOk.FlatAppearance.BorderSize = 0;

            var btnCancel = new Button
            {
                Text = "取消",
                DialogResult = DialogResult.Cancel,
                Location = new Point(458, 312),
                Size = new Size(80, 32)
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
                MessageBox.Show(this, "环境地址格式不正确，例如: https://org.crm5.dynamics.com", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (Environments.Any(e => string.Equals(e, normalized, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show(this, $"环境 {normalized} 已在列表中。", "提示",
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
