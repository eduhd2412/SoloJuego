// Solo Juego - la ventana.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

namespace SoloJuego
{
    public class Ventana : Form
    {
        public event Action Cambio;               // para refrescar la pantalla completa
        public string UltimoMensaje = "";
        Grande grande;
        CheckBox completa = new CheckBox();

        public System.Collections.ObjectModel.ReadOnlyCollection<string> Juegos
        {
            get { return juegos.Items.Cast<string>().ToList().AsReadOnly(); }
        }
        public bool Activo { get { return Nucleo.HayEstado; } }
        public string Seleccionado { get { return juegos.SelectedItem as string; } }
        public string Estado { get { return estado.Text; } }

        public string NombreDe(string juego)
        {
            string n;
            return ajustes.Nombres.TryGetValue(juego, out n) ? n : Caratulas.NombreSugerido(juego);
        }

        Ajustes ajustes = Ajustes.Cargar();
        ListBox juegos = new ListBox();
        ListView programas = new ListView();
        CheckedListBox servicios = new CheckedListBox();
        CheckBox plan = new CheckBox(), prioridad = new CheckBox(), automatico = new CheckBox(), explorador = new CheckBox();
        TextBox registro = new TextBox();
        Label estado = new Label();
        Button jugar, activar, restaurar, actualizar;
        System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer();

        bool ocupado, cargando;
        bool conVentana, tuvoVentana;
        int sinVentana;
        bool enBandeja;           // se salió de la pantalla completa para jugar
        NotifyIcon bandeja = new NotifyIcon();
        string vigilado;          // juego que, al cerrarse, dispara la restauración
        bool visto;               // ya apareció el proceso del juego
        int ausente, presente;
        DateTime limite;
        HashSet<string> ignorados = new HashSet<string>(); // juegos abiertos cuando el usuario restauró a mano

        public const string AvisoMostrar = "SoloJuego_mostrar";
        readonly EventWaitHandle mostrar = new EventWaitHandle(false, EventResetMode.AutoReset, AvisoMostrar);

