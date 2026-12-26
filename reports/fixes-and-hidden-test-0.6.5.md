# MitaAI 0.6.5: three fixes and hidden gameplay test

26 December 2026 · installed DLL SHA-256 `24BE207B01D947BABA7C3F740FEC92B13A1212B81A2EBA6BCEBBBD9E6CA2EC29`

Fixes the three defects in `hidden-gameplay-test-0.6.4.md`. 0.6.4, its config, chat memory, game saves and window preferences are backed up in `local/voice/install-backups/before-0.6.5-20261226-170922`.

## Changes

| Defect | Cause | Fix |
| --- | --- | --- |
| E blocked close to Mita | `objectCastInteractive` is also set for her plain body, where MiSide has nothing to activate | `NativeInteractionPolicy`: her body and `Trigger_Zoom` helpers no longer block E unless a real `ObjectInteractive` or `Trigger_MouseClick` is found there. Every other object still blocks |
| No white outline | EPOOutline draws nothing for her skinned meshes here; the reason inside the plugin was not identified. Baked plain meshes are outlined | `InteractionOutline` outlines an invisible plain-mesh copy, re-posed just before the main camera draws. Copying in `LateUpdate` left the outline visibly offset, probably because her look-at runs later |
| Name often forgotten | The 3B model often misses the name inside the facts JSON | One plain sentence with the name is added after the JSON. Only letters, a hyphen and one space are accepted, and never `Mita` |

## Name wording, asked directly to `llama-3.2-3b-instruct` (16 tries each, temperature 0.7)

| Wording | Как меня зовут? | Ты помнишь моё имя? | What is my name? | Her own name |
| --- | --- | --- | --- | --- |
| JSON only (0.6.4) | 1 | 12 | 15 | 16 |
| Sentence only | 10 | 15 | 9 | 16 |
| "Answer Саша" instruction | 11 | 12 | 13 | 6 |
| Same instruction in Russian | 3 | 14 | 10 | 2 |
| **JSON + sentence (0.6.5)** | **11** | **16** | **15** | **16** |
| Sentence, Mita first | 3 | 15 | 13 | 16 |

## Checks

Offline, all pass: 478 managed (21 new), 98 context, 86 launcher, 18 voice worker, 28 preflight. The managed suite was rerun on the final source. `Plugin.cs` itself is not covered by the offline suites.

Hidden game, same method as the 0.6.4 test, mouse never confined:

- E and the prompt work facing her at 0.6, 1.2 and 1.9 m, with `MitaPerson Mita` under the crosshair.
- Outline visible and aligned from four positions and while she turned; hidden while the message box is open.
- Name saved in chat and recalled 6 of 6 times after a restart. The restored chat history also contained the name, so this is not a test of the sentence alone. One of two questions before the restart was dodged.
- Full turn with LLM, voice and game: reply 3.2 s, voice generation 4.6-4.9 s, mouth weight up to 68, 181 FPS average, worst frame 25 ms.
- H and Escape pause and resume speech.
- Outline cost at close range: 140-169 FPS with it, 199 FPS without (960x540).

## Memory

LM Studio, voice and game no longer fit together with the user's other apps open: the test guard closed the game three times below 1 GB free RAM. LM Studio pins the model in RAM (`mmap+mlock`) and adds about 0.5 GB. Final tests ran the same model file through LM Studio's own `llama-server` without `mlock`, with idle pages trimmed; lowest free RAM was then 1.5 GB. Normal play through LM Studio was not measured.

## Not tested

- Story interruption of speech and Ctrl+F8 were not repeated on 0.6.5; that code did not change.
- A real story interaction on Mita keeping E (covered by offline rule checks only).
- Outline on other outfits, seated Mita, Mita behind walls, and Scene 3.
- Sound quality (muted), a Cyrillic keyboard, Gemini.
