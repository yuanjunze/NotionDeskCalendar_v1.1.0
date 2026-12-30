@echo off
setlocal
cd /d "%~dp0"
set "SRC=%CD%\src"
set "FRAMEWORK=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FRAMEWORK%\csc.exe" set "FRAMEWORK=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
"%FRAMEWORK%\csc.exe" /nologo /target:winexe /optimize+ /platform:anycpu /codepage:65001 /out:"%CD%\NotionDeskCalendar.exe" /win32manifest:"%SRC%\app.manifest" /win32icon:"%SRC%\calendar.ico" /reference:"%FRAMEWORK%\System.dll" /reference:"%FRAMEWORK%\System.Core.dll" /reference:"%FRAMEWORK%\System.Windows.Forms.dll" /reference:"%FRAMEWORK%\System.Drawing.dll" /reference:"%FRAMEWORK%\System.Web.dll" /reference:"%FRAMEWORK%\System.Web.Extensions.dll" /reference:"%FRAMEWORK%\System.Security.dll" /reference:"%FRAMEWORK%\System.Xml.dll" "%SRC%\Program.cs" "%SRC%\Calendar.cs" "%SRC%\Settings.cs" "%SRC%\CalendarEvent.cs" "%SRC%\EventPresentation.cs"
if errorlevel 1 exit /b 1
if exist selftest.txt del /q selftest.txt
start "" /wait "%CD%\NotionDeskCalendar.exe" --self-test
if errorlevel 1 exit /b 1
if not exist selftest.txt exit /b 1
type selftest.txt
set /p "RESULT=" < selftest.txt
if not "%RESULT%"=="PASS" exit /b 1
exit /b 0
