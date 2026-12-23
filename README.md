# ReplayNotify

**Instant replay feedback for OBS Studio.**  
Know when your replay was requested or saved — without leaving the game.

[![Download v2.1](https://img.shields.io/badge/Download-v2.1-67E6A8?style=for-the-badge&logo=github&logoColor=white)](https://github.com/zaltsi/ReplayNotify/releases/latest)
![Windows](https://img.shields.io/badge/Windows-10%20%2F%2011-2563EB?style=flat-square)
[![MIT](https://img.shields.io/badge/License-MIT-67E6A8?style=flat-square)](LICENSE)

![ReplayNotify notification styles](notifications.png)

- Customizable HUD with position, color, opacity, size and animation controls.
- Four sound effects, eight optional voice lines and support for your own WAV.
- Confirmed or fast feedback, with an optional unconfirmed-save warning.
- No game injection, admin rights, always-running helper or extra overlay software.

## Quick start

1. [Download **ReplayNotify-v2.1.zip**](https://github.com/zaltsi/ReplayNotify/releases/latest) and extract the entire ZIP.
2. In OBS, open **Tools → Scripts → +** and select `ReplayNotify.lua`.
3. In **General**, enable ReplayNotify and click **Test notification**.
4. Start OBS Replay Buffer. Save a replay with your chosen hotkey.

![Visual quick-start guide](quick-start.png)

Keep the Lua script, EXE, `sounds/` and `voices/` together. The EXE is unsigned; [build it yourself](REFERENCE.md#build-from-source) if you prefer.

## Choose your timing

| | Normal / Confirmed (default) | Immediate request |
|---|---|---|
| Feedback | OBS confirms the save | Feedback when you press the hotkey |
| Delay | Typically 1–2 seconds in testing | No intentional disk-write delay |
| Hotkey | Existing OBS Save Replay | ReplayNotify: Save Replay |
| Best for | Confirmed feedback | Fast gaming feedback |

**To use Immediate:** select it in General, then go to **Settings → Hotkeys**, bind **ReplayNotify: Save Replay**, and remove the conflicting original Save Replay binding.

Immediate feedback acknowledges a request, not a confirmed file. The optional warning appears after **5 seconds** if OBS hasn't confirmed a save. The warning HUD is on by default; warning audio is off. A warning may also mean the save is just slow, so check your replay folder. It cannot detect an OBS crash.

## Recommended settings

![Two recommended setups](recommended.png)

| Setting | Windowed / borderless | Exclusive fullscreen |
|---|---|---|
| Notification timing | Normal / Confirmed (or Immediate) | Immediate request |
| Visual popup | On | Off (optional) |
| Sound | Digital confirmation | Digital confirmation |
| Volume | 50% | 50% |
| Monitor | Primary | Primary |
| Warning HUD | On if Immediate | Optional |
| Warning audio | Optional | On |
| Warning timeout | 5 s if Immediate | 5 s |

For the default HUD look: **top right · 3 seconds · 95% opacity · 100% size · no animation**. Change it in **Appearance** and preview it anytime. Sound settings and the voice list are in [VOICE-PACK.md](VOICE-PACK.md).

## Fullscreen compatibility

| Display mode | HUD | Sound |
|---|---|---|
| Windowed | ✓ | ✓ |
| Borderless / Fullscreen Windowed | ✓ Generally | ✓ |
| True exclusive fullscreen | Not supported | ✓ |

ReplayNotify uses an ordinary topmost desktop window. True exclusive fullscreen can bypass Windows' desktop compositor, so a separate window cannot reliably appear on top. Other overlays may integrate with the game or graphics platform; ReplayNotify deliberately avoids game injection and anti-cheat workarounds. Tested in CS2: the HUD appeared in Fullscreen Windowed, but not in Fullscreen. Actual presentation mode was not measured.

For exclusive fullscreen, use **Immediate request + warning audio**. [Read the technical explanation and research](REFERENCE.md#fullscreen-gaming).

## Troubleshooting & more

- **No popup?** Check the monitor setting, visual popup toggle, game display mode and EXE location.
- **No sound?** Preview the sound, check volume, start Replay Buffer and check your hotkey.
- **Warning despite a saved replay?** Increase the timeout and avoid overlapping save requests.
- **Update/uninstall?** Replace files in the same folder while OBS is closed, or remove the script from Tools → Scripts.

[Complete settings reference · technical details · build instructions](REFERENCE.md)  
[Report a bug or suggest an improvement](https://github.com/zaltsi/ReplayNotify/issues)

Open source under the [MIT license](LICENSE).
