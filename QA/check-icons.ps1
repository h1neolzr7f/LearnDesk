# Optional rendering check. Run in Windows PowerShell after build.ps1.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$repo = Split-Path $PSScriptRoot
$assembly = [Reflection.Assembly]::LoadFrom("$repo\LearnDesk.exe")
$matcher = $assembly.GetType('Study.Symbols').GetMethod('Match', [Reflection.BindingFlags]'NonPublic,Static')
$empty = [Array]::CreateInstance($assembly.GetType('Study.IconTemplate'), 0)
$canvas = [Drawing.Bitmap]::new(80, 80)
$graphics = [Drawing.Graphics]::FromImage($canvas)
$graphics.TextRenderingHint = 'AntiAliasGridFit'
$format = [Drawing.StringFormat]::new()
$format.Alignment = 'Center'
$format.LineAlignment = 'Center'
$source = Get-Content "$repo\src\Symbols.cs" -Raw -Encoding utf8
$cases = [regex]::Matches($source, 'Glyph\("([^"]+)",\s*0x([\dA-F]+)\)')
if (!$cases.Count) { throw 'No glyphs found.' }

function Test-RenderedSymbol([char] $character, [Drawing.Font] $font) {
    $graphics.Clear([Drawing.Color]::White)
    $graphics.DrawString([string]$character, $font, [Drawing.Brushes]::Black, 40, 40, $format)
    return $matcher.Invoke($null, @($canvas, [Drawing.Point]::new(40, 40), 'TestApp', $empty, $false))
}

try {
    foreach ($size in 16, 24, 32) {
        $icons = [Drawing.Font]::new('Segoe MDL2 Assets', $size, [Drawing.GraphicsUnit]::Pixel)
        $letters = [Drawing.Font]::new('Segoe UI', $size, [Drawing.GraphicsUnit]::Pixel)
        try {
            if ($icons.Name -ne 'Segoe MDL2 Assets') { throw 'Windows symbol font unavailable.' }
            $ok = 0
            $missed = @()
            $wrong = @()
            foreach ($case in $cases) {
                $label = $case.Groups[1].Value
                $result = Test-RenderedSymbol ([char][convert]::ToInt32($case.Groups[2].Value, 16)) $icons
                if ($result -eq $label) { $ok++ }
                elseif ($result) { $wrong += "$label -> $result" }
                else { $missed += $label }
            }
            foreach ($value in (65..90 + 48..57)) {
                $result = Test-RenderedSymbol ([char]$value) $letters
                if ($result) { $wrong += "$([char]$value) -> $result" }
            }
            Write-Output "$size px | matched $ok/$($cases.Count) | skipped $missed | mislabeled icons or text $wrong"
            if ($wrong.Count) { throw 'Inspect the incorrect classifications.' }
        } finally { $icons.Dispose(); $letters.Dispose() }
    }
} finally { $graphics.Dispose(); $canvas.Dispose(); $format.Dispose() }
