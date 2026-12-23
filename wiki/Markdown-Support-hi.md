# Markdown समर्थन

CommonMark कोर के साथ GFM और MD.Scribe एक्सटेंशन। पूरा अनुबंध:
[docs/MARKDOWN.md](https://github.com/paulmann/MD.Viewer.Windows/blob/main/docs/MARKDOWN.md)।

| क्षेत्र | कवरेज |
| --- | --- |
| शीर्षक | ATX/setext, `{#id}`, नंबरिंग |
| ज़ोर | bold, italic, strike, `==mark==`, `^sup^`, `~sub~` |
| कोड | `title="…"` के साथ fenced, indent, ~20 भाषा परिवार, कॉपी बटन |
| तालिकाएँ | कॉलम संरेखण, zebra, दो-कॉलम ग्लॉसरी |
| सूचियाँ | नेस्टेड, क्रमांकित, टास्क चेकबॉक्स |
| उद्धरण | उद्धरण और GitHub अलर्ट (`> [!NOTE]` …) |
| फ़ुटनोट | संदर्भ और inline, नीचे एकत्र |
| अतिरिक्त | `[TOC]`, YAML front matter, परिभाषा सूचियाँ, emoji (255), टाइपोग्राफ़ी |
| फ़ॉर्मूले | `$inline$`, `$$display$$` — KaTeX/MathJax, [फ़ॉर्मूले](Formulas-hi) |
| डायग्राम | Mermaid: flowchart, sequence, pie, class, state, gantt, journey |
| चित्र | दस्तावेज़ के सापेक्ष, alt कैप्शन, अनुपस्थित पर प्लेसहोल्डर |

## सुरक्षा और सीमाएँ

* **URL सैनिटाइज़र** U+0000–U+001F/U+007F नियंत्रण अक्षर हटाता है; केवल `http`, `https`, `mailto`,
  `ftp`, सापेक्ष पथ और `data:image/png|jpeg|gif|webp` की अनुमति; `javascript:`, `data:text/html`,
  `file:`, UNC और विकृत स्कीम (`java<TAB>script:`) → खाली href। HTML निर्यात भी यही नीति अपनाता है।
* **ब्लॉक गहराई** 64 (`MaxBlockDepth`) पर सीमित, `info` निदान `Block nesting limit reached` और सुरक्षित
  टेक्स्ट; **गणित रिकर्शन** 100।
* **चित्र** 64 MB फ़ाइल / 10 MB data URI / 100 MP / प्रति भुजा 32 000 px; UNC अस्वीकृत;
  `validateImageData: true`। **फ़ाइलें** > 64 MB अस्वीकृत; बाइनरी (पहले 4 KB में NUL) पुष्टि माँगती हैं।
* **Raw HTML कभी नहीं चलता** (स्रोत के रूप में दिखता है); नेटवर्क नहीं (रिमोट चित्र केवल चिह्नित);
  असमर्थित Mermaid प्रकार स्रोत दिखाते हैं।

## लिंक

दस्तावेज़ फ़ोल्डर के भीतर `.md/.mdown/.txt` व्यूअर में और `png/jpg/jpeg/gif/webp/pdf` सिस्टम एसोसिएशन से
खुलते हैं। अन्य स्थानीय फ़ाइलें/फ़ोल्डर से बाहर पथ पुष्टि माँगते हैं; निष्पादन योग्य कभी नहीं चलते; UNC अनदेखा।
