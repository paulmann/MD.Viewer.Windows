# समस्या निवारण

## “You must install or update .NET to run this application”

यह **डेवलपमेंट बिल्ड** है: `dotnet build` बिना exe के `mdview.dll` बनाता है। ट्री में एकमात्र
`mdview.exe` `artifacts/publish/mdview.exe` है (और रिलीज़ फ़ाइल); रनटाइम अंदर है, .NET इंस्टॉल करने की
आवश्यकता नहीं।

## लिंक नहीं खुलता या पुष्टि माँगता है

सीधे केवल `http`/`https`/`mailto`/`ftp` और दस्तावेज़ फ़ोल्डर के भीतर `.md`/`.mdown`/`.txt` खुलते हैं।
अन्य स्थानीय फ़ाइलें और फ़ोल्डर से बाहर के पथ पुष्टि माँगते हैं (डिफ़ॉल्ट **नहीं**)。 निष्पादन योग्य
फ़ाइलें (`.exe`, `.bat`, `.hta`, `.msi`, `.lnk` और ऑडिट सूची) **कभी नहीं चलतीं** — केवल Explorer में
दिखाने का विकल्प (`explorer.exe /select`, `ArgumentList` से)।

SMB/UNC पथ (`\\server\share\…`, `file://server/...`) और http/https URL माँग पर खुलते हैं:
«फ़ाइल → URL खोलें…» (`Ctrl+L`), CLI या खींचकर विंडो में। SMB/URL दस्तावेज़ के सापेक्ष चित्र/लिंक उसी
से हल होते हैं; स्थानीय दस्तावेज़ निरपेक्ष UNC चित्र से SMB नहीं छूता। डिवाइस नेमस्पेस (`\\.\`, `\\?\`)
वर्जित हैं। फ़ोल्डर के भीतर `png/jpg/jpeg/gif/webp/pdf` सिस्टम एसोसिएशन से खुलते हैं। HTML निर्यात
नियंत्रण अक्षर और `javascript:`, `data:text/html`, `file:`, विकृत `java<TAB>script:` हटाता है।

## फ़ाइल बहुत बड़ी या बाइनरी लगती है

`FileGuard` **64 MB** से बड़े दस्तावेज़ अस्वीकार करता है; पहले 4 KB में NUL होने पर «फिर भी खोलें?»
पूछता है (डिफ़ॉल्ट नहीं)। चित्र: 64 MB फ़ाइल / 10 MB data URI / 100 MP / प्रति भुजा 32 000 px।

## दस्तावेज़ अटकता है या फ़ॉर्मूला ओवरफ़्लो करता है

ब्लॉक गहराई 64 (`MaxBlockDepth`) — `info` निदान `Block nesting limit reached`; TeX रिकर्शन 100
(`MaxMathDepth`)। अतिरिक्त सामग्री टेक्स्ट या खाली फ़ॉर्मूला पंक्ति में बदल जाती है।

## फ़ॉर्मूला स्रोत के रूप में दिखता है

अज्ञात कमांड/पर्यावरण — [फ़ॉर्मूले](Formulas-hi) देखें; फ़ॉर्मूला पृष्ठ नहीं तोड़ता।

## सेटिंग्स कहाँ हैं?

`%APPDATA%\MD.Viewer\settings.json`; `--portable` या `mdview.portable` मार्कर के साथ exe के पास।
परमाणु लेखन, 1 MB से बड़ी फ़ाइल अनदेखी, `--reset-settings` डिफ़ॉल्ट करता है; `--diagnostics` फ़ोल्डर
और स्रोत (`roaming`/`portable`/`override`) दिखाता है। निदान में दस्तावेज़ का टेक्स्ट नहीं होता।

## गलत मोड या एन्कोडिंग

फ़ाइलें हमेशा रेंडर्ड में खुलती हैं; **View → Remember the last view mode** पुराना व्यवहार लौटाता है।
एन्कोडिंग: BOM → सख्त UTF-8 → Windows-1251; **File → Encoding → Reopen as…** से बदलें; सेव एन्कोडिंग
और BOM सुरक्षित रखता है।

## स्क्रीनशॉट खाली

`Control.DrawToBitmap` डबल-बफ़र कंट्रोल नहीं कैप्चर करता — `--screenshot` (`PrintWindow`) या
`-Task shots` उपयोग करें; मौजूदा फ़ाइल के लिए `--force`।

## निदान

```powershell
mdview.exe --version
mdview.exe --diagnostics
mdview.exe --ui-dump
```
