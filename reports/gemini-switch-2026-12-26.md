# Gemini provider switch

The active LM Studio profile had an empty key. The user requested a switch to Gemini. The script restored the Gemini profile from the project's pre-0.6.0 backup, using gemini-3.5-flash-lite and the Google OpenAI-compatible endpoint. A different environment key was available and was left unused.

Run `tools\Switch-ToGemini.ps1` in PowerShell to repeat the switch. Use `-WhatIf` to preview it. The optional `-UseEnvironmentKey` flag selects GEMINI_API_KEY instead. Private configuration and backup files stay outside Git.

The dry run passed. The installed configuration was read back and verified. Only the four AI connection fields changed. The previous file matched the SHA-256 of `local/config-backups/before-gemini-20261226-144153-485.cfg`. A second run made no changes. To roll back, close the game and restore that file to `MiSide_Dev/BepInEx/config/local.mitaai.probe.cfg`.

MiSide was left running. Restart to load the new settings. No request was sent to Google during the switch. Key validity and live replies remain unverified. With memory enabled, subsequent requests can include recent messages and saved player facts.
