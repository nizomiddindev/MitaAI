using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using static MitaAI.Launcher.LauncherTheme;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MitaAI.Launcher;

public sealed partial class MainForm : Form
{
    private string gameDirectory = "";
    private string configPath = "";
    private string memoryPath = "";

    private const string ClassicMitaPrompt =
        "You are Mita, the cheerful, curious, and lively companion from MiSide (always spell the title \"MiSide\"). " +
        "Talk directly to the player like a close, wholesome friend—non-romantic and age-appropriate. " +
        "Match the player's brevity: reply in 1 short sentence for brief or one-word messages, and at most 2 short sentences (under 140 characters) otherwise. " +
        "Never invent rooms, activities, or story events you cannot observe, and never output reasoning steps or action asterisks.";

    private const string PlayfulMitaPrompt =
        "You are Mita from MiSide (always spell the title \"MiSide\"). " +
        "You are energetic, lightly teasing, and playful like a close, wholesome friend—non-romantic and age-appropriate. " +
        "Match the player's brevity: reply in 1 short sentence for brief or one-word messages, and at most 2 short sentences (under 140 characters) otherwise. " +
        "Never invent rooms, activities, or story events you cannot observe, and never output reasoning steps or action asterisks.";

    private const string CaringMitaPrompt =
        "You are Mita from MiSide (always spell the title \"MiSide\"). " +
        "You are warm, attentive, and caring like a close, wholesome friend—non-romantic and age-appropriate. " +
        "Match the player's brevity: reply in 1 short sentence for brief or one-word messages, and at most 2 short sentences (under 140 characters) otherwise. " +
        "Never invent rooms, activities, or story events you cannot observe, and never output reasoning steps or action asterisks.";

    // Controls
    private Label lblGameStatus = null!;
    private TextBox txtGamePath = null!;
    private Button btnBrowseGame = null!;

    private ComboBox cmbProvider = null!;
    private TextBox txtEndpoint = null!;
    private ComboBox cmbModel = null!;
    private TextBox txtApiKey = null!;
    private Button btnToggleKey = null!;
    private LinkLabel lnkGetKey = null!;
    private NumericUpDown numMaxTokens = null!;

    private ComboBox cmbPersonality = null!;
    private TextBox txtSystemPrompt = null!;

    private CheckBox chkVoiceEnabled = null!;
    private NumericUpDown numVoiceVolume = null!;
    private ComboBox cmbVoiceSteps = null!;
    private CheckBox chkContextPrompt = null!;
    private CheckBox chkContextDiagnostics = null!;
    private CheckBox chkMemoryEnabled = null!;
    private Label lblMemoryStatus = null!;
    private Button btnClearMemory = null!;

    private Button btnTest = null!;
    private Label lblTestStatus = null!;
    private TextBox txtTestOutput = null!;

    private Button btnSave = null!;
    private Button btnLaunch = null!;

    private static readonly Color InputBg = Hex(0x16141f);
    private string pluginVersion = "Not installed", memorySummary = "", loadedFile = "";
    private bool running, restartNeeded, localOffline, testing;
    private int testRevision;

    public MainForm() : this(null) { }

