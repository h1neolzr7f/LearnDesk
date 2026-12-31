[CmdletBinding()]
param([switch]$Offline)

$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
    $x86 = [Environment]::GetFolderPath('ProgramFilesX86')
    $refs = "$x86\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
    if (!(Test-Path "$refs\mscorlib.dll")) { throw 'Install the .NET Framework 4.8 Developer Pack.' }
    $kit = Get-ChildItem "$x86\Windows Kits\10\UnionMetadata\10.*\Windows.winmd" |
        Sort-Object { [version]$_.Directory.Name } | Select-Object -Last 1
    if (!$kit) { throw 'Install the Windows SDK with Windows.winmd.' }
    $sdk = dotnet --list-sdks | Select-Object -Last 1
    if (!$sdk) { throw 'Install a .NET SDK with Roslyn.' }
    $compiler = Join-Path ($sdk.Split('[')[1].TrimEnd(']')) ($sdk.Split(' ')[0] + '\Roslyn\bincore\csc.dll')

    $options = @(
        '/nologo', '/noconfig', '/nostdlib+', '/platform:x64', '/langversion:latest',
        '/optimize+', '/utf8output', '/codepage:65001', '/deterministic+',
        "/r:$($kit.FullName)", "/r:$fx\System.Runtime.WindowsRuntime.dll",
        "/r:$refs\Facades\System.Runtime.dll", "/r:$refs\Facades\System.Runtime.InteropServices.WindowsRuntime.dll",
        "/r:$fx\System.IO.Compression.dll", "/r:$fx\System.IO.Compression.FileSystem.dll",
        '/win32icon:app.ico', '/win32manifest:app.manifest', '/res:Lessons.txt,Lessons', '/res:src\profile.html,profile',
        '/res:src\orientation.html,orientation',
        '/res:Art\hero.png,hero', '/res:Art\strip.png,strip', '/res:tutor.yml,policy'
    )
    foreach ($assembly in @(
        'mscorlib', 'System', 'System.Core', 'System.Xml', 'System.Xml.Linq', 'System.Xaml', 'System.Speech',
        'System.Drawing', 'System.Data', 'System.Web.Extensions', 'System.Net.Http', 'System.Windows.Forms',
        'PresentationCore', 'PresentationFramework', 'WindowsBase', 'UIAutomationClient', 'UIAutomationTypes',
        'System.Security', 'Microsoft.CSharp'
    )) { $options += "/r:$refs\$assembly.dll" }
    foreach ($ext in 'xlsx', 'docx', 'pptx') { $options += "/res:Templates\blank.$ext,blank.$ext" }

    $sources = Get-ChildItem -Path 'src\*.cs' | Sort-Object Name | ForEach-Object { "src\$($_.Name)" }
    if ($Offline) {
        & dotnet $compiler @options @sources /target:exe /main:Study.Offline QA\Offline.cs /out:Offline.exe
    } else {
        & dotnet $compiler @options @sources /target:winexe /out:LearnDesk.exe
    }
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
} finally {
    Pop-Location
}
