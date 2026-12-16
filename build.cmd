@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "FX=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FX%\csc.exe" set "FX=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%FX%\csc.exe" (
  echo Microsoft .NET Framework compiler not found.
  popd
  exit /b 1
)
if not exist bin mkdir bin
"%FX%\csc.exe" /nologo /target:winexe /optimize+ /win32manifest:src\app.manifest /win32icon:src\Polki.ico /out:bin\Polki.exe ^
  /reference:"%FX%\WPF\PresentationFramework.dll" /reference:"%FX%\WPF\PresentationCore.dll" ^
  /reference:"%FX%\WPF\WindowsBase.dll" /reference:"%FX%\Microsoft.VisualBasic.dll" ^
  /reference:System.Xaml.dll,System.Drawing.dll,System.Windows.Forms.dll src\Polki.cs
set "RESULT=%ERRORLEVEL%"
if "%RESULT%"=="0" echo Built bin\Polki.exe
popd
exit /b %RESULT%
