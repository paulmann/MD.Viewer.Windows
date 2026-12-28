# MD Viewer для Windows

Нативный просмотрщик и редактор Markdown для Windows 10/11: собственный парсер CommonMark/GFM,
свой движок вёрстки и отрисовка GDI+. **Без браузерного движка, без установки .NET, без CDN и
телеметрии** — один самодостаточный `mdview.exe`.

📥 **[Скачать последнюю версию](https://github.com/paulmann/MD.Viewer.Windows/releases/latest)** —
установщик 35,5 МБ · портативный exe 50,4 МБ

| | |
| --- | --- |
| **Режимы** | Просмотр · Исходник (подсветка, только чтение) · Редактор (`Ctrl+E`; `Ctrl+Shift+P` — живой предпросмотр) |
| **Копирование** | Markdown (`Ctrl+Shift+C`), HTML/CF_HTML (`Ctrl+Shift+H`), HTML-фрагмент (только body); экспорт HTML, текста, PNG, прямого PDF; печать (`Ctrl+P` с предпросмотром и настройками); палитра команд (`Ctrl+K`) |
| **Кодировки** | BOM (UTF-8/UTF-16LE/BE), строгий UTF-8, Windows-1251; «Файл → Кодировка»; сохранение с исходным BOM |
| **Навигация** | Недавние (10), история `Alt+←/→`, перечитать все вкладки (`Shift+F5`), оглавление, поиск, якоря |
| **Инструменты** | Статистика документа, внешний редактор, копирование пути/имени, портативный режим (`--portable` / `mdview.portable`) |
| **Языки** | Английский, русский, немецкий, испанский, китайский, хинди (Настройки → Язык, `--lang`) |
| **Формулы/схемы** | KaTeX/MathJax (~210 символов), Mermaid: flowchart, sequence, pie, class, state, gantt, journey |
| **Безопасность** | Политика ссылок с подтверждением, запрет запуска исполняемых, запрет путей устройств, SMB/UNC и http/https источники по запросу, санитайзер URL, лимиты парсера/изображений/файлов, атомарные сохранения, `--force` |
| **Сеть** | Только по запросу: http/https URL (`Ctrl+L`, CLI, перетаскивание) и SMB-пути открываются со своими относительными картинками/ссылками; локальный документ не инициирует SMB; телеметрии и проверок обновлений нет |

## Разделы wiki

* [Начало работы](Getting-Started-ru) · [Вкладки и экраны](Tabs-and-Screens-ru) ·
  [Формулы](Formulas-ru) · [Поддержка Markdown](Markdown-Support-ru) ·
  [Командная строка](Command-Line-ru) · [Сборка](Building-ru) ·
  [Решение проблем](Troubleshooting-ru) · [История изменений](Changelog-ru).

## Другие языки

English (Home) · Русский · [Deutsch](Home-de) · [Español](Home-es) · [中文](Home-zh) ·
[हिन्दी](Home-hi). README: [English](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.md),
[Русский](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.ru.md),
[Deutsch](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.de.md),
[Español](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.es.md),
[中文](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.zh.md),
[हिन्दी](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.hi.md).

Подробная документация: [`docs/`](https://github.com/paulmann/MD.Viewer.Windows/tree/main/docs).

## Лицензия

PolyForm Noncommercial 1.0.0 — см. [LICENSE](https://github.com/paulmann/MD.Viewer.Windows/blob/main/LICENSE).

## Новое в 1.10.1

* **csharp-code-review** — прогнан полный конвейер ревью (StyleCop/Roslynator/SonarAnalyzer и `dotnet format`); автофиксы и ручные правки устранили production-находки Bug/Vulnerability/Critical/Blocker, третий контрольный прогон их не находит.
* **Надёжность** — явные таймауты у всех `Regex` в парсерах диаграмм/LaTeX, `InlineParser`, `FindInFiles` и `EpubExporter`; исправлены дублирующая запись в таблице отрицаний MathParser, одинаковые ветви условий, точное сравнение float-сентинелов и лишний `continue`; `CancellationToken` передаётся в `Task.Run`, `ContinueWith`, `WriteAsync` и `FlushAsync`, асинхронная запись в `WebFetch` и тестовом сервере.
* **Безопасность и чистка** — `RevealInExplorer` и параметры печати используют абсолютный путь к `explorer.exe`; из подсказок De/Hi убран буквальный `http://`; удалены мёртвые поля/переменные и лишние null-forgiving; улучшены `DefinitionItem`, `CommandNames`, `PaperSizeNames`, потокобезопасные блокировки, локализация и форматирование.
* 602 проверки, 0 предупреждений компилятора.
