# Ejecuta todas las pruebas de interfaz y resume el resultado.
#   .\todas.ps1                      (usa bin\Debug; cierra antes la app si está abierta)
#   .\todas.ps1 -Exe C:\otra\GestionCamping.exe
param([string]$Exe)
$resumen = @()
foreach ($n in 3..8) {
  & "$PSScriptRoot\prueba$n.ps1" -Exe $Exe
  $resumen += [pscustomobject]@{ Prueba = "prueba$n"; Fallos = $global:UltimoResultado; Detalle = ($global:Fallos -join " | ") }
}
""
$resumen | Format-Table -AutoSize -Wrap
if (($resumen | Measure-Object Fallos -Sum).Sum -eq 0) { Write-Host "Todas las pruebas OK" -ForegroundColor Green } else { exit 1 }
