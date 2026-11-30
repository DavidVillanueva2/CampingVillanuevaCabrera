# Base común de las pruebas de interfaz (UI Automation + capturas).
# Uso:  .\prueba2.ps1                     -> abre la app, entra como pcabrera y captura Inicio y Alojamientos
#       .\prueba3.ps1 ... .\prueba8.ps1   -> cada una llama a esta base con sus acciones
#       .\todas.ps1                       -> las ejecuta todas y resume el resultado
# Exe:  por defecto bin\Debug; se puede cambiar con -Exe o con la variable de entorno GESTION_EXE
#       (útil si la app está abierta y el exe de bin está bloqueado: compila con -o a otra carpeta).
# Capturas: en la carpeta Pruebas, o en -Capturas / la variable GESTION_CAPTURAS.
param([string]$Nombre = "aloj", [scriptblock]$Acciones, [string]$Exe, [string]$Capturas)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing
if (-not ("W5" -as [type])) {
Add-Type @"
using System; using System.Runtime.InteropServices;
public class W5 { [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
[DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
[DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint f);
public struct RECT { public int L,T,R,B; } }
"@
}
[W5]::SetProcessDPIAware() | Out-Null

if (-not $Exe) { $Exe = $env:GESTION_EXE }
if (-not $Exe) { $Exe = Join-Path $PSScriptRoot "..\GestionCamping\bin\Debug\net10.0-windows\GestionCamping.exe" }
if (-not $Capturas) { $Capturas = $env:GESTION_CAPTURAS }
if (-not $Capturas) { $Capturas = $PSScriptRoot }
New-Item -ItemType Directory -Force $Capturas | Out-Null
$global:dir = $Capturas
$global:A = [System.Windows.Automation.AutomationElement]
$global:Fallos = New-Object System.Collections.Generic.List[string]
$TS = [System.Windows.Automation.TreeScope]

# ── Utilidades ──
function global:Shot($h, $name) { $r = New-Object W5+RECT; [W5]::GetWindowRect($h, [ref]$r) | Out-Null
  $bmp = New-Object System.Drawing.Bitmap ($r.R-$r.L), ($r.B-$r.T); $g = [System.Drawing.Graphics]::FromImage($bmp)
  $hdc = $g.GetHdc(); [W5]::PrintWindow($h, $hdc, 2) | Out-Null; $g.ReleaseHdc($hdc); $bmp.Save("$global:dir\$name.png"); $g.Dispose(); $bmp.Dispose() }
function global:Find($root, $id) {
  $el = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants,
    (New-Object System.Windows.Automation.PropertyCondition($global:A::AutomationIdProperty, $id)))
  if (-not $el) { throw "No se encuentra el control '$id'" }
  $el }
function global:PorNombre($root, $nombre) {
  $el = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants,
    (New-Object System.Windows.Automation.PropertyCondition($global:A::NameProperty, $nombre)))
  if (-not $el) { throw "No se encuentra el elemento con nombre '$nombre'" }
  $el }
function global:Pulsar($el) { $el.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }
function global:Marcar($el) { $el.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern).Toggle() }
function global:Elegir($el) { $el.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select() }
function global:SetVal($root, $id, $v) { (Find $root $id).GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($v) }
function global:Click($root, $id) { Pulsar (Find $root $id) }
function global:Sel($root, $id) { Elegir (Find $root $id) }
function global:Toggle($root, $id) { Marcar (Find $root $id) }
function global:HWin($el) { [IntPtr]$el.Current.NativeWindowHandle }
function global:Esperar($ms = 600) { Start-Sleep -Milliseconds $ms }

