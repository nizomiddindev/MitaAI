# MitaAI 0.6.3 review and installation

26 December 2026 · main · source commit `5a10f56`

The user approved backing up 0.6.2, installing with Build-InstallProbe.ps1, and republishing the launcher. The user confirmed plugged-in readiness and will run the game. At installation the game was closed. Gameplay verification is pending.

## Findings and fixes

- Reproduced a data loss bug using a locked temporary chat file. After the lock cleared, the next reply replaced the previous 100 messages. The new test failed on the old code. The plugin now keeps chat in session memory if it cannot read the file, sees a different schema version, encounters a file over 1 MiB, or cannot safely back up damaged JSON. It retries loading on the next launch. It also handles invalid escaped Unicode and protects an existing corruption backup.
- Restored prompts now include only complete player and assistant pairs. An odd limit previously allowed the prompt to start with an assistant reply, which some local chat templates reject. The H overlay keeps the full saved history. Name extraction skips common requests like “call me later” and stops at common English and Russian conjunctions. It remains a heuristic.
- Late AI replies are dropped if their character has disappeared or become inactive before display. The request captures its cancellation token before background work so that changing scenes cannot dispose the source before the token is read.
- The launcher now clears old API keys and addresses on provider or folder changes, handles repeated settings, and preserves valid token limits from 10 to 19. It refreshes memory status on return and asks the player to close MiSide before clearing memory so the game cannot immediately save it again.
- Reviewed the changes since the installed build, including warm voice cancellation, context formatting, prompting and step selection. Existing custom prompt text takes precedence over the new preset. The current saved prompt lacks the new brevity wording. It was preserved.

## Evidence

- Plugin and launcher Release builds passed with zero warnings and errors. All 563 offline checks passed, including 419 managed checks (15 added), 98 context checks, 18 Python voice protocol checks and 28 preflight checks. These use simulated voice responses and game objects. No GPU synthesis or live model requests were performed.
- Exercised the built and published WinForms controls without displaying the window. Temporary settings verified credential isolation, custom endpoint reset, low token limit, prompt and voice settings, save/reload, folder changes, and memory status. The published launcher recognized installed version 0.6.3.
- The previous plugin, manifest and launcher files were backed up and compared by SHA-256 in `local/voice/install-backups/before-0.6.3-20261226-143339`. The previous plugin hash was `CF1981DB2588F6AAD1D1F91EF2D5DB8DA42DE5C0F4E61522C8BBFDFAD1D0E4DC`.
- Build-InstallProbe.ps1 succeeded. The build, installed DLL and manifest agree on SHA-256 `66164A865B61F05E07555214546917BD5BD3E5D608EFABED9B12374D76B46E73`. Plugin and launcher version metadata reference source commit `5a10f56`. The existing private configuration hash was unchanged after installation. No saves were edited.

## First gameplay session

1. Start the configured LM Studio server and model. The local port 1234 was closed when checked after installation. Keep voice at 32 steps and room prompting off. Memory is enabled by default. Saved facts and recent messages can go to the selected AI provider, including a cloud provider if the player switches later.
2. Confirm `MITAAI_PLUGIN_LOADED version=0.6.3` and `MITAAI_VOICE_READY`. Near Mita, press E and say “Привет, меня зовут Саша. Как дела?” Listen for speech and watch for mouth movement during playback. Compare with `lipSync=bound`. Check H, Escape, focus loss and repeat interaction.
3. With chat and history closed, press Ctrl+F9 inside two different rooms, then return to the first. Record the room order to compare with `MITAAI_CONTEXT`. Check doorways separately before enabling room prompts.
4. After a full restart, check H and ask “Как меня зовут?” Compare memory load counts with the visible conversation. A model guessing a name alone cannot prove that memory loaded.
5. Check story and scene interruptions during generation and playback. During an interrupted synthesis look for `MITAAI_VOICE_ABANDONED` then `MITAAI_VOICE_ABANDONED_DRAINED`. A new request while draining may be text-only. Watch for stutter and confirm the story and interaction recover. Lower voice steps and live room prompts remain separate follow-up tests.

## Rollback

Close MiSide and the launcher. Restore both the previous DLL and its matching manifest from the backup to `MiSide_Dev/BepInEx/plugins/MitaAI`. Verify against the old hash. The previous launcher files are in the backup's `Launcher` folder. Restoring binaries leaves any newly saved conversation file on disk.
