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

## Новое в 1.11.0

* **Выпадающие списки в настройках** — «Совместимость Markdown» теперь настоящее выпадающее меню (4 профиля, наведение, клик, клавиатура, закрытие вне списка, одновременно открыт один список, исправлена подсветка активного); новое меню **«Тема»** (**Следовать за Windows / Светлая / Тёмная**) работает так же и применяется после ОК.
* **Переназначаемые горячие клавиши** — список действий расширен с 8 до 31; пользовательские сочетания заменяют стандартные, дублирующие жёстко заданные обработчики `ProcessCmdKey` удалены, пункты меню показывают актуальные сочетания.
* **Редактор горячих клавиш** — `KeyBindingsDialog` показывает таблицу «Действие / Назначено / По умолчанию», захват по кнопке **«Назначить…»**, двойному клику, Enter или F2, отмена по Esc, конфликт называет действие-владельца, есть сброс выбранного действия и всех, изменённые сочетания подсвечиваются; в настройках есть кнопка **«Горячие клавиши…»**.
* **Локализация** — новые строки переведены на все 6 языков интерфейса (en/ru/de/es/zh/hi).
* 608 проверок, 0 предупреждений компилятора.
