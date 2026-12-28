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

## 1.10.1 में नया

* **csharp-code-review** — पूरा समीक्षा पाइपलाइन (StyleCop/Roslynator/SonarAnalyzer और `dotnet format`) चलाया गया; analyzer autofixes व मैनुअल सुधारों ने production में Bug/Vulnerability/Critical/Blocker निष्कर्ष दूर किए, तीसरे नियंत्रण पास में ऐसे निष्कर्ष नहीं हैं।
* **विश्वसनीयता** — डायग्राम/LaTeX पार्सर, `InlineParser`, `FindInFiles` और `EpubExporter` के सभी `Regex` में स्पष्ट timeout; MathParser नेगेशन तालिका की डुप्लिकेट प्रविष्टि, समान शाखाएँ, float-sentinel सटीक तुलना और अनावश्यक `continue` ठीक किए गए; `CancellationToken` अब `Task.Run`, `ContinueWith`, `WriteAsync` व `FlushAsync` में पास होता है, और `WebFetch` तथा टेस्ट सर्वर में async लेखन है।
* **हार्डनिंग और सफ़ाई** — `RevealInExplorer` और प्रिंट सेटिंग्स पूर्ण `explorer.exe` पथ का उपयोग करती हैं; जर्मन/हिंदी संकेतों से शाब्दिक `http://` हटाया गया; मृत फ़ील्ड/लोकल और अनावश्यक null-forgiving हटाए गए; `DefinitionItem`, `CommandNames`, `PaperSizeNames`, थ्रेड-सेफ़ लॉक, स्थानीयकरण और फ़ॉर्मैटिंग सुधारे गए।
* 602 जाँचें, 0 कंपाइलर चेतावनियाँ।
