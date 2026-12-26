using System.Globalization;
using System.Text.Json;

namespace MitaAI.Launcher;

internal sealed record MemoryStatusInfo(bool Exists, int TurnsCount, int FactsCount, bool IsCorrupt);

/// <summary>
/// Section-aware BepInEx INI configuration helper and memory status inspector for the Launcher.
/// </summary>
internal static class LauncherConfigFile
{
    public static Dictionary<string, Dictionary<string, string>> ReadSectionValues(IEnumerable<string> lines)
    {
        var sections = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        string currentSection = "";

        foreach (string rawLine in lines)
        {
            string trimmed = rawLine.Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#") || trimmed.StartsWith(";"))
            {
                continue;
            }

            if (trimmed.StartsWith("[") && trimmed.EndsWith("]") && trimmed.Length >= 2)
            {
                currentSection = trimmed.Substring(1, trimmed.Length - 2).Trim();
                if (!sections.ContainsKey(currentSection))
                {
                    sections[currentSection] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                }
                continue;
            }

            int eqIdx = trimmed.IndexOf('=');
            if (eqIdx <= 0)
            {
                continue;
            }

            string key = trimmed.Substring(0, eqIdx).Trim();
            string value = trimmed.Substring(eqIdx + 1).Trim();
            if (!sections.TryGetValue(currentSection, out var map))
            {
                map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                sections[currentSection] = map;
            }
            map[key] = value;
        }

        return sections;
    }

    public static bool TryGetValue(
        IReadOnlyDictionary<string, Dictionary<string, string>> sections,
        string section,
        string key,
        out string value)
    {
        value = "";
        return sections.TryGetValue(section, out var map) && map.TryGetValue(key, out value!);
    }

    public static bool ParseBool(
        IReadOnlyDictionary<string, Dictionary<string, string>> sections,
        string section,
        string key,
        bool defaultValue)
    {
        return TryGetValue(sections, section, key, out string raw) && bool.TryParse(raw, out bool parsed)
            ? parsed
            : defaultValue;
    }

    public static int ParseInt(
        IReadOnlyDictionary<string, Dictionary<string, string>> sections,
        string section,
        string key,
        int defaultValue)
    {
        return TryGetValue(sections, section, key, out string raw) &&
               int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
            ? parsed
            : defaultValue;
    }

