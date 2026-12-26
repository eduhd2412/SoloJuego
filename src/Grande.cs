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
        Bitmap fondo;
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
            reloj.Interval = 15;
            reloj.Tick += delegate { Paso(); };
            reloj.Start();
            motor.Cambio += Repintar;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            reloj.Dispose();
            motor.Cambio -= Repintar;
            foreach (Tarjeta c in tarjetasHechas.Values) Soltar(c);
            if (fondo != null) fondo.Dispose();
            if (logo != null) logo.Dispose();
            base.OnFormClosed(e);
        }

        static void Soltar(Tarjeta c) { c.Normal.Dispose(); c.Grande.Dispose(); }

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
        void Paso()
        {
            float ahora = (float)crono.Elapsed.TotalSeconds, dt = Math.Min(.05f, ahora - ultimo);
            ultimo = ahora;
            LeerMando(ahora);
            // Con el juego delante no se dibuja nada: no se le quita rendimiento.
            if (motor.Activo && Form.ActiveForm != this) return;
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
            Invalidate();
        }

        // ---------- Imágenes ----------
        static Bitmap Lienzo(int ancho, int alto) { return new Bitmap(ancho, alto, PixelFormat.Format32bppPArgb); }

        // Margen alrededor de la tarjeta elegida para su resplandor.
        int Margen { get { return (int)(24 * E); } }

        Tarjeta Hacer(string juego)
        {
            Tarjeta c;
            if (tarjetasHechas.TryGetValue(juego, out c)) return c;
            int w = (int)(Ancho * 1.24f), h = (int)(Alto * 1.24f), m = Margen;
            using (Bitmap cara = Lienzo(w, h))
            {
                using (Graphics g = Graphics.FromImage(cara)) Cara(g, juego, new Rectangle(0, 0, w, h));
                c = new Tarjeta { Grande = Lienzo(w + 2 * m, h + 2 * m), Normal = Lienzo(Ancho, Alto) };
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
                if (fondo != null) fondo.Dispose();
                fondo = Lienzo(ClientSize.Width, ClientSize.Height);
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
            Graphics g = e.Graphics;
            int W = ClientSize.Width, H = ClientSize.Height;
            elegido = Math.Max(0, Math.Min(elegido, Total - 1));
            PrepararFondo();
            g.DrawImageUnscaled(fondo, 0, 0);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            // Rejilla que avanza y partículas, sin suavizado: casi no cuestan.
            float horizonte = H * .74f;
            using (Pen p = new Pen(Color.FromArgb(48, Rosa), 1))
                for (int i = 0; i < 9; i++)
                {
                    float k = (i + (t * .6f) % 1) / 9f;
                    int y = (int)(horizonte + (H - horizonte) * k * k);
                    g.DrawLine(p, 0, y, W, y);
                }
            using (Brush cian = new SolidBrush(Color.FromArgb(110, Cian)))
            using (Brush rosa = new SolidBrush(Color.FromArgb(110, Rosa)))
                for (int i = 0; i < particulas.GetLength(0); i++)
                    g.FillRectangle(i % 3 == 0 ? rosa : cian, (int)(particulas[i, 0] * W), (int)(particulas[i, 1] * H),
                        (int)particulas[i, 3], (int)particulas[i, 3]);

            using (StringFormat centro = Centrado())
            {
                Carrusel(g, W);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Titulo(g, W, centro);
                Barra(g, W, centro);
                if (aviso > 0)
                    using (Brush velo = new SolidBrush(Color.FromArgb((int)(215 * Math.Min(1, aviso)), Noche)))
                    using (Pen aro = new Pen(Cian, 8 * E) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (Font f = Letra(34, FontStyle.Bold))
                    {
                        g.FillRectangle(velo, 0, 0, W, H);
                        g.DrawArc(aro, W / 2 - 45 * E, H / 2 - 110 * E, 90 * E, 90 * E, t * 320, 260);
                        g.DrawString(textoAviso, f, Brushes.White, new RectangleF(0, H / 2, W, 60 * E), centro);
                    }
            }
        }

        float Separacion { get { return Ancho + 34 * E; } }

        void Carrusel(Graphics g, int W)
        {
            tarjetas.Clear();
            float medio = W / 2f, y = 170 * E, sube = 1 - (float)Math.Pow(1 - entrada, 3);
            g.InterpolationMode = InterpolationMode.Low;
            g.PixelOffsetMode = PixelOffsetMode.HighSpeed;
            for (int i = 0; i < Total; i++)
            {
                float d = i - pos, cerca = Math.Max(0, 1 - Math.Abs(d));
                float x = medio + d * Separacion + Math.Max(-1, Math.Min(1, d)) * 34 * E;
                float escala = 1 + .24f * cerca;
                Rectangle r = new Rectangle((int)(x - Ancho * escala / 2), (int)(y + (1.24f - escala) * Alto / 2 + (1 - sube) * (120 + 40 * i % 200) * E),
                    (int)(Ancho * escala), (int)(Alto * escala));
                if (r.Right < 0 || r.Left > W) continue;
                tarjetas.Add(new KeyValuePair<int, Rectangle>(i, r));
                Tarjeta c = Hacer(i < juegos.Count ? juegos[i] : "");
                if (cerca > .999f) g.DrawImageUnscaled(c.Grande, r.X - Margen, r.Y - Margen);
                else if (cerca < .001f && r.Width == Ancho) g.DrawImageUnscaled(c.Normal, r.X, r.Y);
                else if (cerca > .5f)
                {
                    float m = Margen * escala / 1.24f;
                    g.DrawImage(c.Grande, r.X - m, r.Y - m, r.Width + 2 * m, r.Height + 2 * m);
                }
                else g.DrawImage(c.Normal, r);
                if (cerca > .999f) // contorno que late
                    using (GraphicsPath borde = Redondo(RectangleF.Inflate(r, 6 * E, 6 * E), 18 * E))
                    using (Pen p = new Pen(Color.FromArgb((int)(90 + 80 * Math.Sin(t * 4)), Cian), 3 * E))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.DrawPath(p, borde);
                        g.SmoothingMode = SmoothingMode.None;
                    }
            }
        }

        void Titulo(Graphics g, int W, StringFormat centro)
        {
            float y = 170 * E + Alto * 1.24f + 26 * E;
            bool agregar = elegido >= juegos.Count;
            using (Font grande = Letra(46, FontStyle.Bold))
                g.DrawString(agregar ? "Agrega un juego" : motor.NombreDe(juegos[elegido]), grande, Brushes.White,
                    new RectangleF(40 * E, y, W - 80 * E, 66 * E), centro);
            jugar = new Rectangle((int)(W / 2f - 130 * E), (int)(y + 78 * E), (int)(260 * E), (int)(62 * E));
            using (GraphicsPath p = Redondo(jugar, 30 * E))
            using (Brush b = new SolidBrush(Color.FromArgb(214, 24, 110)))
            using (Font f = Letra(28, FontStyle.Bold))
            {
                g.FillPath(b, p);
                float cx = jugar.X + 68 * E, cy = jugar.Y + jugar.Height / 2f;
                if (!agregar)
                    g.FillPolygon(Brushes.White, new PointF[] { new PointF(cx - 9 * E, cy - 12 * E), new PointF(cx + 12 * E, cy), new PointF(cx - 9 * E, cy + 12 * E) });
                g.DrawString(agregar ? "AGREGAR" : "JUGAR", f, Brushes.White,
                    new RectangleF(jugar.X + (agregar ? 0 : 36 * E), jugar.Y, jugar.Width - (agregar ? 0 : 36 * E), jugar.Height), centro);
            }
        }

        void Barra(Graphics g, int W, StringFormat centro)
        {
            using (Font chica = Letra(17, FontStyle.Regular))
            using (Brush gris = new SolidBrush(Color.FromArgb(175, 185, 220)))
            {
                float x = logo == null ? 48 * E : 36 * E + 118 * E * logo.Width / logo.Height + 16 * E;
                g.DrawString(motor.Estado + "  ·  " + motor.UltimoMensaje, chica, gris, x + 4 * E, 90 * E);

                int lado = (int)(56 * E);
                salir = new Rectangle(W - lado - (int)(40 * E), (int)(28 * E), lado, lado);
                engranaje = new Rectangle(salir.X - lado - (int)(16 * E), salir.Y, lado, lado);
                restaurar = motor.Activo ? new Rectangle(engranaje.X - (int)(236 * E), salir.Y, (int)(220 * E), lado) : Rectangle.Empty;
                using (Brush fondoBoton = new SolidBrush(Color.FromArgb(150, 36, 42, 84)))
                using (Font f = Letra(22, FontStyle.Bold))
                {
                    foreach (Rectangle r in new Rectangle[] { salir, engranaje, restaurar })
                        if (!r.IsEmpty)
                            using (GraphicsPath p = Redondo(r, 14 * E)) g.FillPath(fondoBoton, p);
                    g.DrawString("✕", f, Brushes.White, salir, centro);
                    Engranaje(g, engranaje);
                    if (motor.Activo) g.DrawString("Restaurar todo", f, Brushes.White, restaurar, centro);
                    g.DrawString(DateTime.Now.ToString("h:mm tt"), f, Brushes.White,
                        new RectangleF((motor.Activo ? restaurar.X : engranaje.X) - 170 * E, salir.Y, 150 * E, lado), centro);
                }
            }
        }

        void Engranaje(Graphics g, Rectangle r)
        {
            float u = r.Width / 56f;
            GraphicsState antes = g.Save();
            g.TranslateTransform(r.X + r.Width / 2f, r.Y + r.Height / 2f);
            g.RotateTransform(t * 25);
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
