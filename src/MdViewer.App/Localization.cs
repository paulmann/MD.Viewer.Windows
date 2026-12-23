using System.Globalization;

namespace MdViewer.App;

/// <summary>
/// Interface strings for English, Russian, German, Spanish, Chinese and Hindi.
/// <c>Use</c> accepts <c>auto</c> (follow Windows), a language code or a culture tag;
/// unknown values fall back to English. Settings persist <c>auto</c> or a code.
/// </summary>
public static partial class L
{
    public static readonly string[] SupportedLanguages = ["en", "ru", "de", "es", "zh", "hi"];

    public static readonly string[] LanguageCodes = ["auto", .. SupportedLanguages];

    private static string _language = "en";

    public static string Current => _language;

    public static string CurrentLanguage => _language;

    public static bool Russian => _language == "ru";

    public static void Use(string? language)
    {
        string tag = string.IsNullOrWhiteSpace(language) || language.Equals("auto", StringComparison.OrdinalIgnoreCase)
            ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
            : language.Trim();
        tag = tag.ToLowerInvariant();
        _language = tag switch
        {
            _ when tag.StartsWith("ru", StringComparison.Ordinal) => "ru",
            _ when tag.StartsWith("de", StringComparison.Ordinal) => "de",
            _ when tag.StartsWith("es", StringComparison.Ordinal) => "es",
            _ when tag.StartsWith("zh", StringComparison.Ordinal) => "zh",
            _ when tag.StartsWith("hi", StringComparison.Ordinal) => "hi",
            _ when tag.StartsWith("en", StringComparison.Ordinal) => "en",
            _ => "en",
        };
    }

    public static string NormalizeLanguage(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return "auto";
        }

        string value = language.Trim().ToLowerInvariant();
        if (value == "auto")
        {
            return "auto";
        }

