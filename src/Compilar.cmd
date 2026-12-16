@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "net=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%net%\csc.exe" set "net=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
set "flags=/nologo /codepage:65001 /optimize+ /lib:%net%\WPF /r:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll,System.Web.Extensions.dll /resource:Strings.txt,Strings.txt /resource:Janela.xaml,Janela.xaml /resource:YAYTD.ico,YAYTD.ico /win32icon:YAYTD.ico"
"%net%\csc.exe" %flags% /target:winexe /out:YAYTD.exe App.cs Download.cs Extras.cs Language.cs Updates.cs Media.cs Modules.cs
if errorlevel 1 goto failed
echo YAYTD.exe criado.
popd
exit /b 0
:failed
popd
exit /b 1
