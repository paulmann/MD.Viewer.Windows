# MD Viewer for Windows (हिन्दी)

Windows 10/11 के लिए नेटिव Markdown रीडर और एडिटर: अपना CommonMark/GFM पार्सर, अपना लेआउट इंजन और
GDI+ पेंटिंग। **कोई ब्राउज़र इंजन नहीं, .NET इंस्टॉलेशन नहीं, CDN नहीं, टेलीमेट्री नहीं** — एक
सेल्फ-कंटेन्ड `mdview.exe`।

📥 **[नवीनतम रिलीज़ डाउनलोड करें](https://github.com/paulmann/MD.Viewer.Windows/releases/latest)** —
इंस्टॉलर 35.5 MB · पोर्टेबल exe 50.4 MB

## सुविधाएँ

* **मोड**: रेंडर्ड (`Ctrl+R`), सोर्स (`Ctrl+U`, रीड-ओनली, सिंटैक्स हाइलाइट) और एडिटर (`Ctrl+E`;
  `Ctrl+Shift+P` लाइव प्रीव्यू दिखाता है)।
* **कॉपी/एक्सपोर्ट**: Markdown के रूप में कॉपी (`Ctrl+Shift+C`), HTML के रूप में कॉपी (`Ctrl+Shift+H`)
  वास्तविक `CF_HTML` (`Version:0.9`, UTF-8 बाइट ऑफ़सेट, फ़्रैगमेंट मार्कर) और `UnicodeText` के साथ,
  तथा केवल body का HTML फ़्रैगमेंट कॉपी करें। स्टैंडअलोन HTML, टेक्स्ट, PNG, सीधा PDF (प्रिंट
  डायलॉग के बिना, अपना न्यूनतम PDF लेखक) और प्रिंट (अंतर्निहित पृष्ठ पूर्वावलोकन, प्रिंटर चयन व
  गुण, पृष्ठ सेटअप, दिशा, कागज़ आकार, गुणवत्ता, ट्रे, रंग, द्वि-तरफ़ा, प्रतियाँ, क्रमबद्धता, पृष्ठ
  सीमा और फ़ाइल में प्रिंट सहित); **कमांड पैलेट** (`Ctrl+K`) कमांड, शीर्षक और
  हाल की फ़ाइलें दिखाता है।
* **इंटरफ़ेस भाषाएँ**: अंग्रेज़ी, रूसी, जर्मन, स्पेनिश, चीनी और हिंदी — सेटिंग्स → भाषा या
  `--lang` (`auto` = Windows के अनुसार)।
* **एन्कोडिंग**: BOM (UTF-8/UTF-16LE/BE), सख्त UTF-8 और Windows-1251 का ऑटो-डिटेक्शन;
  **File → Encoding → Reopen as…**; स्टेटस बार वास्तविक एन्कोडिंग दिखाता है और सेव करते समय
  एन्कोडिंग तथा BOM सुरक्षित रहते हैं।
* **नेविगेशन और टूल्स**: हाल की फ़ाइलें (10), आगे/पीछे इतिहास (`Alt+←/→`), सभी टैब रीलोड
  (`Shift+F5`), दस्तावेज़ आँकड़े (शब्द, अक्षर, पंक्तियाँ, शीर्षक, कोड ब्लॉक, चित्र, पढ़ने का समय),
  बाहरी एडिटर में खोलें (कॉन्फ़िगर करने योग्य कमांड), फ़ाइल पथ/नाम कॉपी करें, पोर्टेबल मोड
  (`--portable` या `mdview.portable` मार्कर फ़ाइल)।
* **फ़ॉर्मूले और डायग्राम**: KaTeX/MathJax शब्दावली (~210 प्रतीक और पूरा कंस्ट्रक्ट सेट) अपने TeX
  लेआउट इंजन से; Mermaid नेटिव (flowchart, sequence, pie, class, state, gantt, journey)।
* **नेटवर्क केवल माँग पर**: http/https URL और SMB पथ (`\\server\share\…`) स्पष्ट रूप से खोलने पर
  ही लोड होते हैं (उनके सापेक्ष चित्र/लिंक सहित); स्थानीय दस्तावेज़ SMB नहीं छूता।

## सुरक्षा

* दस्तावेज़ लिंक: केवल `http/https/mailto/ftp` और दस्तावेज़ फ़ोल्डर के भीतर स्थानीय `.md/.mdown/.txt`
  सीधे खुलते हैं; अन्य स्थानीय फ़ाइलें और फ़ोल्डर से बाहर के पथ पुष्टि माँगते हैं (डिफ़ॉल्ट: नहीं)।
  निष्पादन योग्य फ़ाइलें (`.exe`, `.bat`, `.hta`, `.msi`, `.lnk`, …) **कभी नहीं चलाई जातीं** — केवल
  Explorer में दिखाने का विकल्प मिलता है। SMB/UNC पथ (`\\server\share\…`, `file://server/...`)
  खोले जा सकते हैं; डिवाइस नेमस्पेस (`\\.\`, `\\?\`) अब भी वर्जित हैं और स्थानीय दस्तावेज़
  निरपेक्ष UNC चित्र से SMB कनेक्शन शुरू नहीं करता।
* `file:` को `Uri` से हल किया जाता है; URL सैनिटाइज़र U+0000–U+001F/U+007F नियंत्रण अक्षर हटाकर
  केवल allowlist और `data:image/png|jpeg|gif|webp` की अनुमति देता है; `javascript:`,
  `data:text/html`, `file:` और विकृत स्कीम (`java<TAB>script:`) हटा दिए जाते हैं।
* सीमाएँ: ब्लॉक नेस्टिंग 64, TeX रिकर्शन 100 (info निदान + सुरक्षित टेक्स्ट फ़ॉलबैक); चित्र 64 MB
  फ़ाइल / 10 MB data URI / 100 MP / प्रति भुजा 32 000 px; 64 MB से बड़े दस्तावेज़ अस्वीकार;
  बाइनरी फ़ाइलें (पहले 4 KB में NUL) पुष्टि माँगती हैं।
* सेटिंग्स 1 MB सीमा और परमाणु लेखन; टैब ड्रॉप स्रोत HWND की जाँच; `--export` में `out == source`
  पर कोड 2 और मौजूदा लक्ष्य बिना `--force` कोड 3; `-Task publish` से SHA-256
  `artifacts/checksums.txt` बनता है (हस्ताक्षर TODO `docs/BUILD.md` में)।

## कमांड लाइन (चयनित)

| विकल्प | अर्थ |
| --- | --- |
| `--mode render\|source\|editor`, `--theme light\|dark\|auto` | मोड / थीम |
| `--zoom 1.25\|125%\|+10%`, `--width <px>` | ज़ूम / पठन चौड़ाई |
| `--line <n>`, `--anchor <id>` | पंक्ति / एंकर पर जाएँ |
| `--export html\|text\|png\|pdf\|md`, `--out <file>`, `--force` | हेडलेस एक्सपोर्ट; बिना `--force` मौजूदा लक्ष्य नहीं बदलता |
| `--portable`, `--no-session`, `--reset-settings` | पोर्टेबल / सत्र / डिफ़ॉल्ट |
| `--diagnostics`, `--version`, `--help` | निदान / संस्करण / सहायता |
| `--lang auto\|en\|ru\|de\|es\|zh\|hi` | इंटरफ़ेस भाषा (सेटिंग्स → भाषा; `auto` = Windows के अनुसार) |

एग्ज़िट कोड: `0` सफल, `2` गलत तर्क/इनपुट नहीं/लक्ष्य स्रोत के समान, `3` बिना `--force` लक्ष्य मौजूद।

## कीबोर्ड

`Ctrl+O` खोलें · `Ctrl+S` सहेजें · `F5` रीलोड · `Shift+F5` सभी टैब रीलोड ·
`Ctrl+Shift+C` Markdown कॉपी · `Ctrl+Shift+H` HTML कॉपी · `Ctrl+K` कमांड पैलेट · `Alt+←/→` इतिहास ·
`Ctrl+F` खोजें · `Ctrl+W/T/Tab` टैब · `Ctrl+±/0` ज़ूम · `Ctrl+Shift+M/L` मोड/थीम ·
`Ctrl+,` सेटिंग्स · `F1` सहायता।

## बिल्ड

`global.json` में तय .NET 11 SDK (`rollForward: latestPatch`), PowerShell 7 और शून्य NuGet पैकेज
(`dotnet list package` खाली) आवश्यक। `AllowUnsafeBlocks` हटा दिया गया है; P/Invoke `DllImport` से है।

```powershell
pwsh -File build/build.ps1 -Task test      # 602 जाँचें
pwsh -File build/build.ps1 -Task publish   # mdview.exe + artifacts/checksums.txt
pwsh -File build/build.ps1 -Task checksum
```

## अन्य भाषाएँ

English (README.md) · [Русский](README.ru.md) · [Deutsch](README.de.md) · [Español](README.es.md) ·
[中文](README.zh.md) · हिन्दी। Wiki: अंग्रेज़ी आधार + स्थानीय पृष्ठ (`Home-ru`, `Home-de`, `Home-es`,
`Home-zh`, `Home-hi`)। विस्तृत दस्तावेज़ `docs/` में (`ARCHITECTURE`, `BUILD`, `CLI`, `MARKDOWN`,
`TESTING`, `DESIGN`, `INSTALLER`)।

## लाइसेंस

PolyForm Noncommercial License 1.0.0 — [LICENSE](LICENSE) देखें।

## 1.10.1 में नया

* **csharp-code-review** — पूरा समीक्षा पाइपलाइन (StyleCop/Roslynator/SonarAnalyzer और `dotnet format`) चलाया गया; analyzer autofixes व मैनुअल सुधारों ने production में Bug/Vulnerability/Critical/Blocker निष्कर्ष दूर किए, तीसरे नियंत्रण पास में ऐसे निष्कर्ष नहीं हैं।
* **विश्वसनीयता** — डायग्राम/LaTeX पार्सर, `InlineParser`, `FindInFiles` और `EpubExporter` के सभी `Regex` में स्पष्ट timeout; MathParser नेगेशन तालिका की डुप्लिकेट प्रविष्टि, समान शाखाएँ, float-sentinel सटीक तुलना और अनावश्यक `continue` ठीक किए गए; `CancellationToken` अब `Task.Run`, `ContinueWith`, `WriteAsync` व `FlushAsync` में पास होता है, और `WebFetch` तथा टेस्ट सर्वर में async लेखन है।
* **हार्डनिंग और सफ़ाई** — `RevealInExplorer` और प्रिंट सेटिंग्स पूर्ण `explorer.exe` पथ का उपयोग करती हैं; जर्मन/हिंदी संकेतों से शाब्दिक `http://` हटाया गया; मृत फ़ील्ड/लोकल और अनावश्यक null-forgiving हटाए गए; `DefinitionItem`, `CommandNames`, `PaperSizeNames`, थ्रेड-सेफ़ लॉक, स्थानीयकरण और फ़ॉर्मैटिंग सुधारे गए।
* 602 जाँचें, 0 कंपाइलर चेतावनियाँ। शेष 22 टेस्ट false positives और 494 style + 93 reliability बैकलॉग जानबूझकर दबाए नहीं गए हैं।
