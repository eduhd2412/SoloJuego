![Solo Juego](img/splash.png)

# Solo Juego

**Deja la PC dedicada a tu juego y la devuelve como estaba cuando terminas.**

## ¿Para qué fue hecho?
Para ayudar a la comunidad, sin fines comerciales. Nació de una idea de **Edu Gaming**, inspirada en la forma de trabajar de Razer Cortex: quitar lo que estorba en segundo plano mientras juegas. Se hizo primero para uso personal, en una PC con un i7-3770 y una RX 570, y se comparte para que quien quiera lo pruebe. Programado con la ayuda de **Claude** (IA).

## ¿Qué hace?
- Cierra los programas que tú marques y detiene servicios de Windows que no hacen falta para jugar.
- Pone el plan de energía de máximo rendimiento, si no está puesto, y da prioridad alta al juego.
- Si quieres, cierra el Explorador (barra de tareas y escritorio) mientras juegas.
- Al cerrar el juego **restaura todo**.
- Muestra tus juegos en **pantalla completa**, estilo consola, con carátulas y soporte para mando.
- Dibuja con **DirectX** (del 9 al 12, según tu PC), con un modo clásico de respaldo.

![Pantalla completa](capturas/pantalla_completa.png)
<sub>Vista de prueba con juegos de ejemplo, en dibujo clásico.</sub>

## Descargar
**[Instalador 1.0](versiones/SoloJuego-Setup-1.0.exe)** · [Sin instalar (ZIP)](versiones/SoloJuego-1.0.zip) · [Guía de uso](LEEME.md)

### Versión de prueba 1.1.5
[Instalador 1.1.5](versiones/SoloJuego-Setup-1.1.5.exe) · [Sin instalar (ZIP)](versiones/SoloJuego-1.1.5.zip)

Todavía **no está verificada por completo**. El código de `src` corresponde a esta versión.

Cambios desde la 1.0:
- Al jugar desde la pantalla completa queda un icono junto al reloj, y vuelve sola al cerrar el juego.
- Los `.exe` se abren desde su propia carpeta y sin permisos de administrador.
- Nueva detección del cierre del juego (otros procesos de su carpeta y procesos que quedan sin ventana).
- Abrir Solo Juego otra vez trae de vuelta el que está oculto.
- Roblox: nombre correcto y búsqueda de la versión más nueva tras actualizarse.
- Carátula creada con el icono del juego cuando no está en Steam.
- El registro se guarda en `%APPDATA%\SoloJuego\registro.txt`.

**Falta comprobar:** que restaure siempre al cerrar el juego (con y sin cerrar el Explorador), que Metro Exodus abra desde Solo Juego, el icono junto al reloj y el cambio de versión de Roblox. Para probar, desmarca primero **cerrar el Explorador**. Si te quedas sin barra de tareas: `Ctrl+Shift+Esc` > Ejecutar nueva tarea > `explorer.exe`.

## Antes de usarlo
- Para Windows 10 u 11 de 64 bits. Se ha probado en una sola PC con Windows 11.
- Pide permiso de administrador y no está firmado, así que Windows puede mostrar un aviso. El código está en [`src`](src) y [`dx`](dx).
- La mejora de rendimiento **no está medida**: depende de cada PC y de lo que tengas abierto.
- Para buscar carátulas envía a la tienda de Steam **el nombre del juego**. No recoge otros datos ni tiene publicidad.
- Guarda tu trabajo antes de jugar.
