// Solo Juego - dos formas de dibujar: con la tarjeta gráfica (DirectX) o con el procesador (clásica).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace SoloJuego
{
    public abstract class Lienzo : IDisposable
    {
        public abstract void Imagen(Bitmap b, float x, float y, float ancho, float alto, float opacidad, float grados);
        public abstract void Linea(float x1, float y1, float x2, float y2, Color color);
        public abstract void Rect(float x, float y, float ancho, float alto, Color color);
        public virtual void Olvidar(Bitmap b) { } // la imagen cambió o se va a borrar
        public virtual void Dispose() { }

        public void Imagen(Bitmap b, float x, float y) { Imagen(b, x, y, b.Width, b.Height, 1, 0); }
    }

    // Respaldo sin DirectX.
    public class LienzoGdi : Lienzo
    {
        public Graphics G;

        public override void Imagen(Bitmap b, float x, float y, float ancho, float alto, float opacidad, float grados)
        {
            bool igual = Math.Abs(ancho - b.Width) < 1 && Math.Abs(alto - b.Height) < 1;
            if (igual && opacidad >= 1 && grados == 0) { G.DrawImageUnscaled(b, (int)x, (int)y); return; }
            var antes = G.Save();
            if (grados != 0)
            {
                G.TranslateTransform(x + ancho / 2, y + alto / 2);
                G.RotateTransform(grados);
                G.TranslateTransform(-x - ancho / 2, -y - alto / 2);
            }
            if (opacidad >= 1) G.DrawImage(b, x, y, ancho, alto);
            else
                using (ImageAttributes a = new ImageAttributes())
                {
                    a.SetColorMatrix(new ColorMatrix { Matrix33 = Math.Max(0, opacidad) });
                    G.DrawImage(b, new Rectangle((int)x, (int)y, (int)ancho, (int)alto), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, a);
                }
            G.Restore(antes);
        }

        public override void Linea(float x1, float y1, float x2, float y2, Color color)
        {
            using (Pen p = new Pen(color, 1)) G.DrawLine(p, x1, y1, x2, y2);
        }

        public override void Rect(float x, float y, float ancho, float alto, Color color)
        {
            using (Brush b = new SolidBrush(color)) G.FillRectangle(b, x, y, ancho, alto);
        }
    }

    // Con la tarjeta gráfica, a través de sjdx.dll (código en dx\sjdx.cpp).
    public class LienzoDx : Lienzo
    {
        const string Dll = "sjdx.dll";
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr sj_crear(IntPtr ventana, int ancho, int alto, out int nivel);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern void sj_destruir(IntPtr c);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int sj_tamano(IntPtr c, int ancho, int alto);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr sj_imagen(IntPtr c, IntPtr pixeles, int ancho, int alto, int paso);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern void sj_soltar(IntPtr imagen);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern void sj_empezar(IntPtr c);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern void sj_dibujar(IntPtr c, IntPtr imagen, float x, float y, float ancho, float alto, float opacidad, float grados);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern void sj_linea(IntPtr c, float x1, float y1, float x2, float y2, uint argb, float grosor);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern void sj_rect(IntPtr c, float x, float y, float ancho, float alto, uint argb);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int sj_terminar(IntPtr c);

        IntPtr contexto;
        readonly Dictionary<Bitmap, IntPtr> texturas = new Dictionary<Bitmap, IntPtr>();
        public string Version;

        // Si DirectX cerrara el programa, esta marca queda y no se vuelve a intentar.
        static string Marca { get { return Path.Combine(Nucleo.Carpeta, "directx-fallo.txt"); } }

        public static LienzoDx Crear(IntPtr ventana, int ancho, int alto)
        {
            if (File.Exists(Marca)) return null;
            try
            {
                Directory.CreateDirectory(Nucleo.Carpeta);
                File.WriteAllText(Marca, "Si este archivo sigue aquí, DirectX falló. Bórralo para reintentar.");
                int nivel;
                IntPtr c = sj_crear(ventana, ancho, alto, out nivel);
                if (c == IntPtr.Zero) { File.Delete(Marca); return null; }
                return new LienzoDx { contexto = c, Version = Nombre(nivel), medida = new Size(ancho, alto) };
            }
            catch (Exception)
            {
                try { File.Delete(Marca); } catch { }
                return null; // falta la DLL o no es compatible: se usa el dibujo clásico
            }
        }

        public static string Nombre(int nivel)
        {
            int mayor = (nivel >> 12) & 15, menor = (nivel >> 8) & 15;
            return "DirectX " + mayor + (menor > 0 ? "." + menor : "");
        }

        Size medida;

        // La imagen de DirectX siempre del mismo tamaño que la ventana.
        public bool Ajustar(Size ventana)
        {
            if (ventana == medida || ventana.Width < 50 || ventana.Height < 50) return true;
            medida = ventana;
            return sj_tamano(contexto, ventana.Width, ventana.Height) == 0;
        }

        public void Empezar() { sj_empezar(contexto); }

        public int Terminar()
        {
            int r = sj_terminar(contexto);
            if (r >= 0 && File.Exists(Marca)) File.Delete(Marca); // el primer cuadro salió bien
            return r;
        }

        IntPtr Textura(Bitmap b)
        {
            IntPtr t;
            if (texturas.TryGetValue(b, out t)) return t;
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try { t = sj_imagen(contexto, d.Scan0, b.Width, b.Height, d.Stride); }
            finally { b.UnlockBits(d); }
            return texturas[b] = t;
        }

        public override void Imagen(Bitmap b, float x, float y, float ancho, float alto, float opacidad, float grados)
        {
            sj_dibujar(contexto, Textura(b), x, y, ancho, alto, opacidad, grados);
        }

        public override void Linea(float x1, float y1, float x2, float y2, Color color)
        {
            sj_linea(contexto, x1, y1, x2, y2, unchecked((uint)color.ToArgb()), 1);
        }

        public override void Rect(float x, float y, float ancho, float alto, Color color)
        {
            sj_rect(contexto, x, y, ancho, alto, unchecked((uint)color.ToArgb()));
        }

        public override void Olvidar(Bitmap b)
        {
            IntPtr t;
            if (b != null && texturas.TryGetValue(b, out t)) { sj_soltar(t); texturas.Remove(b); }
        }

        public override void Dispose()
        {
            if (contexto == IntPtr.Zero) return;
            foreach (IntPtr t in texturas.Values) sj_soltar(t);
            texturas.Clear();
            sj_destruir(contexto);
            contexto = IntPtr.Zero;
            try { File.Delete(Marca); } catch { }
        }
    }
}
