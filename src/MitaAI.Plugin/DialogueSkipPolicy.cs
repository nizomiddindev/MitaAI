namespace MitaAI.Plugin;

// The two apartment chapters use GameController.dialogueTextNow. Other chapters
// have additional dialogue drivers with their own input and progression rules.
internal sealed class DialogueSkipPolicy
{
    private int lastId;
    private float nextAllowed;

    internal static bool CanAdvance(bool paused, bool modBusy, bool cutscene, bool photoMode,
        bool minigame, bool loading, bool choosing)
        => !(paused || modBusy || cutscene || photoMode || minigame || loading || choosing);

    internal bool TryAdvance(Dialogue_3DText line, string scene, float now)
    {
        var clip = line.audioVoice;
        var source = clip != null && line.sounds != null ? line.sounds.audioSource : null;
        bool audioOwned = clip == null || (source != null && source.clip == clip && (!source.isPlaying || line.voicePlay));
        bool printed = line.stop;
        string? text = printed ? null : line.textPrint;
        if (!TryBegin(scene, line.GetInstanceID(), now, line.eventFinishOk,
            printed, line.indexChar, text, line.timeFinish, audioOwned)) return false;

        // Leave the last symbol to Dialogue_3DText.Update. Its own final-character
        // branch fires eventFinishPrint, then the normal completion and nextText path.
        if (!printed)
        {
            line.textPrintNow = text![..^1];
            line.indexChar = text.Length - 1;
            line.timePrint = 0f;
        }
        if (source != null && source.isPlaying) source.Stop();
        line.timeFinish = 0f;
        return true;
    }

    private bool TryBegin(string scene, int id, float now, bool finished,
        bool printed, int index, string? text, float remaining, bool audioOwned)
    {
        if (scene is not ("Scene 3 - WeTogether" or "Scene 4 - StartSecret")
            || finished || !audioOwned || id == 0 || id == lastId
            || !float.IsFinite(now) || now < nextAllowed
            || !float.IsFinite(remaining) || remaining < 0 || remaining > 30) return false;
        if (!printed && (string.IsNullOrEmpty(text) || index < 0 || index >= text.Length
            || char.IsSurrogate(text[^1]))) return false;
        lastId = id;
        nextAllowed = now + 0.45f;
        return true;
    }

    internal void Reset()
    {
        lastId = 0;
        nextAllowed = 0;
    }
}
