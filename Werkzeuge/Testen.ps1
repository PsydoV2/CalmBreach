<#
.SYNOPSIS
  Übersetzt das Spiel und lässt Testgruppen laufen, mehrere zugleich.
.DESCRIPTION
  Schreibt nur, was nicht stimmt, und am Ende eine Zeile. Rote Gruppen laufen von selbst noch zweimal: Einmal rot ist Zufall, mehrmals rot ein Fehler.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File Werkzeuge\Testen.ps1 Geaendert
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File Werkzeuge\Testen.ps1 -Liste
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File Werkzeuge\Testen.ps1 Bereit,Menue,Sprache
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File Werkzeuge\Testen.ps1 Gegner2 -Wiederholen 3
#>
param(
    # Namen der Testgruppen (Category im Testcode), mit Komma getrennt. "Alle" nimmt alles außer Bildern und Trailer,
    # "Geaendert" nur, was zu den Änderungen seit dem letzten grünen Lauf gehört (Gruppen.txt).
    [Parameter(Position = 0)][string[]]$Gruppen = @(),
    # So viele Unity laufen zugleich. Jedes braucht mehrere GB Speicher; zu viele machen zeitabhängige Tests unzuverlässig.
    [ValidateRange(1, 8)][int]$Arbeiter = 3,
    # Jede Gruppe mehrmals, um Zufall von echten Fehlern zu trennen.
    [ValidateRange(1, 20)][int]$Wiederholen = 1,
    # Niedrige Priorität, wenn nebenher jemand am PC arbeitet oder spielt.
    [switch]$Ruhig,
    # Nennt auch jede grüne Gruppe.
    [switch]$Ausfuehrlich,
    # Zeigt nur, welche Gruppen es gibt.
    [switch]$Liste
)
. (Join-Path $PSScriptRoot 'Gemeinsam.ps1')

$alle = @(Get-ChildItem (Join-Path $Projekt 'Assets\_Game\Tests') -Filter *.cs | Select-String -Pattern 'Category\("([^"]+)"\)' -AllMatches |
    ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique)
$ansehen = @($alle | Where-Object { $_ -match 'bilder\d*$|^Bilder$|^Film\d$|^Schnitt|^Kunst$|^Bildzeit$' })
$pruefen = @($alle | Where-Object { $ansehen -notcontains $_ })

if ($Liste -or $Gruppen.Count -eq 0) {
    Write-Host "Prüfen:`n  $($pruefen -join ', ')`n`nNur Bilder und Trailer, zum Ansehen:`n  $($ansehen -join ', ')"
    exit 0
}

