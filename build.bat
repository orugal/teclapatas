@echo off
rem Compila Teclapatas con el compilador de C# que ya trae Windows. No hay que instalar nada.
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo No se encontro .NET Framework 4.
  exit /b 1
)
if not exist bin mkdir bin
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /platform:anycpu ^
  /win32icon:assets\teclapatas.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /out:bin\Teclapatas.exe src\*.cs
if errorlevel 1 exit /b 1
echo Listo: bin\Teclapatas.exe
