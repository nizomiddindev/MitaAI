namespace MitaAI.Plugin;

public enum AIProvider
{
    Ollama,
    LMStudio,
    OpenRouter,
    Groq,
    Gemini,
    Custom,
    Fixture
}

public static class AIProviderDefaults
{
    public const string OllamaEndpoint = "http://localhost:11434/v1/chat/completions";
    public const string OllamaDefaultModel = "llama3.2";

    public const string LMStudioEndpoint = "http://localhost:1234/v1/chat/completions";
    public const string LMStudioDefaultModel = "local-model";

    public const string OpenRouterEndpoint = "https://openrouter.ai/api/v1/chat/completions";
    public const string OpenRouterDefaultModel = "openrouter/free";

    public const string GroqEndpoint = "https://api.groq.com/openai/v1/chat/completions";
    public const string GroqDefaultModel = "openai/gpt-oss-20b";

    public const string GeminiEndpoint = "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions";
    public const string GeminiDefaultModel = "gemini-3.5-flash-lite";

    public const string DefaultSystemPrompt =
        "You are Mita, the cheerful, curious, and lively companion from MiSide (always spell the title \"MiSide\"). " +
        "Talk directly to the player like a close, wholesome friend—non-romantic and age-appropriate. " +
        "Match the player's brevity: reply in 1 short sentence for brief or one-word messages, and at most 2 short sentences (under 140 characters) otherwise. " +
        "Never invent rooms, activities, or story events you cannot observe, and never output reasoning steps or action asterisks.";

    public const string PlayfulSystemPrompt =
        "You are Mita from MiSide (always spell the title \"MiSide\"). " +
        "You are energetic, lightly teasing, and playful like a close, wholesome friend—non-romantic and age-appropriate. " +
        "Match the player's brevity: reply in 1 short sentence for brief or one-word messages, and at most 2 short sentences (under 140 characters) otherwise. " +
        "Never invent rooms, activities, or story events you cannot observe, and never output reasoning steps or action asterisks.";

    public const string CaringSystemPrompt =
        "You are Mita from MiSide (always spell the title \"MiSide\"). " +
        "You are warm, attentive, and caring like a close, wholesome friend—non-romantic and age-appropriate. " +
        "Match the player's brevity: reply in 1 short sentence for brief or one-word messages, and at most 2 short sentences (under 140 characters) otherwise. " +
        "Never invent rooms, activities, or story events you cannot observe, and never output reasoning steps or action asterisks.";

    public static string GetEffectiveEndpoint(AIProvider provider, string? customEndpoint)
    {
        if (!string.IsNullOrWhiteSpace(customEndpoint))
            return customEndpoint.Trim();

        return provider switch
        {
            AIProvider.Ollama => OllamaEndpoint,
            AIProvider.LMStudio => LMStudioEndpoint,
            AIProvider.OpenRouter => OpenRouterEndpoint,
            AIProvider.Groq => GroqEndpoint,
            AIProvider.Gemini => GeminiEndpoint,
            _ => ""
        };
    }

    public static string GetEffectiveModel(AIProvider provider, string? customModel)
    {
        if (!string.IsNullOrWhiteSpace(customModel))
            return customModel.Trim();

        return provider switch
        {
            AIProvider.Ollama => OllamaDefaultModel,
            AIProvider.LMStudio => LMStudioDefaultModel,
            AIProvider.OpenRouter => OpenRouterDefaultModel,
            AIProvider.Groq => GroqDefaultModel,
            AIProvider.Gemini => GeminiDefaultModel,
            _ => "default"
        };
    }
}
