# Installing and playing

## What you need
- Windows 10 or 11, 64-bit, with a graphics card that supports DirectX 11.
- About 1 GB of free disk space: the ZIP and the unpacked game.
- A keyboard. There is no controller support, and the keys cannot be changed.

The only computer the game has been tested on is an Intel Core i5-12500H laptop with an NVIDIA RTX 3050 Laptop GPU and 16 GB of memory, on Windows 11. That is the recommended level. Slower computers have not been tested, so there is no measured minimum; try **Quality: Low** from the pause menu first.

## Install
1. Download the ZIP of the version you want from the [Releases page](https://github.com/ManishAdithya/ManaCity/releases). `ManaCity6PM-v2.0.0-win-x64.zip` is version 2, `ManaCity6PM-v1.2.0-win-x64.zip` is version 1.2, `ManaCity6PM-v1.1.0-win-x64.zip` is version 1.1, `HyderabadRush-v1-win-x64.zip` is version 1.
2. Right-click the ZIP, choose **Extract All**, and pick a folder. Do not start the game from inside the ZIP.
3. Open the new folder and run `ManaCity6PM.exe` (version 1: `HyderabadRush.exe`). Keep the `.exe` together with the folders next to it.

There is no installer, and the game needs no other downloads and no internet connection.

**"Windows protected your PC".** The game is not signed with a paid certificate, so Windows may show this the first time. If the ZIP came from the Releases page above, choose **More info**, then **Run anyway**. To check the download first, compare its checksum with the one in the release notes:

    Get-FileHash .\ManaCity6PM-v2.0.0-win-x64.zip

## Play
Choose one of eight starting places, then **Free Roam**, or **Rush Hour** to race the clock to a destination.

| Key | Action | Key | Action |
|---|---|---|---|
| W / Up | Throttle | M | Map (from 1.1) |
| S / Down | Front brake | V | Switch motorcycle / auto-rickshaw |
| Space | Rear brake | C | Look back |
| B | Roll back / reverse gear (from 1.1) | R | Reset to lane |
| A D / Left Right | Steer | F9 | Replay the last 60 s |
| H | Horn | F10 | Cinematic camera |
| Esc | Pause and graphics quality | | |

Traffic drives on the left. Quit is in the start and pause menus (from 1.2); Alt+F4 also closes the game.

## If something goes wrong
- **Low frame rate.** Press Esc and lower the quality. Plug a laptop in, and close other heavy programs.
- **It runs on the wrong graphics card.** In Windows, open Settings > System > Display > Graphics, add the game's `.exe` and choose *High performance*.
- **It does not start.** Extract the ZIP again to a short path such as `C:\Games`, and check that `UnityPlayer.dll` is next to the `.exe`.
- **You are stuck against something.** Hold B to back out (from 1.1), or press R to return to the lane.
- **Reporting a problem.** Attach the log: `%USERPROFILE%\AppData\LocalLow\ManaCity\Mana City, 6 PM\Player.log` (version 1: `...\ManaCity\Hyderabad Rush - North Edition\Player.log`).

## Remove
Delete the folder. Unity also keeps a small log folder in `%USERPROFILE%\AppData\LocalLow\ManaCity`, which can be deleted too.
