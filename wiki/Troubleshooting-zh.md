# 故障排除

## “You must install or update .NET to run this application”

你运行的是**开发构建**：`dotnet build` 生成 `mdview.dll`，没有 exe。仓库中唯一的 `mdview.exe` 是
`artifacts/publish/mdview.exe`（以及发布页文件），运行时已内置，无需安装 .NET。

## 链接打不开或要求确认

只有 `http`/`https`/`mailto`/`ftp` 以及文档目录内的本地 `.md`/`.mdown`/`.txt` 会直接打开。其他本地文件
和目录外路径会弹出确认（默认**否**）。可执行文件（`.exe`、`.bat`、`.hta`、`.msi`、`.lnk` 等审计黑名单）
**从不启动**——只提供在资源管理器中定位（通过 `ArgumentList` 传入 `explorer.exe /select`）。

SMB/UNC 路径（`\\server\share\…`、`file://server/...`）与 http/https URL 可按需打开：「文件 → 打开 URL…」
（`Ctrl+L`）、CLI 或拖放到窗口。SMB/URL 文档中的相对图片/链接以其为基准解析；本地文档仍不会因绝对
UNC 图片而访问 SMB。设备命名空间（`\\.\`、`\\?\`）被拒绝。目录内 `png/jpg/jpeg/gif/webp/pdf` 链接
通过系统关联打开。导出的 HTML 会删除控制字符以及 `javascript:`、`data:text/html`、`file:`、畸形 `java<TAB>script:`。

## 文件太大或像二进制文件

`FileGuard` 拒绝超过 **64 MB** 的文档；前 4 KB 出现 NUL 时询问“仍要打开？”（默认否）。
图片限制：文件 64 MB / data URI 10 MB / 1 亿像素 / 单边 32 000 px。

## 文档卡住或公式栈溢出

块嵌套上限 64（`MaxBlockDepth`），产生 `info` 诊断 `Block nesting limit reached`；TeX 递归上限 100
（`MaxMathDepth`）。超出部分安全降级为文本或空公式行。

## 公式显示为源码

未知命令或环境——见 [公式](Formulas-zh)；公式永远不会破坏页面。

## 设置在哪里？

`%APPDATA%\MD.Viewer\settings.json`；使用 `--portable` 或 `mdview.portable` 标记时位于 exe 旁。原子写入，
超过 1 MB 忽略，`--reset-settings` 恢复默认；`--diagnostics` 显示目录和来源（`roaming`/`portable`/`override`）。
诊断信息不包含文档内容。

## 模式或编码不对

文件始终以渲染模式打开；**视图 → 记住上次视图模式** 可恢复旧行为。编码：BOM → 严格 UTF-8 →
Windows-1251；**文件 → 编码 → 重新载入为…** 可强制指定；保存保留编码与 BOM。

## 截图空白

`Control.DrawToBitmap` 无法捕获双缓冲控件——使用 `--screenshot`（`PrintWindow`）或 `-Task shots`；
已存在文件需 `--force`。

## 诊断

```powershell
mdview.exe --version
mdview.exe --diagnostics
mdview.exe --ui-dump
```

## 1.9.1 说明

* **从 HTML 粘贴的链接** — 含控制字符或反斜杠协议（`java<TAB>script:x`、`java\script:x`）、UNC 路径和盘符路径不会保留为链接目标；查询或片段中含冒号的相对链接仍会转换。DOCX 导入器拒绝任何 DTD/实体声明。
* **打印预览** — 在**页面设置…**中更改打印机会同步侧栏，作业也会发送到该打印机；已移除的打印机会由该位置上的设备替代；驱动错误显示消息而不是关闭对话框。

## 1.9.0 说明

* **“This app doesn't support print preview”** — `Ctrl+P`、**文件 → 打印…** 和 `--print` 现在打开 MD Viewer 自带的预览窗口，不再使用 Windows 11 系统对话框。在预览中选择设置并按 **打印**（或 `Enter`）；`Esc` 关闭。
* 质量、纸盒和双面行仅在所选打印机驱动报告相应能力时显示。页面设置和打印机属性会打开驱动自己的对话框；打印到文件写入所选打印机驱动的输出。

## 1.8.0 说明

* 未知的 `--profile` 值 — 命令行会拒绝（`unknown profile`）；设置中回退为 `full`。
* 打开时恢复了草稿 — 存在比文件更新的自动保存快照；请保存文档或放弃草稿。
* `--check-links` 仅离线检查本地文件；报告不安全协议、UNC/设备路径和缺失锚点，不打开任何目标。
* DOCX 导入拒绝超过 512 个条目或解压后超过 32 MB 的包以及任何路径穿越。
