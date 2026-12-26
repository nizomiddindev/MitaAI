# Full-screen MitaAI launcher

26 December 2026 · main · source commit `7a2d0ec`

The player approved a game restart and publication of the launcher after offline checks. AC power was online. MiSide closed normally and restarted with plugin 0.6.3, Gemini, 32 voice steps, memory enabled and room prompting off. Scene 4 and the ready voice engine were observed. No Gemini response was recorded at the time of the launcher check. No gameplay input or provider test was sent by the launcher during development.

## What shipped

- The .NET 9 WinForms launcher opens full screen with generated Home artwork. F11 toggles modes. Escape leaves full screen. The launcher stores the preference under the current user's LocalAppData/MitaAI folder. The sidebar collapses at narrow widths.
- Home displays configured AI, Russian voice and memory settings. The main action changes to Return to game when MiSide is running. The other pages cover AI and models, personality, voice, memory, game controls and diagnostics.
- Settings include saved voice sample playback, interaction and history key selection, interaction range and memory prompt limits. The launcher preserves unrelated configuration values, clears a key on endpoint or provider changes, checks for competing edits, and supports discarding changes. Ctrl+S saves. A running game needs a restart to pick up new settings.
- Diagnostics reads the running process and its recent BepInEx log, including the loaded plugin version, voice readiness, response and generation times, scene, room code and lip-sync binding. Copy report excludes location, secrets, file paths and chat. A local port check only detects a listener. Cloud providers are contacted through the explicit connection test or by the game.

## Checks and remaining work

Release build succeeded without warnings or errors. 86 offline launcher checks, 419 existing managed checks and 98 context checks passed. The new suite runs with `dotnet run --project tests/MitaAI.LauncherChecks -c Release` on Windows. It uses temporary settings and synthetic logs. Checked sizes include 840 × 560, 1366 × 768 and 1920 × 1080. The published Home view was rendered off screen and correctly showed the actual running game and configured model.

Publishing to `tools/Launcher` succeeded. The EXE and DLL matched their build files by SHA-256. The previous launcher files were copied and verified at `local/launcher-backups/before-fullscreen-20261226-145037`. To revert, close the launcher and restore its previous files from that folder.

Manual checks remain for switching focus back to the game, launching from the new button, mixed-DPI monitors, listening to saved samples and real Gemini dialogue. The project plan's saved multi-provider profiles, dedicated language picker and remembered-name display are deferred. The language can be specified in the prompt. No new game plugin was deployed.
