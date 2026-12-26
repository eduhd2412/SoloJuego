![Solo Juego](img/splash.png)

# Solo Juego

Cierra lo que no hace falta mientras juegas y lo devuelve al terminar. Gratis y sin publicidad.
Una idea de **Edu Gaming**, programada con la ayuda de **Claude** (IA).

## Descargar
**[Instalador 0.8.1](versiones/SoloJuego-Setup-0.8.1.exe)** · [Versión sin instalar (ZIP)](versiones/SoloJuego-0.8.1.zip) · [Guía de uso](LEEME.md)

El programa no está firmado, así que Windows puede mostrar un aviso. Úsalo bajo tu propio criterio; el código está en [`src`](src).

## Pantalla completa
![Pantalla completa](capturas/06_pantalla_completa_ejemplo.png)
<sub>Vista de prueba con carátulas de ejemplo.</sub>

## Progreso del proyecto
| Versión | Qué cambió | Descarga | Estado |
|---|---|---|---|
| 0.1 | Primera ventana: cerrar programas, detener servicios y restaurar | [ZIP](versiones/SoloJuego-0.1.zip) | Intento inicial |
| 0.2 | Admite juegos `.bat` y `.cmd` | [ZIP](versiones/SoloJuego-0.2.zip) | El primer ejecutable falló en Windows (`TrimStart`) |
| 0.2.1 | Corrige ese intento | [ZIP](versiones/SoloJuego-0.2.1.zip) | |
| 0.3 | Plan de energía de máximo rendimiento | [ZIP](versiones/SoloJuego-0.3.zip) | Probada en Windows 11: activa y restaura |
| 0.4 | Cierra el Explorador, icono, presentación e instalador | [ZIP](versiones/SoloJuego-0.4.zip) · [Instalador](versiones/SoloJuego-Setup-0.4.exe) | Sin probar en Windows |
| 0.5 | Pantalla completa con carátulas, casilla «+», engranaje y plan de energía que se oculta si ya está puesto | [ZIP](versiones/SoloJuego-0.5.zip) · [Instalador](versiones/SoloJuego-Setup-0.5.exe) | La pantalla completa abrió en Windows 11; faltaban algunas carátulas |
| 0.5.1 | Busca carátulas de los juegos que ya estaban en la lista | [ZIP](versiones/SoloJuego-0.5.1.zip) · [Instalador](versiones/SoloJuego-Setup-0.5.1.exe) | Sin probar en Windows |
| 0.6 | Pantalla completa animada estilo consola; carátulas de juegos nuevos y descarga automática al volver internet | [ZIP](versiones/SoloJuego-0.6.zip) · [Instalador](versiones/SoloJuego-Setup-0.6.exe) | Probada en Windows 11: carátulas bien, animación lenta |
| 0.7 | Animación más ligera y arrastre libre por las carátulas | [ZIP](versiones/SoloJuego-0.7.zip) · [Instalador](versiones/SoloJuego-Setup-0.7.exe) | Sin probar en Windows |
| 0.8 | Pantalla completa dibujada por la tarjeta gráfica (DirectX 9 a 12), con dibujo clásico de respaldo | [ZIP](versiones/SoloJuego-0.8.zip) · [Instalador](versiones/SoloJuego-Setup-0.8.exe) | DirectX 12 arrancó en Windows 11; la pantalla se cortaba abajo |
| 0.8.1 | La pantalla completa se ajusta sola a la pantalla | [ZIP](versiones/SoloJuego-0.8.1.zip) · [Instalador](versiones/SoloJuego-Setup-0.8.1.exe) | Sin probar en Windows |

Los ejecutables de 0.1 a 0.4 de esta tabla se recompilaron desde el código de cada versión con las bibliotecas de .NET Framework 4.8, por lo que no reproducen el fallo de `TrimStart`.

## Las pruebas, en imágenes
Equipo: i7-3770, placa H61, RX 570 4 GB, 16 GB de RAM, Windows 11.

**Primer intento en Windows (0.2)**
![Intento con TrimStart](capturas/01_primer_intento_trimstart.png)

**Modo juego activo (0.3)**
![Modo juego activo](capturas/02_modo_juego_activo.png)

**Todo restaurado al cerrar el juego (0.3)**
![Todo restaurado](capturas/03_todo_restaurado.png)

**En juego (Call of Duty): antes, por la mañana, y con Solo Juego activo**
![Antes](capturas/04_cod_antes.jpg)
![Con Solo Juego](capturas/05_cod_despues.jpg)

> La mejora de rendimiento **todavía no está medida**: las dos capturas son de momentos distintos y no sirven como comparación.
