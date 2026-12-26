<#
.SYNOPSIS
  Baut Geräusche, Figuren, Waffen und alle Karten aus dem Editor-Code neu, direkt im Projekt.
.DESCRIPTION
  Nötig nach Änderungen an Assets\_Game\Editor. Ersetzt Szenen, Prefabs, Meshes und Klänge, Werte in Assets\_Game\Data bleiben erhalten.
  Vorher committen, dann lässt sich alles zurücknehmen. Unity darf das Projekt dabei nicht offen haben.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File Werkzeuge\Neuaufbau.ps1
#>
param([switch]$Ruhig)
. (Join-Path $PSScriptRoot 'Gemeinsam.ps1')

if (Test-UnityOffen $Projekt) { throw 'Unity hat das Projekt offen. Dort im Menü "CalmBreach / Alles neu aufbauen" wählen oder Unity vorher schließen.' }
New-Item -ItemType Directory -Force $Ergebnis | Out-Null
$protokoll = Join-Path $Ergebnis 'Neuaufbau.log'
$uhr = [Diagnostics.Stopwatch]::StartNew()
$code = Wait-Unity (Start-Unity $Projekt $protokoll @('-quit', '-executeMethod', 'CalmBreach.EditorTools.ProjectSetup.RebuildAll') -Ruhig:$Ruhig) 60
if ((Show-Uebersetzungsfehler $protokoll) -gt 0 -or $code -ne 0) { throw "Der Neuaufbau ist fehlgeschlagen (Exit $code), siehe $protokoll" }
Write-Host "Neu aufgebaut nach $([int]$uhr.Elapsed.TotalSeconds) s. Jetzt testen, dann committen."
exit 0
