# Taskbar Edge

Move your mouse to the bottom of a maximized window and get a **vertical resize cursor** instead of your taskbar? Taskbar Edge is a small Windows tray utility that brings the hidden taskbar back in front of the window. Hover at the edge to reveal it as usual. There's no need to drag.

![Illustration of the same maximized window on two screens. On the left the cursor turns into a resize arrow. On the right the taskbar slides up.](docs/taskbar-edge.gif)

## Will it work on my setup?

- Use the standard **Windows Explorer taskbar** with **auto-hide enabled** and the taskbar at the **bottom** of the screen. Taskbar Edge checks each display independently.
- Tested on Windows 10 22H2 (build 19045) with three monitors. Windows 11 is untested.
- If the taskbar appears normally but the Windows key won't open Start, this utility won't fix that. It can't recover a frozen Explorer or Start menu.

## Build and run

The repository contains source code. To create `TaskbarEdge.exe` on Windows, install the [**.NET 8 SDK**](https://dotnet.microsoft.com/en-us/download/dotnet/8.0), which includes the desktop runtime.

1. Clone the repository or select **Code → Download ZIP** on GitHub and extract it.
2. Open PowerShell in the folder containing `TaskbarEdge.csproj`. If you're updating an existing build, exit Taskbar Edge from the tray first.
3. Run these commands.

```powershell
dotnet publish .\TaskbarEdge.csproj -c Release -o .\dist
.\dist\TaskbarEdge.exe
```

Look for a **white chevron over a mint line** near the clock. Check the hidden icons menu if you don't see it. There's no main window or administrator prompt. Launching the app again leaves the first instance running.

To run the build on another PC, copy the **entire `dist` folder** and install the [.NET 8 Desktop Runtime for Windows](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) there.

## Tray controls

Right-click the icon to open the menu. The first line shows how many taskbars are being monitored and how many repairs succeeded since launch.

![Example tray menu showing three monitored taskbars and one successful repair](docs/tray-menu.png)

| Control | What it does |
| --- | --- |
| **Repair now** or double-click the icon | Tries once on all covered taskbars, even while paused or in full-screen apps. |
| **Pause protection** / **Resume protection** | Stops or restarts automatic checks. |
| **Include full-screen apps** | Allows automatic repairs over full-screen games and video. Off by default. |
| **Exit Taskbar Edge** | Stops the utility. Windows keeps your auto-hide setting. |

### Start at sign-in (optional)

Keep the published folder in a permanent location. Press **Win + R**, enter `shell:startup`, and press **Enter**. In the [Startup folder](https://support.microsoft.com/en-us/windows/experience/startup-boot/configure-startup-applications-in-windows), right-click an empty area, choose **New → Shortcut**, and browse to `TaskbarEdge.exe`. Remove that shortcut to stop launching at sign-in.

## Troubleshooting

| Symptom | What to try |
| --- | --- |
| **Waiting for an auto-hide taskbar** | Check the taskbar position and auto-hide setting in Windows. Allow three seconds for the display list to refresh. |
| **Edge still covered. Retrying…** | Try **Repair now**, then hover at the bottom center of the affected display. If that fails, restore the covering window to a smaller size and try again. |
| The taskbar appears over a game or video | Turn off **Include full-screen apps** or pause protection. Manual repairs always include full-screen apps. |

## How it works

A maximized window's resize border can cover the last two pixels of a display. When that happens, the window gets the mouse movement that would normally reveal the taskbar.

Every 300 ms, Taskbar Edge checks which window receives mouse input at the bottom center of each display. Explorer can still report a taskbar as topmost when another window receives that input. The utility raises covered taskbars without moving them or requesting focus, then verifies ownership and waits before retrying. Ordinary resizable windows can extend beyond the display. Exact-screen video and borderless games are excluded by default.

Taskbar Edge doesn't read window titles, capture keystrokes, or simulate Windows-key presses.

## Verification

Run the 64 checks against simulated screen layouts without touching the desktop.

```powershell
dotnet run --project .\checks\TaskbarEdge.Checks.csproj -c Release
```

For diagnostics on a desktop with at least one auto-hidden Explorer taskbar, append `-- --status` to report each display's state. `edge=True` means Explorer owns the bottom-center pixel. Use `-- --live` instead only if you want to allow a real repair and a follow-up scan.

To check manually, maximize the window that previously blocked the taskbar. Hover at the bottom of each display, then move away. The taskbar should appear and retract while the app keeps focus.

## License

Taskbar Edge is licensed under the [GNU General Public License, version 3 only](LICENSE) (`GPL-3.0-only`).
