# MD Viewer for Windows（中文）

Windows 10/11 原生 Markdown 阅读器与编辑器：自研 CommonMark/GFM 解析器、布局引擎与 GDI+ 绘制。
**无需浏览器内核、无需安装 .NET、无 CDN、无遥测**——单一自包含 `mdview.exe`。

📥 **[下载最新版本](https://github.com/paulmann/MD.Viewer.Windows/releases/latest)** —— 安装包 35.5 MB · 便携 exe 50.4 MB

## 功能

* **模式**：渲染视图（`Ctrl+R`）、源码视图（`Ctrl+U`，只读、语法高亮）与编辑器（`Ctrl+E`；
  `Ctrl+Shift+P` 打开实时预览）。
* **复制与导出**：复制为 Markdown（`Ctrl+Shift+C`）、复制为 HTML（`Ctrl+Shift+H`，标准
  `CF_HTML`：`Version:0.9`、UTF-8 字节偏移与片段标记，同时提供 `UnicodeText`）、复制 HTML 片段
  （仅 body 内容）；导出独立 HTML、纯文本、PNG、直接 PDF（自研最小写入器，无打印对话框）与打印
  （内置页面预览，支持打印机及属性、页面设置、方向、纸张大小、质量、纸盒、颜色、双面、份数、
  逐份打印、页码范围、打印到文件）；**命令面板**（`Ctrl+K`）可筛选命令、标题与最近文件。
* **界面语言**：英语、俄语、德语、西班牙语、中文、印地语，可在“设置 → 语言”或 `--lang` 切换
  （`auto` 跟随 Windows）。
* **编码**：按 BOM（UTF-8/UTF-16LE/BE）、严格 UTF-8、Windows-1251 自动识别；**文件 → 编码 →
  重新载入为…**；状态栏显示实际编码，保存时保留原编码与 BOM。
* **导航与工具**：最近文件（10 个）、前进/后退历史（`Alt+←/→`）、重新载入全部标签页
  （`Shift+F5`）、文档统计（字数、字符、行数、标题、代码块、图片、阅读时间）、外部编辑器打开
  （可配置命令）、复制文件路径/名称、便携模式（`--portable` 或 `mdview.portable` 标记文件）。
* **公式与图表**：KaTeX/MathJax 语法（约 210 个符号及完整结构集），由自研 TeX 排版引擎绘制；
  Mermaid 原生绘制（流程图、时序图、饼图、类图、状态图、甘特图、旅程图）。
* **离线**：完全不发起网络请求；远程图片仅标记，不下载。

## 安全

* 文档链接：仅 `http/https/mailto/ftp` 以及文档目录内的本地 `.md/.mdown/.txt` 直接打开；其他
  本地文件与目录外路径需要确认（默认「否」）。可执行文件（`.exe`、`.bat`、`.hta`、`.msi`、
  `.lnk` 等）**从不启动**——只提供在资源管理器中定位。SMB/UNC 路径（`\\server\share\…`、
  `file://server/...`）可以打开（包括其相对图片与链接）；设备命名空间（`\\.\`、`\\?\`）
  仍被拒绝，本地文档不会因绝对 UNC 图片而发起 SMB 连接。网络请求仅针对您打开的
  http/https URL 或 SMB 路径及其引用的资源。
* `file:` 通过 `Uri` 解析；URL 清理器删除 U+0000–U+001F/U+007F 控制字符，仅允许白名单及
  `data:image/png|jpeg|gif|webp`；丢弃 `javascript:`、`data:text/html`、`file:` 及畸形协议
  （如 `java<TAB>script:`）。
* 限制：块嵌套 64 层、数学递归 100 层（生成 info 诊断与安全文本回退）；图片 64 MB 文件 /
  10 MB data URI / 1 亿像素 / 单边 32 000 px；超过 64 MB 的文档拒绝打开；二进制文件（前 4 KB
  含 NUL）需确认。
* 设置上限 1 MB 并原子写入；标签拖放校验来源窗口句柄（HWND）；`--export` 拒绝 `out == source`
  （退出码 2），已有目标未加 `--force` 时退出码 3；`-Task publish` 生成 SHA-256
  `artifacts/checksums.txt`（代码签名 TODO 见 `docs/BUILD.md`）。

## 命令行（部分）

| 选项 | 说明 |
| --- | --- |
| `--mode render\|source\|editor`、`--theme light\|dark\|auto` | 模式 / 主题 |
| `--zoom 1.25\|125%\|+10%`、`--width <px>` | 缩放 / 阅读宽度 |
| `--line <n>`、`--anchor <id>` | 跳转行 / 锚点 |
| `--export html\|text\|png\|pdf\|md`、`--out <file>`、`--force` | 无窗口导出；无 `--force` 不覆盖已有目标 |
| `--portable`、`--no-session`、`--reset-settings` | 便携 / 忽略会话 / 恢复默认 |
| `--diagnostics`、`--version`、`--help` | 诊断 / 版本 / 帮助 |
| `--lang auto\|en\|ru\|de\|es\|zh\|hi` | 界面语言（设置 → 语言；`auto` 跟随 Windows） |

退出码：`0` 成功，`2` 参数错误/缺少输入/目标等于源文件，`3` 目标已存在且未加 `--force`。

## 快捷键

`Ctrl+O` 打开 · `Ctrl+S` 保存 · `F5` 重新载入 · `Shift+F5` 全部重新载入 ·
`Ctrl+Shift+C` 复制 Markdown · `Ctrl+Shift+H` 复制 HTML · `Ctrl+K` 命令面板 · `Alt+←/→` 历史 ·
`Ctrl+F` 查找 · `Ctrl+W/T/Tab` 标签页 · `Ctrl+±/0` 缩放 · `Ctrl+Shift+M/L` 模式/主题 ·
`Ctrl+,` 设置 · `F1` 帮助。

## 构建

需要 `global.json` 固定的 .NET 11 SDK（`rollForward: latestPatch`）、PowerShell 7，零 NuGet 依赖
（`dotnet list package` 为空）。已移除 `AllowUnsafeBlocks`，P/Invoke 使用 `DllImport`。

```powershell
pwsh -File build/build.ps1 -Task test      # 602 项检查
pwsh -File build/build.ps1 -Task publish   # mdview.exe + artifacts/checksums.txt
pwsh -File build/build.ps1 -Task checksum
```

## 其他语言

English (README.md) · [Русский](README.ru.md) · [Deutsch](README.de.md) · [Español](README.es.md) ·
中文 · [हिन्दी](README.hi.md)。Wiki：英文基础版及本地化页面（`Home-ru`、`Home-de`、`Home-es`、
`Home-zh`、`Home-hi`）。完整文档位于 `docs/`（`ARCHITECTURE`、`BUILD`、`CLI`、`MARKDOWN`、
`TESTING`、`DESIGN`、`INSTALLER`）。

## 许可

PolyForm Noncommercial License 1.0.0 — 见 [LICENSE](LICENSE)。

## 1.10.1 新功能

* **csharp-code-review**：运行完整审查流水线（StyleCop/Roslynator/SonarAnalyzer 与 `dotnet format`）；分析器自动修复和手动修复消除了生产代码中的 Bug/Vulnerability/Critical/Blocker 发现，第三次复查不再发现此类问题。
* **可靠性** — 为图表/LaTeX 解析器、`InlineParser`、`FindInFiles` 和 `EpubExporter` 中的所有 `Regex` 添加显式超时；修复 MathParser 否定表中的重复项、相同分支、浮点哨兵精确比较以及多余的 `continue`；`CancellationToken` 贯穿 `Task.Run`、`ContinueWith`、`WriteAsync` 和 `FlushAsync`，并在 `WebFetch` 与测试服务器中使用异步写入。
* **加固与清理** — `RevealInExplorer` 和打印设置使用 `explorer.exe` 绝对路径；从德语/印地语提示中移除字面量 `http://`；删除无用字段/局部变量和多余的 null-forgiving 运算符；改进 `DefinitionItem`、`CommandNames`、`PaperSizeNames`、线程安全锁、本地化和格式。
* 602 项检查，0 条编译警告。其余 22 个测试误报和 494 个 style + 93 个 reliability 积压项有意不予抑制。
