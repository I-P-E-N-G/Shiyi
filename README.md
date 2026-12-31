<p align="center"><img src="src/BrowserExtension/icon.png" width="72" alt="Shiyi"></p>
<h1 align="center">拾译 Shiyi</h1>

**简体中文** · [繁體中文](docs/i18n/README.zh-Hant.md) · [English](docs/i18n/README.en.md) · [日本語](docs/i18n/README.ja.md) · [한국어](docs/i18n/README.ko.md) · [Français](docs/i18n/README.fr.md) · [Deutsch](docs/i18n/README.de.md) · [Español](docs/i18n/README.es.md)

拾译是一款 Windows 离线翻译工具，支持划词翻译、截图 OCR、双栏输入翻译和 Chrome / Edge 网页双语阅读。首次下载约 1.35 GB 的模型后，翻译在本机完成，无需 API 密钥。

**[Windows x64 安装包](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-Setup-x64.exe)** &nbsp; · &nbsp; **[从 Chrome 商店安装](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg)** · **[Chrome / Edge ZIP](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-BrowserExtension.zip)** &nbsp; · &nbsp; **[校验值](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/SHA256SUMS.txt)** · [所有版本](https://github.com/I-P-E-N-G/Shiyi/releases)

> **推荐电脑配置**
>
> Windows 10 / 11 x64，6 核及以上处理器，16 GB 及以上内存，SSD 预留 3 GB 空间。已在 Windows 10 企业版 LTSC 21H2 上实测本地翻译。
>
> **推荐使用支持 Vulkan、显存至少 4 GB 的独立显卡。** 翻译长文或整页网页时，独显通常比单用 CPU 更快。没有独显也可以用 CPU 翻译。

![拾译 设置 · 界面语言](docs/images/settings-zh-Hans.png)

## 安装与语言切换

1. 下载并运行 `Shiyi-Setup-x64.exe`。升级前先从系统托盘退出拾译，选择原安装目录可以继续使用已有模型。
2. 首次启动会从 ModelScope 下载约 **1.35 GB** 的 Hy-MT3 模型，支持断点续传和 SHA-256 校验。下载完成后，拾译会在托盘常驻。
3. 单击托盘图标，在 **常规 → 界面语言** 选择语言，即时生效并自动保存。**目标语言** 决定译文语言，两者互相独立。桌面端初次使用时会匹配 Windows 语言，扩展跟随浏览器语言。
4. 按 `Ctrl+Alt+T`，左侧输入 `The train leaves at noon.`，选择「简体中文」，按 `Ctrl+Enter`。右侧会逐步显示译文。

## 日常使用

| 功能 | 操作 |
| --- | --- |
| 划词翻译 | 先选中文字，默认长按鼠标右键 350 毫秒。可在「划词翻译」中修改按键和时长。英文单词译成中文时，可优先显示词典释义。 |
| 输入翻译 | 按 `Ctrl+Alt+T` 打开，按 `Ctrl+Enter` 翻译。中间按钮交换语言与文本，右上角复制译文，`Esc` 关闭。快捷键冲突时可从托盘打开。 |
| 截图翻译 | 按 `Ctrl+Alt+X` 拖动框选，`Esc` 取消。在「截图翻译」中更改热键或关闭原位覆盖。韩语可作为译文语言，但当前 OCR 字库无法识别韩文截图。 |
| 网页翻译 | 安装下方扩展后，点击工具栏图标或网页右键菜单中的拾译。悬浮球内可选语言、开启双语阅读或显示原文。 |

![拾译 · 输入翻译](docs/images/input.png)

## 安装浏览器扩展

先启动拾译 Windows 桌面端 **v1.8.1 或更高版本**，等模型下载完成。以下方式任选一种。从离线版切换时，先停用旧扩展。

### Chrome 应用商店（推荐）

用 Chrome 打开[拾译的商店页面](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg)，点击「添加至 Chrome」，再确认「添加扩展程序」。无需开启开发者模式。

### 离线安装（Chrome / Edge）

1. 将 `Shiyi-BrowserExtension.zip` 解压到固定目录，或直接使用安装目录中的 `App\BrowserExtension`。两种方式选一种即可。
2. 打开 `chrome://extensions` 或 `edge://extensions`，开启「开发者模式」，点击「加载已解压的扩展程序」，选择**直接包含 manifest.json** 的文件夹。不要选择 ZIP 文件。
3. 更新插件时，用新版文件覆盖原扩展目录，在扩展管理页点击重新加载，再刷新已打开的网页。

### 使用扩展

1. 固定扩展，打开普通 HTTP 或 HTTPS 网页并点击拾译。开启「双语阅读」会把译文放在原文下方。浏览器内部页面不支持注入扩展。
2. 「持续翻译」默认关闭。开启后，浏览器会请求访问网站的权限，新页面和切换到的标签页会自动翻译。「始终翻译此网站」可仅对当前主机启用，「从不翻译此网站」优先于全局设置。「跟随全局设置」可清除例外。子域名单独设置。

![网页翻译 · 浏览器扩展](docs/images/web.png)

## 隐私、性能和排错

- 翻译引擎和 OCR 在本机运行。插件通过浏览器原生消息把网页文本传给桌面端。开启「场景感知」后还会传递页面标题和相邻文字。不希望自动处理的站点可设为「从不翻译」。
- 「模型与性能」中可选择自动、CPU 或 GPU，显卡不兼容时可切换到 CPU。休眠会释放模型，下次翻译需要重新加载。
- 插件显示未连接时，先确认桌面端运行且模型下载完毕，再重新加载插件。若缺少连接组件，重新运行安装程序注册本机桥接。设置保存在 `%LOCALAPPDATA%\Shiyi\settings.json`，模型在安装目录的 `Model` 下。

## 从源码构建

在 Windows x64 上安装 .NET 10 SDK、Python 3、Git 和 PowerShell。构建脚本使用 curl.exe 与 tar.exe，首次运行需要联网下载并校验依赖。在仓库根目录执行下方命令，安装包和扩展 ZIP 会输出到 `dist`。

```powershell
git clone https://github.com/I-P-E-N-G/Shiyi.git
Set-Location Shiyi
.\build.ps1
```

## 许可证与组件

拾译源代码采用 [MIT 许可证](LICENSE)。模型、词典、OCR、推理引擎和运行时分别遵循各自的许可证。第三方组件及来源见下方链接。

[Hy-MT3](https://modelscope.cn/models/Tencent-Hunyuan/Hy-MT3-1.8B-GGUF) · [llama.cpp](https://github.com/ggml-org/llama.cpp) · [RapidOcrNet](https://github.com/BobLd/RapidOcrNet) · [PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR) · [ECDICT](https://github.com/skywind3000/ECDICT)
