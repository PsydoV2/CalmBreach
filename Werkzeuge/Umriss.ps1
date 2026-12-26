<#
.SYNOPSIS
  Zeigt von C#-Dateien nur Typen, öffentliche Mitglieder und Methoden mit Zeilennummer. Erst damit suchen, dann gezielt die Zeilen lesen.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File Werkzeuge\Umriss.ps1 DoorTrap,Enemy.Surrender
#>
param([Parameter(Mandatory, Position = 0)][string[]]$Namen)
[Console]::OutputEncoding = New-Object Text.UTF8Encoding $false
$code = Join-Path (Split-Path $PSScriptRoot) 'Assets\_Game'
foreach ($datei in $Namen -split ',' | ForEach-Object { Get-ChildItem $code -Recurse -Filter "$($_.Trim()).cs" }) {
    $zeilen = [IO.File]::ReadAllLines($datei.FullName)
    Write-Host "== $($datei.FullName.Substring($code.Length + 1)) ($($zeilen.Count) Zeilen)"
    for ($i = 0; $i -lt $zeilen.Count; $i++) {
        $z = $zeilen[$i]
        if ($z -match '^\s{4,8}(public|internal|protected|private|static|abstract|sealed|partial|override|void|bool|float|int|string|IEnumerator|Vector3|enum|struct|class|readonly struct)\b.*[\({]?' -and ($z -match '\(' -or $z -match '\b(class|struct|enum|interface)\b' -or $z -match '^\s*public') -and $z -notmatch ';\s*$|^\s*\[' -or $z -match '^\s{8}public .*(=>|;)') {
            $kurz = $z.Trim(); if ($kurz.Length -gt 130) { $kurz = $kurz.Substring(0, 130) + ' …' }
            Write-Host "$($i + 1): $kurz"
        }
    }
}