$Gruppen = @($Gruppen -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
if ($Gruppen -contains 'Alle') { $Gruppen = $pruefen }
$gruen = Join-Path $Werkbank 'gruen.txt'
$nurGeaendert = $Gruppen -contains 'Geaendert'
$stand = (git -C $Projekt rev-parse HEAD)
if ($nurGeaendert) {
    $seit = if (Test-Path $gruen) { (Get-Content $gruen -Raw).Trim() } else { 'HEAD' }
    git -C $Projekt cat-file -e "$seit^{commit}" 2>$null
    if ($LASTEXITCODE) { $seit = 'HEAD' }
    $dateien = @(git -C $Projekt -c core.quotepath=off diff --name-only $seit -- Assets/_Game) + @(git -C $Projekt -c core.quotepath=off ls-files --others --exclude-standard -- Assets/_Game)
    $dateien = @($dateien | Where-Object { $_ -match '\.(cs|uss|asset)$' -and $_ -notmatch '/Art/' })
    $wahl = New-Object System.Collections.Generic.HashSet[string]; $sehen = New-Object System.Collections.Generic.HashSet[string]
    foreach ($zeile in Get-Content (Join-Path $PSScriptRoot 'Gruppen.txt') -Encoding UTF8) {
        if ($zeile -notmatch '^\s*([^#=]+?)\s*=\s*([^+]*)(\+(.*))?$') { continue }
        $muster = "*$($Matches[1])*"; $dazu = $Matches[2]; $bilderDazu = $Matches[4]
        if (-not @($dateien | Where-Object { $_ -like $muster }).Count) { continue }
        foreach ($g in $dazu -split ',') { if ($g.Trim()) { [void]$wahl.Add($g.Trim()) } }
        foreach ($g in "$bilderDazu" -split ',') { if ($g.Trim()) { [void]$sehen.Add($g.Trim()) } }
    }
    # Geänderte Testdateien laufen immer mit.
    foreach ($datei in $dateien | Where-Object { $_ -like '*/Tests/*.cs' -and (Test-Path (Join-Path $Projekt $_)) }) {
        Select-String -Path (Join-Path $Projekt $datei) -Pattern 'Category\("([^"]+)"\)' -AllMatches | ForEach-Object { $_.Matches } | ForEach-Object { $g = $_.Groups[1].Value; if ($pruefen -contains $g) { [void]$wahl.Add($g) } }
    }
    $Gruppen = @($Gruppen | Where-Object { $_ -ne 'Geaendert' }) + @($wahl)
    if (-not $Gruppen.Count) { Write-Host 'Seit dem letzten grünen Lauf hat sich im Spiel nichts geändert.'; exit 0 }
    if ($sehen.Count) { Write-Host "Danach ansehen: $($sehen -join ', ')" }
}
$Gruppen = @($Gruppen | Select-Object -Unique)
$unbekannt = @($Gruppen | Where-Object { $alle -notcontains $_ })
if ($unbekannt.Count) { Write-Host "Unbekannte Gruppe: $($unbekannt -join ', '). Alle Namen zeigt -Liste." -ForegroundColor Red; exit 2 }

$schlange = New-Object System.Collections.Queue
for ($n = 1; $n -le $Wiederholen; $n++) {
    foreach ($gruppe in $Gruppen) { $schlange.Enqueue(@{ Gruppe = $gruppe; Name = $(if ($Wiederholen -gt 1) { "${gruppe}_$n" } else { $gruppe }) }) }
}
$Arbeiter = [Math]::Min($Arbeiter, $schlange.Count)

$anzahl = 0
$uhr = [Diagnostics.Stopwatch]::StartNew()
Update-Werkbank $Arbeiter -Ruhig:$Ruhig
$laeufe = $schlange.Count

$bilder = Join-Path $Ergebnis 'Bilder'
New-Item -ItemType Directory -Force $bilder | Out-Null
$rot = New-Object System.Collections.ArrayList
$wackelt = New-Object System.Collections.ArrayList
$versuche = @{}

function Show-Lauf($Lauf, [string]$Ende) {
    $sekunden = [int]$Lauf.Uhr.Elapsed.TotalSeconds
    $faelle = @()
    if (Test-Path $Lauf.Xml) { $faelle = @(([xml](Get-Content $Lauf.Xml -Raw -Encoding UTF8)).SelectNodes('//test-case')) }
    $schlecht = @($faelle | Where-Object { $_.result -ne 'Passed' })
    if ($faelle.Count -and -not $schlecht.Count -and -not $Ende) {
        $script:anzahl += $faelle.Count
        if ($versuche.ContainsKey($Lauf.Gruppe)) { $versuche[$Lauf.Gruppe].gut++ }
        if ($Ausfuehrlich) { Write-Host ("  grün  {0}: {1} Tests, {2} s" -f $Lauf.Name, $faelle.Count, $sekunden) -ForegroundColor Green }
    }
    else {
        if ($Wiederholen -gt 1) { [void]$rot.Add($Lauf.Name) }
        elseif (-not $versuche.ContainsKey($Lauf.Gruppe)) {
            $versuche[$Lauf.Gruppe] = @{ gut = 0 }
            foreach ($n in 2, 3) { $schlange.Enqueue(@{ Gruppe = $Lauf.Gruppe; Name = "$($Lauf.Gruppe)_$n" }) }
        }
        else { return } # der Grund steht schon da
        if (-not $Ende -and -not $faelle.Count) { $Ende = 'kein Ergebnis' }
        Write-Host ("  ROT   {0}: {1} von {2} grün, {3} s {4}" -f $Lauf.Name, ($faelle.Count - $schlecht.Count), $faelle.Count, $sekunden, $Ende) -ForegroundColor Red
        foreach ($fall in $schlecht) {
            $grund = $fall.SelectSingleNode('failure/message')
            Write-Host "        $($fall.name)"
            if ($grund) { ($grund.InnerText.Trim() -split "`r?`n") | Select-Object -First 4 | ForEach-Object { Write-Host "          $(if ($_.Length -gt 220) { $_.Substring(0, 220) + ' …' } else { $_ })" } }
        }
        Write-Host "        Protokoll: Builds\Pruefung\Ergebnis\$($Lauf.Name).log"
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
                $laufend[$k] = @{ Name = $auftrag.Name; Gruppe = $auftrag.Gruppe; Kopie = $k; Prozess = $prozess; Xml = $xml; Log = $log; Uhr = [Diagnostics.Stopwatch]::StartNew() }
            }
        }
        Start-Sleep -Milliseconds 500
    }
}
finally { foreach ($lauf in $laufend.Values) { if (-not $lauf.Prozess.HasExited) { Stop-Baum $lauf.Prozess } } }

foreach ($gruppe in $versuche.Keys) { if ($versuche[$gruppe].gut -eq 2) { [void]$wackelt.Add($gruppe) } else { [void]$rot.Add($gruppe) } }
$zeit = "$laeufe Gruppen, $anzahl Tests, $([int]$uhr.Elapsed.TotalSeconds) s"
if ($wackelt.Count) { Write-Host "Einmal rot, zweimal grün, also Zufall: $($wackelt -join ', ')" -ForegroundColor Yellow }
if ($rot.Count) { Write-Host "ROT: $($rot -join ', ') ($zeit)" -ForegroundColor Red; exit 1 }
if ($nurGeaendert) { Set-Content $gruen $stand -Encoding ASCII }
Write-Host "Alles grün ($zeit)" -ForegroundColor Green
exit 0
