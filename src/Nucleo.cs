// Solo Juego - lógica: qué se cierra, cómo se guarda y cómo se restaura.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace SoloJuego
{
    public class Programa_
    {
        public string Nombre;
        public long Memoria;
        public int Cantidad;
    }

    public class Ajustes
    {
        public List<string> Juegos = new List<string>();
        public HashSet<string> Cerrar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> NoCerrar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> Servicios = new HashSet<string>(Nucleo.ServiciosPorDefecto, StringComparer.OrdinalIgnoreCase);
        public bool Plan = true, Prioridad = true, Automatico = true, Explorador = true, Completa = true;
        public Dictionary<string, string> Nombres = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        static string Ruta { get { return Path.Combine(Nucleo.Carpeta, "ajustes.txt"); } }

        public bool DebeCerrar(string nombre)
        {
            if (Cerrar.Contains(nombre)) return true;
            if (NoCerrar.Contains(nombre)) return false;
            return Nucleo.MarcadosPorDefecto.Contains(nombre);
        }

        public static Ajustes Cargar()
        {
            Ajustes a = new Ajustes();
            if (!File.Exists(Ruta)) return a;
            a.Servicios.Clear();
            foreach (string linea in File.ReadAllLines(Ruta, Encoding.UTF8))
            {
                int i = linea.IndexOf('|');
                if (i < 0) continue;
                string clave = linea.Substring(0, i), valor = linea.Substring(i + 1);
                if (clave == "juego") a.Juegos.Add(valor);
                else if (clave == "cerrar") a.Cerrar.Add(valor);
                else if (clave == "nocerrar") a.NoCerrar.Add(valor);
                else if (clave == "servicio") a.Servicios.Add(valor);
                else if (clave == "plan") a.Plan = valor == "1";
                else if (clave == "prioridad") a.Prioridad = valor == "1";
                else if (clave == "automatico") a.Automatico = valor == "1";
                else if (clave == "explorador") a.Explorador = valor == "1";
                else if (clave == "completa") a.Completa = valor == "1";
                else if (clave == "nombre" && valor.IndexOf('|') > 0)
                    a.Nombres[valor.Substring(0, valor.IndexOf('|'))] = valor.Substring(valor.IndexOf('|') + 1);
            }
            return a;
        }

        public void Guardar()
        {
            List<string> l = new List<string>();
            foreach (string j in Juegos) l.Add("juego|" + j);
            foreach (string c in Cerrar) l.Add("cerrar|" + c);
            foreach (string c in NoCerrar) l.Add("nocerrar|" + c);
            foreach (string s in Servicios) l.Add("servicio|" + s);
            l.Add("plan|" + (Plan ? "1" : "0"));
            l.Add("prioridad|" + (Prioridad ? "1" : "0"));
            l.Add("automatico|" + (Automatico ? "1" : "0"));
            l.Add("explorador|" + (Explorador ? "1" : "0"));
            l.Add("completa|" + (Completa ? "1" : "0"));
            foreach (KeyValuePair<string, string> x in Nombres) l.Add("nombre|" + x.Key + "|" + x.Value);
            Directory.CreateDirectory(Nucleo.Carpeta);
            File.WriteAllLines(Ruta, l.ToArray(), Encoding.UTF8);
        }
    }

    public static class Nucleo
    {
        public static string Carpeta = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SoloJuego");

        static string RutaEstado { get { return Path.Combine(Carpeta, "estado.txt"); } }
        public static bool HayEstado { get { return File.Exists(RutaEstado); } }

        const string Tarea = "SoloJuegoRestaurar";
        const string PlanAltoRendimiento = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
        const string PlanMaximoBase = "e9a42b02-d5df-448d-aa00-03f14749eb61"; // Máximo rendimiento de Windows
        const string PlanPerfilRX570 = "7a1c5e70-5700-4c0d-9e0a-000000000570"; // el que crea PerfilRX570.ps1
        const string PlanSoloJuego = "7a1c5e70-5700-4c0d-9e0a-0000000501e0";

        // ¿Ya está puesto un plan de máximo rendimiento?
        public static bool PlanMaximoActivo()
        {
            try
            {
                string s = Ejecutar("powercfg.exe", "/getactivescheme").ToLowerInvariant();
                // El nombre puede llegar con los acentos mal codificados: se busca sin la primera sílaba.
                return s.Contains(PlanPerfilRX570) || s.Contains(PlanSoloJuego) || s.Contains(PlanMaximoBase)
                    || s.Contains("ximo rendimiento") || s.Contains("ltimate performance");
            }
            catch { return false; }
        }

        // Usa el plan del perfil RX570 si existe; si no, crea (una sola vez) uno de máximo rendimiento.
        static void PonerMaximoRendimiento(Action<string> log)
        {
            string lista = Ejecutar("powercfg.exe", "/list").ToLowerInvariant();
            string plan = lista.Contains(PlanPerfilRX570) ? PlanPerfilRX570 : PlanSoloJuego;
            if (!lista.Contains(plan))
            {
                try { Ejecutar("powercfg.exe", "/duplicatescheme " + PlanMaximoBase + " " + plan); }
                catch { Ejecutar("powercfg.exe", "/duplicatescheme " + PlanAltoRendimiento + " " + plan); }
                Ejecutar("powercfg.exe", "/changename " + plan + " \"Maximo rendimiento (Solo Juego)\"");
            }
            Ejecutar("powercfg.exe", "/setactive " + plan);
            log("Plan de energía: máximo rendimiento");
        }

        // Servicios que se pueden detener. No se cambia su tipo de inicio.
        public static readonly string[][] ServiciosDisponibles = new string[][] {
            new string[] { "WSearch", "Búsqueda de Windows (indexado)" },
            new string[] { "SysMain", "SysMain (precarga de programas)" },
            new string[] { "wuauserv", "Windows Update" },
            new string[] { "BITS", "Descargas en segundo plano (BITS)" },
            new string[] { "DoSvc", "Optimización de distribución" },
            new string[] { "DiagTrack", "Telemetría de Windows" },
            new string[] { "Spooler", "Cola de impresión (si no vas a imprimir)" }
        };
        public static readonly string[] ServiciosPorDefecto = { "WSearch", "SysMain", "wuauserv", "BITS", "DoSvc" };

        public static readonly HashSet<string> MarcadosPorDefecto = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "OneDrive", "Teams", "ms-teams", "Skype", "Dropbox", "GoogleDriveFS", "CCleaner64",
            "GoogleUpdate", "MicrosoftEdgeUpdate", "AdobeARM", "Creative Cloud"
        };

        // Nunca aparecen en la lista: sistema, video, audio, antivirus, anticheat y lanzadores de juegos.
        static readonly string[] Protegidos = {
            "SoloJuego", "FxSound", "explorer", "dwm", "csrss", "winlogon", "wininit", "services", "lsass", "svchost",
            "smss", "fontdrvhost", "sihost", "ctfmon", "taskhostw", "conhost", "audiodg", "RuntimeBroker",
            "ShellExperienceHost", "StartMenuExperienceHost", "SearchHost", "TextInputHost", "ApplicationFrameHost",
            "RadeonSoftware", "AMDRSServ", "amddvr", "amdow", "atiesrxx", "atieclxx", "cncmd", "MSIAfterburner",
            "RTSS", "RTSSHooksLoader64", "EncoderServer", "nvcontainer",
            "steam", "steamwebhelper", "steamservice", "GameOverlayUI", "EpicGamesLauncher", "EpicWebHelper",
            "Battle.net", "Agent", "EADesktop", "EABackgroundService", "upc", "UbisoftConnect", "UplayWebCore",
            "RiotClientServices", "GalaxyClient", "Launcher", "LauncherPatcher", "SocialClubHelper",
            "MinecraftLauncher", "java", "javaw", "XboxPcApp", "GameBar", "gamingservices", "GameInputRedistService", "GameInputRawInputProxy"
        };
        static readonly string[] PrefijosProtegidos = {
            "MsMpEng", "NisSrv", "SecurityHealth", "avast", "avg", "avp", "mbam", "ekrn", "egui", "bdagent",
            "bdservicehost", "mcafee", "mcshield", "norton", "EasyAntiCheat", "BEService", "vgc", "vgtray",
            "FACEIT", "Rtk", "Nahimic", "voicemeeter", "amd", "Radeon", "nvidia"
        };
        static readonly string[] CarpetasProtegidas = {
            @"\AMD\", @"\NVIDIA", @"\Realtek\", @"\Windows Defender", @"\EasyAntiCheat", @"\Riot Vanguard\"
        };

        public static bool EsProtegido(string nombre, string ruta)
        {
            if (Protegidos.Contains(nombre, StringComparer.OrdinalIgnoreCase)) return true;
            if (PrefijosProtegidos.Any(p => nombre.StartsWith(p, StringComparison.OrdinalIgnoreCase))) return true;
            if (CarpetasProtegidas.Any(c => ruta.IndexOf(c, StringComparison.OrdinalIgnoreCase) >= 0)) return true;
            string win = Environment.GetEnvironmentVariable("SystemRoot");
            return !string.IsNullOrEmpty(win) && ruta.StartsWith(win + "\\", StringComparison.OrdinalIgnoreCase);
        }

        static string RutaDe(Process p)
        {
            try { return p.MainModule.FileName; } catch { return null; }
        }

        public static List<Programa_> ProgramasAbiertos()
        {
            Dictionary<string, Programa_> d = new Dictionary<string, Programa_>(StringComparer.OrdinalIgnoreCase);
            int sesion = Process.GetCurrentProcess().SessionId, yo = Process.GetCurrentProcess().Id;
            foreach (Process p in Process.GetProcesses())
            {
                try
                {
                    if (p.Id == yo || p.SessionId != sesion) continue;
                    string ruta = RutaDe(p);
                    if (ruta == null || EsProtegido(p.ProcessName, ruta)) continue;
                    Programa_ x;
                    if (!d.TryGetValue(p.ProcessName, out x))
                        d[p.ProcessName] = x = new Programa_ { Nombre = p.ProcessName };
                    x.Memoria += p.WorkingSet64;
                    x.Cantidad++;
                }
                catch { }
            }
            return d.Values.OrderByDescending(x => x.Memoria).ToList();
        }

        static bool EsScript(string ruta)
        {
            return ruta.EndsWith(".bat", StringComparison.OrdinalIgnoreCase)
                || ruta.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase);
        }

        // Herramientas y lanzadores que un .bat puede nombrar y que no son el juego.
        static readonly string[] NoSonJuego = {
            "cmd", "powershell", "pwsh", "taskkill", "tasklist", "timeout", "ping", "reg", "sc", "net",
            "explorer", "conhost", "find", "findstr", "where", "xcopy", "robocopy", "powercfg", "schtasks",
            "steam", "EpicGamesLauncher", "Battle.net", "EADesktop", "upc", "GalaxyClient",
            "RiotClientServices", "MSIAfterburner", "RTSS"
        };

        // Nombres de proceso que corresponden a un juego de la lista.
        public static List<string> NombresDe(string rutaJuego)
        {
            if (!EsScript(rutaJuego))
                return new List<string> { Path.GetFileNameWithoutExtension(rutaJuego) };

            // En un .bat se buscan los .exe que menciona (y java/javaw, para Minecraft).
            List<string> nombres = new List<string>();
            try
            {
                foreach (string cruda in File.ReadAllLines(rutaJuego, Encoding.Default))
                {
                    string l = cruda.Trim().TrimStart(new char[] { '@' });
                    if (l.StartsWith("::") || l.StartsWith("rem ", StringComparison.OrdinalIgnoreCase)) continue;
                    foreach (Match m in Regex.Matches(l, "\"([^\"]*?\\.exe)\"", RegexOptions.IgnoreCase))
                        nombres.Add(m.Groups[1].Value);
                    string resto = Regex.Replace(l, "\"[^\"]*\"", " ");
                    foreach (Match m in Regex.Matches(resto, @"[^\s=&|<>()]+\.exe|(?<![\w.\\-])javaw?(?![\w.\\-])", RegexOptions.IgnoreCase))
                        nombres.Add(m.Value);
                }
            }
            catch (IOException) { }
            return nombres
                .Select(x => x.Substring(x.LastIndexOfAny(new char[] { '\\', '/' }) + 1))
                .Select(x => x.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? x.Substring(0, x.Length - 4) : x)
                .Where(x => x.Length > 0 && x.IndexOf('%') < 0 && !NoSonJuego.Contains(x, StringComparer.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        static List<string> consolas = new List<string>();
        static DateTime consultadas;

        // ¿Hay una consola ejecutando este .bat?
        static bool ScriptEnMarcha(string ruta)
        {
            List<string> lineas;
            lock (NoSonJuego)
            {
                if ((DateTime.UtcNow - consultadas).TotalSeconds > 1)
                {
                    List<string> nuevas = new List<string>();
                    try
                    {
                        using (ManagementObjectSearcher s = new ManagementObjectSearcher(
                            "SELECT CommandLine FROM Win32_Process WHERE Name='cmd.exe'"))
                            foreach (ManagementObject o in s.Get())
                            {
                                string linea = o["CommandLine"] as string;
                                if (linea != null) nuevas.Add(linea);
                            }
                    }
                    catch { }
                    consolas = nuevas;
                    consultadas = DateTime.UtcNow;
                }
                lineas = consolas;
            }
            return lineas.Any(l => l.IndexOf(ruta, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        public static bool EstaAbierto(string rutaJuego)
        {
            if (NombresDe(rutaJuego).Any(n => Process.GetProcessesByName(n).Length > 0)) return true;
            return EsScript(rutaJuego) && ScriptEnMarcha(rutaJuego);
        }

        // Algunos juegos abren otro .exe desde su propia carpeta y cierran el primero.
        public static bool HayProcesoEnCarpeta(string rutaJuego)
        {
            if (EsScript(rutaJuego)) return false;
            string carpeta = Path.GetDirectoryName(rutaJuego);
            if (string.IsNullOrEmpty(carpeta) || carpeta == Path.GetPathRoot(rutaJuego)) return false;
            carpeta = carpeta.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            int yo = Process.GetCurrentProcess().Id;
            foreach (Process p in Process.GetProcesses())
            {
                if (p.Id == yo || NoSonJuego.Contains(p.ProcessName, StringComparer.OrdinalIgnoreCase)) continue;
                string r = RutaDe(p);
                if (r != null && r.StartsWith(carpeta, StringComparison.OrdinalIgnoreCase)
                    && (Environment.OSVersion.Platform != PlatformID.Win32NT || TieneVentana(p))
                    && p.ProcessName.IndexOf("crash", StringComparison.OrdinalIgnoreCase) < 0) return true;
            }
            return false;
        }

        // ¿Algún proceso del juego tiene ventana? Al cerrar, algunos dejan el proceso colgado sin ella.
        public static bool TieneVentanaElJuego(string rutaJuego)
        {
            if (EsScript(rutaJuego) && NombresDe(rutaJuego).Count == 0) return true;
            if (NombresDe(rutaJuego).Any(n => Process.GetProcessesByName(n).Any(p => TieneVentana(p)))) return true;
            return HayProcesoEnCarpeta(rutaJuego); // ya solo cuenta los que tienen ventana
        }

        public static void PonerPrioridad(string rutaJuego)
        {
            foreach (string nombre in NombresDe(rutaJuego))
                foreach (Process p in Process.GetProcessesByName(nombre))
                {
                    try { if (p.PriorityClass != ProcessPriorityClass.High) p.PriorityClass = ProcessPriorityClass.High; }
                    catch { } // algunos anticheat no lo permiten
                }
        }

        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();

        // Se llama cuando el juego ya está abierto: cierra la barra de tareas y el escritorio.
        public static void CerrarExplorador(Action<string> log)
        {
            if (!HayEstado || File.ReadAllLines(RutaEstado).Contains("explorador|1")) return;
            try
            {
                Anotar("explorador|1");
                // Con taskkill, Windows no lo vuelve a abrir por su cuenta.
                Ejecutar("taskkill.exe", "/f /im explorer.exe");
                log("Explorador cerrado. Vuelve al restaurar.");
            }
            catch (Exception e) { log("No se cerró el Explorador: " + e.Message); }
        }

        static bool HayEscritorio()
        {
            try { return GetShellWindow() != IntPtr.Zero; }
            catch { return Process.GetProcessesByName("explorer").Length > 0; }
        }

        // El Explorador se abre con una tarea sin privilegios: si se abriera directamente desde aquí,
        // todo lo que se lance después tendría permisos de administrador.
        static bool DevolverEscritorio(Action<string> log)
        {
            if (HayEscritorio()) return true;
            const string tarea = "SoloJuegoEscritorio";
            string xml = Path.Combine(Carpeta, "escritorio.xml");
            try
            {
                string usuario = System.Security.SecurityElement.Escape(Environment.UserDomainName + "\\" + Environment.UserName);
                File.WriteAllText(xml,
                    "<?xml version=\"1.0\" encoding=\"UTF-16\"?>" +
                    "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
                    "<Principals><Principal id=\"u\"><UserId>" + usuario + "</UserId>" +
                    "<LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>" +
                    "<Settings><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>" +
                    "<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>" +
                    "<ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>4</Priority></Settings>" +
                    "<Actions Context=\"u\"><Exec><Command>" +
                    System.Security.SecurityElement.Escape(Path.Combine(Environment.GetEnvironmentVariable("SystemRoot") ?? @"C:\Windows", "explorer.exe")) +
                    "</Command></Exec></Actions></Task>", Encoding.Unicode);
                Ejecutar("schtasks.exe", "/create /f /tn " + tarea + " /xml \"" + xml + "\"");
                Ejecutar("schtasks.exe", "/run /tn " + tarea);
                for (int i = 0; i < 60 && !HayEscritorio(); i++) Thread.Sleep(250);
                Ejecutar("schtasks.exe", "/delete /f /tn " + tarea);
            }
            catch (Exception e) { log("No se pudo abrir el Explorador: " + e.Message); }
            if (!HayEscritorio())
            {
                log("Abre el Explorador a mano: Ctrl+Shift+Esc > Ejecutar nueva tarea > explorer.exe");
                return false;
            }
            Thread.Sleep(2000);
            log("Explorador restaurado");
            return true;
        }

        // Roblox cambia de carpeta al actualizarse: se usa la versión más nueva que haya.
        public static string RutaReal(string juego)
        {
            try
            {
                if (File.Exists(juego) || !Path.GetFileName(juego).Equals("RobloxPlayerBeta.exe", StringComparison.OrdinalIgnoreCase)) return juego;
                string versiones = Path.GetDirectoryName(Path.GetDirectoryName(juego));
                string nueva = Directory.GetDirectories(versiones, "version-*")
                    .Select(d => Path.Combine(d, "RobloxPlayerBeta.exe")).Where(File.Exists)
                    .OrderByDescending(f => File.GetLastWriteTimeUtc(f)).FirstOrDefault();
                return nueva ?? juego;
            }
            catch (Exception) { return juego; }
        }

        // Se abre a través del Explorador para que NO herede permisos de administrador.
        public static void Abrir(string ruta)
        {
            if (!DevolverEscritorio(t => { })) throw new Exception("El Explorador está cerrado.");
            // Un .exe se abre desde su propia carpeta, como al hacer doble clic: muchos juegos lo necesitan.
            if (ruta.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                try { AbrirEnSuCarpeta(ruta); return; }
                catch (Exception) { } // si la tarea falla, se abre como antes
            }
            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + ruta + "\"") { UseShellExecute = false });
        }

        // Tarea temporal sin privilegios, que permite indicar la carpeta de trabajo.
        static void AbrirEnSuCarpeta(string ruta)
        {
            string tarea = "SoloJuegoAbrir" + Guid.NewGuid().ToString("N").Substring(0, 8);
            string xml = Path.Combine(Carpeta, tarea + ".xml");
            Directory.CreateDirectory(Carpeta);
            File.WriteAllText(xml, XmlTarea(ruta, Path.GetDirectoryName(ruta)), Encoding.Unicode);
            try
            {
                Ejecutar("schtasks.exe", "/create /f /tn " + tarea + " /xml \"" + xml + "\"");
                Ejecutar("schtasks.exe", "/run /tn " + tarea);
                Thread.Sleep(2000);
            }
            finally
            {
                try { Ejecutar("schtasks.exe", "/delete /f /tn " + tarea); } catch { }
                try { File.Delete(xml); } catch { }
            }
        }

        public static string XmlTarea(string programa, string carpeta)
        {
            string usuario = System.Security.SecurityElement.Escape(Environment.UserDomainName + "\\" + Environment.UserName);
            return "<?xml version=\"1.0\" encoding=\"UTF-16\"?>" +
                "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
                "<Principals><Principal id=\"u\"><UserId>" + usuario + "</UserId>" +
                "<LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>" +
                "<Settings><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>" +
                "<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>" +
                "<ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>4</Priority></Settings>" +
                "<Actions Context=\"u\"><Exec><Command>" + System.Security.SecurityElement.Escape(programa) +
                "</Command><WorkingDirectory>" + System.Security.SecurityElement.Escape(carpeta) +
                "</WorkingDirectory></Exec></Actions></Task>";
        }

        static string Ejecutar(string exe, string args)
        {
            ProcessStartInfo i = new ProcessStartInfo(exe, args) {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
            using (Process p = Process.Start(i))
            {
                string salida = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                if (p.ExitCode != 0) throw new Exception(exe + " devolvió " + p.ExitCode);
                return salida;
            }
        }

        static void Anotar(string linea)
        {
            Directory.CreateDirectory(Carpeta);
            File.AppendAllText(RutaEstado, linea + Environment.NewLine, Encoding.UTF8);
        }

        public static void Activar(Ajustes a, Action<string> log)
        {
            if (HayEstado) { log("El modo juego ya está activo."); return; }
            Anotar("arranque|" + HoraArranque());

            try
            {
                string exe = Process.GetCurrentProcess().MainModule.FileName;
                Ejecutar("schtasks.exe", "/create /f /tn " + Tarea + " /sc onlogon /rl highest /tr \"\\\"" + exe + "\\\" --restaurar\"");
            }
            catch (Exception e) { log("Aviso: no se creó la restauración al iniciar sesión (" + e.Message + ")"); }

            if (a.Plan && !PlanMaximoActivo())
            {
                try
                {
                    Match m = Regex.Match(Ejecutar("powercfg.exe", "/getactivescheme"), @"[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}");
                    if (m.Success)
                    {
                        Anotar("plan|" + m.Value);
                        PonerMaximoRendimiento(log);
                    }
                }
                catch (Exception e) { log("No se cambió el plan de energía: " + e.Message); }
            }

            foreach (Programa_ x in ProgramasAbiertos())
            {
                if (!a.DebeCerrar(x.Nombre)) continue;
                if (a.Juegos.Any(j => NombresDe(j).Contains(x.Nombre, StringComparer.OrdinalIgnoreCase))) continue;
                Cerrar(x.Nombre, log);
            }

            foreach (string[] s in ServiciosDisponibles)
                if (a.Servicios.Contains(s[0])) Detener(s[0], log);
        }

        static void Cerrar(string nombre, Action<string> log)
        {
            Process[] ps = Process.GetProcessesByName(nombre);
            HashSet<string> rutas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Process p in ps) { string r = RutaDe(p); if (r != null) rutas.Add(r); }
            foreach (string r in rutas) Anotar("programa|" + r);

            // Primero se pide el cierre normal a las ventanas.
            bool pidio = false;
            foreach (Process p in ps) { try { pidio |= p.CloseMainWindow(); } catch { } }
            if (pidio)
            {
                for (int i = 0; i < 20 && ps.Any(p => TieneVentana(p)); i++) Thread.Sleep(250);
                if (ps.Any(p => TieneVentana(p)))
                {
                    log("Se deja abierto (puede tener algo sin guardar): " + nombre);
                    return;
                }
            }
            foreach (Process p in ps)
            {
                try { if (!p.HasExited) { p.Kill(); p.WaitForExit(2000); } }
                catch { }
            }
            log((Process.GetProcessesByName(nombre).Length == 0 ? "Cerrado: " : "No se pudo cerrar del todo: ") + nombre);
        }

        static bool TieneVentana(Process p)
        {
            try { p.Refresh(); return !p.HasExited && p.MainWindowHandle != IntPtr.Zero; }
            catch { return false; }
        }

        static void Detener(string nombre, Action<string> log)
        {
            try
            {
                using (ServiceController s = new ServiceController(nombre))
                {
                    if (s.Status != ServiceControllerStatus.Running) return;
                    // Detener un servicio detiene también a los que dependen de él: se anotan todos.
                    foreach (ServiceController d in s.DependentServices)
                        if (d.Status == ServiceControllerStatus.Running) Anotar("dependiente|" + d.ServiceName);
                    Anotar("servicio|" + nombre);
                    s.Stop();
                    s.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(10));
                    log("Servicio detenido: " + nombre);
                }
            }
            catch (Exception e) { log("No se pudo detener " + nombre + ": " + e.Message); }
        }

        static bool Iniciar(string nombre, Action<string> log)
        {
            try
            {
                using (ServiceController s = new ServiceController(nombre))
                {
                    if (s.Status != ServiceControllerStatus.Running)
                    {
                        if (s.Status != ServiceControllerStatus.StartPending) s.Start();
                        s.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(15));
                    }
                    log("Servicio restaurado: " + nombre);
                }
                return true;
            }
            catch (Exception e) { log("No se pudo iniciar " + nombre + ": " + e.Message); return false; }
        }

        public static void Restaurar(Action<string> log)
        {
            if (!HayEstado) { log("No hay nada que restaurar."); return; }
            string[] lineas = File.ReadAllLines(RutaEstado, Encoding.UTF8);
            List<string> pendientes = new List<string>();
            // Primero los servicios principales y después los que dependen de ellos.
            foreach (string clave in new string[] { "plan", "servicio", "dependiente", "explorador", "programa" })
            {
                foreach (string linea in lineas.Where(l => l.StartsWith(clave + "|")).Distinct())
                {
                    string valor = linea.Substring(clave.Length + 1);
                    if (clave == "plan")
                    {
                        Guid g;
                        if (!Guid.TryParse(valor, out g)) continue;
                        try { Ejecutar("powercfg.exe", "/setactive " + g); log("Plan de energía restaurado"); }
                        catch (Exception e) { log("No se restauró el plan de energía: " + e.Message); pendientes.Add(linea); }
                    }
                    else if (clave == "explorador")
                    {
                        if (!DevolverEscritorio(log)) pendientes.Add(linea);
                    }
                    else if (clave == "programa")
                    {
                        string nombre = Path.GetFileNameWithoutExtension(valor);
                        if (Process.GetProcessesByName(nombre).Length > 0) continue;
                        if (!File.Exists(valor) || valor.IndexOf(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            log("Ábrelo a mano si lo necesitas: " + nombre);
                            continue;
                        }
                        try { Abrir(valor); log("Abierto de nuevo: " + nombre); }
                        catch (Exception e) { log("No se pudo abrir " + nombre + ": " + e.Message); }
                    }
                    else if (!Iniciar(valor, log)) pendientes.Add(linea);
                }
            }

            if (pendientes.Count > 0)
            {
                File.WriteAllLines(RutaEstado, pendientes.ToArray(), Encoding.UTF8);
                log("Quedó algo pendiente. Pulsa \"Restaurar todo\" otra vez.");
                return;
            }
            File.Delete(RutaEstado);
            try { Ejecutar("schtasks.exe", "/delete /f /tn " + Tarea); } catch { }
            log("Todo restaurado.");
        }

        [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
        [StructLayout(LayoutKind.Sequential)]
        struct Memoria { public uint Largo, Carga; public ulong Total, Libre, A, B, C, D, E; }
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Memoria m);

        static string HoraArranque()
        {
            try { return DateTime.Now.AddMilliseconds(-(double)GetTickCount64()).ToString("o"); }
            catch { return ""; }
        }

        public static double RamLibreGB()
        {
            try
            {
                Memoria m = new Memoria();
                m.Largo = (uint)Marshal.SizeOf(typeof(Memoria));
                return GlobalMemoryStatusEx(ref m) ? m.Libre / 1073741824.0 : 0;
            }
            catch { return 0; }
        }
    }
}
