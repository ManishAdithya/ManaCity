# Installing and playing
New to this? [chowrastha.vercel.app](https://chowrastha.vercel.app/#install) shows the same steps with pictures.

## What you need
- Windows 10 or 11, 64-bit, with a graphics card that supports DirectX 11.
- About 1.5 GB of free disk space: the ZIP and the unpacked game.
- A keyboard, and a mouse for the map. There is no controller support. From version 2 the keys can be changed.

The only computer the game has been tested on is an Intel Core i5-12500H laptop with an NVIDIA RTX 3050 Laptop GPU and 16 GB of memory, on Windows 11. That is the recommended level, for 60 fps on high quality. On the built-in Intel Iris Xe graphics of the same laptop it ran at 38 fps on low quality and 24 fps on high, at 1920x1080. If your first ride is not smooth, the game lowers the picture quality by itself; you can change it in **Settings > Picture quality**.

## Install
1. Download the ZIP of the version you want from the [Releases page](https://github.com/ManishAdithya/ManaCity/releases). `Chowrastha-v3.0.1-win-x64.zip` is version 3.0.1, the newest. `Chowrastha-v2.0.0-win-x64.zip` is version 2, `ManaCity6PM-v1.2.0-win-x64.zip` is version 1.2, `ManaCity6PM-v1.1.0-win-x64.zip` is version 1.1, `HyderabadRush-v1-win-x64.zip` is version 1.
2. Right-click the ZIP, choose **Extract All**, and pick a folder. Do not start the game from inside the ZIP.
3. Open the new folder and run `Chowrastha.exe` (versions 1.1 and 1.2: `ManaCity6PM.exe`, version 1: `HyderabadRush.exe`). Keep the `.exe` together with the folders next to it.

There is no installer, and the game needs no other downloads and no internet connection.

**"Windows protected your PC".** The game is not signed with a paid certificate, so Windows may show this the first time. If the ZIP came from the Releases page above, choose **More info**, then **Run anyway**. To check the download first, compare its checksum with the one in the release notes:

    Get-FileHash .\Chowrastha-v3.0.1-win-x64.zip

## Play
Choose one of eight starting places with Q and E, the time of day and whether it rains, then ride. There is no clock, no points and no task. (Versions 1 and 2 also have **Rush hour**, a race against the clock.) The menus work with the arrow keys and Enter, or with the mouse.

| Key | Action | Key | Action |
|---|---|---|---|
| W / Up | Throttle | M | Map (from 1.1) |
| S / Down | Front brake | V | Switch motorcycle / auto-rickshaw |
| Space | Rear brake | C | Look back |
| B | Roll back / reverse gear | F9 | Replay the last 60 s |
| A D / Left Right | Steer | F10 | Cinematic camera |
| H | Horn | F8 | Show less, or hide the display |
| R | Reset to lane | F1 | All keys, also the **Controls** button at the top |
| P | Photo mode (from 3) | Esc | Pause |

These are the keys of version 3. Change them in **Settings > Controls**: choose a key, press Enter, then press the new key.

**Finding a place.** Press M, then Tab, and type a name, or click anywhere on the map. Enter starts the route. The next turn is shown at the top left, and a new route is found when you leave the old one.

**Photo mode.** Press P. The ride stands still while you fly the camera: mouse to look, W A S D to move, E and Q up and down, Shift faster, wheel for the field of view, Z and X to tilt, H to hide the hints, Enter or click to take the picture. Pictures go to `Pictures\Chowrastha`.

**Time of day and rain.** Morning, evening, sunset, night and monsoon are in the start menu and in Settings.

Traffic drives on the left. Quit is in the start and pause menus (from 1.2); Alt+F4 also closes the game.

## If something goes wrong
- **Low frame rate.** Press Esc and lower **Settings > Picture quality**. Plug a laptop in, and close other heavy programs.
- **It runs on the wrong graphics card.** In Windows, open Settings > System > Display > Graphics, add the game's `.exe` and choose *High performance*.
- **It does not start.** Extract the ZIP again to a short path such as `C:\Games`, and check that `UnityPlayer.dll` is next to the `.exe`.
- **You are stuck against something.** Hold B to back out (from 1.1), or press R to return to the lane.
- **Reporting a problem.** Attach the log: `%USERPROFILE%\AppData\LocalLow\ManaCity\Chowrastha\Player.log` (versions 1.1 and 1.2: `...\ManaCity\Mana City, 6 PM\Player.log`, version 1: `...\ManaCity\Hyderabad Rush - North Edition\Player.log`).

## Remove
Delete the folder. Unity also keeps a small log folder in `%USERPROFILE%\AppData\LocalLow\ManaCity`, which can be deleted too. Settings and keys are kept in the registry under `HKEY_CURRENT_USER\Software\ManaCity\Chowrastha`.
