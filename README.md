# ReplayNotify

**A replay saved notification for OBS Studio.**

See a small popup and hear a sound when you save a replay, without leaving your game.

[![Download v2.2](https://img.shields.io/badge/Download-v2.2-67E6A8?style=for-the-badge&logo=github&logoColor=white)](https://github.com/zaltsi/ReplayNotify/releases/latest)
![Windows](https://img.shields.io/badge/Windows-10%20%2F%2011-2563EB?style=flat-square)
[![MIT](https://img.shields.io/badge/License-MIT-67E6A8?style=flat-square)](LICENSE)

![ReplayNotify save and warning popups](notifications.png)

- Customizable popup and notification sounds.
- Four sound effects, eight voice lines and custom WAV support.
- Use the popup and sound together, or sound only.
- No game injection, extra overlay software or administrator rights.

## How to install

1. Download [**ReplayNotify-v2.2.zip**](https://github.com/zaltsi/ReplayNotify/releases/latest) and extract it to a permanent folder, such as `Documents\ReplayNotify`.
2. In OBS, go to **Tools > Scripts**, click **+** and select `ReplayNotify.lua`.
3. In **General**, click **Test notification**.
4. Enable Replay Buffer in **Settings > Output > Replay Buffer**, set a **Save Replay** hotkey in **Settings > Hotkeys**, and click **Start Replay Buffer**.

> [!IMPORTANT]
> **Do not delete or move the extracted folder after setup.** OBS loads the script and its files from this folder every time ReplayNotify runs. You can safely delete the downloaded ZIP after extracting it.

![Installation guide](quick-start.png)

No separate installation is needed.

## Choose your notification mode

Both modes say **Replay saved** and play the same sound. Choose when you want the notification to appear:

| | Normal / Confirmed (default) | Immediate request |
|---|---|---|
| When | After OBS saves the replay | When you press the hotkey |
| Delay | Usually 1–2 seconds in testing | No waiting for the file to save |
| Hotkey | OBS **Save Replay** | **ReplayNotify: Save Replay** |

**Normal:** Use this if you want to be sure OBS has reported a successful save. No hotkey changes needed if you already have one.

**Immediate:** Use this if you want the notification as soon as possible. In the script's **General** section, set **Notification timing** to Immediate request. Then go to **OBS Settings > Hotkeys**, bind **ReplayNotify: Save Replay**, and remove the same key from the original Save Replay hotkey.

### Save warning (Immediate only)

Immediate mode says Replay saved before OBS finishes saving. If OBS hasn't confirmed the save after 5 seconds, you can get an orange **Replay unconfirmed** warning.

- Warning popup: **On by default**.
- Warning sound: **Off by default**. Recommended for exclusive fullscreen.

A warning may mean the save is just slow, not that it failed. Check your replay folder. This feature cannot detect an OBS crash.

## Customize your notification

Open **Tools > Scripts > ReplayNotify.lua** and choose a settings section:

| Section | Settings |
|---|---|
| General | Enable/disable, popup, timing, test |
| Appearance | Position, colors, duration, opacity, size, animation, monitor |
| Sound | Sound effects, voices, volume, custom WAV, preview |
| Save warning | Warning popup, sound and timeout (Immediate only) |

![Recommended settings for gaming](recommended.png)

[See all included voices and sound options](VOICE-PACK.md)

## Fullscreen games

| Game display mode | Popup | Sound |
|---|---|---|
| Windowed | Yes | Yes |
| Borderless / Fullscreen Windowed | Usually | Yes |
| True exclusive fullscreen | Not supported | Yes |

ReplayNotify uses a separate Windows popup. Exclusive fullscreen games can prevent that popup from appearing over the game. ReplayNotify avoids injecting code into games to display it.

For exclusive fullscreen, use **Immediate request + warning sound**, or switch to borderless fullscreen if you want the popup too. In CS2, the popup worked in Fullscreen Windowed but not Fullscreen.

[More about fullscreen limitations](REFERENCE.md#fullscreen-gaming)

## Open source

`ReplayNotify.lua` handles OBS events and sounds. `ReplayNotify.exe` draws the popup and only runs when needed. The unsigned EXE's [C# source](ReplayNotify.cs) and [build script](build.ps1) are included so you can review and [compile it yourself](REFERENCE.md#build-from-source).

To update, close OBS and replace the files in the same folder. To uninstall, remove the Lua script from **Tools > Scripts**.

[Full settings guide and troubleshooting](REFERENCE.md) · [Report an issue](https://github.com/zaltsi/ReplayNotify/issues)
