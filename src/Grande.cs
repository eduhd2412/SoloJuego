// Solo Juego - pantalla completa estilo consola, para teclado, ratón o mando.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SoloJuego
{
    public class Grande : Form
    {
        static readonly Color Cian = Color.FromArgb(0, 229, 255), Rosa = Color.FromArgb(255, 46, 136), Noche = Color.FromArgb(9, 10, 24);

        readonly Ventana motor;
        // Todo lo pesado se dibuja una vez y se guarda; en cada cuadro solo se copia.
        class Tarjeta { public Bitmap Normal, Grande; }
        readonly Dictionary<string, Tarjeta> tarjetasHechas = new Dictionary<string, Tarjeta>();
        readonly System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer();
        readonly System.Diagnostics.Stopwatch crono = System.Diagnostics.Stopwatch.StartNew();
        readonly float[,] particulas = new float[40, 4]; // x, y, velocidad, tamaño
        readonly Image logo;
        IList<string> juegos;
        Bitmap fondo, aro, engrane, giro, titulo, barra, textoVelo;
        string claveTitulo, claveBarra, claveVelo;
        readonly LienzoGdi clasico = new LienzoGdi();
        LienzoDx dx;
        Lienzo lienzo;
        string fondoDe = "?";
        float pos, entrada, t, aviso, ultimo;
        string textoAviso = "";
        int elegido;
        ushort botonesAntes;
        float repetir;
        Rectangle engranaje, salir, restaurar, jugar;
        readonly List<KeyValuePair<int, Rectangle>> tarjetas = new List<KeyValuePair<int, Rectangle>>();
        // Arrastre con el ratón
        bool pulsado, arrastrando;
        int inicioX, ultimoX;
        float inicioPos, velocidad, ultimoMovimiento;

        public Grande(Ventana motor)
        {
            this.motor = motor;
            Text = "Solo Juego";
            Icon = motor.Icon;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.FromControl(motor).Bounds;
            BackColor = Noche;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            lienzo = clasico;
            KeyPreview = true;
            Random azar = new Random(7);
            for (int i = 0; i < particulas.GetLength(0); i++)
            {
                particulas[i, 0] = (float)azar.NextDouble();
                particulas[i, 1] = (float)azar.NextDouble();
                particulas[i, 2] = .025f + (float)azar.NextDouble() * .06f;
                particulas[i, 3] = 2 + (float)azar.NextDouble() * 2;
            }
            var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png");
            if (s != null) logo = Image.FromStream(s);
            juegos = motor.Juegos;
            elegido = Math.Max(0, juegos.IndexOf(motor.Seleccionado));
            pos = elegido;
            reloj.Interval = 15;
            reloj.Tick += delegate { Paso(); };
            reloj.Start();
            motor.Cambio += Repintar;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return;
            dx = LienzoDx.Crear(Handle, ClientSize.Width, ClientSize.Height);
            if (dx == null) return;
            lienzo = dx;
            SetStyle(ControlStyles.OptimizedDoubleBuffer, false);
            SetStyle(ControlStyles.Opaque, true);
            UpdateStyles();
            Application.Idle += Bucle;
        }

        // Con DirectX se dibuja al ritmo del monitor mientras no haya mensajes pendientes.
        [StructLayout(LayoutKind.Sequential)]
        struct Mensaje { public IntPtr Ventana; public uint Numero; public IntPtr W, L; public uint Hora; public Point Punto; }
        [DllImport("user32.dll")] static extern bool PeekMessage(out Mensaje m, IntPtr ventana, uint desde, uint hasta, uint quitar);

        void Bucle(object s, EventArgs e)
        {
            Mensaje m;
            System.Diagnostics.Stopwatch cuadro = new System.Diagnostics.Stopwatch();
            while (dx != null && !IsDisposed && Visible && Form.ActiveForm == this && !PeekMessage(out m, IntPtr.Zero, 0, 0, 0))
            {
                cuadro.Reset();
                cuadro.Start();
                Avanzar();
                int r = DibujarDx();
                // Sin sincronización vertical (o tapada) no se deja girar el procesador sin parar.
                if (r == 1) System.Threading.Thread.Sleep(50);
                else if (cuadro.ElapsedMilliseconds < 6) System.Threading.Thread.Sleep(8);
            }
        }

        int DibujarDx()
        {
            if (dx == null) return -1;
            if (!dx.Ajustar(ClientSize)) { SinDirectX(); return -1; }
            PrepararFondo();
            dx.Empezar();
            Escena();
            int r = dx.Terminar();
            if (r < 0) SinDirectX();
            return r;
        }

        void SinDirectX()
        {
            Application.Idle -= Bucle;
            dx.Dispose();
            dx = null;
            lienzo = clasico;
            SetStyle(ControlStyles.Opaque, false);
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            UpdateStyles();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (dx != null) SinDirectX(); // DirectX estaba atado a esa ventana
            base.OnHandleDestroyed(e);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { if (dx == null) base.OnPaintBackground(e); }

        // Ocupa siempre la pantalla completa, aunque cambie la resolución.
        void Encajar()
        {
            if (!Visible || !IsHandleCreated) return;
            Rectangle pantalla = Screen.FromHandle(Handle).Bounds;
            if (Bounds != pantalla) Bounds = pantalla;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Encajar();
            // Al volver de un juego, quedar delante.
            TopMost = true;
            TopMost = false;
            Activate();
        }

        // Al cambiar el tamaño se vuelve a dibujar todo a la nueva medida.
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (tarjetasHechas == null) return;
            foreach (Tarjeta c in tarjetasHechas.Values) Soltar(c);
            tarjetasHechas.Clear();
            Tirar(ref fondo); Tirar(ref aro); Tirar(ref engrane); Tirar(ref giro);
            Tirar(ref titulo); Tirar(ref barra); Tirar(ref textoVelo);
            Invalidate();
        }

        void Tirar(ref Bitmap b)
        {
            if (b == null) return;
            lienzo.Olvidar(b);
            b.Dispose();
            b = null;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            reloj.Dispose();
            Application.Idle -= Bucle;
            motor.Cambio -= Repintar;
            foreach (Tarjeta c in tarjetasHechas.Values) Soltar(c);
            Tirar(ref fondo); Tirar(ref aro); Tirar(ref engrane); Tirar(ref giro);
            Tirar(ref titulo); Tirar(ref barra); Tirar(ref textoVelo);
            if (dx != null) { dx.Dispose(); dx = null; }
            if (logo != null) logo.Dispose();
            base.OnFormClosed(e);
        }

        void Soltar(Tarjeta c) { lienzo.Olvidar(c.Normal); lienzo.Olvidar(c.Grande); c.Normal.Dispose(); c.Grande.Dispose(); }

        void Repintar()
        {
            if (IsDisposed) return;
            juegos = motor.Juegos;
            Invalidate();
        }

        public void Recargar(string juego)
        {
            Tarjeta c;
            if (tarjetasHechas.TryGetValue(juego, out c)) { Soltar(c); tarjetasHechas.Remove(juego); }
            juegos = motor.Juegos;
            fondoDe = "?";
            Invalidate();
        }

        float E { get { return Math.Max(0.6f, ClientSize.Height / 900f); } }
        int Ancho { get { return (int)(230 * E); } }
        int Alto { get { return (int)(345 * E); } }
        int Total { get { return juegos.Count + 1; } } // el último es el «+»
        Font Letra(float tam, FontStyle estilo) { return new Font("Segoe UI", tam * E, estilo, GraphicsUnit.Pixel); }

        // ---------- Animación ----------
        float revisado;

        void Paso()
        {
            float momento = (float)crono.Elapsed.TotalSeconds;
            if (momento - revisado > 1) { revisado = momento; if (Form.ActiveForm == this) Encajar(); }
            // Con DirectX y la ventana delante, el bucle ya se encarga.
            if (dx != null && Form.ActiveForm == this) { DibujarDx(); Avanzar(); }
            else if (Avanzar()) { if (dx == null) Invalidate(); else DibujarDx(); }
        }

        bool Avanzar()
        {
            float ahora = (float)crono.Elapsed.TotalSeconds, dt = Math.Min(.05f, ahora - ultimo);
            ultimo = ahora;
            LeerMando(ahora);
            // Con el juego delante no se dibuja nada: no se le quita rendimiento.
            if (motor.Activo && Form.ActiveForm != this) return false;
            t += dt;
            if (!arrastrando)
            {
                pos += (elegido - pos) * (1 - (float)Math.Exp(-12 * dt));
                if (Math.Abs(elegido - pos) < .002f) pos = elegido;
            }
            entrada = Math.Min(1, entrada + dt * 1.8f);
            if (aviso > 0) aviso -= dt;
            for (int i = 0; i < particulas.GetLength(0); i++)
            {
                particulas[i, 1] -= particulas[i, 2] * dt;
                if (particulas[i, 1] < 0) particulas[i, 1] += 1;
            }
            return true;
        }

        // ---------- Imágenes ----------
        static Bitmap Nueva(int ancho, int alto) { return new Bitmap(ancho, alto, PixelFormat.Format32bppPArgb); }

        // Margen alrededor de la tarjeta elegida para su resplandor.
        int Margen { get { return (int)(24 * E); } }

        Tarjeta Hacer(string juego)
        {
            Tarjeta c;
            if (tarjetasHechas.TryGetValue(juego, out c)) return c;
            int w = (int)(Ancho * 1.24f), h = (int)(Alto * 1.24f), m = Margen;
            using (Bitmap cara = Nueva(w, h))
            {
                using (Graphics g = Graphics.FromImage(cara)) Cara(g, juego, new Rectangle(0, 0, w, h));
                c = new Tarjeta { Grande = Nueva(w + 2 * m, h + 2 * m), Normal = Nueva(Ancho, Alto) };
                for (int k = 0; k < 2; k++)
                {
                    bool viva = k == 0;
                    using (Graphics g = Graphics.FromImage(viva ? c.Grande : c.Normal))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        RectangleF r = viva ? new RectangleF(m, m, w, h) : new RectangleF(1, 1, Ancho - 2, Alto - 2);
                        using (GraphicsPath borde = Redondo(r, 14 * E))
                        using (TextureBrush textura = new TextureBrush(cara, WrapMode.Clamp))
                        {
                            if (viva)
                                for (int n = 3; n >= 1; n--)
                                    using (Pen p = new Pen(Color.FromArgb(40, Cian), n * 7 * E)) g.DrawPath(p, borde);
                            textura.TranslateTransform(r.X, r.Y);
                            textura.ScaleTransform(r.Width / w, r.Height / h);
                            g.FillPath(textura, borde);
                            if (!viva)
                                using (Brush sombra = new SolidBrush(Color.FromArgb(110, Noche))) g.FillPath(sombra, borde);
                            using (Pen p = new Pen(viva ? Cian : Color.FromArgb(60, Color.White), (viva ? 4 : 1.5f) * E)) g.DrawPath(p, borde);
                        }
                    }
                }
            }
            return tarjetasHechas[juego] = c;
        }

        // El contenido de una tarjeta; juego vacío es la casilla «+».
        void Cara(Graphics g, string juego, Rectangle r)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            using (Image img = juego.Length == 0 ? null : Caratulas.Cargar(juego))
            {
                if (img != null)
                {
                    Llenar(g, img, r);
                    if (img.Width > img.Height) // las horizontales se muestran completas
                    {
                        using (Brush sombra = new SolidBrush(Color.FromArgb(170, Noche))) g.FillRectangle(sombra, r);
                        int alto = img.Height * r.Width / img.Width;
                        g.DrawImage(img, 0, (r.Height - alto) / 2, r.Width, alto);
                    }
                    return;
                }
            }
            string n = juego.Length == 0 ? "+" : motor.NombreDe(juego);
            using (StringFormat centro = Centrado())
            using (Font nombre = Letra(27, FontStyle.Bold))
            using (Font gigante = Letra(juego.Length == 0 ? 160 : 110, FontStyle.Bold))
            using (Brush fondoTarjeta = new LinearGradientBrush(r, juego.Length == 0 ? Color.FromArgb(40, 46, 90) : ColorDe(n, 190), Noche, 70f))
            using (Brush tenue = new SolidBrush(Color.FromArgb(juego.Length == 0 ? 255 : 70, Color.White)))
            {
                g.FillRectangle(fondoTarjeta, r);
                g.DrawString(n.Substring(0, 1).ToUpper(), gigante, tenue, new RectangleF(r.X, r.Y, r.Width, r.Height * .6f), centro);
                g.DrawString(juego.Length == 0 ? "AGREGAR JUEGO" : n.ToUpper(), nombre, Brushes.White,
                    new RectangleF(r.X + 10, r.Y + r.Height * .55f, r.Width - 20, r.Height * .4f), centro);
            }
        }

        static StringFormat Centrado()
        {
            return new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
        }

        static void Llenar(Graphics g, Image img, Rectangle r)
        {
            float k = Math.Max((float)r.Width / img.Width, (float)r.Height / img.Height);
            RectangleF o = new RectangleF((img.Width - r.Width / k) / 2, (img.Height - r.Height / k) / 2, r.Width / k, r.Height / k);
            g.DrawImage(img, r, o, GraphicsUnit.Pixel);
        }

        static Color ColorDe(string nombre, int brillo)
        {
            int h = 0;
            foreach (char c in nombre) h = unchecked(h * 31 + c);
            Color[] c2 = { Cian, Rosa, Color.FromArgb(140, 82, 255), Color.FromArgb(255, 160, 0), Color.FromArgb(0, 230, 118) };
            Color b = c2[(h & 0x7fffffff) % c2.Length];
            return Color.FromArgb(b.R * brillo / 255, b.G * brillo / 255, b.B * brillo / 255);
        }

        // Fondo fijo: carátula desenfocada, líneas de la rejilla, logo y ayuda de botones.
        void PrepararFondo()
        {
            bool quieto = !arrastrando && Math.Abs(elegido - pos) < .4f;
            string juego = elegido < juegos.Count ? juegos[elegido] : "";
            if (fondo != null && fondo.Size == ClientSize && (juego == fondoDe || !quieto)) return;
            fondoDe = juego;
            if (fondo == null || fondo.Size != ClientSize)
            {
                Tirar(ref fondo);
                fondo = Nueva(ClientSize.Width, ClientSize.Height);
            }
            int W = ClientSize.Width, H = ClientSize.Height;
            Rectangle todo = new Rectangle(0, 0, W, H);
            using (Graphics g = Graphics.FromImage(fondo))
            using (StringFormat centro = Centrado())
            {
                using (Image img = juego.Length == 0 ? null : Caratulas.Cargar(juego))
                {
                    if (img != null)
                        using (Bitmap mini = new Bitmap(24, 14))
                        using (Bitmap media = new Bitmap(192, 112))
                        {
                            using (Graphics m = Graphics.FromImage(mini)) Llenar(m, img, new Rectangle(0, 0, 24, 14));
                            using (Graphics m = Graphics.FromImage(media))
                            {
                                m.InterpolationMode = InterpolationMode.HighQualityBilinear;
                                m.PixelOffsetMode = PixelOffsetMode.HighQuality;
                                m.DrawImage(mini, 0, 0, 192, 112);
                            }
                            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            g.DrawImage(media, todo);
                        }
                    else
                        using (Brush d = new LinearGradientBrush(todo, ColorDe(juego, 110), Noche, 35f)) g.FillRectangle(d, todo);
                }
                using (Brush velo = new LinearGradientBrush(new Rectangle(0, -1, W, H + 2), Color.FromArgb(150, Noche), Color.FromArgb(245, Noche), 90f))
                    g.FillRectangle(velo, todo);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                using (Pen p = new Pen(Color.FromArgb(48, Rosa), 1.5f * E))
                    for (int i = -10; i <= 10; i++)
                        g.DrawLine(p, W / 2f + i * W * .025f, H * .74f, W / 2f + i * W * .14f, H);
                float x = 48 * E;
                if (logo != null)
                {
                    g.DrawImage(logo, 36 * E, 14 * E, 118 * E * logo.Width / logo.Height, 118 * E);
                    x = 36 * E + 118 * E * logo.Width / logo.Height + 16 * E;
                }
                using (Font titulo = Letra(34, FontStyle.Bold)) g.DrawString("SOLO JUEGO", titulo, Brushes.White, x, 40 * E);
                Ayuda(g, H, centro);
            }
            lienzo.Olvidar(fondo); // se redibujó: hay que volver a subirlo
        }

        // ---------- Dibujo ----------
        static GraphicsPath Redondo(RectangleF r, float radio)
        {
            GraphicsPath p = new GraphicsPath();
            float d = radio * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (ClientSize.Width < 50) return;
            if (dx != null) { DibujarDx(); return; }
            PrepararFondo();
            clasico.G = e.Graphics;
            e.Graphics.InterpolationMode = InterpolationMode.Low;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighSpeed;
            Escena();
        }

        float Separacion { get { return Ancho + 34 * E; } }

        void Escena()
        {
            int W = ClientSize.Width, H = ClientSize.Height;
            elegido = Math.Max(0, Math.Min(elegido, Total - 1));
            lienzo.Imagen(fondo, 0, 0);

            float horizonte = H * .74f;
            for (int i = 0; i < 9; i++)
            {
                float k = (i + (t * .6f) % 1) / 9f;
                float y = horizonte + (H - horizonte) * k * k;
                lienzo.Linea(0, y, W, y, Color.FromArgb(48, Rosa));
            }
            for (int i = 0; i < particulas.GetLength(0); i++)
                lienzo.Rect(particulas[i, 0] * W, particulas[i, 1] * H, particulas[i, 3], particulas[i, 3],
                    Color.FromArgb(110, i % 3 == 0 ? Rosa : Cian));

            Carrusel(W);
            Titulo(W);
            Barra(W);
            if (aviso > 0) Velo(W, H);
        }

        void Carrusel(int W)
        {
            tarjetas.Clear();
            float medio = W / 2f, y = 170 * E, sube = 1 - (float)Math.Pow(1 - entrada, 3);
            for (int i = 0; i < Total; i++)
            {
                float d = i - pos, cerca = Math.Max(0, 1 - Math.Abs(d));
                float x = medio + d * Separacion + Math.Max(-1, Math.Min(1, d)) * 34 * E;
                float escala = 1 + .24f * cerca;
                RectangleF r = new RectangleF(x - Ancho * escala / 2, y + (1.24f - escala) * Alto / 2 + (1 - sube) * (120 + 40 * i % 200) * E,
                    Ancho * escala, Alto * escala);
                if (r.Right < 0 || r.Left > W) continue;
                tarjetas.Add(new KeyValuePair<int, Rectangle>(i, Rectangle.Round(r)));
                Tarjeta c = Hacer(i < juegos.Count ? juegos[i] : "");
                if (cerca > .5f)
                {
                    float m = Margen * escala / 1.24f;
                    lienzo.Imagen(c.Grande, r.X - m, r.Y - m, r.Width + 2 * m, r.Height + 2 * m, 1, 0);
                }
                else lienzo.Imagen(c.Normal, r.X, r.Y, r.Width, r.Height, 1, 0);
                if (cerca > .999f) // contorno que late
                {
                    PrepararAro((int)r.Width, (int)r.Height);
                    lienzo.Imagen(aro, r.X - 10 * E, r.Y - 10 * E, aro.Width, aro.Height, .45f + .4f * (float)Math.Sin(t * 4), 0);
                }
            }
        }

        static Graphics Pintor(Bitmap b)
        {
            Graphics g = Graphics.FromImage(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            return g;
        }

        void PrepararAro(int ancho, int alto)
        {
            int w = ancho + (int)(20 * E), h = alto + (int)(20 * E);
            if (aro != null && aro.Width == w && aro.Height == h) return;
            Tirar(ref aro);
            aro = Nueva(w, h);
            using (Graphics g = Pintor(aro))
            using (GraphicsPath borde = Redondo(new RectangleF(4 * E, 4 * E, w - 8 * E, h - 8 * E), 18 * E))
            using (Pen p = new Pen(Cian, 3 * E)) g.DrawPath(p, borde);
        }

        // Nombre del juego y botón: solo se redibuja cuando cambian.
        void Titulo(int W)
        {
            float y = 170 * E + Alto * 1.24f + 26 * E;
            bool agregar = elegido >= juegos.Count;
            string nombre = agregar ? "Agrega un juego" : motor.NombreDe(juegos[elegido]);
            jugar = new Rectangle((int)(W / 2f - 130 * E), (int)(y + 78 * E), (int)(260 * E), (int)(62 * E));
            if (titulo == null || claveTitulo != nombre)
            {
                claveTitulo = nombre;
                Tirar(ref titulo);
                titulo = Nueva(W, (int)(145 * E));
                using (Graphics g = Pintor(titulo))
                using (StringFormat centro = Centrado())
                using (Font grande = Letra(46, FontStyle.Bold))
                using (Font f = Letra(28, FontStyle.Bold))
                using (Brush b = new SolidBrush(Color.FromArgb(214, 24, 110)))
                {
                    g.DrawString(nombre, grande, Brushes.White, new RectangleF(40 * E, 0, W - 80 * E, 66 * E), centro);
                    RectangleF boton = new RectangleF(W / 2f - 130 * E, 78 * E, 260 * E, 62 * E);
                    using (GraphicsPath p = Redondo(boton, 30 * E)) g.FillPath(b, p);
                    float cx = boton.X + 68 * E, cy = boton.Y + boton.Height / 2;
                    if (!agregar)
                        g.FillPolygon(Brushes.White, new PointF[] { new PointF(cx - 9 * E, cy - 12 * E), new PointF(cx + 12 * E, cy), new PointF(cx - 9 * E, cy + 12 * E) });
                    float corre = agregar ? 0 : 36 * E;
                    g.DrawString(agregar ? "AGREGAR" : "JUGAR", f, Brushes.White,
                        new RectangleF(boton.X + corre, boton.Y, boton.Width - corre, boton.Height), centro);
                }
            }
            lienzo.Imagen(titulo, 0, (int)y);
        }

        void Barra(int W)
        {
            int lado = (int)(56 * E);
            salir = new Rectangle(W - lado - (int)(40 * E), (int)(28 * E), lado, lado);
            engranaje = new Rectangle(salir.X - lado - (int)(16 * E), salir.Y, lado, lado);
            restaurar = motor.Activo ? new Rectangle(engranaje.X - (int)(236 * E), salir.Y, (int)(220 * E), lado) : Rectangle.Empty;

            string modo = dx == null ? "Dibujo clásico" : dx.Version;
            string estado = motor.Estado + (string.IsNullOrEmpty(motor.UltimoMensaje) ? "" : "  ·  " + motor.UltimoMensaje) + "  ·  " + modo;
            string hora = DateTime.Now.ToString("h:mm tt");
            string clave = estado + "|" + hora + "|" + motor.Activo;
            float x = logo == null ? 48 * E : 36 * E + 118 * E * logo.Width / logo.Height + 16 * E;
            if (barra == null || claveBarra != clave)
            {
                claveBarra = clave;
                Tirar(ref barra);
                barra = Nueva(W, (int)(125 * E));
                using (Graphics g = Pintor(barra))
                using (StringFormat centro = Centrado())
                using (Font chica = Letra(17, FontStyle.Regular))
                using (Brush gris = new SolidBrush(Color.FromArgb(175, 185, 220)))
                using (Brush fondoBoton = new SolidBrush(Color.FromArgb(150, 36, 42, 84)))
                using (Font f = Letra(22, FontStyle.Bold))
                {
                    g.DrawString(estado, chica, gris, x + 4 * E, 90 * E);
                    foreach (Rectangle r in new Rectangle[] { salir, engranaje, restaurar })
                        if (!r.IsEmpty)
                            using (GraphicsPath p = Redondo(r, 14 * E)) g.FillPath(fondoBoton, p);
                    g.DrawString("✕", f, Brushes.White, salir, centro);
                    if (motor.Activo) g.DrawString("Restaurar todo", f, Brushes.White, restaurar, centro);
                    g.DrawString(hora, f, Brushes.White,
                        new RectangleF((motor.Activo ? restaurar.X : engranaje.X) - 170 * E, salir.Y, 150 * E, lado), centro);
                }
            }
            lienzo.Imagen(barra, 0, 0);
            if (engrane == null)
            {
                engrane = Nueva(lado, lado);
                using (Graphics g = Pintor(engrane)) Engranaje(g, new Rectangle(0, 0, lado, lado));
            }
            lienzo.Imagen(engrane, engranaje.X, engranaje.Y, lado, lado, 1, t * 25 % 360);
        }

        // «Preparando…» con una rueda girando.
        void Velo(int W, int H)
        {
            int lado = (int)(110 * E);
            if (giro == null)
            {
                giro = Nueva(lado, lado);
                using (Graphics g = Pintor(giro))
                using (Pen p = new Pen(Cian, 8 * E) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawArc(p, 10 * E, 10 * E, lado - 20 * E, lado - 20 * E, 0, 260);
            }
            if (textoVelo == null || claveVelo != textoAviso)
            {
                claveVelo = textoAviso;
                Tirar(ref textoVelo);
                textoVelo = Nueva(W, (int)(60 * E));
                using (Graphics g = Pintor(textoVelo))
                using (StringFormat centro = Centrado())
                using (Font f = Letra(34, FontStyle.Bold))
                    g.DrawString(textoAviso, f, Brushes.White, new RectangleF(0, 0, W, 60 * E), centro);
            }
            float fuerza = Math.Min(1, aviso);
            lienzo.Rect(0, 0, W, H, Color.FromArgb((int)(215 * fuerza), Noche));
            lienzo.Imagen(giro, W / 2 - lado / 2, H / 2 - 120 * E, lado, lado, fuerza, t * 320 % 360);
            lienzo.Imagen(textoVelo, 0, H / 2, textoVelo.Width, textoVelo.Height, fuerza, 0);
        }

        void Engranaje(Graphics g, Rectangle r)
        {
            float u = r.Width / 56f;
            GraphicsState antes = g.Save();
            g.TranslateTransform(r.X + r.Width / 2f, r.Y + r.Height / 2f);
            for (int i = 0; i < 8; i++)
            {
                g.FillRectangle(Brushes.White, -4 * u, -20 * u, 8 * u, 9 * u);
                g.RotateTransform(45);
            }
            g.FillEllipse(Brushes.White, -14 * u, -14 * u, 28 * u, 28 * u);
            using (Brush hueco = new SolidBrush(Color.FromArgb(36, 42, 84))) g.FillEllipse(hueco, -6 * u, -6 * u, 12 * u, 12 * u);
            g.Restore(antes);
        }

        void Ayuda(Graphics g, int H, StringFormat centro)
        {
            string[,] botones = { { "A", "Jugar" }, { "B", "Volver" }, { "X", "Opciones" }, { "Y", "Ajustes" } };
            Color[] colores = { Color.FromArgb(60, 190, 80), Color.FromArgb(225, 55, 65), Color.FromArgb(40, 130, 240), Color.FromArgb(240, 180, 20) };
            float x = 48 * E, y = H - 52 * E;
            using (Font f = Letra(18, FontStyle.Bold))
                for (int i = 0; i < 4; i++)
                {
                    using (Brush b = new SolidBrush(colores[i])) g.FillEllipse(b, x, y, 30 * E, 30 * E);
                    g.DrawString(botones[i, 0], f, Brushes.White, new RectangleF(x, y, 30 * E, 30 * E), centro);
                    g.DrawString(botones[i, 1], f, Brushes.White, x + 36 * E, y + 3 * E);
                    x += 40 * E + g.MeasureString(botones[i, 1], f).Width + 26 * E;
                }
        }

        // ---------- Manejo ----------
        void Elegir(int i)
        {
            elegido = Math.Max(0, Math.Min(i, Total - 1));
            Invalidate();
        }

        void Aceptar()
        {
            if (elegido == juegos.Count)
            {
                string nuevo = motor.AgregarJuego(this);
                juegos = motor.Juegos;
                if (nuevo != null) Elegir(juegos.IndexOf(nuevo));
            }
            else
            {
                if (aviso > 0) return;
                textoAviso = "Preparando " + motor.NombreDe(juegos[elegido]) + "…";
                aviso = 5;
                motor.Jugar(juegos[elegido], this);
            }
            Invalidate();
        }

        void Opciones(Point punto)
        {
            if (elegido >= juegos.Count) return;
            string juego = juegos[elegido];
            ContextMenuStrip m = new ContextMenuStrip();
            m.Items.Add("Jugar", null, delegate { Aceptar(); });
            m.Items.Add("Cambiar nombre y buscar carátula", null, delegate { motor.Renombrar(juego, this); });
            m.Items.Add("Elegir imagen de mi PC…", null, delegate { motor.ElegirImagen(juego, this); });
            m.Items.Add("Quitar de la lista", null, delegate { motor.Quitar(juego); Invalidate(); });
            m.Show(this, punto);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right)
            {
                foreach (var par in tarjetas)
                    if (par.Value.Contains(e.Location)) { Elegir(par.Key); Opciones(e.Location); return; }
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            pulsado = true;
            arrastrando = false;
            inicioX = ultimoX = e.X;
            inicioPos = pos;
            velocidad = 0;
            ultimoMovimiento = (float)crono.Elapsed.TotalSeconds;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!pulsado) return;
            if (!arrastrando && Math.Abs(e.X - inicioX) < 10) return;
            arrastrando = true;
            float ahora = (float)crono.Elapsed.TotalSeconds, paso = Separacion * .75f; // un poco más rápido que la mano
            velocidad = -(e.X - ultimoX) / paso / Math.Max(.008f, ahora - ultimoMovimiento);
            ultimoX = e.X;
            ultimoMovimiento = ahora;
            pos = Math.Max(-.4f, Math.Min(Total - .6f, inicioPos - (e.X - inicioX) / paso));
            elegido = Math.Max(0, Math.Min(Total - 1, (int)Math.Round(pos)));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!pulsado || e.Button != MouseButtons.Left) return;
            pulsado = false;
            if (arrastrando)
            {
                arrastrando = false;
                // Al soltar con impulso sigue avanzando.
                if ((float)crono.Elapsed.TotalSeconds - ultimoMovimiento < .12f)
                    Elegir((int)Math.Round(pos + Math.Max(-4, Math.Min(4, velocidad * .18f))));
                return;
            }
            Clic(e.Location);
        }

        void Clic(Point punto)
        {
            if (salir.Contains(punto)) { Close(); return; }
            if (engranaje.Contains(punto)) { Ajustar(); return; }
            if (restaurar.Contains(punto)) { motor.RestaurarAMano(); return; }
            if (jugar.Contains(punto)) { Aceptar(); return; }
            foreach (var par in tarjetas)
            {
                if (!par.Value.Contains(punto)) continue;
                if (par.Key == elegido) Aceptar();
                else Elegir(par.Key);
                return;
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e) { Elegir(elegido + (e.Delta < 0 ? 1 : -1)); }

        void Ajustar()
        {
            DialogResult = DialogResult.Retry; // la ventana principal muestra los ajustes
            Close();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys tecla)
        {
            if (tecla == Keys.Left) Elegir(elegido - 1);
            else if (tecla == Keys.Right) Elegir(elegido + 1);
            else if (tecla == Keys.Up) Elegir(elegido - 5);
            else if (tecla == Keys.Down) Elegir(elegido + 5);
            else if (tecla == Keys.Enter) Aceptar();
            else if (tecla == Keys.Escape) Close();
            else if (tecla == Keys.Apps) Opciones(new Point(ClientSize.Width / 2, ClientSize.Height / 2));
            else return base.ProcessCmdKey(ref msg, tecla);
            return true;
        }

        // ---------- Mando (XInput) ----------
        [StructLayout(LayoutKind.Sequential)]
        struct Mando { public uint Paquete; public ushort Botones; public byte LT, RT; public short LX, LY, RX, RY; }
        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")] static extern int EstadoMando(int n, out Mando m);
        bool sinXInput;
        readonly float[] revisar = new float[4];

        void LeerMando(float ahora)
        {
            if (sinXInput) return;
            ushort b = 0;
            try
            {
                Mando m;
                for (int n = 0; n < 4; n++)
                {
                    if (ahora < revisar[n]) continue;
                    if (EstadoMando(n, out m) != 0) { revisar[n] = ahora + 2; continue; }
                    b |= m.Botones;
                    if (m.LY > 20000) b |= 0x0001;
                    if (m.LY < -20000) b |= 0x0002;
                    if (m.LX < -20000) b |= 0x0004;
                    if (m.LX > 20000) b |= 0x0008;
                }
            }
            catch (DllNotFoundException) { sinXInput = true; return; }
            ushort nuevos = (ushort)(b & ~botonesAntes);
            // Al dejar pulsado izquierda o derecha, avanza solo.
            if ((nuevos & 0x000C) != 0) repetir = ahora + .4f;
            else if ((b & 0x000C) != 0 && ahora > repetir) { nuevos |= (ushort)(b & 0x000C); repetir = ahora + .13f; }
            botonesAntes = b;
            // Mientras el juego está delante, el mando es del juego.
            if (Form.ActiveForm != this) return;
            if ((nuevos & 0x0001) != 0) Elegir(elegido - 5);
            if ((nuevos & 0x0002) != 0) Elegir(elegido + 5);
            if ((nuevos & 0x0004) != 0) Elegir(elegido - 1);
            if ((nuevos & 0x0008) != 0) Elegir(elegido + 1);
            if ((nuevos & 0x1000) != 0) Aceptar();                                  // A
            else if ((nuevos & 0x2000) != 0) Close();                               // B
            else if ((nuevos & 0x4000) != 0) Opciones(new Point(ClientSize.Width / 2, ClientSize.Height / 2)); // X
            else if ((nuevos & 0x8000) != 0) Ajustar();                             // Y
        }
    }

    // Pregunta el nombre del juego (se usa para buscar la carátula).
    static class Pregunta
    {
        public static string Nombre(IWin32Window padre, string sugerido)
        {
            using (Form f = new Form { Text = "Nombre del juego", ClientSize = new Size(420, 96), FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterScreen, MaximizeBox = false, MinimizeBox = false, Font = new Font("Segoe UI", 9F) })
            {
                TextBox t = new TextBox { Text = sugerido };
                t.SetBounds(12, 14, 396, 26);
                Button si = new Button { Text = "Aceptar", DialogResult = DialogResult.OK };
                si.SetBounds(222, 56, 90, 28);
                Button no = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel };
                no.SetBounds(318, 56, 90, 28);
                f.Controls.AddRange(new Control[] { t, si, no });
                f.AcceptButton = si;
                f.CancelButton = no;
                return f.ShowDialog(padre) == DialogResult.OK && t.Text.Trim().Length > 0 ? t.Text.Trim() : null;
            }
        }
    }
}
