<p align="center">
  <img src="./src/Flow.Launcher.Plugin.WindowManager/Images/icon.png" width="90">
</p>

# Flow Launcher Window Manager Plugin

<p>
  <img src="https://img.shields.io/maintenance/yes/3000">
  <a href="https://github.com/Flow-Launcher/Flow.Launcher"><img src="https://img.shields.io/badge/Flow%20Launcher-2.0.0+-blue"></a>
  <img src="https://img.shields.io/github/release-date/lgg/Flow.Launcher.Plugin.WindowManager">
  <a href="https://github.com/lgg/Flow.Launcher.Plugin.WindowManager/releases/latest"><img src="https://img.shields.io/github/v/release/lgg/Flow.Launcher.Plugin.WindowManager"></a>
  <img src="https://img.shields.io/github/license/Jack251970/Flow.Launcher.Plugin.WindowManager">
</p>

**This plugin is a window manager for [Flow Launcher](https://github.com/Flow-Launcher/Flow.Launcher). It can help you move and resize application windows.**

## ⭐ Features

- Move window to the top left of the screen
- Center window on the screen
- Minimize / Maximize / Restore windows
- Move windows to the left / right / top / bottom of the screen
- Maximize height / width of the windows
- Make windows smaller / larger
- Resize windows to half / quarter of the screen
- Move windows to the next / previous screen

## 🖼️ Screenshots

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./images/screenshot1_dark.png">
  <source media="(prefers-color-scheme: light)" srcset="./images/screenshot1_light.png">
  <img alt="Screenshot 1" src="./images/screenshot1_light.png">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./images/screenshot2_dark.png">
  <source media="(prefers-color-scheme: light)" srcset="./images/screenshot2_light.png">
  <img alt="Screenshot 2" src="./images/screenshot2_light.png">
</picture>

## 🚀 Installation

* Plugin Store (Recommended)

  1. The store installs the upstream version. To use group layouts, install the fork ZIP manually below.

* Manually Release

  1. Download zip file from [Release](https://github.com/lgg/Flow.Launcher.Plugin.WindowManager/releases)
  2. Unzip the release zip file
  3. Place the released contents in your `%appdata%/FlowLauncher/Plugins` folder and **restart** Flow Launcher

* Manually Build

  1. Clone the repository
  2. Run `build.ps1` to publish the plugin in `output` folder
  3. Unzip the release zip file
  4. Place the released contents in your `%appdata%/FlowLauncher/Plugins` folder and **restart** Flow Launcher

## 📝 Usage

### 0. Set Action Keyword

The default action keyword is `wm`, you can change it in the Flow Launcher.

### 1. Config Administrator Mode (Optional)

This plugin requires administrator privileges to:

* Move and resize elevated windows

For full functionality, we recommend running Flow Launcher as administrator during automatic launches:

* Exit Flow Launcher
* Run Flow Launcher as administrator
* Open setting window and navigate to `General` page
* Enable `Use logon task instead of task entry for faster startup experience`
* Disable `Start Flow Launcher on system startup`
* Enable `Start Flow Launcher on system startup`

Then we can verify if it succeeded:

* Open `Task Scheduler`
* Find the logon task with name `Flow.Launcher Startup`
* Check if `Security options` -> `Run with highest privileges` is on

> [!WARNING]
> Running as administrator may launch other applications with elevated privileges without UAC prompts.
> So please use this with caution.

### 2. Window commands

Use the action keyword to search for commands in Flow Launcher and click any result to execute it.

### 3. Group layouts (fork)

Open Flow Launcher while the target application is active. Use:

| Command | Layout |
| --- | --- |
| `wm columns 3` / `wm columns 4` | Equal full-height columns |
| `wm columns 2` / `wm columns 5` | Two or five columns |
| `wm columns auto` | One column per eligible window |
| `wm rows 3` / `wm rows auto` | Full-width rows |
| `wm grid 2x3` | Two columns, three rows |
| `wm layout restore` | Undo the most recent group layout on this monitor and desktop |
| `wm here columns 4` | Use the monitor displaying Flow Launcher rather than the restored foreground application |
| `wm here layout restore` | Undo on the Flow Launcher monitor |

Fixed layouts leave unused cells empty and extra windows unchanged. If a column or row is too small for an application and there are unused cells, the plugin retries with one cell per selected window and reports the adjustment. If there are more windows than cells, the foreground application and topmost windows are selected. Columns are ordered left to right; rows and grids top to bottom, then left to right; minimized, hidden, shell and tool windows are excluded; titled custom-frame apps are attempted even without the standard resize style. The taskbar work area is divided in physical pixels under a per-monitor V2 DPI context. Invisible resize borders are measured from DWM when available, with outer-rectangle positioning when DWM is unavailable. Desktop membership is verified through the virtual desktop service or known uncloaked state when the service fails. Windows that cannot fit are restored when possible; partial or failed layouts are reported in Flow Launcher, with diagnostic details in its log. Undo is in memory, per monitor and virtual desktop, and does not move windows back from another monitor or desktop. The existing `wm restore` command still restores only the active window. Layouts are applied on demand, not continuously. For a release, the master push build publishes an unreleased manifest version only after compilation, tests and packaging succeed. If Actions were disabled on the fork, enable them and run the build workflow on master with `publish_release` enabled.

Install the fork ZIP from [fork releases](https://github.com/lgg/Flow.Launcher.Plugin.WindowManager/releases). The upstream store listing does not distribute these changes; replace the original plugin rather than installing two copies with the same ID.

### Manual Windows acceptance

On Windows 10/11 with displays at different scaling settings (100%, 125%, 150%, 175%, 200%), open three or four resizable windows on one display. Run columns, rows, grid, auto and layout restore. Verify the visible edges meet without overlaps, the taskbar stays uncovered, and windows on other monitors/desktops are untouched. Repeat with a maximized window, a window that has a restrictive minimum size, custom-frame apps, windows that have never been focused, and 3 open windows with 4 or 5 requested columns. Check the user notification if a layout cannot be completed. The automated geometry tests use simulated physical coordinates and borders; they do not substitute for this desktop test.

## 📚 Reference

- [ICONS](https://icons8.com/icons)
- [ClipboardPlus](https://github.com/Jack251970/Flow.Launcher.Plugin.ClipboardPlus)
- [Raycast](https://www.raycast.com/core-features/window-management)
- [fluentui-system-icons](https://github.com/microsoft/fluentui-system-icons)

## 📄 License

[Apache License V2.0](LICENSE)

## ❤️ Thank You

If you are enjoying this plugin, then please support my work and enthusiasm by buying me a coffee on
[https://ko-fi/jackye](https://ko-fi.com/jackye).

[<img style="float:left" src="https://user-images.githubusercontent.com/14358394/115450238-f39e8100-a21b-11eb-89d0-fa4b82cdbce8.png" width="200">](https://ko-fi.com/jackye)
