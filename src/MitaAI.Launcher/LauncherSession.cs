using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;

namespace MitaAI.Launcher;

internal sealed class SessionStatus
{
    internal string Version = "Unknown", Voice = "Unknown", Scene = "Unknown", Room = "Unknown",
        Response = "No response yet", Audio = "Unknown", Mouth = "Unknown";

    internal static SessionStatus Read(string folder, DateTime started)
    {
        var status = new SessionStatus();
        string log = Path.Combine(folder, "BepInEx", "LogOutput.log");
        if (!File.Exists(log) || File.GetLastWriteTimeUtc(log) < started) return status;
        using var stream = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (stream.Length > 524288) stream.Seek(-524288, SeekOrigin.End);
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            int index = line.IndexOf("] MITAAI_", StringComparison.Ordinal);
            if (index < 0 || line.Length > 2048) continue;
            string record = line[(index + 9)..];
            string Value(string pattern)
            {
                var match = Regex.Match(record, pattern);
                return match.Success ? match.Groups[1].Value : "Unknown";
            }
            switch (record.Split(' ', 2)[0])
            {
                case "PLUGIN_LOADED":
                    status = new SessionStatus { Version = Value(@"version=([\d.]+)") };
                    if (record.Contains("voice=False")) status.Voice = "Disabled";
                    break;
                case "SCENE":
                    status.Scene = Value("name=(.{1,90})");
                    status.Room = "Unknown";
                    break;
                case "CONTEXT": status.Room = Value("room=\"([^\"]{1,100})\""); break;
                case "VOICE_READY": status.Voice = "Ready"; break;
                case "VOICE_STARTING": status.Voice = "Warming up"; break;
                case "VOICE_STOPPED": status.Voice = "Stopped"; break;
                case "AI_RESPONSE":
                    status.Response = (record.Contains("success=True") ? "Received" : "Failed") +
                        "  ·  " + Value(@"durationMs=(\d+)") + " ms";
                    break;
                case "VOICE_AUDIO_READY": status.Audio = Value(@"generationMs=(\d+)") + " ms"; break;
                case "VOICE_PLAYING": status.Mouth = Value(@"lipSync=([\w-]+)"); break;
            }
        }
        return status;
    }
    internal string Summary(bool includeLocation) =>
        $"Loaded plugin     {Version}\nVoice engine     {Voice}\nLast AI request     {Response}\nLast speech generation     {Audio}\nLast lip-sync binding     {Mouth}" +
        (includeLocation ? $"\nScene     {Scene}\nRoom code     {Room}" : "");
}

public sealed partial class MainForm
{
    private SessionStatus current = new();
    private void RefreshSession()
    {
        var games = testing ? Array.Empty<Process>() : Process.GetProcessesByName("MiSideFull");
        running = games.Length > 0;
        if (!running) restartNeeded = false;
        current = new();
        localOffline = false;
        try
        {
            foreach (var game in games)
            {
                if (string.Equals(game.MainModule?.FileName, Path.Combine(gameDirectory, "MiSideFull.exe"), StringComparison.OrdinalIgnoreCase))
                    current = SessionStatus.Read(gameDirectory, game.StartTime.ToUniversalTime());
            }
            if (cmbProvider.SelectedIndex is 3 or 4 && Uri.TryCreate(txtEndpoint.Text, UriKind.Absolute, out var uri) && uri.IsLoopback)
                localOffline = !IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(item => item.Port == uri.Port);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
        finally { foreach (var game in games) game.Dispose(); }

        session.Text = running ? current.Summary(true) : "Start MiSide to see live diagnostics.";
        RefreshMemoryStatus();
        if (running) btnClearMemory.Enabled = false;
        UpdateHome();
    }

    private void CopyReport()
    {
        try { Clipboard.SetText($"MitaAI · Game running {running}\n" + current.Summary(false)); }
        catch (System.Runtime.InteropServices.ExternalException) { MessageBox.Show(this, "Clipboard busy. Please retry."); }
    }
}
