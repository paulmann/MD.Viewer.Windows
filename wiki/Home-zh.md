# MD Viewer for Windows（中文）

Windows 10/11 原生 Markdown 阅读器与编辑器：自研 CommonMark/GFM 解析器、布局引擎和 GDI+ 绘制。
**无需浏览器内核、无需安装 .NET、无 CDN、无遥测**——单一自包含 `mdview.exe`。

📥 **[下载最新版本](https://github.com/paulmann/MD.Viewer.Windows/releases/latest)** —— 安装包 35.5 MB · 便携 exe 50.4 MB

| | |
| --- | --- |
| **模式** | 渲染 (`Ctrl+R`) · 源码 (`Ctrl+U`) · 编辑器 (`Ctrl+E`；`Ctrl+Shift+P` 实时预览) |
| **复制** | Markdown (`Ctrl+Shift+C`)、HTML/`CF_HTML` (`Ctrl+Shift+H`)、HTML 片段（仅 body）；导出 HTML、纯文本、PNG、直接 PDF；命令面板（`Ctrl+K`） |
| **编码** | BOM (UTF-8/UTF-16LE/BE)、严格 UTF-8、Windows-1251；文件 → 编码；保存保留编码与 BOM |
| **导航** | 最近文件 (10)、历史 `Alt+←/→`、重新载入全部标签页 (`Shift+F5`)、大纲、搜索 |
| **工具** | 文档统计、外部编辑器、复制路径/名称、便携模式 (`--portable` / `mdview.portable`) |
| **语言** | 英语、俄语、德语、西班牙语、中文、印地语（设置 → 语言，`--lang`） |
| **公式/图表** | KaTeX/MathJax（约 210 个符号）、Mermaid：flowchart、sequence、pie、class、state、gantt、journey |
| **安全** | 链接确认策略、禁止启动可执行文件、屏蔽设备路径、按需支持 SMB/URL 来源、URL 清理、解析器/图片/文件限制、原子保存、`--force` |
| **网络** | 仅按需：打开 http/https URL（`Ctrl+L`、CLI、拖放）与 SMB 路径及其相对图片/链接；本地文档不触发 SMB |

## Wiki 页面

* [快速开始](Getting-Started-zh) · [标签页与屏幕](Tabs-and-Screens-zh) · [公式](Formulas-zh) ·
  [Markdown 支持](Markdown-Support-zh) · [命令行](Command-Line-zh) · [构建](Building-zh) ·
  [故障排除](Troubleshooting-zh) · [更新日志](Changelog-zh)。

## 其他语言

[English](Home) · [Русский](Home-ru) · [Deutsch](Home-de) · [Español](Home-es) · 中文 ·
[हिन्दी](Home-hi)。README：[English](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.md)、
[Русский](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.ru.md)、
[Deutsch](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.de.md)、
[Español](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.es.md)、
[中文](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.zh.md)、
[हिन्दी](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.hi.md)。

## 许可

PolyForm Noncommercial 1.0.0 — 见 [LICENSE](https://github.com/paulmann/MD.Viewer.Windows/blob/main/LICENSE)。

## 1.10.1 新功能

* **csharp-code-review**：运行完整审查流水线（StyleCop/Roslynator/SonarAnalyzer 与 `dotnet format`）；分析器自动修复和手动修复消除了生产代码中的 Bug/Vulnerability/Critical/Blocker 发现，第三次复查不再发现此类问题。
* **可靠性** — 为图表/LaTeX 解析器、`InlineParser`、`FindInFiles` 和 `EpubExporter` 中的所有 `Regex` 添加显式超时；修复 MathParser 否定表中的重复项、相同分支、浮点哨兵精确比较以及多余的 `continue`；`CancellationToken` 贯穿 `Task.Run`、`ContinueWith`、`WriteAsync` 和 `FlushAsync`，并在 `WebFetch` 与测试服务器中使用异步写入。
* **加固与清理** — `RevealInExplorer` 和打印设置使用 `explorer.exe` 绝对路径；从德语/印地语提示中移除字面量 `http://`；删除无用字段/局部变量和多余的 null-forgiving 运算符；改进 `DefinitionItem`、`CommandNames`、`PaperSizeNames`、线程安全锁、本地化和格式。
* 602 项检查，0 条编译警告。
