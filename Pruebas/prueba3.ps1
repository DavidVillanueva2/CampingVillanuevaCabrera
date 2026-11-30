# Prueba 3: crear una reserva desde Alojamientos, verla en el listado, cancelarla y deshacer.
param([string]$Exe)
$acc = {
  # Sin fechas el botón Reservar está desactivado: primero «Poner hoy y dos noches»
  Comprobar (-not (Find $win "BtnReservar").Current.IsEnabled) "Sin fechas, «Reservar» está desactivado"
  Click $win "BtnFechasHoy"; Esperar 900
  Comprobar ((Find $win "BtnReservar").Current.IsEnabled) "Con fechas, «Reservar» se activa"

  # 1) Abrir el formulario
  Click $win "BtnReservar"
  $f = Dialogo "Nueva reserva"; Esperar 700
  Shot (HWin $f) "res-1-form"
  Comprobar (-not ((Textos $f) -like "Escribe el nombre*")) "Al abrir, ningún campo sale en rojo"

  # 2) Intentar guardar vacío -> errores
  Click $f "BtnConfirmar"; Esperar 500
  Shot (HWin $f) "res-2-errores"
  Comprobar ((Find $f "TxtResumenErrores").Current.Name -like "Revisa*") "Guardar vacío muestra el resumen de errores"

  # 3) Rellenar y guardar
  SetVal $f "TxtCliente" "Elena Prieto Sanz"
  SetVal $f "TxtTelefono" "612 98 76 54"
  SetVal $f "TxtEmail" "elena.prieto@correo.es"
  Toggle $f "ChkCondiciones"
  Esperar 400
  Shot (HWin $f) "res-3-relleno"
  Click $f "BtnConfirmar"
  $ok = Dialogo "Reserva registrada"; Esperar 400
  Shot (HWin $ok) "res-4-ok"
  Click $ok "BtnConfirmar"   # «Ver en reservas»
  Esperar 1200
  Shot $h "res-5-listado"
  Comprobar ($win.Current.Name -like "*Reservas") "Lleva al listado de reservas"

  # 4) Cancelar la reserva seleccionada -> confirmación -> aviso con deshacer
  $tabla = Find $win "Tabla"
  $fila = $tabla.GetCurrentPattern([System.Windows.Automation.SelectionPattern]::Pattern).Current.GetSelection()[0]
  Comprobar ($fila.Current.Name -like "*Elena Prieto*") "La reserva nueva queda seleccionada"
  Pulsar ($fila.FindFirst([System.Windows.Automation.TreeScope]::Descendants,
    (New-Object System.Windows.Automation.PropertyCondition($A::NameProperty, "Cancelar reserva"))))
  $conf = Dialogo "Cancelar reserva"; Esperar 400
  Shot (HWin $conf) "res-6-confirmar"
  Click $conf "BtnConfirmar"; Esperar 700
  Shot $h "res-7-cancelada"
  Comprobar ((Find $win "TxtAviso").Current.Name -like "*cancelada*") "Aviso «… cancelada» con Deshacer"
  Click $win "BtnDeshacer"; Esperar 700
  Comprobar ((Find $win "TxtAviso").Current.Name -like "*confirmada de nuevo*") "Deshacer recupera la reserva"
  Shot $h "res-8-deshecha"
}
& "$PSScriptRoot\prueba2.ps1" -Nombre "res" -Acciones $acc -Exe $Exe
