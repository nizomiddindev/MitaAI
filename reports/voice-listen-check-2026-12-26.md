# Silent voice check, 26 December 2026

Nine lines were generated with the production voice worker (F5 Russian, 32 steps) directly to WAV files. Nothing was played and the game was not launched. An already installed local Whisper base model transcribed them; pitch, loudness, silence and high-frequency noise were measured and compared with real MiSide Russian clips. No mod code was changed. This is measurement, not a human listening test.

| Check | Result |
| --- | --- |
| Normal Russian lines (5, including the approved audition line) | Every letter transcribed correctly |
| `Саша.` and the weather reply from the game test | Every letter transcribed correctly |
| Replies where the LLM mixed alphabets | `сUSHИ` heard as "сющи"; `этих dish` heard as "этих дичь". `суши` written normally is heard correctly |
| Clipping | None |
| Endings | No clear cut-offs; one line (`game_dish`) still carries 14% of peak in its last 50 ms |
| Median pitch | 285-336 Hz; ten real clips 284-331 Hz |
| Timbre distance (rough MFCC measure, lower is closer) | 1.33-1.85 for sentences; real clips against each other 1.27-1.66; `Саша.` 2.49 |
| One-word reply `Саша.` | Harsh "ш": high-frequency peak 3 dB below the voice, against 8-13 dB below in four real clips |
| Silence before speech | 0.33-0.73 s in every generated file; 0.00-0.09 s in real clips |

Worker startup 45 s, generation 3.1-5.7 s per line, lowest free RAM 1.19 GB.

Not covered: emotion, naturalness and loudness inside the game mix, which need a person listening. Whisper base can also guess a word from context.

Samples: `local/voice/listen-check-2026-12-26` (git-ignored).
