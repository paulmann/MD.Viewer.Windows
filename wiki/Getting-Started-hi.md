# शुरुआत करें

## इंस्टॉलेशन

`MD.Viewer-1.10.1-setup.exe` चलाएँ: `C:\Program Files\Deynekin\MD.Viewer` में इंस्टॉल, शॉर्टकट और `.md`
एसोसिएशन (विवरण `docs/INSTALLER.md`)। **पोर्टेबल:** `mdview.exe` कहीं भी रखें; .NET रनटाइम अंदर
है। `--portable` या exe के पास `mdview.portable` मार्कर फ़ाइल से `settings.json` वहीं रहता है।

## मोड

रेंडर्ड (`Ctrl+R`), सोर्स (`Ctrl+U`, रीड-ओनली) और एडिटर (`Ctrl+E`); `Ctrl+Shift+M` स्विच करता है,
`Ctrl+Shift+P` लाइव प्रीव्यू दिखाता है। बिना तर्क के पिछला सत्र (8 टैब तक) बहाल होता है;
`--no-session` खाली शुरू करता है।

## नई सुविधाएँ

* **Edit → Copy as Markdown** (`Ctrl+Shift+C`), **Copy as HTML** (`Ctrl+Shift+H`) वास्तविक `CF_HTML`
  (बाइट ऑफ़सेट, फ़्रैगमेंट मार्कर) + `UnicodeText`, और **Copy HTML fragment** (केवल body)।
* **File → Encoding → Reopen as…** (UTF-8/UTF-16/Windows-1251); स्टेटस बार वास्तविक एन्कोडिंग दिखाता
  है और सेव करने पर एन्कोडिंग/BOM सुरक्षित रहते हैं।
* **File → Recent** (10), **View → Back/Forward** (`Alt+←/→`), **View → Statistics**, **Open in
  external editor** (कॉन्फ़िगर करने योग्य कमांड), पथ/नाम कॉपी, **Reload all tabs** (`Shift+F5`)।

## सुरक्षा

निष्पादन योग्य फ़ाइलें कभी नहीं चलतीं (केवल Explorer में दिखाने का विकल्प); अन्य स्थानीय फ़ाइलें और
फ़ोल्डर से बाहर के पथ पुष्टि माँगते हैं (डिफ़ॉल्ट नहीं); UNC/SMB पथ और http/https URL माँग पर खुलते हैं; 64 MB से बड़े दस्तावेज़
अस्वीकार; बाइनरी फ़ाइलें (पहले 4 KB में NUL) पुष्टि माँगती हैं। देखें [समस्या निवारण](Troubleshooting-hi)
और [कमांड लाइन](Command-Line-hi)।

## कीबोर्ड

`Ctrl+O` खोलें · `Ctrl+S` सहेजें · `F5`/`Shift+F5` रीलोड · `Ctrl+Shift+C/H` Markdown/HTML कॉपी ·
`Alt+←/→` इतिहास · `Ctrl+F` खोजें · `Ctrl+W/T/Tab` टैब · `Ctrl+±/0` ज़ूम · `Ctrl+Shift+M/L`
मोड/थीम · `Ctrl+,` सेटिंग्स · `F1` सहायता।

## सेटिंग्स

`%APPDATA%\MD.Viewer\settings.json` (पोर्टेबल मोड में exe के पास); परमाणु लेखन; 1 MB से बड़ी फ़ाइल
अनदेखी।

## 1.10.1 में नया

* **csharp-code-review** — पूरा समीक्षा पाइपलाइन (StyleCop/Roslynator/SonarAnalyzer और `dotnet format`) चलाया गया; analyzer autofixes व मैनुअल सुधारों ने production में Bug/Vulnerability/Critical/Blocker निष्कर्ष दूर किए, तीसरे नियंत्रण पास में ऐसे निष्कर्ष नहीं हैं।
* **विश्वसनीयता** — डायग्राम/LaTeX पार्सर, `InlineParser`, `FindInFiles` और `EpubExporter` के सभी `Regex` में स्पष्ट timeout; MathParser नेगेशन तालिका की डुप्लिकेट प्रविष्टि, समान शाखाएँ, float-sentinel सटीक तुलना और अनावश्यक `continue` ठीक किए गए; `CancellationToken` अब `Task.Run`, `ContinueWith`, `WriteAsync` व `FlushAsync` में पास होता है, और `WebFetch` तथा टेस्ट सर्वर में async लेखन है।
* **हार्डनिंग और सफ़ाई** — `RevealInExplorer` और प्रिंट सेटिंग्स पूर्ण `explorer.exe` पथ का उपयोग करती हैं; जर्मन/हिंदी संकेतों से शाब्दिक `http://` हटाया गया; मृत फ़ील्ड/लोकल और अनावश्यक null-forgiving हटाए गए; `DefinitionItem`, `CommandNames`, `PaperSizeNames`, थ्रेड-सेफ़ लॉक, स्थानीयकरण और फ़ॉर्मैटिंग सुधारे गए।
* **जाँचें** — 602।
