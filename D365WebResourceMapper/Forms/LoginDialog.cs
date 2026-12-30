using System;
using System.Drawing;
using System.Windows.Forms;
using D365WebResourceMapper.Models;
using D365WebResourceMapper.Services;

namespace D365WebResourceMapper.Forms
{
    public class LoginDialog : Form
    {
        private readonly TextBox _txtD365Url;
        private readonly TextBox _txtTenantId;
        private readonly TextBox _txtClientId;
        private readonly TextBox _txtRedirectUri;
        private readonly CheckBox _chkForceSelect;

        public string D365Url => _txtD365Url.Text.Trim();
        public string TenantId => _txtTenantId.Text.Trim();
        public string ClientId => _txtClientId.Text.Trim();
        public string RedirectUri => _txtRedirectUri.Text.Trim();
        public bool ForceSelectAccount => _chkForceSelect.Checked;

        public LoginDialog(AppConfig config)
        {
            Text = L.T("登录 Dynamics 365", "Sign In to Dynamics 365");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(540, 310);
            Font = new Font("Microsoft YaHei UI", 9F);

            var lblUrl = new Label
            {
                Text = L.T("D365 环境地址:", "D365 Environment URL:"),
                Location = new Point(20, 22),
                AutoSize = true
            };
            _txtD365Url = new TextBox
            {
                Location = new Point(165, 19),
                Width = 350,
                Text = string.IsNullOrWhiteSpace(config.D365Url)
                    ? "https://yourorg.crm.dynamics.com"
                    : config.D365Url
            };

            var lblHint = new Label
            {
                Text = L.T("示例: https://contoso.crm.dynamics.com 或 https://contoso.crm5.dynamics.com", "e.g. https://contoso.crm.dynamics.com or https://contoso.crm5.dynamics.com"),
                Location = new Point(165, 46),
                AutoSize = true,
                ForeColor = Color.DimGray,
                Font = new Font("Microsoft YaHei UI", 8F)
            };

            var grpAdvanced = new GroupBox
            {
                Text = L.T("OAuth 应用配置（默认使用微软官方公共 Client ID，通常无需修改）", "OAuth App Settings (Microsoft public Client ID by default)"),
                Location = new Point(20, 74),
                Size = new Size(495, 145)
            };

            var lblTenant = new Label
            {
                Text = "Tenant ID:",
                Location = new Point(14, 30),
                AutoSize = true
            };
            _txtTenantId = new TextBox
            {
                Location = new Point(120, 27),
                Width = 358,
                Text = string.IsNullOrWhiteSpace(config.TenantId) ? "organizations" : config.TenantId
            };

            var lblClient = new Label
            {
                Text = "Client ID:",
                Location = new Point(14, 66),
                AutoSize = true
            };
            _txtClientId = new TextBox
            {
                Location = new Point(120, 63),
                Width = 358,
                Text = string.IsNullOrWhiteSpace(config.ClientId)
                    ? "51f81489-12ee-4a9e-aaae-a2591f45987d"
                    : config.ClientId
            };

            var lblRedirect = new Label
            {
                Text = "Redirect URI:",
                Location = new Point(14, 102),
                AutoSize = true
            };
            _txtRedirectUri = new TextBox
            {
                Location = new Point(120, 99),
                Width = 358,
                Text = string.IsNullOrWhiteSpace(config.RedirectUri) ? "http://localhost" : config.RedirectUri
            };

            grpAdvanced.Controls.AddRange(new Control[]
            {
                lblTenant, _txtTenantId,
                lblClient, _txtClientId,
                lblRedirect, _txtRedirectUri
            });

            _chkForceSelect = new CheckBox
            {
                Text = L.T("强制弹出账号选择界面（切换其他账号时勾选）", "Force account picker (check when switching accounts)"),
                Location = new Point(20, 230),
                AutoSize = true,
                Checked = true
            };

            var btnOk = new Button
            {
                Text = L.T("打开浏览器授权登录", "Sign In via Browser"),
                Location = new Point(275, 265),
                Size = new Size(150, 32),
                BackColor = Color.FromArgb(0, 120, 212),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnOk.FlatAppearance.BorderSize = 0;
            btnOk.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_txtD365Url.Text))
                {
                    MessageBox.Show(this, L.T("请输入 D365 环境地址。", "Please enter the D365 environment URL."), L.T("提示", "Notice"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!Uri.TryCreate(
                        _txtD365Url.Text.Trim().StartsWith("http", StringComparison.OrdinalIgnoreCase)
                            ? _txtD365Url.Text.Trim()
                            : "https://" + _txtD365Url.Text.Trim(),
                        UriKind.Absolute,
                        out _))
                {
                    MessageBox.Show(this, L.T("D365 环境地址格式不正确。", "Invalid D365 environment URL format."), L.T("提示", "Notice"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DialogResult = DialogResult.OK;
                Close();
            };

            var btnCancel = new Button
            {
                Text = L.T("取消", "Cancel"),
                DialogResult = DialogResult.Cancel,
                Location = new Point(435, 265),
                Size = new Size(80, 32)
            };

            AcceptButton = btnOk;
            CancelButton = btnCancel;

            Controls.AddRange(new Control[]
            {
                lblUrl, _txtD365Url, lblHint,
                grpAdvanced, _chkForceSelect,
                btnOk, btnCancel
            });
        }
    }
}
