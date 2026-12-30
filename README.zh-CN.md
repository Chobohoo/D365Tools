# D365 WebResource Mapper（本地映射与一键发布工具）

[English](./README.md) | 简体中文

一款基于 **.NET Framework 4.8 (WinForms)** 开发的 Dynamics 365 / Dataverse 辅助开发小工具。通过内嵌本地 HTTPS 代理，将 D365 站点中的多个 WebResource 实时映射为本地文件，无需频繁上传发布即可刷新预览；停止映射即恢复原样，同时支持**一键 Save + Publish** 直接发布到 D365。

---

## 界面预览

![D365 WebResource Mapper 界面预览](./docs/screenshot.png)

---

## 核心功能

- **多文件本地映射（无侵入、停止即恢复）**
  - 基于 [Titanium.Web.Proxy](https://github.com/justcoding121/titanium-web-proxy) 拦截 `/WebResources/{name}` 请求（兼容 UCI 带版本号哈希的 URL），直接返回本地磁盘文件并附带禁缓存响应头。
  - 仅解密配置的 D365 域名（默认 `*.dynamics.com;*.dynamics.cn`），其他网站流量直接透传，不影响日常上网。
  - 自动检测并链式转发已有 Windows 上游代理，停止映射或退出程序时自动还原原系统代理设置。
- **映射分组与多环境管理**
  - 支持按项目/解决方案/环境（如 DEV、UAT）创建多个映射分组，每组独立绑定对应的 D365 环境地址。
  - 内置**环境管理**弹窗，可手动添加、排序、删除多个 D365 环境供各分组下拉选用。
  - 支持在映射列表中单选/多选后**右键「移动到分组」或「Clone 到分组」**。
- **按目录批量导入**
  - 支持选择本地目录并配置 WebResource 前缀与文件后缀过滤。
  - 修改前缀时预览表格**实时刷新**，导入前可直接双击手动编辑任意 WebResource 名称或取消勾选。
  - 自动记住**最近 10 次使用的目录**，下拉选中后再点「选择目录...」可直接定位到该路径。
- **D365 远端匹配检测**
  - 一键校验映射表中的文件在 D365 远端是否存在（`✓ 已匹配` / `✗ 未找到`），若未找到精确同名文件会自动检索并提示相似名称。
- **一键 Save + Publish & 免重复授权登录**
  - 基于 **MSAL.NET**（OAuth 2.0 浏览器授权）登录，令牌经 **Windows DPAPI** 加密持久化到本地，下次打开自动静默恢复登录状态，顶部常驻显示当前已登录账号与环境。
  - 通过 Dataverse Web API v9.2 批量上传勾选文件（`PATCH /webresourceset`），并合并为一次 `PublishXml` 请求完成发布。

---

## 环境要求

- Windows 10 / 11
- [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48)
- 从源码编译：Visual Studio 2022 或 .NET SDK（含 .NET Framework 4.8 Targeting Pack）

---

## 编译与运行

使用命令行编译：

```powershell
dotnet build D365WebResourceMapper.sln -c Release
```

编译产物位于：

```text
D365WebResourceMapper\bin\Release\net48\D365WebResourceMapper.exe
```

也可以直接用 Visual Studio 2022 打开 `D365WebResourceMapper.sln` 按 **F5** 启动。

---

## 使用说明

1. **配置映射**
   - 点击 **+ 添加映射** 添加单个文件，或点击 **+ 批量目录** 批量导入整个文件夹。
   - 勾选需要参与本地映射和发布的文件。
2. **开启本地映射**
   - 点击 **▶ 开启本地映射**。首次运行时请在 Windows 安全弹窗中点击“是”，以信任本地自签名根证书。
3. **浏览器绕过 D365 Service Worker 缓存（重要！）**
   - D365 UCI 会通过浏览器 **Service Worker** 缓存 WebResource，即使在 Network 勾选 `Disable cache`，请求仍可能被 Service Worker 拦截返回旧文件。
   - 在 Chrome / Edge 按 **`F12`** → 切换到 **`Application`（应用）** → 左侧点击 **`Service Workers`** → 勾选顶部的 **`Bypass for network`**（或点击对应 D365 域名的 **`Unregister`**）。
   - 回到 D365 页面按 **`Ctrl + Shift + R`** 强制刷新。
   - 在 `F12 → Network` 中看到响应头出现 `X-D365-Local-Mapped: true`，且工具中「本地命中」次数增加，即表示本地文件已生效。
4. **停止映射**
   - 点击 **■ 停止本地映射**（或直接关闭软件），系统代理会自动还原，刷新 D365 即恢复服务器原始版本。
5. **一键 Save + Publish**
   - 点击右上角 **登录 / 切换账号** 完成一次 OAuth 授权。
   - 点击 **☁ 一键 Save + Publish**，即可将当前分组中勾选的所有本地文件上传并发布到对应 D365 环境。

---

## 安全与本地数据说明

- **不保存明文密码**：OAuth 令牌缓存使用 Windows DPAPI（`DataProtectionScope.CurrentUser`）加密保存在当前用户目录：
  - `%AppData%\D365WebResourceMapper\msal_cache.bin`
- 分组配置、环境列表与最近目录记录保存在：
  - `%AppData%\D365WebResourceMapper\config.json`
- 运行本地代理时生成的自签名根证书私钥（`rootCert.pfx`）已被 `.gitignore` 忽略，**切勿将 `bin/` 目录或 `rootCert.pfx` 提交到 Git 仓库**。
