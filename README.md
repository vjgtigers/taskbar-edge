# Taskbar Edge

A Windows tray utility for bottom-aligned, auto-hidden Explorer taskbars. Run **dist\TaskbarEdge.exe** and look for the white chevron over a mint line in the notification area. Keep the other files in the same folder. Launching again leaves the first instance running. No administrator access or sign-in registration is needed.

Right-click the icon for controls.

- **Repair now** makes one attempt on covered taskbars, including full-screen apps. Double-clicking does the same.
- **Pause protection** stops automatic repairs until you resume.
- **Include full-screen apps** opts into automatic repairs when the active window's client area covers the entire monitor. This can affect games and video players.
- **Exit Taskbar Edge** quits the utility. Explorer continues to handle auto-hide.

The utility checks every 300 ms and refreshes its list of monitors and Explorer taskbars every three seconds. When a maximized or screen-sized window covers the bottom center of a lowered taskbar, it raises that taskbar without moving it or requesting focus. It checks that Explorer regained the edge and backs off between attempts. It does not read window titles, capture input, or simulate the Windows key. It cannot fix an unresponsive Explorer or Start process.

## Build and check

Use Windows with the .NET 8 SDK. Running the published build requires the .NET 8 Desktop Runtime. Exit the running utility before republishing.

```powershell
dotnet publish .\TaskbarEdge.csproj -c Release -o .\dist
dotnet run --project .\checks\TaskbarEdge.Checks.csproj -c Release
```

The default checks use synthetic screen rectangles. Append `-- --status` to report the current taskbar state or `-- --live` to run the repair once and check that the next scan leaves the edge alone.

To test by hand, maximize a window that previously blocked an edge, move the pointer to the very bottom and wait for the taskbar to slide up. Confirm the app still has focus, then move away and check that the taskbar retracts. Repeat on each display.
