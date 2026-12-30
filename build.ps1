param([string]$Dotnet = 'dotnet')

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$assets = Join-Path $PSScriptRoot '.assets'
$stage = Join-Path $assets 'publish-shiyi'
$dist = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force -Path $assets, $stage, $dist | Out-Null

function Get-VerifiedAsset([string]$Url, [string]$Name, [string]$Sha256) {
    $file = Join-Path $assets $Name
    if (!(Test-Path -LiteralPath $file) -or (Get-FileHash -LiteralPath $file).Hash -ne $Sha256) {
        $pending = "$file.download"
        & curl.exe --fail --location --silent --show-error --retry 2 --output $pending $Url
        if ($LASTEXITCODE -ne 0 -or (Get-FileHash -LiteralPath $pending).Hash -ne $Sha256) {
            throw "Asset download or SHA-256 verification failed: $Name"
        }
        Move-Item -LiteralPath $pending -Destination $file -Force
    }
    return $file
}

function Expand-Asset([string]$File, [string]$Directory) {
    New-Item -ItemType Directory -Force -Path $Directory | Out-Null
    & tar.exe -xf $File -C $Directory
    if ($LASTEXITCODE -ne 0) { throw "Could not extract $File" }
}

$llamaVersion = 'b12676'
$engineArchive = Get-VerifiedAsset "https://github.com/ggml-org/llama.cpp/releases/download/$llamaVersion/llama-$llamaVersion-bin-win-cpu-x64.zip" "$llamaVersion-cpu.zip" 'fdf78a3924fe92ccfb24af58544a6dccbc1feeb0587e77fca9ec3bef6737086c'
$engineLicense = Get-VerifiedAsset "https://raw.githubusercontent.com/ggml-org/llama.cpp/$llamaVersion/LICENSE" 'llama-LICENSE.txt' '94f29bbed6a22c35b992c5c6ebf0e7c92f13b836b90f36f461c9cf2f0f1d010d'
$engine = Join-Path $assets 'engine'
Expand-Asset $engineArchive $engine
$vulkanArchive = Get-VerifiedAsset "https://github.com/ggml-org/llama.cpp/releases/download/$llamaVersion/llama-$llamaVersion-bin-win-vulkan-x64.zip" "$llamaVersion-vulkan.zip" '4a0732dd3b68ea1d7346fde885253a315c0c5eb7279da897d936892e0f709108'
$vulkanEngine = Join-Path $assets 'engine-vulkan'
Expand-Asset $vulkanArchive $vulkanEngine

$nsisArchive = Get-VerifiedAsset 'https://downloads.sourceforge.net/project/nsis/NSIS%203/3.13/nsis-3.13.zip' 'nsis.zip' 'ba63dffc4410ee89193e1cb5a41989991bd77c61068da17e3156d136b7b0b3d8'
$nsis = Join-Path $assets 'nsis'
Expand-Asset $nsisArchive $nsis

$ocrRepository = 'https://www.modelscope.cn/models/RapidAI/RapidOCR/resolve/v3.10.0'
$ocrDetector = Get-VerifiedAsset "$ocrRepository/onnx/PP-OCRv6/det/PP-OCRv6_det_small.onnx" 'PP-OCRv6_det_small.onnx' '090f04abcd9d9a7498bc4ebf677e4cb9bdce1fe4197ddb7e529f1ef44e1ff94f'
$ocrRecognizer = Get-VerifiedAsset "$ocrRepository/onnx/PP-OCRv6/rec/PP-OCRv6_rec_small.onnx" 'PP-OCRv6_rec_small.onnx' '6f327246b50388f3c176ae304bd95767ea6dc0c9ae92153ef8cbe210b3c14884'
$ocrDictionary = Get-VerifiedAsset "$ocrRepository/paddle/PP-OCRv6/rec/PP-OCRv6_rec_small/ppocrv6_dict.txt" 'ppocrv6_dict.txt' 'b5f2bfe2bdd9448429e3e82b51c789775d9b42f2403d082b00662eb77e401c5d'
$ocrLicense = Get-VerifiedAsset 'https://raw.githubusercontent.com/PaddlePaddle/PaddleOCR/v3.8.0/LICENSE' 'PaddleOCR-LICENSE.txt' '3840c5c0c61c294264d2dd77b8777be6ddd90121ef4e0e64abcd22edea581d6e'
$ocrNotice = Get-VerifiedAsset 'https://raw.githubusercontent.com/BobLd/RapidOcrNet/708cae2fcb88720e1d891a81b5ee3e8b2bcc139e/NOTICE.txt' 'RapidOcrNet-NOTICE.txt' 'fe492bb607c388e448b9fd64fea0c115d6b4511632aecef7f0d35f519e64d590'

