<p align="center"><img src="../../src/BrowserExtension/icon.png" width="72" alt="Shiyi"></p>
<h1 align="center">Shiyi</h1>

[简体中文](../../README.md) · [繁體中文](README.zh-Hant.md) · **English** · [日本語](README.ja.md) · [한국어](README.ko.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Español](README.es.md)

Translate selected text, screenshots, typed sentences and web pages on Windows. Once the model is downloaded, translation runs locally without a cloud API key.

**[Windows x64 installer](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-Setup-x64.exe)** &nbsp; · &nbsp; **[Add to Chrome](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg)** · **[Chrome / Edge ZIP](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-BrowserExtension.zip)** &nbsp; · &nbsp; **[Checksums](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/SHA256SUMS.txt)** · [All releases](https://github.com/I-P-E-N-G/Shiyi/releases)

> **Recommended PC specifications**
>
> Windows 10 or 11 (x64), a processor with at least 6 cores, 16 GB of RAM or more, and 3 GB of free space on an SSD. We tested local translation on Windows 10 Enterprise LTSC 21H2.
>
> **We recommend a dedicated GPU with Vulkan support and at least 4 GB of VRAM.** It is usually faster than the CPU alone for long texts and full web pages. Shiyi also works on the CPU without a dedicated GPU.

![Shiyi Settings · Display language](../images/settings-en.png)

## Install and choose your language

1. Run `Shiyi-Setup-x64.exe`. To upgrade, quit Shiyi from the system tray and reuse the installation directory to keep the existing model.
2. On first launch, Shiyi downloads **about 1.35 GB** from ModelScope for the Hy-MT3 model. Downloads can resume and are verified with SHA-256. Shiyi stays in the notification area.
3. Click the tray icon and choose **General → Display language**. Changes apply immediately and are saved. **Target language** controls the translation separately. The initial desktop language follows Windows. The extension follows your browser.
4. Press `Ctrl+Alt+T`, enter `The train leaves at noon.` on the left, select Chinese (Simplified) and press `Ctrl+Enter`. The translation appears on the right as it is generated.

## Everyday use

| Feature | How to use it |
| --- | --- |
| Selection | Select text and hold the right mouse button for 350 ms. Change the button or duration in Selection. An English word translated into Chinese can show a dictionary entry. |
| Text translation | Open with `Ctrl+Alt+T` and translate with `Ctrl+Enter`. Swap the two sides with the center arrows, copy from the right pane and close with `Esc`. Use the tray menu if the shortcut is taken. |
| Screenshot | Press `Ctrl+Alt+X`, then drag a rectangle. Press `Esc` to cancel. Change the shortcut or disable the overlay under Screenshot. You can translate into Korean, but the current OCR dictionary cannot read Korean screenshots. |
| Web pages | After installing the extension, use the toolbar icon or the Shiyi context menu. The floating panel offers language selection, bilingual reading and a way to restore the original. |

![Shiyi · Text translation](../images/input.png)

## Install the browser extension

Run **Shiyi for Windows v1.8.1 or later** and wait for the model download to finish. Choose one installation method. If you switch to the store version, disable the unpacked extension first.

### Chrome Web Store (recommended)

In Chrome, open [Shiyi in the Chrome Web Store](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg), select **Add to Chrome**, then confirm **Add extension**. Developer mode is not required.

### Offline installation (Chrome / Edge)

1. Extract `Shiyi-BrowserExtension.zip` to a permanent folder, or use the bundled `App\BrowserExtension` inside the installation directory.
2. Visit `chrome://extensions` or `edge://extensions`. Turn on Developer mode, click **Load unpacked**, and select the folder that directly contains `manifest.json`.
3. To upgrade, replace the files in the same folder, reload the extension on the extensions page, then refresh any open pages.

### Use the extension

1. Pin Shiyi and open an ordinary HTTP or HTTPS page. Click the extension and enable **Bilingual reading** to place translations below the original paragraphs. Browser-internal pages are excluded.
2. **Auto-translate** is off by default. Grant site access to translate new pages and tabs as you visit them. **Always translate this site** and **Never translate this site** override the global setting. Choose **Use global setting** to remove an exception. Subdomains have separate rules.

![Web pages · Browser extension](../images/web.png)

## Privacy, performance and troubleshooting

- Translation and OCR run on your PC. The extension sends page text to the desktop app via native messaging. With page context enabled, it also passes the page title and nearby text. Exclude sensitive sites from automatic translation.
- Choose Auto, CPU or GPU under Performance. If the graphics driver is incompatible, select CPU. Sleeping frees model memory and causes a reload on the next request.
- If disconnected, check that Shiyi is running and the model is ready, then reload the extension. Rerun the installer if the native host is missing. Preferences are in `%LOCALAPPDATA%\Shiyi\settings.json`. The model lives in the installation folder under `Model`.

## Build from source

Use Windows x64, .NET 10 SDK, Python 3, Git and PowerShell with curl.exe and tar.exe. The first build downloads and verifies dependencies. Run the commands below from the repository root. The installer and extension ZIP are written to `dist`.

```powershell
git clone https://github.com/I-P-E-N-G/Shiyi.git
Set-Location Shiyi
.\build.ps1
```

## License and components

Shiyi source code is available under the [MIT License](../../LICENSE). The model, dictionary, OCR, inference engine and runtimes retain their own licenses.

[Hy-MT3](https://modelscope.cn/models/Tencent-Hunyuan/Hy-MT3-1.8B-GGUF) · [llama.cpp](https://github.com/ggml-org/llama.cpp) · [RapidOcrNet](https://github.com/BobLd/RapidOcrNet) · [PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR) · [ECDICT](https://github.com/skywind3000/ECDICT)
