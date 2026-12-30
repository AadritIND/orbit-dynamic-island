# Orbit 2 for Windows and macOS

Hover at the top of your screen to open a desktop dashboard with cursor-tracking eyes, media controls, a focus timer and a calendar linked to your tasks.

**[Download the latest release for Windows x64 or macOS](https://github.com/AadritIND/orbit-dynamic-island/releases/latest)** or use the [Orbit website](https://orbit-dynamic-island.vercel.app/), which downloads the ZIP directly.

![Orbit opening from the top edge, following the pointer and switching between tools](Orbit-2.gif)

Orbit is a top-centre desktop island for x64 Windows 10 and 11 with .NET Framework 4.8, and for macOS 12 or newer on Intel and Apple Silicon. Quit any older copy from Settings or the tray first. Start **Orbit.exe** in the extracted package, or **bin\Orbit.exe** in the development folder. It runs without installation, administrator privileges or a sign-in. The local build is unsigned.

## Getting started

- Hover over the pill or the top centre of the display for about a tenth of a second. Move away to close it. Pin it to keep it open.
- **Ctrl + Alt + Space** opens and pins Orbit or closes it if the shortcut is available. The tray icon provides another way to open it or quit.
- With Orbit focused, **Ctrl + 1 through 9** switches views and **Esc** collapses it. Click the up arrow to collapse without using the keyboard.
- Click the gear or right-click the island to choose an accent, monitor, clock format, drop-down delay, reduced motion, full-width edge trigger or hidden idle pill. The drop-down delay sets how long you hover at the top edge before Orbit opens: 0.1, 0.3, 0.6 or 1.0 seconds. In fullscreen, the hidden island requires a longer hover. The tray menu and Settings both have **Quit Orbit**.

## Dashboard

The eyes follow the pointer across your desktop. Click the eyes to wink. The clock ring responds to motion and its marker follows the seconds. Reduce motion disables blinks, winks, easing and the moving halo while retaining direct gaze tracking.

Click the clock to jump to today. Scroll on the pill or the top status row to adjust volume. Click the speaker to mute, drag the volume bar to adjust, or click the network and power icons for Windows settings. The moving bars are decorative. Orbit does not capture microphone or system audio.

The media card uses the current Windows system media session. Cover art, title, progress, seeking and transport controls depend on the player and Windows permissions. If details are unavailable the controls send standard media keys. Orbit only sends playback commands when you click a media control.

## Tools

- **Calendar** shows a local month view with dots for open tasks. Pick a day, type a task and press Enter. Use Today to return to the current month. There is no external calendar sync.
- **Tasks** shows today's and overdue items under Due. All includes future and finished tasks. Click the circle to complete or reopen a task, click its date to view that day, or use the cross to remove it. Tasks are stored locally in %LOCALAPPDATA%\OrbitIsland\tasks.xml.
- **Clipboard** starts with automatic history off. Use Save current to keep a text clip or click History off to turn on capture until you turn it off or quit. The 20 most recent distinct text items are held in memory only. Each can contain up to 16,000 characters. Pause capture before copying passwords or other private information. Clear forgets Orbit's clips and leaves the Windows clipboard unchanged.
- **Calculator** supports typed expressions, the keypad, parentheses, decimal points and percentages. The percent sign divides the preceding value by 100. For example, 850 * 18% gives 153. Press Enter or the equals key to reuse the answer, or click Copy result.

- **Focus** has focus and break countdowns, a stopwatch and a session count. Set a duration from 1 to 120 minutes. Reset the current timer before changing its duration or mode. A running timer takes priority on the pill. Timer state and completed session count last until you quit.
- **File shelf** keeps temporary references. Drop files or folders onto the island or use Add files. Drag a row to another app to copy, use its path or Explorer buttons, or remove the shortcut. Clearing the shelf leaves the originals untouched. References expire on exit.
- **Quick note** saves as plain text at %LOCALAPPDATA%\OrbitIsland\note.txt. Preferences live alongside it in settings.xml. Avoid storing sensitive information in the note. While typing, the panel stays open until focus changes or you close it.
- **System** shows CPU and memory usage, system drive usage and uptime. Shortcuts open Task Manager, Calculator, sound settings and Bluetooth.

## Updates

Both apps check GitHub for a newer release 8 seconds after they start. Orbit then shows a short note if a newer version exists. Open Settings and click **Check for updates** to download the new version. Orbit installs it and restarts by itself. The tray menu on Windows and the menu bar icon on macOS have a **Check for updates** item too.

On Windows the updater downloads `Orbit-v<version>-windows-x64.zip` from the latest GitHub release and copies the new `Orbit.exe` over the old one. On macOS it downloads `Orbit-<version>-macos.zip` and replaces the Orbit app in its current folder.

## macOS build

The Mac app lives in `macos` and is written in Swift with AppKit. It needs Xcode Command Line Tools, not a full Xcode project. From the project folder run:

~~~bash
bash macos/build.sh
~~~

The script compiles arm64 and x86_64, joins them into one universal binary, signs the app ad hoc, adds an icon and writes `Orbit-2.2.0-macos.zip` in the project folder. The same script runs in the `macOS build` GitHub Actions workflow on a macOS runner.

The Mac version has the clock, the pointer-tracking eyes, the focus timer, tasks with a local store, a calculator, a now-playing card with a play/pause media key and the drop-down delay setting in its Settings page. Clipboard history, the file shelf and the system page are Windows only. Settings and tasks stay in `~/Library/Application Support/Orbit`. The app is unsigned, so right-click it and choose Open the first time.

## Build and checks

Use Visual Studio Build Tools with the .NET desktop workload, Roslyn, .NET Framework 4.8 and a Windows 10 SDK version 19041 or newer. No third-party packages are required. Quit any running copy from the project before rebuilding.

Run these commands in PowerShell from the project folder.

~~~powershell
.\build.ps1
.\tests\verify.ps1
~~~

The verification script rebuilds Orbit and renders its WPF views under checks. It uses simulated pointer coordinates and temporary in-memory notes and file entries. It checks gaze tracking, winks, leap-day tasks, sample clips, calculator arithmetic, the timer, transitions, compact HUD, wide hover zone, reduced motion and pinning. The optional media test uses an in-memory silence stream and skips if a player is already active or the OS denies access. The UI checks do not change system volume.

## Design references

[Apple Live Activities](https://developer.apple.com/design/human-interface-guidelines/live-activities) informed the compact and expanded states. [WinNotch](https://github.com/N3uralCreativity/WinNotch) and [Ada](https://github.com/Yemresalcan/ada-notch) informed the desktop interaction research. See [Windows media sessions](https://learn.microsoft.com/en-us/uwp/api/windows.media.control.globalsystemmediatransportcontrolssessionmanager) for the OS integration.
