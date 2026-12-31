# D365 WebResource Mapper

English | [简体中文](./README.zh-CN.md)

A lightweight **.NET Framework 4.8 (WinForms)** desktop utility for Dynamics 365 / Dataverse developers. It maps multiple D365 WebResources to local files via an embedded local HTTPS proxy for instant browser preview without modifying the server, and provides **one-click Save + Publish** directly to Dataverse.

---

## Screenshot

![D365 WebResource Mapper Screenshot](./docs/screenshot-en.png)

---

## Features

- **Multi-File Local Mapping (Non-Intrusive Preview)**
  - Powered by [Titanium.Web.Proxy](https://github.com/justcoding121/titanium-web-proxy). Intercepts D365 `/WebResources/{name}` requests (including version-hashed UCI URLs) and serves your local files directly with `no-cache` headers.
  - Only decrypts configured D365 hostnames (e.g., `*.dynamics.com;*.dynamics.cn`); all other traffic passes through untouched.
  - Automatically chains to any pre-existing Windows system proxy and restores the original proxy settings when stopped or closed.
- **Mapping Groups & Per-Group Environments**
  - Organize mappings into multiple groups (e.g., by solution or environment: DEV / UAT).
  - Bind each group to its own D365 environment URL and manage multiple saved environments in one place.
  - Right-click selected rows to **Move** or **Clone** mappings across groups.
- **Batch Folder Import**
  - Import multiple files from a local folder with a configurable WebResource prefix and file extension filter.
  - Real-time preview when editing the prefix, inline editing of WebResource names before import, and automatic history of the **10 most recently used folders**.
- **Remote D365 Match Verification**
  - Checks whether each mapped WebResource exists in D365 (`✓ Matched` / `✗ Not Found`) and automatically suggests similar WebResource names if an exact match is not found.
- **One-Click Save + Publish with Persistent OAuth Sign-In**
  - Uses **MSAL.NET** (OAuth 2.0 interactive browser sign-in) with tokens encrypted via **Windows DPAPI** (`CurrentUser`) and cached locally so you don't need to sign in repeatedly.
  - Displays the currently signed-in account and environment at the top bar.
  - Uploads all checked local files via Dataverse Web API v9.2 (`PATCH /webresourceset`) and publishes them in a single batch `PublishXml` call.

---

## Prerequisites

- Windows 10 / 11
- [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48)
- To build from source: Visual Studio 2022 or .NET SDK (with .NET Framework 4.8 targeting pack)

---

## Build & Run

Using the CLI:

```powershell
dotnet build D365WebResourceMapper.sln -c Release
```

The compiled executable will be located at:

```text
D365WebResourceMapper\bin\Release\net48\D365WebResourceMapper.exe
```

Or open `D365WebResourceMapper.sln` in Visual Studio 2022 and press **F5**.

---

## Usage Guide

1. **Add Mappings**
   - Click **+ 添加映射** to map a single WebResource, or **+ 批量目录** to import an entire folder.
   - Ensure the checkbox is ticked for each file you want active.
2. **Start Local Mapping**
   - Click **▶ 开启本地映射**. On the first run, approve the Windows prompt to trust the local self-signed root certificate.
3. **Bypass D365 Service Worker Cache in Browser (Important!)**
   - Dynamics 365 Unified Interface caches WebResources in a browser **Service Worker**, which can serve old files even when `Disable cache` is enabled in Network.
   - Open Chrome / Edge **DevTools (`F12`)** → **Application** → **Service Workers** → check **`Bypass for network`** (or click **Unregister** for your D365 domain).
   - Press **`Ctrl + Shift + R`** to reload the D365 page.
   - Confirm in **DevTools → Network** that the response header contains `X-D365-Local-Mapped: true` and the hit counter increments in the tool.
4. **Stop Mapping**
   - Click **■ 停止本地映射** (or close the app) to immediately restore the Windows system proxy and revert D365 to server versions.
5. **One-Click Save + Publish**
   - Click **登录 / 切换账号** to sign in once with an authorized D365 account.
   - Click **☁ 一键 Save + Publish** to upload and publish all checked files to the current group's D365 environment.

---

## Security & Local Data Storage

- **No plaintext passwords are stored.** OAuth tokens are encrypted using Windows DPAPI (`DataProtectionScope.CurrentUser`) and saved to:
  - `%AppData%\D365WebResourceMapper\msal_cache.bin`
- Group configurations, environment URLs, and folder history are saved to:
  - `%AppData%\D365WebResourceMapper\config.json`
- The local proxy root certificate (`rootCert.pfx`) is generated locally at runtime and excluded via `.gitignore`. **Never commit `rootCert.pfx` or `bin/` to version control.**
