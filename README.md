# <img src="https://raw.githubusercontent.com/Der-Floh/Cursor-Installer-Creator/main/Cursor_Installer_Creator/Assets/icon.svg" alt="" height="48"/> Cursor Installer Creator

[![Release](https://img.shields.io/github/v/release/Der-Floh/Cursor-Installer-Creator)](https://github.com/Der-Floh/Cursor-Installer-Creator/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/Der-Floh/Cursor-Installer-Creator/total)](https://github.com/Der-Floh/Cursor-Installer-Creator/releases)
[![WinGet](https://img.shields.io/badge/WinGet-Available-0078D4?logo=windows)](https://winget.run/search?query=Cursor%20Installer%20Creator)
[![CI](https://github.com/Der-Floh/Cursor-Installer-Creator/actions/workflows/ci.yml/badge.svg)](https://github.com/Der-Floh/Cursor-Installer-Creator/actions/workflows/ci.yml)

Cursor Installer Creator builds distributable Windows cursor schemes from individual cursor files. Packaging one by hand means collecting the .cur and .ani files, mapping each one to the system role it should replace, and writing the .inf file that Windows uses to register the scheme. This is tedious work that is easy to get wrong. This application handles that assembly and produces a self-contained package that anyone can install with a right-click, or apply directly to the machine it is running on. It is intended for people who create or redistribute custom cursor sets.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/Der-Floh/Cursor-Installer-Creator/main/Cursor_Installer_Creator/Resources/preview-dark.png">
  <img alt="Shows a preview of the Cursor-Installer-Creator" src="https://raw.githubusercontent.com/Der-Floh/Cursor-Installer-Creator/main/Cursor_Installer_Creator/Resources/preview-light.png">
</picture>

### [Download Latest Release](https://github.com/Der-Floh/Cursor-Installer-Creator/releases/latest)

### [Use Web Version](https://der-floh.github.io/Cursor-Installer-Creator)

## Usage

Pick or drag and drop .cur and .ani files onto the pointers they should replace, give the scheme a name, and choose **Export package**. To edit an existing scheme, drop its .inf file on the import tile or pick it there.

The **Metadata** page sets who the scheme is installed for, whether Windows switches to it right away, a description, and credits for the artist and license. The **App entry** page can list the installed scheme under Settings › Apps, so it can be uninstalled like any other app.

## Features

- Pick .cur and .ani cursor files
- Drag and Drop .cur and .ani files
- Export as a folder, a .zip archive, an installer (.bat) or a setup program (.exe)
- Install for the current user or for all users, or let the person installing choose in the setup program
- List the installed scheme under Settings › Apps with its own uninstaller
- Add a description and credit the artist and license
- Include a preview image of all pointers in folder and .zip exports, in a light or dark design or both
- Directly install a scheme from the program (Windows desktop app)
- Reset individual cursors to default
- Import Cursor-Installer (.inf) File, including the settings this app stores in it
- Preview Cursors
- Light and Dark Mode

#### Package types

| Package | How it installs |
| ------- | --------------- |
| Folder or .zip archive | Both are named after the scheme: the folder export creates a new folder in the place you pick. Right-click `install.inf` and choose **Install** (on Windows 11 under **Show more options**). Windows asks for administrator approval for this, even for current-user schemes. Also contains a preview image of all pointers (`preview.png`, or `preview-light.png` and `preview-dark.png`; set up or turned off in Settings), and `credits.txt` when an artist or license is set. |
| Installer (.bat) | Run `<Scheme>-Setup.bat`. It unpacks the files and installs `install.inf`, asking for administrator approval only for all-users schemes. |
| Setup program (.exe) | Run `<Scheme>-Setup.exe`. It shows the description and credits, asks who to install for when the scheme uses **Ask during setup**, and asks for administrator approval only for all users. |

#### Setup program options

The setup program and the `uninstall.exe` it installs accept these options:

| Option | Effect |
| ------ | ------ |
| `/quiet` (or `/q`, `/silent`, `/s`) | Installs or uninstalls without showing any windows |
| `/allusers` or `/currentuser` | Chooses who the scheme is installed for, when it uses **Ask during setup** |
| `/?` | Lists the options |

The exit code is `0` when it worked, `1` when it failed, `87` for an unknown option or a scope the scheme doesn't allow, and `1223` when administrator approval was declined. Schemes with an app entry also register a `QuietUninstallString`, so deployment tools can remove them silently.

#### System changes made by the app

- Choosing **Install on this PC** (Windows desktop app only) installs the scheme the same way its packages do, and only when you explicitly start it:
  - For the current user, it copies the pointer files to `%LOCALAPPDATA%\Programs\Cursor Schemes\<scheme>` and registers the scheme under `HKEY_CURRENT_USER\Control Panel\Cursors\Schemes`. No administrator approval is needed. **Ask during setup** also installs this way.
  - For all users, it copies the files to `%ProgramFiles%\Cursor Schemes\<scheme>` and registers the scheme under `HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Control Panel\Cursors\Schemes`. This requires administrator approval (UAC).
  - With **Switch to the scheme after installing** on (the default), it also sets the current user's pointers under `HKEY_CURRENT_USER\Control Panel\Cursors` and reloads them.
  - With an app entry, it adds the scheme to Settings › Apps under `Software\Microsoft\Windows\CurrentVersion\Uninstall` in the same hive and installs `uninstall.exe`, which removes the scheme again and switches back to the Windows pointers if the scheme is in use.
- Creating a package (folder, ZIP, installer or setup program) only writes to the location you choose and makes **no** system changes.
- The desktop app keeps its settings in `%APPDATA%\Cursor Installer Creator\settings.json`; the web version keeps them in the browser's local storage.

<!--
#### Project team & roles

| Member   | GitHub                                   | Roles                      |
| -------- | ---------------------------------------- | -------------------------- |
| Der_Floh | [@Der-Floh](https://github.com/Der-Floh) | Author, Reviewer, Approver |
-->

## Privacy Policy

Cursor Installer Creator does not collect, store, or transmit any personal data.

- **Update check:** On Windows, the desktop app contacts the public GitHub Releases API (`https://api.github.com/repos/Der-Floh/Cursor-Installer-Creator/releases/latest`) once at startup to compare your installed version against the latest release. The request sends only a generic `User-Agent` header - no personal data, telemetry, or analytics.
- **No accounts or tracking:** The app has no user accounts, ads, or third-party analytics.
- **Opt out / offline use:** The app is fully functional offline. The update check is the only outbound request the app makes; you can prevent it by blocking network access to `api.github.com`. The [web version](https://der-floh.github.io/Cursor-Installer-Creator) performs no update check.

### If you found an error or want to submit an idea feel free to create an [Issue](https://github.com/Der-Floh/Cursor-Installer-Creator/issues/new) or view all [Issues](https://github.com/Der-Floh/Cursor-Installer-Creator/issues)

## 📜 License

Licensed under the [MIT License](https://raw.githubusercontent.com/Cursor-Installer-Creator/main/Der-Floh/LICENSE.txt).

<br>
<br>

[!["Buy me a coffee"](https://raw.githubusercontent.com/Der-Floh/Der-Floh/main/_meta/BuyMeACoffee/Buttons%20%26%20Icons/orange-button-x180.png)](https://www.buymeacoffee.com/der_floh)
