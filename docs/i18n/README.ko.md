<p align="center"><img src="../../src/BrowserExtension/icon.png" width="72" alt="Shiyi"></p>
<h1 align="center">Shiyi</h1>

[简体中文](../../README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [日本語](README.ja.md) · **한국어** · [Français](README.fr.md) · [Deutsch](README.de.md) · [Español](README.es.md)

Windows에서 선택한 텍스트, 화면 캡처, 직접 입력한 문장과 웹페이지를 번역합니다. 모델을 내려받은 뒤에는 클라우드 API 키 없이 PC에서 번역할 수 있습니다.

**[Windows x64 설치 파일](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-Setup-x64.exe)** &nbsp; · &nbsp; **[Chrome에 추가](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg)** · **[Chrome / Edge ZIP](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-BrowserExtension.zip)** &nbsp; · &nbsp; **[체크섬](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/SHA256SUMS.txt)** · [전체 릴리스](https://github.com/I-P-E-N-G/Shiyi/releases)

> **권장 PC 사양**
>
> Windows 10 또는 11(x64), 6코어 이상 CPU, 16 GB 이상의 RAM, SSD 여유 공간 3 GB. Windows 10 Enterprise LTSC 21H2에서 로컬 번역이 정상적으로 작동하는 것을 확인했습니다.
>
> **Vulkan을 지원하고 VRAM이 4 GB 이상인 외장 그래픽 카드를 권장합니다.** 긴 글이나 웹페이지 전체를 번역할 때 일반적으로 CPU만 사용할 때보다 빠릅니다. 외장 그래픽 카드 없이도 CPU로 번역할 수 있습니다.

![Shiyi 설정 · 표시 언어](../images/settings-ko.png)

## 설치 및 언어 변경

1. `Shiyi-Setup-x64.exe`를 실행합니다. 업데이트하기 전에 트레이에서 Shiyi를 종료하세요. 같은 설치 폴더를 선택하면 기존 모델을 사용할 수 있습니다.
2. 처음 실행하면 ModelScope에서 **약 1.35 GB** 크기의 Hy-MT3 모델을 다운로드합니다. 이어받기와 SHA-256 검증을 지원합니다. 실행 후 트레이에 아이콘이 표시됩니다.
3. 트레이 아이콘을 클릭하고 **일반 → 표시 언어**를 선택합니다. 변경 사항은 즉시 적용되고 저장됩니다. **번역 언어**는 별도로 지정합니다. 초기 표시 언어는 Windows를 따르고 확장 프로그램은 브라우저 언어를 따릅니다.
4. `Ctrl+Alt+T`를 누르고 왼쪽에 `The train leaves at noon.`을 입력합니다. 한국어를 선택한 다음 `Ctrl+Enter`를 누르면 오른쪽에 번역이 표시됩니다.

## 사용 방법

| 기능 | 사용법 |
| --- | --- |
| 선택 번역 | 텍스트를 선택하고 마우스 오른쪽 버튼을 350밀리초 동안 누릅니다. 버튼과 시간을 바꿀 수 있습니다. 영어 단어를 중국어로 번역할 때 사전 뜻을 먼저 볼 수 있습니다. |
| 텍스트 번역 | `Ctrl+Alt+T`로 열고 `Ctrl+Enter`로 번역합니다. 가운데 화살표로 양쪽을 바꾸고 오른쪽 위에서 복사합니다. `Esc`로 닫습니다. 단축키 충돌 시 트레이에서 열 수 있습니다. |
| 화면 번역 | `Ctrl+Alt+X`를 누르고 영역을 드래그합니다. `Esc`로 취소합니다. 단축키와 오버레이를 변경할 수 있습니다. 한국어로 번역할 수 있지만 현재 OCR은 캡처된 한글을 인식하지 못합니다. |
| 웹페이지 번역 | 확장 프로그램 아이콘이나 우클릭 메뉴에서 실행합니다. 플로팅 버튼으로 언어 선택, 이중 언어 읽기, 원문 보기가 가능합니다. |

![Shiyi · 텍스트 번역](../images/input.png)

## 브라우저 확장 프로그램 설치

**Windows용 Shiyi v1.8.1 이상**을 실행하고 모델 다운로드가 끝날 때까지 기다리세요. 아래 방법 중 하나만 선택하세요. 스토어 버전으로 전환할 때는 직접 설치한 확장 프로그램을 먼저 사용 중지하세요.

### Chrome 웹 스토어(권장)

Chrome에서 [Shiyi 스토어 페이지](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg)를 열고 **Chrome에 추가**를 누른 다음 **확장 프로그램 추가**를 선택하세요. 개발자 모드를 켤 필요가 없습니다.

### 오프라인 설치(Chrome / Edge)

1. `Shiyi-BrowserExtension.zip`을 고정된 폴더에 풉니다. 설치 폴더의 `App\BrowserExtension`을 사용해도 됩니다.
2. `chrome://extensions` 또는 `edge://extensions`에서 개발자 모드를 켭니다. 압축해제된 확장 프로그램 로드를 선택하고 `manifest.json`이 바로 들어 있는 폴더를 엽니다.
3. 업데이트할 때는 같은 폴더에 덮어쓴 후 관리 페이지에서 확장 프로그램을 다시 로드하고 웹페이지를 새로고침합니다.

### 확장 프로그램 사용하기

1. 아이콘을 고정하고 일반 HTTP 또는 HTTPS 페이지에서 클릭하세요. ‘이중 언어 읽기’를 켜면 문단 아래에 번역이 표시됩니다. 브라우저 내부 페이지에서는 작동하지 않습니다.
2. ‘자동 번역’의 기본값은 꺼짐입니다. 권한을 허용하면 새 페이지와 전환한 탭이 번역됩니다. ‘이 사이트 항상 번역’ 및 ‘이 사이트 번역 안 함’이 우선 적용됩니다. ‘전역 설정 따르기’로 예외를 해제합니다. 하위 도메인은 개별 적용됩니다.

![웹페이지 번역 · 브라우저 확장 프로그램](../images/web.png)

## 개인정보, 성능 및 문제 해결

- 번역과 OCR은 PC에서 실행됩니다. 확장 프로그램은 네이티브 메시지로 페이지 텍스트를 앱에 전달하며 문맥 활용을 켜면 제목과 주변 텍스트도 함께 전달합니다. 민감한 사이트를 자동 번역에서 제외할 수 있습니다.
- ‘모델 및 성능’에서 자동, CPU 또는 GPU를 선택합니다. GPU 호환성 문제가 있으면 CPU를 선택하세요. 절전 후 첫 번역 시 모델을 다시 불러옵니다.
- 연결되지 않으면 프로그램 실행과 모델 준비 상태를 확인하고 확장 프로그램을 다시 로드하세요. 호스트가 없으면 설치 파일을 다시 실행합니다. 설정은 `%LOCALAPPDATA%\Shiyi\settings.json`에, 모델은 설치 경로의 `Model` 폴더에 저장됩니다.

## 소스 빌드

Windows x64에서 .NET 10 SDK, Python 3, Git, PowerShell, curl.exe 및 tar.exe를 준비하세요. 처음에는 종속 항목을 다운로드하고 검증할 인터넷 연결이 필요합니다. 저장소 루트에서 아래 명령을 실행하면 `dist`에 결과물이 생성됩니다.

```powershell
git clone https://github.com/I-P-E-N-G/Shiyi.git
Set-Location Shiyi
.\build.ps1
```

## 라이선스 및 구성 요소

Shiyi 소스 코드는 [MIT 라이선스](../../LICENSE)로 제공됩니다. 모델, 사전, OCR, 추론 엔진 및 런타임에는 각각 고유한 라이선스가 적용됩니다.

[Hy-MT3](https://modelscope.cn/models/Tencent-Hunyuan/Hy-MT3-1.8B-GGUF) · [llama.cpp](https://github.com/ggml-org/llama.cpp) · [RapidOcrNet](https://github.com/BobLd/RapidOcrNet) · [PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR) · [ECDICT](https://github.com/skywind3000/ECDICT)