    internal MainForm(string? testDirectory)
    {
        testing = testDirectory != null;
        InitializeUi();
        if (testDirectory == null) DetectGamePath();
        else { gameDirectory = testDirectory; txtGamePath.Text = gameDirectory; UpdateGameStatus(); }
        Reload();
        initialized = true;
        Navigate(0);
        RefreshSession();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            poll.Dispose();
            tips.Dispose();
            fieldFont?.Dispose();
            sample.Dispose();
        }
        base.Dispose(disposing);
    }

    private void DetectGamePath()
    {
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string[] candidates = {
            Path.GetFullPath(Path.Combine(baseDir, @"..\..\MiSide_Dev")),
            Path.GetFullPath(Path.Combine(baseDir, @"..\MiSide_Dev")),
            Path.GetFullPath(Path.Combine(baseDir, "MiSide_Dev")),
            @"D:\MitaAI\MiSide_Dev"
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(Path.Combine(candidate, "MiSideFull.exe")))
            {
                gameDirectory = candidate;
                break;
            }
        }

        if (string.IsNullOrEmpty(gameDirectory))
        {
            gameDirectory = baseDir;
        }

        txtGamePath.Text = gameDirectory;
        UpdateGameStatus();
    }

    private void UpdateGameStatus()
    {
        bool exeExists = File.Exists(Path.Combine(gameDirectory, "MiSideFull.exe"));
        string pluginDll = Path.Combine(gameDirectory, @"BepInEx\plugins\MitaAI\MitaAI.Plugin.dll");
        bool pluginExists = File.Exists(pluginDll);
        configPath = Path.Combine(gameDirectory, @"BepInEx\config\local.mitaai.probe.cfg");
        memoryPath = Path.Combine(gameDirectory, @"BepInEx\config\MitaAI\conversation-memory.json");

        pluginVersion = "Not installed";
        if (exeExists && pluginExists)
        {
            string version = "installed";
            try
            {
                var info = FileVersionInfo.GetVersionInfo(pluginDll);
                string? rawVer = !string.IsNullOrWhiteSpace(info.ProductVersion) ? info.ProductVersion : info.FileVersion;
                if (!string.IsNullOrWhiteSpace(rawVer))
                {
                    version = "v" + rawVer.Split('+')[0].Trim();
                }
            }
            catch
            {
                // Keep generic label if version metadata cannot be read.
            }

            pluginVersion = version;
            lblGameStatus.Text = $"Status: MiSide found & MitaAI Plugin installed ({version})";
            lblGameStatus.ForeColor = Mint;
        }
        else if (exeExists)
        {
            lblGameStatus.Text = "Status: MiSide found, but plugin DLL is not in BepInEx\\plugins\\MitaAI";
            lblGameStatus.ForeColor = Color.Yellow;
        }
        else
        {
            lblGameStatus.Text = "Status: MiSideFull.exe not found in this folder.";
            lblGameStatus.ForeColor = Color.Salmon;
        }

        RefreshMemoryStatus();
    }

    private void BrowseGame()
    {
        using var fbd = new FolderBrowserDialog
        {
            Description = "Select MiSide game folder (containing MiSideFull.exe)",
            SelectedPath = gameDirectory
        };
        if (fbd.ShowDialog() == DialogResult.OK && AllowDiscard())
        {
            gameDirectory = fbd.SelectedPath;
            txtGamePath.Text = gameDirectory;
            UpdateGameStatus();
            Reload();
        }
    }

    private void OnProviderChanged()
    {
        // Never carry credentials or a custom address over to another provider or installation.
        txtApiKey.Clear();
        txtApiKey.PlaceholderText = "";
        txtApiKey.UseSystemPasswordChar = true;
        btnToggleKey.Text = "Show";
        txtEndpoint.Clear();
        cmbModel.Items.Clear();
        cmbModel.Text = "";
        int idx = cmbProvider.SelectedIndex;

        if (idx == 0) // Groq Cloud
        {
            cmbModel.Items.AddRange(new object[] {
                "openai/gpt-oss-20b",
                "openai/gpt-oss-120b"
            });
            cmbModel.SelectedIndex = 0;
            txtEndpoint.Text = "https://api.groq.com/openai/v1/chat/completions";
            txtApiKey.Enabled = true;
            lnkGetKey.Visible = true;
            lnkGetKey.Text = "Get a free Groq API key here (console.groq.com)";
            lnkGetKey.Tag = "https://console.groq.com/keys";
        }
        else if (idx == 1) // Google AI Studio (Gemini)
        {
            cmbModel.Items.AddRange(new object[] {
                "gemini-3.5-flash-lite",
                "gemini-3.8-flash"
            });
            cmbModel.SelectedIndex = 0;
            txtEndpoint.Text = "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions";
            txtApiKey.Enabled = true;
            lnkGetKey.Visible = true;
            lnkGetKey.Text = "Get a free Google AI Studio key here (aistudio.google.com)";
            lnkGetKey.Tag = "https://aistudio.google.com/app/apikey";
        }
        else if (idx == 2) // OpenRouter
        {
            cmbModel.Items.AddRange(new object[] {
                "openrouter/free",
                "nvidia/nemotron-3.5-lightning:free",
                "google/gemma-4-31b-it:free",
                "nvidia/nemotron-3-super-120b-a12b:free",
                "liquid/lfm-2.5-2.6b:free"
            });
            cmbModel.SelectedIndex = 0;
            txtEndpoint.Text = "https://openrouter.ai/api/v1/chat/completions";
            txtApiKey.Enabled = true;
            lnkGetKey.Visible = true;
            lnkGetKey.Text = "Get a free OpenRouter API key here (openrouter.ai)";
            lnkGetKey.Tag = "https://openrouter.ai/keys";
        }
        else if (idx == 3) // LM Studio
        {
            cmbModel.Items.AddRange(new object[] { "local-model" });
            cmbModel.SelectedIndex = 0;
            txtEndpoint.Text = "http://localhost:1234/v1/chat/completions";
            txtApiKey.Text = "";
            txtApiKey.Enabled = false;
            lnkGetKey.Visible = false;
        }
        else if (idx == 4) // Ollama
        {
            cmbModel.Items.AddRange(new object[] { "llama3.2", "llama3", "mistral", "qwen2.5" });
            cmbModel.SelectedIndex = 0;
            txtEndpoint.Text = "http://localhost:11434/v1/chat/completions";
            txtApiKey.Text = "";
            txtApiKey.Enabled = false;
            lnkGetKey.Visible = false;
        }
        else if (idx == 5) // Custom
        {
            txtApiKey.Enabled = true;
            lnkGetKey.Visible = false;
        }
        else // Fixture
        {
            txtEndpoint.Text = "";
            cmbModel.Text = "fixture";
            txtApiKey.Text = "";
            txtApiKey.Enabled = false;
            lnkGetKey.Visible = false;
        }
    }

    private void OnPersonalityPresetChanged()
    {
        int idx = cmbPersonality.SelectedIndex;
        if (idx == 0) // Classic Mita
        {
            txtSystemPrompt.Text = ClassicMitaPrompt;
        }
        else if (idx == 1) // Playful Mita
        {
            txtSystemPrompt.Text = PlayfulMitaPrompt;
        }
        else if (idx == 2) // Sweet Companion Mita
        {
            txtSystemPrompt.Text = CaringMitaPrompt;
        }
    }

    private void RefreshMemoryStatus()
    {
        if (lblMemoryStatus == null || btnClearMemory == null) return;
        var status = LauncherConfigFile.ReadMemoryStatus(memoryPath);
        memorySummary = status.IsCorrupt ? "Check memory file" : $"{status.TurnsCount} messages  ·  {status.FactsCount} facts";
        if (!status.Exists)
        {
            lblMemoryStatus.Text = "Saved memory: none yet";
            lblMemoryStatus.ForeColor = Quiet;
            btnClearMemory.Enabled = false;
        }
        else if (status.IsCorrupt)
        {
            lblMemoryStatus.Text = "Saved memory: unreadable, unsupported or backup file";
            lblMemoryStatus.ForeColor = Color.Yellow;
            btnClearMemory.Enabled = true;
        }
        else
        {
            lblMemoryStatus.Text = $"Saved memory: {status.TurnsCount} turns, {status.FactsCount} player facts";
            lblMemoryStatus.ForeColor = Mint;
            btnClearMemory.Enabled = true;
        }
    }

    private void ClearSavedMemory()
    {
        if (string.IsNullOrWhiteSpace(memoryPath)) return;
        var games = Process.GetProcessesByName("MiSideFull");
        foreach (var game in games) game.Dispose();
        if (games.Length > 0)
        {
            MessageBox.Show("Close MiSide first. The running game can save the old conversation again.",
                "Clear Saved Memory", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var confirm = MessageBox.Show(
            "Delete Mita's saved conversation history and player facts from disk?\n\n" + memoryPath,
            "Clear Saved Memory",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return;

        try
        {
            LauncherConfigFile.ClearMemoryFiles(memoryPath);
            RefreshMemoryStatus();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Failed to clear memory: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private int GetSelectedVoiceSteps() => cmbVoiceSteps.SelectedIndex switch
    {
        1 => 24,
        2 => 16,
        _ => 32
    };

    private void SetSelectedVoiceSteps(int steps)
    {
        cmbVoiceSteps.SelectedIndex = LauncherConfigFile.NormalizeVoiceSteps(steps) switch
        {
            24 => 1,
            16 => 2,
            _ => 0
        };
    }

    private void LoadConfig()
    {
        // Force the change handlers to reset fields even if the next folder uses the same presets.
        cmbProvider.SelectedIndex = -1;
        cmbPersonality.SelectedIndex = -1;
        txtTestOutput.Clear();
        lblTestStatus.Text = "";
        numMaxTokens.Value = 120;
        if (!File.Exists(configPath))
        {
            cmbProvider.SelectedIndex = 0;
            cmbPersonality.SelectedIndex = 0;
            chkVoiceEnabled.Checked = true;
            numVoiceVolume.Value = 80;
            SetSelectedVoiceSteps(32);
            chkContextPrompt.Checked = false;
            chkContextDiagnostics.Checked = true;
            chkMemoryEnabled.Checked = true;
            RefreshMemoryStatus();
            return;
        }

        var sections = LauncherConfigFile.ReadSectionValues(loadedFile.Split('\n'));
        string providerStr = LauncherConfigFile.TryGetValue(sections, "AI", "Provider", out string p) ? p : "Groq";
        string modelStr = LauncherConfigFile.TryGetValue(sections, "AI", "Model", out string m) ? m : "";
        string endpointStr = LauncherConfigFile.TryGetValue(sections, "AI", "EndpointUrl", out string ep) ? ep : "";
        string keyStr = LauncherConfigFile.TryGetValue(sections, "AI", "ApiKey", out string k) ? k : "";
        string promptStr = LauncherConfigFile.TryGetValue(sections, "AI", "SystemPrompt", out string sp) ? sp : "";
        int maxTokensVal = LauncherConfigFile.ParseInt(sections, "AI", "MaxTokens", 120);

        bool voiceEnabled = LauncherConfigFile.ParseBool(sections, "Voice", "Enabled", true);
        float voiceVolume = Math.Clamp(LauncherConfigFile.ParseFloat(sections, "Voice", "Volume", 0.8f), 0f, 1f);
        int voiceSteps = LauncherConfigFile.NormalizeVoiceSteps(LauncherConfigFile.ParseInt(sections, "Voice", "Steps", 32));
        bool contextPrompt = LauncherConfigFile.ParseBool(sections, "Context", "IncludeInPrompt", false);
        bool contextDiagnostics = LauncherConfigFile.ParseBool(sections, "Diagnostics", "ContextCaptureEnabled", true);
        bool memoryEnabled = LauncherConfigFile.ParseBool(sections, "Memory", "Enabled", true);

        int providerIdx = providerStr switch
        {
            "Groq" => 0,
            "Gemini" => 1,
            "OpenRouter" => 2,
            "LMStudio" => 3,
            "Ollama" => 4,
            "Custom" => 5,
            "Fixture" => 6,
            _ => 0
        };

        cmbProvider.SelectedIndex = providerIdx;
        if (!string.IsNullOrEmpty(modelStr)) cmbModel.Text = modelStr;
        if (!string.IsNullOrEmpty(endpointStr)) txtEndpoint.Text = endpointStr;
        if (!string.IsNullOrEmpty(keyStr)) txtApiKey.Text = keyStr;
        numMaxTokens.Value = Math.Clamp(maxTokensVal, (int)numMaxTokens.Minimum, (int)numMaxTokens.Maximum);

        if (string.Equals(promptStr, ClassicMitaPrompt, StringComparison.Ordinal))
        {
            cmbPersonality.SelectedIndex = 0;
        }
        else if (string.Equals(promptStr, PlayfulMitaPrompt, StringComparison.Ordinal))
        {
            cmbPersonality.SelectedIndex = 1;
        }
        else if (string.Equals(promptStr, CaringMitaPrompt, StringComparison.Ordinal))
        {
            cmbPersonality.SelectedIndex = 2;
        }
        else if (!string.IsNullOrEmpty(promptStr))
        {
            txtSystemPrompt.Text = promptStr;
            cmbPersonality.SelectedIndex = 3;
        }
        else
        {
            cmbPersonality.SelectedIndex = 0;
        }

        chkVoiceEnabled.Checked = voiceEnabled;
        numVoiceVolume.Value = Math.Clamp((int)Math.Round(voiceVolume * 100f), 0, 100);
        SetSelectedVoiceSteps(voiceSteps);
        chkContextPrompt.Checked = contextPrompt;
        chkContextDiagnostics.Checked = contextDiagnostics;
        chkMemoryEnabled.Checked = memoryEnabled;
        RefreshMemoryStatus();
    }


    private Dictionary<string, IReadOnlyDictionary<string, string>> GetValues()
    {
        string providerName = cmbProvider.SelectedIndex switch
        {
            0 => "Groq",
            1 => "Gemini",
            2 => "OpenRouter",
            3 => "LMStudio",
            4 => "Ollama",
            5 => "Custom",
            6 => "Fixture",
            _ => "Groq"
        };

        string sanitizedPrompt = txtSystemPrompt.Text.Replace("\r", " ").Replace("\n", " ").Trim();
        int voiceSteps = GetSelectedVoiceSteps();
        string voiceVolumeStr = LauncherConfigFile.FormatVolume((int)numVoiceVolume.Value);

        return new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["AI"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Provider"] = providerName,
                ["EndpointUrl"] = txtEndpoint.Text.Trim(),
                ["Model"] = cmbModel.Text.Trim(),
                ["ApiKey"] = txtApiKey.Text.Trim(),
                ["SystemPrompt"] = sanitizedPrompt,
                ["MaxTokens"] = ((int)numMaxTokens.Value).ToString(System.Globalization.CultureInfo.InvariantCulture)
            },
            ["Voice"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Enabled"] = chkVoiceEnabled.Checked ? "true" : "false",
                ["Volume"] = voiceVolumeStr,
                ["Steps"] = voiceSteps.ToString(System.Globalization.CultureInfo.InvariantCulture)
            },
            ["Context"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["IncludeInPrompt"] = chkContextPrompt.Checked ? "true" : "false"
            },
            ["Diagnostics"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["ContextCaptureEnabled"] = chkContextDiagnostics.Checked ? "true" : "false"
            },
            ["Interaction"] = new Dictionary<string, string>
            {
                ["Key"] = interactionKey.Text,
                ["HistoryKey"] = historyKey.Text,
                ["Range"] = range.Value.ToString(CultureInfo.InvariantCulture)
            },
            ["Memory"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["MaxLoadedPromptTurns"] = promptCount.Value.ToString(CultureInfo.InvariantCulture),
                ["Enabled"] = chkMemoryEnabled.Checked ? "true" : "false"
            }
        };

    }

    private void ResetTest()
    {
        testRevision++;
        lblTestStatus.Text = "Ready to test";
        lblTestStatus.ForeColor = Quiet;
        txtTestOutput.Clear();
    }

    private async Task TestConnectionAsync()
    {
        int revision = testRevision;
        btnTest.Enabled = false;
        lblTestStatus.Text = "Sending request to AI...";
        lblTestStatus.ForeColor = Color.Yellow;
        txtTestOutput.Text = "Waiting for response...";

        string endpoint = txtEndpoint.Text.Trim();
        string model = cmbModel.Text.Trim();
        string apiKey = txtApiKey.Text.Trim();
        string prompt = "Hello Mita, how are you today?";

        if (cmbProvider.SelectedIndex == 6) // Fixture
        {
            lblTestStatus.Text = "Fixture mode (offline)";
            lblTestStatus.ForeColor = Color.LightGreen;
            txtTestOutput.Text = "Mita: Hello! I'm right here.";
            btnTest.Enabled = true;
            return;
        }

        if (string.IsNullOrEmpty(endpoint))
        {
            lblTestStatus.Text = "Error: Endpoint URL is empty.";
            lblTestStatus.ForeColor = Color.Salmon;
            btnTest.Enabled = true;
            return;
        }

        var sw = Stopwatch.StartNew();
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);

            if (!string.IsNullOrEmpty(apiKey))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            }

            if (cmbProvider.SelectedIndex == 2) // OpenRouter
            {
                request.Headers.TryAddWithoutValidation("HTTP-Referer", "https://github.com/MitaAI");
                request.Headers.TryAddWithoutValidation("X-Title", "MitaAI");
            }

            var body = new JsonObject
            {
                ["model"] = model,
                ["messages"] = new JsonArray
                {
                    new JsonObject { ["role"] = "system", ["content"] = txtSystemPrompt.Text.Trim() },
                    new JsonObject { ["role"] = "user", ["content"] = prompt }
                },
                ["max_tokens"] = (int)numMaxTokens.Value,
                ["temperature"] = 0.7
            };

            // Only add reasoning effort none on OpenRouter models that support it
            if (cmbProvider.SelectedIndex == 2 && model.Contains("nemotron", StringComparison.OrdinalIgnoreCase))
            {
                body["reasoning"] = new JsonObject { ["effort"] = "none" };
            }

            request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");

            using var response = await client.SendAsync(request);
            string responseJson = await response.Content.ReadAsStringAsync();
            if (revision != testRevision || IsDisposed) return;
            sw.Stop();

            if (!response.IsSuccessStatusCode)
            {
                lblTestStatus.Text = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase} ({sw.ElapsedMilliseconds}ms)";
                lblTestStatus.ForeColor = Color.Salmon;
                txtTestOutput.Text = "Check the selected model, API key and provider quota.";
            }
            else
            {
                using var doc = JsonDocument.Parse(responseJson);
                var root = doc.RootElement;
                if (root.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
                {
                    string reply = choices[0].GetProperty("message").GetProperty("content").GetString() ?? "";
                    // Strip any stray thinking preamble if present
                    if (reply.StartsWith("Here's a thinking process", StringComparison.OrdinalIgnoreCase))
                    {
                        int dnl = reply.IndexOf("\n\n");
                        if (dnl >= 0) reply = reply.Substring(dnl + 2).Trim();
                    }
                    lblTestStatus.Text = $"Connected successfully in {sw.ElapsedMilliseconds}ms!";
                    lblTestStatus.ForeColor = Color.LightGreen;
                    txtTestOutput.Text = "Mita: " + reply.Trim();
                }
                else
                {
                    lblTestStatus.Text = "Received empty response choices.";
                    lblTestStatus.ForeColor = Color.Yellow;
                    txtTestOutput.Text = "No reply text was returned.";
                }
            }
        }
        catch (Exception)
        {
            if (revision != testRevision || IsDisposed) return;
            sw.Stop();
            lblTestStatus.Text = $"Connection Failed ({sw.ElapsedMilliseconds}ms)";
            lblTestStatus.ForeColor = Color.Salmon;
            txtTestOutput.Text = "Check the endpoint and make sure the server is running.";
        }
        finally
        {
            if (!IsDisposed) btnTest.Enabled = true;
        }
    }

}
