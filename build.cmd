@echo off
rem Builds MeoCung.exe with the C# compiler that ships with Windows.
rem "build test" also runs the checks and redraws preview.png and cat.ico first.
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
set OPT=/nologo /optimize /codepage:65001 /platform:anycpu /nowarn:1607,618 /lib:"%FW%\WPF" /r:PresentationCore.dll /r:PresentationFramework.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:UIAutomationTypes.dll /r:UIAutomationClient.dll /r:System.Web.Extensions.dll /r:System.Security.dll
if not "%1"=="test" goto app
"%FW%\csc.exe" %OPT% /out:"%TEMP%\MeoCungTest.exe" Art.cs Coat.cs Brain.cs Eyes.cs Chat.cs Office.cs Dress.cs Voices.cs Fish.cs Snap.cs Test.cs || exit /b 1
"%TEMP%\MeoCungTest.exe" preview.png %2 %3 || exit /b 1
:app
"%FW%\csc.exe" %OPT% /target:winexe /win32icon:cat.ico /resource:cat.ico /resource:gru.wav /out:MeoCung.exe Art.cs Coat.cs Brain.cs Eyes.cs Chat.cs Office.cs Scenes.cs Manager.cs Planner.cs Editor.cs Cloud.cs Guests.cs Update.cs Dress.cs Voices.cs Fish.cs Fishing.cs Closet.cs Crowd.cs Snap.cs App.cs
