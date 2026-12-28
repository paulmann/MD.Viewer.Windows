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

## 1.11.0 新功能

* **设置中的下拉菜单** — «Markdown 兼容性» 现在是真正的下拉菜单（4 个配置，支持悬停、点击、键盘、点击外部关闭、同时只打开一个列表，并修复活动项高亮）；新增的 **主题** 下拉菜单（**跟随 Windows / 浅色 / 深色**）遵循相同规则，并在点击确定后应用。
* **可自定义快捷键** — 可重新绑定的操作从 8 个扩展到 31 个；用户绑定会替换默认快捷键，删除了重复的硬编码 `ProcessCmdKey` 处理，菜单项显示当前快捷键。
* **快捷键编辑器** — `KeyBindingsDialog` 显示“操作 / 已分配 / 默认”表格，通过 **“分配…”** 按钮、双击、Enter 或 F2 捕获，Esc 取消，冲突会指出所属操作，支持重置单个操作或全部重置，并高亮已修改的绑定；设置窗口中有 **“快捷键…”** 按钮。
* **本地化** — 所有新字符串均已翻译为六种界面语言（en/ru/de/es/zh/hi）。
* 608 项检查，0 条编译警告。
