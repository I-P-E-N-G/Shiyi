<p align="center"><img src="../../src/BrowserExtension/icon.png" width="72" alt="Shiyi"></p>
<h1 align="center">Shiyi</h1>

[简体中文](../../README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · **Español**

Traduce texto seleccionado, capturas, frases escritas y páginas web en Windows. Una vez descargado el modelo, la traducción se ejecuta en tu PC sin claves de API en la nube.

**[Instalador Windows x64](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-Setup-x64.exe)** &nbsp; · &nbsp; **[Añadir a Chrome](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg)** · **[Chrome / Edge ZIP](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/Shiyi-BrowserExtension.zip)** &nbsp; · &nbsp; **[Sumas de verificación](https://github.com/I-P-E-N-G/Shiyi/releases/latest/download/SHA256SUMS.txt)** · [Todas las versiones](https://github.com/I-P-E-N-G/Shiyi/releases)

> **Configuración recomendada**
>
> Windows 10 u 11 (x64), procesador de al menos 6 núcleos, 16 GB de RAM o más y 3 GB libres en una unidad SSD. Probamos la traducción local en Windows 10 Enterprise LTSC 21H2.
>
> **Recomendamos una tarjeta gráfica dedicada compatible con Vulkan y con al menos 4 GB de memoria de vídeo.** Suele acelerar la traducción de textos largos y páginas web completas. También puedes usar Shiyi solo con la CPU.

![Configuración de Shiyi · Idioma de la interfaz](../images/settings-es.png)

## Instalación e idioma

1. Ejecuta `Shiyi-Setup-x64.exe`. Para actualizar, cierra Shiyi desde la bandeja del sistema y usa la misma carpeta para conservar el modelo.
2. En el primer inicio se descarga el modelo Hy-MT3 de ModelScope (**unos 1,35 GB**). La descarga se puede reanudar y se verifica mediante SHA-256. Shiyi permanece en la bandeja del sistema.
3. Pulsa el icono y elige **General → Idioma de la interfaz**. El cambio se aplica y se guarda al instante. El **idioma de destino** se configura por separado. El idioma inicial de la aplicación depende de Windows y el de la extensión depende del navegador.
4. Pulsa `Ctrl+Alt+T`, escribe `The train leaves at noon.` a la izquierda, selecciona español y pulsa `Ctrl+Enter`. La traducción aparece a la derecha.

## Uso diario

| Función | Instrucciones |
| --- | --- |
| Selección | Selecciona texto y mantén pulsado el botón derecho durante 350 ms. Puedes cambiar el botón y la duración. Al traducir palabras del inglés al chino se puede mostrar el diccionario. |
| Traducir texto | Abre con `Ctrl+Alt+T` y traduce con `Ctrl+Enter`. Las flechas intercambian ambos lados. Copia desde la derecha y cierra con `Esc`. Si el atajo está ocupado, usa la bandeja del sistema. |
| Captura | Pulsa `Ctrl+Alt+X` y arrastra para seleccionar una zona. `Esc` cancela. El atajo y la superposición se pueden configurar. Se puede traducir al coreano, pero el OCR actual no reconoce texto coreano en capturas. |
| Páginas web | Usa el icono de la extensión o el menú contextual de la página. El botón flotante permite elegir idiomas, leer ambas versiones o recuperar el original. |

![Shiyi · Traducir texto](../images/input.png)

## Instalar la extensión

Abre **Shiyi para Windows v1.8.1 o posterior** y espera a que se descargue el modelo. Elige un solo método. Si cambias a la versión de la tienda, desactiva primero la extensión descomprimida.

### Chrome Web Store (recomendado)

En Chrome, abre [Shiyi en Chrome Web Store](https://chromewebstore.google.com/detail/shiyi-%C2%B7-local-translation/bgnhmnkojhmkpocgnphpaoimhpimhacg), pulsa **Añadir a Chrome** y confirma con **Añadir extensión**. No necesitas activar el modo de desarrollador.

### Instalación sin conexión (Chrome / Edge)

1. Extrae `Shiyi-BrowserExtension.zip` en una carpeta permanente o usa la carpeta `App\BrowserExtension` de la instalación.
2. Abre `chrome://extensions` o `edge://extensions`. Activa el modo de desarrollador y pulsa «Cargar descomprimida». Selecciona la carpeta que contiene directamente `manifest.json`.
3. Para actualizar, reemplaza los archivos en la misma carpeta, recarga la extensión desde el administrador y actualiza las páginas abiertas.

### Uso de la extensión

1. Fija el icono y púlsalo en una página HTTP o HTTPS normal. «Lectura bilingüe» muestra la traducción debajo de cada párrafo original. Las páginas internas del navegador no admiten la extensión.
2. «Traducción automática» está desactivada de inicio. Concede acceso para traducir nuevas páginas y pestañas al visitarlas. «Traducir siempre este sitio» y «No traducir nunca este sitio» tienen prioridad. «Usar ajuste global» elimina la excepción. Cada subdominio tiene sus propias reglas.

![Páginas web · Extensión del navegador](../images/web.png)

## Privacidad, rendimiento y solución de problemas

- La traducción y el OCR se ejecutan en el PC. La extensión envía el texto de la página a la aplicación mediante mensajería nativa. El contexto añade el título y los textos cercanos. Puedes excluir sitios sensibles de la traducción automática.
- En Rendimiento puedes elegir Auto, CPU o GPU. Usa CPU si hay problemas con la tarjeta gráfica. Tras el reposo, el modelo vuelve a cargarse en la siguiente traducción.
- Si no hay conexión, comprueba que Shiyi está abierto y el modelo está listo. Recarga la extensión. Si falta el componente nativo, ejecuta el instalador de nuevo. Los ajustes están en `%LOCALAPPDATA%\Shiyi\settings.json` y el modelo en la subcarpeta `Model` de la instalación.

## Compilar desde el código fuente

Usa Windows x64, el SDK de .NET 10, Python 3, Git y PowerShell con curl.exe y tar.exe. La primera compilación descarga y verifica las dependencias. Ejecuta los siguientes comandos en la raíz del repositorio. Los resultados se guardan en `dist`.

```powershell
git clone https://github.com/I-P-E-N-G/Shiyi.git
Set-Location Shiyi
.\build.ps1
```

## Licencia y componentes

El código fuente de Shiyi se distribuye con la [licencia MIT](../../LICENSE). El modelo, el diccionario, el OCR, el motor de inferencia y los entornos de ejecución conservan sus propias licencias.

[Hy-MT3](https://modelscope.cn/models/Tencent-Hunyuan/Hy-MT3-1.8B-GGUF) · [llama.cpp](https://github.com/ggml-org/llama.cpp) · [RapidOcrNet](https://github.com/BobLd/RapidOcrNet) · [PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR) · [ECDICT](https://github.com/skywind3000/ECDICT)
