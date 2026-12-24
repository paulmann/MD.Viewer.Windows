# Сборка

Ноль зависимостей: `dotnet list package` должен оставаться пустым; NuGet-пакеты и бинарные ассеты
не используются.

## Инструменты

* Windows 10/11 x64, **.NET 11 SDK**, зафиксированный в `global.json` (`rollForward: latestPatch`,
  `allowPrerelease: true`; `LangVersion=preview` — C# 15).
* PowerShell 7.
* `AllowUnsafeBlocks` удалён; P/Invoke объявлен через `DllImport` (генератор `LibraryImport`
  требует unsafe-код).

## Задачи

```powershell
pwsh -File build/build.ps1 -Task build      # компиляция
pwsh -File build/build.ps1 -Task test       # 581 проверок
pwsh -File build/build.ps1 -Task publish    # mdview.exe + artifacts/checksums.txt
pwsh -File build/build.ps1 -Task checksum   # SHA-256 артефактов
pwsh -File build/build.ps1 -Task installer  # Inno Setup + checksums
pwsh -File build/build.ps1 -Task shots      # UI smoke (нужен рабочий стол)
```

## Артефакты

| Задача | Путь | Нужен .NET |
| --- | --- | --- |
| `build` | `src/MdViewer.App/bin/Release/net11.0-windows/mdview.dll` | да (exe намеренно нет) |
| `publish` | `artifacts/publish/mdview.exe` (~50,2 МБ) | нет |
| `installer` | `artifacts/installer/MD.Viewer-x.y.z-setup.exe` | нет |
| `publish`/`checksum` | `artifacts/checksums.txt` — `<sha256>  <путь>` | — |

## Ловушки окружения

`dotnet` в PATH может быть runtime-only (скрипт сам находит SDK); без `APPDATA`/`LOCALAPPDATA`
падает NuGet; `DOTNET_ROOT` указывает на чужой рантайм; PowerShell не ждёт GUI-процессы
(`Start-Process -Wait`); `Control.DrawToBitmap` не рисует двойную буферизацию — используется
`PrintWindow` (`WindowCapture.Save`).

## Подпись (TODO)

Подпись в `build.ps1` не выполняется. При наличии `signtool.exe` и сертификата в окружении релиза
подпишите `mdview.exe` и инсталлятор через переменные окружения (секреты не коммитить) и перезапустите
`-Task checksum`. До этого `artifacts/checksums.txt` покрывает неподписанные файлы.