    public static float ParseFloat(
        IReadOnlyDictionary<string, Dictionary<string, string>> sections,
        string section,
        string key,
        float defaultValue)
    {
        return TryGetValue(sections, section, key, out string raw) &&
               float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) &&
               float.IsFinite(parsed)
            ? parsed
            : defaultValue;
    }

    public static int NormalizeVoiceSteps(int steps) => steps is 16 or 24 or 32 ? steps : 32;

    public static string FormatVolume(int percent)
    {
        float clamped = Math.Clamp(percent, 0, 100) / 100f;
        return clamped.ToString("0.##", CultureInfo.InvariantCulture);
    }

    public static List<string> UpdateIniLines(
        IReadOnlyList<string> existingLines,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> updatesBySection)
    {
        var remainingBySection = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        var managedKeys = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        var sectionOrder = new List<string>();
        foreach (var kvp in updatesBySection)
        {
            remainingBySection[kvp.Key] = new Dictionary<string, string>(kvp.Value, StringComparer.OrdinalIgnoreCase);
            managedKeys[kvp.Key] = new HashSet<string>(kvp.Value.Keys, StringComparer.OrdinalIgnoreCase);
            sectionOrder.Add(kvp.Key);
        }

        var output = new List<string>(existingLines.Count + 24);
        string currentSection = "";

        void FlushRemainingForCurrentSection()
        {
            if (string.IsNullOrEmpty(currentSection) ||
                !remainingBySection.TryGetValue(currentSection, out var remaining) ||
                remaining.Count == 0)
            {
                return;
            }

            // Insert before trailing blank lines so formatting between sections stays clean.
            int insertAt = output.Count;
            while (insertAt > 0 && string.IsNullOrWhiteSpace(output[insertAt - 1]))
            {
                insertAt--;
            }

            foreach (var pair in remaining)
            {
                output.Insert(insertAt++, $"{pair.Key} = {pair.Value}");
            }
            remaining.Clear();
        }

        foreach (string rawLine in existingLines)
        {
            string trimmed = rawLine.Trim();
            if (trimmed.StartsWith("[") && trimmed.EndsWith("]") && trimmed.Length >= 2)
            {
                FlushRemainingForCurrentSection();
                currentSection = trimmed.Substring(1, trimmed.Length - 2).Trim();
                output.Add(rawLine);
                continue;
            }

            if (!string.IsNullOrEmpty(currentSection) &&
                remainingBySection.TryGetValue(currentSection, out var sectionUpdates) &&
                !trimmed.StartsWith("#") &&
                !trimmed.StartsWith(";"))
            {
                int eqIdx = trimmed.IndexOf('=');
                if (eqIdx > 0)
                {
                    string key = trimmed.Substring(0, eqIdx).Trim();
                    if (sectionUpdates.TryGetValue(key, out string? newVal))
                    {
                        output.Add($"{key} = {newVal}");
                        sectionUpdates.Remove(key);
                        continue;
                    }
                    // A second copy (including in a repeated section) would override the saved value.
                    if (managedKeys[currentSection].Contains(key)) continue;
                }
            }

            output.Add(rawLine);
        }

        FlushRemainingForCurrentSection();

        foreach (string section in sectionOrder)
        {
            var remaining = remainingBySection[section];
            if (remaining.Count == 0)
            {
                continue;
            }

            if (output.Count > 0 && !string.IsNullOrWhiteSpace(output[^1]))
            {
                output.Add("");
            }

            output.Add($"[{section}]");
            foreach (var pair in remaining)
            {
                output.Add($"{pair.Key} = {pair.Value}");
            }
            remaining.Clear();
        }

        return output;
    }

    public static MemoryStatusInfo ReadMemoryStatus(string memoryFilePath)
    {
        if (string.IsNullOrWhiteSpace(memoryFilePath))
        {
            return new MemoryStatusInfo(false, 0, 0, false);
        }
        if (!File.Exists(memoryFilePath))
        {
            bool leftovers = File.Exists(memoryFilePath + ".tmp") || File.Exists(memoryFilePath + ".corrupt");
            return new MemoryStatusInfo(leftovers, 0, 0, leftovers);
        }

        try
        {
            using var stream = File.OpenRead(memoryFilePath);
            if (stream.Length > 1024 * 1024) return new MemoryStatusInfo(true, 0, 0, true);
            using var doc = JsonDocument.Parse(stream);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("schemaVersion", out var version) ||
                version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out int schema) || schema != 1 ||
                (root.TryGetProperty("turns", out var t) && t.ValueKind != JsonValueKind.Array) ||
                (root.TryGetProperty("playerFacts", out var f) && f.ValueKind != JsonValueKind.Array))
            {
                return new MemoryStatusInfo(true, 0, 0, true);
            }

            int turns = root.TryGetProperty("turns", out var turnsProp) && turnsProp.ValueKind == JsonValueKind.Array
                ? turnsProp.GetArrayLength()
                : 0;
            int facts = root.TryGetProperty("playerFacts", out var factsProp) && factsProp.ValueKind == JsonValueKind.Array
                ? factsProp.GetArrayLength()
                : 0;

            return new MemoryStatusInfo(true, turns, facts, false);
        }
        catch
        {
            return new MemoryStatusInfo(true, 0, 0, true);
        }
    }

    public static void ClearMemoryFiles(string memoryFilePath)
    {
        foreach (string candidate in new[] { memoryFilePath, memoryFilePath + ".tmp", memoryFilePath + ".corrupt" })
        {
            if (File.Exists(candidate))
            {
                File.Delete(candidate);
            }
        }
    }
}
