@echo off
rem Builds MeoCung.exe from src with the C# compiler that ships with Windows.
rem "build test" also runs the checks and redraws preview.png and cat.ico first.
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
set OPT=/nologo /optimize /codepage:65001 /platform:anycpu /nowarn:1607,618 /lib:"%FW%\WPF" /r:PresentationCore.dll /r:PresentationFramework.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:UIAutomationTypes.dll /r:UIAutomationClient.dll /r:System.Web.Extensions.dll /r:System.Security.dll
if not "%1"=="test" goto app
"%FW%\csc.exe" %OPT% /main:Test /resource:assets\gru.wav,gru.wav /resource:assets\Signika-SemiBold.ttf,Signika-SemiBold.ttf /resource:assets\Signika-Bold.ttf,Signika-Bold.ttf /out:"%TEMP%\MeoCungTest.exe" /recurse:src\*.cs test\Test.cs test\Screens.cs || exit /b 1
"%TEMP%\MeoCungTest.exe" assets\preview.png %2 %3 || exit /b 1
:app
"%FW%\csc.exe" %OPT% /target:winexe /win32icon:assets\cat.ico /resource:assets\cat.ico,cat.ico /resource:assets\gru.wav,gru.wav /resource:assets\Signika-SemiBold.ttf,Signika-SemiBold.ttf /resource:assets\Signika-Bold.ttf,Signika-Bold.ttf /out:MeoCung.exe /recurse:src\*.cs
