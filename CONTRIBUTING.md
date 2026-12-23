# Contributing

## Before you start

- Read the [README](README.md) and the relevant [wiki](https://github.com/paulmann/MD.Viewer.Windows/wiki) pages.
- For a non-trivial change, open an issue first.
- Security issues are reported privately per [SECURITY.md](SECURITY.md).

## Development

1. Fork the repository and create a feature branch from `main`.
2. Make one logical change per commit; keep the tree buildable.
3. Add or update tests for behaviour changes (`src/MdViewer.Tests`).
4. Run the checks locally (see below).
5. Update documentation, README and wiki when behaviour or configuration changes.
6. Open a pull request describing the change and its verification.

## Checks

Requires the .NET 11 SDK (C# 15); see [docs/BUILD.md](docs/BUILD.md) for the exact version.

```powershell
pwsh -File build/build.ps1 -Task test      # build + 322 checks
pwsh -File build/build.ps1 -Task publish   # self-contained single-file mdview.exe
```

## Rules of the codebase

- Zero dependencies: no NuGet packages, no WebView2, no bundled fonts or images (see [AGENTS.md](AGENTS.md)).
- The renderer is the product: parser -> AST -> layout -> paint is the only path.
- Raw HTML is displayed as source, never executed.
- UI strings live in `Localization.cs` and are translated for all six languages.
- UTF-8 without BOM, LF line endings.

## Commit messages

Imperative subject, one logical change, body explains *why* when it is not obvious. Include the issue reference when one exists.

## Pull requests

A useful PR contains: what changed, why, how it was verified, and the rollback/impact. Large formatting-only diffs are discouraged because they hide the real change.
