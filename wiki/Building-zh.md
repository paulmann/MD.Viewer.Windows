# 构建

零依赖、无 NuGet 包、无二进制资源：`dotnet list package` 必须为空。

## 工具链

* Windows 10/11 x64，** .NET 11 SDK**（版本由 `global.json` 固定：`rollForward: latestPatch`、
  `allowPrerelease: true`；`LangVersion=preview` 启用 C# 15）。
* PowerShell 7。
* 已移除 `AllowUnsafeBlocks`；P/Invoke 使用 `DllImport`（`LibraryImport` 生成器需要 unsafe 代码）。

## 任务

```powershell
pwsh -File build/build.ps1 -Task build      # 编译
pwsh -File build/build.ps1 -Task test       # 581 项检查
pwsh -File build/build.ps1 -Task publish    # mdview.exe + artifacts/checksums.txt
pwsh -File build/build.ps1 -Task checksum   # 重新生成 SHA-256
pwsh -File build/build.ps1 -Task installer  # Inno Setup + checksums
pwsh -File build/build.ps1 -Task shots      # UI 冒烟（需桌面会话）
```

## 产物

| 任务 | 路径 | 需要安装 .NET |
| --- | --- | --- |
| `build` | `src/MdViewer.App/bin/Release/net11.0-windows/mdview.dll` | 是（故意不生成 exe） |
| `publish` | `artifacts/publish/mdview.exe`（约 50.2 MB） | 否 |
| `installer` | `artifacts/installer/MD.Viewer-x.y.z-setup.exe` | 否 |
| `publish`/`checksum` | `artifacts/checksums.txt`（`<sha256>  <路径>`） | — |

## 环境陷阱

PATH 中的 `dotnet` 可能只是运行时（脚本自行查找 SDK）；缺少 `APPDATA`/`LOCALAPPDATA` 会导致 NuGet 失败；
`DOTNET_ROOT` 指向错误运行时；PowerShell 不等待 GUI 进程（使用 `Start-Process -Wait`）；
`Control.DrawToBitmap` 无法捕获双缓冲控件——使用 `PrintWindow`。

## 签名（TODO）

构建脚本不做代码签名。发布环境具备 `signtool.exe` 与证书时，使用环境变量签名 `mdview.exe` 和安装程序
（切勿提交密钥），然后重新运行 `-Task checksum`。在此之前 `artifacts/checksums.txt` 对应未签名二进制。
