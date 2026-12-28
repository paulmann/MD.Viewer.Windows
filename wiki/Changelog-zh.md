# 更新日志

完整历史见 [CHANGELOG.md](https://github.com/paulmann/MD.Viewer.Windows/blob/main/CHANGELOG.md)。

## 1.11.1 — 2026-12-28

* **深色菜单**：主菜单以及文档和编辑器的上下文菜单改用当前主题的调色板绘制（背景、悬停、文字、箭头、勾选和分隔线），不再使用系统浅色菜单。
* **快捷键修复**：**“自定义快捷键…”** 位于主菜单顶部，F1 列表更名为 **“快捷键参考”**；编辑器的表格和按钮遵循主题，禁用的按钮在深色和浅色主题下都清晰可读，对话框具有深色标题栏，设置窗口中的按钮宽度适合其文字。
* **快捷键参考**：对话框按文本调整高度，其“确定”按钮遵循主题。
* 测试：608 → 611 项检查。

## 1.11.0 — 2026-12-28

* **设置中的下拉菜单**：«Markdown 兼容性» 现在是真正的下拉菜单（4 个配置，支持悬停、点击、键盘、点击外部关闭、同时只打开一个列表，并修复活动项高亮）；新增的 **主题** 下拉菜单（**跟随 Windows / 浅色 / 深色**）遵循相同规则，并在点击确定后应用。
* **可自定义快捷键**：可重新绑定的操作从 8 个扩展到 31 个；用户绑定会替换默认快捷键，删除了重复的硬编码 `ProcessCmdKey` 处理，菜单项显示当前快捷键。
* **快捷键编辑器**：`KeyBindingsDialog` 显示“操作 / 已分配 / 默认”表格，通过 **“分配…”** 按钮、双击、Enter 或 F2 捕获，Esc 取消，冲突会指出所属操作，支持重置单个操作或全部重置，并高亮已修改的绑定；设置窗口中有 **“快捷键…”** 按钮。
* **本地化**：所有新字符串均已翻译为六种界面语言（en/ru/de/es/zh/hi）。
* 测试：602 → 608 项检查。

## 1.10.1 — 2026-12-28

* **csharp-code-review**：运行完整审查流水线（StyleCop/Roslynator/SonarAnalyzer 与 `dotnet format`）；分析器自动修复和手动修复消除了生产代码中的 Bug/Vulnerability/Critical/Blocker 发现，第三次复查不再发现此类问题。剩余 22 个测试误报（确定性 `Random`、故意的 `GC.Collect`、网络测试中的 `http://`）以及 494 个 style + 93 个 reliability 积压项（主要是 S1075/SA1401/CA1859/SYSLIB1054），有意不予抑制。
* **可靠性**：为图表/LaTeX 解析器、`InlineParser`、`FindInFiles` 和 `EpubExporter` 中的所有 `Regex` 添加显式超时；修复 MathParser 否定表中的重复项、相同分支、浮点哨兵精确比较以及多余的 `continue`；`CancellationToken` 贯穿 `Task.Run`、`ContinueWith`、`WriteAsync` 和 `FlushAsync`，并在 `WebFetch` 与测试服务器中使用异步写入。
* **加固与清理**：`RevealInExplorer` 和打印设置使用 `explorer.exe` 绝对路径；从德语/印地语提示中移除字面量 `http://`；删除无用字段/局部变量和多余的 null-forgiving 运算符；改进 `DefinitionItem`、`CommandNames`、`PaperSizeNames`、线程安全锁、本地化和格式。
* 测试：602 项检查，0 条编译警告。

## 1.10.0 — 2026-12-26

* **Markdown 对象编辑器**：在编辑器或源码视图中双击链接、图片或嵌套徽章，会按部分打开独立字段（替代文本/文字、图片或链接地址、提示），并用标准 `MarkdownRenderer` 实时预览；**“选择文件…”** 按钮填充地址字段，拒绝 UNC 和设备路径，编辑器和源码视图均可用。
* **结构化行内对象**：`InlineObjectParser` 将链接、图片和嵌套徽章拆分为各个部分（转义、空地址与尖括号地址、引号/括号标题、引用/列表/代码围栏容器）；每个部分拥有独立的令牌类型以及浅色/深色主题中的调色板颜色，并通过 WCAG 检查。
* **编辑器与源码视图的大纲导航**：容器内的标题保留绝对行号，大纲可在编辑器、源码视图和分栏预览中跳转到标题，大型文档在后台解析大纲，分栏预览的后退/前进历史可恢复。
* **修复**：使用 `TextFormat.Typographic` 绘制文本，使字形不超出选区矩形和光标；定时器、监视器、渲染器和取消令牌均被释放，后台任务正确取消，后台布局不会应用到其他标签页，修复预览同步和 math 块解析缓存，规范化文本匹配不再分配内存，引用前缀后的制表符可正常处理。
* 测试：584 → 602 项检查。

## 1.9.1 — 2026-12-24

* **安全（MDV-015、MDV-016）**：`HtmlToMarkdown.IsSafeUrl` 在解析协议前移除控制字符（因此 `java<TAB>script:x` 按 `javascript:` 处理），拒绝反斜杠、UNC 和混合斜杠目标，并保留冒号属于路径、查询或片段的相对链接（`search?q=a:b`、`docs/page.md#sec:1`）；`DocxImporter` 以 `DtdProcessing.Prohibit`、无 XML 解析器和受限的实体/文档字符数读取 `word/document.xml`。粘贴 HTML 的链接和图片源现在经过该过滤器（栅格 data URI 仅对图片保留）。
* **打印预览**：在**页面设置…**中选择的打印机现在会被面板采用并用于打印；刷新打印机列表时若所选打印机消失则应用后备打印机；超出 `InvalidPrinterException`/`Win32Exception` 的驱动故障由共享的 `IsPrinterFailure` 过滤器捕获；`--print` 帮助改为“open the print preview”。
* 测试：581 → 584 项检查。

## 1.9.0 — 2026-12-24

* **打印预览**：`Ctrl+P`、菜单和 `--print` 打开 MD Viewer 自带的预览窗口，而不是 Windows 11 对话框（“This app doesn't support print preview”）；页面由与打印相同的 `DocumentPrinter` 绘制。
* **打印设置**：打印机选择与刷新、打印机属性、“添加打印机…”链接、页面设置、方向、纸张大小、质量、纸盒、颜色模式、双面、份数、逐份打印、页码范围、打印到文件、页面导航、“整页”/“页宽”缩放、直接打印；`--print-preview-shot` 用于开发截图。
* **修复**：在块边界提前结束的页面不再在底部绘制下一页开头（按 `PageSpan` 裁剪）；如果打印机驱动在读取页面属性时抛出异常，预览几何回退到 A4。
* 测试：575 → 581 项检查。

## 1.8.0 — 2026-12-24

* **Mermaid**：原生 `sankey-beta`、`radar-beta`、`treemap-beta`、`kanban`、`packet-beta`、`requirementDiagram`、`architecture-beta`、C4 和 `zenuml`，带校验与测试。
* **配置**：`full`、`commonmark`、`github`、`obsidian`（`--profile`，别名 `gfm`、`common-mark`、`cm`、`strict`）。
* **编辑器**：斜杠命令、HTML/CF_HTML 粘贴为 Markdown、锚点/文件/emoji/TeX 自动补全。
* **文档**：DOCX 导出/导入、带 20 个快照的草稿自动保存、文件搜索（`Ctrl+Shift+F`）、链接检查（`--check-links`）、可重绑快捷键。
* **质量**：模糊测试、soak、120 KB 基准；575 项检查，0 条警告；修复标题编号、剪贴板重试、gantt 溢出、pie NaN/Infinity 和 block 列数上限。

## 1.7.0 — 2026-12-24

* 阅读体验：渲染视图选择与右键菜单；编辑器：格式菜单、自动配对、行操作；公式：物理/化学/单位、公式编号、颜色、宏；原生 `erDiagram`、`gitGraph`、`mindmap`、`timeline`、`quadrantChart`、`xychart`、`block`；DOT/D2/PlantUML 适配；安全 HTML 子集；输入格式 CSV/TSV、ipynb、RST、AsciiDoc、LaTeX、Rmd/qmd；EPUB 3/PDF/SVG 导出；460 项检查。

## 1.6.3 — 2026-12-23

* **安全审查修复（MDV-001…009）**：UNC 链接在任何 SMB 探测前先检查（本地文档直接拒绝，SMB 文档
  仅限自身共享，确认对话框先于 `File.Exists`）；ShellExecute 改用图片/PDF 白名单；重定向与图片
  固定已验证的 DNS 地址（防止 rebinding），解析缓存带 TTL 且失败时按私有处理；图片缓存改为有界
  LRU（降采样与 SHA-256 data-URI 键）；仅 PNG/JPEG/GIF/WebP 签名进入 GDI+；无窗口导出需
  `--allow-remote-images`；标签拖放需要本进程的有效 HWND；每次排版远程图片有 10 秒预算；重新加载
  遵守 64 MB 上限。检查数 322 → 339。

## 1.6.2 — 2026-12-23

* **外部图片许可**：外部 http/https 图片默认被阻止；若打开的文档使用外部图片，会在文档上方显示
  **允许外部图片** 按钮条（针对当前文档/标签页），点击后重新排版。命令面板提供入口，六种语言，
  基于 AST 的 `DocumentImages` 检测；无窗口导出与打印保持加载图片。检查数 319 → 322。

## 1.6.1 — 2026-12-23

* **来源层安全**：拒绝含凭据、空主机或超过 8 192 字符的 URL；逐跳校验重定向（仅 http/https 且有主机、
  最多 5 次、禁止 https → http 与 public → private）；除非文档位于同一主机，远程图片禁止访问
  loopback/私有/link-local 主机；https 文档不加载 http 图片；SMB 图片只能留在文档所在共享；
  每次排版最多 24 个远程请求、8 秒超时；导出的 HTML 丢弃 UNC 与协议相对 URL；由 URL 派生的文件名
  会净化。305 → 319 项检查（`source security`）。

## 1.6.0 — 2026-12-23

* **URL 与 SMB 来源**：支持打开 http/https URL（「文件 → 打开 URL…」、`Ctrl+L`、CLI、拖放、最近文件、会话）
  与 `\\server\share\…` 路径；相对图片/链接以文档 URL/共享为基准解析，远程图片沿用 64 MB / 1 亿像素 /
  单边 32 000 px 限制；`--export` 接受 URL，URL 文档通过「另存为」保存。遵循 HTTP `Content-Type charset`；
  设备命名空间仍被拒绝；本地文档不会因绝对 UNC 图片而触发 SMB。
* **菜单位置**：`…` 文件菜单按钮移至工具栏最左侧第一位；二级/三级菜单保持在其显示器上
  （`--menu-dump` 报告子菜单）；共 305 项检查。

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
