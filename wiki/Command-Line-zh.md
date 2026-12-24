# 命令行

```text
mdview [file.md | http(s)://… | \\server\share\file.md] [more…] [options]
```

多个来源（本地文件、SMB/UNC 路径、http/https URL）作为标签页打开；`Ctrl+L` 可在窗口中打开 URL。
退出码：`0` 成功，`2` 参数错误/缺少输入/输出等于源文件，`3` 目标文件已存在且未加 `--force`。

## 外观与导航

| 参数 | 含义 |
| --- | --- |
| `--mode <render\|source\|editor>` | 启动模式（接受 `raw`、`text`、`preview`） |
| `--theme <light\|dark\|auto>` | 主题 |
| `--zoom <1.25\|125%\|+10%>` | 缩放；拒绝非有限数值 |
| `--width <px>` | 阅读宽度 380…2400 |
| `--serif` / `--sans`、`--numbering` / `--no-numbering` | 字体 / 标题编号 |
| `--toc` / `--no-toc`、`--line-numbers`、`--wrap` | 大纲、行号、代码换行 |
| `--maximized`、`--fullscreen`、`--position <x,y>` | 窗口 |
| `--line <n>`、`--anchor <id>` | 跳转行/锚点 |

## 输出

| 参数 | 含义 |
| --- | --- |
| `--export <html\|text\|png\|pdf\|md>` | 无窗口导出（`pdf` 由布局引擎生成 PDF 1.4） |
| `--out <file>` | 输出路径 |
| `--force` | 覆盖已存在的输出（导出、截图、图标/对话框截图） |
| `--print` | 打印预览 |

`--export` 拒绝 `out == source`（代码 2），已有目标未加 `--force` 时返回代码 3。编码自动检测：BOM
（UTF-8/UTF-16）→ 严格 UTF-8 → Windows-1251。与 GUI 共用解析器/导出器、URL 清理，且从不执行原始 HTML。

## 其他

| 参数 | 含义 |
| --- | --- |
| `--watch` / `--no-watch` | 文件变化时重新载入 |
| `--lang <auto\|en\|ru\|de\|es\|zh\|hi>` | 界面语言（`auto` 跟随 Windows；也可在设置 → 语言中选择） |
| `--no-session`、`--reset-settings` | 忽略会话 / 恢复默认 |
| `--portable` | `settings.json` 放在 exe 旁（`mdview.portable` 自动启用） |
| `--diagnostics` | 版本、运行时、字体、DPI、主题、设置目录及来源（`roaming`/`portable`/`override`） |
| `--version`、`--help` | 版本 / 帮助 |

别名：`-m/--view`、`-l`、`-a`、`--outline`/`--sidebar`、`--max`、`-v`、`-h/-?`。

开发参数：`--screenshot <file>` / `--screenshot-delay <ms>`、`--ui-dump`、`--menu-dump`、
`--theme-clicks <n>`、`--width-clicks <n>`（≤1000）、`--scroll <px>`、`--prefs-shot <file>`、
`--about-shot <file>`、`--print-preview-shot <file>`、`--save-icon <file>`；已存在文件需 `--force`。

## 1.8.0 新增选项

| 选项 | 含义 |
| --- | --- |
| `--profile <full\|commonmark\|github\|obsidian>` | Markdown 兼容性配置（接受别名 `gfm`、`common-mark`、`cm`、`strict`） |
| `--check-links` | 本地 Markdown 文件的离线链接报告；退出码 `0` 正常、`1` 有坏链、`2` 参数/读取错误 |
| `--export docx` | 最小 OOXML DOCX 导出 |

## 1.9.0 新增选项

| 选项 | 含义 |
| --- | --- |
| `--print` | 打开内置打印预览窗口 |
| `--print-preview-shot <file>` | 开发用：截取打印预览窗口并退出 |
