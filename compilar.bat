@echo off
rem Compila SoloJuego.exe con el compilador que ya trae Windows. No hay que instalar nada.
cd /d "%~dp0"
set CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /out:SoloJuego.exe /win32icon:img\icono.ico /resource:img\splash.png,splash.png /resource:img\logo.png,logo.png /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.ServiceProcess.dll /r:System.Core.dll /r:System.Management.dll src\Nucleo.cs src\Ventana.cs src\Grande.cs src\Lienzo.cs src\Caratulas.cs
if errorlevel 1 (echo. & echo Hubo un error al compilar.) else (echo Listo: SoloJuego.exe)
pause
