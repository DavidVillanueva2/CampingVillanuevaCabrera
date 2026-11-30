# Prueba 5: alta de monitor (con disponibilidad), errores de una actividad vacía, eventos y reseñas de un alojamiento.
param([string]$Exe)
$acc = {
  # ── Monitores ──
  Sel $win "NavMonitores"; Esperar 900
  Shot $h "m-1-lista"
  Click $win "BtnAlta"
  $f = Dialogo "Alta de empleado"; Esperar 700
  Comprobar (-not ((Textos $f) -like "Escribe*")) "Al abrir, ningún campo sale en rojo"
  Click $f "BtnGuardar"; Esperar 400
  Shot (HWin $f) "m-2-errores"
  Comprobar ((Find $f "TxtResumenErrores").Current.Name -like "Revisa*") "Guardar vacío muestra el resumen de errores"
  SetVal $f "TxtNombre" "Lucía"; SetVal $f "TxtApellidos" "Herrero Gil"
  SetVal $f "TxtTelefono" "655 444 333"; SetVal $f "TxtEmail" "lucia.herrero@correo.es"
  SetVal $f "TxtFormacion" "Monitora de ocio y tiempo libre. Curso de primeros auxilios."
  Marcar (PorNombre $f "No disponible: viernes")             # disponibilidad estructurada
  Elegir (PorNombre $f "Solo tardes (desde las 15:00)")
  SetVal $f "TxtRestricciones" "Prefiere actividades con niños."
  Esperar 400
  Comprobar ((Find $f "TxtResumenDisponibilidad").Current.Name -like "*viernes*tarde*") "El resumen de disponibilidad refleja días y turno"
  Shot (HWin $f) "m-3-relleno"
  Click $f "BtnGuardar"; Esperar 1000
  Shot $h "m-4-alta"
  Comprobar ((Find $win "TxtAviso").Current.Name -like "Lucía Herrero Gil se ha dado de alta*") "Aviso de alta"
  Comprobar ((Find $win "TxtRestricciones").Current.Name -like "*viernes*") "La ficha muestra su disponibilidad"

  # ── Actividades ──
  Sel $win "NavActividades"; Esperar 900
  Shot $h "a-1-lista"
  Click $win "BtnNueva"
  $f = Dialogo "Nueva actividad"; Esperar 700
  Click $f "BtnGuardar"; Esperar 400
  Shot (HWin $f) "a-2-errores"
  Comprobar ((Find $f "TxtResumenErrores").Current.Name -like "Revisa*") "Actividad vacía: no deja guardar"
  Pulsar (PorNombre $f "Cancelar"); Esperar 600
  $c = $null; try { $c = Dialogo "Descartar cambios" 5 } catch {}
  if ($c) { Click $c "BtnConfirmar"; Esperar 500 }

  # ── Alojamientos: eventos y reseñas de B-02 ──
  Sel $win "NavAlojamientos"; Esperar 900
  $b02 = Elemento (Find $win "ListaResultados") "B-02*"
  Comprobar ($null -ne $b02) "B-02 aparece en el inventario (sin fechas se ven todos)"
  Elegir $b02; Esperar 700
  Shot $h "e-0-ficha"
  Click $win "BtnEventos"
  $f = Dialogo "Eventos durante la estancia"; Esperar 700
  Shot (HWin $f) "e-1-eventos"
  $sub = (Find $f "TxtSubtitulo").Current.Name
  $hayEventos = $sub -notlike "*ninguna actividad*" -or ((Textos $f) -like "La próxima actividad*").Count -gt 0
  Comprobar $hayEventos "Eventos: hay actividades o se indica cuál es la próxima"
  Pulsar (PorNombre $f "Cerrar"); Esperar 500
  Click $win "BtnResenas"
  $f = Dialogo "Reseñas · *"; Esperar 700
  Shot (HWin $f) "r-1-resenas"
  Click $f "BtnRegistrar"
  $n = Dialogo "Registrar reseña"; Esperar 600
  Pulsar (PorNombre $n "4 estrellas")
  SetVal $n "TxtAutor" "Elena P."; SetVal $n "TxtComentario" "Muy limpio y tranquilo, volveremos el verano que viene."
  Esperar 300
  Shot (HWin $n) "r-2-nueva"
  Click $n "BtnPublicar"; Esperar 900          # el botón se llama «Registrar reseña»
  Shot (HWin $f) "r-3-registrada"
  Comprobar ((Find $f "TxtAviso").Current.Name -eq "Reseña de Elena P. registrada.") "Aviso «Reseña de … registrada»"
  $f.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
}
& "$PSScriptRoot\prueba2.ps1" -Nombre "p5" -Acciones $acc -Exe $Exe
