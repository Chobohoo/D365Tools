using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using D365WebResourceMapper.Models;
using D365WebResourceMapper.Services;

namespace D365WebResourceMapper.Forms
{
    public class MainForm : Form
    {
        private readonly ConfigService _configService;
        private readonly ProxyService _proxyService;
        private readonly D365AuthService _authService;
        private readonly D365WebResourceService _webResourceService;
        private readonly AppConfig _config;
        private MappingGroup _currentGroup;
        private BindingList<MappingItem> _mappings;

        // Top account panel controls
        private readonly Label _lblAccountStatus;
        private readonly Label _lblEnvUrl;
        private readonly Label _lblLanguage;
        private readonly ComboBox _cmbLanguage;
        private readonly Button _btnLogin;
        private readonly Button _btnSignOut;
        private string? _lastAccountDisplay;
        private string? _lastEnvDisplay;

        // Proxy panel controls
        private readonly Label _lblPort;
        private readonly NumericUpDown _numPort;
        private readonly Label _lblHosts;
        private readonly TextBox _txtHosts;
        private readonly Button _btnToggleProxy;
        private readonly Label _lblProxyStatus;

        // Service Worker banner controls
        private readonly Label _lblSwTip;
        private readonly Button _btnSwHelp;

        // Group & environment panel controls
        private readonly Label _lblGroup;
        private readonly ComboBox _cmbGroups;
        private readonly Button _btnNewGroup;
        private readonly Button _btnEditGroup;
        private readonly Button _btnDeleteGroup;
        private readonly Label _lblGroupEnv;
        private readonly ComboBox _cmbGroupEnv;
        private readonly Button _btnApplyEnv;
        private readonly Button _btnManageEnvs;
        private bool _suppressGroupEvents;
        private bool _suppressLanguageEvent;

        // Action bar & grid controls
        private readonly Button _btnAdd;
        private readonly Button _btnBatch;
        private readonly Button _btnEdit;
        private readonly Button _btnDelete;
        private readonly Button _btnSelectAll;
        private readonly Button _btnUnselectAll;
        private readonly DataGridView _grid;
        private readonly DataGridViewColumn _colEnabled;
        private readonly DataGridViewColumn _colWebResourceName;
        private readonly DataGridViewColumn _colLocalFilePath;
        private readonly DataGridViewColumn _colFileStatus;
        private readonly DataGridViewColumn _colRemoteStatus;
        private readonly DataGridViewColumn _colLastHit;
        private readonly Button _btnCheckRemote;
        private readonly Button _btnSavePublish;
        private readonly Label _lblLog;
        private readonly Button _btnClearLog;
        private readonly ProgressBar _progressBar;
        private readonly TextBox _txtLog;

        private bool _isBusy;

        public MainForm(
            ConfigService configService,
            ProxyService proxyService,
            D365AuthService authService,
            D365WebResourceService webResourceService)
        {
            _configService = configService;
            _proxyService = proxyService;
            _authService = authService;
            _webResourceService = webResourceService;

            _config = _configService.Load();
            L.CurrentLanguage = string.IsNullOrWhiteSpace(_config.Language) ? L.ZhCn : _config.Language;
            _currentGroup = _config.Groups.FirstOrDefault(g => g.Id == _config.ActiveGroupId) ?? _config.Groups[0];
            _config.ActiveGroupId = _currentGroup.Id;
            _config.D365Url = _currentGroup.EnvironmentUrl;
            _lastEnvDisplay = _config.D365Url;
            _mappings = new BindingList<MappingItem>(_currentGroup.Mappings);

            MinimumSize = new Size(1020, 680);
            Size = new Size(1120, 740);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft YaHei UI", 9F);

            // 1. Account & Environment Bar
            var accountPanel = new Panel
            {
                Dock = DockStyle.Top,
                Width = ClientSize.Width,
                Height = 60,
                BackColor = Color.FromArgb(243, 246, 250),
                Padding = new Padding(12, 8, 12, 8)
            };

            _lblAccountStatus = new Label
            {
                Location = new Point(14, 10),
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(60, 60, 60)
            };

            _lblEnvUrl = new Label
            {
                Location = new Point(14, 34),
                AutoSize = true,
                ForeColor = Color.DimGray
            };

            _btnSignOut = new Button
            {
                Size = new Size(88, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(accountPanel.Width - 102, 14),
                Enabled = false
            };

            _btnLogin = new Button
            {
                Size = new Size(138, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(accountPanel.Width - 248, 14),
                BackColor = Color.FromArgb(0, 120, 212),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _btnLogin.FlatAppearance.BorderSize = 0;

            _cmbLanguage = new ComboBox
            {
                Size = new Size(92, 26),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(accountPanel.Width - 352, 17),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbLanguage.Items.AddRange(new object[] { "中文", "English" });

            _lblLanguage = new Label
            {
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(accountPanel.Width - 422, 21),
                ForeColor = Color.FromArgb(80, 80, 80)
            };

            accountPanel.Controls.AddRange(new Control[]
            {
                _lblAccountStatus, _lblEnvUrl, _lblLanguage, _cmbLanguage, _btnLogin, _btnSignOut
            });

            // 2. Proxy Control Bar
            var proxyPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Color.White,
                Padding = new Padding(12, 10, 12, 10)
            };

            _lblPort = new Label { Location = new Point(14, 19), AutoSize = true };
            _numPort = new NumericUpDown
            {
                Location = new Point(88, 16),
                Width = 72,
                Minimum = 1024,
                Maximum = 65535,
                Value = _config.ProxyPort >= 1024 && _config.ProxyPort <= 65535 ? _config.ProxyPort : 8899
            };

            _lblHosts = new Label { Location = new Point(176, 19), AutoSize = true };
            _txtHosts = new TextBox
            {
                Location = new Point(272, 16),
                Width = 280,
                Text = string.IsNullOrWhiteSpace(_config.TargetHostPatterns)
                    ? "*.dynamics.com;*.dynamics.cn"
                    : _config.TargetHostPatterns
            };

            _btnToggleProxy = new Button
            {
                Location = new Point(564, 12),
                Size = new Size(156, 32),
                BackColor = Color.FromArgb(16, 124, 16),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold)
            };
            _btnToggleProxy.FlatAppearance.BorderSize = 0;

            _lblProxyStatus = new Label
            {
                Location = new Point(732, 19),
                AutoSize = true,
                ForeColor = Color.DimGray
            };

            proxyPanel.Controls.AddRange(new Control[]
            {
                _lblPort, _numPort, _lblHosts, _txtHosts, _btnToggleProxy, _lblProxyStatus
            });

            // 2.2 Prominent Service Worker Bypass Reminder Banner
            var tipBannerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Width = ClientSize.Width,
                Height = 48,
                BackColor = Color.FromArgb(255, 248, 225)
            };

            var tipAccentBar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 5,
                BackColor = Color.FromArgb(245, 158, 11)
            };

            var tipButtonHost = new Panel
            {
                Dock = DockStyle.Right,
                Width = 104,
                BackColor = Color.FromArgb(255, 248, 225)
            };

            _btnSwHelp = new Button
            {
                Size = new Size(86, 26),
                Location = new Point(8, 11),
                BackColor = Color.FromArgb(254, 243, 199),
                ForeColor = Color.FromArgb(146, 64, 14),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold)
            };
            _btnSwHelp.FlatAppearance.BorderColor = Color.FromArgb(217, 119, 6);
            _btnSwHelp.Click += (s, e) => ShowServiceWorkerGuideDialog();
            tipButtonHost.Controls.Add(_btnSwHelp);

