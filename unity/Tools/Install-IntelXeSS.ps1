[CmdletBinding()]
param([string]$ArchivePath)

$ErrorActionPreference = 'Stop'
if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
    throw 'Intel XeSS in Numerion requires Windows x64 and Direct3D 12.'
}

$project = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$plugins = Join-Path $project 'Assets/Plugins'
$destination = Join-Path $plugins 'XeSS'
$release = 'https://github.com/GameTechDev/XeSSUnityPlugin/releases/download/v2.0.5/XeSS_Unity_Plugin_v2.0.5.zip'
$archiveHash = 'E6E3437D65891BEEB2A4E95D356EB48185AAC8399A3C6983B15B26F9ABA70C3A'
$pluginHash = '1F39A2E74BAE30A110BB5ED9B5F66C9343BC65409B313C42E486AE36A703F4E3'
$sdkHash = '23B3EBC802185F537423965C2EE9C8AD8ADB5D137B004CE027A4088E629B5FD3'
$entries = [ordered]@{
    'XeSSRenderingPlugin.dll' = 'build/com.intel.xess/RunTime/Bin/XeSSRenderingPlugin.dll'
    'libxess.dll' = 'build/com.intel.xess/RunTime/Bin/libxess.dll'
    'Intel-Unity-Plugin-LICENSE.txt' = 'build/Licenses/LICENSE.txt'
    'Intel-XeSS-SDK-LICENSE.txt' = 'build/Licenses/xess-sdk-license.txt'
    'Intel-XeSS-SDK-Third-Party.txt' = 'build/Licenses/xess-sdk-third-party-programs.txt'
}

function Test-PinnedHash([string]$path, [string]$expected) {
    return [IO.File]::Exists($path) -and (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -eq $expected
}

if (Test-Path -LiteralPath $destination) {
    $allPresent = @($entries.Keys | Where-Object { ![IO.File]::Exists((Join-Path $destination $_)) }).Count -eq 0
    if ($allPresent -and (Test-PinnedHash (Join-Path $destination 'XeSSRenderingPlugin.dll') $pluginHash) -and
        (Test-PinnedHash (Join-Path $destination 'libxess.dll') $sdkHash) -and
        [IO.File]::Exists((Join-Path $destination 'XeSSRenderingPlugin.dll.meta')) -and
        [IO.File]::Exists((Join-Path $destination 'libxess.dll.meta'))) {
        Write-Output "Pinned Intel XeSS v2.0.5 is already present in $destination"
        exit 0
    }
    throw "An existing XeSS folder differs from the pinned release. Review it before replacing any files. $destination"
}

function Write-Importer([string]$path, [string]$guid, [int]$preload) {
    $metadata = @"
fileFormatVersion: 2
guid: $guid
PluginImporter:
  externalObjects: {}
  serializedVersion: 2
  iconMap: {}
  executionOrder: {}
  defineConstraints: []
  isPreloaded: $preload
  isOverridable: 0
  isExplicitlyReferenced: 0
  validateReferences: 1
  platformData:
  - first:
      Any:
    second:
      enabled: 0
      settings: {}
  - first:
      Editor: Editor
    second:
      enabled: 1
      settings:
        CPU: x86_64
        DefaultValueInitialized: true
        OS: Windows
  - first:
      Standalone: Win64
    second:
      enabled: 1
      settings:
        CPU: x86_64
  userData:
  assetBundleName:
  assetBundleVariant:
"@
    [IO.File]::WriteAllText($path, $metadata + "`n", [Text.UTF8Encoding]::new($false))
}

$id = [Guid]::NewGuid().ToString('N')
$download = $null
$stage = Join-Path (Join-Path $project 'Library') ('NumerionXeSS-' + $id)
try {
    if (!$ArchivePath) {
        $download = Join-Path ([IO.Path]::GetTempPath()) ('Numerion-Intel-XeSS-' + $id + '.zip')
        Invoke-WebRequest -Uri $release -OutFile $download
        $ArchivePath = $download
    }
    $archive = (Resolve-Path -LiteralPath $ArchivePath).Path
    if (!(Test-PinnedHash $archive $archiveHash)) { throw 'Intel XeSS release SHA-256 does not match.' }

    [void][IO.Directory]::CreateDirectory($stage)
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead($archive)
    try {
        foreach ($name in $entries.Keys) {
            $entry = $zip.GetEntry($entries[$name])
            if ($null -eq $entry) { throw "The Intel archive is missing $name." }
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, (Join-Path $stage $name), $false)
        }
    }
    finally { $zip.Dispose() }

    if (!(Test-PinnedHash (Join-Path $stage 'XeSSRenderingPlugin.dll') $pluginHash) -or
        !(Test-PinnedHash (Join-Path $stage 'libxess.dll') $sdkHash)) { throw 'Intel XeSS runtime SHA-256 does not match.' }
    Write-Importer (Join-Path $stage 'XeSSRenderingPlugin.dll.meta') 'c5a363368ea64943aec7883c821aff3a' 1
    Write-Importer (Join-Path $stage 'libxess.dll.meta') 'e38b8e1a7fb848b5be2656a7227d19e0' 0
    [void][IO.Directory]::CreateDirectory($plugins)
    [IO.Directory]::Move($stage, $destination)
    Write-Output "Installed Intel XeSS Unity plug-in v2.0.5 and SDK 2.0.1 in $destination"
}
finally {
    if ([IO.Directory]::Exists($stage)) {
        foreach ($name in @($entries.Keys) + @('XeSSRenderingPlugin.dll.meta', 'libxess.dll.meta')) {
            [IO.File]::Delete((Join-Path $stage $name))
        }
        [IO.Directory]::Delete($stage)
    }
    if ($download) { [IO.File]::Delete($download) }
}
