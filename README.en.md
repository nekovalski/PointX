<p align="center"><a href="./README.md">Русский</a> · <strong>English</strong></p>

<p align="center">
  <img src="PointX-logo.png" width="92" alt="PointX logo">
</p>
<h1 align="center">PointX</h1>
<p align="center">An auto clicker for Windows with mouse recording and scheduled starts</p>
<p align="center">
  <a href="https://github.com/nekovalski/PointX/releases/latest/download/PointX.exe"><img src="docs/download-en.svg" width="286" alt="Download PointX"></a>
  <br>
  <sub>Latest stable version for Windows · EXE · No installation required</sub>
</p>
<p align="center"><strong>0.8.9</strong> · C# · WPF · .NET Framework · <a href="LICENSE">GPL-3.0</a></p>
<p align="center">
  <a href="https://nekovalski.github.io/PointX/">Website</a> ·
  <a href="#start">Quick start</a> ·
  <a href="#route">Routes</a> ·
  <a href="#clock">Timer</a> ·
  <a href="#settings">Settings</a> ·
  <a href="#build">Build</a>
</p>

![PointX showing a three-point route and a random click interval](docs/screenshots/route.png)

PointX repeats clicks in the order you choose. A route can combine fixed screen coordinates with clicks that follow the cursor. Set the mouse button, click count, hold duration and interval separately for each point.

The 0.8.9 download uses Russian. In 0.8.10 builds, open **Настройки → Система / Language**, choose **English** and click **Apply**.

<details>
<summary><strong>What's new in 0.8.9</strong></summary>

- Adding points to long routes is faster. PointX prepares its stuck-button protection when you set a hold duration and saves statistics in the background.
- The window adapts to the available desktop space. Smaller screens get tighter spacing and a scrollable point editor.
- The timer remembers your cycle count when you switch back from single-click mode. Canceling a scheduled start immediately updates the tray tooltip.
- Fixes cover point selection and deletion, stopping recordings from the tray, the random interval switch and clicks over a hidden mini panel.
- If another app uses the recording shortcut, other commands still work. You need an available stop shortcut to start clicking.

![Compact layout in a 900 × 450 window](docs/screenshots/compact.png)

