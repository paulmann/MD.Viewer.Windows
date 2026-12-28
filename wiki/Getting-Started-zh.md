# 快速开始

## 安装

运行 `MD.Viewer-1.11.1-setup.exe`：安装到 `C:\Program Files\Deynekin\MD.Viewer`，创建开始菜单/桌面快捷方式并关联 `.md`（静默参数见 `docs/INSTALLER.md`）。
**便携**：`mdview.exe` 可放在任意位置，.NET 运行时已内置；`--portable` 或 exe 旁的 `mdview.portable`
标记文件会把 `settings.json` 放在程序目录。

## 模式

渲染 (`Ctrl+R`)、源码 (`Ctrl+U`，只读)、编辑器 (`Ctrl+E`)；`Ctrl+Shift+M` 切换模式，
`Ctrl+Shift+P` 显示实时预览。无参数时恢复上次会话（最多 8 个标签页）；`--no-session` 启动空窗口。

## 新增功能

* **编辑 → 复制为 Markdown** (`Ctrl+Shift+C`)；**复制为 HTML** (`Ctrl+Shift+H`) 生成标准
  `CF_HTML`（字节偏移、片段标记）并同时写入 `UnicodeText`；**复制 HTML 片段** 仅复制 body。
* **文件 → 编码 → 重新载入为…**（UTF-8 / UTF-16 / Windows-1251）；状态栏显示实际编码，保存保留编码与 BOM。
* **文件 → 最近文件**（最多 10 个）、**视图 → 后退/前进** (`Alt+←/→`)、**视图 → 统计**、
  **在外部编辑器中打开**（可配置命令）、复制路径/名称、**重新载入全部标签页** (`Shift+F5`)。

## 安全

可执行文件永不启动（仅提供在资源管理器中定位）；其他本地文件和文档目录外的路径需要确认（默认“否”）；
UNC/SMB 路径与 http/https URL 可按需打开；超过 64 MB 的文档拒绝打开，二进制文件（前 4 KB 含 NUL）需要确认。详见
[故障排除](Troubleshooting-zh) 和 [命令行](Command-Line-zh)。

## 快捷键

`Ctrl+O` 打开 · `Ctrl+S` 保存 · `F5`/`Shift+F5` 重新载入 · `Ctrl+Shift+C/H` 复制 Markdown/HTML ·
`Alt+←/→` 历史 · `Ctrl+F` 查找 · `Ctrl+W/T/Tab` 标签页 · `Ctrl+±/0` 缩放 ·
`Ctrl+Shift+M/L` 模式/主题 · `Ctrl+,` 设置 · `F1` 帮助。

## 设置

`%APPDATA%\MD.Viewer\settings.json`（便携模式下在 exe 旁）；原子写入；超过 1 MB 的文件被忽略。

## 1.11.1 新功能

* **深色菜单** — 主菜单以及文档和编辑器的上下文菜单改用当前主题的调色板绘制（背景、悬停、文字、箭头、勾选和分隔线），不再使用系统浅色菜单。
* **快捷键修复** — **“自定义快捷键…”** 位于主菜单顶部，F1 列表更名为 **“快捷键参考”**；编辑器的表格和按钮遵循主题，禁用的按钮在深色和浅色主题下都清晰可读，对话框具有深色标题栏，设置窗口中的按钮宽度适合其文字。
* **快捷键参考** — 对话框按文本调整高度，其“确定”按钮遵循主题。
* **测试** — 608 → 611。
