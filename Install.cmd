@echo off
setlocal EnableExtensions DisableDelayedExpansion
set "ROOT=%USERPROFILE%\MyApps\NotionDeskCalendar"
set "SRC=%~dp0src"
set "FRAMEWORK=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FRAMEWORK%\csc.exe" set "FRAMEWORK=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%FRAMEWORK%\csc.exe" goto no_compiler
if not exist "%SRC%\Program.cs" goto no_source
if not exist "%ROOT%\" mkdir "%ROOT%"
if not exist "%ROOT%\" goto failed
set "STAGE=%ROOT%\NotionDeskCalendar.new.exe"
set "EXE=%ROOT%\NotionDeskCalendar.exe"
echo Notion Desk Calendar v1.1.0
echo Compiling native Windows widget...
"%FRAMEWORK%\csc.exe" /nologo /target:winexe /optimize+ /platform:anycpu /codepage:65001 /out:"%STAGE%" /win32manifest:"%SRC%\app.manifest" /win32icon:"%SRC%\calendar.ico" /reference:"%FRAMEWORK%\System.dll" /reference:"%FRAMEWORK%\System.Core.dll" /reference:"%FRAMEWORK%\System.Windows.Forms.dll" /reference:"%FRAMEWORK%\System.Drawing.dll" /reference:"%FRAMEWORK%\System.Web.dll" /reference:"%FRAMEWORK%\System.Web.Extensions.dll" /reference:"%FRAMEWORK%\System.Security.dll" /reference:"%FRAMEWORK%\System.Xml.dll" "%SRC%\Program.cs" "%SRC%\Calendar.cs" "%SRC%\Settings.cs" "%SRC%\CalendarEvent.cs" "%SRC%\EventPresentation.cs"
if errorlevel 1 goto compile_failed
if not exist "%STAGE%" goto compile_failed
if exist "%ROOT%\selftest.txt" del /q "%ROOT%\selftest.txt"
if exist "%ROOT%\selftest.txt" goto stale_test
echo Running API / presentation / hourly schedule self-test...
start "" /wait "%STAGE%" --self-test
set "TEST_EXIT=%ERRORLEVEL%"
echo Self-test exit code: %TEST_EXIT%
if not exist "%ROOT%\selftest.txt" goto test_no_log
type "%ROOT%\selftest.txt"
if not "%TEST_EXIT%"=="0" goto test_failed
set "TEST_RESULT="
set /p "TEST_RESULT=" < "%ROOT%\selftest.txt"
if not "%TEST_RESULT%"=="PASS" goto test_failed
echo API / presentation / hourly schedule self-test passed.
move /y "%STAGE%" "%EXE%" >nul
if errorlevel 1 goto running
rem Preserve existing settings when upgrading from the old installation location.
if not exist "%ROOT%\settings.json" if exist "%LOCALAPPDATA%\NotionDeskCalendar\settings.json" copy /y "%LOCALAPPDATA%\NotionDeskCalendar\settings.json" "%ROOT%\settings.json" >nul
reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v NotionDeskCalendar /t REG_SZ /d "\"%EXE%\"" /f >nul
if errorlevel 1 goto startup_failed
echo Installed to "%ROOT%".
echo Startup enabled. Open Settings from the tray calendar icon.
start "" "%EXE%"
pause
exit /b 0
:startup_failed
echo Installed, but Windows refused the startup registration. Check with your IT administrator.
start "" "%EXE%"
pause
exit /b 1
:running
echo Could not replace the executable. If the widget is already running, exit it using the tray icon and rerun Install.cmd.
goto failed
:compile_failed
echo Compiler failed or did not produce the staged executable.
goto failed
:stale_test
echo Cannot remove the previous self-test log. Check file permissions.
goto failed
:test_no_log
echo The staged application did not write a self-test log.
echo Check whether Windows or your organization's application policy blocked execution.
echo Staged executable: "%STAGE%"
goto failed
:test_failed
echo API / presentation / hourly schedule self-test did not pass. The previous installation was not replaced.
echo Diagnostic file: "%ROOT%\selftest.txt"
goto failed
:no_compiler
echo .NET Framework 4.x C# compiler not found. Contact IT or enable the supported .NET Framework installation.
goto failed
:no_source
echo Source files not found. Extract the complete ZIP first.
:failed
echo Installation failed. See the messages above.
pause
exit /b 1
