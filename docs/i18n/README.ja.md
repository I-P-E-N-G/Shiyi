<p align="center"><img src="../../src/BrowserExtension/icon.png" width="72" alt="Shiyi"></p>
<h1 align="center">Shiyi</h1>

[简体中文](../../README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · **日本語** · [한국어](README.ko.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Español](README.es.md)

Windows で選択したテキスト、スクリーンショット、入力文、ウェブページを翻訳できます。モデルの取得後はローカルで翻訳でき、クラウドの API キーは不要です。

**[Windows x64 インストーラー](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-Setup-x64.exe)** &nbsp; · &nbsp; **[Chrome に追加](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg)** · **[Chrome / Edge ZIP](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-BrowserExtension.zip)** &nbsp; · &nbsp; **[チェックサム](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/SHA256SUMS.txt)** · [リリース一覧](https://github.com/I-P-E-N-G/Shiyi/releases)

> **推奨動作環境**
>
> Windows 10 / 11（x64）、6 コア以上の CPU、16 GB 以上のメモリ、SSD に 3 GB の空き容量。Windows 10 Enterprise LTSC 21H2 でローカル翻訳の動作を確認しました。
>
> **VRAM を 4 GB 以上搭載した Vulkan 対応の専用 GPU を推奨します。** 長文やウェブページ全体の翻訳では、通常、CPU だけで処理するよりも高速です。専用 GPU がなくても CPU で翻訳できます。

![Shiyi 設定 · 表示言語](../images/settings-ja.png)

## インストールと言語の切り替え

1. `Shiyi-Setup-x64.exe` を実行します。更新前にトレイから Shiyi を終了し、既存のモデルを使うには同じフォルダーを選びます。
2. 初回起動時に ModelScope から Hy-MT3 モデル（**約 1.35 GB**）を取得します。中断後の再開と SHA-256 検証に対応しています。起動後はタスクトレイに常駐します。
3. トレイのアイコンをクリックし、**一般 → 表示言語** を選びます。変更はすぐに反映され、保存されます。**翻訳先の言語** は別に選択できます。初期設定では Windows の言語が使われ、拡張機能はブラウザの言語に従います。
4. `Ctrl+Alt+T` で入力欄を開き、左に `The train leaves at noon.` と入力します。日本語を選び `Ctrl+Enter` を押すと、右に訳文が表示されます。

## 使い方

| 機能 | 操作 |
| --- | --- |
| 選択翻訳 | 文字を選択し、マウスの右ボタンを 350 ミリ秒長押しします。ボタンと時間は変更できます。英単語を中国語に訳すときは辞書の語義を表示できます。 |
| テキスト翻訳 | `Ctrl+Alt+T` で開き、`Ctrl+Enter` で翻訳します。中央の矢印で入れ替え、右上でコピー、`Esc` で閉じます。キーが使用中ならトレイから開けます。 |
| スクリーン翻訳 | `Ctrl+Alt+X` を押して範囲をドラッグします。`Esc` でキャンセルできます。キーと重ね表示は設定で変更できます。韓国語への翻訳は可能ですが、現在の OCR はハングルを認識できません。 |
| ウェブ翻訳 | 拡張機能のアイコンまたは右クリックメニューから起動します。フローティングボタンで言語、対訳表示、原文表示を選べます。 |

![Shiyi · テキスト翻訳](../images/input.png)

## ブラウザ拡張機能の導入

Windows 版のShiyi **v1.8.1 以降**を起動し、モデルのダウンロードが完了するまで待ちます。以下のいずれかの方法を選んでください。ストア版に切り替える場合は、先に手動で読み込んだ拡張機能を無効にしてください。

### Chrome ウェブストア（推奨）

Chrome で [Shiyi のストアページ](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg) を開き、［Chrome に追加］をクリックして［拡張機能を追加］で確定します。デベロッパー モードは不要です。

### オフラインでインストール（Chrome / Edge）

1. `Shiyi-BrowserExtension.zip` を固定のフォルダーに展開します。インストール先の `App\BrowserExtension` も利用できます。
2. `chrome://extensions` または `edge://extensions` を開き、デベロッパーモードを有効にします。「パッケージ化されていない拡張機能を読み込む」で `manifest.json` が直下にあるフォルダーを選びます。
3. 更新時は同じフォルダーに上書きし、管理画面で拡張機能を再読み込みしてからページを更新します。

### 拡張機能の使い方

1. アイコンを固定し、通常の HTTP または HTTPS ページでクリックします。「対訳表示」を有効にすると、段落の下に訳文が表示されます。ブラウザの内部ページには対応していません。
2. 「自動翻訳」は初期状態でオフです。アクセスを許可すると、新しいページや切り替え先のタブを翻訳します。「このサイトを常に翻訳」「このサイトを翻訳しない」は全体設定より優先されます。「全体設定に従う」で解除します。サブドメインは個別に扱います。

![ウェブ翻訳 · ブラウザ拡張機能](../images/web.png)

## プライバシー、性能とトラブル対処

- 翻訳と OCR は PC 上で動作します。拡張機能はネイティブメッセージで本文をアプリに送ります。文脈を利用する場合はタイトルと前後の文も含みます。機密情報を扱うサイトは自動翻訳から除外できます。
- 「モデルと性能」で自動、CPU、GPU を選べます。GPU に問題がある場合は CPU を選びます。休止後は次の翻訳時にモデルを読み込み直します。
- 未接続の場合はアプリの起動とモデルの取得を確認し、拡張機能を再読み込みします。接続用ホストがない場合は再インストールしてください。設定は `%LOCALAPPDATA%\Shiyi\settings.json`、モデルはインストール先の `Model` にあります。

## ソースからビルド

Windows x64、.NET 10 SDK、Python 3、Git、PowerShell、curl.exe、tar.exe を用意します。初回は依存ファイルの取得と検証にネット接続が必要です。リポジトリのルートで以下を実行すると `dist` に出力されます。

```powershell
git clone https://github.com/I-P-E-N-G/Shiyi.git
Set-Location Shiyi
.\build.ps1
```

## ライセンスと構成要素

Shiyi のソースコードには [MIT ライセンス](../../LICENSE) が適用されます。モデル、辞書、OCR、推論エンジン、ランタイムにはそれぞれのライセンスが適用されます。

[Hy-MT3](https://modelscope.cn/models/Tencent-Hunyuan/Hy-MT3-1.8B-GGUF) · [llama.cpp](https://github.com/ggml-org/llama.cpp) · [RapidOcrNet](https://github.com/BobLd/RapidOcrNet) · [PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR) · [ECDICT](https://github.com/skywind3000/ECDICT)
