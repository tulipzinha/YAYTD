@echo off
setlocal
pushd "%~dp0" || exit /b 1
call npm.cmd ci || goto fail
call npm.cmd run check || goto fail
call npm.cmd test || goto fail
call npm.cmd run build || goto fail
cargo test --locked --release --manifest-path src-tauri\Cargo.toml -- --test-threads=1 || goto fail
cargo build --locked --release --manifest-path src-tauri\Cargo.toml || goto fail
if not exist release mkdir release
copy /y src-tauri\target\release\yaytd.exe release\YAYTD-0.3b-Portable.exe || goto fail
if not defined ISCC set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" for %%I in (ISCC.exe) do set "ISCC=%%~$PATH:I"
if not exist "%ISCC%" (
 echo Portable built. Install Inno Setup 6 or set ISCC to build the installer.
 goto fail
)
"%ISCC%" Setup.iss || goto fail
popd
exit /b 0
:fail
popd
exit /b 1
