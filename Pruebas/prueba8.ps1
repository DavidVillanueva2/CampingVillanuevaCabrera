# Prueba 8: funciones nuevas tras ProblemasUsabilidad.md
#  - Inicio: «Requiere tu atención» y últimas reseñas, con filas que llevan a su pantalla
#  - CRUD de alojamientos: alta con validación, eliminar con confirmación y deshacer
param([string]$Exe)
$acc = {
  function Total { [int](((Textos $win) | Where-Object { $_ -match '^\d+ alojamientos' } | Select-Object -First 1) -replace '^(\d+).*', '$1') }
  function Botones($root, $patron) {
    @($root.FindAll([System.Windows.Automation.TreeScope]::Descendants,
      (New-Object System.Windows.Automation.PropertyCondition($A::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button))) |
      Where-Object { $_.Current.Name -like $patron }) }

  # ── Inicio ──
  Sel $win "NavInicio"; Esperar 900
  Comprobar (((Textos $win) -like "Requiere tu atención*").Count -gt 0) "Inicio muestra «Requiere tu atención»"
  $sinMonitor = Botones $win "*no tiene monitor"
  Comprobar ($sinMonitor.Count -gt 0) "Avisa de actividades sin monitor"
  Comprobar ((Botones $win "Reseña de *").Count -gt 0) "Muestra las últimas reseñas"
  if ($sinMonitor.Count -gt 0) {
    Pulsar $sinMonitor[0]; Esperar 1000
    Comprobar ($win.Current.Name -like "*Actividades") "El aviso lleva a Actividades"
    Shot $h "p8-1-desde-aviso"
  }

  # ── Alta de alojamiento ──
  Sel $win "NavAlojamientos"; Esperar 900
  $total = Total
  Click $win "BtnNuevo"
  $f = Dialogo "Nuevo alojamiento"; Esperar 700
  $codigo = (Find $f "TxtCodigo").GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value
  Comprobar ($codigo -match '^P-\d+$') "Propone el siguiente código libre ($codigo)"
  Click $f "BtnGuardar"; Esperar 500
  Shot (HWin $f) "p8-2-errores"
  Comprobar ((Find $f "TxtResumenErrores").Current.Name -like "Revisa*") "Alta vacía: no deja guardar"
  SetVal $f "TxtNombre" "Parcela Las Acacias"
  SetVal $f "TxtCategoria" "Mediana"
  SetVal $f "TxtSuperficie" "85"
  SetVal $f "TxtPrecioBaja" "20"; SetVal $f "TxtPrecioMedia" "26"; SetVal $f "TxtPrecioAlta" "34"
  SetVal $f "TxtDescripcion" "Parcela llana con sombra de acacias, cerca de los aseos y de la zona infantil."
  Esperar 400
  Shot (HWin $f) "p8-3-relleno"
  Click $f "BtnGuardar"; Esperar 1000
  $c = $null; try { $c = Dialogo "Guardar*" 3 } catch {}
  if ($c) { Click $c "BtnConfirmar"; Esperar 800 }
  Shot $h "p8-4-alta"
  Comprobar ((Find $win "TxtAviso").Current.Name -like "«Parcela Las Acacias» ($codigo) dado de alta*") "Aviso de alta"
  $nuevo = Elemento (Find $win "ListaResultados") "$codigo *"
  Comprobar ($nuevo -and (Total) -eq $total + 1) "Aparece en el inventario ($total -> $(Total))"

  # ── Eliminar y deshacer ──
  if ($nuevo) {
    Elegir $nuevo; Esperar 600
    Click $win "BtnEliminar"
    $c = Dialogo "Eliminar alojamiento"; Esperar 400
    Shot (HWin $c) "p8-5-confirmar"
    Click $c "BtnConfirmar"; Esperar 900
    Comprobar ((Total) -eq $total -and -not (Elemento (Find $win "ListaResultados") "$codigo *")) "Eliminado del inventario"
    Comprobar ((Find $win "TxtAviso").Current.Name -like "*eliminado*") "Aviso con Deshacer"
    Click $win "BtnDeshacer"; Esperar 900
    Comprobar ((Total) -eq $total + 1) "Deshacer lo recupera"
    Shot $h "p8-6-recuperado"
  }

  # ── Un alojamiento con reservas pendientes no se puede eliminar: lo explica y ofrece ver sus reservas ──
  Elegir (Elemento (Find $win "ListaResultados") "B-02*"); Esperar 600
  Click $win "BtnEliminar"
  $c = Dialogo "Eliminar alojamiento"; Esperar 400
  Shot (HWin $c) "p8-7-bloqueado"
  Comprobar (((Textos $c) -like "No se puede eliminar*").Count -gt 0) "Con reservas pendientes, explica que no se puede eliminar"
  Click $c "BtnAtras"; Esperar 500
}
& "$PSScriptRoot\prueba2.ps1" -Nombre "p8" -Acciones $acc -Exe $Exe