        public Ventana()
        {
            Text = "Solo Juego 1.1.5 · Edu Gaming";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            ClientSize = new Size(900, 644);
            MinimumSize = new Size(916, 683);
            Font = new Font("Segoe UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;

            estado.SetBounds(12, 10, 876, 28);
            estado.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            estado.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            Titulo("Mis juegos", 12, 44);
            juegos.SetBounds(12, 64, 380, 130);
            juegos.HorizontalScrollbar = true;
            Boton("Agregar juego…", 12, 198, 130, delegate { AgregarJuego(this); });
            Boton("Quitar", 148, 198, 80, delegate { if (juegos.SelectedItem != null) Quitar((string)juegos.SelectedItem); });

            Titulo("Servicios a detener mientras juegas", 12, 236);
            servicios.SetBounds(12, 256, 380, 130);
            servicios.CheckOnClick = true;
            foreach (string[] s in Nucleo.ServiciosDisponibles)
                servicios.Items.Add(s[1], ajustes.Servicios.Contains(s[0]));

            Opcion(prioridad, "Dar prioridad alta al juego", 392, ajustes.Prioridad);
            Opcion(automatico, "Activar solo al detectar un juego de mi lista", 416, ajustes.Automatico);
            Opcion(explorador, "Cerrar el Explorador (barra de tareas y escritorio)", 440, ajustes.Explorador);
            Opcion(plan, "Plan de energía de máximo rendimiento", 464, ajustes.Plan);
            Opcion(completa, "Abrir en pantalla completa", 0, ajustes.Completa);
            completa.Location = new Point(644, 516);
            Button pantalla = Boton("⛶  Pantalla completa", 688, 0, 200, delegate { AbrirGrande(); });
            pantalla.SetBounds(644, 474, 244, 36);
            pantalla.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            Titulo("Programas abiertos (marca los que quieres cerrar)", 404, 44);
            programas.SetBounds(404, 64, 484, 368);
            programas.View = View.Details;
            programas.CheckBoxes = true;
            programas.FullRowSelect = true;
            programas.Columns.Add("Programa", 300);
            programas.Columns.Add("Memoria", 90, HorizontalAlignment.Right);
            programas.Columns.Add("Procesos", 70, HorizontalAlignment.Right);
            programas.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            programas.ItemChecked += MarcaCambiada;
            actualizar = Boton("Actualizar lista", 758, 438, 130, delegate { CargarProgramas(); });
            actualizar.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            jugar = Boton("▶  Jugar", 12, 498, 200, delegate { Jugar(juegos.SelectedItem as string, this); });
            activar = Boton("Activar modo juego", 220, 498, 200, delegate { vigilado = null; Activar(CerrarExplorador); });
            restaurar = Boton("Restaurar todo", 428, 498, 200, delegate { Restaurar(true); });
            jugar.Height = activar.Height = restaurar.Height = 36;
            jugar.Font = restaurar.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            registro.SetBounds(12, 544, 876, 88);
            registro.Multiline = true;
            registro.ReadOnly = true;
            registro.ScrollBars = ScrollBars.Vertical;
            registro.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            Controls.AddRange(new Control[] { estado, juegos, servicios, programas, registro });

            foreach (string j in ajustes.Juegos) juegos.Items.Add(j);
            if (juegos.Items.Count > 0) juegos.SelectedIndex = 0;

            foreach (CheckBox c in new CheckBox[] { plan, prioridad, automatico, explorador, completa })
                c.CheckedChanged += delegate { LeerOpciones(); };
            servicios.ItemCheck += delegate { if (IsHandleCreated) BeginInvoke((Action)LeerOpciones); };
            Activated += delegate { if (!ocupado) RevisarPlan(); };

            reintento.Interval = 20000;
            reintento.Tick += delegate { BuscarPendientes(); };
            reintento.Start();

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Abrir Solo Juego", null, delegate { Volver(); });
            menu.Items.Add("Restaurar todo", null, delegate { Restaurar(true); });
            bandeja.ContextMenuStrip = menu;
            bandeja.Icon = Icon ?? SystemIcons.Application;
            bandeja.Text = "Solo Juego: jugando";
            bandeja.DoubleClick += delegate { Volver(); };

            reloj.Interval = 3000;
            reloj.Tick += Vigilar;

            Shown += delegate
            {
                ThreadPool.RegisterWaitForSingleObject(mostrar, delegate
                {
                    if (!IsDisposed && IsHandleCreated) BeginInvoke((Action)Mostrar);
                }, null, -1, false);
                CargarProgramas();
                reloj.Start();
                Pintar();
                if (Nucleo.HayEstado)
                {
                    Anotar("La última vez no se restauró. Restaurando…");
                    Restaurar(false);
                }
                RevisarPlan();
                BuscarPendientes();
                if (ajustes.Completa) BeginInvoke((Action)AbrirGrande);
            };
            FormClosing += AlCerrar;
        }

        void Titulo(string texto, int x, int y)
        {
            Label l = new Label { Text = texto, AutoSize = true, Location = new Point(x, y) };
            l.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            Controls.Add(l);
        }

        Button Boton(string texto, int x, int y, int ancho, EventHandler click)
        {
            Button b = new Button { Text = texto };
            b.SetBounds(x, y, ancho, 28);
            b.Click += click;
            Controls.Add(b);
            return b;
        }

        void Opcion(CheckBox c, string texto, int y, bool valor)
        {
            c.Text = texto;
            c.AutoSize = true;
            c.Location = new Point(12, y);
            c.Checked = valor;
            Controls.Add(c);
        }

        void Anotar(string texto)
        {
            if (IsDisposed) return;
            if (InvokeRequired) { BeginInvoke((Action)(() => Anotar(texto))); return; }
            // Queda en disco para poder revisar qué pasó con un juego.
            try
            {
                Directory.CreateDirectory(Nucleo.Carpeta);
                File.AppendAllText(Path.Combine(Nucleo.Carpeta, "registro.txt"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + texto + Environment.NewLine);
            }
            catch (Exception) { }
            registro.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + texto + Environment.NewLine);
            UltimoMensaje = texto;
            if (Cambio != null) Cambio();
        }

        void Pintar()
        {
            bool activo = Nucleo.HayEstado;
            estado.Text = ocupado ? "Trabajando…" : activo ? "MODO JUEGO ACTIVO" : "Listo";
            estado.ForeColor = activo ? Color.DarkGreen : Color.Black;
            jugar.Enabled = !ocupado && juegos.Items.Count > 0;
            activar.Enabled = !ocupado && !activo;
            restaurar.Enabled = !ocupado && activo;
            if (Cambio != null) Cambio();
        }

        void CargarProgramas()
        {
            cargando = true;
            programas.Items.Clear();
            foreach (Programa_ p in Nucleo.ProgramasAbiertos())
            {
                ListViewItem i = new ListViewItem(p.Nombre);
                i.SubItems.Add((p.Memoria / 1048576) + " MB");
                i.SubItems.Add(p.Cantidad.ToString());
                i.Checked = ajustes.DebeCerrar(p.Nombre);
                programas.Items.Add(i);
            }
            cargando = false;
        }

        void MarcaCambiada(object s, ItemCheckedEventArgs e)
        {
            // ListView dispara este evento también al llenarse; solo cuentan los clics del usuario.
            if (cargando || !programas.IsHandleCreated || !programas.Focused) return;
            string n = e.Item.Text;
            if (e.Item.Checked) { ajustes.Cerrar.Add(n); ajustes.NoCerrar.Remove(n); }
            else { ajustes.NoCerrar.Add(n); ajustes.Cerrar.Remove(n); }
            ajustes.Guardar();
        }

        void LeerOpciones()
        {
            ajustes.Plan = plan.Checked;
            ajustes.Prioridad = prioridad.Checked;
            ajustes.Automatico = automatico.Checked;
            ajustes.Explorador = explorador.Checked;
            ajustes.Completa = completa.Checked;
            ajustes.Servicios.Clear();
            for (int i = 0; i < servicios.Items.Count; i++)
                if (servicios.GetItemChecked(i)) ajustes.Servicios.Add(Nucleo.ServiciosDisponibles[i][0]);
            ajustes.Juegos = juegos.Items.Cast<string>().ToList();
            ajustes.Guardar();
        }

        // Si el plan máximo ya está puesto, la opción no hace falta.
        void RevisarPlan()
        {
            if (!Nucleo.HayEstado) plan.Visible = !Nucleo.PlanMaximoActivo();
        }

        void AbrirGrande()
        {
            if (grande != null) return;
            DialogResult r;
            using (grande = new Grande(this))
            {
                Hide();
                r = grande.ShowDialog();
            }
            grande = null;
            if (r == DialogResult.Ignore)
            {
                enBandeja = true;
                bandeja.Visible = true;
                return;
            }
            Show();
            Activate();
            if (r == DialogResult.Retry) Anotar("Cambia lo que quieras y pulsa «Pantalla completa» para volver.");
        }

        // Si el juego se lanzó desde la pantalla completa, se deja solo el icono junto al reloj.
        void Guardarse()
        {
            if (grande != null) grande.DialogResult = DialogResult.Ignore;
        }

        // Vuelve a la pantalla completa, en el mismo juego.
        void Volver()
        {
            if (!enBandeja || IsDisposed) return;
            enBandeja = false;
            bandeja.Visible = false;
            AbrirGrande();
        }

        void Mostrar()
        {
            if (enBandeja) { Volver(); return; }
            Form f = grande != null ? (Form)grande : this;
            if (f.WindowState == FormWindowState.Minimized) f.WindowState = FormWindowState.Normal;
            f.Activate();
        }

        public string AgregarJuego(IWin32Window padre)
        {
            using (OpenFileDialog d = new OpenFileDialog { Filter = "Juegos (*.exe;*.bat;*.cmd)|*.exe;*.bat;*.cmd", Title = "Elige el .exe o .bat del juego" })
            {
                if (d.ShowDialog(padre) != DialogResult.OK) return null;
                string juego = d.FileName;
                string nombre = Pregunta.Nombre(padre, Caratulas.NombreSugerido(juego));
                if (nombre == null) return null;
                if (!juegos.Items.Contains(juego)) juegos.Items.Add(juego);
                juegos.SelectedItem = juego;
                ajustes.Nombres[juego] = nombre;
                LeerOpciones();
                Pintar();
                BuscarCaratula(juego);
                return juego;
            }
        }

        // Las descargas van aparte para no congelar la pantalla. Si no hay internet se reintenta solo.
        bool buscando;
        readonly HashSet<string> sinCaratula = new HashSet<string>();  // no existen en la tienda
        System.Windows.Forms.Timer reintento = new System.Windows.Forms.Timer();

        void BuscarCaratula(string juego)
        {
            sinCaratula.Remove(juego);
            Caratulas.Borrar(juego);
            if (grande != null) grande.Recargar(juego);
            BuscarPendientes();
        }

        void BuscarPendientes()
        {
            if (buscando || Nucleo.HayEstado) return;
            var faltan = Juegos.Where(j => !File.Exists(Caratulas.Ruta(j)) && !sinCaratula.Contains(j))
                .Select(j => new KeyValuePair<string, string>(j, NombreDe(j))).ToList();
            if (faltan.Count == 0) return;
            buscando = true;
            bool sinInternet = false;
            BackgroundWorker w = new BackgroundWorker { WorkerReportsProgress = true };
            w.DoWork += delegate
            {
                foreach (var j in faltan)
                {
                    Caratulas.Resultado r = Caratulas.Descargar(j.Key, j.Value);
                    if (r == Caratulas.Resultado.SinInternet) { sinInternet = true; return; }
                    w.ReportProgress((int)r, j);
                }
            };
            w.ProgressChanged += (s, e) =>
            {
                var j = (KeyValuePair<string, string>)e.UserState;
                if (e.ProgressPercentage == (int)Caratulas.Resultado.Lista)
                {
                    Anotar("Carátula lista: " + j.Value);
                    if (grande != null) grande.Recargar(j.Key);
                }
                else
                {
                    sinCaratula.Add(j.Key);
                    Anotar("No encontré carátula para " + j.Value + ". Clic derecho para cambiar el nombre.");
                }
            };
            w.RunWorkerCompleted += delegate
            {
                buscando = false;
                if (sinInternet) Anotar("Sin internet: las carátulas se añadirán cuando vuelva.");
                // Por si se agregó un juego mientras tanto.
                else BuscarPendientes();
            };
            w.RunWorkerAsync();
        }

        public void Renombrar(string juego, IWin32Window padre)
        {
            string nombre = Pregunta.Nombre(padre, NombreDe(juego));
            if (nombre == null) return;
            ajustes.Nombres[juego] = nombre;
            ajustes.Guardar();
            BuscarCaratula(juego);
        }

        public void ElegirImagen(string juego, IWin32Window padre)
        {
            using (OpenFileDialog d = new OpenFileDialog { Filter = "Imágenes (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp" })
            {
                if (d.ShowDialog(padre) != DialogResult.OK) return;
                try { Caratulas.Poner(juego, File.ReadAllBytes(d.FileName)); }
                catch (Exception ex) { Anotar("No se pudo usar la imagen: " + ex.Message); }
                if (grande != null) grande.Recargar(juego);
            }
        }

        public void Quitar(string juego)
        {
            juegos.Items.Remove(juego);
            ajustes.Nombres.Remove(juego);
            Caratulas.Borrar(juego);
            LeerOpciones();
            Pintar();
        }

        public void RestaurarAMano() { Restaurar(true); }

        void EnSegundoPlano(Action trabajo, Action despues)
        {
            ocupado = true;
            Pintar();
            BackgroundWorker w = new BackgroundWorker();
            w.DoWork += delegate { trabajo(); };
            w.RunWorkerCompleted += (s, e) =>
            {
                ocupado = false;
                if (e.Error != null) Anotar("Error: " + e.Error.Message);
                Pintar();
                CargarProgramas();
                if (despues != null && e.Error == null) despues();
            };
            w.RunWorkerAsync();
        }

        void Activar(Action despues)
        {
            if (ocupado) return;
            LeerOpciones();
            double antes = Nucleo.RamLibreGB();
            EnSegundoPlano(() => Nucleo.Activar(ajustes, Anotar), () =>
            {
                double ahora = Nucleo.RamLibreGB();
                if (ahora > 0) Anotar(string.Format("RAM libre: {0:0.0} GB → {1:0.0} GB", antes, ahora));
                if (despues != null) despues();
            });
        }

        void CerrarExplorador()
        {
            if (explorador.Checked) Nucleo.CerrarExplorador(Anotar);
            Pintar();
        }

        void Restaurar(bool aMano)
        {
            if (ocupado) return;
            if (aMano)
                foreach (string j in ajustes.Juegos)
                    if (Nucleo.EstaAbierto(j)) ignorados.Add(j);
            vigilado = null;
            EnSegundoPlano(() => Nucleo.Restaurar(Anotar), () => BeginInvoke((Action)Volver));
        }

        public void Jugar(string juego, IWin32Window padre)
        {
            if (ocupado) return;
            if (juego == null) { MessageBox.Show(padre, "Selecciona un juego de la lista."); return; }
            if (!File.Exists(Nucleo.RutaReal(juego))) { MessageBox.Show(padre, "No se encuentra el archivo del juego."); return; }
            juegos.SelectedItem = juego;
            Action abrir = () =>
            {
                ignorados.Remove(juego);
                Vigilar(juego);
                if (!Nucleo.EstaAbierto(juego))
                {
                    Anotar("Abriendo: " + juego);
                    Nucleo.Abrir(Nucleo.RutaReal(juego));
                }
            };
            if (Nucleo.HayEstado) abrir(); else Activar(abrir);
        }

        void Vigilar(string juego)
        {
            vigilado = juego;
            visto = false;
            ausente = 0;
            presente = 0;
            limite = DateTime.Now.AddMinutes(3);
            tuvoVentana = false;
            sinVentana = 0;
            if (grande != null) BeginInvoke((Action)Guardarse);
        }

        bool mirando;

        // Revisar procesos (sobre todo los .bat) tarda: se hace aparte para no trabar la pantalla.
        void Vigilar(object s, EventArgs e)
        {
            if (ocupado || mirando) return;
            List<string> lista = juegos.Items.Cast<string>().ToList();
            if (vigilado != null && !lista.Contains(vigilado)) lista.Add(vigilado);
            mirando = true;
            BackgroundWorker w = new BackgroundWorker();
            string actual = vigilado;
            w.DoWork += (a, b) => { b.Result = new HashSet<string>(lista.Where(j => Nucleo.EstaAbierto(j)
                || (j == actual && Nucleo.HayProcesoEnCarpeta(j))));
                conVentana = actual != null && Nucleo.TieneVentanaElJuego(actual); };
            w.RunWorkerCompleted += (a, b) =>
            {
                mirando = false;
                if (b.Error == null && !ocupado && !IsDisposed) Decidir((HashSet<string>)b.Result);
            };
            w.RunWorkerAsync();
        }

        void Decidir(HashSet<string> abiertos)
        {
            ignorados.RemoveWhere(j => !abiertos.Contains(j));

            if (!Nucleo.HayEstado)
            {
                if (!automatico.Checked) return;
                string abierto = juegos.Items.Cast<string>().FirstOrDefault(j => !ignorados.Contains(j) && abiertos.Contains(j));
                if (abierto == null) return;
                Anotar("Juego detectado: " + Path.GetFileName(abierto));
                Activar(() => Vigilar(abierto));
                return;
            }

            if (vigilado == null) return;
            if (abiertos.Contains(vigilado))
            {
                if (conVentana) { tuvoVentana = true; sinVentana = 0; }
                else if (tuvoVentana && ++sinVentana >= 8)
                {
                    Anotar("Juego cerrado (quedó un proceso sin ventana).");
                    ignorados.Add(vigilado);
                    Restaurar(false);
                    return;
                }
                visto = true;
                ausente = 0;
                if (prioridad.Checked) Nucleo.PonerPrioridad(vigilado);
                // Unos 9 segundos con el juego en marcha antes de cerrar el Explorador.
                if (++presente == 3) CerrarExplorador();
            }
            // Se esperan unos 24 segundos: algunos juegos se reinician al arrancar.
            else if (visto ? ++ausente >= 8 : DateTime.Now > limite)
            {
                Anotar(visto ? "Juego cerrado." : "El juego no llegó a abrirse.");
                Restaurar(false);
            }
        }

        void AlCerrar(object s, FormClosingEventArgs e)
        {
            if (ocupado && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                return;
            }
            reloj.Stop();
            bandeja.Visible = false;
            bandeja.Dispose();
            LeerOpciones();
            // Si Windows se está apagando, la tarea de inicio de sesión restaura después.
            if (Nucleo.HayEstado && e.CloseReason == CloseReason.UserClosing) Nucleo.Restaurar(Anotar);
        }
    }

