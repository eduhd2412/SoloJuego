// Solo Juego - pantalla completa con carátulas, para teclado, ratón o mando.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SoloJuego
{
    public class Grande : Form
    {
        readonly Ventana motor;
        readonly Dictionary<string, Image> imagenes = new Dictionary<string, Image>();
        readonly System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer();
        int elegido, desplazamiento;
        ushort botonesAntes;
        Rectangle engranaje, salir, restaurar;

        public Grande(Ventana motor)
        {
            this.motor = motor;
            Text = "Solo Juego";
            Icon = motor.Icon;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.FromControl(motor).Bounds;
            BackColor = Color.FromArgb(16, 20, 38);
            DoubleBuffered = true;
            KeyPreview = true;
            reloj.Interval = 80;
            reloj.Tick += delegate { LeerMando(); };
            reloj.Start();
            motor.Cambio += Repintar;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            reloj.Dispose();
            motor.Cambio -= Repintar;
            foreach (Image i in imagenes.Values) if (i != null) i.Dispose();
            base.OnFormClosed(e);
        }

        void Repintar() { if (!IsDisposed) Invalidate(); }

        public void Recargar(string juego)
        {
            Image i;
            if (imagenes.TryGetValue(juego, out i) && i != null) i.Dispose();
            imagenes.Remove(juego);
            Invalidate();
        }

        Image Imagen(string juego)
        {
            Image i;
            if (!imagenes.TryGetValue(juego, out i)) imagenes[juego] = i = Caratulas.Cargar(juego);
            return i;
        }

        // ---------- Dibujo ----------
        float E { get { return Math.Max(0.6f, ClientSize.Height / 900f); } }
        int Ancho { get { return (int)(220 * E); } }
        int Alto { get { return (int)(330 * E); } }
        int Paso { get { return Ancho + (int)(32 * E); } }
        int Columnas { get { return Math.Max(1, (ClientSize.Width - (int)(96 * E) + (int)(32 * E)) / Paso); } }
        int FilaAlta { get { return Alto + (int)(70 * E); } }
        int Arriba { get { return (int)(130 * E); } }
        int Total { get { return motor.Juegos.Count + 1; } } // el último es el «+»

        Rectangle Casilla(int i)
        {
            int columnas = Columnas;
            int izquierda = (ClientSize.Width - (columnas * Paso - (int)(32 * E))) / 2;
            return new Rectangle(izquierda + (i % columnas) * Paso, Arriba + (i / columnas) * FilaAlta - desplazamiento, Ancho, Alto);
        }

        Font Letra(float tam, FontStyle estilo) { return new Font("Segoe UI", tam * E, estilo, GraphicsUnit.Pixel); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            elegido = Math.Max(0, Math.Min(elegido, Total - 1));

            using (Font grande = Letra(20, FontStyle.Bold))
            using (Font mas = Letra(110, FontStyle.Regular))
            using (StringFormat centro = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
            using (Brush blanco = new SolidBrush(Color.White))
            using (Brush gris = new SolidBrush(Color.FromArgb(160, 170, 200)))
            using (Brush fondo = new SolidBrush(Color.FromArgb(32, 40, 70)))
            {
                for (int i = 0; i < Total; i++)
                {
                    Rectangle r = Casilla(i);
                    if (r.Bottom < Arriba - 20 || r.Top > ClientSize.Height) continue;
                    if (i == elegido) r.Inflate((int)(10 * E), (int)(12 * E));
                    g.FillRectangle(fondo, r);
                    if (i == motor.Juegos.Count)
                    {
                        g.DrawString("+", mas, gris, r, centro);
                        g.DrawString("Agregar juego", grande, gris, new RectangleF(r.X, r.Bottom - 60 * E, r.Width, 40 * E), centro);
                    }
                    else
                    {
                        string juego = motor.Juegos[i];
                        Image img = Imagen(juego);
                        if (img == null) g.DrawString(motor.NombreDe(juego), grande, blanco, r, centro);
                        else
                        {
                            // Llena la casilla recortando lo que sobre.
                            float k = Math.Max((float)r.Width / img.Width, (float)r.Height / img.Height);
                            RectangleF o = new RectangleF((img.Width - r.Width / k) / 2, (img.Height - r.Height / k) / 2, r.Width / k, r.Height / k);
                            g.DrawImage(img, r, o, GraphicsUnit.Pixel);
                        }
                    }
                    if (i == elegido)
                    {
                        using (Pen p = new Pen(Color.FromArgb(72, 214, 205), 5 * E)) g.DrawRectangle(p, r);
                        if (i < motor.Juegos.Count)
                            g.DrawString(motor.NombreDe(motor.Juegos[i]), grande, blanco,
                                new RectangleF(r.X - 40 * E, r.Bottom + 8 * E, r.Width + 80 * E, 34 * E), centro);
                    }
                }

                // Barra superior, por encima de las carátulas.
                using (Brush barra = new SolidBrush(BackColor)) g.FillRectangle(barra, 0, 0, ClientSize.Width, Arriba - (int)(20 * E));
                using (Font titulo = Letra(40, FontStyle.Bold)) g.DrawString("SOLO JUEGO", titulo, blanco, 48 * E, 28 * E);
                using (Font chica = Letra(17, FontStyle.Regular))
                {
                    g.DrawString(motor.Estado + "   " + motor.UltimoMensaje, chica, gris, new RectangleF(52 * E, 80 * E, ClientSize.Width - 100 * E, 26 * E));
                    g.DrawString("Enter / A: jugar    ⚙ / Y: ajustes    clic derecho / X: opciones    Esc / B: volver", chica, gris, 48 * E, ClientSize.Height - 34 * E);
                }

                int lado = (int)(56 * E);
                salir = new Rectangle(ClientSize.Width - lado - (int)(40 * E), (int)(30 * E), lado, lado);
                engranaje = new Rectangle(salir.X - lado - (int)(16 * E), salir.Y, lado, lado);
                restaurar = motor.Activo ? new Rectangle(engranaje.X - (int)(236 * E), salir.Y, (int)(220 * E), lado) : Rectangle.Empty;
                g.FillRectangle(fondo, salir);
                g.FillRectangle(fondo, engranaje);
                using (Font x = Letra(28, FontStyle.Regular)) g.DrawString("✕", x, blanco, salir, centro);
                DibujarEngranaje(g, engranaje, blanco, fondo);
                if (motor.Activo)
                {
                    g.FillRectangle(fondo, restaurar);
                    g.DrawString("Restaurar todo", grande, blanco, restaurar, centro);
                }
            }
        }

        static void DibujarEngranaje(Graphics g, Rectangle r, Brush color, Brush hueco)
        {
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, u = r.Width / 56f;
            GraphicsState antes = g.Save();
            g.TranslateTransform(cx, cy);
            for (int i = 0; i < 8; i++)
            {
                g.FillRectangle(color, -4 * u, -20 * u, 8 * u, 9 * u);
                g.RotateTransform(45);
            }
            g.FillEllipse(color, -14 * u, -14 * u, 28 * u, 28 * u);
            g.FillEllipse(hueco, -6 * u, -6 * u, 12 * u, 12 * u);
            g.Restore(antes);
        }

        // ---------- Manejo ----------
        void Elegir(int i)
        {
            elegido = Math.Max(0, Math.Min(i, Total - 1));
            Rectangle r = Casilla(elegido);
            if (r.Top < Arriba) desplazamiento -= Arriba - r.Top;
            else if (r.Bottom + 80 * E > ClientSize.Height) desplazamiento += (int)(r.Bottom + 80 * E - ClientSize.Height);
            desplazamiento = Math.Max(0, desplazamiento);
            Invalidate();
        }

        void Aceptar()
        {
            if (elegido == motor.Juegos.Count)
            {
                string nuevo = motor.AgregarJuego(this);
                if (nuevo != null) Elegir(motor.Juegos.IndexOf(nuevo));
            }
            else motor.Jugar(motor.Juegos[elegido], this);
            Invalidate();
        }

        void Menu_(Point punto)
        {
            if (elegido >= motor.Juegos.Count) return;
            string juego = motor.Juegos[elegido];
            ContextMenuStrip m = new ContextMenuStrip();
            m.Items.Add("Jugar", null, delegate { motor.Jugar(juego, this); });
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
            for (int i = 0; i < Total; i++)
            {
                if (!Casilla(i).Contains(e.Location) || e.Y < Arriba - 20) continue;
                elegido = i;
                Invalidate();
                if (e.Button == MouseButtons.Right) Menu_(e.Location);
                else Aceptar();
                return;
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Elegir(elegido + (e.Delta < 0 ? Columnas : -Columnas));
        }

        void Ajustar()
        {
            DialogResult = DialogResult.Retry; // la ventana principal muestra los ajustes
            Close();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys tecla)
        {
            if (tecla == Keys.Left) Elegir(elegido - 1);
            else if (tecla == Keys.Right) Elegir(elegido + 1);
            else if (tecla == Keys.Up) Elegir(elegido - Columnas);
            else if (tecla == Keys.Down) Elegir(elegido + Columnas);
            else if (tecla == Keys.Enter) Aceptar();
            else if (tecla == Keys.Escape) Close();
            else if (tecla == Keys.Apps) Menu_(new Point(Casilla(elegido).X + 20, Casilla(elegido).Y + 20));
            else return base.ProcessCmdKey(ref msg, tecla);
            return true;
        }

        // ---------- Mando (XInput) ----------
        [StructLayout(LayoutKind.Sequential)]
        struct Mando { public uint Paquete; public ushort Botones; public byte LT, RT; public short LX, LY, RX, RY; }
        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")] static extern int EstadoMando(int n, out Mando m);

        void LeerMando()
        {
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
            catch (DllNotFoundException) { reloj.Stop(); return; }
            ushort nuevos = (ushort)(b & ~botonesAntes);
            botonesAntes = b;
            // Mientras el juego está delante, el mando es del juego.
            if (Form.ActiveForm != this) return;
            if ((nuevos & 0x0001) != 0) Elegir(elegido - Columnas);
            if ((nuevos & 0x0002) != 0) Elegir(elegido + Columnas);
            if ((nuevos & 0x0004) != 0) Elegir(elegido - 1);
            if ((nuevos & 0x0008) != 0) Elegir(elegido + 1);
            if ((nuevos & 0x1000) != 0) Aceptar();                       // A
            else if ((nuevos & 0x2000) != 0) Close();                    // B
            else if ((nuevos & 0x4000) != 0) Menu_(Casilla(elegido).Location); // X
            else if ((nuevos & 0x8000) != 0) Ajustar();                  // Y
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
