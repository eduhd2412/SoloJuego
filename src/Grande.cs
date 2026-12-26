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
        readonly Dictionary<string, Bitmap> caratulas = new Dictionary<string, Bitmap>();
        readonly System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer();
        readonly float[,] particulas = new float[70, 4]; // x, y, velocidad, tamaño
        readonly Image logo;
        Bitmap fondo, fondoAntes;
        string fondoDe = "?";
        float pos, mezcla = 1, entrada, t, aviso;
        string textoAviso = "";
        int elegido, repeticion;
        ushort botonesAntes;
        Rectangle engranaje, salir, restaurar, jugar;
        readonly List<KeyValuePair<int, Rectangle>> tarjetas = new List<KeyValuePair<int, Rectangle>>();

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
                particulas[i, 2] = .0008f + (float)azar.NextDouble() * .0022f;
                particulas[i, 3] = 1.5f + (float)azar.NextDouble() * 3;
            }
            var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png");
            if (s != null) logo = Image.FromStream(s);
            reloj.Interval = 33;
            reloj.Tick += delegate { Paso(); };
            reloj.Start();
            motor.Cambio += Repintar;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            reloj.Dispose();
            motor.Cambio -= Repintar;
            foreach (Bitmap b in caratulas.Values) if (b != null) b.Dispose();
            if (fondo != null) fondo.Dispose();
            if (fondoAntes != null) fondoAntes.Dispose();
            if (logo != null) logo.Dispose();
            base.OnFormClosed(e);
        }

        void Repintar() { if (!IsDisposed) Invalidate(); }

        public void Recargar(string juego)
        {
            Bitmap b;
            if (caratulas.TryGetValue(juego, out b) && b != null) b.Dispose();
            caratulas.Remove(juego);
            fondoDe = "?";
            Invalidate();
        }

        float E { get { return Math.Max(0.6f, ClientSize.Height / 900f); } }
        int Ancho { get { return (int)(230 * E); } }
        int Alto { get { return (int)(345 * E); } }
        int Total { get { return motor.Juegos.Count + 1; } } // el último es el «+»
        Font Letra(float tam, FontStyle estilo) { return new Font("Segoe UI", tam * E, estilo, GraphicsUnit.Pixel); }

        // ---------- Animación ----------
        void Paso()
        {
            LeerMando();
            // Con el juego delante no se dibuja nada: no se le quita rendimiento.
            if (motor.Activo && Form.ActiveForm != this) return;
            t += .033f;
            pos += (elegido - pos) * .22f;
            mezcla = Math.Min(1, mezcla + .08f);
            entrada = Math.Min(1, entrada + .045f);
            if (aviso > 0) aviso -= .033f;
            for (int i = 0; i < particulas.GetLength(0); i++)
            {
                particulas[i, 1] -= particulas[i, 2];
                if (particulas[i, 1] < 0) particulas[i, 1] += 1;
            }
            Invalidate();
        }

        // ---------- Imágenes ----------
        // La carátula ya ajustada al tamaño de la tarjeta. Las horizontales se muestran completas.
        Bitmap Caratula(string juego)
        {
            Bitmap b;
            if (caratulas.TryGetValue(juego, out b)) return b;
            using (Image original = Caratulas.Cargar(juego))
            {
                if (original != null)
                {
                    b = new Bitmap((int)(Ancho * 1.3f), (int)(Alto * 1.3f), PixelFormat.Format32bppPArgb);
                    using (Graphics g = Graphics.FromImage(b))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        Rectangle todo = new Rectangle(0, 0, b.Width, b.Height);
                        Llenar(g, original, todo);
                        if (original.Width > original.Height)
                        {
                            using (Brush sombra = new SolidBrush(Color.FromArgb(170, Noche))) g.FillRectangle(sombra, todo);
                            int alto = original.Height * b.Width / original.Width;
                            g.DrawImage(original, 0, (b.Height - alto) / 2, b.Width, alto);
                        }
                    }
                }
            }
            return caratulas[juego] = b;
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

        // Fondo: la carátula elegida muy desenfocada y oscurecida.
        void PrepararFondo()
        {
            string juego = elegido < motor.Juegos.Count ? motor.Juegos[elegido] : "";
            if (juego == fondoDe && fondo != null && fondo.Size == ClientSize) return;
            fondoDe = juego;
            if (fondoAntes != null) fondoAntes.Dispose();
            fondoAntes = fondo;
            mezcla = 0;
            fondo = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
            Rectangle todo = new Rectangle(Point.Empty, ClientSize);
            using (Graphics g = Graphics.FromImage(fondo))
            {
                Bitmap c = juego.Length > 0 ? Caratula(juego) : null;
                if (c != null)
                {
                    using (Bitmap mini = new Bitmap(24, 14))
                    {
                        using (Graphics m = Graphics.FromImage(mini)) Llenar(m, c, new Rectangle(0, 0, 24, 14));
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        using (Bitmap media = new Bitmap(192, 112))
                        {
                            using (Graphics m = Graphics.FromImage(media))
                            {
                                m.InterpolationMode = InterpolationMode.HighQualityBilinear;
                                m.PixelOffsetMode = PixelOffsetMode.HighQuality;
                                m.DrawImage(mini, 0, 0, 192, 112);
                            }
                            g.DrawImage(media, todo);
                        }
                    }
                }
                else
                    using (Brush d = new LinearGradientBrush(todo, ColorDe(juego, 110), Noche, 35f)) g.FillRectangle(d, todo);
                using (Brush velo = new LinearGradientBrush(new Rectangle(0, -1, todo.Width, todo.Height + 2),
                    Color.FromArgb(150, Noche), Color.FromArgb(245, Noche), 90f))
                    g.FillRectangle(velo, todo);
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
            g.DrawImageUnscaled(mezcla < 1 && fondoAntes != null ? fondoAntes : fondo, 0, 0);
            if (mezcla < 1 && fondoAntes != null)
                using (ImageAttributes a = new ImageAttributes())
                {
                    a.SetColorMatrix(new ColorMatrix { Matrix33 = mezcla });
                    g.DrawImage(fondo, new Rectangle(0, 0, W, H), 0, 0, W, H, GraphicsUnit.Pixel, a);
                }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.Bilinear;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            Suelo(g, W, H);
            for (int i = 0; i < particulas.GetLength(0); i++)
                using (Brush p = new SolidBrush(Color.FromArgb(90, i % 3 == 0 ? Rosa : Cian)))
                    g.FillEllipse(p, particulas[i, 0] * W, particulas[i, 1] * H, particulas[i, 3] * E, particulas[i, 3] * E);

            using (StringFormat centro = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
            {
                Carrusel(g, W, centro);
                Titulo(g, W, centro);
                Barra(g, W, centro);
                Ayuda(g, H, centro);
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

        // Rejilla de neón en perspectiva que avanza.
        void Suelo(Graphics g, int W, int H)
        {
            float horizonte = H * .74f;
            using (Pen p = new Pen(Color.FromArgb(48, Rosa), 1.5f * E))
            {
                for (int i = 0; i < 9; i++)
                {
                    float k = (i + (t * .6f) % 1) / 9f;
                    float y = horizonte + (H - horizonte) * k * k;
                    g.DrawLine(p, 0, y, W, y);
                }
                for (int i = -10; i <= 10; i++)
                    g.DrawLine(p, W / 2f + i * W * .025f, horizonte, W / 2f + i * W * .14f, H);
            }
        }

        void Carrusel(Graphics g, int W, StringFormat centro)
        {
            tarjetas.Clear();
            float medio = W / 2f, y = 170 * E, sube = 1 - (float)Math.Pow(1 - entrada, 3);
            using (Font nombre = Letra(24, FontStyle.Bold))
            using (Font inicial = Letra(90, FontStyle.Bold))
            using (Font mas = Letra(130, FontStyle.Regular))
                for (int i = 0; i < Total; i++)
                {
                    float d = i - pos, cerca = Math.Max(0, 1 - Math.Abs(d));
                    float escala = 1 + .24f * cerca;
                    float x = medio + d * (Ancho + 34 * E) + Math.Max(-1, Math.Min(1, d)) * 34 * E;
                    RectangleF r = new RectangleF(x - Ancho * escala / 2, y + (1.24f - escala) * Alto / 2 + (1 - sube) * (120 + 40 * i % 200) * E,
                        Ancho * escala, Alto * escala);
                    if (r.Right < 0 || r.Left > W) continue;
                    tarjetas.Add(new KeyValuePair<int, Rectangle>(i, Rectangle.Round(r)));

                    using (GraphicsPath borde = Redondo(r, 14 * E))
                    {
                        if (cerca > .5f) // resplandor que late
                        {
                            float late = .75f + .25f * (float)Math.Sin(t * 4);
                            for (int n = 5; n >= 1; n--)
                                using (Pen p = new Pen(Color.FromArgb((int)(34 * late * cerca), Cian), n * 7 * E)) g.DrawPath(p, borde);
                        }
                        string juego = i < motor.Juegos.Count ? motor.Juegos[i] : null;
                        Bitmap c = juego == null ? null : Caratula(juego);
                        GraphicsState antes = g.Save();
                        g.SetClip(borde);
                        if (c != null) g.DrawImage(c, r);
                        else
                        {
                            string n = juego == null ? "+" : motor.NombreDe(juego);
                            using (Brush b = new LinearGradientBrush(r, juego == null ? Color.FromArgb(40, 46, 90) : ColorDe(n, 190), Noche, 70f))
                                g.FillRectangle(b, r);
                            using (Pen raya = new Pen(Color.FromArgb(22, Color.White), 14 * E))
                                for (float k = -r.Height; k < r.Width; k += 46 * E)
                                    g.DrawLine(raya, r.X + k, r.Bottom, r.X + k + r.Height, r.Y);
                            if (juego == null)
                            {
                                g.DrawString("+", mas, Brushes.White, new RectangleF(r.X, r.Y - 30 * E, r.Width, r.Height), centro);
                                g.DrawString("AGREGAR JUEGO", nombre, Brushes.White, new RectangleF(r.X, r.Bottom - 90 * E, r.Width, 50 * E), centro);
                            }
                            else
                            {
                                using (Brush tenue = new SolidBrush(Color.FromArgb(70, Color.White)))
                                    g.DrawString(n.Substring(0, 1).ToUpper(), inicial, tenue, new RectangleF(r.X, r.Y, r.Width, r.Height * .5f), centro);
                                g.DrawString(n.ToUpper(), nombre, Brushes.White,
                                    new RectangleF(r.X + 10 * E, r.Y + r.Height * .45f, r.Width - 20 * E, r.Height * .45f), centro);
                            }
                        }
                        if (cerca < 1) // las no elegidas quedan en penumbra
                            using (Brush sombra = new SolidBrush(Color.FromArgb((int)(110 * (1 - cerca)), Noche))) g.FillRectangle(sombra, r);
                        g.Restore(antes);
                        using (Pen p = new Pen(cerca > .5f ? Cian : Color.FromArgb(60, Color.White), (cerca > .5f ? 4 : 1.5f) * E)) g.DrawPath(p, borde);
                    }
                }
        }

        void Titulo(Graphics g, int W, StringFormat centro)
        {
            float y = 170 * E + Alto * 1.24f + 22 * E;
            bool agregar = elegido == motor.Juegos.Count;
            using (Font grande = Letra(46, FontStyle.Bold))
                g.DrawString(agregar ? "Agrega un juego" : motor.NombreDe(motor.Juegos[elegido]), grande, Brushes.White,
                    new RectangleF(40 * E, y, W - 80 * E, 66 * E), centro);
            jugar = Rectangle.Round(new RectangleF(W / 2f - 130 * E, y + 78 * E, 260 * E, 62 * E));
            using (GraphicsPath p = Redondo(jugar, 30 * E))
            using (Brush b = new LinearGradientBrush(jugar, Rosa, Color.FromArgb(140, 82, 255), 0f))
            using (Font f = Letra(26, FontStyle.Bold))
            {
                g.FillPath(b, p);
                g.DrawString(agregar ? "+  AGREGAR" : "▶  JUGAR", f, Brushes.White, jugar, centro);
            }
        }

        void Barra(Graphics g, int W, StringFormat centro)
        {
            if (logo != null) g.DrawImage(logo, 36 * E, 14 * E, 118 * E * logo.Width / logo.Height, 118 * E);
            using (Font titulo = Letra(34, FontStyle.Bold))
            using (Font chica = Letra(17, FontStyle.Regular))
            using (Brush gris = new SolidBrush(Color.FromArgb(175, 185, 220)))
            {
                float x = logo == null ? 48 * E : 36 * E + 118 * E * logo.Width / logo.Height + 16 * E;
                g.DrawString("SOLO JUEGO", titulo, Brushes.White, x, 40 * E);
                g.DrawString(motor.Estado + "  ·  " + motor.UltimoMensaje, chica, gris, new RectangleF(x + 4 * E, 90 * E, W - x - 40 * E, 26 * E));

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
            if (elegido == motor.Juegos.Count)
            {
                string nuevo = motor.AgregarJuego(this);
                if (nuevo != null) Elegir(motor.Juegos.IndexOf(nuevo));
            }
            else
            {
                if (aviso > 0) return;
                textoAviso = "Preparando " + motor.NombreDe(motor.Juegos[elegido]) + "…";
                aviso = 5;
                motor.Jugar(motor.Juegos[elegido], this);
            }
            Invalidate();
        }

        void Opciones(Point punto)
        {
            if (elegido >= motor.Juegos.Count) return;
            string juego = motor.Juegos[elegido];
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
            if (salir.Contains(e.Location)) { Close(); return; }
            if (engranaje.Contains(e.Location)) { Ajustar(); return; }
            if (restaurar.Contains(e.Location)) { motor.RestaurarAMano(); return; }
            if (jugar.Contains(e.Location)) { Aceptar(); return; }
            foreach (var par in tarjetas)
            {
                if (!par.Value.Contains(e.Location)) continue;
                bool yaElegido = par.Key == elegido;
                Elegir(par.Key);
                if (e.Button == MouseButtons.Right) Opciones(e.Location);
                else if (yaElegido) Aceptar();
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

        void LeerMando()
        {
            if (sinXInput) return;
            ushort b = 0;
            try
            {
                Mando m;
                for (int n = 0; n < 4; n++)
                {
                    if (EstadoMando(n, out m) != 0) continue;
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
            if ((b & 0x000C) != 0 && b == botonesAntes) { if (++repeticion > 12) { nuevos |= (ushort)(b & 0x000C); repeticion = 8; } }
            else repeticion = 0;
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
