using MdViewer.Core.Formats;
using MdViewer.Core.Markdown;

namespace MdViewer.Tests;

/// <summary>Conversion of other input formats to the shared Markdown AST.</summary>
public static class InputFormatTests
{
    public static void Run()
    {
        Harness.Suite("input formats");

        Harness.Test("CSV becomes a GFM table with escaping and header detection", () =>
        {
            const string csv = "Name,Value,Note\nAlpha,1,\"a|b\"\nBeta,2,plain\n";
            string markdown = InputFormats.Convert(csv, "data.csv");
            Harness.Contains(markdown, "| Name | Value | Note |", "header row");
            Harness.Contains(markdown, "| --- | --- | --- |", "delimiter row");
            Harness.Contains(markdown, "| Alpha | 1 | a\\|b |", "escaped pipe");

            MarkdownDocument document = new MarkdownParser().Parse(markdown);
            TableBlock table = document.Blocks.OfType<TableBlock>().Single();
            Harness.Equal(3, table.Headers.Length, "columns");
            Harness.Equal("Alpha", table.Rows[0][0], "cell value");
        });

        Harness.Test("semicolon and TSV delimiters are detected", () =>
        {
            string semicolon = InputFormats.Convert("a;b\n1;2\n", "x.csv");
            Harness.Contains(semicolon, "| a | b |", "semicolon table");
            string tsv = InputFormats.Convert("a\tb\n1\t2\n", "x.tsv");
            Harness.Contains(tsv, "| a | b |", "tab table");
        });

        Harness.Test("Jupyter notebooks become markdown cells, code fences and outputs", () =>
        {
            const string notebook = """
                {
                  "cells": [
                    {"cell_type": "markdown", "metadata": {}, "source": ["# Notebook\n", "Intro text"]},
                    {"cell_type": "code", "metadata": {}, "source": ["print(42)"],
                     "outputs": [
                       {"output_type": "stream", "name": "stdout", "text": ["42\n"]},
                       {"output_type": "display_data", "data": {"image/png": "iVBORw0KGgo=", "text/plain": ["<Figure>"]}}
                     ]}
                  ],
                  "metadata": {"language_info": {"name": "python"}},
                  "nbformat": 4
                }
                """;
            string markdown = InputFormats.Convert(notebook, "demo.ipynb");
            Harness.Contains(markdown, "# Notebook", "markdown cell");
            Harness.Contains(markdown, "```python", "code fence");
            Harness.Contains(markdown, "print(42)", "code body");
            Harness.Contains(markdown, "```text", "stream output");
            Harness.Contains(markdown, "data:image/png;base64,iVBORw0KGgo=", "png output");
        });

        Harness.Test("reStructuredText headings and code blocks convert", () =>
        {
            const string rst = """
                Title
                =====

                Section
                -------

                .. code-block:: python

                    print("hi")
                """;
            string markdown = InputFormats.Convert(rst, "doc.rst");
            Harness.Contains(markdown, "# Title", "h1");
            Harness.Contains(markdown, "## Section", "h2");
            Harness.Contains(markdown, "```python", "code fence");
            Harness.Contains(markdown, "print(\"hi\")", "code body");
        });

        Harness.Test("AsciiDoc headings and source blocks convert", () =>
        {
            const string adoc = """
                = Guide

                == Install

                [source,bash]
                ----
                dotnet build
                ----
                """;
            string markdown = InputFormats.Convert(adoc, "guide.adoc");
            Harness.Contains(markdown, "# Guide", "h1");
            Harness.Contains(markdown, "## Install", "h2");
            Harness.Contains(markdown, "```bash", "code fence");
            Harness.Contains(markdown, "dotnet build", "code body");
        });

        Harness.Test("LaTeX sections, emphasis and equations convert", () =>
        {
            const string tex = """
                \documentclass{article}
                \begin{document}
                \section{Intro}
                Some \textbf{bold} and \emph{italic} text.
                \begin{equation}
                E = mc^2
                \end{equation}
                \end{document}
                """;
            string markdown = InputFormats.Convert(tex, "paper.tex");
            Harness.Contains(markdown, "## Intro", "section heading");
            Harness.Contains(markdown, "**bold**", "bold");
            Harness.Contains(markdown, "*italic*", "italic");
            Harness.Contains(markdown, "$$", "display math block");
            Harness.Contains(markdown, "E = mc^2", "equation body");
            Harness.NotContains(markdown, "documentclass", "preamble dropped");

            MarkdownDocument parsed = new MarkdownParser().Parse(markdown);
            Harness.True(parsed.Blocks.OfType<MathBlock>().Any(), "equation becomes a math block");
        });

        Harness.Test("R Markdown and Quarto chunk headers become fences", () =>
        {
            string markdown = InputFormats.Convert("```{r setup, include=FALSE}\nlibrary(x)\n```\n", "report.Rmd");
            Harness.Contains(markdown, "```r\n", "chunk label");
            Harness.NotContains(markdown, "{r", "options dropped");
        });

        Harness.Test("unknown and converted extensions are classified", () =>
        {
            Harness.True(InputFormats.IsConvertedFormat("a.csv"), "csv");
            Harness.True(InputFormats.IsConvertedFormat("a.IPYNB"), "case insensitive");
            Harness.False(InputFormats.IsConvertedFormat("a.md"), "markdown is native");
            Harness.Equal("same text", InputFormats.Convert("same text", "a.md"), "native text untouched");
            Harness.Equal("CSV", InputFormats.FormatName("a.csv"), "format name");
        });
    }
}
