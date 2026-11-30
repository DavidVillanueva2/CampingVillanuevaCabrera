using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using GestionCamping.Servicios;
using GestionCamping.Vistas.Paginas;

namespace GestionCamping.Vistas;

public partial class MainWindow : Window
{
    private static readonly CultureInfo Es = new("es-ES");

    /// <summary>Secciones ya creadas: se reutilizan para conservar su estado (filtros, selección...).</summary>
    private readonly Dictionary<string, UserControl> _secciones = [];

    /// <summary>True cuando ya se ha confirmado el cierre (evita preguntar dos veces).</summary>
    private bool _cierreConfirmado;

    public MainWindow()
    {
        InitializeComponent();
        AjustePantalla.Ajustar(this);
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Close, (_, _) => CerrarSesion()));

        // Atajos Ctrl+1..5 para cambiar de sección
        string[] orden = ["Inicio", "Alojamientos", "Reservas", "Monitores", "Actividades"];
        for (int i = 0; i < orden.Length; i++)
        {
            var seccion = orden[i];
            var comando = new RoutedCommand();
            CommandBindings.Add(new CommandBinding(comando, (_, _) => Navegar(seccion)));
            InputBindings.Add(new KeyBinding(comando, Key.D1 + i, ModifierKeys.Control));
        }

        MostrarDatosUsuario();
        Navegar("Inicio");
    }

    private void MostrarDatosUsuario()
    {
        var usuario = ServicioAutenticacion.UsuarioActual;
        if (usuario is null) return;

        AvatarUsuario.Usuario = usuario;
        TxtNombre.Text = usuario.NombreCompleto;
        TxtCargo.Text = usuario.Cargo;

        var anterior = ServicioAutenticacion.AccesoAnterior;
        TxtUltimoAcceso.Text = anterior is null
            ? "Este es tu primer acceso"
            : $"Último acceso: {anterior.Value.ToString("dddd, d 'de' MMMM 'de' yyyy 'a las' HH:mm", Es)}";

        TxtEstado.Text = $"Sesión iniciada como {usuario.Login}";
        var hoy = DateTime.Today.ToString("dddd, d 'de' MMMM 'de' yyyy", Es);
        TxtFechaHoy.Text = char.ToUpper(hoy[0]) + hoy[1..];
    }

    // ───────────────────────── Navegación ─────────────────────────

    /// <summary>Muestra una sección en el área de contenido y marca su entrada en el menú lateral.</summary>
    public void Navegar(string seccion)
    {
        var boton = seccion switch
        {
            "Alojamientos" => NavAlojamientos,
            "Reservas" => NavReservas,
            "Monitores" => NavMonitores,
            "Actividades" => NavActividades,
            _ => NavInicio
        };
        if (boton.IsChecked == true) MostrarSeccion(seccion);
        else boton.IsChecked = true; // dispara Navegacion_Checked
    }

    /// <summary>Va al listado de reservas y selecciona una reserva concreta.</summary>
    public void MostrarReserva(int id)
    {
        Navegar("Reservas");
        (_secciones["Reservas"] as ReservasView)?.Seleccionar(id);
    }

    /// <summary>Va al listado de reservas con las reservas activas de un alojamiento.</summary>
    public void MostrarReservasDe(string codigoAlojamiento)
    {
        Navegar("Reservas");
        (_secciones["Reservas"] as ReservasView)?.MostrarActivasDe(codigoAlojamiento);
    }

    /// <summary>«Buscar alojamiento y reservar»: va a Alojamientos con fechas y un aviso del siguiente paso.</summary>
    public void IniciarNuevaReserva()
    {
        Navegar("Alojamientos");
        (_secciones["Alojamientos"] as AlojamientosView)?.IniciarNuevaReserva();
    }

    /// <summary>Va a Alojamientos y muestra la ficha de uno concreto.</summary>
    public void MostrarAlojamiento(string codigo)
    {
        Navegar("Alojamientos");
        Dispatcher.BeginInvoke(() => (_secciones["Alojamientos"] as AlojamientosView)?.Seleccionar(codigo),
            System.Windows.Threading.DispatcherPriority.Loaded);
    }

    /// <summary>Va a la sección Actividades y muestra la ficha de una actividad.</summary>
    public void MostrarActividad(int id)
    {
        Navegar("Actividades");
        (_secciones["Actividades"] as ActividadesView)?.Seleccionar(id);
    }

    /// <summary>Va a la sección Monitores y muestra la ficha de un monitor.</summary>
    public void MostrarMonitor(int id)
    {
        Navegar("Monitores");
        (_secciones["Monitores"] as MonitoresView)?.Seleccionar(id);
    }

    private void Navegacion_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is ButtonBase { CommandParameter: string seccion })
            MostrarSeccion(seccion);
    }

    private void MenuIr_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as MenuItem)?.Tag is string seccion) Navegar(seccion);
    }

    /// <summary>Devuelve la vista de una sección, creándola la primera vez (después se reutiliza).</summary>
    private UserControl ObtenerSeccion(string seccion)
    {
        if (!_secciones.TryGetValue(seccion, out var vista))
        {
            vista = seccion switch
            {
                "Alojamientos" => new AlojamientosView(),
                "Reservas" => new ReservasView(),
                "Monitores" => new MonitoresView(),
                "Actividades" => new ActividadesView(),
                _ => new InicioView()
            };
            _secciones[seccion] = vista;
        }
        return vista;
    }

    private void MostrarSeccion(string seccion)
    {
        if (Contenido is null) return; // aún inicializando
        var vista = ObtenerSeccion(seccion);
        Contenido.Content = vista;
        Title = $"Camping Los Pinos · {((ISeccion)vista).Titulo}";

        // Si la ayuda está abierta, pasa a la de la nueva sección
        if (OwnedWindows.OfType<AyudaWindow>().Any()) AyudaWindow.Sincronizar(this, SeccionesAyuda(), IndiceSeccionActual());
    }

    // ───────────────────────── Sesión y salida ─────────────────────────

    private void CerrarSesion_Click(object sender, RoutedEventArgs e) => CerrarSesion();

    private void CerrarSesion()
    {
        bool confirmar = ConfirmacionWindow.Preguntar(this, "Cerrar sesión",
            "¿Quieres cerrar la sesión?",
            "Volverás a la pantalla de inicio de sesión.",
            textoConfirmar: "Cerrar sesión", textoAtras: "Seguir trabajando", destructiva: false, icono: "\uE748");
        if (!confirmar) return;

        ServicioAutenticacion.CerrarSesion();
        new LoginWindow().Show();
        _cierreConfirmado = true;
        Close();
    }

    private void Salir_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (_cierreConfirmado) return;

        // El prototipo no guarda los datos: se avisa de lo que de verdad se pierde al salir
        bool salir = ConfirmacionWindow.Preguntar(this, "Salir",
            "¿Quieres salir de la aplicación?",
            "Al salir se perderán los cambios hechos en esta sesión (el prototipo no guarda los datos).",
            textoConfirmar: "Salir", textoAtras: "Seguir trabajando", destructiva: false, icono: "\uE7E8");

        if (salir)
        {
            _cierreConfirmado = true;
            Application.Current.Shutdown();
        }
        else
        {
            e.Cancel = true;
        }
    }

    // ───────────────────────── Ayuda ─────────────────────────

    private static readonly string[] OrdenSecciones = ["Inicio", "Alojamientos", "Reservas", "Monitores", "Actividades"];

    private const string AyudaGeneral = """
        Atajos generales

        Estos atajos funcionan en cualquier pantalla de la aplicación.

        Atajos: F1 ayuda de la pantalla actual · Ctrl+1…5 cambiar de sección · Ctrl+F buscar · Ctrl+N crear un elemento nuevo · Ctrl+Z deshacer (mientras se ve el aviso inferior) · Supr eliminar el elemento seleccionado · Ctrl+Intro guardar un formulario · Esc cerrar un formulario · Ctrl+L cerrar sesión · Alt+F4 salir

        Los menús y los campos de los formularios también se alcanzan con Alt y la letra subrayada.
        """;

    /// <summary>Todas las secciones de la ayuda, en el mismo orden que el menú lateral, más los atajos generales.</summary>
    private List<SeccionAyuda> SeccionesAyuda()
    {
        var lista = OrdenSecciones.Select(ObtenerSeccion).Cast<ISeccion>()
            .Select(s => new SeccionAyuda(s.Titulo, s.Ayuda)).ToList();
        lista.Add(new SeccionAyuda("Atajos generales", AyudaGeneral));
        return lista;
    }

    private int IndiceSeccionActual() =>
        Contenido.Content is UserControl vista ? Array.IndexOf(OrdenSecciones, _secciones.First(p => p.Value == vista).Key) : 0;

    /// <summary>Ayuda sensible al contexto: abre la de la sección activa en una ventana que no bloquea el trabajo.</summary>
    private void Ayuda_Executed(object sender, ExecutedRoutedEventArgs e) =>
        AyudaWindow.Mostrar(this, SeccionesAyuda(), IndiceSeccionActual());

    private void AcercaDe_Click(object sender, RoutedEventArgs e) =>
        new AcercaDeWindow { Owner = this }.ShowDialog();
}
