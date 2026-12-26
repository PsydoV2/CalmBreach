<#
.SYNOPSIS
  Baut die Windows-Version, startet sie kurz zur Probe und packt die ZIP zum Weitergeben.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File Werkzeuge\Bauen.ps1
#>
param(
    # Niedrige Priorität, wenn nebenher jemand am PC arbeitet oder spielt.
    [switch]$Ruhig
)
. (Join-Path $PSScriptRoot 'Gemeinsam.ps1')
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem

$uhr = [Diagnostics.Stopwatch]::StartNew()
Update-Werkbank 1 -Ruhig:$Ruhig
$kopie = Get-Kopie 1
$fertig = Join-Path $kopie 'Builds\Windows'
if (Test-Path $fertig) { Remove-Item $fertig -Recurse -Force }
$protokoll = Join-Path $Ergebnis 'Bauen.log'
$code = Wait-Unity (Start-Unity $kopie $protokoll @('-quit', '-executeMethod', 'CalmBreach.EditorTools.ProjectSetup.BuildWindows') -Ruhig:$Ruhig) 60
if ($code -ne 0 -or -not (Select-String -Path $protokoll -Pattern '^Build: Succeeded' -Quiet)) { throw "Der Build ist fehlgeschlagen (Exit $code), siehe $protokoll" }
Write-Host "Gebaut nach $([int]$uhr.Elapsed.TotalSeconds) s"

# Das Spiel läuft immer nur einmal. Läuft schon eins, gehört es dem Menschen am PC und bleibt unberührt.
$laeuft = @(Get-Process CalmBreach -ErrorAction SilentlyContinue).Count -gt 0
if ($laeuft) { Write-Host 'CalmBreach läuft gerade: Startprobe ausgelassen.' -ForegroundColor Yellow }
else {
    $startLog = Join-Path $Ergebnis 'Start.log'
    $spiel = Start-Process (Join-Path $fertig 'CalmBreach.exe') -ArgumentList '-batchmode', '-logFile', "`"$startLog`"" -PassThru
    $null = $spiel.Handle
    if ($spiel.WaitForExit(15000)) { throw "Das Spiel endete beim Start von selbst (Exit $($spiel.ExitCode)), siehe $startLog" }
    Stop-Baum $spiel
    $fehler = @(Select-String -Path $startLog -Pattern 'Exception|Crash!!!')
    if ($fehler.Count) { throw "Fehler beim Start: $($fehler[0].Line) Siehe $startLog" }
    # Das Spiel verspricht, nichts von allein zu verschicken.
    if (Select-String -Path $startLog -Pattern 'cloud\.unity3d\.com' -Quiet) { throw "Das Spiel meldet sich bei Unity, siehe $startLog und Scripts\Core\Privacy.cs" }
    Write-Host 'Startprobe bestanden: 15 s ohne Fehler, keine Meldung an Unity'
}

$zip = Join-Path $Projekt 'Builds\CalmBreach-Windows.zip'
$neu = "$zip.neu"
if (Test-Path $neu) { Remove-Item $neu }
$archiv = [IO.Compression.ZipFile]::Open($neu, 'Create')
try {
    foreach ($datei in Get-ChildItem $fertig -Recurse -File | Where-Object { $_.FullName -notmatch 'DontShip' }) {
        $name = 'CalmBreach/' + $datei.FullName.Substring($fertig.Length + 1).Replace('\', '/')
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archiv, $datei.FullName, $name, 'Optimal')
    }
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archiv, (Join-Path $PSScriptRoot 'LIESMICH.txt'), 'CalmBreach/LIESMICH.txt', 'Optimal')
}
finally { $archiv.Dispose() }
Move-Item $neu $zip -Force
Write-Host ("ZIP zum Weitergeben: {0} ({1:N0} MB)" -f $zip, ((Get-Item $zip).Length / 1MB))

if ($laeuft) { Write-Host "Builds\Windows nicht ersetzt, weil das Spiel läuft. Der neue Build liegt in $fertig" -ForegroundColor Yellow }
else {
    robocopy $fertig (Join-Path $Projekt 'Builds\Windows') /E /R:2 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw 'Builds\Windows ließ sich nicht ersetzen.' }
    Write-Host 'Zum Spielen: Builds\Windows\CalmBreach.exe'
}
exit 0
