// Only the native boundary is stubbed. Tests execute the production lease implementation.
namespace UnityEngine
{
    internal enum CursorLockMode { None, Locked, Confined }
    internal static class Cursor
    {
        internal static CursorLockMode lockState;
        internal static bool visible;
    }
    internal static class Time { internal static float timeScale = 1; }
    internal static class Application { internal static bool isFocused = true; }
    internal sealed class Scene
    {
        internal bool isValid = true;
        internal bool isLoaded = true;
        internal bool IsValid() => isValid;
    }
    internal sealed class GameObject
    {
        internal Scene scene = new();
        internal bool activeInHierarchy = true;
        internal bool activeSelf => activeInHierarchy;
        internal bool destroyed;
        internal Transform transform = new();
        internal MeshFilter? filter;
        internal MeshRenderer? renderer;
        internal SkinnedMeshRenderer[] meshes = [];
        internal EPOOutline.Outlinable? outline;
        internal static GameObject? lastOwner;
        internal GameObject() { }
        internal GameObject(string name) { if (name == "MitaAI interaction outline") lastOwner = this; }
        internal void SetActive(bool active) => activeInHierarchy = active;
        internal object AddComponent(Type type)
            => type == typeof(MeshFilter) ? filter = new() : type == typeof(MeshRenderer) ? renderer = new() { gameObject = this } : outline = new();
        internal SkinnedMeshRenderer[] GetComponentsInChildren(Type type, bool inactive) => meshes;
    }
    internal static class Object
    {
        internal static void Destroy(GameObject item) => item.destroyed = true;
        internal static void Destroy(Mesh item) => item.destroyed = true;
        internal static void Destroy(Material item) => item.destroyed = true;
    }
    internal sealed class Transform
    {
        internal Transform? parent;
        internal int position, rotation, lossyScale = 1, localScale;
        internal void SetPositionAndRotation(int place, int turn) { position = place; rotation = turn; }
    }
    internal sealed class Shader
    {
        internal static bool available = true;
        internal static Shader? Find(string name) => available ? new() : null;
    }
    internal sealed class Material
    {
        internal bool destroyed;
        internal Color color;
        internal Material(Shader shader) { }
    }
    internal sealed class MeshFilter { internal Mesh? sharedMesh; }
    internal sealed class MeshRenderer
    {
        internal GameObject gameObject = new();
        internal Material[] sharedMaterials = [];
        internal Rendering.ShadowCastingMode shadowCastingMode = Rendering.ShadowCastingMode.On;
        internal bool receiveShadows = true;
    }
    internal sealed class Animator { internal GameObject gameObject = new(); }
    internal readonly record struct Color(float r, float g, float b, float a)
    {
        internal static Color white => new(1, 1, 1, 1);
    }
    internal sealed class AnimationCurve { internal float Evaluate(float time) => 1f; }
    internal sealed class Mesh
    {
        internal int subMeshCount = 1;
        internal bool destroyed;
        internal int bakes;
        private readonly string[] shapeNames;
        internal Mesh(params string[] names) => shapeNames = names.Length > 0 ? names : new[] { "O", "Smile" };
        internal int blendShapeCount => shapeNames.Length;
        internal string GetBlendShapeName(int index) => shapeNames[index];
    }
    internal sealed class SkinnedMeshRenderer
    {
        private readonly Dictionary<int, float> weights = new();
        internal GameObject gameObject = new();
        internal Transform transform => gameObject.transform;
        internal bool enabled = true, bakeFails;
        internal Mesh? sharedMesh = new("O", "Smile");
        internal void BakeMesh(Mesh target, bool useScale)
        {
            if (bakeFails) throw new InvalidOperationException();
            target.bakes++;
        }
        internal float GetBlendShapeWeight(int index) => weights.TryGetValue(index, out float value) ? value : 0f;
        internal void SetBlendShapeWeight(int index, float value) => weights[index] = value;
    }
    internal sealed class AudioSource
    {
        internal GameObject gameObject = new();
        internal bool isPlaying;
        internal object? clip;
        internal void Stop() => isPlaying = false;
    }
}

namespace UnityEngine.Rendering
{
    internal enum ShadowCastingMode { Off, On }
}

internal sealed class DataValues_Sounds
{
    internal UnityEngine.AudioSource? audioSource;
}

internal sealed class Dialogue_3DText
{
    internal int id = 11;
    internal int GetInstanceID() => id;
    internal int indexChar = 1;
    internal string textPrint = "Hello";
    internal string textPrintNow = "H";
    internal bool eventFinishOk, stop, voicePlay;
    internal float timePrint = .05f, timeFinish = 1f;
    internal object? audioVoice;
    internal DataValues_Sounds? sounds;
}

