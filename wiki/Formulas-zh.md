# 公式

`$inline$` 与 `$$display$$` 由自研 TeX 解析器读取并由自研布局引擎排版。**语法兼容 KaTeX/MathJax**：
分式、根式、上下标、`\left…\right`、上下标注、框线、间距、字体、函数、环境（`matrix`、`cases`、
`aligned`、`array` 等）以及约 210 个符号。不加载任何外部资源；直立字体为 Cambria Math。

## 限制与安全

* 编号（`\label`、`\tag`）和颜色会被解析但不绘制。
* 不支持 `\def`/`\newcommand`；未知命令/环境显示为源文本。
* **公式永不抛异常**：递归深度由 `MarkdownOptions.MaxMathDepth`（100）限制；超限时标记错误并返回安全的空行。
  30 层嵌套可正常排版。

## 验证与导出

`math coverage` 用 110 个公式（约 900 个命令）检查布局，不允许回退节点；`fix-04 recursion limits`
覆盖深度限制。屏幕、打印和 PNG 共用同一布局；HTML 导出保留 TeX 源文本于 `span.math-inline` / `span.math-display`。

## 编辑器自动补全（1.8.0）

在编辑器中输入反斜杠加命令前缀会打开补全列表；Enter/Tab 插入命令，Esc 关闭列表。
