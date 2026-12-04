@echo off
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Could not find csc.exe at %CSC%
  pause & exit /b 1
)
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /out:eGPU-Status.exe ^
  /win32icon:egpu-status.ico ^
  /reference:System.Management.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll ^
  /reference:System.IO.Compression.dll /reference:System.Web.Extensions.dll ^
  eGPU-Status.cs
if errorlevel 1 ( echo BUILD FAILED & pause & exit /b 1 )
echo.
echo Built eGPU-Status.exe
pause
