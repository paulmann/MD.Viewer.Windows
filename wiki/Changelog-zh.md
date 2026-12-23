# 更新日志

完整历史见 [CHANGELOG.md](https://github.com/paulmann/MD.Viewer.Windows/blob/main/CHANGELOG.md)。

## 1.5.0 — 2026-12-23

* **界面与安装程序**：工具栏标题不再遮挡复制按钮；语言选择改为下拉列表；“关于”/设置/查找文本在六种语言下都能完整显示；安装程序已本地化为全部六种界面语言。
* **复制**：复制为 Markdown（`Ctrl+Shift+C`）、复制为 HTML（`Ctrl+Shift+H`，标准 `CF_HTML`：`Version:0.9`、
  UTF-8 字节偏移、片段标记，并附 `UnicodeText`）以及仅 body 的 HTML 片段。
* **编码**：BOM（UTF-8/UTF-16LE/BE）、严格 UTF-8、Windows-1251；文件 → 编码；状态栏显示实际编码；
  保存保留编码和 BOM。
* **导航/工具**：最近文件 (10)、历史（`Alt+←/→`，深度 100）、文档统计、可配置外部编辑器、复制路径/名称、
  重新载入全部标签页（`Shift+F5`）、便携模式（`--portable` / `mdview.portable`）。
* **安全（VULN-01…08、HARD-01/02）**：链接确认策略与禁止启动可执行文件、`file:` 经 `Uri` 解析、UNC 屏蔽、
  去除控制字符的 URL 清理器、块/数学递归限制 64/100、图片限制 64 MB/10 MB/1 亿像素/32 000 px、1 MB 上限的
  原子设置、标签拖放 HWND 校验、CLI `--force`、64 MB 文件上限与二进制确认、`DllImport` 去 `AllowUnsafeBlocks`、
  `latestPatch`、`artifacts/checksums.txt`。
* **文档**：更新 docs、两份 README 与英文 wiki；新增本地化 README 和 wiki 页面集（`-ru`、`-de`、`-es`、`-zh`、`-hi`）。
* **PDF 与命令面板**：通过布局引擎直接导出 PDF 1.4（“文件 → 导出 → PDF…”，`--export pdf`）；
  命令面板（`Ctrl+K`）可筛选命令、标题与最近文件；六种界面语言（设置 → 语言，`--lang`）。
* **公式**：KaTeX/MathJax 词表（约 210 个符号），`math coverage`；检查数 221 → 282。

## 1.4.1 — 2026-11-24

* 修复 File 菜单可能出现在另一台显示器；新增标签拖动、`--position`、`--menu-dump`。

## 1.4.0 — 2026-11-24

* 修复表格文字越界；新增公式排版、100/75/50 % 宽度、设置对话框、多文件命令行打开。
