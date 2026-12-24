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

## 1.9.1 में नया

* **सुरक्षा (MDV-015, MDV-016)** — HTML पेस्ट में URL फ़िल्टर स्कीम पार्स करने से पहले नियंत्रण वर्ण हटाता है, बैकस्लैश/UNC/मिश्रित-स्लैश लक्ष्य अस्वीकार करता है और क्वेरी या फ़्रैगमेंट में कोलन वाले सापेक्ष लिंक रखता है; DOCX आयात `word/document.xml` को DTD निषिद्ध और बिना बाहरी रिज़ॉल्वर के पढ़ता है।
* **प्रिंट पूर्वावलोकन** — **पृष्ठ सेटअप…** में चुना गया प्रिंटर पैनल द्वारा अपनाया जाता है और प्रिंट के लिए उपयोग होता है; प्रिंटर सूची ताज़ा करने पर फ़ॉलबैक प्रिंटर लागू होता है; ड्राइवर विफलताएँ डायलॉग को क्रैश किए बिना संभाली जाती हैं।

* **प्रिंट पूर्वावलोकन** — `Ctrl+P` अंतर्निहित पूर्वावलोकन खोलता है, न कि Windows 11 का डायलॉग जो “This app doesn't support print preview” दिखाता है; पृष्ठ प्रिंट जैसे ही पेजिनेशन इंजन से बनते हैं।
* **प्रिंट सेटिंग्स** — प्रिंटर व उसके गुण, “प्रिंटर जोड़ें…”, पृष्ठ सेटअप, दिशा, कागज़ आकार, गुणवत्ता, ट्रे, रंग मोड, द्वि-तरफ़ा, प्रतियाँ, क्रमबद्धता, पृष्ठ सीमा, फ़ाइल में प्रिंट।
* 584 जाँचें, 0 कंपाइलर चेतावनियाँ।
