<#
.SYNOPSIS
  Übersetzt das Spiel und lässt Testgruppen laufen, mehrere zugleich.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File Werkzeuge\Testen.ps1 -Liste
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File Werkzeuge\Testen.ps1 Bereit,Menue,Sprache
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File Werkzeuge\Testen.ps1 Gegner2 -Wiederholen 3
#>
param(
    # Namen der Testgruppen (Category im Testcode), mit Komma getrennt. "Alle" nimmt alles außer Bildern und Trailer.
    [Parameter(Position = 0)][string[]]$Gruppen = @(),
    # So viele Unity laufen zugleich. Jedes braucht mehrere GB Speicher; zu viele machen zeitabhängige Tests unzuverlässig.
    [ValidateRange(1, 8)][int]$Arbeiter = 3,
    # Jede Gruppe mehrmals, um Zufall von echten Fehlern zu trennen.
    [ValidateRange(1, 20)][int]$Wiederholen = 1,
    # Niedrige Priorität, wenn nebenher jemand am PC arbeitet oder spielt.
    [switch]$Ruhig,
    # Zeigt nur, welche Gruppen es gibt.
    [switch]$Liste
)
. (Join-Path $PSScriptRoot 'Gemeinsam.ps1')

$alle = @(Get-ChildItem (Join-Path $Projekt 'Assets\_Game\Tests') -Filter *.cs | Select-String -Pattern 'Category\("([^"]+)"\)' -AllMatches |
    ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique)
$ansehen = @($alle | Where-Object { $_ -match 'bilder\d*$|^Bilder$|^Film\d$|^Schnitt|^Kunst$' })
$pruefen = @($alle | Where-Object { $ansehen -notcontains $_ })

if ($Liste -or $Gruppen.Count -eq 0) {
    Write-Host "Prüfen:`n  $($pruefen -join ', ')`n`nNur Bilder und Trailer, zum Ansehen:`n  $($ansehen -join ', ')"
    exit 0
}

$Gruppen = @($Gruppen -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
if ($Gruppen -contains 'Alle') { $Gruppen = $pruefen }
$unbekannt = @($Gruppen | Where-Object { $alle -notcontains $_ })
if ($unbekannt.Count) { Write-Host "Unbekannte Gruppe: $($unbekannt -join ', '). Alle Namen zeigt -Liste." -ForegroundColor Red; exit 2 }

$schlange = New-Object System.Collections.Queue
for ($n = 1; $n -le $Wiederholen; $n++) {
    foreach ($gruppe in $Gruppen) { $schlange.Enqueue(@{ Gruppe = $gruppe; Name = $(if ($Wiederholen -gt 1) { "${gruppe}_$n" } else { $gruppe }) }) }
}
$Arbeiter = [Math]::Min($Arbeiter, $schlange.Count)

$uhr = [Diagnostics.Stopwatch]::StartNew()
Update-Werkbank $Arbeiter -Ruhig:$Ruhig
Write-Host "Übersetzt nach $([int]$uhr.Elapsed.TotalSeconds) s, $($schlange.Count) Läufe mit $Arbeiter Unity"

$bilder = Join-Path $Ergebnis 'Bilder'
New-Item -ItemType Directory -Force $bilder | Out-Null
$rot = New-Object System.Collections.ArrayList

function Show-Lauf($Lauf, [string]$Ende) {
    $sekunden = [int]$Lauf.Uhr.Elapsed.TotalSeconds
    $faelle = @()
    if (Test-Path $Lauf.Xml) { $faelle = @(([xml](Get-Content $Lauf.Xml -Raw -Encoding UTF8)).SelectNodes('//test-case')) }
    $schlecht = @($faelle | Where-Object { $_.result -ne 'Passed' })
    if ($faelle.Count -and -not $schlecht.Count -and -not $Ende) { Write-Host ("  grün  {0}: {1} Tests, {2} s" -f $Lauf.Name, $faelle.Count, $sekunden) -ForegroundColor Green }
    else {
        [void]$rot.Add($Lauf.Name)
        if (-not $Ende -and -not $faelle.Count) { $Ende = 'kein Ergebnis' }
        Write-Host ("  ROT   {0}: {1} von {2} grün, {3} s {4}" -f $Lauf.Name, ($faelle.Count - $schlecht.Count), $faelle.Count, $sekunden, $Ende) -ForegroundColor Red
        foreach ($fall in $schlecht) {
            $grund = $fall.SelectSingleNode('failure/message')
            Write-Host "        $($fall.name)"
            if ($grund) { ($grund.InnerText.Trim() -split "`r?`n") | Select-Object -First 6 | ForEach-Object { Write-Host "          $_" } }
        }
        Write-Host "        Protokoll: $($Lauf.Log)"
    }
    # Aufnahmen und Bilder, die der Test abgelegt hat.
    $abgelegt = Join-Path (Get-Kopie $Lauf.Kopie) 'TestResults'
    if (Test-Path $abgelegt) { robocopy $abgelegt $bilder /E /NFL /NDL /NJH /NJS /NP | Out-Null }
}

$laufend = @{}
try {
    while ($schlange.Count -or $laufend.Count) {
        foreach ($k in 1..$Arbeiter) {
            if ($laufend.ContainsKey($k)) {
                $lauf = $laufend[$k]
                $zeitUm = $lauf.Uhr.Elapsed.TotalMinutes -gt 15
                if ($zeitUm -and -not $lauf.Prozess.HasExited) { Stop-Baum $lauf.Prozess }
                if ($zeitUm -or $lauf.Prozess.HasExited) {
                    $laufend.Remove($k)
                    Show-Lauf $lauf $(if ($zeitUm) { 'nach 15 Minuten abgebrochen' } else { '' })
                }
            }
            if (-not $laufend.ContainsKey($k) -and $schlange.Count) {
                $auftrag = $schlange.Dequeue()
                $xml = Join-Path $Ergebnis "$($auftrag.Name).xml"
                $log = Join-Path $Ergebnis "$($auftrag.Name).log"
                foreach ($alt in $xml, $log, (Join-Path (Get-Kopie $k) 'TestResults')) { if (Test-Path $alt) { Remove-Item $alt -Recurse -Force } }
                # Ohne -quit: Damit würde Unity enden, bevor die Tests laufen.
                $prozess = Start-Unity (Get-Kopie $k) $log @('-runTests', '-testPlatform', 'PlayMode', '-testCategory', "`"^$($auftrag.Gruppe)`$`"", '-testResults', "`"$xml`"") -Ruhig:$Ruhig
                $laufend[$k] = @{ Name = $auftrag.Name; Kopie = $k; Prozess = $prozess; Xml = $xml; Log = $log; Uhr = [Diagnostics.Stopwatch]::StartNew() }
            }
        }
        Start-Sleep -Milliseconds 500
    }
}
finally { foreach ($lauf in $laufend.Values) { if (-not $lauf.Prozess.HasExited) { Stop-Baum $lauf.Prozess } } }

Write-Host "Fertig nach $([int]$uhr.Elapsed.TotalSeconds) s. Bilder und Protokolle: $Ergebnis"
if ($rot.Count) { Write-Host "Rot: $($rot -join ', ')" -ForegroundColor Red; exit 1 }
Write-Host 'Alles grün' -ForegroundColor Green
exit 0
