$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $compiler)) { $compiler = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
if (-not (Test-Path $compiler)) { throw 'Instale o .NET Framework Developer Pack para compilar.' }
$wpfDir = Join-Path (Split-Path -Parent $compiler) 'WPF'
$outDir = $env:RUNAS_BUILD_OUTPUT_DIR
if ([string]::IsNullOrWhiteSpace($outDir)) { $outDir = Join-Path $root 'dist' }
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$appExe = Join-Path $outDir 'Calculadora.exe'
$setupExe = Join-Path $outDir 'Instalador_Runas.exe'
$icon = Join-Path $root 'Calculadora.ico'
$source = Join-Path $root 'Calculadora.cs'
$version = $env:RUNAS_APP_VERSION
if ([string]::IsNullOrWhiteSpace($version)) { $version = '2.2.0' }
if ($version -notmatch '^\d+\.\d+\.\d+(\.\d+)?$') { throw 'A versão deve ter o formato 2.2.0 ou 2.2.0.123.' }
$githubRepository = $env:RUNAS_GITHUB_REPOSITORY
if ([string]::IsNullOrWhiteSpace($githubRepository)) { $githubRepository = '' }
elseif ($githubRepository -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$') { throw 'RUNAS_GITHUB_REPOSITORY deve conter dono/nome-do-repositorio.' }
$buildInfo = Join-Path $outDir 'AppBuildInfo.generated.cs'
$safeVersion = $version.Replace('\\', '\\\\').Replace('"', '\\"')
$safeRepository = $githubRepository.Replace('\\', '\\\\').Replace('"', '\\"')
@"
namespace Calculadora
{
    internal static class AppBuildInfo
    {
        internal const string CurrentVersion = "$safeVersion";
        internal const string GitHubRepository = "$safeRepository";
    }
}
"@ | Set-Content -LiteralPath $buildInfo -Encoding UTF8
$sourceFiles = @($source, (Join-Path $root 'FinanceToolsPage.cs'), (Join-Path $root 'UpdateManager.cs'), $buildInfo)
$appResources = @(
    "/resource:$(Join-Path $root 'runas_ambience.wav'),runas_ambience.wav",
    "/resource:$(Join-Path $root 'viking_shout.mp3'),viking_shout.mp3"
)
for ($i = 0; $i -lt 4; $i++) {
    $frame = Join-Path $root ("viking_{0}.png" -f $i)
    if (Test-Path -LiteralPath $frame) { $appResources += "/resource:$frame,viking_$i.png" }
}
& $compiler @('/nologo','/target:winexe',"/out:$appExe","/win32icon:$icon",'/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll','/reference:System.Runtime.Serialization.dll',"/reference:$(Join-Path $wpfDir 'PresentationCore.dll')","/reference:$(Join-Path $wpfDir 'WindowsBase.dll')") @appResources @sourceFiles
if ($LASTEXITCODE -ne 0) { throw 'Falha ao compilar a calculadora.' }
$payload = Join-Path $outDir 'payload.zip'
Compress-Archive -Force -Path $appExe,$icon -DestinationPath $payload
$installerSource = Join-Path $root 'Installer.cs'
$resources = "/resource:$payload,payload.zip"
& $compiler @('/nologo','/target:winexe',"/out:$setupExe","/win32icon:$icon",'/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll','/reference:System.IO.Compression.dll','/reference:System.IO.Compression.FileSystem.dll',$resources,$installerSource,$buildInfo)
if ($LASTEXITCODE -ne 0) { throw 'Falha ao compilar o instalador.' }
Remove-Item -LiteralPath $payload -Force
Write-Host "Concluído: $outDir"
