# बिल्ड

शून्य निर्भरताएँ, कोई NuGet पैकेज या बाइनरी एसेट नहीं: `dotnet list package` खाली रहना चाहिए।

## टूलचेन

* Windows 10/11 x64, **.NET 11 SDK** (`global.json` में तय: `rollForward: latestPatch`,
  `allowPrerelease: true`; `LangVersion=preview`, C# 15)।
* PowerShell 7।
* `AllowUnsafeBlocks` हटा दिया गया; P/Invoke `DllImport` का उपयोग करता है (`LibraryImport` जनरेटर को
  unsafe कोड चाहिए)।

## कार्य

```powershell
pwsh -File build/build.ps1 -Task build      # कंपाइल
pwsh -File build/build.ps1 -Task test       # 581 जाँचें
pwsh -File build/build.ps1 -Task publish    # mdview.exe + artifacts/checksums.txt
pwsh -File build/build.ps1 -Task checksum   # SHA-256 दोबारा बनाएँ
pwsh -File build/build.ps1 -Task installer  # Inno Setup + checksums
pwsh -File build/build.ps1 -Task shots      # UI स्मोक (डेस्कटॉप आवश्यक)
```

## आर्टिफ़ैक्ट

| कार्य | पथ | .NET चाहिए? |
| --- | --- | --- |
| `build` | `src/MdViewer.App/bin/Release/net11.0-windows/mdview.dll` | हाँ (जानबूझकर exe नहीं) |
| `publish` | `artifacts/publish/mdview.exe` (~50.2 MB) | नहीं |
| `installer` | `artifacts/installer/MD.Viewer-x.y.z-setup.exe` | नहीं |
| `publish`/`checksum` | `artifacts/checksums.txt` — `<sha256>  <पथ>` | — |

## वातावरण की पेचें

PATH का `dotnet` केवल रनटाइम हो सकता है (स्क्रिप्ट SDK ढूँढती है); `APPDATA`/`LOCALAPPDATA` न होने पर
NuGet विफल; `DOTNET_ROOT` गलत रनटाइम दिखा सकता है; PowerShell GUI प्रक्रिया की प्रतीक्षा नहीं करता
(`Start-Process -Wait`); `Control.DrawToBitmap` डबल-बफ़र कंट्रोल नहीं कैप्चर करता — `PrintWindow` उपयोग करें।

## साइनिंग (TODO)

`build.ps1` साइनिंग नहीं करता। रिलीज़ वातावरण में `signtool.exe` और सर्टिफ़िकेट उपलब्ध होने पर
पर्यावरण चरों से `mdview.exe` और इंस्टॉलर साइन करें (सीक्रेट कमिट न करें) और `-Task checksum` दोहराएँ।
तब तक `artifacts/checksums.txt` बिना हस्ताक्षर वाली फ़ाइलों के लिए है।