# Ventana de la app cuyo título coincide (admite comodines: "Editar reserva*")
function global:Dialogo($titulo, $intentos = 20) {
  $cond = New-Object System.Windows.Automation.PropertyCondition($global:A::ProcessIdProperty, $global:pidApp)
  # Las ventanas con Owner (diálogos modales) cuelgan de su ventana dueña en el árbol de UI Automation
  $esVentana = New-Object System.Windows.Automation.PropertyCondition($global:A::ControlTypeProperty, [System.Windows.Automation.ControlType]::Window)
  for ($i = 0; $i -lt $intentos; $i++) {
    foreach ($w in $global:A::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $cond)) {
      if ($w.Current.Name -like $titulo) { return $w }
      foreach ($d in $w.FindAll([System.Windows.Automation.TreeScope]::Descendants, $esVentana)) {
        if ($d.Current.Name -like $titulo) { return $d } } }
    Start-Sleep -Milliseconds 300 }
  throw "No aparece la ventana '$titulo'" }

# Elementos de una lista (ListItem) cuyo nombre (ToString del elemento) coincide con el patrón
function global:Elementos($lista, $patron = "*") {
  @($lista.FindAll([System.Windows.Automation.TreeScope]::Descendants,
    (New-Object System.Windows.Automation.PropertyCondition($global:A::ControlTypeProperty, [System.Windows.Automation.ControlType]::ListItem))) |
    Where-Object { $_.Current.Name -like $patron }) }

# Un elemento de una lista virtualizada aunque no esté a la vista (lo hace aparecer); $null si no existe
function global:Elemento($lista, $patron) {
  $visibles = Elementos $lista $patron
  if ($visibles.Count -gt 0) { return $visibles[0] }
  $cont = $lista.GetCurrentPattern([System.Windows.Automation.ItemContainerPattern]::Pattern)
  $it = $cont.FindItemByProperty($null, $null, $null)
  while ($it) {
    try { $it.GetCurrentPattern([System.Windows.Automation.VirtualizedItemPattern]::Pattern).Realize() } catch {}
    if ($it.Current.Name -like $patron) { return $it }
    $it = $cont.FindItemByProperty($it, $null, $null) }
  $null }

# Textos visibles de una ventana (para comprobar mensajes)
function global:Textos($root) {
  @($root.FindAll([System.Windows.Automation.TreeScope]::Descendants,
    (New-Object System.Windows.Automation.PropertyCondition($global:A::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text))) |
    ForEach-Object { $_.Current.Name }) }

function global:Comprobar([bool]$condicion, [string]$que) {
  if ($condicion) { Write-Host "  ✓ $que" -ForegroundColor Green }
  else { Write-Host "  ✗ $que" -ForegroundColor Red; $global:Fallos.Add($que) } }

# ── Arranque y login ──
if (-not (Test-Path $Exe)) { throw "No existe el ejecutable: $Exe (compila antes)" }
Write-Host "[$Nombre] $Exe"
$p = Start-Process $Exe -PassThru
$global:pidApp = $p.Id
try {
  for ($i = 0; $i -lt 30 -and $p.MainWindowHandle -eq 0; $i++) { Start-Sleep -Milliseconds 300; $p.Refresh() }
  $login = $A::FromHandle($p.MainWindowHandle)
  SetVal $login "TxtUsuario" "pcabrera"; SetVal $login "TxtContrasena" "pablo123"; Click $login "BtnEntrar"
  $global:win = Dialogo "Camping Los Pinos · Inicio"   # la principal se abre en Inicio (el login es «· Iniciar sesión»)
  $global:h = HWin $win
  Esperar 1200
  Shot $h "$Nombre-inicio"
  Sel $win "NavAlojamientos"; Esperar 1000
  Shot $h "$Nombre-1"
  if ($Acciones) { & $Acciones }
}
catch {
  $global:Fallos.Add("Error: $($_.Exception.Message)")
  Write-Host "  ✗ ERROR: $($_.Exception.Message)  ($($_.InvocationInfo.ScriptLineNumber))" -ForegroundColor Red
  try { Shot $h "$Nombre-error" } catch {}
}
finally {
  if (-not $p.HasExited) { $p.Kill() }
}
if ($global:Fallos.Count -eq 0) { Write-Host "[$Nombre] OK" -ForegroundColor Green }
else { Write-Host "[$Nombre] FALLOS: $($global:Fallos.Count)" -ForegroundColor Red }
$global:UltimoResultado = $global:Fallos.Count