# Extract app-local x64 CRT files from Microsoft's pinned redistributable without installing it globally.
$crtBundle = Get-VerifiedAsset 'https://download.visualstudio.microsoft.com/download/pr/78d061c5-9ef3-42ab-98ed-3309d1095dc4/9C02C9ED120F671B900E6B9471D890E3B2414117A7E53F4AE2E855466FA2B7C9/VC_redist.x64.exe' 'vc-redist.x64.exe' '9c02c9ed120f671b900e6b9471d890e3b2414117a7e53f4ae2e855466fa2b7c9'
$crtFiles = Join-Path $assets 'crt'
New-Item -ItemType Directory -Force -Path $crtFiles | Out-Null
$bundleBytes = [IO.File]::ReadAllBytes($crtBundle)
$cabOffset = 629952
$cabLength = [BitConverter]::ToInt32($bundleBytes, $cabOffset + 8)
$attachedCab = Join-Path $crtFiles 'attached.cab'
$cabStream = [IO.File]::Create($attachedCab)
try { $cabStream.Write($bundleBytes, $cabOffset, $cabLength) }
finally { $cabStream.Dispose() }
Expand-Asset $attachedCab $crtFiles
Expand-Asset (Join-Path $crtFiles 'a4') $crtFiles

$project = Join-Path $PSScriptRoot 'src/Shiyi/Shiyi.csproj'
& $Dotnet publish $project -c Release -r win-x64 --self-contained true -o $stage -p:DebugType=None -p:DebugSymbols=false
if ($LASTEXITCODE -ne 0) { throw 'The WPF application did not publish.' }

# ONNX Runtime loads in the desktop process, independently of the llama-server runtime.
foreach ($name in @('msvcp140.dll', 'msvcp140_1.dll', 'vcruntime140.dll', 'vcruntime140_1.dll')) {
    Copy-Item -LiteralPath (Join-Path $crtFiles "${name}_amd64") -Destination (Join-Path $stage $name)
}

$dictionaryRepo = 'https://raw.githubusercontent.com/skywind3000/ECDICT/39cfb9672c0906b63569e0453c2e6abfb9ab182a'
$dictionaryCsv = Get-VerifiedAsset "$dictionaryRepo/ecdict.csv" 'ecdict.csv' 'd1ecbdf9ee2b920afb6f430ca6b6bb9f559588cf0dff86e04bd255f9390843cc'
$dictionaryLicense = Get-VerifiedAsset "$dictionaryRepo/LICENSE" 'ECDICT-LICENSE' 'f8552dd246f61a4e064569eae6194a01c6b3d63b03bf27c6ca863593c549ed0f'
Copy-Item -LiteralPath $dictionaryLicense -Destination $stage
& python (Join-Path $PSScriptRoot 'build/build-dictionary.py') $dictionaryCsv (Join-Path $stage 'ECDICT.zip')
if ($LASTEXITCODE -ne 0) { throw 'The English dictionary could not be built.' }

