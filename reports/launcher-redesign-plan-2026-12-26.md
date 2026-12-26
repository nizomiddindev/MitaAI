# Full-screen MitaAI launcher

26 December 2026 · Design proposal · No launcher changes in this task

The player wants a full-screen launcher with more functions. The current WinForms window is fixed at 736 × 840. Its Play button starts around y = 927, below the visible area. During today's launch the plugin was installed correctly while the selected local AI server was offline. Those conditions should be obvious together on the home screen.

## Home screen

Open borderless on the current monitor. F11 switches between full screen and a resizable window. Escape closes a dialog first, then exits full screen. Keep minimize, restore and close available. Remember window mode and recover on the primary display if a monitor goes away.

Proposed layout at 1920 × 1080, with example states from this test

```text
 MitaAI          Home                                           F11    —   □   ×
 ────────────────────────────────────────────────────────────────────────────────
 Home          │                                       │ Session
 AI & Models   │  Wide MiSide scene from project art    │ MiSide       Running
 Personality   │  with a dark gradient behind text     │ Plugin       0.6.3 loaded
 Voice         │                                       │ LM Studio    Offline
 Memory        │  Current profile                      │ Voice        32 steps
 Game & Keys   │  Local • Russian voice                │ Memory       On
 Diagnostics   │                                       │ Room prompts Off
               │  AI replies unavailable               │
               │  [Check connection] [Change provider] │ [View diagnostics]
 ────────────────────────────────────────────────────────────────────────────────
 No unsaved changes                                [Save settings] [Return to game]
```

Use a charcoal background, soft pink selection highlights and legible white type as a starting point. Keep artwork on Home and use plain backgrounds under settings. Collapse the sidebar and stack the status panel at smaller sizes. The bottom action bar stays visible. Play changes to Return to game while MiSide runs and never opens a duplicate instance. An offline AI provider should still allow ordinary play. Never switch providers or start a model silently.

## Functions and delivery order

| Stage | Player-facing features | How to verify |
| --- | --- | --- |
| 1. Full-screen shell | Home, persistent navigation, Play, Save, discard changes, game path, installed version and running status. Retain all current controls on dedicated pages. | Test 1366 × 768 and 1920 × 1080, 100–150% scaling, keyboard navigation, monitor changes and unsaved edits. |
| 2. AI and personality | Local and cloud profiles, model picker, explicit connection test, response time, prompt presets, custom prompt editor, reply length and language preferences. | Use fake endpoints. Verify no key crosses providers or appears in logs, profile exports or screenshots. Preserve custom prompts on upgrade. |
| 3. Voice and memory | Volume, 32/24/16 steps, replay existing local samples, language support, memory count, remembered name, recent-message limit, room prompt toggle and clear confirmation. | Distinguish sample playback from live synthesis. Keep 32 steps and room prompting off by default. Confirm memory deletion is unavailable during play. Preview which data will go to the selected provider. |
| 4. Game and diagnostics | Rebind E and H with conflict checks, interaction distance, room capture guide, latest scene and room, voice readiness, lip-sync binding, separate AI and voice timings, copy redacted report. | Simulate missing, stale and rotated logs. Show unknown until a fresh event arrives. Keep dialogue, keys, private URLs and file paths out of reports. |

## Implementation approach

Start with a standalone full-screen Home prototype and an AI settings page using simulated states. Reuse the existing .NET 9 WinForms project, section-aware configuration helper and version reader. Replace fixed coordinates with docked panels and responsive layout containers. Keep display state separate from configuration writes. Bind to real files only after testing against disposable copies of synthetic settings.

Read current-session status from the process and timestamped log events. Distinguish installed from loaded, enabled from ready, and lip-sync binding from visible mouth movement. A cloud connection test sends a request only when the player chooses it. Settings that require a restart should say so. Preserve unmanaged configuration values and comments. Keep the existing launcher available until the new version passes the same save and launch checks.

The first review should show Home in three states — ready to play, local AI offline and game already running. Later additions such as a model manager, live voice preview and automatic server startup need separate design and explicit opt-in.

## Runtime observations

MiSide reached SceneMenu on 0.6.3 with LM Studio intentionally left off. Memory initialized with zero saved messages and facts. The silent audio upload check passed. IL2CPP reported unsupported return types for GetOrLoadMemoryStore and CaptureContextSnapshot. Review the existing HideFromIl2Cpp pattern on FindTarget for these managed-only helpers in the next plugin change. Verify the warnings disappear on a later launch and test room capture separately. No plugin change was made during this launch.

The game then entered Scene 4 - StartSecret, detected one Mita and logged MITAAI_NATIVE_UI_READY. These events confirm detection and initialization only. Live dialogue, visible mouth movement and room accuracy still need gameplay checks.
