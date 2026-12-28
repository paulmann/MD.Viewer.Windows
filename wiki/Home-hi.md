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

## 1.11.0 में नया

* **सेटिंग्स में ड्रॉपडाउन** — «Markdown संगतता» अब असली ड्रॉपडाउन है (4 प्रोफ़ाइल, hover, क्लिक, कीबोर्ड, सूची के बाहर क्लिक पर बंद, एक समय में एक सूची, सक्रिय हाइलाइट ठीक); नया **थीम** ड्रॉपडाउन (**Windows का अनुसरण / हल्का / गहरा**) उसी नियम से काम करता है और OK पर लागू होता है।
* **कॉन्फ़िगर करने योग्य शॉर्टकट** — पुनर्बद्ध करने योग्य क्रियाएँ 8 से बढ़कर 31 हो गई हैं; उपयोगकर्ता के बाइंडिंग डिफ़ॉल्ट शॉर्टकट की जगह लेते हैं, डुप्लिकेट हार्ड-कोडेड `ProcessCmdKey` हैंडलर हटाए गए, और मेनू आइटम वर्तमान शॉर्टकट दिखाते हैं।
* **शॉर्टकट एडिटर** — `KeyBindingsDialog` में क्रिया / निर्धारित / डिफ़ॉल्ट तालिका है, **निर्धारित करें…** बटन, डबल-क्लिक, Enter या F2 से कैप्चर, Esc से रद्द, टकराव में स्वामी क्रिया दिखती है, एक क्रिया या सभी को रीसेट, बदले बाइंडिंग हाइलाइट होते हैं; सेटिंग्स में **शॉर्टकट…** बटन है।
* **स्थानीयकरण** — सभी नई स्ट्रिंग्स छह इंटरफ़ेस भाषाओं में अनूदित हैं (en/ru/de/es/zh/hi)।
* 608 जाँचें, 0 कंपाइलर चेतावनियाँ।
