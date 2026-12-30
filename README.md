# Notion Desk Calendar v1.1.0

[简体中文说明](README.zh-CN.md)

A lightweight, native Windows desktop agenda widget written in C# and WinForms. It reads Google Calendar events, including events shown in Notion Calendar when the same Google calendar is connected. This is an independent project, not affiliated with Notion or Google. It does not call the Notion Calendar API or sync Notion databases or Outlook directly.

## Features

- Compact dark agenda widget with configurable size, event count and position.
- Event titles and locations are displayed as returned by the calendar; accent colors are read from Google Calendar (`colorId` resolved through `colors.get`, or the calendar background color). Missing color metadata uses a single neutral UI accent; missing location is not displayed.
- Desktop embedding (Explorer WorkerW) with a non-topmost compatibility mode.
- Header dragging in compatibility mode; tray-assisted moving in embedded mode.
- Multiple monitors and position persistence.
- Read-only Google Calendar API with server-side recurrence expansion.
- Automatic refresh at each hour from 08:00 through 18:00 local time, plus manual refresh.
- Local encrypted credentials and event cache using Windows DPAPI for the current user.
- Start with Windows; tray controls; no Electron, Python or WebView runtime.

## Installation

1. Download and extract the complete source archive.
2. Exit a previous instance from its tray menu if necessary.
3. Run `Install.cmd`. It uses the installed .NET Framework 4.x C# compiler, runs an offline self-test and installs under `%USERPROFILE%\MyApps\NotionDeskCalendar`. It registers startup for the current user and starts the widget. No administrator rights or PowerShell are required. Managed PCs may still restrict compilation or execution.
4. Open Settings from the tray icon. See Google setup below.

To uninstall, exit the widget and run `Uninstall.cmd`. It removes the installed program, local configuration/cache and startup entry, but does not delete online events.

## Google Calendar setup (bring your own OAuth client)

Each user creates their own credentials. No shared OAuth JSON, API keys or personal account information is included in this repository.

1. Open [Google Auth Platform — Personal mode](https://console.cloud.google.com/auth/overview/personal), create a personal project and a **Desktop app** OAuth client, then download its JSON. Personal mode is restricted to the Google account that creates it.
2. In that project, verify that [Google Calendar API](https://console.cloud.google.com/apis/library/calendar-json.googleapis.com) is enabled.
3. In the widget settings, leave Google Calendar ID as `primary` for your main calendar, or enter another calendar ID. Select **Select OAuth JSON and sign in…**, choose the downloaded file, and authorize access in your browser.
4. Click Save. Use **Refresh now** from the tray to check synchronization.

If Personal mode is unavailable, create an External OAuth Desktop app in Google Auth Platform, add your own account as a test user, and configure the read-only events scope. External/Testing refresh tokens may expire after seven days. Follow Google's policies; do not share credentials or disable account security.

The widget requests `https://www.googleapis.com/auth/calendar.events.readonly` and `https://www.googleapis.com/auth/calendar.calendarlist.readonly` (read-only events and calendar color metadata). Existing event-only grants remain usable with a neutral color; sign in again using your existing OAuth JSON to grant color access. No new project is required. Google handles authentication in your browser; the widget does not collect your password. OAuth uses a local loopback redirect, PKCE and state checking. Events are read from the selected calendar with `singleEvents=true` and `showDeleted=false`; the app filters cancelled and declined events. It does not modify online events or upload them to a project-operated server.

Official documentation: [Google Auth Platform setup](https://support.google.com/cloud/answer/15544987), [OAuth for desktop apps](https://developers.google.com/identity/protocols/oauth2/native-app), [Calendar events.list](https://developers.google.com/workspace/calendar/api/v3/reference/events/list).

## Desktop behavior and limitations

- Desktop embedding depends on the Explorer WorkerW implementation, which can vary across Windows releases. If the widget is invisible, disable **Embed behind desktop icons** in Settings. Compatibility mode is not always visible after Win+D; restore it using the tray menu.
- Drag the header in compatibility mode. In embedded mode use **Move widget (drag header)** and then **Finish moving widget** from the tray.
- Refreshes and painting are designed to avoid unnecessary network requests and window reattachment; actual memory usage and flicker are hardware/OS dependent.
- Offline mode shows the last successful API cache. Changes are not necessarily visible until the next refresh.
- The current version supports one Google calendar ID, not arbitrary Notion or Microsoft 365 calendars.

## Source layout

```text
src/
  Program.cs      # Widget UI, desktop attachment, tray and scheduling
  CalendarEvent.cs # Provider-neutral event model
  EventPresentation.cs # Pure data-driven rendering mapping
  Calendar.cs     # Google API, OAuth, local storage and parser self-test
  Settings.cs     # Configuration UI
  app.manifest
  calendar.ico
Install.cmd
Uninstall.cmd
```

This is the general-purpose v1.1.0 refactor. The API cache is isolated by calendar ID and OAuth authorization; previous cache versions are intentionally ignored. Existing settings and OAuth grants remain usable. A GitHub Actions Windows build and offline test workflow is included. The source was scanned for personal literals and packaged, but it has not been compiled or run on Windows in the preparation environment. The included Windows CI has not yet been executed. The installer performs the offline self-test on the target machine before replacing the existing executable. Please test installation, login, refresh, drag, restart, and uninstall before treating a release as stable.

## Privacy and contributions

Never commit OAuth client JSON, access/refresh tokens, settings, cached events, or real calendar exports. Use synthetic data when reporting a bug and redact account information and meeting details. Issues and improvements are welcome.

License: to be selected by the repository owner before publication.
