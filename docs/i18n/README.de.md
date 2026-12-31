<p align="center"><img src="../../src/BrowserExtension/icon.png" width="72" alt="Shiyi"></p>
<h1 align="center">Shiyi</h1>

[简体中文](../../README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Français](README.fr.md) · **Deutsch** · [Español](README.es.md)

Übersetzen Sie markierten Text, Bildschirmfotos, eigene Eingaben und Webseiten unter Windows. Nach dem Modelldownload arbeitet Shiyi lokal auf Ihrem PC. Ein Cloud-API-Schlüssel ist nicht erforderlich.

**[Windows x64 installieren](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-Setup-x64.exe)** &nbsp; · &nbsp; **[Zu Chrome hinzufügen](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg)** · **[Chrome / Edge ZIP](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-BrowserExtension.zip)** &nbsp; · &nbsp; **[Prüfsummen](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/SHA256SUMS.txt)** · [Alle Versionen](https://github.com/I-P-E-N-G/Shiyi/releases)

> **Empfohlene Systemausstattung**
>
> Windows 10 oder 11 (x64), ein Prozessor mit mindestens 6 Kernen, mindestens 16 GB RAM und 3 GB freier Speicherplatz auf einer SSD. Wir haben die lokale Übersetzung unter Windows 10 Enterprise LTSC 21H2 getestet.
>
> **Wir empfehlen eine dedizierte Grafikkarte mit Vulkan-Unterstützung und mindestens 4 GB Grafikspeicher.** Damit lassen sich lange Texte und ganze Webseiten meist schneller übersetzen als mit der CPU allein. Shiyi funktioniert auch ohne dedizierte Grafikkarte.

![Shiyi-Einstellungen · Anzeigesprache](../images/settings-de.png)

## Installation und Sprachwahl

1. Starten Sie `Shiyi-Setup-x64.exe`. Beenden Sie Shiyi vor einem Update über den Infobereich und wählen Sie denselben Ordner, damit das vorhandene Modell weiterverwendet wird.
2. Beim ersten Start lädt Shiyi das Modell Hy-MT3 von ModelScope herunter (**ca. 1,35 GB**). Der Download kann fortgesetzt werden. Shiyi prüft die SHA-256-Summe und bleibt im Infobereich verfügbar.
3. Klicken Sie auf das Symbol und wählen Sie **Allgemein → Anzeigesprache**. Die Einstellung wird sofort angewendet und gespeichert. Die **Zielsprache** ist unabhängig davon. Anfangs richtet sich die App nach Windows, die Erweiterung nach dem Browser.
4. Öffnen Sie mit `Strg+Alt+T` die Eingabe. Geben Sie links `The train leaves at noon.` ein, wählen Sie Deutsch und drücken Sie `Strg+Enter`. Rechts erscheint die Übersetzung.

## Verwendung

| Funktion | Bedienung |
| --- | --- |
| Textauswahl | Text markieren und die rechte Maustaste 350 ms gedrückt halten. Taste und Dauer sind einstellbar. Für englische Wörter mit Zielsprache Chinesisch gibt es ein Wörterbuch. |
| Texteingabe | Mit `Strg+Alt+T` öffnen und mit `Strg+Enter` übersetzen. Die Pfeile tauschen die Seiten. Rechts können Sie kopieren. `Esc` schließt das Fenster. Bei einem Tastenkonflikt hilft das Menü im Infobereich. |
| Bildschirmfoto | `Strg+Alt+X` drücken und einen Bereich aufziehen. `Esc` bricht ab. Kürzel und Einblendung sind einstellbar. Koreanisch ist als Zielsprache verfügbar, die OCR erkennt jedoch keine koreanische Schrift. |
| Webseiten | Erweiterungssymbol oder Kontextmenü verwenden. In der schwebenden Leiste können Sie Sprachen wählen, beide Texte anzeigen oder das Original wiederherstellen. |

![Shiyi · Texteingabe](../images/input.png)

## Browsererweiterung installieren

Starten Sie **Shiyi für Windows ab Version 1.8.1** und warten Sie, bis das Modell heruntergeladen ist. Wählen Sie eine der beiden Methoden. Deaktivieren Sie vor dem Wechsel zur Store-Version die entpackte Erweiterung.

### Chrome Web Store (empfohlen)

Öffnen Sie [Shiyi im Chrome Web Store](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg) in Chrome. Klicken Sie auf **Hinzufügen** und bestätigen Sie mit **Erweiterung hinzufügen**. Der Entwicklermodus ist dafür nicht erforderlich.

### Offline-Installation (Chrome / Edge)

1. Entpacken Sie `Shiyi-BrowserExtension.zip` in einen festen Ordner oder verwenden Sie `App\BrowserExtension` im Installationsverzeichnis.
2. Öffnen Sie `chrome://extensions` oder `edge://extensions`. Aktivieren Sie den Entwicklermodus und wählen Sie „Entpackte Erweiterung laden“. Wählen Sie den Ordner, der direkt die Datei `manifest.json` enthält.
3. Ersetzen Sie bei Updates die Dateien im selben Ordner, laden Sie die Erweiterung neu und aktualisieren Sie die geöffneten Webseiten.

### Erweiterung verwenden

1. Heften Sie das Symbol an und klicken Sie auf einer normalen HTTP- oder HTTPS-Seite darauf. Die zweisprachige Ansicht stellt die Übersetzung unter den jeweiligen Absatz. Interne Browserseiten sind ausgenommen.
2. „Automatisch übersetzen“ ist anfangs aus. Erlauben Sie den Zugriff, um neue Seiten und aufgerufene Tabs zu übersetzen. „Diese Website immer übersetzen“ und „Diese Website nie übersetzen“ haben Vorrang. „Globale Einstellung“ löscht die Ausnahme. Subdomains werden getrennt behandelt.

![Webseiten · Browsererweiterung](../images/web.png)

## Datenschutz, Leistung und Fehlerbehebung

- Übersetzung und OCR laufen lokal. Die Erweiterung sendet Seitentext per Native Messaging an die App. Bei aktiviertem Seitenkontext kommen Titel und benachbarter Text hinzu. Sensible Seiten können Sie ausschließen.
- Unter Leistung stehen Auto, CPU und GPU zur Auswahl. Bei Grafikproblemen wählen Sie CPU. Nach dem Ruhezustand lädt Shiyi das Modell bei der nächsten Übersetzung erneut.
- Bei fehlender Verbindung prüfen Sie den Modellstatus, starten Sie Shiyi und laden Sie die Erweiterung neu. Fehlt der native Host, wiederholen Sie die Installation. Einstellungen liegen in `%LOCALAPPDATA%\Shiyi\settings.json`, das Modell im Unterordner `Model` der Installation.

## Aus dem Quellcode erstellen

Erforderlich sind Windows x64, das .NET 10 SDK, Python 3, Git, PowerShell, curl.exe und tar.exe. Beim ersten Build werden Abhängigkeiten heruntergeladen und geprüft. Führen Sie die Befehle im Stammverzeichnis des Repositorys aus. Die Ergebnisse liegen unter `dist`.

```powershell
git clone https://github.com/I-P-E-N-G/Shiyi.git
Set-Location Shiyi
.\build.ps1
```

## Lizenz und Komponenten

Der Shiyi-Quellcode steht unter der [MIT-Lizenz](../../LICENSE). Für Modell, Wörterbuch, OCR, Inferenz-Engine und Laufzeitumgebungen gelten die jeweiligen eigenen Lizenzen.

[Hy-MT3](https://modelscope.cn/models/Tencent-Hunyuan/Hy-MT3-1.8B-GGUF) · [llama.cpp](https://github.com/ggml-org/llama.cpp) · [RapidOcrNet](https://github.com/BobLd/RapidOcrNet) · [PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR) · [ECDICT](https://github.com/skywind3000/ECDICT)
