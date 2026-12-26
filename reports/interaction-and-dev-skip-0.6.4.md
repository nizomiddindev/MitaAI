# MitaAI 0.6.4 · Easier targeting, hover outline and developer dialogue skip

26 December 2026 · main · Built and tested offline. Installation is on hold at the player's request.

## Player controls after installation

- Aim near Mita. The existing E prompt and a white outline should appear together. The same aiming rules are checked again when E is pressed. Native interactions, story control, pause, input focus and line of sight still take priority.
- Tap Ctrl+F8 during a normal apartment dialogue to advance one active line. Hold both keys to keep advancing eligible lines, with at least 0.45 seconds between requests. Release to stop. This experimental shortcut is limited to Scene 3 - WeTogether and Scene 4 - StartSecret. It does not jump chapters, automatically select choices or skip a cutscene.
- BepInEx options are `[Interaction] AimPadding = 0.14`, `HoverOutline = true` and `[Developer] DialogueSkip = true`. Zero padding disables the extra aiming and retention margins. These are plugin settings. No launcher changes are needed for the defaults.

## Findings before implementation

The old prompt scanned every 100 ms. Both the scan and E input required an exact ray intersection with renderer bounds extended around the head. Moving just beyond a boundary between scans could drop the prompt. The camera-to-renderer range was 2 metres in the installed profile. PlayerMove can also legitimately block interaction while a native object owns input.

The local Unity 2021.3.35f1 game exposes EPOOutline in Assembly-CSharp-firstpass. ObjectInteractive and Trigger_MouseClick already use Outlinable. The new effect creates an independent owner with enabled skinned submeshes, white front outlines and the back pass disabled. It uses the game's existing rendering pipeline. No scene materials, native outlines or camera effects are replaced. An outline failure is logged and isolated for that scene.

Read-only inspection of Dialogue_3DText.Start, LoadVoice, Update, StopFastNextDialogue and GameController.PrintDialogue used local game metadata, LibCpp2IL and Iced. The fast-stop path clears nextText. Ordinary printing reaches eventFinishPrint on the last character. After printing, completion waits for timeFinish and, on voiced lines, the dialogue source to stop. The game then handles eventFinish and nextText. The [KappiMod documentation](https://github.com/MrSago/MiSide-KappiMod#mod-list) also warns of story stalls from skipping.

The shortcut advances the current print position to the last symbol, trims the remaining wait and stops audio only when the source matches the line. It leaves completion events, choice selection, quest state, time scale and progression to MiSide. It declines mismatched audio, invalid text or timers, unusual waits over 30 seconds, pause, cutscenes, active choices, photo mode, Tetris, loading pause, chat and history. Some scripted transitions can still depend on timing. A skip request log does not establish successful progression.

## Implementation and checks

TargetVisibility now accepts a 14 cm near miss and retains a selected target through 8 cm more drift and up to 15 cm more distance, capped at 3 metres. The scan interval is 80 ms. Direct aim wins over a padded hit. The visibility check reaches the original aim volume to avoid shortening the ray by the padding. Two managed helpers now use HideFromIl2Cpp to address 0.6.3 startup warnings.

Plugin Release build with the shared game assembly references passed with zero warnings and zero errors. All 457 managed checks and 98 context checks passed. The 38 new checks cover targeting, developer shortcut guards, the changes to a simulated line and audio source, and outline setup and cleanup. Stubs cannot verify native rendering, Unity update order or quest progression.

The installed v0.6.3 DLL hash remained `66164A865B61F05E07555214546917BD5BD3E5D608EFABED9B12374D76B46E73`. After the requested normal restart, the game loaded Gemini. One observed v0.6.3 request succeeded in 4,499 ms and speech generation took 3,076 ms. Playback logged lipSync=bound. A subsequent startup restored two messages. A later request exceeded the 25-second timeout. No API keys, chat text, saves or game assets are included here.

## Next gameplay check

After approval, back up the installed DLL and manifest, install with the game closed, and confirm plugged-in readiness before launching. Check seated and standing Mita, aim just beside shoulders, walk away and test walls and competing interactions. Confirm the outline disappears in chat, history, pause and scene changes. Compare MITAAI_OUTLINE_BOUND with the visible result. Try one Ctrl+F8 tap first and let the next line finish normally. Verify the next objective, animation and E interaction before testing a held shortcut. Stop using the shortcut if dialogue stalls. Check MITAAI_DEV_SKIP_REQUEST and any unavailable warnings.
