# Offline Feature Batch & Launcher Upgrades (2026-12-14)

**Date:** 14 December 2026 · **Branch:** `main` (`D:\MitaAI`) · **Status:** Built and verified with offline checks only; **not deployed to `MiSide_Dev`, game not launched**.

---

## Summary of Changes

1. **Prompt Tuning (`src/MitaAI.Plugin/AIProvider.cs`, `src/MitaAI.Launcher/MainForm.cs`)**
   - Updated `DefaultSystemPrompt`, `PlayfulSystemPrompt`, and `CaringSystemPrompt` to enforce literal `"MiSide"` spelling, match user brevity (1 short sentence for brief/one-word messages, at most 2 short sentences under 140 characters otherwise), stay wholesome/non-romantic/age-appropriate, and avoid inventing unobserved rooms, activities, or story events.
2. **Persistent Conversation Memory (`src/MitaAI.Plugin/ConversationMemoryStore.cs`, `src/MitaAI.Plugin/AIChatClient.cs`, `src/MitaAI.Plugin/Plugin.cs`)**
   - Added pure `.NET` `ConversationMemoryStore` persisting bounded chat history (up to 100 turns) and validated player facts (up to 12 facts, with deterministic `"my name is"` / `"call me"` / `"меня зовут"` extraction) atomically as UTF-8 without BOM to `BepInEx/config/MitaAI/conversation-memory.json`.
   - Corrupt/invalid JSON files are moved to `.corrupt` and reset cleanly without throwing.
   - Wired `[Memory] Enabled` (default `true`) and `[Memory] MaxLoadedPromptTurns` (default `6`) in `Plugin.cs`, restoring saved history on main-thread startup and keeping session memory intact across scene transitions while `Memory.Enabled = true`.
3. **Pre-Wired Game Context & Player Facts Behind Toggle (`src/MitaAI.Plugin/AIChatClient.cs`, `src/MitaAI.Plugin/Plugin.cs`)**
   - Extended `AIChatClient.BuildRequestJson` and `SendMessageAsync` with optional `gameContextJson` and `playerFactsJson` parameters embedded inside the single `"system"` message (for local LLM template compatibility).
   - Bound `[Context] IncludeInPrompt` (default `false`) in `Plugin.cs`, capturing `GameContextSnapshot` strictly on the Unity main thread in `SubmitMessage()` when enabled.
4. **Configurable F5 Voice Diffusion Steps (`tools/voice-evaluation/voice_worker.py`, `src/MitaAI.Plugin/LocalVoiceClient.cs`, `src/MitaAI.Plugin/Plugin.cs`)**
   - Added validated optional `"steps"` (`16`, `24`, or `32`, defaulting to `32`) in `voice_worker.py` and `LocalVoiceClient.SynthesizeAsync`, wired to `[Voice] Steps` (default `32`). Invalid values fall back to `32` in C# and are rejected with `invalid_steps` by the Python worker.
5. **Standalone Launcher Upgrades (`src/MitaAI.Launcher/MainForm.cs`, `src/MitaAI.Launcher/LauncherConfigFile.cs`, `tools/Launcher/`)**
   - Extracted section-aware INI parsing/updating (`LauncherConfigFile`) so `[Voice] Enabled` and `[Memory] Enabled` never collide and unmanaged settings/comments remain preserved.
   - Added a **Voice, Context & Memory** card with Russian voice toggle, volume `%` (`0–100`), F5 speed selector (`32 / 24 / 16`), room/scene prompt toggle, diagnostics toggle, persistent memory toggle, saved memory status, and **Clear Saved Memory** button.
   - Updated installed plugin status to read the actual `MitaAI.Plugin.dll` product/file version dynamically, and republished `tools/Launcher/`.

---

## Verification Results (Offline Only)

- `dotnet build src/MitaAI.Plugin/MitaAI.Plugin.csproj -c Release -p:GameDirectory=D:\MitaAI\MiSide_Dev`: **0 warnings, 0 errors**.
- `dotnet publish src/MitaAI.Launcher/MitaAI.Launcher.csproj -c Release -o tools/Launcher`: **succeeded**.
- `tests/MitaAI.InputChecks` (`net9.0`): **PASS: 404** managed checks (covering prompt rules, single-system-message context/facts JSON injection, memory save/load/extraction/corrupt recovery/clear, history restoration, configurable F5 steps over fake stdio pipe, and section-aware INI updates).
- `tests/MitaAI.ContextChecks` (`net9.0`): **PASS: 98** context snapshot and formatter checks.
- `tools/voice-evaluation/test_voice_worker.py`: **18 tests OK** (with `Set-VoiceEnvironment.ps1` and `python -B`).
- `tools/voice-evaluation/test_preflight.py`: **28 tests OK**.
- Installed game DLL (`MiSide_Dev/BepInEx/plugins/MitaAI/MitaAI.Plugin.dll`) remains untouched `0.6.2` (`SHA256: CF1981DB2588F6AAD1D1F91EF2D5DB8DA42DE5C0F4E61522C8BBFDFAD1D0E4DC`).

## Remaining Runtime Gates
- All in-game verification from `0.6.2` (`lipSync`, `Ctrl+F9` room values, cutscene interruption, smoothness) plus in-game runtime checks for persistent memory, `[Context] IncludeInPrompt`, and `[Voice] Steps` remain pending until a new build is deployed and the user runs MiSide plugged in.
