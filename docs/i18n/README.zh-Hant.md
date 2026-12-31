<p align="center"><img src="../../src/BrowserExtension/icon.png" width="72" alt="Shiyi"></p>
<h1 align="center">拾譯 Shiyi</h1>

[简体中文](../../README.md) · **繁體中文** · [English](README.en.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Español](README.es.md)

在 Windows 上翻譯選取的文字、螢幕截圖、輸入的句子或整個網頁。下載模型後即可在本機翻譯，無須雲端 API 金鑰。

**[Windows x64 安裝程式](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-Setup-x64.exe)** &nbsp; · &nbsp; **[從 Chrome 商店安裝](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg)** · **[Chrome / Edge ZIP](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-BrowserExtension.zip)** &nbsp; · &nbsp; **[校驗值](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/SHA256SUMS.txt)** · [所有版本](https://github.com/I-P-E-N-G/Shiyi/releases)

> **建議電腦規格**
>
> Windows 10 / 11 x64、6 核心以上處理器、16 GB 以上記憶體，並在 SSD 預留 3 GB 空間。已在 Windows 10 企業版 LTSC 21H2 上實測本機翻譯。
>
> **建議使用支援 Vulkan 且配備至少 4 GB 顯示記憶體的獨立顯示卡。** 翻譯長文或整個網頁時，使用獨立顯示卡通常更快。沒有獨立顯示卡也可以使用 CPU 翻譯。

![拾譯 設定 · 介面語言](../images/settings-zh-Hant.png)

## 安裝與切換語言

1. 下載並執行 `Shiyi-Setup-x64.exe`。升級前請先從系統匣結束拾譯，選擇原安裝資料夾可沿用模型。
2. 首次啟動會從 ModelScope 下載約 **1.35 GB** 的 Hy-MT3 模型，支援續傳與 SHA-256 驗證。完成後拾譯會留在系統匣。
3. 按一下系統匣圖示，在 **一般 → 介面語言** 選擇語言，變更會立即生效並儲存。**目標語言** 另行設定。桌面程式初次使用時依 Windows 語言顯示，擴充功能則跟隨瀏覽器語言。
4. 按 `Ctrl+Alt+T`，在左側輸入 `The train leaves at noon.`，選擇「繁體中文」後按 `Ctrl+Enter`，右側會逐步顯示譯文。

## 使用方式

| 功能 | 操作 |
| --- | --- |
| 選取翻譯 | 反白文字後長按滑鼠右鍵 350 毫秒。可調整按鍵與時間。英文單字翻成中文時可優先顯示詞典釋義。 |
| 輸入翻譯 | 按 `Ctrl+Alt+T` 開啟、`Ctrl+Enter` 翻譯。中間按鈕交換語言與文字，右上角複製譯文，`Esc` 關閉。快捷鍵衝突時可從系統匣開啟。 |
| 截圖翻譯 | 按 `Ctrl+Alt+X` 拖曳選取區域，按 `Esc` 取消。可更改快捷鍵與譯文覆蓋方式。韓語可作為目標語言，但目前 OCR 無法辨識韓文截圖。 |
| 網頁翻譯 | 安裝擴充功能後，點選工具列圖示或網頁右鍵選單中的拾譯。開啟浮動按鈕可選語言、雙語閱讀或顯示原文。 |

![拾譯 · 輸入翻譯](../images/input.png)

## 安裝瀏覽器擴充功能

請先啟動拾譯 Windows 桌面版 **v1.8.1 或更新版本**，並等候模型下載完成。以下方式擇一即可。若要改用商店版，請先停用原本的離線版。

### Chrome 線上應用程式商店（推薦）

使用 Chrome 開啟[拾譯的商店頁面](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg)，按一下「加到 Chrome」，再確認「新增擴充功能」。無須啟用開發人員模式。

### 離線安裝（Chrome / Edge）

1. 將 `Shiyi-BrowserExtension.zip` 解壓縮到固定資料夾，或直接使用安裝位置下的 `App\BrowserExtension`。
2. 開啟 `chrome://extensions` 或 `edge://extensions`，啟用開發人員模式，載入未封裝的擴充功能。選擇**直接包含 manifest.json** 的資料夾。
3. 更新時覆蓋原擴充功能資料夾，在管理頁重新載入擴充功能，再重新整理網頁。

### 使用擴充功能

1. 釘選擴充功能，在一般 HTTP 或 HTTPS 網頁點選圖示。開啟「雙語閱讀」後，譯文會顯示於原文下方。瀏覽器內部頁面無法使用。
2. 「持續翻譯」預設關閉。授權後，新頁面及切換到的分頁會自動翻譯。「一律翻譯此網站」或「永不翻譯此網站」優先於全域設定。選「跟隨全域設定」清除例外。子網域分開設定。

![網頁翻譯 · 瀏覽器擴充功能](../images/web.png)

## 隱私、效能與疑難排解

- 翻譯和 OCR 在本機執行。擴充功能透過原生訊息將網頁文字送到桌面程式。開啟「情境感知」還會傳送標題和相鄰文字。敏感網站可設為「永不翻譯」。
- 「模型與效能」提供自動、CPU 與 GPU。顯示卡不相容時可使用 CPU。休眠會釋放模型，下次翻譯時重新載入。
- 若無法連線，請確認程式正在執行且模型已下載，然後重新載入擴充功能。缺少連線元件時請重跑安裝程式。設定位於 `%LOCALAPPDATA%\Shiyi\settings.json`，模型在安裝資料夾的 `Model` 內。

## 從原始碼建置

在 Windows x64 上準備 .NET 10 SDK、Python 3、Git 和 PowerShell。腳本使用 curl.exe、tar.exe，首次建置需連網下載並驗證相依項目。在儲存庫根目錄執行以下指令，成品位於 `dist`。

```powershell
git clone https://github.com/I-P-E-N-G/Shiyi.git
Set-Location Shiyi
.\build.ps1
```

## 授權與元件

拾譯原始碼採用 [MIT 授權](../../LICENSE)。模型、詞典、OCR、推論引擎與執行階段各自適用原有授權。

[Hy-MT3](https://modelscope.cn/models/Tencent-Hunyuan/Hy-MT3-1.8B-GGUF) · [llama.cpp](https://github.com/ggml-org/llama.cpp) · [RapidOcrNet](https://github.com/BobLd/RapidOcrNet) · [PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR) · [ECDICT](https://github.com/skywind3000/ECDICT)
