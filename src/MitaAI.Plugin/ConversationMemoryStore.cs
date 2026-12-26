using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MitaAI.Plugin;

public sealed record MemoryFact(string Key, string Value);

public sealed record ConversationMemoryData(
    int SchemaVersion,
    string UpdatedAtUtc,
    IReadOnlyList<MemoryFact> PlayerFacts,
    IReadOnlyList<ChatTurn> Turns)
{
    public static ConversationMemoryData Empty { get; } = new(
        ConversationMemoryStore.CurrentSchemaVersion,
        "",
        Array.Empty<MemoryFact>(),
        Array.Empty<ChatTurn>());
}

/// <summary>
/// Persists bounded conversation history and validated player facts as atomic JSON on disk.
/// </summary>
public sealed class ConversationMemoryStore
{
    public const int CurrentSchemaVersion = 1;
    public const int MaxSavedTurns = 100;
    public const int MaxTurnContentLength = 1000;
    public const int MaxFacts = 12;
    public const int MaxFactKeyLength = 32;
    public const int MaxFactValueLength = 120;
    // 100 messages of 1,000 UTF-16 units even at six JSON bytes per unit fit comfortably.
    private const int MaxFileBytes = 1024 * 1024;

    private static readonly Regex SafeKeyRegex = new("^[a-z][a-z0-9_]{0,31}$", RegexOptions.CultureInvariant);
    private static readonly Regex EnglishNameIntroRegex = new(
        @"(?:^|[.!?]\s+|\b(?:hi|hello|hey),?\s+)(?:my\s+name\s+is|call\s+me)\s+([\p{L}][\p{L}\-]*(?:\s+[\p{L}][\p{L}\-]*)?)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex RussianNameIntroRegex = new(
        @"(?:^|[.!?]\s+|\b(?:привет|здравствуй|хай),?\s+)меня\s+зовут\s+([\p{L}][\p{L}\-]*(?:\s+[\p{L}][\p{L}\-]*)?)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex PlainNameRegex = new(@"^\p{L}[\p{L}\-]*(?: \p{L}[\p{L}\-]*)?$", RegexOptions.CultureInvariant);
    private static readonly HashSet<string> RejectedNameWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "not", "no", "what", "who", "a", "an", "the", "your", "my", "me", "here", "there", "mita",
        "не", "нет", "что", "кто", "как", "тут", "здесь", "мита",
        "later", "when", "back", "again", "tomorrow", "tonight", "now", "please", "maybe", "if", "at", "on"
    };
    private static readonly HashSet<string> NameBoundaries = new(StringComparer.OrdinalIgnoreCase)
    {
        "and", "but", "or", "from", "please", "for", "if", "и", "а", "но", "или", "из", "мне", "я"
    };

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = false };

    private readonly string filePath;
    private readonly Action<string>? logger;
    private readonly object sync = new();
    private readonly List<MemoryFact> facts = new();
    private bool loaded;
    private bool saveBlocked;

    public ConversationMemoryStore(string filePath, Action<string>? logger = null)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Memory file path cannot be empty.", nameof(filePath));
        }

        this.filePath = Path.GetFullPath(filePath);
        this.logger = logger;
    }

    public string FilePath => filePath;

    public IReadOnlyList<MemoryFact> Facts
    {
        get
        {
            lock (sync)
            {
                if (!loaded)
                {
                    LoadCore();
                }

                return facts.ToList();
            }
        }
    }

    public static string GetDefaultFilePath(string configDirectory)
    {
        if (string.IsNullOrWhiteSpace(configDirectory))
        {
            throw new ArgumentException("Config directory cannot be empty.", nameof(configDirectory));
        }

        return Path.Combine(configDirectory, "MitaAI", "conversation-memory.json");
    }

    public ConversationMemoryData Load()
    {
        lock (sync)
        {
            return LoadCore();
        }
    }

    public bool Save(IReadOnlyList<ChatTurn> sessionTurns, IReadOnlyList<MemoryFact> playerFacts)
    {
        lock (sync)
        {
            if (!loaded) LoadCore();
            if (saveBlocked) return false;
            var normalizedFacts = NormalizeFacts(playerFacts);
            facts.Clear();
            facts.AddRange(normalizedFacts);
            loaded = true;

            var normalizedTurns = NormalizeTurns(sessionTurns);
            return WriteToDiskCore(normalizedFacts, normalizedTurns);
        }
    }

    public bool RecordTurnAndSave(string userMessage, string assistantReply, IReadOnlyList<ChatTurn> currentSessionTurns)
    {
        lock (sync)
        {
            if (!loaded)
            {
                LoadCore();
            }

            if (TryExtractPlayerFact(userMessage, out var extracted))
            {
                UpsertFactCore(extracted);
            }

            IReadOnlyList<ChatTurn> sourceTurns = currentSessionTurns;
            if (sourceTurns.Count == 0 && (!string.IsNullOrWhiteSpace(userMessage) || !string.IsNullOrWhiteSpace(assistantReply)))
            {
                var fallback = new List<ChatTurn>(2);
                if (!string.IsNullOrWhiteSpace(userMessage)) fallback.Add(new ChatTurn("user", userMessage));
                if (!string.IsNullOrWhiteSpace(assistantReply)) fallback.Add(new ChatTurn("assistant", assistantReply));
                sourceTurns = fallback;
            }

            var normalizedTurns = NormalizeTurns(sourceTurns);
            return WriteToDiskCore(facts.ToList(), normalizedTurns);
        }
    }

    public void Clear()
    {
        lock (sync)
        {
            facts.Clear();
            loaded = true;
            saveBlocked = false;
            TryDeleteFile(filePath);
            TryDeleteFile(filePath + ".tmp");
            TryDeleteFile(filePath + ".corrupt");
        }
    }

    public static string FormatFactsJson(IReadOnlyList<MemoryFact>? playerFacts)
    {
        if (playerFacts == null || playerFacts.Count == 0)
        {
            return "";
        }

        var normalized = NormalizeFacts(playerFacts);
        if (normalized.Count == 0)
        {
            return "";
        }

        var array = new System.Text.Json.Nodes.JsonArray();
        foreach (var fact in normalized)
        {
            array.Add(new System.Text.Json.Nodes.JsonObject
            {
                ["key"] = fact.Key,
                ["value"] = fact.Value
            });
        }

        return array.ToJsonString(WriteOptions);
    }

    /// <summary>
    /// Small local models often miss the name inside the facts JSON. State it once in plain words as well.
    /// Only letters, a hyphen and one space are allowed because this text sits outside the data block.
    /// </summary>
    public static string FormatNameSentence(IReadOnlyList<MemoryFact>? playerFacts)
    {
        string? name = playerFacts == null ? null
            : NormalizeFacts(playerFacts).FirstOrDefault(fact => fact.Key == "player_name")?.Value;
        if (name == null || name.Length > 32 || !PlainNameRegex.IsMatch(name) || name.Split(' ').Any(RejectedNameWords.Contains))
        {
            return "";
        }

        return $"The player you are talking to is named {name}. You are Mita; the player is not Mita.";
    }

    public static bool TryExtractPlayerFact(string userMessage, out MemoryFact fact)
    {
        fact = default!;
        if (string.IsNullOrWhiteSpace(userMessage))
        {
            return false;
        }

        string trimmed = userMessage.Trim();
        if (TryMatchName(EnglishNameIntroRegex, trimmed, out string extracted) ||
            TryMatchName(RussianNameIntroRegex, trimmed, out extracted))
        {
            fact = new MemoryFact("player_name", extracted);
            return true;
        }

        return false;
    }

    private static bool TryMatchName(Regex regex, string input, out string extracted)
    {
        extracted = "";
        var match = regex.Match(input);
        if (!match.Success || match.Groups.Count < 2)
        {
            return false;
        }

        string candidate = NormalizeInlineText(match.Groups[1].Value, 33);
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return false;
        }

        string[] words = candidate.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0 || words.Length > 2)
        {
            return false;
        }

        if (words.Length == 2 && NameBoundaries.Contains(words[1]))
        {
            candidate = words[0];
        }
        if (candidate.Length > 32 || NameBoundaries.Contains(words[0]) ||
            candidate.Split(' ').Any(RejectedNameWords.Contains))
        {
            return false;
        }

        // Reject if immediately followed by digits, quotes, or JSON-like tokens in the source string.
        int endIdx = match.Groups[1].Index + match.Groups[1].Length;
        if (endIdx < input.Length)
        {
            char next = input[endIdx];
            if (char.IsDigit(next) || next is '"' or '\'' or '{' or '}' or '[' or ']' or '\\' or '<' or '>')
            {
                return false;
            }
        }

        extracted = candidate;
        return true;
    }

    private ConversationMemoryData LoadCore()
    {
        facts.Clear();
        loaded = true;
        saveBlocked = false;

        try
        {
            string raw;
            using (var stream = File.OpenRead(filePath))
            {
                if (stream.Length > MaxFileBytes) return BlockSaving("oversized");
                using var reader = new StreamReader(stream, new UTF8Encoding(false, true));
                raw = reader.ReadToEnd();
            }
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return RecoverCorrupt("invalid-root");
            }

            if (!root.TryGetProperty("schemaVersion", out var versionProp) ||
                versionProp.ValueKind != JsonValueKind.Number ||
                !versionProp.TryGetInt32(out int schemaVersion))
            {
                return RecoverCorrupt("invalid-schema");
            }
            if (schemaVersion != CurrentSchemaVersion) return BlockSaving("unsupported-schema");

            string updatedAtUtc = "";
            if (root.TryGetProperty("updatedAtUtc", out var updatedProp) && updatedProp.ValueKind == JsonValueKind.String)
            {
                updatedAtUtc = NormalizeInlineText(updatedProp.GetString() ?? "", 64);
            }

            var loadedFacts = new List<MemoryFact>();
            if (root.TryGetProperty("playerFacts", out var factsProp))
            {
                if (factsProp.ValueKind != JsonValueKind.Array)
                {
                    return RecoverCorrupt("invalid-facts-array");
                }

                foreach (var item in factsProp.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object) continue;
                    string key = item.TryGetProperty("key", out var kProp) && kProp.ValueKind == JsonValueKind.String
                        ? kProp.GetString() ?? ""
                        : "";
                    string val = item.TryGetProperty("value", out var vProp) && vProp.ValueKind == JsonValueKind.String
                        ? vProp.GetString() ?? ""
                        : "";
                    if (TryNormalizeFact(key, val, out var normalizedFact))
                    {
                        UpsertFactIntoList(loadedFacts, normalizedFact);
                    }
                }
            }

            var loadedTurns = new List<ChatTurn>();
            if (root.TryGetProperty("turns", out var turnsProp))
            {
                if (turnsProp.ValueKind != JsonValueKind.Array)
                {
                    return RecoverCorrupt("invalid-turns-array");
                }

                foreach (var item in turnsProp.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object) continue;
                    string role = item.TryGetProperty("role", out var rProp) && rProp.ValueKind == JsonValueKind.String
                        ? rProp.GetString() ?? ""
                        : "";
                    string content = item.TryGetProperty("content", out var cProp) && cProp.ValueKind == JsonValueKind.String
                        ? cProp.GetString() ?? ""
                        : "";
                    if (TryNormalizeTurn(role, content, out var normalizedTurn))
                    {
                        loadedTurns.Add(normalizedTurn);
                    }
                }
            }

            var cappedTurns = NormalizeTurns(loadedTurns);
            facts.AddRange(loadedFacts);
            return new ConversationMemoryData(CurrentSchemaVersion, updatedAtUtc, loadedFacts, cappedTurns);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return ConversationMemoryData.Empty;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return BlockSaving(ex.GetType().Name);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or InvalidOperationException or DecoderFallbackException)
        {
            return RecoverCorrupt(ex.GetType().Name);
        }
    }

    private ConversationMemoryData BlockSaving(string reason)
    {
        saveBlocked = true;
        logger?.Invoke($"MITAAI_MEMORY_SESSION_ONLY reason={reason}");
        return ConversationMemoryData.Empty;
    }

    private ConversationMemoryData RecoverCorrupt(string reason)
    {
        facts.Clear();
        try
        {
            File.Move(filePath, filePath + ".corrupt");
        }
        catch
        {
            return BlockSaving("backup-failed");
        }

        logger?.Invoke($"MITAAI_MEMORY_LOAD_RECOVERED reason={reason}");
        return ConversationMemoryData.Empty;
    }

    private bool WriteToDiskCore(IReadOnlyList<MemoryFact> playerFacts, IReadOnlyList<ChatTurn> turns)
    {
        if (saveBlocked) return false;
        string tempPath = filePath + ".tmp";
        try
        {
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var factsArray = new System.Text.Json.Nodes.JsonArray();
            foreach (var fact in playerFacts)
            {
                factsArray.Add(new System.Text.Json.Nodes.JsonObject
                {
                    ["key"] = fact.Key,
                    ["value"] = fact.Value
                });
            }

            var turnsArray = new System.Text.Json.Nodes.JsonArray();
            foreach (var turn in turns)
            {
                turnsArray.Add(new System.Text.Json.Nodes.JsonObject
                {
                    ["role"] = turn.Role,
                    ["content"] = turn.Content
                });
            }

            var root = new System.Text.Json.Nodes.JsonObject
            {
                ["schemaVersion"] = CurrentSchemaVersion,
                ["updatedAtUtc"] = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                ["playerFacts"] = factsArray,
                ["turns"] = turnsArray
            };

            File.WriteAllText(tempPath, root.ToJsonString(WriteOptions), Utf8NoBom);
            File.Move(tempPath, filePath, overwrite: true);
            return true;
        }
        catch (Exception ex)
        {
            TryDeleteFile(tempPath);
            logger?.Invoke($"MITAAI_MEMORY_SAVE_FAILED error={ex.GetType().Name}");
            return false;
        }
    }

    private void UpsertFactCore(MemoryFact fact)
    {
        if (TryNormalizeFact(fact.Key, fact.Value, out var normalized))
        {
            UpsertFactIntoList(facts, normalized);
        }
    }

    private static List<MemoryFact> NormalizeFacts(IReadOnlyList<MemoryFact> rawFacts)
    {
        var result = new List<MemoryFact>();
        foreach (var item in rawFacts)
        {
            if (TryNormalizeFact(item.Key, item.Value, out var normalized))
            {
                UpsertFactIntoList(result, normalized);
            }
        }
        return result;
    }

    private static void UpsertFactIntoList(List<MemoryFact> list, MemoryFact normalized)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Key, normalized.Key, StringComparison.Ordinal))
            {
                list[i] = normalized;
                return;
            }
        }

        list.Add(normalized);
        while (list.Count > MaxFacts)
        {
            list.RemoveAt(0);
        }
    }

    private static bool TryNormalizeFact(string? key, string? value, out MemoryFact fact)
    {
        fact = default!;
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        string cleanKey = key.Trim().ToLowerInvariant();
        if (cleanKey.Length > MaxFactKeyLength || !SafeKeyRegex.IsMatch(cleanKey))
        {
            return false;
        }

        string cleanVal = NormalizeInlineText(value, MaxFactValueLength);
        if (string.IsNullOrWhiteSpace(cleanVal))
        {
            return false;
        }

        fact = new MemoryFact(cleanKey, cleanVal);
        return true;
    }

    private static List<ChatTurn> NormalizeTurns(IReadOnlyList<ChatTurn> rawTurns)
    {
        var result = new List<ChatTurn>(Math.Min(rawTurns.Count, MaxSavedTurns));
        int start = Math.Max(0, rawTurns.Count - MaxSavedTurns);
        for (int i = start; i < rawTurns.Count; i++)
        {
            if (TryNormalizeTurn(rawTurns[i].Role, rawTurns[i].Content, out var normalized))
            {
                result.Add(normalized);
            }
        }

        while (result.Count > MaxSavedTurns)
        {
            result.RemoveAt(0);
        }

        return result;
    }

    private static bool TryNormalizeTurn(string? role, string? content, out ChatTurn turn)
    {
        turn = default!;
        if (string.IsNullOrWhiteSpace(role) || string.IsNullOrWhiteSpace(content))
        {
            return false;
        }

        string normalizedRole = role.Trim().ToLowerInvariant();
        if (normalizedRole is not ("user" or "assistant"))
        {
            return false;
        }

        string normalizedContent = NormalizeInlineText(content, MaxTurnContentLength);
        if (string.IsNullOrWhiteSpace(normalizedContent))
        {
            return false;
        }

        turn = new ChatTurn(normalizedRole, normalizedContent);
        return true;
    }

    private static string NormalizeInlineText(string raw, int maxChars)
    {
        var sb = new StringBuilder(Math.Min(raw.Length, maxChars));
        bool lastWasSpace = false;
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 < raw.Length && char.IsLowSurrogate(raw[i + 1]))
                {
                    if (sb.Length + 2 > maxChars) break;
                    sb.Append(c);
                    sb.Append(raw[i + 1]);
                    i++;
                    lastWasSpace = false;
                }
                continue;
            }
            if (char.IsLowSurrogate(c))
            {
                continue;
            }

            if (char.IsWhiteSpace(c) || char.IsControl(c))
            {
                if (sb.Length > 0 && !lastWasSpace)
                {
                    if (sb.Length + 1 > maxChars) break;
                    sb.Append(' ');
                    lastWasSpace = true;
                }
            }
            else
            {
                if (sb.Length + 1 > maxChars) break;
                sb.Append(c);
                lastWasSpace = false;
            }
        }

        return sb.ToString().Trim();
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Ignore cleanup failure.
        }
    }
}
