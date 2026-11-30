# Prueba 4: editar una reserva (validación del teléfono) y cambiarla de alojamiento sin perder los datos.
param([string]$Exe)
$acc = {
  Sel $win "NavReservas"; Esperar 900
  Pulsar (PorNombre $win "Editar reserva")          # la primera fila
  $f = Dialogo "Editar reserva #*"; Esperar 800
  $titulo = $f.Current.Name
  Shot (HWin $f) "edit-1"
  $cliente = (Find $f "TxtCliente").GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value
  Comprobar ($cliente.Length -gt 0) "El formulario se abre con los datos del cliente ($cliente)"

  # Teléfono incompleto -> error al intentar guardar
  SetVal $f "TxtTelefono" "612"; Esperar 300
  Click $f "BtnConfirmar"; Esperar 600
  Shot (HWin $f) "edit-2"
  Comprobar ((Find $f "TxtResumenErrores").Current.Name -like "Revisa*") "Teléfono incorrecto: no deja guardar"
  SetVal $f "TxtTelefono" "612 345 678"; Esperar 300

  # Cambiar de alojamiento
  $antes = (Find $f "TxtAlojamiento").Current.Name
  Click $f "BtnCambiarAlojamiento"
  $sel = Dialogo "Cambiar alojamiento"; Esperar 700
  Shot (HWin $sel) "edit-3-selector"
  $libres = Elementos $sel
  Comprobar ($libres.Count -gt 0) "El selector lista alojamientos libres en esas fechas ($($libres.Count))"
  if ($libres.Count -gt 0) {
    Elegir $libres[0]; Esperar 300
    Click $sel "BtnElegir"; Esperar 900
    $despues = (Find $f "TxtAlojamiento").Current.Name
    Comprobar ($despues -ne $antes) "El resumen muestra el alojamiento nuevo ($antes -> $despues)"
    Comprobar ((Find $f "TxtCambioAlojamiento").Current.Name -like "Antes:*") "Indica cuál era el alojamiento anterior"
    Comprobar ($f.Current.Name -eq $titulo) "Se mantiene el número de reserva ($titulo)"
    Shot (HWin $f) "edit-4-cambiada"
  } else { Pulsar (PorNombre $sel "Cancelar"); Esperar 500 }

  # Cerrar sin guardar -> pregunta si descartar
  Pulsar (PorNombre $f "Cancelar"); Esperar 600
  $d = Dialogo "Descartar cambios"; Esperar 300
  Shot (HWin $d) "edit-5-descartar"
  Click $d "BtnConfirmar"; Esperar 600
}
& "$PSScriptRoot\prueba2.ps1" -Nombre "edit" -Acciones $acc -Exe $Exe
