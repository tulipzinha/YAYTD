@echo off
setlocal
pushd "%~dp0" || exit /b 1
if not defined ISCC set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" for %%I in (ISCC.exe) do set "ISCC=%%~$PATH:I"
if not exist "%ISCC%" (
 echo Instale o Inno Setup 6 ou defina ISCC com o caminho de ISCC.exe.
 goto fail
)
call src\Compilar.cmd || goto fail
set "verApp="
for /f "tokens=2 delims==" %%V in ('findstr /c:"const string Number=" src\Updates.cs') do set "verApp=%%V"
set "verApp=%verApp:;=%"
set "verApp=%verApp:"=%"
if not defined verApp goto fail
if not exist dist mkdir dist
"%ISCC%" Setup.iss || goto fail
if not exist "dist\YAYTD-%verApp%-Setup.exe" goto fail
copy /y src\YAYTD.exe "dist\YAYTD-%verApp%-Portable.exe" || goto fail
echo OK - YAYTD %verApp% Portable + Setup
popd
exit /b 0
:fail
popd
exit /b 1
