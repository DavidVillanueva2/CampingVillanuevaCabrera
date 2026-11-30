# Prueba 7: avisos al asignar monitores a una actividad (solapamiento y disponibilidad según su ficha).
param([string]$Exe)
$acc = {
  Sel $win "NavActividades"; Esperar 900
  Click $win "BtnNueva"
  $f = Dialogo "Nueva actividad"; Esperar 700

  # Sábado: Irene ya imparte senderismo -> aviso de solapamiento
  Marcar (PorNombre $f "sábado")
  Marcar (PorNombre $f "Irene Castro Molina")
  Esperar 500
  $t = Textos $f
  Comprobar (($t -like "*Ya imparte*").Count -gt 0) "Aviso: Irene ya imparte otra actividad a esa hora"
  Comprobar (($t -like "Sábados*").Count -gt 0) "Resumen del horario («Sábados, de … a …»)"

  # Lunes: Irene no trabaja los lunes según su ficha -> aviso de disponibilidad
  Marcar (PorNombre $f "lunes")
  Esperar 500
  $t = Textos $f
  Comprobar (($t -like "*Según su ficha, no está disponible los lunes*").Count -gt 0) "Aviso: Irene no está disponible los lunes"
  Shot (HWin $f) "p7-avisos"
  foreach ($x in $t) { if ($x -like "*⚠*") { "    TEXTO: $x" } }

  Pulsar (PorNombre $f "Cancelar"); Esperar 600
  $c = $null; try { $c = Dialogo "Descartar cambios" 5 } catch {}
  if ($c) { Click $c "BtnConfirmar"; Esperar 500 }
}
& "$PSScriptRoot\prueba2.ps1" -Nombre "p7" -Acciones $acc -Exe $Exe