[Full 0.8.9 release notes](https://github.com/nekovalski/PointX/releases/tag/v0.8.9)

</details>

<a id="start"></a>
## Quick start

1. Run the downloaded `PointX.exe` or [build it from source](#build).
2. Open **Тест** (Test) and select **Проверить** (Run test). The cursor moves to a target. After five seconds, PointX shows how many clicks it sent, how many the target received and the average click rate.
3. Close the test window. Move the cursor to a spot outside PointX and press <kbd>F7</kbd>. Repeat for each point.
4. Keep **Циклов** (Cycles) at **1** for your first run. Press <kbd>F8</kbd> to start the route or <kbd>F9</kbd> to stop early.

> [!TIP]
> For continuous clicking wherever you move the cursor, keep one point, enable **Следовать за курсором** (Follow cursor) and set **Циклов** to **0**. Check that the stop shortcut is available before starting.

<details>
<summary>Test area</summary>

<p align="center"><img src="docs/screenshots/practice.png" width="570" alt="Target for testing the selected point"></p>

You can also click the target manually. The automatic test uses the selected point's settings and stops if the window loses focus or another window covers the target. Test clicks are excluded from your totals.

</details>

<a id="route"></a>
## Routes and recording

**One cycle** runs through every point in order. In the main screenshot, PointX left-clicks twice at the first point, holds the left button for 100 ms at the second and right-clicks at the cursor at the third. That's **4 clicks per cycle and 12 over three cycles**.

| Setting | How it works |
| --- | --- |
| Position | Pick a spot on screen, enter X and Y manually or follow the cursor. Press <kbd>Esc</kbd> to cancel screen selection. |
| Order | Use the arrows to move a point up or down. You can duplicate or delete points and display their numbers on screen. |
| Clicks | Choose the left, right or middle button and set 1 to 100,000 clicks per point per cycle. |
| Interval | Set a delay from 1 to 3,600,000 ms. In random mode, enter lower and upper bounds. PointX picks a new delay within that range after each click. |
| Hold | Set 0 ms to release immediately or hold for up to an hour. The interval starts after release. |
| Cycles | Run 1 to 1,000,000 cycles. Set 0 to remove the cycle limit. |

### Record mouse clicks

Press <kbd>F6</kbd>, click the points you want to record, then press <kbd>F6</kbd> again or <kbd>F9</kbd>. PointX **appends the recorded points to the route**, including coordinates, buttons and hold durations.

Under **Настройки → Запись мыши** (Settings → Mouse recording), you can exclude right and middle clicks. Left clicks are always recorded. When you preserve the original timing, the base interval applies only to the last point. Otherwise, all recorded points use the same interval.

<a id="clock"></a>
## Timer and scheduling

<p align="center"><img src="docs/screenshots/timer.png" width="485" alt="Scheduled start at 20:31 with three cycles and a 60-second auto-stop timer"></p>

For a normal run, set **Старт через, с** (Start delay in seconds) in the main window. The default is zero. To start at a specific time, open **Таймер** (Timer).

1. Enable **Запустить по местному времени** (Start at local time). Enter `HH:MM` or `HH:MM:SS` and check the date of the next run.
2. Enable **Только один клик в выбранной точке** for a single click at the selected point. To run the entire route, turn it off and set **Циклы по часам** (Scheduled cycles). One cycle performs all clicks at every point.
3. Select **Применить** (Apply), then press <kbd>F8</kbd> to start waiting. Keep PointX running. Press <kbd>F9</kbd> to cancel.

A schedule applies to one run and replaces the normal start delay. **Auto-stop** counts up to 86,400 seconds from the first click. The **per-run click limit** in Settings counts clicks across all points and cycles. Set either limit to zero to disable it. The first limit reached ends the run.

<a id="settings"></a>
## Controls and settings

| Default shortcut | Action |
| :---: | --- |
| <kbd>F6</kbd> | Start or finish recording |
| <kbd>F7</kbd> | Add a point at the cursor |
| <kbd>F8</kbd> | Run the route or wait for a scheduled start |
| <kbd>F9</kbd> | Stop clicking, finish recording or cancel a scheduled start |

Shortcuts work even when PointX is minimized. To change one, click the button next to the command and press a key, optionally with <kbd>Ctrl</kbd>, <kbd>Alt</kbd> or <kbd>Shift</kbd>. Press <kbd>Esc</kbd> to cancel. If Windows reports a conflict, choose an available combination and select **Применить** (Apply).

| Keyboard shortcuts | Appearance |
| :---: | :---: |
| [![Assign keyboard shortcuts](docs/screenshots/keys.png)](docs/screenshots/keys.png) | [![Choose a theme, accent color and transition speed](docs/screenshots/themes.png)](docs/screenshots/themes.png) |

- **Start and stop.** Set a total click limit or let the start key double as the stop key.
- **New routes.** Choose default intervals, start delay, cycle count, mouse button, click count and cursor tracking. These defaults leave the current route unchanged.
- **Appearance.** Preview 15 themes, choose an accent color and customize the gradient background, window animations and animated switches. Transition speed ranges from 50% to 200%. Double-click a slider to restore its default.
- **Mini panel and markers.** Select **Мини** to start, stop or record from a compact panel. Choose its corner, opacity and always-on-top behavior. Adjust marker size and opacity separately.
- **System.** Opening PointX at Windows sign-in is off by default. Enabling it opens the app without starting clicks. You can also minimize the window when starting a regular run.
- **Startup location.** If Windows opens another copy of PointX at sign-in, **Система** (System) shows its path. Disable startup or switch to the current copy. Running a newer version-numbered EXE in the same folder updates the startup path automatically.
- **System tray.** The **−** button minimizes to the taskbar. By default, **×** hides the window in the tray. Right-click the tray icon to reopen PointX, stop the current task or exit completely.
- **Statistics.** The main window shows total run time and clicks sent. The reset button next to the counter clears both totals after confirmation.

## Profiles and local data

**Сохранить** (Save) writes the points, cycle count, start delay and auto-stop settings to a JSON file. **Открыть** (Open) loads a profile and clears the schedule. If a monitor is disconnected, you can still open the profile and adjust the coordinates before running it.

PointX stores settings in `%LOCALAPPDATA%\PointX\settings.json` and statistics in `%LOCALAPPDATA%\PointX\statistics.txt`. You choose where to save each profile.

<a id="build"></a>
## Build from source

On Windows, you need the 64-bit .NET Framework 4.x with the C# compiler and WPF libraries. Open PowerShell in the repository root and run these commands in order.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
.\PointX-0.8.10.exe
```

The script creates the executable in the source directory. To launch PointX with an existing profile, pass the path to your JSON file.

```powershell
.\PointX-0.8.10.exe --profile ".\example.json"
```

If PointX is already running, it receives the profile path and asks for confirmation before replacing unsaved changes or an active schedule. Stop playback or recording and close any dialogs first. Loading a profile never starts clicks automatically.

> [!NOTE]
> Release files use the self-signed PointX Local Test certificate. Windows may display an unknown publisher warning. The [release page](https://github.com/nekovalski/PointX/releases/latest) includes the SHA-256 checksum.

## License

Copyright © 2026 nekovalski

PointX is licensed under the [GNU General Public License version 3](LICENSE) (`GPL-3.0-only`).

You may use, modify and distribute PointX, including for a fee. When distributing a modified version, preserve copyright notices, identify and date your changes, and distribute the program under GPLv3. If you distribute a binary, provide access to the corresponding source code as specified in section 6 of the license.

The program comes without warranty to the extent permitted by law.
