@echo off
setlocal EnableExtensions DisableDelayedExpansion
set "ROOT=%USERPROFILE%\MyApps\NotionDeskCalendar"
echo Exit Notion Desk Calendar from its notification-area icon before continuing.
pause
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v NotionDeskCalendar /f >nul 2>nul
if exist "%APPDATA%\Microsoft\Windows\Start Menu\Programs\Notion Desk Calendar.lnk" del /q "%APPDATA%\Microsoft\Windows\Start Menu\Programs\Notion Desk Calendar.lnk"
if exist "%ROOT%\" rmdir /s /q "%ROOT%"
if exist "%ROOT%\" goto failed
echo Uninstalled. Your online calendar was not changed.
pause
exit /b 0
:failed
echo Some files could not be removed. Exit the widget and try again.
pause
exit /b 1
