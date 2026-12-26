# MD Viewer for Windows (हिन्दी)

Windows 10/11 के लिए नेटिव Markdown रीडर और एडिटर: अपना CommonMark/GFM पार्सर, लेआउट इंजन और GDI+
पेंटिंग। **कोई ब्राउज़र इंजन नहीं, .NET इंस्टॉलेशन नहीं, CDN नहीं, टेलीमेट्री नहीं** — एक
सेल्फ-कंटेन्ड `mdview.exe`।

📥 **[नवीनतम रिलीज़ डाउनलोड करें](https://github.com/paulmann/MD.Viewer.Windows/releases/latest)** —
इंस्टॉलर 35.5 MB · पोर्टेबल exe 50.4 MB

| | |
| --- | --- |
| **मोड** | रेंडर्ड (`Ctrl+R`) · सोर्स (`Ctrl+U`) · एडिटर (`Ctrl+E`; `Ctrl+Shift+P` लाइव प्रीव्यू) |
| **कॉपी** | Markdown (`Ctrl+Shift+C`), HTML/`CF_HTML` (`Ctrl+Shift+H`), HTML फ़्रैगमेंट (केवल body); HTML, टेक्स्ट, PNG, सीधा PDF निर्यात; कमांड पैलेट (`Ctrl+K`) |
| **एनकोडिंग** | BOM (UTF-8/UTF-16LE/BE), सख्त UTF-8, Windows-1251; File → Encoding; सेव में BOM सुरक्षित |
| **नेविगेशन** | हाल की फ़ाइलें (10), इतिहास `Alt+←/→`, सभी टैब रीलोड (`Shift+F5`), आउटलाइन, खोज |
| **टूल्स** | दस्तावेज़ आँकड़े, बाहरी एडिटर, पथ/नाम कॉपी, पोर्टेबल मोड (`--portable` / `mdview.portable`) |
| **भाषाएँ** | अंग्रेज़ी, रूसी, जर्मन, स्पेनिश, चीनी, हिंदी (सेटिंग्स → भाषा, `--lang`) |
| **फ़ॉर्मूले/डायग्राम** | KaTeX/MathJax (~210 प्रतीक), Mermaid: flowchart, sequence, pie, class, state, gantt, journey |
| **सुरक्षा** | लिंक पुष्टि नीति, निष्पादन योग्य फ़ाइल नहीं चलती, डिवाइस पथ वर्जित, माँग पर SMB/URL स्रोत, URL सैनिटाइज़र, पार्सर/चित्र/फ़ाइल सीमाएँ, परमाणु सेव, `--force` |
| **नेटवर्क** | केवल माँग पर: http/https URL (`Ctrl+L`, CLI, ड्रॉप) और SMB पथ उनके सापेक्ष चित्र/लिंक सहित; स्थानीय दस्तावेज़ SMB नहीं छूता |

## विकी पृष्ठ

* [शुरुआत करें](Getting-Started-hi) · [टैब और स्क्रीन](Tabs-and-Screens-hi) · [फ़ॉर्मूले](Formulas-hi) ·
  [Markdown समर्थन](Markdown-Support-hi) · [कमांड लाइन](Command-Line-hi) · [बिल्ड](Building-hi) ·
  [समस्या निवारण](Troubleshooting-hi) · [चेंजलॉग](Changelog-hi)।

## अन्य भाषाएँ

[English](Home) · [Русский](Home-ru) · [Deutsch](Home-de) · [Español](Home-es) · [中文](Home-zh) · हिन्दी।
README: [English](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.md),
[Русский](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.ru.md),
[Deutsch](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.de.md),
[Español](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.es.md),
[中文](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.zh.md),
[हिन्दी](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.hi.md).

## लाइसेंस

PolyForm Noncommercial 1.0.0 — [LICENSE](https://github.com/paulmann/MD.Viewer.Windows/blob/main/LICENSE) देखें।

## 1.10.0 में नया

* **Markdown ऑब्जेक्ट एडिटर** — एडिटर या सोर्स में किसी लिंक, छवि या नेस्टेड बैज पर डबल-क्लिक करने पर हर हिस्से के लिए अलग फ़ील्ड (alt/टेक्स्ट, छवि या लिंक पता, टूलटिप) खुलते हैं और मानक `MarkdownRenderer` से लाइव प्रीव्यू दिखता है; **फ़ाइल चुनें…** बटन पता फ़ील्ड भरता है, UNC/डिवाइस पथ अस्वीकार होते हैं, और यह एडिटर व सोर्स दोनों में काम करता है।
* **संरचित inline ऑब्जेक्ट** — `InlineObjectParser` लिंक, छवि और नेस्टेड बैज को उनके हिस्सों में बाँटता है (escaping, खाली व कोणीय-कोष्ठक पते, उद्धरण/कोष्ठक में शीर्षक, quote/सूची/fence कंटेनर); हर हिस्से का अलग token प्रकार और हल्के/गहरे थीम में पैलेट रंग है, WCAG जाँचों सहित।
* **एडिटर और सोर्स में आउटलाइन नेविगेशन** — कंटेनर के भीतर शीर्षक निरपेक्ष पंक्ति संख्या रखते हैं, आउटलाइन से एडिटर, सोर्स और split-preview में शीर्षक पर जंप होता है, बड़े दस्तावेज़ आउटलाइन पृष्ठभूमि में पार्स करते हैं, और split-preview की Back/Forward इतिहास बहाल होती है।
* **चयन और समीक्षा सुधार** — टेक्स्ट `TextFormat.Typographic` से खींचा जाता है ताकि ग्लिफ़ चयन-आयत और कर्सर के भीतर रहें; टाइमर, watcher, रेंडरर और cancellation स्रोत मुक्त होते हैं, पृष्ठभूमि कार्य ठीक से रद्द होते हैं, पृष्ठभूमि लेआउट दूसरे टैब पर लागू नहीं होता, preview सिंक और math-block कैश ठीक हुए, normalized मिलान बिना allocation के है, और quote उपसर्ग के बाद tab काम करता है।
* 602 जाँचें, 0 कंपाइलर चेतावनियाँ।
