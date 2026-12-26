# MitaAI 0.6.4 hidden gameplay test

26 December 2026 · main at `44376b2` · installed DLL SHA-256 `11ED2B20899BB519A797F70CDD464522E46293C40026A5815BCA1310EE054393`

The player lifted the install hold and asked for the game to be tested without a visible window. No mod source was changed. 0.6.3, its manifest, config, chat memory, game saves and window preferences are backed up in `local/voice/install-backups/before-0.6.4-20261226-160736`.

## Method

The real game ran on a separate invisible Windows desktop, driven by a temporary BepInEx plugin (source in `local/autotest`, git-ignored, removed from the game afterwards). It posted key messages, moved the player, read mod state and saved screenshots. Game audio was muted. Resolution was 1280x720 at first, then 960x540. The first run confined the player's real mouse; later runs disabled cursor calls inside the test process and used a watchdog that also closed the game below 1 GB free RAM.

## Passed

| Check | Evidence |
| --- | --- |
| Startup | 0.6.4 loads; the two IL2CPP return-type warnings from 0.6.3 are gone |
| Chat, Russian voice, lip-sync | LM Studio replies, `lipSync=bound`, mouth blend shape moved up to 64 during speech and returned to 0 |
| H history and Escape pause during speech | Voice paused and resumed both times |
| Focus loss | Mod reports paused; recovers after focus returns. The open message box case was not exercised |
| Story interrupts voice generation | Turn cancelled, `ABANDONED` then `ABANDONED_DRAINED`, worker stayed ready |
| Story interrupts playback | Voice stopped by the next state check; next chat worked |
| Memory across restart | 14 messages became 18 after restart; `Саша` stored as player_name |
| Ctrl+F8 | Tap advanced a line; hold finished the greeting without a stall |
| Rooms | `t` bathroom, `h` living room, `k` kitchen, `b` bedroom. `b` was read from game state, not from Ctrl+F9 |
| Smoothness | 123 FPS idle; 167 FPS average during a full chat turn, worst frame 19 ms, none over 50 ms |

The interruption tests used a fixed Russian reply instead of the LLM and a cloned MiSide story line, to save RAM and hit the timing.

## Problems found

1. **White outline never appears on Mita.** `MITAAI_OUTLINE_BOUND` is logged and the component is registered with 9 visible meshes, but nothing is drawn. A test cube with the same settings gets a clear white outline, so the outline system works. Attaching it directly to Mita, the Single style, culling off and maximum width did not help. The cause within her skinned meshes is not identified.
2. **E is blocked when close and looking straight at Mita.** `FindPlayer` returns no player whenever `objectCastInteractive` is set. Within roughly 1.2 m that is Mita's own body, with no `ObjectInteractive` on or targeting her, so the mod yields to an interaction that does not exist. Pressing E there does nothing. Turning 10 to 30 degrees away or stepping back restores the prompt. An invisible `TriggerZoom` object also blocked it once.
3. **Mita often does not use the saved name.** With the 3B local model and the mod's facts format, "Как меня зовут?" was answered with the right name 7 of 40 times. Unescaped JSON gave 4 of 40. A plain sentence stating the player's name gave 21 of 40. This was measured directly against the model with the saved system prompt, without chat history.

Voice generation took 4.5 to 6.0 s here against 2.8 to 2.9 s in the player's own session earlier today. The test released RAM pages and shared the PC with other apps, so this is not evidence of a regression.

## Not tested

- Listening quality, since audio was muted.
- Typing Cyrillic on a keyboard. Only an English layout is installed. Posted Cyrillic characters arrived as question marks, which may be a test artefact; Russian text was inserted directly instead.
- Seated Mita, walls between player and Mita, Scene 3, mixed-DPI monitors, Gemini.

## Memory use

With game, voice and LLM loaded together, free RAM settled near 3 GB and VRAM near 3.4 of 6.1 GB, after releasing idle pages. Loading them at the same time dropped free RAM below 1 GB on this 15.2 GB PC.
