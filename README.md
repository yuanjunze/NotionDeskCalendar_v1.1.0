# Notion Desk Calendar

[简体中文](README.zh-CN.md)

A lightweight desktop calendar widget for Windows 10 and 11, built with C# and WinForms. View upcoming events directly on your desktop without opening a browser or a full calendar application.

The widget reads Google Calendar through its official API. Events created in Notion Calendar are also displayed when they belong to the same connected Google calendar.

## Features

- Minimal dark interface showing upcoming events, times, locations and calendar colors.
- Desktop embedding, draggable positioning and multi-monitor support.
- Configurable widget width and number of visible events.
- Automatic startup with Windows and system tray controls.
- Hourly synchronization from 08:00 to 18:00, with manual refresh available at any time.
- Read-only Google Calendar API access, with recurring events resolved by Google.
- Encrypted local credentials and offline calendar cache using Windows DPAPI.
- Native WinForms rendering with double buffering and on-demand repainting; no Electron, Python or embedded browser runtime.

## Installation

**Requirements:** Windows 10 or 11, the .NET Framework 4.x C# compiler, a Google account and an internet connection for authorization and synchronization.

1. Download the source archive from GitHub Releases (or select **Code → Download ZIP** in this repository).
2. Extract the entire archive and run `Install.cmd`.
3. The installer compiles the application, runs offline self-tests and registers automatic startup for the current Windows user.
4. Open **Settings…** from the notification-area calendar icon to connect your account.

Installation directory:

```text
%USERPROFILE%\MyApps\NotionDeskCalendar
```

No administrator privileges, PowerShell scripts or Visual Studio installation are normally required. Managed Windows devices may impose additional restrictions.

## Connect Google Calendar

Each user creates their own OAuth client. Use the same Google account that you connect to Notion Calendar. No public calendar or shared API credentials are required.

### 1. Create OAuth credentials

