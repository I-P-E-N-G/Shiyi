<p align="center"><img src="../../src/BrowserExtension/icon.png" width="72" alt="Shiyi"></p>
<h1 align="center">Shiyi</h1>

[简体中文](../../README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · **Français** · [Deutsch](README.de.md) · [Español](README.es.md)

Traduisez une sélection, une capture, un texte saisi ou une page web sous Windows. Après le téléchargement du modèle, la traduction se fait sur votre PC sans clé API.

**[Installation Windows x64](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-Setup-x64.exe)** &nbsp; · &nbsp; **[Ajouter à Chrome](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg)** · **[Chrome / Edge ZIP](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-BrowserExtension.zip)** &nbsp; · &nbsp; **[Sommes de contrôle](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/SHA256SUMS.txt)** · [Toutes les versions](https://github.com/I-P-E-N-G/Shiyi/releases)

> **Configuration recommandée**
>
> Windows 10 ou 11 (x64), un processeur doté d’au moins 6 cœurs, 16 Go de mémoire vive ou plus et 3 Go d’espace libre sur un SSD. Nous avons testé la traduction locale sous Windows 10 Entreprise LTSC 21H2.
>
> **Nous recommandons une carte graphique dédiée compatible avec Vulkan et dotée d’au moins 4 Go de mémoire vidéo.** Elle accélère généralement la traduction des textes longs et des pages web entières. Shiyi fonctionne aussi avec le processeur seul.

![Paramètres de Shiyi · Langue de l’interface](../images/settings-fr.png)

## Installation et choix de la langue

1. Lancez `Shiyi-Setup-x64.exe`. Pour une mise à jour, quittez Shiyi depuis la zone de notification et conservez le même dossier pour réutiliser le modèle.
2. Au premier lancement, Shiyi télécharge le modèle Hy-MT3 depuis ModelScope (**environ 1,35 Go**). Le téléchargement peut reprendre après une interruption. Shiyi vérifie le SHA-256 et reste dans la zone de notification.
3. Cliquez sur l’icône puis ouvrez **Général → Langue de l’interface**. Le choix est immédiat et mémorisé. La **langue cible** se règle séparément. L’application reprend initialement la langue de Windows, l’extension celle du navigateur.
4. Appuyez sur `Ctrl+Alt+T`, saisissez `The train leaves at noon.` à gauche, choisissez le français et appuyez sur `Ctrl+Entrée`. La traduction s’affiche progressivement à droite.

## Utilisation

| Fonction | Mode d’emploi |
| --- | --- |
| Sélection | Sélectionnez du texte et maintenez le bouton droit pendant 350 ms. Le bouton et la durée sont réglables. Un dictionnaire est disponible pour les mots anglais traduits en chinois. |
| Traduction de texte | `Ctrl+Alt+T` ouvre la fenêtre et `Ctrl+Entrée` traduit. Les flèches inversent les deux côtés. Copiez à droite et fermez avec `Échap`. En cas de conflit, utilisez le menu de la zone de notification. |
| Capture d’écran | Appuyez sur `Ctrl+Alt+X` et tracez un rectangle. `Échap` annule. Le raccourci et la superposition sont réglables. Le coréen est disponible en sortie, mais la reconnaissance des captures en coréen n’est pas prise en charge. |
| Pages web | Cliquez sur l’extension ou utilisez le menu contextuel. Le panneau flottant permet de choisir les langues, de lire les deux versions ou de rétablir l’original. |

![Shiyi · Traduction de texte](../images/input.png)

## Installation de l’extension

Lancez **Shiyi pour Windows v1.8.1 ou version ultérieure** et attendez la fin du téléchargement du modèle. Choisissez une seule méthode. Si vous passez à la version du Chrome Web Store, désactivez d’abord l’extension chargée manuellement.

### Chrome Web Store (recommandé)

Dans Chrome, ouvrez la [fiche de Shiyi](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg), cliquez sur **Ajouter à Chrome**, puis confirmez avec **Ajouter l’extension**. Le mode développeur n’est pas nécessaire.

### Installation hors connexion (Chrome / Edge)

1. Décompressez `Shiyi-BrowserExtension.zip` dans un dossier permanent ou utilisez le dossier `App\BrowserExtension` de l’installation.
2. Ouvrez `chrome://extensions` ou `edge://extensions`, activez le mode développeur, choisissez de charger une extension non empaquetée et sélectionnez le dossier contenant directement `manifest.json`.
3. Pour mettre à jour, remplacez les fichiers dans le même dossier, rechargez l’extension puis actualisez les pages ouvertes.

### Utiliser l’extension

1. Épinglez l’icône et cliquez dessus sur une page HTTP ou HTTPS ordinaire. La lecture bilingue place chaque traduction sous le paragraphe d’origine. Les pages internes du navigateur sont exclues.
2. La traduction automatique est désactivée par défaut. Autorisez l’accès pour traduire les nouvelles pages et les onglets consultés. « Toujours traduire ce site » et « Ne jamais traduire ce site » priment sur le réglage global. « Réglage global » efface l’exception. Les sous-domaines sont distincts.

![Pages web · Extension du navigateur](../images/web.png)

## Confidentialité, performances et dépannage

- La traduction et la reconnaissance de texte se font sur le PC. L’extension transmet le texte à Shiyi par messagerie native. L’option de contexte ajoute le titre et le texte voisin. Vous pouvez exclure les sites sensibles.
- Sous Performances, choisissez Auto, CPU ou GPU. En cas d’incompatibilité graphique, choisissez CPU. Après une veille, le modèle se recharge à la prochaine traduction.
- En cas de déconnexion, vérifiez que Shiyi fonctionne et que le modèle est prêt. Rechargez l’extension. Si l’hôte manque, relancez le programme d’installation. Les réglages sont dans `%LOCALAPPDATA%\Shiyi\settings.json` et le modèle dans le sous-dossier `Model` de l’installation.

## Compilation à partir des sources

Utilisez Windows x64, le SDK .NET 10, Python 3, Git et PowerShell avec curl.exe et tar.exe. La première compilation télécharge et vérifie les dépendances. Exécutez les commandes ci-dessous à la racine du dépôt. Les fichiers sont créés dans `dist`.

```powershell
git clone https://github.com/I-P-E-N-G/Shiyi.git
Set-Location Shiyi
.\build.ps1
```

## Licence et composants

Le code source de Shiyi est publié sous [licence MIT](../../LICENSE). Le modèle, le dictionnaire, la reconnaissance de texte, le moteur d’inférence et les environnements d’exécution conservent leurs propres licences.

[Hy-MT3](https://modelscope.cn/models/Tencent-Hunyuan/Hy-MT3-1.8B-GGUF) · [llama.cpp](https://github.com/ggml-org/llama.cpp) · [RapidOcrNet](https://github.com/BobLd/RapidOcrNet) · [PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR) · [ECDICT](https://github.com/skywind3000/ECDICT)