$ocrTarget = Join-Path $stage 'models/v6'
New-Item -ItemType Directory -Force -Path $ocrTarget | Out-Null
Copy-Item -LiteralPath $ocrDetector, $ocrRecognizer, $ocrDictionary, $ocrLicense, $ocrNotice -Destination $ocrTarget
$packageRoot = & $Dotnet msbuild $project '-getProperty:NuGetPackageRoot'
if ($LASTEXITCODE -ne 0) { throw 'NuGet package directory could not be located.' }
$ocrLicenses = @{
    'ONNXRuntime-LICENSE.txt' = 'microsoft.ml.onnxruntime/1.29.0/LICENSE'
    'ONNXRuntime-NOTICES.txt' = 'microsoft.ml.onnxruntime/1.29.0/ThirdPartyNotices.txt'
    'SkiaSharp-LICENSE.txt' = 'skiasharp.nativeassets.win32/3.119.1/LICENSE.txt'
    'SkiaSharp-NOTICES.txt' = 'skiasharp.nativeassets.win32/3.119.1/THIRD-PARTY-NOTICES.txt'
    'Clipper2-LICENSE.txt' = 'clipper2/2.0.0/License.txt'
}
foreach ($name in $ocrLicenses.Keys) {
    Copy-Item -LiteralPath (Join-Path $packageRoot $ocrLicenses[$name]) -Destination (Join-Path $ocrTarget $name)
}

$engineTarget = Join-Path $stage 'Engine'
$vulkanTarget = Join-Path $engineTarget 'Vulkan'
$engineFiles = @('llama-server.exe', 'llama-server-impl.dll', 'llama-common.dll', 'llama.dll', 'mtmd.dll',
    'ggml.dll', 'ggml-base.dll', 'libomp.dll', 'LICENSE-LLVM-OpenMP')
function Copy-Engine([string]$Source, [string]$Target) {
    New-Item -ItemType Directory -Force -Path $Target | Out-Null
    foreach ($name in $engineFiles) { Copy-Item -LiteralPath (Join-Path $Source $name) -Destination $Target }
    Get-ChildItem -Path (Join-Path $Source 'ggml-cpu-*.dll') -File | Copy-Item -Destination $Target
    foreach ($name in @('msvcp140.dll', 'vcruntime140.dll', 'vcruntime140_1.dll')) {
        Copy-Item -LiteralPath (Join-Path $crtFiles "${name}_amd64") -Destination (Join-Path $Target $name)
    }
    Copy-Item -LiteralPath $engineLicense -Destination $Target
}
Copy-Engine $engine $engineTarget
Copy-Engine $vulkanEngine $vulkanTarget
Copy-Item -LiteralPath (Join-Path $vulkanEngine 'ggml-vulkan.dll') -Destination $vulkanTarget

$dotnetFolder = Split-Path -Parent (Get-Command $Dotnet).Source
foreach ($name in @('LICENSE.txt', 'ThirdPartyNotices.txt')) {
    $notice = Join-Path $dotnetFolder $name
    if (Test-Path -LiteralPath $notice) { Copy-Item -LiteralPath $notice -Destination $stage }
}

$browserExtension = Join-Path $PSScriptRoot 'src/BrowserExtension'
$extensionTarget = Join-Path $stage 'BrowserExtension'
New-Item -ItemType Directory -Force -Path $extensionTarget | Out-Null
foreach ($name in 'manifest.json', 'background.js', 'panel.js', 'icon.png', 'icon16.png', 'icon32.png') {
    Copy-Item -LiteralPath (Join-Path $browserExtension $name) -Destination $extensionTarget
}
Copy-Item -LiteralPath (Join-Path $browserExtension '_locales') -Destination $extensionTarget -Recurse -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LICENSE') -Destination (Join-Path $stage 'Shiyi-LICENSE.txt')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LICENSE') -Destination $extensionTarget
$extensionZip = Join-Path $dist 'Shiyi-BrowserExtension.zip'
Compress-Archive -Path (Join-Path $extensionTarget '*') -DestinationPath $extensionZip -Force
& python (Join-Path $PSScriptRoot 'build/build-store-extension.py')
if ($LASTEXITCODE -ne 0) { throw 'The Chrome Web Store extension could not be built.' }

$installer = Join-Path $dist 'Shiyi-Setup-x64.exe'
$compiler = Join-Path $nsis 'nsis-3.13/makensis.exe'
Push-Location (Join-Path $PSScriptRoot 'build')
try {
    & $compiler '/V2' '/INPUTCHARSET' 'UTF8' "/DSTAGE=$stage" "/DOUTPUT=$installer" 'Installer.nsi'
    if ($LASTEXITCODE -ne 0) { throw 'NSIS could not build the installer.' }
}
finally { Pop-Location }
Get-Item -LiteralPath $installer
