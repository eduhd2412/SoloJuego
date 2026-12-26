// Solo Juego - carátulas: se buscan en la tienda de Steam y se guardan en la PC.
using System;
using System.Drawing;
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
            DirectoryInfo d = new FileInfo(juego).Directory;
            while (d != null && d.Parent != null && Regex.IsMatch(d.Name, @"^(bin|bin64|x64|x86|win64|win32|binaries|retail|game|shipping)$", RegexOptions.IgnoreCase))
                d = d.Parent;
            string nombre = d == null || d.Parent == null ? Path.GetFileNameWithoutExtension(juego) : d.Name;
            return Regex.Replace(nombre, @"-\d+$", "");
        }

        static string Simple(string s) { return Regex.Replace(s.ToLowerInvariant(), "[^a-z0-9]", ""); }

        // Devuelve false si no hay carátula para ese nombre o no hay internet.
        public static bool Descargar(string juego, string nombre)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                int id = Buscar(nombre);
                string sinAnio = Regex.Replace(nombre, @"\s*\(?(19|20)\d\d\)?\s*$", "");
                if (id == 0 && sinAnio != nombre) id = Buscar(sinAnio);
                if (id == 0) return false;
                foreach (string url in new string[] {
                    "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/" + id + "/library_600x900.jpg",
                    "https://cdn.cloudflare.steamstatic.com/steam/apps/" + id + "/library_600x900.jpg",
                    "https://cdn.cloudflare.steamstatic.com/steam/apps/" + id + "/header.jpg" })
                {
                    try
                    {
                        using (WebClient w = new WebClient()) Poner(juego, w.DownloadData(url));
                        return true;
                    }
                    catch (WebException) { }
                }
            }
            catch { }
            return false;
        }

        static int Buscar(string nombre)
        {
            string json;
            using (WebClient w = new WebClient())
            {
                w.Encoding = Encoding.UTF8;
                json = w.DownloadString("https://store.steampowered.com/api/storesearch/?l=english&cc=US&term=" + Uri.EscapeDataString(nombre));
            }
            return Elegir(json, nombre);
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
