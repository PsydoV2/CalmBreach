# Gemeinsames für Testen.ps1, Bauen.ps1 und Neuaufbau.ps1. Wird nicht direkt aufgerufen.
#
# Geprüft und gebaut wird nie im Projekt selbst, sondern in Kopien unter Builds\Pruefung (von Git ignoriert).
# So kann Unity mit dem Projekt offen bleiben, und mehrere Testgruppen laufen gleichzeitig.

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = New-Object Text.UTF8Encoding $false
$Projekt = Split-Path $PSScriptRoot
$Werkbank = Join-Path $Projekt 'Builds\Pruefung'
$Ergebnis = Join-Path $Werkbank 'Ergebnis'

function Find-Unity {
    $version = ((Get-Content (Join-Path $Projekt 'ProjectSettings\ProjectVersion.txt'))[0] -split ':')[1].Trim()
    if ($env:UNITY_EDITOR) {
        if (Test-Path $env:UNITY_EDITOR) { return $env:UNITY_EDITOR }
        throw "UNITY_EDITOR zeigt auf eine Datei, die es nicht gibt: $env:UNITY_EDITOR"
    }
    $orte = @((Join-Path $env:ProgramFiles 'Unity\Hub\Editor'))
    # Im Unity Hub lässt sich ein eigener Ordner für die Editoren einstellen.
    $eigener = Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'
    if (Test-Path $eigener) {
        $pfad = Get-Content $eigener -Raw | ConvertFrom-Json
        if ($pfad) { $orte = @($pfad) + $orte }
    }
    foreach ($ort in $orte) {
        $exe = Join-Path $ort "$version\Editor\Unity.exe"
        if (Test-Path $exe) { return $exe }
    }
    throw "Unity $version nicht gefunden. Über den Unity Hub installieren oder den Pfad zu Unity.exe in die Umgebungsvariable UNITY_EDITOR schreiben."
}

# Spiegelt einen Ordner. robocopy meldet Erfolg mit 0 bis 7.
function Copy-Ordner([string]$Von, [string]$Nach) {
    robocopy $Von $Nach /MIR /MT:16 /R:2 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Kopieren fehlgeschlagen (robocopy $LASTEXITCODE): $Von" }
}

function Get-Kopie([int]$Nummer) { Join-Path $Werkbank "Kopie$Nummer" }

function Copy-Quellen([string]$Ziel) {
    foreach ($ordner in 'Assets', 'Aufnahmen', 'Packages', 'ProjectSettings') { Copy-Ordner (Join-Path $Projekt $ordner) (Join-Path $Ziel $ordner) }
}

# Unity sperrt diese Datei, solange es ein Projekt offen hat. Nach einem Absturz bleibt sie liegen, ist dann aber frei.
function Test-UnityOffen([string]$Ordner) {
    $sperre = Join-Path $Ordner 'Temp\UnityLockfile'
    if (-not (Test-Path $sperre)) { return $false }
    try { [IO.File]::Open($sperre, 'Open', 'ReadWrite', 'None').Close(); return $false } catch { return $true }
}

function Start-Unity([string]$Ordner, [string]$Protokoll, [string[]]$Argumente, [switch]$Ruhig) {
    $liste = @('-batchmode', '-projectPath', "`"$Ordner`"", '-logFile', "`"$Protokoll`"") + $Argumente
    $prozess = Start-Process -FilePath $Unity -ArgumentList $liste -PassThru
    $null = $prozess.Handle # sonst bleibt ExitCode später leer
    if ($Ruhig) { try { $prozess.PriorityClass = 'BelowNormal' } catch { } }
    $prozess
}

function Stop-Baum($Prozess) { cmd /c "taskkill /T /F /PID $($Prozess.Id) >nul 2>&1" }

# Wartet auf Unity. Liefert den Exit-Code, nach Ablauf der Zeit wird beendet und -1 geliefert.
function Wait-Unity($Prozess, [int]$Minuten) {
    if ($Prozess.WaitForExit($Minuten * 60000)) { return $Prozess.ExitCode }
    Stop-Baum $Prozess
    -1
}

function Show-Uebersetzungsfehler([string]$Protokoll) {
    $fehler = @(Select-String -Path $Protokoll -Pattern 'error CS\d+' | ForEach-Object { $_.Line.Trim() } | Sort-Object -Unique)
    $fehler | Select-Object -First 20 | ForEach-Object { Write-Host "  $_" -ForegroundColor Red }
    $fehler.Count
}

# Bringt Kopie 1 auf den Stand des Projekts und übersetzt sie. Weitere Kopien übernehmen das Ergebnis.
function Update-Werkbank([int]$Anzahl, [switch]$Ruhig) {
    New-Item -ItemType Directory -Force $Ergebnis | Out-Null
    $erste = Get-Kopie 1
    for ($i = 1; $i -le $Anzahl; $i++) {
        if (Test-UnityOffen (Get-Kopie $i)) { throw "Kopie $i wird gerade benutzt. Läuft noch ein anderer Test oder Build?" }
    }
    Copy-Quellen $erste
    $bibliothek = Join-Path $Projekt 'Library'
    if (-not (Test-Path (Join-Path $erste 'Library'))) {
        if ((Test-Path $bibliothek) -and -not (Test-UnityOffen $Projekt)) { Copy-Ordner $bibliothek (Join-Path $erste 'Library') }
        else { Write-Host 'Erster Lauf: Unity importiert alles neu, das dauert einige Minuten.' }
    }
    $protokoll = Join-Path $Ergebnis 'Uebersetzen.log'
    $code = Wait-Unity (Start-Unity $erste $protokoll @('-quit') -Ruhig:$Ruhig) 60
    if ((Show-Uebersetzungsfehler $protokoll) -gt 0) { throw 'Der Code lässt sich nicht übersetzen.' }
    if ($code -ne 0) {
        if (Select-String -Path $protokoll -Pattern 'No valid Unity Editor license|License.*not.*found' -Quiet) { throw 'Unity findet keine Lizenz. Den Unity Hub öffnen, anmelden und noch einmal starten.' }
        throw "Unity endete mit $code, siehe $protokoll"
    }
    for ($i = 2; $i -le $Anzahl; $i++) {
        Copy-Quellen (Get-Kopie $i)
        Copy-Ordner (Join-Path $erste 'Library') (Join-Path (Get-Kopie $i) 'Library')
    }
}

$Unity = Find-Unity