        if (value.StartsWith("ru", StringComparison.Ordinal)) return "ru";
        if (value.StartsWith("de", StringComparison.Ordinal)) return "de";
        if (value.StartsWith("es", StringComparison.Ordinal)) return "es";
        if (value.StartsWith("zh", StringComparison.Ordinal)) return "zh";
        if (value.StartsWith("hi", StringComparison.Ordinal)) return "hi";
        if (value.StartsWith("en", StringComparison.Ordinal)) return "en";
        return "auto";
    }

    public static bool IsSupportedLanguage(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return false;
        }

        string value = language.Trim().ToLowerInvariant();
        return value is "auto" or "en" or "ru" or "de" or "es" or "zh" or "hi";
    }

    public static string LanguageName(string? code) => NormalizeLanguage(code) switch
    {
        "en" => "English",
        "ru" => "Русский",
        "de" => "Deutsch",
        "es" => "Español",
        "zh" => "中文",
        "hi" => "हिन्दी",
        _ => T("prefs.language.auto"),
    };

    public static string StepLanguage(string? current, int delta)
    {
        string code = NormalizeLanguage(current);
        int index = Array.IndexOf(LanguageCodes, code);
        int step = ((index + delta) % LanguageCodes.Length + LanguageCodes.Length) % LanguageCodes.Length;
        return LanguageCodes[step];
    }

    public static string NextLanguage(string? current) => StepLanguage(current, 1);

    public static string T(string key) => _language switch
    {
        "ru" => Ru(key),
        "de" => De(key),
        "es" => Es(key),
        "zh" => Zh(key),
        "hi" => Hi(key),
        _ => En(key),
    };

    private static string En(string key) => key switch
    {
        "app.title" => "MD Viewer",
        "mode.render" => "Rendered",
        "mode.source" => "Source",
        "mode.editor" => "Editor",
        "mode.render.tip" => "Rendered view (Ctrl+R)",
        "mode.source.tip" => "Markdown source (Ctrl+U)",
        "mode.editor.tip" => "Editor (Ctrl+E)",
        "menu.file" => "File",
        "menu.open" => "Open…",
        "menu.openUrl" => "Open URL…",
        "externalImages.blocked" => "External images are blocked in this document",
        "externalImages.allow" => "Allow external images",
        "menu.reload" => "Reload",
        "menu.save" => "Save",
        "menu.saveAs" => "Save as…",
        "menu.export" => "Export",
        "menu.exportHtml" => "Standalone HTML…",
        "menu.exportText" => "Plain text…",
        "menu.exportPng" => "Image (PNG)…",
        "menu.exportPdf" => "PDF…",
        "menu.copyAll" => "Copy all text",
        "menu.copyHtml" => "Copy as HTML",
        "menu.print" => "Print…",
        "menu.close" => "Close",
        "menu.exit" => "Exit",
        "menu.view" => "View",
        "menu.outline" => "Outline sidebar",
        "menu.lineNumbers" => "Line numbers",
        "menu.wrapCode" => "Wrap code",
        "menu.numbering" => "Number headings",
        "menu.serif" => "Serif reading font",
        "menu.lineBreaks" => "Single Enter breaks the line",
        "menu.smartPunctuation" => "Typographic replacements",
        "menu.preview" => "Live preview (editor)",
        "menu.rememberMode" => "Remember the last view mode",
        "menu.theme.tip" => "Light / dark theme (Ctrl+Shift+L) — “Follow Windows” is in the menu",
        "menu.theme" => "Theme",
        "menu.theme.auto" => "Follow Windows",
        "menu.theme.light" => "Light",
        "menu.theme.dark" => "Dark",
        "menu.zoomIn" => "Zoom in",
        "menu.zoomOut" => "Zoom out",
        "menu.zoomReset" => "Actual size",
        "menu.width" => "View width",
        "menu.width.tip" => "View width: 100 % / 75 % / 50 % of the pane",
        "width.full" => "100 % of the pane (fills a wide screen)",
        "width.75" => "75 % of the pane",
        "width.50" => "50 % of the pane",
        "menu.newWindow" => "Open new files in a new window",
        "menu.preferences" => "Settings…",
        "prefs.title" => "Settings",
        "prefs.files" => "New files",
        "prefs.tabs" => "Open in tabs (one window)",
        "prefs.newWindow" => "Open in a new window",
        "prefs.filesHint" => "Tabs keep every document one click away; separate windows are handy on two screens.",
        "prefs.view" => "View",
        "prefs.width" => "Width",
        "prefs.rememberMode" => "Remember the last view mode",
        "prefs.outline" => "Show the outline sidebar",
        "prefs.language" => "Language",
        "prefs.language.auto" => "System language",
        "prefs.ok" => "OK",
        "prefs.cancel" => "Cancel",
        "menu.help" => "Help",
        "menu.shortcuts" => "Keyboard shortcuts",
        "menu.about" => "About",
        "menu.settings" => "Settings folder",
        "find.placeholder" => "Find in document",
        "find.none" => "no matches",
        "find.count" => "{0} of {1}",
        "status.words" => "{0} words",
        "status.reading" => "{0} min read",
        "status.line" => "Ln {0}, Col {1}",
        "status.modified" => "Modified",
        "status.saved" => "Saved",
        "status.utf8" => "UTF-8",
        "status.zoom" => "{0}%",
        "empty.title" => "Nothing open",
        "empty.hint" => "Drop a Markdown file here, or press Ctrl+O",
        "tab.close" => "Close",
        "tabs.new" => "New",
        "tabdrag.untitled" => "An unsaved document stays in this window",
        "tabdrag.failed" => "Cannot move {0}: save it first",
        "dialog.open" => "Open Markdown file",
        "dialog.openUrl" => "Open Markdown from URL",
        "dialog.openUrl.hint" => "Enter an http:// or https:// address",
        "dialog.openUrl.invalid" => "Enter a valid http:// or https:// address.",
        "dialog.saveAs" => "Save as",
        "dialog.exportHtml" => "Export HTML",
        "dialog.exportText" => "Export text",
        "dialog.exportPng" => "Export PNG",
        "dialog.exportPdf" => "Export PDF",
        "palette.title" => "Command palette",
        "palette.placeholder" => "Type a command, file or heading",
        "palette.empty" => "Nothing found",
        "dialog.markdown" => "Markdown",
        "dialog.allFiles" => "All files",
        "dialog.unsaved" => "Save changes to {0}?",
        "dialog.reload" => "The file changed on disk. Reload it?",
        "export.done" => "Exported to {0}",
        "export.failed" => "Export failed: {0}",
        "error.open" => "Cannot open {0}: {1}",
        "error.badSource" => "unsupported address",
        "error.save" => "Cannot save {0}: {1}",
        "about.title" => "About MD Viewer",
        "about.subtitle" => "Native Markdown viewer and editor for Windows",
        "about.version" => "Version",
        "about.license" => "License",
        "about.author" => "Author",
        "about.runtime" => "Runtime",
        "about.embedded" => "embedded in the exe, nothing to install",
        "about.build" => "Build",
        "about.buildValue" => "Native x64 build; the runtime is inside the file",
        "about.links" => "LINKS",
        "about.repo" => "GitHub repository",
        "about.licenseButton" => "License",
        "about.docs" => "Documentation",
        "about.copyDiag" => "Copy diagnostics",
        "about.credits" => "Feature set researched in paulmann/MD.Scribe (v3.2.3). MD Viewer is an independent native implementation in C# 15 / .NET 11: its own parser, its own layout engine, its own painter.",
        "about.privacy" => "No telemetry. Network requests happen only for URLs or SMB paths you open and the images they reference.",
        "about.ok" => "OK",
        "toast.copied" => "Copied",
        "toast.copiedCode" => "Code copied",
        "toast.copiedAnchor" => "Link to section copied",
        "toast.missing" => "File not found: {0}",
        "shortcuts.title" => "Keyboard shortcuts",
        "shortcuts.text" => "Ctrl+O open · Ctrl+S save · Ctrl+F find · F5 reload\nCtrl+R rendered · Ctrl+U source · Ctrl+E editor\nCtrl+W close tab · Ctrl+T new tab · Ctrl+Tab next tab\nCtrl+plus / Ctrl+minus / Ctrl+0 zoom\nCtrl+Shift+M switch mode · Ctrl+Shift+L switch theme\nCtrl+Shift+C copy MD · Ctrl+Shift+H copy HTML\nCtrl+K command palette · Alt+Left / Alt+Right back / forward\nShift+F5 reload all · Ctrl+\\ outline · F1 this list · Esc close",
        "menu.edit" => "Edit",
        "menu.copyMarkdown" => "Copy as Markdown",
        "menu.copyMarkdown.tip" => "Copy as Markdown (Ctrl+Shift+C)",
        "menu.copyHtml.tip" => "Copy as HTML (Ctrl+Shift+H)",
        "menu.copyHtmlFragment" => "Copy as HTML fragment",
        "menu.recent" => "Recent",
        "menu.recent.empty" => "No recent files",
        "menu.recent.clear" => "Clear list",
        "menu.back" => "Back",
        "menu.forward" => "Forward",
        "menu.encoding" => "Encoding",
        "menu.encoding.utf8" => "Reload as UTF-8",
        "menu.encoding.utf16" => "Reload as UTF-16",
        "menu.encoding.cp1251" => "Reload as Windows-1251",
        "menu.reloadAll" => "Reload all tabs",
        "menu.stats" => "Statistics…",
        "menu.copyPath" => "Copy file path",
        "menu.copyName" => "Copy file name",
        "menu.openExternal" => "Open in external editor",
        "menu.chooseExternal" => "Choose external editor…",
        "stats.title" => "Document statistics",
        "stats.words" => "Words: {0}",
        "stats.chars" => "Characters (with spaces): {0}",
        "stats.charsNoSpaces" => "Characters (no spaces): {0}",
        "stats.lines" => "Lines: {0}",
        "stats.headings" => "Headings: {0}",
        "stats.code" => "Code blocks: {0}",
        "stats.images" => "Images: {0}",
        "stats.reading" => "Reading time: {0} min (200 words/min)",
        "toast.noDocument" => "No document open",
        "toast.copiedMarkdown" => "Markdown copied",
        "toast.copiedHtml" => "HTML copied",
        "toast.copiedPath" => "File path copied",
        "toast.copiedName" => "File name copied",
        "toast.noFile" => "The document has no file path",
        "toast.reloadedAll" => "Reloaded {0} tabs",
        "toast.reloadedEncoding" => "Reloaded as {0}",
        "toast.blockedLink" => "Blocked: {0}",
        "toast.externalEditor" => "External editor: {0}",
        "status.chars" => "{0} chars",
        "dialog.openLocal" => "Open {0} with the system default application?",
        "dialog.openNetwork" => "Open the network location {0}? This may contact a remote server.",
        "dialog.openUnsupported" => "The file {0} is not a supported document, image or PDF and will not be opened. Show it in Explorer?",
        "dialog.openExecutable" => "The file {0} is executable and will not be launched. Show it in Explorer?",
        "error.tooLarge" => "The file is too large to open (limit 64 MB).",
        "dialog.binary" => "This file looks like binary data. Open it anyway?",
        _ => key,
    };

    private static string Ru(string key) => key switch
    {
        "app.title" => "MD Viewer",
        "mode.render" => "Просмотр",
        "mode.source" => "Исходник",
        "mode.editor" => "Редактор",
        "mode.render.tip" => "Просмотр (Ctrl+R)",
        "mode.source.tip" => "Исходный MD (Ctrl+U)",
        "mode.editor.tip" => "Редактор (Ctrl+E)",
        "menu.file" => "Файл",
        "menu.open" => "Открыть…",
        "menu.openUrl" => "Открыть URL…",
        "externalImages.blocked" => "Внешние картинки в этом документе заблокированы",
        "externalImages.allow" => "Разрешить внешние картинки",
        "menu.reload" => "Перечитать",
        "menu.save" => "Сохранить",
        "menu.saveAs" => "Сохранить как…",
        "menu.export" => "Экспорт",
        "menu.exportHtml" => "Автономный HTML…",
        "menu.exportText" => "Обычный текст…",
        "menu.exportPng" => "Изображение (PNG)…",
        "menu.exportPdf" => "PDF…",
        "menu.copyAll" => "Скопировать весь текст",
        "menu.copyHtml" => "Скопировать как HTML",
        "menu.print" => "Печать…",
        "menu.close" => "Закрыть",
        "menu.exit" => "Выход",
        "menu.view" => "Вид",
        "menu.outline" => "Панель оглавления",
        "menu.lineNumbers" => "Номера строк",
        "menu.wrapCode" => "Переносить код",
        "menu.numbering" => "Нумеровать заголовки",
        "menu.serif" => "Шрифт с засечками",
        "menu.lineBreaks" => "Одиночный Enter переносит строку",
        "menu.smartPunctuation" => "Типографские замены",
        "menu.preview" => "Живой просмотр (редактор)",
        "menu.rememberMode" => "Запоминать режим просмотра",
        "menu.theme.tip" => "Светлая / тёмная тема (Ctrl+Shift+L) — «как в Windows» в меню",
        "menu.theme" => "Тема",
        "menu.theme.auto" => "Как в Windows",
        "menu.theme.light" => "Светлая",
        "menu.theme.dark" => "Тёмная",
        "menu.zoomIn" => "Увеличить",
        "menu.zoomOut" => "Уменьшить",
        "menu.zoomReset" => "Обычный масштаб",
        "menu.width" => "Ширина просмотра",
        "menu.width.tip" => "Ширина просмотра: 100 % / 75 % / 50 % окна",
        "width.full" => "100 % окна (широкий экран используется целиком)",
        "width.75" => "75 % окна",
        "width.50" => "50 % окна",
        "menu.newWindow" => "Открывать новые файлы в новом окне",
        "menu.preferences" => "Настройки…",
        "prefs.title" => "Настройки",
        "prefs.files" => "Новые файлы",
        "prefs.tabs" => "Открывать во вкладках (одно окно)",
        "prefs.newWindow" => "Открывать в новом окне",
        "prefs.filesHint" => "Вкладки держат все документы под рукой; отдельные окна удобны на двух мониторах.",
        "prefs.view" => "Просмотр",
        "prefs.width" => "Ширина",
        "prefs.rememberMode" => "Запоминать режим просмотра",
        "prefs.outline" => "Показывать панель оглавления",
        "prefs.language" => "Язык",
        "prefs.language.auto" => "Системный язык",
        "prefs.ok" => "ОК",
        "prefs.cancel" => "Отмена",
        "menu.help" => "Справка",
        "menu.shortcuts" => "Горячие клавиши",
        "menu.about" => "О программе",
        "menu.settings" => "Папка настроек",
        "find.placeholder" => "Искать в документе",
        "find.none" => "нет совпадений",
        "find.count" => "{0} из {1}",
        "status.words" => "{0} слов",
        "status.reading" => "{0} мин чтения",
        "status.line" => "Стр {0}, кол {1}",
        "status.modified" => "Изменён",
        "status.saved" => "Сохранён",
        "status.utf8" => "UTF-8",
        "status.zoom" => "{0}%",
        "empty.title" => "Файл не открыт",
        "empty.hint" => "Перетащите сюда .md-файл или нажмите Ctrl+O",
        "tab.close" => "Закрыть",
        "tabs.new" => "Новый",
        "tabdrag.untitled" => "Несохранённый документ остаётся в этом окне",
        "tabdrag.failed" => "Не удалось перенести {0}: сначала сохраните файл",
        "dialog.open" => "Открыть файл Markdown",
        "dialog.openUrl" => "Открыть Markdown по URL",
        "dialog.openUrl.hint" => "Введите адрес http:// или https://",
        "dialog.openUrl.invalid" => "Введите корректный адрес http:// или https://.",
        "dialog.saveAs" => "Сохранить как",
        "dialog.exportHtml" => "Экспорт в HTML",
        "dialog.exportText" => "Экспорт в текст",
        "dialog.exportPng" => "Экспорт в PNG",
        "dialog.exportPdf" => "Экспорт в PDF",
        "palette.title" => "Командная палитра",
        "palette.placeholder" => "Команда, файл или заголовок",
        "palette.empty" => "Ничего не найдено",
        "dialog.markdown" => "Markdown",
        "dialog.allFiles" => "Все файлы",
        "dialog.unsaved" => "Сохранить изменения в {0}?",
        "dialog.reload" => "Файл изменён на диске. Перечитать?",
        "export.done" => "Сохранено в {0}",
        "export.failed" => "Не удалось сохранить: {0}",
        "error.open" => "Не удаётся открыть {0}: {1}",
        "error.badSource" => "неподдерживаемый адрес",
        "error.save" => "Не удаётся сохранить {0}: {1}",
        "about.title" => "О программе MD Viewer",
        "about.subtitle" => "Нативный просмотрщик и редактор Markdown для Windows",
        "about.version" => "Версия",
        "about.license" => "Лицензия",
        "about.author" => "Автор",
        "about.runtime" => "Рантайм",
        "about.embedded" => "встроен в exe, устанавливать не нужно",
        "about.build" => "Сборка",
        "about.buildValue" => "Нативная x64-сборка; рантайм внутри файла",
        "about.links" => "ССЫЛКИ",
        "about.repo" => "Репозиторий на GitHub",
        "about.licenseButton" => "Лицензия",
        "about.docs" => "Документация",
        "about.copyDiag" => "Копировать диагностику",
        "about.credits" => "Набор возможностей исследован в paulmann/MD.Scribe (v3.2.3). MD Viewer — независимая нативная реализация на C# 15 / .NET 11: свой парсер, своя вёрстка, своя отрисовка.",
        "about.privacy" => "Без телеметрии. Сеть используется только для открытых вами URL или SMB-путей и картинок из этих документов.",
        "about.ok" => "ОК",
        "toast.copied" => "Скопировано",
        "toast.copiedCode" => "Код скопирован",
        "toast.copiedAnchor" => "Ссылка на раздел скопирована",
        "toast.missing" => "Файл не найден: {0}",
        "shortcuts.title" => "Горячие клавиши",
        "shortcuts.text" => "Ctrl+O открыть · Ctrl+S сохранить · Ctrl+F поиск · F5 перечитать\nCtrl+R просмотр · Ctrl+U исходник · Ctrl+E редактор\nCtrl+W закрыть вкладку · Ctrl+T новая вкладка · Ctrl+Tab следующая\nCtrl+плюс / Ctrl+минус / Ctrl+0 масштаб\nCtrl+Shift+M сменить режим · Ctrl+Shift+L сменить тему\nCtrl+Shift+C копировать MD · Ctrl+Shift+H копировать HTML\nCtrl+K командная палитра · Alt+Left / Alt+Right назад / вперёд\nShift+F5 перечитать все · Ctrl+\\ оглавление · F1 эта справка · Esc закрыть",
        "menu.edit" => "Правка",
        "menu.copyMarkdown" => "Скопировать как Markdown",
        "menu.copyMarkdown.tip" => "Скопировать как Markdown (Ctrl+Shift+C)",
        "menu.copyHtml.tip" => "Скопировать как HTML (Ctrl+Shift+H)",
        "menu.copyHtmlFragment" => "Скопировать HTML-фрагмент",
        "menu.recent" => "Недавние",
        "menu.recent.empty" => "Нет недавних файлов",
        "menu.recent.clear" => "Очистить список",
        "menu.back" => "Назад",
        "menu.forward" => "Вперёд",
        "menu.encoding" => "Кодировка",
        "menu.encoding.utf8" => "Перечитать как UTF-8",
        "menu.encoding.utf16" => "Перечитать как UTF-16",
        "menu.encoding.cp1251" => "Перечитать как Windows-1251",
        "menu.reloadAll" => "Перечитать все вкладки",
        "menu.stats" => "Статистика…",
        "menu.copyPath" => "Скопировать путь файла",
        "menu.copyName" => "Скопировать имя файла",
        "menu.openExternal" => "Открыть во внешнем редакторе",
        "menu.chooseExternal" => "Выбрать внешний редактор…",
        "stats.title" => "Статистика документа",
        "stats.words" => "Слов: {0}",
        "stats.chars" => "Символов (с пробелами): {0}",
        "stats.charsNoSpaces" => "Символов (без пробелов): {0}",
        "stats.lines" => "Строк: {0}",
        "stats.headings" => "Заголовков: {0}",
        "stats.code" => "Блоков кода: {0}",
        "stats.images" => "Изображений: {0}",
        "stats.reading" => "Время чтения: {0} мин (200 слов/мин)",
        "toast.noDocument" => "Документ не открыт",
        "toast.copiedMarkdown" => "Markdown скопирован",
        "toast.copiedHtml" => "HTML скопирован",
        "toast.copiedPath" => "Путь файла скопирован",
        "toast.copiedName" => "Имя файла скопировано",
        "toast.noFile" => "У документа нет пути к файлу",
        "toast.reloadedAll" => "Перечитано вкладок: {0}",
        "toast.reloadedEncoding" => "Перечитано как {0}",
        "toast.blockedLink" => "Заблокировано: {0}",
        "toast.externalEditor" => "Внешний редактор: {0}",
        "status.chars" => "{0} симв.",
        "dialog.openLocal" => "Открыть {0} приложением по умолчанию?",
        "dialog.openNetwork" => "Открыть сетевой ресурс {0}? Это может установить соединение с удалённым сервером.",
        "dialog.openUnsupported" => "Файл {0} не является поддерживаемым документом, изображением или PDF и не будет открыт. Показать его в Проводнике?",
        "dialog.openExecutable" => "Файл {0} исполняемый и не будет запущен. Показать его в Проводнике?",
        "error.tooLarge" => "Файл слишком большой для просмотра (предел 64 МБ).",
        "dialog.binary" => "Файл похож на двоичные данные. Всё равно открыть?",
        _ => En(key),
    };
}


