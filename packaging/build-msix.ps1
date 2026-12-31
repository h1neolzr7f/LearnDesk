# Prepare an unsigned Store package. Supply the identity allocated in Partner Center.
# Run with Windows PowerShell 5.1 (STA) after build.ps1.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9.-]{3,50}$')][string]$Identity,
    [Parameter(Mandatory)][ValidatePattern('^CN=.+')][string]$Publisher,
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$PublisherDisplayName
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = Get-Item -LiteralPath (Join-Path $root 'LearnDesk.exe')
$version = $exe.VersionInfo.FileVersion
if ($version -notmatch '^\d+\.\d+\.\d+\.0$') { throw 'Build a four-part app version ending in .0 first.' }
$kit = Get-ChildItem -Path "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makeappx.exe" |
    Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1
if (!$kit) { throw 'Windows SDK MakeAppx not found.' }
$stage = Join-Path $root ('obj\msix-' + [Guid]::NewGuid().ToString('N'))
$assets = New-Item -ItemType Directory -Path (Join-Path $stage 'Assets') -Force
Copy-Item -LiteralPath $exe.FullName -Destination $stage
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$app = [Reflection.Assembly]::LoadFrom($exe.FullName)
$emblem = $app.GetType('Study.UI').GetMethod('Emblem')
foreach ($n in 44, 50, 150) {
    $logo = $emblem.Invoke($null, @())
    $box = New-Object System.Windows.Controls.Viewbox
    $box.Child = $logo
    $box.Measure([System.Windows.Size]::new($n, $n))
    $box.Arrange([System.Windows.Rect]::new(0, 0, $n, $n))
    $box.UpdateLayout()
    $bitmap = [System.Windows.Media.Imaging.RenderTargetBitmap]::new($n, $n, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($box)
    $png = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $png.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.File]::Create((Join-Path $assets.FullName "Logo$n.png"))
    try { $png.Save($stream) } finally { $stream.Dispose() }
}
function ConvertTo-ManifestText([string]$Value) {
    return [System.Security.SecurityElement]::Escape($Value)
}
$xml = @"
<?xml version="1.0" encoding="utf-8"?>
<Package xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10"
 xmlns:uap="http://schemas.microsoft.com/appx/manifest/uap/windows10"
 xmlns:rescap="http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities"
 IgnorableNamespaces="uap rescap">
  <Identity Name="$Identity" Publisher="$(ConvertTo-ManifestText $Publisher)" Version="$version" ProcessorArchitecture="x64"/>
  <Properties>
    <DisplayName>LearnDesk</DisplayName>
    <PublisherDisplayName>$(ConvertTo-ManifestText $PublisherDisplayName)</PublisherDisplayName>
    <Logo>Assets\Logo50.png</Logo>
  </Properties>
  <Dependencies>
    <TargetDeviceFamily Name="Windows.Desktop" MinVersion="10.0.18362.0" MaxVersionTested="10.0.26100.0"/>
  </Dependencies>
  <Resources><Resource Language="zh-CN"/></Resources>
  <Applications>
    <Application Id="LearnDesk" Executable="LearnDesk.exe" EntryPoint="Windows.FullTrustApplication">
      <uap:VisualElements DisplayName="LearnDesk" Description="LearnDesk desktop coach"
        Square150x150Logo="Assets\Logo150.png" Square44x44Logo="Assets\Logo44.png" BackgroundColor="transparent"/>
    </Application>
  </Applications>
  <Capabilities><rescap:Capability Name="runFullTrust"/></Capabilities>
</Package>
"@
[IO.File]::WriteAllText((Join-Path $stage 'AppxManifest.xml'), $xml, [Text.UTF8Encoding]::new($false))
$out = Join-Path $root "obj\LearnDesk-$version-x64-unsigned.msix"
& $kit.FullName pack /d $stage /p $out /o
if ($LASTEXITCODE -ne 0) { throw 'MSIX packaging failed.' }
Write-Output $out
