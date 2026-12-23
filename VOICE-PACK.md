# Voice notifications

ReplayNotify v2.2 includes eight original AI-generated English notification lines. They are local PCM WAV files, and no online service is used during playback.

| Sound in OBS | File |
| --- | --- |
| Replay saved, bruh | voice_bruh.wav |
| Clip that! | voice_gamer.wav |
| Got it, bro | voice_chill.wav |
| Replay secured | voice_tactical.wav |
| That one is going in the montage | voice_cinematic.wav |
| Replay successfully saved | voice_robotic.wav |
| Wow, you're actually good | voice_sarcastic.wav |
| Let's gooo! | voice_hype.wav |

Select a voice in **Tools > Scripts > ReplayNotify.lua > Sound**, then use **Preview sound only**. Voices follow the common WAV volume and notification timing settings. In Immediate mode, a line saying that a replay was saved is only acknowledgment of the request; the same sound is played in both timing modes. An optional warning can alert you when a save is not confirmed.

## Audio attribution

Voice recordings were generated using [TTSMaker](https://ttsmaker.com/) on December 23, 2026; male voice Alfie (788) and female voice Sophia (149). The recorded lines were split, trimmed and level-adjusted. The provider's [commercial license terms](https://ttsmaker.com/copyright_and_commercial_license_terms) permit use, modification and redistribution of generated audio. TTSMaker retains rights in its technology and voice models; the voice recordings are distributed under the provider's usage grant, not a claim of ownership of those models or an independent MIT license grant over the third-party-generated audio. The project's source code and original synthesized effects are distributed under the MIT license.

To use another sound, select Custom WAV and browse to a local 8-bit or 16-bit PCM WAV (mono or stereo, 8-96 kHz, up to 10 MB).
