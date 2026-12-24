# कमांड लाइन

```text
mdview [file.md | http(s)://… | \\server\share\file.md] [more…] [options]
```

कई स्रोत (स्थानीय फ़ाइलें, SMB/UNC पथ, http/https URL) टैब के रूप में खुलते हैं; `Ctrl+L` विंडो में URL
खोलता है। एग्ज़िट कोड: `0` सफल, `2` गलत तर्क/इनपुट नहीं/लक्ष्य स्रोत के समान, `3` बिना `--force` लक्ष्य मौजूद।

## रूप और नेविगेशन

| स्विच | अर्थ |
| --- | --- |
| `--mode <render\|source\|editor>` | शुरुआती मोड (`raw`, `text`, `preview` स्वीकार्य) |
| `--theme <light\|dark\|auto>` | थीम |
| `--zoom <1.25\|125%\|+10%>` | ज़ूम; अपरिमित मान अस्वीकृत |
| `--width <px>` | पठन चौड़ाई 380…2400 |
| `--serif` / `--sans`, `--numbering` / `--no-numbering` | फ़ॉन्ट / शीर्षक नंबरिंग |
| `--toc` / `--no-toc`, `--line-numbers`, `--wrap` | आउटलाइन, पंक्ति संख्या, कोड रैप |
| `--maximized`, `--fullscreen`, `--position <x,y>` | विंडो |
| `--line <n>`, `--anchor <id>` | पंक्ति/एंकर पर जाएँ |

## आउटपुट

| स्विच | अर्थ |
| --- | --- |
| `--export <html\|text\|png\|pdf\|md>` | विंडो के बिना निर्यात (`pdf` लेआउट इंजन से PDF 1.4 लिखता है) |
| `--out <file>` | लक्ष्य पथ |
| `--force` | मौजूदा लक्ष्य बदलें (निर्यात, स्क्रीनशॉट, आइकन/डायलॉग कैप्चर) |
| `--print` | प्रिंट पूर्वावलोकन |

`--export` में `out == source` कोड 2 और मौजूदा लक्ष्य बिना `--force` कोड 3 देता है। एन्कोडिंग: BOM
(UTF-8/UTF-16), सख्त UTF-8, फिर Windows-1251। वही पार्सर/एक्सपोर्टर, URL सैनिटाइज़र और raw HTML नहीं चलता।

## अन्य

| स्विच | अर्थ |
| --- | --- |
| `--watch` / `--no-watch` | फ़ाइल बदलने पर रीलोड |
| `--lang <auto\|en\|ru\|de\|es\|zh\|hi>` | इंटरफ़ेस भाषा (`auto` = Windows के अनुसार; सेटिंग्स → भाषा में भी) |
| `--no-session`, `--reset-settings` | सत्र अनदेखा / डिफ़ॉल्ट |
| `--portable` | `settings.json` exe के पास (`mdview.portable` स्वतः सक्रिय) |
| `--diagnostics` | संस्करण, रनटाइम, फ़ॉन्ट, DPI, थीम, सेटिंग्स फ़ोल्डर और स्रोत (`roaming`/`portable`/`override`) |
| `--version`, `--help` | संस्करण / सहायता |

उपनाम: `-m/--view`, `-l`, `-a`, `--outline`/`--sidebar`, `--max`, `-v`, `-h/-?`।

डेवलपमेंट: `--screenshot <file>` / `--screenshot-delay <ms>`, `--ui-dump`, `--menu-dump`,
`--theme-clicks <n>`, `--width-clicks <n>` (≤1000), `--scroll <px>`, `--prefs-shot <file>`,
`--about-shot <file>`, `--print-preview-shot <file>`, `--save-icon <file>`; मौजूदा फ़ाइल के लिए `--force` आवश्यक।

## 1.8.0 में नए स्विच

| स्विच | अर्थ |
| --- | --- |
| `--profile <full\|commonmark\|github\|obsidian>` | Markdown संगतता प्रोफ़ाइल (उपनाम `gfm`, `common-mark`, `cm`, `strict` स्वीकार्य) |
| `--check-links` | स्थानीय Markdown फ़ाइल की ऑफ़लाइन लिंक रिपोर्ट; कोड `0` ठीक, `1` टूटे लिंक, `2` तर्क/पठन त्रुटि |
| `--export docx` | न्यूनतम OOXML DOCX निर्यात |

## 1.9.0 में नए स्विच

| स्विच | अर्थ |
| --- | --- |
| `--print` | अंतर्निहित प्रिंट पूर्वावलोकन खोलें |
| `--print-preview-shot <file>` | विकास: प्रिंट पूर्वावलोकन विंडो कैप्चर करें और बाहर निकलें |
