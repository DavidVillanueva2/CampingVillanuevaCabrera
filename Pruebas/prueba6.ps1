# Prueba 6: crear una actividad completa (con aviso de solapamiento de un monitor) y dar de baja a un monitor con deshacer.
param([string]$Exe)
$acc = {
  # ── Nueva actividad rellena, con choque de horario de un monitor ──
  Sel $win "NavActividades"; Esperar 900
  Click $win "BtnNueva"
  $f = Dialogo "Nueva actividad"; Esperar 700
  SetVal $f "TxtNombre" "Yoga al amanecer"
  SetVal $f "TxtDescripcion" "Sesión suave de yoga junto al río para empezar el día con energía."
  SetVal $f "TxtMateriales" "Esterilla y ropa cómoda."
  Marcar (PorNombre $f "sábado"); Marcar (PorNombre $f "domingo")
  Toggle $f "ChkGratuita"
  $irene = PorNombre $f "Irene Castro Molina"; Marcar $irene   # Irene ya hace senderismo sáb/dom 10-13
  Esperar 500
  $irene.SetFocus(); Esperar 400
  Shot (HWin $f) "a-3-relleno"
  Click $f "BtnGuardar"; Esperar 1000
  $c = $null; try { $c = Dialogo "Guardar*" 3 } catch {}       # por si pide confirmación
  if ($c) { Click $c "BtnConfirmar"; Esperar 800 }
  Shot $h "a-4-creada"
  Comprobar ((Find $win "TxtAviso").Current.Name -eq "Actividad «Yoga al amanecer» creada.") "Aviso de actividad creada"
  Comprobar ((Elementos (Find $win "Lista") "Yoga al amanecer").Count -eq 1) "La actividad aparece en la lista"

  # ── Baja de un monitor con actividades, y deshacer ──
  Sel $win "NavMonitores"; Esperar 900
  $antes = (Elementos (Find $win "Lista")).Count
  Pulsar (PorNombre $win "Dar de baja")
  $c = Dialogo "Dar de baja"; Esperar 500
  Shot (HWin $c) "m-5-confirmar-baja"
  Click $c "BtnConfirmar"; Esperar 900          # «Sí, dar de baja»
  Shot $h "m-6-baja"
  Comprobar ((Elementos (Find $win "Lista")).Count -eq $antes - 1) "El monitor desaparece de la lista"
  Click $win "BtnDeshacer"; Esperar 900
  Comprobar ((Elementos (Find $win "Lista")).Count -eq $antes) "Deshacer lo recupera"
}
& "$PSScriptRoot\prueba2.ps1" -Nombre "p6" -Acciones $acc -Exe $Exe