**Recommended for personal use:** open [Google Auth Platform — Personal mode](https://console.cloud.google.com/auth/overview/personal), if available for your account. Create a personal project, select **Desktop app** and download the OAuth client JSON. Personal mode credentials are intended for the account that creates them.

In the same project, open [Google Calendar API](https://console.cloud.google.com/apis/library/calendar-json.googleapis.com) and ensure the API is enabled.

If Personal mode is unavailable, create an External OAuth desktop client in [Google Auth Platform](https://console.cloud.google.com/auth/overview), configure the read-only scopes below and add your account under **Audience → Test users** if the app is in Testing mode. External/Testing refresh tokens for calendar access generally expire after seven days; follow Google's publishing and verification policies for longer-term use.

The application requests these read-only permissions:

| OAuth scope                                                      | Purpose                               |
| ---------------------------------------------------------------- | ------------------------------------- |
| `https://www.googleapis.com/auth/calendar.events.readonly`       | Read calendar events                  |
| `https://www.googleapis.com/auth/calendar.calendarlist.readonly` | Read calendar list and color metadata |

### 2. Authorize the widget

1. Right-click the widget's tray icon and select **Settings…**.
2. Leave **Google Calendar ID** as `primary` for your main calendar, or enter another accessible Google calendar ID.
3. Select **Select OAuth JSON and sign in…** and choose the downloaded desktop client JSON.
4. Complete Google sign-in and grant the requested read-only access in your browser.
5. Return to the application, confirm that calendar access is verified, then click **Save**.
6. Select **Refresh now** from the tray to check the connection.

The widget uses the system browser, a local loopback redirect, PKCE and state validation. It does not collect your Google password. Each user keeps their OAuth JSON and tokens private.

## Usage

| Tray option                                 | Action                                               |
| ------------------------------------------- | ---------------------------------------------------- |
| Settings…                                   | Configure the calendar connection and desktop layout |
| Refresh now                                 | Synchronize events immediately                       |
| Move widget (drag header)                   | Enter positioning mode when embedded on the desktop  |
| Finish moving widget                        | Save the position and return to desktop embedding    |
| Open Notion Calendar / Open Google Calendar | Open the corresponding calendar website              |
| Show / hide widget                          | Toggle visibility                                    |
| Start with Windows                          | Enable or disable automatic startup                  |
| Exit                                        | Close the application                                |

In compatibility mode, drag the header directly to move the widget. The saved position is restored on subsequent launches.

Automatic refresh runs hourly at 08:00, 09:00, …, 18:00 in the Windows local time zone. The widget can refresh once on startup or resume during this period if the current hour has not yet been synchronized. Manual refresh and authorization are available outside the scheduled hours. When offline, the most recent successful API cache is used.

## Troubleshooting

| Problem                                             | Suggested action                                                                                                  |
| --------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------- |
| Widget is not visible                               | Open Settings and disable **Embed behind desktop icons**; use **Show / hide widget** to restore it if necessary.  |
| Cannot move the embedded widget                     | Use **Move widget (drag header)** from the tray, drag the header, then select **Finish moving widget**.           |
| Google returns `403: access_denied`                 | Check the OAuth project, selected Google account and, for Testing apps, the test-user list.                       |
| Browser reports a refused connection to `127.0.0.1` | Close old authorization tabs, restart the widget and begin a fresh sign-in while keeping the application running. |
| Events are missing or unexpected                    | Check the selected calendar ID and compare against Google Calendar, then refresh.                                 |
| Authorization expires                               | Sign in again with your OAuth client JSON.                                                                        |
| Installation fails                                  | Review the installer output and `selftest.txt` in the installation directory, if generated.                       |

Desktop embedding relies on Windows Explorer's WorkerW implementation, which can vary across Windows releases. The non-topmost compatibility mode may be hidden by Win+D. Actual resource use and visual behavior depend on the Windows environment.

## Privacy and data access

- Calendar access is read-only. The widget does not create, edit or cancel online events or send invitations.
- Events are fetched directly from Google Calendar, without an application-operated server or ICS subscription parsing.
- Event titles, locations and times come from the API. Missing locations are omitted, and missing color metadata uses a default accent color.
- Credentials and cached events are protected locally with Windows DPAPI for the current user.
- The widget reads one selected Google calendar. Notion databases and Outlook calendars are not synchronized directly.
- Never commit OAuth JSON, tokens, local settings, calendar caches or private calendar exports to GitHub.

## Development and testing

The project includes `BuildTest.cmd` for compilation and offline self-tests, and a GitHub Actions workflow for Windows builds on pushes and pull requests.

```text
src/
  Program.cs            Widget UI, desktop integration and scheduling
  Calendar.cs           Google Calendar API, OAuth and local storage
  CalendarEvent.cs      Calendar event model
  EventPresentation.cs  Event display mapping and color resolution
  Settings.cs           Settings dialog
Install.cmd             Build and install
Uninstall.cmd           Remove local installation
BuildTest.cmd           Compile and run offline self-tests
```

Offline tests cover API query construction, event parsing, filtering, display mapping and the refresh schedule. Live OAuth, desktop embedding and visual behavior should be verified on the target Windows system.

To uninstall, exit the application from the tray and run `Uninstall.cmd`. This removes the installed application, local configuration/cache and startup entry, without changing online calendar events.

## Contributing

Issues and pull requests are welcome. When reporting bugs, include the Windows version, reproduction steps and relevant error messages. Use synthetic calendar data and remove personal information and credentials from logs or screenshots.

## References

- [Google OAuth for desktop applications](https://developers.google.com/identity/protocols/oauth2/native-app)
- [Google Calendar API: Events.list](https://developers.google.com/workspace/calendar/api/v3/reference/events/list)
- [Create Google OAuth credentials](https://developers.google.com/workspace/guides/create-credentials)

Notion Desk Calendar is an independent project and is not affiliated with or endorsed by Notion or Google.