internal sealed class MitaPerson
{
    internal int GetInstanceID() => GetHashCode();
    internal UnityEngine.Animator? animMita;
    internal UnityEngine.GameObject gameObject = new();
    internal UnityEngine.SkinnedMeshRenderer? meshHead;
}

namespace Il2CppInterop.Runtime
{
    internal static class Il2CppType
    {
        internal static Type Of<T>() => typeof(T);
        internal static T? TryCast<T>(this object obj) where T : class => obj as T;
    }
}

namespace EPOOutline
{
    internal enum RenderStyle { Single, FrontBack }
    internal enum OutlinableDrawingMode { Normal }
    internal sealed record OutlineTarget(UnityEngine.MeshRenderer Mesh, int Index);
    internal sealed class OutlineStyle
    {
        internal bool Enabled = true;
        internal UnityEngine.Color Color;
        internal float DilateShift, BlurShift;
    }
    internal sealed class Outlinable
    {
        internal RenderStyle RenderStyle;
        internal OutlinableDrawingMode DrawingMode;
        internal OutlineStyle OutlineParameters = new(), FrontParameters = new(), BackParameters = new();
        internal List<OutlineTarget> OutlineTargets = [];
    }
}

namespace MitaAI.Plugin
{
    internal static class Plugin
    {
        internal static class Logger
        {
            internal static void LogInfo(string message) { }
            internal static void LogWarning(string message) { }
        }
    }
}

internal sealed class Audio_BlendShapeVoice_Intensity
{
    internal int indexShape;
    internal float intensity = 1f;
    internal string nameBlendshape = "";
}

internal sealed class Audio_BlendShapeVoice
{
    internal UnityEngine.GameObject gameObject = new();
    internal bool enabled = true;
    internal float intensity = 1f;
    internal string nameShapeO = "O";
    internal UnityEngine.AudioSource? audioVoice;
    internal UnityEngine.AnimationCurve? animationMouth = new();
    internal Audio_BlendShapeVoice_Intensity?[]? shapesOffInSpeak = new[]
    {
        new Audio_BlendShapeVoice_Intensity { indexShape = 1, nameBlendshape = "Smile" }
    };
    internal UnityEngine.AnimationCurve? animationOffInSpeak = new();
    internal float intensityOff;
    internal float timeOffInSpeak;
    internal UnityEngine.SkinnedMeshRenderer? mesh;
    internal int shapeO;
    internal float timeAnimationFloat;
    internal float intensotyO;
    internal float randomMaxO = 80f;

    internal void SimulateNativeFrame(float spectrumSample = 0.25f)
    {
        if (!enabled || mesh == null) return;
        float dt = UnityEngine.Time.timeScale > 0f ? 0.016f * UnityEngine.Time.timeScale : 0f;
        if (intensotyO == 0f)
        {
            float w = mesh.GetBlendShapeWeight(shapeO);
            mesh.SetBlendShapeWeight(shapeO, w + (0f - w) * Math.Clamp(dt * 10f, 0f, 1f));
        }
        if (audioVoice!.isPlaying && spectrumSample > 0.01f)
        {
            timeOffInSpeak = 0.4f;
            timeAnimationFloat = (timeAnimationFloat + dt * 5f) % 1f;
            intensotyO = Math.Clamp(intensotyO + dt * 8f, 0f, 1f);
            float current = mesh.GetBlendShapeWeight(shapeO);
            float target = animationMouth!.Evaluate(timeAnimationFloat) * randomMaxO;
            mesh.SetBlendShapeWeight(shapeO, current + (target - current) * Math.Clamp(intensotyO, 0f, 1f));
        }
        else
        {
            timeAnimationFloat = Math.Min(1f, timeAnimationFloat + dt * 5f);
            intensotyO = Math.Max(0f, intensotyO - dt * 8f);
            float current = mesh.GetBlendShapeWeight(shapeO);
            float target = animationMouth!.Evaluate(timeAnimationFloat) * randomMaxO;
            mesh.SetBlendShapeWeight(shapeO, current + (target - current) * Math.Clamp(intensotyO, 0f, 1f));
        }
        if (timeOffInSpeak > 0f)
        {
            timeOffInSpeak = Math.Max(0f, timeOffInSpeak - dt);
            intensityOff = Math.Min(1f, intensityOff + dt * 2f);
        }
        else if (intensityOff > 0f)
        {
            intensityOff = Math.Max(0f, intensityOff - dt * 2f);
        }
    }
}

internal sealed class PlayerMove
{
    internal bool enabled = true;
    internal bool isActiveAndEnabled => enabled && gameObject.activeInHierarchy;
    internal UnityEngine.GameObject gameObject = new();
    internal bool animationLoopRun;
    internal bool animationFast;
    internal object? cameraOtherTarget;
    internal object? lookTarget;
    internal bool dontMove;
    internal bool stopMouseMove;
    internal int blockInteractive;
}
