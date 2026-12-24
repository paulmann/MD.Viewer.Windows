# Markdown 支持

CommonMark 核心加 GFM 与 MD.Scribe 扩展。完整契约见
[docs/MARKDOWN.md](https://github.com/paulmann/MD.Viewer.Windows/blob/main/docs/MARKDOWN.md)。

| 区域 | 支持内容 |
| --- | --- |
| 标题 | ATX/setext、`{#id}`、编号 |
| 强调 | 粗体、斜体、删除线、`==mark==`、`^sup^`、`~sub~` |
| 代码 | 带 `title="…"` 的围栏、缩进代码、约 20 种语言高亮、复制按钮 |
| 表格 | 列对齐、斑马纹、双列术语表提示 |
| 列表 | 嵌套、有序、任务列表复选框 |
| 引用 | 引用与 GitHub 提示（`> [!NOTE]` …） |
| 脚注 | 引用式与内联，底部汇总 |
| 扩展 | `[TOC]`、YAML front matter、定义列表、emoji（255）、智能标点 |
| 公式 | `$inline$`、`$$display$$` — KaTeX/MathJax，见 [公式](Formulas-zh) |
| 图表 | Mermaid：flowchart、sequence、pie、class、state、gantt、journey |
| 图片 | 相对文档解析、alt 说明、缺失占位 |

## 安全与限制

* **URL 清理器**删除控制字符 U+0000–U+001F/U+007F；仅允许 `http`、`https`、`mailto`、`ftp`、相对路径和
  `data:image/png|jpeg|gif|webp`；`javascript:`、`data:text/html`、`file:` 与畸形协议
  （`java<TAB>script:`）变为空 href；相对路径与 `\\server\share\…` 由链接策略解析。HTML 导出使用同一策略。
* **块嵌套**上限 64（`MaxBlockDepth`），超限内容降级为文本并在 `MarkdownDocument.Diagnostics` 写入
  `info` 级 `Block nesting limit reached`。**数学递归**上限 100。
* **图片**：文件 64 MB / data URI 10 MB / 1 亿像素 / 单边 32 000 px；本地/SMB/data/http(s) 图片均以
  `validateImageData: true` 加载；本地文档中的绝对 UNC 图片被拒绝。**文件**：超过 64 MB 拒绝；
  二进制文件（前 4 KB 含 NUL）需确认；设备命名空间被拒绝。
* **原始 HTML 永不执行**（显示为源码）；网络仅按需使用（http/https 文档与图片，最多 5 次重定向、
  系统代理、无 Cookie、64 MB 上限）；不支持的 Mermaid 类型显示源码。

## 链接

文档目录内的 `.md/.mdown/.txt` 在查看器中打开，`png/jpg/jpeg/gif/webp/pdf` 通过系统关联打开；
其他本地文件或目录外路径需要确认；可执行文件永不启动；设备命名空间（`\\.\`、`\\?\`）被拒绝；
SMB/UNC 路径与 http/https 来源按需工作；本地文档中的绝对 UNC 图片仍被阻止。

## 配置与新图表（1.8.0）

* **配置** — `full`（默认）、`commonmark`、`github`、`obsidian`。CommonMark 关闭表格、删除线、任务列表、脚注、定义列表、marks、emoji、数学、Mermaid、属性、front matter、智能标点和单换行分段；GitHub 保留 GFM、front matter 和 Mermaid；Obsidian 保留库语法。
* **Mermaid** — `sankey-beta`、`radar-beta`、`treemap-beta`、`kanban`、`packet-beta`、`requirementDiagram`、`architecture-beta`、C4（`C4Context`/`Container`/`Component`/`Dynamic`/`Deployment`）和 `zenuml` 由内置解析器与绘图器原生支持；非法值与未知类型安全回退到源码卡片。
