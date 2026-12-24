# शुरुआत करें

## इंस्टॉलेशन

`MD.Viewer-1.6.3-setup.exe` चलाएँ: `C:\Program Files\Deynekin\MD.Viewer` में इंस्टॉल, शॉर्टकट और `.md`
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

## 1.8.0 में नया

* **Markdown प्रोफ़ाइल** — सेटिंग्स → Markdown प्रोफ़ाइल या `--profile full|commonmark|github|obsidian`।
* **स्लैश मेनू** — एडिटर में पंक्ति की शुरुआत या स्पेस के बाद `/` टाइप करें; ऊपर/नीचे से चुनें, Enter से जोड़ें।
* **HTML पेस्ट** — एडिटर में `Ctrl+V` से रिच टेक्स्ट Markdown में बदलता है, केवल सुरक्षित URL रहते हैं।
* **DOCX** — `mdview notes.md --export docx`; आयातक ZIP सीमाएँ जाँचता है और खराब पैकेज अस्वीकार करता है।
* **ऑटोसेव और कुंजियाँ** — ड्राफ़्ट हर 15 सेकंड में सहेजे जाते हैं और खोलने पर बहाल होते हैं; **सेटिंग्स → Key bindings** टकराव जाँच के साथ कमांड बदलता है।
* **फ़ाइल खोज और लिंक** — `Ctrl+Shift+F` फ़ोल्डर खोजता है; `--check-links notes.md` एंकर, स्थानीय फ़ाइलें और असुरक्षित लक्ष्य बताता है।
