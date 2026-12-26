<#
.SYNOPSIS
  Legt mehrere Bilder aus dem letzten Testlauf auf einen Bogen. Ein Bogen kostet einen Agent so viel wie ein einziges Bild.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File Werkzeuge\Bilder.ps1 schiessstand_*,breit_*
#>
param([Parameter(Mandatory, Position = 0)][string[]]$Muster, [int]$Spalten = 0, [int]$Breite = 1800)
. (Join-Path $PSScriptRoot 'Gemeinsam.ps1')
Add-Type -AssemblyName System.Drawing
$ordner = Join-Path $Ergebnis 'Bilder'
$dateien = @($Muster -split ',' | ForEach-Object { Get-ChildItem $ordner -Filter "$($_.Trim()).png" } | Sort-Object Name -Unique | Select-Object -First 16)
if (-not $dateien.Count) { Write-Host "Keine Bilder zu $($Muster -join ', ')"; exit 1 }
if (-not $Spalten) { $Spalten = [Math]::Ceiling([Math]::Sqrt($dateien.Count)) }
$zellBreite = [int]($Breite / $Spalten)
$bilder = @($dateien | ForEach-Object { [Drawing.Image]::FromFile($_.FullName) })
$zellHoehe = [int](($bilder | ForEach-Object { $zellBreite * $_.Height / $_.Width } | Measure-Object -Maximum).Maximum) + 20
$bogen = New-Object Drawing.Bitmap ($zellBreite * $Spalten), ($zellHoehe * [Math]::Ceiling($bilder.Count / $Spalten))
$stift = [Drawing.Graphics]::FromImage($bogen)
$stift.InterpolationMode = 'HighQualityBicubic'
$stift.Clear([Drawing.Color]::Black)
$schrift = New-Object Drawing.Font 'Segoe UI', 10
for ($i = 0; $i -lt $bilder.Count; $i++) {
    $x = ($i % $Spalten) * $zellBreite; $y = [Math]::Floor($i / $Spalten) * $zellHoehe
    $stift.DrawString($dateien[$i].BaseName, $schrift, [Drawing.Brushes]::White, $x + 4, $y + 1)
    $stift.DrawImage($bilder[$i], $x, $y + 20, $zellBreite - 4, [int](($zellBreite - 4) * $bilder[$i].Height / $bilder[$i].Width))
    $bilder[$i].Dispose()
}
$ziel = Join-Path $Ergebnis 'Bogen.png'
$bogen.Save($ziel, [Drawing.Imaging.ImageFormat]::Png)
Write-Host $ziel
