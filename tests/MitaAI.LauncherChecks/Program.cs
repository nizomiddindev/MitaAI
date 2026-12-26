namespace MitaAI.Launcher;

// Exercise the real WinForms pages against a private, synthetic configuration.
public sealed partial class MainForm
{
    [STAThread]
    public static void Main()
    {
        ApplicationConfiguration.Initialize();
        var root = Directory.CreateTempSubdirectory("MitaAI-LauncherChecks-");
        try
        {
            var config = root.CreateSubdirectory("BepInEx/config");
            string file = Path.Combine(config.FullName, "local.mitaai.probe.cfg");
            const string seed = """
                [AI]
                Provider = Gemini
                ApiKey = mock-key
                Model = demo
                SystemPrompt = Custom test
                MaxTokens = 12
                [Voice]
                Enabled = true
                Steps = 32
                [Memory]
                Enabled = true
                [Other]
                # preserve
                Extra = stays
                """;
            File.WriteAllText(file, seed);
            using var form = new MainForm(root.FullName);
            form.CheckUi(seed);
        }
        finally { root.Delete(true); }
    }

    private void CheckUi(string seed)
    {
        int checks = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException(name);
            checks++;
        }
        static void InitializeHandles(Control control)
        {
            _ = control.Handle;
            foreach (Control child in control.Controls) InitializeHandles(child);
        }
        InitializeHandles(this);
        Check(full && !dirty && page == 0, "initial state");
        Check(txtApiKey.UseSystemPasswordChar && txtApiKey.Text == "mock-key", "key loaded masked");
        Check(numMaxTokens.Value == 12 && txtSystemPrompt.Text == "Custom test", "custom settings");
        Check(homePlay.Text == "Play MiSide", "play action");
        running = true;
        UpdateHome();
        Check(homePlay.Text == "Return to game", "running action");
        foreach (var size in new Size[] { new(840, 560), new(1366, 768), new(1920, 1080) })
        {
            ClientSize = size;
            for (int i = 0; i < Titles.Length; i++)
            {
                Navigate(i);
                Check(navigation[i].Selected && navigation[^1].Bottom < bottom, "navigation fit");
                Check(btnLaunch.Bottom <= ClientSize.Height && btnSave.Right < btnLaunch.Left || i == 0, "footer fit");
                if (i == 0)
                {
                    Check(banner.ClientRectangle.Contains(homePlay.Bounds) && tiles[2].Right < ClientSize.Width, "home fit");
                    continue;
                }
                Check(rows.Where(row => row.page == i).All(row => row.field.Right < pages[i].Width &&
                    (row.extra == null || row.extra.Left > row.field.Right)), "fields fit");
            }
        }
        Check(!dirty && File.ReadAllText(configPath) == seed, "navigation preserves settings");
        txtEndpoint.Text = "https://example.invalid/";
        Check(txtApiKey.Text == "", "editing the endpoint clears credentials");
        Reload();
        ToggleFull();
        Check(!full && FormBorderStyle == FormBorderStyle.Sizable, "window restore");
        ToggleFull();
        Check(full && FormBorderStyle == FormBorderStyle.None, "full screen");
        cmbProvider.SelectedIndex = 3;
        Check(dirty && txtApiKey.Text == "" && txtEndpoint.Text.Contains("1234"), "provider isolation");
        cmbProvider.SelectedIndex = 5;
        Check(txtEndpoint.Text == "" && txtApiKey.Text == "", "custom endpoint isolation");
        Reload();
        Check(!dirty && cmbProvider.Text == "Gemini" && txtApiKey.Text == "mock-key", "discard changes");
        interactionKey.SelectedItem = "T";
        promptCount.Value = 4;
        range.Value = 1.4m;
        cmbVoiceSteps.SelectedIndex = 2;
        chkMemoryEnabled.Checked = false;
        Check(SaveConfig() && !dirty, "save");
        string saved = File.ReadAllText(configPath);
        Check(saved.Contains("ApiKey = mock-key") && saved.Contains("# preserve") && saved.Contains("Extra = stays"), "preserve unrelated keys");
        Reload();
        Check(!chkMemoryEnabled.Checked && chkVoiceEnabled.Checked && GetSelectedVoiceSteps() == 16, "voice and memory round trip");
        Check(interactionKey.Text == "T" && historyKey.Text == "H" && range.Value == 1.4m && promptCount.Value == 4, "input and memory round trip");
        cmbProvider.SelectedIndex = 6;
        TestConnectionAsync().GetAwaiter().GetResult();
        Check(lblTestStatus.Text.Contains("Fixture"), "offline test button");
        Check(SaveConfig() && !File.ReadAllText(configPath).Contains("mock-key"), "provider change does not reuse the old key");
        string log = Path.Combine(gameDirectory, "BepInEx", "LogOutput.log");
        File.WriteAllText(log, """
            [Info] MITAAI_PLUGIN_LOADED version=0.6.3
            [Info] MITAAI_VOICE_READY
            [Info] MITAAI_SCENE name=Test Scene
            [Info] MITAAI_CONTEXT scene="Test Scene" room="k"
            [Info] MITAAI_AI_RESPONSE success=True durationMs=321
            [Info] MITAAI_VOICE_AUDIO_READY generationMs=456
            [Info] MITAAI_VOICE_PLAYING lipSync=bound
            [Info] MITAAI_AI_ERROR private-value
            """);
        var status = SessionStatus.Read(gameDirectory, DateTime.UtcNow.AddMinutes(-1));
        Check(status.Version == "0.6.3" && status.Room == "k" && status.Voice == "Ready", "fresh session log");
        Check(status.Response.Contains("321") && status.Audio == "456 ms" && status.Mouth == "bound", "timing and binding");
        Check(!status.Summary(false).Contains("Test Scene") && !status.Summary(false).Contains("private-value"), "redaction");
        Check(SessionStatus.Read(gameDirectory, DateTime.UtcNow.AddMinutes(1)).Version == "Unknown", "stale log");
        File.AppendAllText(log, "\n[Info] MITAAI_SCENE name=New Scene");
        Check(SessionStatus.Read(gameDirectory, DateTime.MinValue).Room == "Unknown", "room reset");
        Console.WriteLine($"PASS: {checks} offline launcher checks");
    }
}
