// Solo Juego - carátulas: se buscan en la tienda de Steam y se guardan en la PC.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace SoloJuego
{
    public static class Caratulas
    {
        static string Carpeta { get { return Path.Combine(Nucleo.Carpeta, "caratulas"); } }

        public static string Ruta(string juego)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] h = md5.ComputeHash(Encoding.UTF8.GetBytes(juego.ToLowerInvariant()));
                return Path.Combine(Carpeta, BitConverter.ToString(h).Replace("-", "") + ".img");
            }
        }

        // Se carga en memoria para no dejar el archivo bloqueado.
        public static Image Cargar(string juego)
        {
            try
            {
                if (!File.Exists(Ruta(juego))) return null;
                return new Bitmap(new MemoryStream(File.ReadAllBytes(Ruta(juego))));
            }
            catch { return null; }
        }

        public static void Poner(string juego, byte[] datos)
        {
            using (Image.FromStream(new MemoryStream(datos))) { } // falla si no es una imagen
            Directory.CreateDirectory(Carpeta);
            File.WriteAllBytes(Ruta(juego), datos);
        }

        public static void Borrar(string juego)
        {
            try { File.Delete(Ruta(juego)); } catch { }
        }

        // Nombre propuesto: el de la carpeta del juego, sin las carpetas genéricas.
        public static string NombreSugerido(string juego)
        {
            // Roblox vive en carpetas "version-xxxx" que no sirven como nombre.
            if (Path.GetFileNameWithoutExtension(juego).StartsWith("RobloxPlayer", StringComparison.OrdinalIgnoreCase)) return "Roblox";
            DirectoryInfo d = new FileInfo(juego).Directory;
            while (d != null && d.Parent != null && Regex.IsMatch(d.Name, @"^(bin|bin64|x64|x86|win64|win32|binaries|retail|game|shipping)$", RegexOptions.IgnoreCase))
                d = d.Parent;
            string nombre = d == null || d.Parent == null ? Path.GetFileNameWithoutExtension(juego) : d.Name;
            return Regex.Replace(nombre, @"-\d+$", "");
        }

        static string Simple(string s) { return Regex.Replace(s.ToLowerInvariant(), "[^a-z0-9]", ""); }

        public enum Resultado { Lista, NoExiste, SinInternet }

        const string Base = "https://shared.akamai.steamstatic.com/store_item_assets/";

        // null = esa dirección no existe; si no hay conexión lanza WebException.
        static byte[] Bajar(string url)
        {
            try { using (WebClient w = new WebClient { Encoding = Encoding.UTF8 }) return w.DownloadData(url); }
            catch (WebException e) { if (e.Status == WebExceptionStatus.ProtocolError) return null; throw; }
        }

        static string Texto(string url)
        {
            byte[] d = Bajar(url);
            return d == null ? "" : Encoding.UTF8.GetString(d);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern uint PrivateExtractIcons(string archivo, int indice, int cx, int cy, IntPtr[] iconos, uint[] ids, uint cuantos, uint opciones);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icono);

        // El icono del propio juego, lo más grande que tenga.
        static Bitmap IconoDe(string programa)
        {
            try
            {
                IntPtr[] h = new IntPtr[1];
                if (PrivateExtractIcons(programa, 0, 256, 256, h, new uint[1], 1, 0) == 1 && h[0] != IntPtr.Zero)
                {
                    try { using (Icon i = Icon.FromHandle(h[0])) return i.ToBitmap(); }
                    finally { DestroyIcon(h[0]); }
                }
            }
            catch (Exception) { }
            try { using (Icon i = Icon.ExtractAssociatedIcon(programa)) return i.ToBitmap(); }
            catch (Exception) { return null; }
        }

        // Para juegos que no están en Steam: carátula hecha en la PC con su icono y su nombre.
        public static bool Crear(string juego, string nombre)
        {
            try
            {
                string programa = Nucleo.RutaReal(juego);
                if (!programa.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return false;
                using (Bitmap icono = IconoDe(programa))
                {
                    if (icono == null) return false;
                    using (Bitmap b = new Bitmap(600, 900))
                    using (Graphics g = Graphics.FromImage(b))
                    using (LinearGradientBrush fondo = new LinearGradientBrush(new Rectangle(0, 0, 600, 900),
                        Color.FromArgb(30, 34, 68), Color.FromArgb(9, 10, 24), LinearGradientMode.Vertical))
                    using (Font letra = new Font("Segoe UI", 52F, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (StringFormat centro = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    using (MemoryStream m = new MemoryStream())
                    {
                        g.FillRectangle(fondo, 0, 0, 600, 900);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(icono, 140, 230, 320, 320);
                        g.DrawString(nombre, letra, Brushes.White, new RectangleF(30, 620, 540, 200), centro);
                        b.Save(m, ImageFormat.Png);
                        Poner(juego, m.ToArray());
                        return true;
                    }
                }
            }
            catch (Exception) { return false; }
        }

        public static Resultado Descargar(string juego, string nombre)
        {
            // Roblox no está en Steam: buscarlo allí podría traer la imagen de otro juego.
            if (Path.GetFileNameWithoutExtension(juego).StartsWith("RobloxPlayer", StringComparison.OrdinalIgnoreCase))
                return Crear(juego, nombre) ? Resultado.Lista : Resultado.NoExiste;
            Resultado r = DeSteam(juego, nombre);
            return r == Resultado.NoExiste && Crear(juego, nombre) ? Resultado.Lista : r;
        }

        static Resultado DeSteam(string juego, string nombre)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                int id = Buscar(nombre);
                string sinAnio = Regex.Replace(nombre, @"\s*\(?(19|20)\d\d\)?\s*$", "");
                if (id == 0 && sinAnio != nombre) id = Buscar(sinAnio);
                if (id == 0) return Resultado.NoExiste;

                // 1) Dirección clásica. 2) La que indica la tienda (juegos nuevos). 3) Imagen horizontal.
                if (Probar(juego, Base + "steam/apps/" + id + "/library_600x900.jpg")) return Resultado.Lista;
                string items = Texto("https://api.steampowered.com/IStoreBrowseService/GetItems/v1/?input_json=" + Uri.EscapeDataString(
                    "{\"ids\":[{\"appid\":" + id + "}],\"context\":{\"language\":\"english\",\"country_code\":\"US\"},\"data_request\":{\"include_assets\":true}}"));
                foreach (string url in Direcciones(items))
                    if (Probar(juego, url)) return Resultado.Lista;
                string ficha = Texto("https://store.steampowered.com/api/appdetails?appids=" + id + "&l=english");
                Match m = Regex.Match(ficha, "\"header_image\":\"([^\"]+)\"");
                if (m.Success && Probar(juego, m.Groups[1].Value.Replace("\\/", "/"))) return Resultado.Lista;
                if (Probar(juego, Base + "steam/apps/" + id + "/header.jpg")) return Resultado.Lista;
                return Resultado.NoExiste;
            }
            catch (WebException) { return Resultado.SinInternet; }
            catch { return Resultado.NoExiste; }
        }

        static bool Probar(string juego, string url)
        {
            if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return false;
            byte[] d = Bajar(url);
            if (d == null) return false;
            try { Poner(juego, d); return true; }
            catch (ArgumentException) { return false; }
        }

        // Direcciones de las carátulas verticales (y la cabecera) a partir de la respuesta de GetItems.
        public static List<string> Direcciones(string json)
        {
            List<string> l = new List<string>();
            Match formato = Regex.Match(json, "\"asset_url_format\":\"([^\"]+)\"");
            if (!formato.Success) return l;
            foreach (string campo in new string[] { "library_capsule_2x", "library_capsule", "header" })
            {
                Match m = Regex.Match(json, "\"" + campo + "\":\"([^\"]+)\"");
                if (m.Success) l.Add(Base + formato.Groups[1].Value.Replace("\\/", "/").Replace("${FILENAME}", m.Groups[1].Value.Replace("\\/", "/")));
            }
            return l;
        }

        static int Buscar(string nombre)
        {
            return Elegir(Texto("https://store.steampowered.com/api/storesearch/?l=english&cc=US&term=" + Uri.EscapeDataString(nombre)), nombre);
        }

        // Prefiere el nombre exacto; si no, el primer resultado.
        public static int Elegir(string json, string nombre)
        {
            int primero = 0;
            foreach (Match m in Regex.Matches(json, "\"name\":\"((?:[^\"\\\\]|\\\\.)*)\"[^{}]*?\"id\":(\\d+)"))
            {
                int id;
                if (!int.TryParse(m.Groups[2].Value, out id)) continue;
                if (Simple(Regex.Unescape(m.Groups[1].Value)) == Simple(nombre)) return id;
                if (primero == 0) primero = id;
            }
            return primero;
        }
    }
}