    static class Inicio
    {
        static void Presentacion()
        {
            Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("splash.png");
            if (s == null) return;
            using (s)
            using (Image imagen = Image.FromStream(s))
            using (Form f = new Form())
            using (System.Windows.Forms.Timer t = new System.Windows.Forms.Timer())
            {
                f.FormBorderStyle = FormBorderStyle.None;
                f.StartPosition = FormStartPosition.CenterScreen;
                f.ClientSize = imagen.Size;
                f.BackgroundImage = imagen;
                f.BackgroundImageLayout = ImageLayout.Stretch;
                t.Interval = 2500;
                t.Tick += delegate { f.Close(); };
                f.Click += delegate { f.Close(); };
                t.Start();
                f.ShowDialog();
            }
        }

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool restaurarSolo = args.Contains("--restaurar");

            if (Environment.OSVersion.Platform == PlatformID.Win32NT &&
                !new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
            {
                try
                {
                    Process.Start(new ProcessStartInfo(Application.ExecutablePath, restaurarSolo ? "--restaurar" : "")
                        { UseShellExecute = true, Verb = "runas" });
                }
                catch (Win32Exception) { MessageBox.Show("Solo Juego necesita permiso de administrador para detener servicios."); }
                return;
            }

            bool nuevo;
            using (Mutex m = new Mutex(true, "SoloJuego_unico", out nuevo))
            {
                if (!nuevo)
                {
                    // Volver a abrirlo trae de vuelta el que está oculto junto al reloj.
                    if (!restaurarSolo)
                    {
                        EventWaitHandle aviso;
                        if (EventWaitHandle.TryOpenExisting(Ventana.AvisoMostrar, out aviso)) { aviso.Set(); aviso.Close(); }
                        else MessageBox.Show("Solo Juego ya está abierto.");
                    }
                    return;
                }
                if (restaurarSolo)
                {
                    Thread.Sleep(45000); // deja que Windows abra primero sus programas de inicio
                    if (Nucleo.HayEstado) Nucleo.Restaurar(t => { });
                    return;
                }
                Presentacion();
                Application.Run(new Ventana());
            }
        }
    }
}
