# Solo Juego 0.8.1

![Solo Juego](img/splash.png)

Una idea de **Edu Gaming**, programada con la ayuda de **Claude** (IA). (versión de prueba)

Cierra lo que no hace falta mientras juegas y lo devuelve al terminar. Gratis, sin publicidad y sin recolectar datos.

## Cómo usarlo
1. Extrae el ZIP en una carpeta fija (no lo ejecutes dentro del ZIP).
2. Abre `SoloJuego.exe` y acepta el permiso de administrador.
   - Windows puede mostrar "Windows protegió su PC" porque el programa no está firmado. Si prefieres compilarlo tú, ejecuta `compilar.bat`: usa el compilador que ya trae Windows.
3. **Agregar juego…** y elige el `.exe` o `.bat` del juego (el del juego, no el del lanzador). Minecraft Java es `javaw.exe`.
4. Revisa la lista de programas y marca los que quieres cerrar. Se recuerda para la próxima.
5. Pulsa **Jugar**, o abre el juego como siempre con la opción de detección activada y el programa abierto.
6. Al cerrar el juego, todo se restaura solo. También está el botón **Restaurar todo**.

## Juegos con .bat
El juego se da por abierto mientras la consola del `.bat` siga abierta o esté en marcha algún `.exe` que el `.bat` mencione (también `java` y `javaw`). Si el `.bat` abre el juego de forma indirecta (por ejemplo, con un enlace de Steam) y se cierra enseguida, agrega también el `.exe` del juego.

## Pantalla completa
Muestra tus juegos como carátulas. La casilla **+** agrega un juego. Al elegir una carátula se aplican los ajustes solos, se abre el juego y al cerrarlo se restaura todo. El **engranaje** abre los ajustes. Con el clic derecho (o **X** en el mando) se cambia el nombre o la imagen.

Las carátulas se buscan en la tienda de Steam: para eso se envía a Steam **el nombre del juego**. Se guardan en tu PC. Sin internet el juego aparece sin carátula y se añade sola cuando vuelve la conexión.

## DirectX
La pantalla completa la dibuja la tarjeta gráfica con Direct3D 11 y Direct2D. Se usa el nivel más alto que tenga la PC (12.1, 12.0, 11.1, 11.0, 10.1, 10.0 o 9.x) y se muestra arriba, junto al estado. Si DirectX no está disponible o falla, se usa el dibujo clásico. Si quedó desactivado por un fallo y quieres reintentar, borra `%APPDATA%\SoloJuego\directx-fallo.txt`. El archivo `sjdx.dll` debe estar junto al programa; su código está en `dx\sjdx.cpp`.

## Qué hace
- Cambia al plan de máximo rendimiento (el del perfil RX570 si ya lo tienes) y al terminar vuelve al que usabas.
- Cierra los programas marcados. Si uno no se cierra porque pide guardar, lo deja abierto.
- Detiene los servicios marcados, sin cambiar su configuración de inicio.
- Da prioridad alta al juego (algunos anticheat no lo permiten).
- Fuera del Explorador (opcional), no toca Windows, drivers de video y audio, antivirus, anticheat ni lanzadores de juegos.

## Explorador
Con la opción activada, se cierra cuando el juego ya está en marcha y vuelve al cerrarlo. Si algo sale mal y no aparece la barra de tareas: **Ctrl+Shift+Esc > Ejecutar nueva tarea > `explorer.exe`**, o reinicia la PC.

## Si se apaga la PC o el programa falla
Antes de cambiar nada, anota el estado en `%APPDATA%\SoloJuego\estado.txt` y crea una tarea para restaurar al iniciar sesión (tarda unos 45 segundos). También restaura al volver a abrir el programa. No muevas la carpeta mientras el modo juego esté activo.

## Limitaciones conocidas
- Los programas se abren de nuevo, pero sin recuperar pestañas o documentos.
- Las apps de la Microsoft Store (por ejemplo, Teams nuevo) hay que abrirlas a mano.
- Si cierras la ventana del programa, se restaura todo.
