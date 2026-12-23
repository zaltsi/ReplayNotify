# ReplayNotify — detailed reference

**v2.2 · OBS Studio for Windows 10/11**

Customizable replay-buffer notifications, with instant audio feedback and an optional desktop overlay. No game injection, drivers, background helper, RTSS, or Xbox Game Bar required.

[Download the latest release](https://github.com/zaltsi/ReplayNotify/releases/latest)

## Quick start

1. Download the release ZIP and extract it into a permanent folder (for example, Documents\ReplayNotify).
2. Keep ReplayNotify.lua, ReplayNotify.exe, the sounds folder and the voices folder together.
3. In OBS, go to **Tools > Scripts**, click **+**, and select ReplayNotify.lua.
4. In **General**, enable ReplayNotify. Switch to **Sound**, choose a Notification sound (Digital confirmation is the default), then return to General and click **Test notification**.
5. Enable and start OBS Replay Buffer. Choose the notification timing below and save a replay.

The executable is an unsigned, locally compiled Windows helper for the visual popup. You can build it from the included source instead. No Python, administrator permission, installation wizard, or internet connection is needed.

## Choose your notification timing

| | Normal / Confirmed (default) | Immediate request |
| --- | --- | --- |
| Sound | OBS reports the replay was saved | As soon as ReplayNotify receives the save hotkey |
| Visual popup | "Replay saved" after OBS confirms | "Replay saved" immediately when the save request is dispatched |
| Delay | Typically about 1–2 seconds in our testing; varies with replay size and storage | No intentional disk-write delay; popup startup and animation may add a small delay |
| Reliability | Confirms OBS reported success | Acknowledges the request, not successful file creation; false-positive success sounds are possible |
| Hotkey | Existing OBS Save Replay or ReplayNotify hotkey | ReplayNotify hotkey required |
| Recommended for | Users who want confirmed feedback | Fullscreen gamers who want fast feedback |

Audio and visual feedback share one timing setting but can be enabled or disabled independently.

### Normal / Confirmed — normal mode

Select **Notification timing > Normal / Confirmed**. Keep your existing OBS Save Replay hotkey if you wish. Sound and the optional visual popup trigger when OBS confirms the save. The roughly 1–2 second delay observed during testing is mainly the time spent saving the replay; larger clips or slower storage can take longer.

### Immediate request — fast mode

1. In **Tools > Scripts > ReplayNotify.lua**, select **Notification timing > Immediate request**.
2. Open **Settings > Hotkeys** and find **ReplayNotify: Save Replay**. Assign your preferred replay key.
3. Remove the same key from OBS's original **Save Replay** hotkey to avoid duplicate requests. Prefer using only the ReplayNotify binding in this mode.
4. An amber note explains that Immediate mode acknowledges the request, not a confirmed save. In **Save warning**, keep **Show warning HUD** enabled. Enable **Play warning sound** if you want an audio alert (recommended for exclusive fullscreen).

**What the amber note means:** Immediate mode is an intentional trade-off between responsiveness and certainty, not an indication that something is broken. Normally, OBS must finish writing a replay before ReplayNotify can display or play a confirmation. Immediate mode instead gives feedback as soon as the custom hotkey is received. Most save requests will complete normally, but a requested replay can fail or take longer than expected. The initial notification is not proof that a file exists; use the optional save warning as a safeguard.

The sound starts before the save request is sent to OBS, and the visual popup is launched immediately after the request is dispatched. Neither waits for disk writing. The popup says "Replay saved" in both modes. In Immediate mode this is optimistic feedback, not a confirmation that a file exists. The subsequent successful-save event cancels the warning without replaying the audio or showing another popup.

If Replay Buffer is not active, the ReplayNotify hotkey does not notify or request a save. The original OBS hotkey can still save, but it will not trigger audio or HUD in Immediate mode.

Both modes use the same selected sound. A voice line saying "Replay saved" gives optimistic feedback in Immediate mode, before OBS confirms the file.

### Unconfirmed-save warning (recommended with Immediate mode)

When you press the ReplayNotify hotkey, a timer starts. If OBS confirms the save within five seconds (the default timeout), the timer is cancelled and you hear/see nothing further. If the timer expires first, ReplayNotify reports an unconfirmed save. That means OBS has not reported completion yet; it is **not** definitive evidence of a failed save. Check your replay folder. For long replays, a slower drive or simultaneous saves, increase the timeout if five seconds produces unnecessary warnings.

- Applies only to Immediate mode. The Save warning section is hidden in Normal mode. By default, the warning HUD is on and warning audio is off. These toggles are independent of the regular notification sound and HUD. For example, you can disable the regular HUD and keep the warning HUD on. In games running true exclusive fullscreen, desktop HUDs may not be visible, so turn on Play warning sound to hear the warning even when you cannot see the overlay.
- **Unconfirmed warning timeout (seconds)**: 5 seconds by default; configurable from 5 to 30 seconds.
- If no corresponding successful-save event arrives before the timeout, an amber **Replay unconfirmed** HUD appears if enabled, and a distinct descending two-tone warning plays if warning sound is enabled. Check the replay folder and OBS log. The diagnostic is logged without deliberately opening the log window.
- **Preview warning** tests the enabled warning outputs without saving a replay. The timeout and preview are hidden if both warning outputs are disabled.
- A successful save before the deadline cancels the warning. Additional requests extend the deadline; pending requests are counted.
- This is a best-effort warning, not a crash detector or a file-integrity check. If OBS exits or crashes, the script cannot present the warning. A slow but eventually successful save can trigger it. OBS save events do not identify individual requests, so rapidly repeated presses or mixing the two hotkeys can make the count unreliable.
- Both the regular WAV and warning audio use the **WAV sound volume (%)** setting. Setting it to 0 mutes audio. The warning can play even when the regular notification sound is None; turn off the warning sound separately for completely silent operation.

## All customization settings

Open **Tools > Scripts > ReplayNotify.lua**. Select a **Settings section** to see only its controls. Switching sections does not reset settings.

| Section | Available settings |
| --- | --- |
| General | Enable, visual popup, notification timing, test notification |
| Appearance | Monitor, position, duration, opacity, colors, size, animation |
| Sound | Notification sound, volume, sound preview, custom WAV (shown only when selected) |
| Save warning | Only shown in Immediate mode; warning HUD, warning sound, timeout (when either is enabled), preview |

| Option | What it does |
| --- | --- |
| Enable ReplayNotify | Toggle notifications without disabling OBS Replay Buffer. |
| Show visual popup | Disable for sound-only use. |
| Notification timing | Normal / Confirmed or Immediate request, applies to both sound and popup. |
| Show warning HUD | Show an amber unconfirmed-save popup (on by default), independent of the normal HUD. |
| Play warning sound | Play the distinct warning audio (off by default). Enable for exclusive fullscreen. |
| Unconfirmed warning timeout | 5–30 seconds. |
| Preview warning | Preview the enabled warning outputs. |
| Popup monitor | Primary (default) or active monitor. Primary is recommended for multi-monitor gaming. |
| Duration | 1–10 seconds. |
| Position | Any of the four corners of the selected monitor. |
| Opacity | 10–100%; 95% by default. |
| Background color | Popup background color. |
| Checkmark / border color | Accent color. |
| Text color | Notification text color. |
| Notification size | 75–150%. |
| Animation | None (lowest overhead), Fade or Slide + fade. |
| Notification sound | None, Windows notification, an included sound, included voice or Custom WAV. |
| WAV sound volume | 0–100% (50% by default) for included WAVs, voices, custom WAV and the warning. Windows system sound follows Windows volume when above zero. |
| Preview sound only | Audition the selected sound without a popup. |
| Custom sound (WAV) | Browse to a local PCM WAV file. |
| Test notification | Preview the selected sound and popup (if enabled). |

### Defaults

Normal / Confirmed mode, notifications enabled, visual popup enabled, primary monitor, top-right corner, 3 seconds, 95% opacity, 100% size, no animation; background #171C24, accent #67E6A8, text #F4F6F9. Immediate-mode warning defaults to HUD enabled, sound disabled, and a 5-second timeout. Digital confirmation is the default notification sound; WAV volume defaults to 50%. Existing user settings are preserved; a removed sound selection falls back to Digital confirmation.

### Included sounds

Soft pop, Digital confirmation, softened Glass bell, Smooth chime.

The four effects are original synthesized PCM WAVs. Eight AI-generated voice lines are included, created with TTSMaker's free text-to-speech service and bundled for offline playback. Use **Custom WAV** for your own sounds: local, uncompressed 8-bit or 16-bit PCM, mono or stereo, 8–96 kHz, up to 10 MB. The full voice list and audio attribution are documented in [VOICE-PACK.md](VOICE-PACK.md).

Sounds can be captured by OBS Desktop Audio. Choose None and disable warning sound if you want silent notifications, or configure audio capture accordingly.

## Fullscreen gaming

| Display mode | Visual popup (both requested/saved and warning HUDs) | Audio |
| --- | --- | --- |
| Windowed | Generally works | Independent of display mode |
| Fullscreen windowed / borderless | Generally works; tested in CS2 on the primary monitor | Independent of display mode |
| True exclusive fullscreen | **Unsupported** by the current desktop overlay; the popup may be hidden | Recommended feedback method |

### Why is the HUD missing in exclusive fullscreen?

ReplayNotify displays a small, click-through, non-activating, always-on-top Windows desktop window. In a normal windowed or borderless game, the Desktop Window Manager (DWM) can combine that window with the game. In true exclusive fullscreen, the game can take ownership of the display output and present frames without normal desktop composition. An always-on-top window is only above other desktop windows; it cannot force its pixels into the game's rendered frames.

A game's "Fullscreen" menu option does not necessarily mean true exclusive fullscreen. Windows Fullscreen Optimizations and modern flip-model presentation can provide a fullscreen-like experience while still letting DWM composite overlays when required. This depends on the game, Windows version, display configuration and graphics driver. Borderless fullscreen on modern Windows can also use an efficient presentation path, so it does not necessarily have a performance penalty compared with exclusive fullscreen.

In local CS2 testing, the HUD was visible in Fullscreen Windowed but not in Fullscreen. Diagnostic builds reported that the popup was created on the correct monitor, even when it was not visible; changing opacity and capture-exclusion settings did not solve the observed issue. The actual CS2 presentation mode was not verified with frame-presentation telemetry, so this is a compatibility observation, not proof that every CS2 configuration behaves alike.

### Why other overlays may work

Some overlays integrate with the game's rendering pipeline (for example, Steam's documented graphics hooks). GPU-vendor overlays and Windows-managed overlays have their own integration paths; their ability to appear does not mean a regular desktop app can use the same path. ReplayNotify deliberately does not inject into games, hook their graphics APIs, install drivers, request elevated privileges or require an overlay platform. In particular, [Valve's CS2 Trusted Mode policy](https://help.steampowered.com/en/faqs/view/09a0-4879-4353-ef95) describes restrictions on third-party injection. ReplayNotify does not recommend turning off Trusted Mode or weakening anti-cheat settings.

The existence of other fullscreen overlays means this is not a claim that all fullscreen overlays are impossible. No documented, portable, standalone Windows desktop API has been identified that guarantees a separate arbitrary overlay in true exclusive fullscreen while preserving ReplayNotify's design constraints. Platform-specific alternatives (such as Game Bar widgets) require additional dependencies and do not establish universal true-exclusive compatibility. Overwolf's April 2026 [release notes](https://dev.overwolf.com/ow-native/support/changelog-archive/ow-changelog/) also report new out-of-process fullscreen overlay support for certain games, including CS2; the underlying presentation mechanism is not documented there and has not been independently verified for ReplayNotify. Overwolf also requires a separate approved application, full platform integration and monetization under its [developer requirements](https://dev.overwolf.com/ow-electron/getting-started/guidelines-and-requirements/), so it is not a drop-in backend for this standalone free OBS utility. Neither platform is required or supported by ReplayNotify.

### Recommended setup

- For the on-screen HUD, use the game's Fullscreen Windowed / Borderless mode.
- If you prefer exclusive fullscreen, choose **Immediate request**, bind **ReplayNotify: Save Replay**, and enable **Play warning sound** in Save warning. The regular audio acknowledges the request; a separate warning sound indicates a missing save confirmation after the configured timeout.
- You can disable the regular visual popup for sound-only use. The warning HUD is also subject to the desktop-overlay limitation.
- If a popup appears on the wrong screen, use **Primary monitor**. For compatibility reports, include the game, display mode, Windows version and GPU. If available, a PresentMon presentation-mode trace can help distinguish true exclusive presentation from optimized borderless.
- Capture exclusion is best effort; the popup can appear in some recordings.

Technical references: [Microsoft: Fullscreen Optimizations](https://devblogs.microsoft.com/directx/demystifying-full-screen-optimizations/), [Microsoft: DXGI flip model](https://learn.microsoft.com/en-us/windows/win32/direct3ddxgi/for-best-performance--use-dxgi-flip-model), [Steamworks: Steam Overlay](https://partner.steamgames.com/doc/features/overlay), [PresentMon: presentation modes](https://github.com/GameTechDev/PresentMon/blob/main/README-ConsoleApplication.md).

## Performance

Audio is preloaded and played asynchronously using Windows audio APIs directly from OBS; the helper only launches when a visual popup is needed. The warning timer runs only while a request is pending. There is no permanent additional helper process or continuous file polling. No measured in-game FPS benchmark is available, so an exact performance percentage is not claimed.

## Update or uninstall

To update, close OBS, replace the package files in the same folder (including sounds), and reopen OBS. Alternatively, wait for any popup to exit, replace the files, and reload the script using the circular reload button in Tools > Scripts. Keeping the same script path retains your existing settings and hotkey.

Temporarily disable ReplayNotify using its enable checkbox. To uninstall, remove ReplayNotify.lua from Tools > Scripts, optionally delete the extracted folder, and restore your original OBS Save Replay hotkey if you switched it. OBS Replay Buffer itself is unaffected.

## Troubleshooting

- **No popup:** enable the script and visual popup, then test the notification. Check monitor selection and fullscreen mode. Keep the executable beside the script.
- **No sound:** choose a notification sound, set WAV sound volume above zero and try Preview sound only. Check Windows audio output; make sure Replay Buffer is running. Immediate mode requires the ReplayNotify hotkey.
- **Notification delayed:** switch to Immediate request and bind the ReplayNotify hotkey instead of the original one.
- **Warning sounds despite a saved clip:** try increasing the timeout, avoid overlapping save requests and don't mix the two save hotkeys.
- **White flash:** v1.6 prepares the popup while hidden before revealing it. If a flash remains, try Animation > None and report the display mode, animation and opacity.
- Check **Tools > Scripts > Script Log** for diagnostics.

## Build from source

Run build.ps1 or use PowerShell in the project folder:

```powershell
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /out:ReplayNotify.exe ReplayNotify.cs
```

- ReplayNotify.lua: OBS event handling, hotkeys, settings and direct audio playback.
- ReplayNotify.cs / ReplayNotify.exe: source and compiled visual notification helper.
- sounds/: required pre-rendered notification and warning WAVs.
- build.ps1: local executable build.
- LICENSE: project license.

## v2.2 release notes

- Immediate feedback now uses the same "Replay saved" HUD and sound as Normal mode. The warning remains independent.

- Normal / Confirmed and Immediate request notification modes.
- Independent warning HUD and audio, with a five-second default timeout and an amber explanation of Immediate mode.
- Four curated effects (Digital confirmation is the default), eight optional AI voice lines, and custom WAV support.
- Four focused settings sections, with the warning section only shown in Immediate mode.
- Customizable appearance, primary-monitor support, and a click-through desktop popup that prepares its first frame while hidden.

The Windows helper was compiled and the Lua timing, warning outputs, conditional settings, inactive replay buffer and hotkey lifecycle were tested with simulated OBS events and the native Windows audio API. Earlier builds were tested with live OBS replay saves, CS2 borderless fullscreen, and the simulated unconfirmed warning in OBS. The settings layout, voice recordings and white-flash fix were reviewed by the user. No anti-cheat or FPS benchmarks have been performed. The visual HUD does not support true exclusive fullscreen; audio remains available.