            _lblSwTip = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                UseMnemonic = false,
                Padding = new Padding(10, 4, 6, 4),
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.FromArgb(146, 64, 14),
                Font = new Font("Microsoft YaHei UI", 8.8F, FontStyle.Bold)
            };

            // Add Fill control first, then Right and Left docked controls
            tipBannerPanel.Controls.Add(_lblSwTip);
            tipBannerPanel.Controls.Add(tipButtonHost);
            tipBannerPanel.Controls.Add(tipAccentBar);

            // 2.5 Group & Environment Selector Bar
            var groupPanel = new Panel
            {
                Dock = DockStyle.Top,
                Width = ClientSize.Width,
                Height = 48,
                BackColor = Color.FromArgb(238, 244, 250),
                Padding = new Padding(12, 8, 12, 8)
            };

            _lblGroup = new Label
            {
                Location = new Point(14, 15),
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold)
            };

            _cmbGroups = new ComboBox
            {
                Location = new Point(84, 11),
                Width = 185,
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            _btnNewGroup = new Button { Location = new Point(275, 10), Size = new Size(64, 27) };
            _btnEditGroup = new Button { Location = new Point(343, 10), Size = new Size(54, 27) };
            _btnDeleteGroup = new Button { Location = new Point(401, 10), Size = new Size(58, 27) };

            _lblGroupEnv = new Label
            {
                Location = new Point(474, 15),
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold)
            };

            _cmbGroupEnv = new ComboBox
            {
                Location = new Point(564, 11),
                Width = 280,
                DropDownStyle = ComboBoxStyle.DropDown
            };

            _btnApplyEnv = new Button
            {
                Location = new Point(850, 10),
                Size = new Size(78, 27)
            };

            _btnManageEnvs = new Button
            {
                Location = new Point(934, 10),
                Size = new Size(106, 27)
            };

            groupPanel.Controls.AddRange(new Control[]
            {
                _lblGroup, _cmbGroups, _btnNewGroup, _btnEditGroup, _btnDeleteGroup,
                _lblGroupEnv, _cmbGroupEnv, _btnApplyEnv, _btnManageEnvs
            });

            // 3. Action Toolbar
            var toolbarPanel = new Panel
            {
                Dock = DockStyle.Top,
                Width = ClientSize.Width,
                Height = 48,
                BackColor = Color.FromArgb(248, 248, 248),
                Padding = new Padding(12, 8, 12, 8)
            };

            _btnAdd = new Button { Location = new Point(14, 9), Size = new Size(98, 30) };
            _btnBatch = new Button { Location = new Point(118, 9), Size = new Size(110, 30) };
            _btnEdit = new Button { Location = new Point(234, 9), Size = new Size(64, 30) };
            _btnDelete = new Button { Location = new Point(304, 9), Size = new Size(68, 30) };
            _btnSelectAll = new Button { Location = new Point(384, 9), Size = new Size(84, 30) };
            _btnUnselectAll = new Button { Location = new Point(474, 9), Size = new Size(100, 30) };

            _btnCheckRemote = new Button
            {
                Size = new Size(172, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(toolbarPanel.Width - 398, 8),
                BackColor = Color.FromArgb(230, 240, 250),
                ForeColor = Color.FromArgb(0, 90, 158),
                FlatStyle = FlatStyle.Flat
            };
            _btnCheckRemote.FlatAppearance.BorderColor = Color.FromArgb(0, 120, 212);

            _btnSavePublish = new Button
            {
                Size = new Size(204, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(toolbarPanel.Width - 218, 8),
                BackColor = Color.FromArgb(0, 90, 158),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold)
            };
            _btnSavePublish.FlatAppearance.BorderSize = 0;

            toolbarPanel.Controls.AddRange(new Control[]
            {
                _btnAdd, _btnBatch, _btnEdit, _btnDelete, _btnSelectAll, _btnUnselectAll, _btnCheckRemote, _btnSavePublish
            });

            // 4. Mapping DataGridView
            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowTemplate = { Height = 28 }
            };

            _colEnabled = new DataGridViewCheckBoxColumn
            {
                DataPropertyName = nameof(MappingItem.Enabled),
                FillWeight = 7,
                MinimumWidth = 48
            };
            _colWebResourceName = new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(MappingItem.WebResourceName),
                ReadOnly = true,
                FillWeight = 26
            };
            _colLocalFilePath = new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(MappingItem.LocalFilePath),
                ReadOnly = true,
                FillWeight = 33
            };
            _colFileStatus = new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(MappingItem.FileStatus),
                ReadOnly = true,
                FillWeight = 10
            };
            _colRemoteStatus = new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(MappingItem.RemoteStatusDisplay),
                ReadOnly = true,
                FillWeight = 14
            };
            _colLastHit = new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(MappingItem.LastHitDisplay),
                ReadOnly = true,
                FillWeight = 10
            };

            _grid.Columns.AddRange(new DataGridViewColumn[]
            {
                _colEnabled, _colWebResourceName, _colLocalFilePath, _colFileStatus, _colRemoteStatus, _colLastHit
            });

            _grid.DataSource = _mappings;
            _grid.CellFormatting += OnGridCellFormatting;

            // Context menu for moving/cloning selected mappings across groups
            var gridContextMenu = new ContextMenuStrip();
            gridContextMenu.Opening += (s, e) => BuildGridContextMenu(gridContextMenu, e);
            _grid.ContextMenuStrip = gridContextMenu;
            _grid.CellMouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
                {
                    if (!_grid.Rows[e.RowIndex].Selected)
                    {
                        _grid.ClearSelection();
                        _grid.Rows[e.RowIndex].Selected = true;
                    }
                }
            };

            // 5. Bottom Log Panel
            var logPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 185,
                Padding = new Padding(12, 6, 12, 10)
            };

            var logHeader = new Panel { Dock = DockStyle.Top, Width = ClientSize.Width - 24, Height = 26 };
            _lblLog = new Label { Location = new Point(0, 4), AutoSize = true, UseMnemonic = false, Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold) };
            _progressBar = new ProgressBar
            {
                Location = new Point(360, 3),
                Size = new Size(240, 18),
                Style = ProgressBarStyle.Marquee,
                Visible = false
            };
            _btnClearLog = new Button
            {
                Size = new Size(86, 23),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(logHeader.Width - 88, 1)
            };
            logHeader.Controls.AddRange(new Control[] { _lblLog, _progressBar, _btnClearLog });

            _txtLog = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.FromArgb(220, 220, 220),
                Font = new Font("Consolas", 9F)
            };

            logPanel.Controls.Add(_txtLog);
            logPanel.Controls.Add(logHeader);

            // Add controls in reverse docking order for Fill to work properly
            Controls.Add(_grid);
            Controls.Add(logPanel);
            Controls.Add(toolbarPanel);
            Controls.Add(groupPanel);
            Controls.Add(tipBannerPanel);
            Controls.Add(proxyPanel);
            Controls.Add(accountPanel);

            // Wire up events
            _cmbLanguage.SelectedIndexChanged += (s, e) => OnLanguageSelectionChanged();
            _btnLogin.Click += async (s, e) => await HandleLoginClickAsync();
            _btnSignOut.Click += async (s, e) => await HandleSignOutClickAsync();
            _btnToggleProxy.Click += (s, e) => ToggleProxy();
            _cmbGroups.SelectedIndexChanged += async (s, e) => await HandleGroupChangedAsync();
            _btnNewGroup.Click += async (s, e) => await HandleNewGroupAsync();
            _btnEditGroup.Click += async (s, e) => await HandleEditGroupAsync();
            _btnDeleteGroup.Click += async (s, e) => await HandleDeleteGroupAsync();
            _cmbGroupEnv.SelectedIndexChanged += async (s, e) =>
            {
                if (!_suppressGroupEvents)
                {
                    await ApplyCurrentGroupEnvironmentAsync(_cmbGroupEnv.Text);
                }
            };
            _btnApplyEnv.Click += async (s, e) => await ApplyCurrentGroupEnvironmentAsync(_cmbGroupEnv.Text);
            _btnManageEnvs.Click += (s, e) => HandleManageEnvironments();
            _btnAdd.Click += (s, e) => AddSingleMapping();
            _btnBatch.Click += (s, e) => BatchImportMappings();
            _btnEdit.Click += (s, e) => EditSelectedMapping();
            _btnDelete.Click += (s, e) => DeleteSelectedMappings();
            _btnSelectAll.Click += (s, e) => SetAllEnabled(true);
            _btnUnselectAll.Click += (s, e) => SetAllEnabled(false);
            _btnCheckRemote.Click += async (s, e) => await HandleCheckRemoteMappingsAsync();
            _btnSavePublish.Click += async (s, e) => await HandleSaveAndPublishAsync();
            _btnClearLog.Click += (s, e) => _txtLog.Clear();

            _grid.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (_grid.IsCurrentCellDirty && _grid.CurrentCell is DataGridViewCheckBoxCell)
                {
                    _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };
            _grid.CellValueChanged += (s, e) =>
            {
                SyncMappingsAndSave();
            };
            _grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex != 0)
                {
                    EditSelectedMapping();
                }
            };

            _proxyService.LogMessage += (s, msg) => AppendLog(msg);
            _proxyService.MappingHit += (s, args) =>
            {
                BeginInvoke((Action)(() =>
                {
                    _grid.Refresh();
                    AppendLog(L.T(
                        $"[映射已生效] {args.Item.WebResourceName}  <=  {args.Item.LocalFilePath}",
                        $"[Mapping Active] {args.Item.WebResourceName}  <=  {args.Item.LocalFilePath}"));
                }));
            };

            Shown += async (s, e) => await OnFormShownAsync();
            FormClosing += (s, e) => OnMainFormClosing();

            _suppressLanguageEvent = true;
            _cmbLanguage.SelectedIndex = L.IsEnglish ? 1 : 0;
            _suppressLanguageEvent = false;

            RefreshGroupSelectors();
            ApplyLanguage();
        }

        private void OnLanguageSelectionChanged()
        {
            if (_suppressLanguageEvent)
            {
                return;
            }

            var newLang = _cmbLanguage.SelectedIndex == 1 ? L.EnUs : L.ZhCn;
            if (string.Equals(L.CurrentLanguage, newLang, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            L.CurrentLanguage = newLang;
            _config.Language = newLang;
            SaveConfig();
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            Text = L.T(
                "D365 WebResource 本地映射与发布工具 (.NET Framework 4.8)",
                "D365 WebResource Local Mapper & Publisher (.NET Framework 4.8)");

            _lblLanguage.Text = L.T("语言:", "Language:");
            _btnLogin.Text = L.T("登录 / 切换账号", "Sign In / Switch");
            _btnSignOut.Text = L.T("退出登录", "Sign Out");

            _lblPort.Text = L.T("代理端口:", "Proxy Port:");
            _lblHosts.Text = L.T("拦截域名:", "Target Hosts:");
            UpdateProxyUiState(_proxyService.IsRunning);

            _lblSwTip.Text = L.T(
                "⚠ 浏览器生效必做（绕过 D365 Service Worker 缓存）：按 F12 → Application（应用）→ Service Workers → 勾选「Bypass for network」（或点 Unregister）→ 按 Ctrl+Shift+R 强制刷新！",
                "⚠ Required in Browser (Bypass D365 Service Worker Cache): Press F12 → Application → Service Workers → Check \"Bypass for network\" (or click Unregister) → Hard reload with Ctrl+Shift+R!");
            _btnSwHelp.Text = L.T("详细步骤", "Details");

            _lblGroup.Text = L.T("映射分组:", "Group:");
            _btnNewGroup.Text = L.T("+ 新建", "+ New");
            _btnEditGroup.Text = L.T("编辑", "Edit");
            _btnDeleteGroup.Text = L.T("删除", "Delete");
            _lblGroupEnv.Text = L.T("分组环境:", "Environment:");
            _btnApplyEnv.Text = L.T("应用环境", "Apply");
            _btnManageEnvs.Text = L.T("管理环境...", "Manage Envs...");

            _btnAdd.Text = L.T("+ 添加映射", "+ Add");
            _btnBatch.Text = L.T("+ 批量目录", "+ Batch Folder");
            _btnEdit.Text = L.T("编辑", "Edit");
            _btnDelete.Text = L.T("删除", "Delete");
            _btnSelectAll.Text = L.T("全选", "Select All");
            _btnUnselectAll.Text = L.T("全不选", "Select None");
            _btnCheckRemote.Text = L.T("🔍 检测 D365 匹配", "🔍 Check D365 Match");

            _colEnabled.HeaderText = L.T("勾选", "Use");
            _colWebResourceName.HeaderText = L.T("D365 WebResource 名称", "D365 WebResource Name");
            _colLocalFilePath.HeaderText = L.T("本地文件路径", "Local File Path");
            _colFileStatus.HeaderText = L.T("本地文件状态", "Local File");
            _colRemoteStatus.HeaderText = L.T("D365 匹配状态", "D365 Match Status");
            _colLastHit.HeaderText = L.T("本地命中", "Local Hits");

            _lblLog.Text = L.T("运行日志（仅显示映射表文件状态与操作结果）:", "Activity Log (mapped files & operation results):");
            _btnClearLog.Text = L.T("清空日志", "Clear Log");

            UpdateAccountDisplay(_lastAccountDisplay, _lastEnvDisplay);
            UpdateSavePublishButtonText();
            RefreshGroupSelectors();
            _grid.Refresh();
        }

        private async Task OnFormShownAsync()
        {
            AppendLog(L.T(
                "工具已就绪。提示：勾选要映射的文件后点击「开启本地映射」，刷新 D365 页面即可生效。",
                "Ready. Check the files to map, click \"Start Local Mapping\", then reload D365."));

            if (!string.IsNullOrWhiteSpace(_config.D365Url))
            {
                AppendLog(L.T(
                    $"正在尝试静默恢复登录状态 ({_config.D365Url})...",
                    $"Restoring cached sign-in session ({_config.D365Url})..."));
                try
                {
                    var session = await _authService.TrySilentLoginAsync(_config);
                    if (session != null)
                    {
                        UpdateAccountDisplay(session.Username, session.EnvironmentUrl);
                        AppendLog(L.T(
                            $"已自动恢复登录账号: {session.Username}（无需重新授权）",
                            $"Restored signed-in account: {session.Username} (no re-authentication needed)"));
                        if (_mappings.Count > 0)
                        {
                            await RunRemoteCheckCoreAsync();
                        }
                    }
                    else
                    {
                        UpdateAccountDisplay(null, _config.D365Url);
                        AppendLog(L.T(
                            "未找到有效本地令牌，执行 Save + Publish 时点击登录授权即可。",
                            "No cached token found. Click Sign In when ready to Save + Publish."));
                    }
                }
                catch (Exception ex)
                {
                    UpdateAccountDisplay(null, _config.D365Url);
                    AppendLog(L.T($"静默恢复登录失败: {ex.Message}", $"Silent sign-in failed: {ex.Message}"));
                }
            }
        }

        private async Task HandleLoginClickAsync()
        {
            using var dlg = new LoginDialog(_config);
            if (dlg.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            _config.D365Url = D365AuthService.NormalizeEnvironmentUrl(dlg.D365Url);
            _config.TenantId = dlg.TenantId;
            _config.ClientId = dlg.ClientId;
            _config.RedirectUri = dlg.RedirectUri;
            _currentGroup.EnvironmentUrl = _config.D365Url;
            RecordEnvironmentUrl(_config.D365Url);
            RefreshGroupSelectors();
            SaveConfig();

            SetBusy(true);
            try
            {
                AppendLog(L.T($"正在通过浏览器登录 D365 ({_config.D365Url})...", $"Signing in to D365 via browser ({_config.D365Url})..."));
                var session = await _authService.LoginInteractiveAsync(_config, dlg.ForceSelectAccount);
                _config.LastAccountUsername = session.Username;
                SaveConfig();

                AppendLog(L.T(
                    $"OAuth 授权成功: {session.Username}，正在验证 D365 访问权限 (WhoAmI)...",
                    $"OAuth succeeded: {session.Username}. Verifying D365 access (WhoAmI)..."));
                var whoAmI = await _webResourceService.VerifyConnectionAsync(_config);
                var displayName = string.IsNullOrWhiteSpace(whoAmI.FullName)
                    ? session.Username
                    : $"{whoAmI.FullName} ({session.Username})";

                UpdateAccountDisplay(displayName, session.EnvironmentUrl);
                AppendLog(L.T(
                    $"登录验证成功！当前用户: {displayName}，后续操作将自动复用加密缓存令牌。",
                    $"Signed in as {displayName}. Encrypted token cached for future sessions."));
                if (_mappings.Count > 0)
                {
                    await RunRemoteCheckCoreAsync();
                }
            }
            catch (Exception ex)
            {
                AppendLog(L.T($"[登录失败] {ex.Message}", $"[Sign-In Failed] {ex.Message}"));
                MessageBox.Show(this, L.T($"登录失败:\n{ex.Message}", $"Sign-in failed:\n{ex.Message}"), L.T("登录失败", "Sign-In Failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async Task HandleSignOutClickAsync()
        {
            if (MessageBox.Show(this,
                L.T("确定要退出当前账号并清除本地授权缓存吗？", "Sign out of the current account and clear the local token cache?"),
                L.T("退出登录", "Sign Out"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            await _authService.SignOutAsync(_config);
            _config.LastAccountUsername = string.Empty;
            SaveConfig();
            UpdateAccountDisplay(null, _config.D365Url);
            AppendLog(L.T("已退出登录并清除本地令牌缓存。", "Signed out and cleared local token cache."));
        }

        private void ToggleProxy()
        {
            if (_proxyService.IsRunning)
            {
                _proxyService.Stop();
                UpdateProxyUiState(false);
                return;
            }

            var enabledCount = _mappings.Count(m => m.Enabled);
            if (enabledCount == 0)
            {
                MessageBox.Show(this,
                    L.T("请至少勾选一条 WebResource 映射记录后再开启本地映射。", "Please check at least one WebResource mapping before starting."),
                    L.T("提示", "Notice"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _config.ProxyPort = (int)_numPort.Value;
            _config.TargetHostPatterns = _txtHosts.Text.Trim();
            SaveConfig();

            try
            {
                _proxyService.Start(_config.ProxyPort, _config.TargetHostPatterns, _config.D365Url, _mappings);
                UpdateProxyUiState(true);
            }
            catch (Exception ex)
            {
                AppendLog(L.T($"[代理启动失败] {ex.Message}", $"[Proxy Start Failed] {ex.Message}"));
                MessageBox.Show(this,
                    L.T(
                        $"启动本地代理失败:\n{ex.Message}\n\n如果是首次运行，请在系统弹窗中允许安装本地根证书，或尝试更换端口号。",
                        $"Failed to start local proxy:\n{ex.Message}\n\nIf this is your first run, accept the root certificate prompt or try another port."),
                    L.T("启动失败", "Start Failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdateProxyUiState(false);
            }
        }

        private void UpdateProxyUiState(bool running)
        {
            _numPort.Enabled = !running;
            _txtHosts.Enabled = !running;

            if (running)
            {
                _btnToggleProxy.Text = L.T("■ 停止本地映射", "■ Stop Mapping");
                _btnToggleProxy.BackColor = Color.FromArgb(196, 43, 28);
                _lblProxyStatus.Text = L.T(
                    $"● 映射运行中 (127.0.0.1:{_proxyService.CurrentPort})，请刷新 D365 页面",
                    $"● Running (127.0.0.1:{_proxyService.CurrentPort}) — Reload D365");
                _lblProxyStatus.ForeColor = Color.FromArgb(16, 124, 16);
            }
            else
            {
                _btnToggleProxy.Text = L.T("▶ 开启本地映射", "▶ Start Mapping");
                _btnToggleProxy.BackColor = Color.FromArgb(16, 124, 16);
                _lblProxyStatus.Text = L.T("● 映射已停止（D365 显示原始版本）", "● Stopped (D365 serves original files)");
                _lblProxyStatus.ForeColor = Color.DimGray;
            }
        }

        private async Task HandleSaveAndPublishAsync()
        {
            if (_isBusy)
            {
                return;
            }

            var selected = _mappings.Where(m => m.Enabled).ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show(this,
                    L.T("请先勾选需要 Save + Publish 的文件。", "Please check the files to Save + Publish."),
                    L.T("提示", "Notice"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Ensure D365 URL is configured; if not logged in yet, prompt login dialog
            if (string.IsNullOrWhiteSpace(_config.D365Url))
            {
                await HandleLoginClickAsync();
                if (string.IsNullOrWhiteSpace(_config.D365Url))
                {
                    return;
                }
            }

            var confirm = MessageBox.Show(
                this,
                L.T(
                    $"确定将勾选的 {selected.Count} 个本地文件保存到 D365 并发布吗？\n\n目标环境: {_config.D365Url}",
                    $"Save and publish {selected.Count} checked local file(s) to D365?\n\nTarget Environment: {_config.D365Url}"),
                L.T("确认 Save + Publish", "Confirm Save + Publish"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            SetBusy(true);
            try
            {
                var progress = new Progress<string>(msg => AppendLog(msg));
                var summary = await _webResourceService.SaveAndPublishAsync(_config, selected, progress, CancellationToken.None);

                if (_authService.CurrentSession != null)
                {
                    _config.LastAccountUsername = _authService.CurrentSession.Username;
                    SaveConfig();
                    UpdateAccountDisplay(_authService.CurrentSession.Username, _authService.CurrentSession.EnvironmentUrl);
                }

                var msgText = L.T(
                    $"处理完成！\n\n成功保存并发布: {summary.Succeeded.Count} 个\n失败/跳过: {summary.Failed.Count} 个",
                    $"Completed!\n\nSaved & Published: {summary.Succeeded.Count}\nFailed/Skipped: {summary.Failed.Count}");
                if (summary.Failed.Count > 0)
                {
                    msgText += L.T("\n\n失败明细:\n", "\n\nFailure Details:\n") +
                        string.Join("\n", summary.Failed.Select(f => $"- {f.Name}: {f.Reason}"));
                }

                MessageBox.Show(
                    this,
                    msgText,
                    L.T("Save + Publish 结果", "Save + Publish Result"),
                    MessageBoxButtons.OK,
                    summary.Failed.Count == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                AppendLog(L.T($"[Save + Publish 异常] {ex.Message}", $"[Save + Publish Error] {ex.Message}"));
                MessageBox.Show(this,
                    L.T($"Save + Publish 失败:\n{ex.Message}", $"Save + Publish failed:\n{ex.Message}"),
                    L.T("错误", "Error"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _grid.Refresh();
                SetBusy(false);
            }
        }

        private async Task HandleCheckRemoteMappingsAsync()
        {
            if (_isBusy)
            {
                return;
            }

            if (_mappings.Count == 0)
            {
                MessageBox.Show(this,
                    L.T("当前没有可检测的映射记录。", "There are no mappings to check."),
                    L.T("提示", "Notice"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (string.IsNullOrWhiteSpace(_config.D365Url))
            {
                await HandleLoginClickAsync();
                return;
            }

            SetBusy(true);
            try
            {
                await RunRemoteCheckCoreAsync();
            }
            catch (Exception ex)
            {
                AppendLog(L.T($"[D365 匹配检测异常] {ex.Message}", $"[D365 Match Check Error] {ex.Message}"));
                MessageBox.Show(this,
                    L.T($"检测失败:\n{ex.Message}", $"Check failed:\n{ex.Message}"),
                    L.T("错误", "Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async Task RunRemoteCheckCoreAsync()
        {
            var items = _mappings.ToList();
            if (items.Count == 0)
            {
                return;
            }

            AppendLog(L.T(
                $"正在检测 {items.Count} 条映射在 D365 远端是否存在...",
                $"Checking {items.Count} mapping(s) in remote D365..."));
            var progress = new Progress<string>(msg => AppendLog(msg));
            await _webResourceService.CheckMappingsAsync(
                _config,
                items,
                onItemUpdated: () => BeginInvoke((Action)(() => _grid.Refresh())),
                progress: progress,
                ct: CancellationToken.None);

            if (_authService.CurrentSession != null)
            {
                _config.LastAccountUsername = _authService.CurrentSession.Username;
                SaveConfig();
                UpdateAccountDisplay(_authService.CurrentSession.Username, _authService.CurrentSession.EnvironmentUrl);
            }

            _grid.Refresh();
        }

        private void OnGridCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _mappings.Count)
            {
                return;
            }

            var item = _mappings[e.RowIndex];
            var prop = _grid.Columns[e.ColumnIndex].DataPropertyName;

            if (prop == nameof(MappingItem.FileStatus))
            {
                e.CellStyle.ForeColor = item.IsLocalFileOk
                    ? Color.FromArgb(16, 124, 16)
                    : Color.FromArgb(196, 43, 28);
            }
            else if (prop == nameof(MappingItem.RemoteStatusDisplay))
            {
                e.CellStyle.ForeColor = item.RemoteStatus switch
                {
                    RemoteMatchState.Matched => Color.FromArgb(16, 124, 16),
                    RemoteMatchState.NotFound => Color.FromArgb(196, 43, 28),
                    RemoteMatchState.Error => Color.FromArgb(196, 43, 28),
                    RemoteMatchState.Checking => Color.FromArgb(0, 120, 212),
                    _ => Color.DimGray
                };
            }
            else if (prop == nameof(MappingItem.LastHitDisplay) && item.HitCount > 0)
            {
                e.CellStyle.ForeColor = Color.FromArgb(16, 124, 16);
                e.CellStyle.Font = new Font(_grid.Font, FontStyle.Bold);
            }
        }

        private void AddSingleMapping()
        {
            using var dlg = new MappingEditDialog();
            if (dlg.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            var existing = _mappings.FirstOrDefault(m =>
                string.Equals(m.NormalizedWebResourceName(), dlg.WebResourceName, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                existing.LocalFilePath = dlg.LocalFilePath;
                existing.Enabled = dlg.ItemEnabled;
                _grid.Refresh();
            }
            else
            {
                _mappings.Add(new MappingItem
                {
                    Enabled = dlg.ItemEnabled,
                    WebResourceName = dlg.WebResourceName,
                    LocalFilePath = dlg.LocalFilePath
                });
            }

            SyncMappingsAndSave();
            AppendLog(L.T(
                $"已添加映射: {dlg.WebResourceName} -> {dlg.LocalFilePath}",
                $"Added mapping: {dlg.WebResourceName} -> {dlg.LocalFilePath}"));
        }

        private void BatchImportMappings()
        {
            using var dlg = new BatchImportDialog(_config.RecentBatchFolders, _config.LastBatchPrefix);
            if (dlg.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            RecordRecentBatchFolder(dlg.SelectedFolder);
            _config.LastBatchPrefix = dlg.UsedPrefix;

            var added = 0;
            var updated = 0;
            foreach (var item in dlg.ImportedItems)
            {
                var existing = _mappings.FirstOrDefault(m =>
                    string.Equals(m.NormalizedWebResourceName(), item.NormalizedWebResourceName(), StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    existing.LocalFilePath = item.LocalFilePath;
                    existing.Enabled = true;
                    existing.RemoteStatus = RemoteMatchState.Unknown;
                    existing.RemoteStatusDetail = string.Empty;
                    updated++;
                }
                else
                {
                    _mappings.Add(item);
                    added++;
                }
            }

            _grid.Refresh();
            SyncMappingsAndSave();
            AppendLog(L.T(
                $"[{_currentGroup.Name}] 批量导入完成：新增 {added} 条，更新 {updated} 条。",
                $"[{_currentGroup.Name}] Batch import completed: {added} added, {updated} updated."));
        }

        private void EditSelectedMapping()
        {
            if (_grid.SelectedRows.Count == 0)
            {
                return;
            }

            if (_grid.SelectedRows[0].DataBoundItem is not MappingItem item)
            {
                return;
            }

            using var dlg = new MappingEditDialog(item);
            if (dlg.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            item.WebResourceName = dlg.WebResourceName;
            item.LocalFilePath = dlg.LocalFilePath;
            item.Enabled = dlg.ItemEnabled;
            item.RemoteStatus = RemoteMatchState.Unknown;
            item.RemoteStatusDetail = string.Empty;
            _grid.Refresh();
            SyncMappingsAndSave();
        }

        private void DeleteSelectedMappings()
        {
            if (_grid.SelectedRows.Count == 0)
            {
                return;
            }

            var toRemove = new List<MappingItem>();
            foreach (DataGridViewRow row in _grid.SelectedRows)
            {
                if (row.DataBoundItem is MappingItem item)
                {
                    toRemove.Add(item);
                }
            }

            foreach (var item in toRemove)
            {
                _mappings.Remove(item);
            }

            SyncMappingsAndSave();
            AppendLog(L.T($"已删除 {toRemove.Count} 条映射记录。", $"Deleted {toRemove.Count} mapping(s)."));
        }

        private void BuildGridContextMenu(ContextMenuStrip menu, CancelEventArgs e)
        {
            menu.Items.Clear();

            var selectedItems = GetSelectedMappingItems();
            if (selectedItems.Count == 0)
            {
                e.Cancel = true;
                return;
            }

            var moveMenuItem = new ToolStripMenuItem(L.T($"移动到分组 ({selectedItems.Count} 项)", $"Move to Group ({selectedItems.Count})"));
            var otherGroups = _config.Groups.Where(g => g.Id != _currentGroup.Id).ToList();
            foreach (var targetGroup in otherGroups)
            {
                var groupCopy = targetGroup;
                var label = string.IsNullOrWhiteSpace(groupCopy.EnvironmentUrl)
                    ? groupCopy.DisplayName
                    : $"{groupCopy.DisplayName}  ({groupCopy.EnvironmentUrl})";
                var subItem = new ToolStripMenuItem(label);
                subItem.Click += (s, args) => MoveSelectedMappingsToGroup(selectedItems, groupCopy);
                moveMenuItem.DropDownItems.Add(subItem);
            }

            if (otherGroups.Count > 0)
            {
                moveMenuItem.DropDownItems.Add(new ToolStripSeparator());
            }

            var newGroupMoveItem = new ToolStripMenuItem(L.T("+ 新建分组并移入...", "+ New Group & Move..."));
            newGroupMoveItem.Click += (s, args) => CreateGroupAndTransferMappings(selectedItems, move: true);
            moveMenuItem.DropDownItems.Add(newGroupMoveItem);

            var cloneMenuItem = new ToolStripMenuItem(L.T($"Clone 到分组 ({selectedItems.Count} 项)", $"Clone to Group ({selectedItems.Count})"));
            foreach (var targetGroup in otherGroups)
            {
                var groupCopy = targetGroup;
                var label = string.IsNullOrWhiteSpace(groupCopy.EnvironmentUrl)
                    ? groupCopy.DisplayName
                    : $"{groupCopy.DisplayName}  ({groupCopy.EnvironmentUrl})";
                var subItem = new ToolStripMenuItem(label);
                subItem.Click += (s, args) => CloneSelectedMappingsToGroup(selectedItems, groupCopy);
                cloneMenuItem.DropDownItems.Add(subItem);
            }

            if (otherGroups.Count > 0)
            {
                cloneMenuItem.DropDownItems.Add(new ToolStripSeparator());
            }

            var newGroupCloneItem = new ToolStripMenuItem(L.T("+ 新建分组并 Clone...", "+ New Group & Clone..."));
            newGroupCloneItem.Click += (s, args) => CreateGroupAndTransferMappings(selectedItems, move: false);
            cloneMenuItem.DropDownItems.Add(newGroupCloneItem);

            menu.Items.Add(moveMenuItem);
            menu.Items.Add(cloneMenuItem);
            menu.Items.Add(new ToolStripSeparator());

            var editItem = new ToolStripMenuItem(L.T("编辑", "Edit"));
            editItem.Enabled = selectedItems.Count == 1;
            editItem.Click += (s, args) => EditSelectedMapping();
            menu.Items.Add(editItem);

            var deleteItem = new ToolStripMenuItem(L.T($"删除 ({selectedItems.Count} 项)", $"Delete ({selectedItems.Count})"));
            deleteItem.Click += (s, args) => DeleteSelectedMappings();
            menu.Items.Add(deleteItem);
        }

        private List<MappingItem> GetSelectedMappingItems()
        {
            var list = new List<MappingItem>();
            foreach (DataGridViewRow row in _grid.SelectedRows)
            {
                if (row.DataBoundItem is MappingItem item)
                {
                    list.Add(item);
                }
            }
            return list;
        }

        private void MoveSelectedMappingsToGroup(List<MappingItem> items, MappingGroup targetGroup)
        {
            if (items.Count == 0 || targetGroup.Id == _currentGroup.Id)
            {
                return;
            }

            var envDiffers = !string.Equals(_currentGroup.EnvironmentUrl, targetGroup.EnvironmentUrl, StringComparison.OrdinalIgnoreCase);

            foreach (var item in items)
            {
                _mappings.Remove(item);

                if (envDiffers)
                {
                    item.RemoteStatus = RemoteMatchState.Unknown;
                    item.RemoteStatusDetail = string.Empty;
                }

                var existing = targetGroup.Mappings.FirstOrDefault(m =>
                    string.Equals(m.NormalizedWebResourceName(), item.NormalizedWebResourceName(), StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    existing.LocalFilePath = item.LocalFilePath;
                    existing.Enabled = item.Enabled;
                    if (envDiffers)
                    {
                        existing.RemoteStatus = RemoteMatchState.Unknown;
                        existing.RemoteStatusDetail = string.Empty;
                    }
                }
                else
                {
                    targetGroup.Mappings.Add(item);
                }
            }

            SyncMappingsAndSave();
            AppendLog(L.T(
                $"已将 {items.Count} 条映射从「{_currentGroup.Name}」移动到「{targetGroup.Name}」。",
                $"Moved {items.Count} mapping(s) from \"{_currentGroup.Name}\" to \"{targetGroup.Name}\"."));
        }

        private void CloneSelectedMappingsToGroup(List<MappingItem> items, MappingGroup targetGroup)
        {
            if (items.Count == 0 || targetGroup.Id == _currentGroup.Id)
            {
                return;
            }

            var envDiffers = !string.Equals(_currentGroup.EnvironmentUrl, targetGroup.EnvironmentUrl, StringComparison.OrdinalIgnoreCase);

            foreach (var item in items)
            {
                var existing = targetGroup.Mappings.FirstOrDefault(m =>
                    string.Equals(m.NormalizedWebResourceName(), item.NormalizedWebResourceName(), StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    existing.LocalFilePath = item.LocalFilePath;
                    existing.Enabled = item.Enabled;
                    if (envDiffers)
                    {
                        existing.RemoteStatus = RemoteMatchState.Unknown;
                        existing.RemoteStatusDetail = string.Empty;
                    }
                }
                else
                {
                    targetGroup.Mappings.Add(new MappingItem
                    {
                        Enabled = item.Enabled,
                        WebResourceName = item.WebResourceName,
                        LocalFilePath = item.LocalFilePath,
                        RemoteStatus = envDiffers ? RemoteMatchState.Unknown : item.RemoteStatus,
                        RemoteStatusDetail = envDiffers ? string.Empty : item.RemoteStatusDetail
                    });
                }
            }

            SaveConfig();
            AppendLog(L.T(
                $"已将 {items.Count} 条映射从「{_currentGroup.Name}」Clone 到「{targetGroup.Name}」。",
                $"Cloned {items.Count} mapping(s) from \"{_currentGroup.Name}\" to \"{targetGroup.Name}\"."));
        }

        private void CreateGroupAndTransferMappings(List<MappingItem> items, bool move)
        {
            using var dlg = new GroupEditDialog(_config.SavedEnvironments);
            if (dlg.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            var envUrl = string.IsNullOrWhiteSpace(dlg.EnvironmentUrl)
                ? string.Empty
                : D365AuthService.NormalizeEnvironmentUrl(dlg.EnvironmentUrl);

            var newGroup = new MappingGroup
            {
                Name = dlg.GroupName,
                EnvironmentUrl = envUrl,
                Mappings = new List<MappingItem>()
            };

            _config.Groups.Add(newGroup);
            RecordEnvironmentUrl(envUrl);
            RefreshGroupSelectors();

            if (move)
            {
                MoveSelectedMappingsToGroup(items, newGroup);
            }
            else
            {
                CloneSelectedMappingsToGroup(items, newGroup);
            }
        }

        private void HandleManageEnvironments()
        {
            using var dlg = new EnvironmentManagerDialog(_config.SavedEnvironments);
            if (dlg.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            _config.SavedEnvironments = dlg.Environments;
            RefreshGroupSelectors();
            SaveConfig();
            AppendLog(L.T(
                $"已更新环境列表，当前共保存 {_config.SavedEnvironments.Count} 个 D365 环境。",
                $"Updated saved environments ({_config.SavedEnvironments.Count} total)."));
        }

        private void SetAllEnabled(bool enabled)
        {
            foreach (var item in _mappings)
            {
                item.Enabled = enabled;
            }

            _grid.Refresh();
            SyncMappingsAndSave();
        }

        private void SyncMappingsAndSave()
        {
            _currentGroup.Mappings = _mappings.ToList();
            SaveConfig();
            if (_proxyService.IsRunning)
            {
                _proxyService.UpdateMappings(_mappings);
            }
            UpdateSavePublishButtonText();
        }

        private void RefreshGroupSelectors()
        {
            _suppressGroupEvents = true;
            try
            {
                _cmbGroups.Items.Clear();
                foreach (var group in _config.Groups)
                {
                    _cmbGroups.Items.Add(group);
                }
                _cmbGroups.SelectedItem = _currentGroup;

                _cmbGroupEnv.Items.Clear();
                foreach (var env in _config.SavedEnvironments)
                {
                    _cmbGroupEnv.Items.Add(env);
                }
                _cmbGroupEnv.Text = _currentGroup.EnvironmentUrl ?? string.Empty;
            }
            finally
            {
                _suppressGroupEvents = false;
            }
        }

        private async Task HandleGroupChangedAsync()
        {
            if (_suppressGroupEvents)
            {
                return;
            }

            if (_cmbGroups.SelectedItem is not MappingGroup selected || selected.Id == _currentGroup.Id)
            {
                return;
            }

            _currentGroup.Mappings = _mappings.ToList();
            _currentGroup = selected;
            _config.ActiveGroupId = _currentGroup.Id;
            _config.D365Url = _currentGroup.EnvironmentUrl ?? string.Empty;

            _mappings = new BindingList<MappingItem>(_currentGroup.Mappings);
            _grid.DataSource = _mappings;
            RefreshGroupSelectors();
            UpdateSavePublishButtonText();
            SaveConfig();

            if (_proxyService.IsRunning)
            {
                _proxyService.UpdateTargetHosts(_txtHosts.Text.Trim(), _config.D365Url);
                _proxyService.UpdateMappings(_mappings);
            }

            AppendLog(L.T(
                $"已切换到分组「{_currentGroup.Name}」（环境: {(string.IsNullOrWhiteSpace(_config.D365Url) ? "未配置" : _config.D365Url)}，共 {_mappings.Count} 条映射）。",
                $"Switched to group \"{_currentGroup.Name}\" (Env: {(string.IsNullOrWhiteSpace(_config.D365Url) ? "Not configured" : _config.D365Url)}, {_mappings.Count} mapping(s))."));
            await TryRestoreSessionForCurrentGroupAsync();
        }

        private async Task HandleNewGroupAsync()
        {
            using var dlg = new GroupEditDialog(_config.SavedEnvironments);
            if (dlg.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            var envUrl = string.IsNullOrWhiteSpace(dlg.EnvironmentUrl)
                ? string.Empty
                : D365AuthService.NormalizeEnvironmentUrl(dlg.EnvironmentUrl);

            var newGroup = new MappingGroup
            {
                Name = dlg.GroupName,
                EnvironmentUrl = envUrl,
                Mappings = new List<MappingItem>()
            };

            _currentGroup.Mappings = _mappings.ToList();
            _config.Groups.Add(newGroup);
            RecordEnvironmentUrl(envUrl);

            _currentGroup = newGroup;
            _config.ActiveGroupId = newGroup.Id;
            _config.D365Url = envUrl;
            _mappings = new BindingList<MappingItem>(_currentGroup.Mappings);
            _grid.DataSource = _mappings;

            RefreshGroupSelectors();
            UpdateSavePublishButtonText();
            SaveConfig();

            if (_proxyService.IsRunning)
            {
                _proxyService.UpdateTargetHosts(_txtHosts.Text.Trim(), _config.D365Url);
                _proxyService.UpdateMappings(_mappings);
            }

            AppendLog(L.T(
                $"已新建分组「{newGroup.Name}」（环境: {(string.IsNullOrWhiteSpace(envUrl) ? "未配置" : envUrl)}）。",
                $"Created group \"{newGroup.Name}\" (Env: {(string.IsNullOrWhiteSpace(envUrl) ? "Not configured" : envUrl)})."));
            await TryRestoreSessionForCurrentGroupAsync();
        }

        private async Task HandleEditGroupAsync()
        {
            using var dlg = new GroupEditDialog(_config.SavedEnvironments, _currentGroup);
            if (dlg.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            var envUrl = string.IsNullOrWhiteSpace(dlg.EnvironmentUrl)
                ? string.Empty
                : D365AuthService.NormalizeEnvironmentUrl(dlg.EnvironmentUrl);

            var envChanged = !string.Equals(_currentGroup.EnvironmentUrl, envUrl, StringComparison.OrdinalIgnoreCase);
            _currentGroup.Name = dlg.GroupName;
            _currentGroup.EnvironmentUrl = envUrl;
            _config.D365Url = envUrl;
            RecordEnvironmentUrl(envUrl);

            RefreshGroupSelectors();
            SaveConfig();

            if (_proxyService.IsRunning)
            {
                _proxyService.UpdateTargetHosts(_txtHosts.Text.Trim(), _config.D365Url);
            }

            AppendLog(L.T(
                $"已更新分组「{_currentGroup.Name}」（环境: {(string.IsNullOrWhiteSpace(envUrl) ? "未配置" : envUrl)}）。",
                $"Updated group \"{_currentGroup.Name}\" (Env: {(string.IsNullOrWhiteSpace(envUrl) ? "Not configured" : envUrl)})."));

            if (envChanged)
            {
                foreach (var item in _mappings)
                {
                    item.RemoteStatus = RemoteMatchState.Unknown;
                    item.RemoteStatusDetail = string.Empty;
                }
                _grid.Refresh();
                await TryRestoreSessionForCurrentGroupAsync();
            }
        }

        private async Task HandleDeleteGroupAsync()
        {
            if (_config.Groups.Count <= 1)
            {
                MessageBox.Show(this,
                    L.T("至少需要保留一个分组，无法删除最后一个分组。", "At least one group must remain."),
                    L.T("提示", "Notice"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show(this,
                L.T(
                    $"确定要删除分组「{_currentGroup.Name}」及其包含的 {_mappings.Count} 条映射吗？",
                    $"Delete group \"{_currentGroup.Name}\" and its {_mappings.Count} mapping(s)?"),
                L.T("删除分组", "Delete Group"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            var deletedName = _currentGroup.Name;
            _config.Groups.Remove(_currentGroup);
            _currentGroup = _config.Groups[0];
            _config.ActiveGroupId = _currentGroup.Id;
            _config.D365Url = _currentGroup.EnvironmentUrl ?? string.Empty;

            _mappings = new BindingList<MappingItem>(_currentGroup.Mappings);
            _grid.DataSource = _mappings;
            RefreshGroupSelectors();
            UpdateSavePublishButtonText();
            SaveConfig();

            if (_proxyService.IsRunning)
            {
                _proxyService.UpdateTargetHosts(_txtHosts.Text.Trim(), _config.D365Url);
                _proxyService.UpdateMappings(_mappings);
            }

            AppendLog(L.T(
                $"已删除分组「{deletedName}」，当前切换至「{_currentGroup.Name}」。",
                $"Deleted group \"{deletedName}\". Switched to \"{_currentGroup.Name}\"."));
            await TryRestoreSessionForCurrentGroupAsync();
        }

        private async Task ApplyCurrentGroupEnvironmentAsync(string rawEnvUrl)
        {
            var trimmed = (rawEnvUrl ?? string.Empty).Trim();
            string normalized;
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                normalized = string.Empty;
            }
            else
            {
                try
                {
                    normalized = D365AuthService.NormalizeEnvironmentUrl(trimmed);
                }
                catch
                {
                    MessageBox.Show(this,
                        L.T("环境地址格式不正确，例如: https://org.crm5.dynamics.com", "Invalid environment URL, e.g. https://org.crm5.dynamics.com"),
                        L.T("提示", "Notice"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            var changed = !string.Equals(_currentGroup.EnvironmentUrl, normalized, StringComparison.OrdinalIgnoreCase);
            _currentGroup.EnvironmentUrl = normalized;
            _config.D365Url = normalized;
            RecordEnvironmentUrl(normalized);
            RefreshGroupSelectors();
            SaveConfig();

            if (_proxyService.IsRunning)
            {
                _proxyService.UpdateTargetHosts(_txtHosts.Text.Trim(), _config.D365Url);
            }

            if (changed)
            {
                foreach (var item in _mappings)
                {
                    item.RemoteStatus = RemoteMatchState.Unknown;
                    item.RemoteStatusDetail = string.Empty;
                }
                _grid.Refresh();
                AppendLog(L.T(
                    $"分组「{_currentGroup.Name}」已绑定环境: {(string.IsNullOrWhiteSpace(normalized) ? "未配置" : normalized)}",
                    $"Group \"{_currentGroup.Name}\" bound to environment: {(string.IsNullOrWhiteSpace(normalized) ? "Not configured" : normalized)}"));
                await TryRestoreSessionForCurrentGroupAsync();
            }
        }

        private async Task TryRestoreSessionForCurrentGroupAsync()
        {
            if (string.IsNullOrWhiteSpace(_config.D365Url))
            {
                UpdateAccountDisplay(null, string.Empty);
                return;
            }

            try
            {
                var session = await _authService.TrySilentLoginAsync(_config);
                if (session != null)
                {
                    UpdateAccountDisplay(session.Username, session.EnvironmentUrl);
                }
                else
                {
                    UpdateAccountDisplay(null, _config.D365Url);
                }
            }
            catch
            {
                UpdateAccountDisplay(null, _config.D365Url);
            }
        }

        private void RecordEnvironmentUrl(string? envUrl)
        {
            if (string.IsNullOrWhiteSpace(envUrl))
            {
                return;
            }

            _config.SavedEnvironments.RemoveAll(e => string.Equals(e, envUrl, StringComparison.OrdinalIgnoreCase));
            _config.SavedEnvironments.Insert(0, envUrl!);
        }

        private void RecordRecentBatchFolder(string? folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                return;
            }

            _config.RecentBatchFolders.RemoveAll(f => string.Equals(f, folder, StringComparison.OrdinalIgnoreCase));
            _config.RecentBatchFolders.Insert(0, folder!);
            if (_config.RecentBatchFolders.Count > 10)
            {
                _config.RecentBatchFolders.RemoveRange(10, _config.RecentBatchFolders.Count - 10);
            }
        }

        private void UpdateSavePublishButtonText()
        {
            var count = _mappings.Count(m => m.Enabled);
            _btnSavePublish.Text = L.T($"☁ 一键 Save + Publish ({count})", $"☁ Save + Publish ({count})");
        }

        private void UpdateAccountDisplay(string? accountDisplay, string? envUrl)
        {
            _lastAccountDisplay = accountDisplay;
            _lastEnvDisplay = envUrl;

            if (string.IsNullOrWhiteSpace(accountDisplay))
            {
                _lblAccountStatus.Text = L.T("当前账号: 未登录", "Account: Not signed in");
                _lblAccountStatus.ForeColor = Color.FromArgb(160, 80, 0);
                _btnSignOut.Enabled = false;
            }
            else
            {
                _lblAccountStatus.Text = L.T($"当前已登录账号: {accountDisplay}", $"Signed in as: {accountDisplay}");
                _lblAccountStatus.ForeColor = Color.FromArgb(16, 124, 16);
                _btnSignOut.Enabled = true;
            }

            _lblEnvUrl.Text = string.IsNullOrWhiteSpace(envUrl)
                ? L.T("D365 环境: 未配置", "D365 Environment: Not configured")
                : L.T($"D365 环境: {envUrl}", $"D365 Environment: {envUrl}");
        }

        private void SetBusy(bool busy)
        {
            _isBusy = busy;
            _progressBar.Visible = busy;
            _btnCheckRemote.Enabled = !busy;
            _btnSavePublish.Enabled = !busy;
            _btnLogin.Enabled = !busy;
            _btnSignOut.Enabled = !busy && _authService.IsSignedIn;
            UseWaitCursor = busy;
        }

        private void SaveConfig()
        {
            try
            {
                _configService.Save(_config);
            }
            catch (Exception ex)
            {
                AppendLog(L.T($"[配置保存失败] {ex.Message}", $"[Save Config Failed] {ex.Message}"));
            }
        }

        private void AppendLog(string message)
        {
            if (InvokeRequired)
            {
                BeginInvoke((Action)(() => AppendLog(message)));
                return;
            }

            var line = $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}";
            _txtLog.AppendText(line);
        }

        private void ShowServiceWorkerGuideDialog()
        {
            var guideText = L.T(
                "D365 UCI 会通过浏览器 Service Worker 缓存 WebResource，开启本地映射后请按以下步骤操作：\n\n" +
                "1. 在 Chrome / Edge 中按 F12，切换到「Application（应用）」面板；\n" +
                "2. 点击左侧菜单中的「Service Workers」；\n" +
                "3. 勾选顶部的「Bypass for network」（跳过 Service Worker 直接走网络），\n" +
                "   或者直接点击下方对应 D365 域名的「Unregister（注销）」；\n" +
                "4. 回到 D365 页面按 Ctrl + Shift + R 强制刷新！\n\n" +
                "【如何确认已生效】\n" +
                "• 工具中对应文件的「本地命中」次数增加；\n" +
                "• F12 → Network 中该文件不再显示 (from service worker)，响应头出现 X-D365-Local-Mapped: true，文件内容为本地最新版本。\n\n" +
                "（停止本地映射后，取消勾选 Bypass for network 即可完全恢复原样。）",
                "D365 UCI caches WebResources via the browser Service Worker. After starting local mapping, follow these steps:\n\n" +
                "1. Press F12 in Chrome / Edge and open the \"Application\" tab;\n" +
                "2. Click \"Service Workers\" in the left sidebar;\n" +
                "3. Check \"Bypass for network\" at the top (or click \"Unregister\" for your D365 domain);\n" +
                "4. Return to D365 and hard-reload with Ctrl + Shift + R!\n\n" +
                "[How to verify it's working]\n" +
                "• \"Local Hits\" increments in this tool;\n" +
                "• In F12 → Network, the file no longer shows (from service worker), response headers include X-D365-Local-Mapped: true, and the file content matches your local version.\n\n" +
                "(Uncheck \"Bypass for network\" after stopping local mapping to restore normal behavior.)");

            MessageBox.Show(this, guideText,
                L.T("浏览器生效必做步骤（绕过 Service Worker 缓存）", "Required Browser Steps (Bypass Service Worker Cache)"),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnMainFormClosing()
        {
            _config.ProxyPort = (int)_numPort.Value;
            _config.TargetHostPatterns = _txtHosts.Text.Trim();
            _currentGroup.Mappings = _mappings.ToList();
            SaveConfig();

            _proxyService.Stop();
        }
    }
}
