using System.Diagnostics;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;

namespace MitaAI.Launcher;

public sealed partial class MainForm
{
    private readonly SoundPlayer sample = new();
    private Dictionary<string, IReadOnlyDictionary<string, string>> initial = new();
    private bool AllowDiscard() => !dirty || MessageBox.Show(this, "Discard your unsaved edits?", "MitaAI",
        MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    private void Reload()
    {
        loading = true;
        try
        {
            loadedFile = File.Exists(configPath) ? File.ReadAllText(configPath) : "";
            LoadConfig();
            var values = LauncherConfigFile.ReadSectionValues(loadedFile.Split('\n'));
            void Bind(ComboBox field, string name, string fallback)
            {
                string key = LauncherConfigFile.TryGetValue(values, "Interaction", name, out string saved) ? saved : fallback;
                if (!field.Items.Contains(key)) field.Items.Add(key);
                field.SelectedItem = key;
            }
            Bind(interactionKey, "Key", "E");
            Bind(historyKey, "HistoryKey", "H");
            range.Value = (decimal)Math.Clamp(LauncherConfigFile.ParseFloat(values, "Interaction", "Range", 2), .8f, 3f);
            promptCount.Value = Math.Clamp(LauncherConfigFile.ParseInt(values, "Memory", "MaxLoadedPromptTurns", 6), 0, 6);
            ResetTest();
            initial = GetValues();
            dirty = false;
        }
        finally { loading = false; }
        if (initialized) RefreshSession();
    }

    private bool SaveConfig()
    {
        if (!dirty) return true;
        if (interactionKey.Text.Equals(historyKey.Text, StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(this, "Choose different keys for talking and history.", "Key conflict");
            Navigate(5);
            return false;
        }
        var values = GetValues();
        string temp = configPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            if ((File.Exists(configPath) ? File.ReadAllText(configPath) : "") != loadedFile)
            {
                if (MessageBox.Show(this, "The file changed outside the launcher. Reload it and discard these edits?",
                    "Settings changed", MessageBoxButtons.YesNo) == DialogResult.Yes) Reload();
                return false;
            }
            var edits = new Dictionary<string, IReadOnlyDictionary<string, string>>();
            foreach (var (section, fields) in values)
            {
                var changes = fields.Where(pair => loadedFile.Length == 0 || initial[section][pair.Key] != pair.Value ||
                    section == "AI" && values["AI"]["Provider"] != initial["AI"]["Provider"] &&
                    pair.Key is "Model" or "EndpointUrl" or "ApiKey").ToDictionary();
                if (changes.Count > 0) edits[section] = changes;
            }
            if (edits.Count > 0)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
                var lines = File.Exists(configPath) ? File.ReadAllLines(configPath) : Array.Empty<string>();
                var updated = LauncherConfigFile.UpdateIniLines(lines, edits);
                File.WriteAllLines(temp, updated, new UTF8Encoding(false));
                File.Move(temp, configPath, true);
                loadedFile = File.ReadAllText(configPath);
                if (running) restartNeeded = true;
            }
            initial = values;
            dirty = false;
            RefreshSession();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Could not save the configuration. Check folder permissions and try again.", "Save failed");
            return false;
        }
        finally { try { File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")]
    private static extern bool ShowWindowAsync(IntPtr hwnd, int command);

    private void LaunchGame()
    {
        if (testing) return;
        var games = Process.GetProcessesByName("MiSideFull");
        try
        {
            if (games.Length > 0)
            {
                var handle = games[0].MainWindowHandle;
                if (handle != IntPtr.Zero)
                {
                    WindowState = FormWindowState.Minimized;
                    if (IsIconic(handle)) ShowWindowAsync(handle, 9);
                    SetForegroundWindow(handle);
                }
                return;
            }
            if (!File.Exists(Path.Combine(gameDirectory, "MiSideFull.exe"))) { Navigate(5); return; }
            if (!SaveConfig()) return;
            Process.Start(new ProcessStartInfo(Path.Combine(gameDirectory, "MiSideFull.exe"))
            { WorkingDirectory = gameDirectory, UseShellExecute = true });
            WindowState = FormWindowState.Minimized;
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not open MiSide"); }
        finally { foreach (var game in games) game.Dispose(); }
    }

    private void PreviewSample()
    {
        int steps = GetSelectedVoiceSteps();
        var file = Path.Combine(gameDirectory, "..", "local", "voice", "step-comparison-long-2026-10-21",
            $"preview_f5_ru_gpu_steps{steps}_long_casual_r1.wav");
        if (!File.Exists(file)) { sampleStatus.Text = "No saved sample found for this setting."; return; }
        try
        {
            sample.SoundLocation = Path.GetFullPath(file);
            sample.Play();
            sampleStatus.Text = $"Recorded sample · {steps} steps";
        }
        catch (Exception) { sampleStatus.Text = "Sample playback unavailable."; }
    }
}
