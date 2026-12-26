using EPOOutline;
using Il2CppInterop.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MitaAI.Plugin;

// EPOOutline draws nothing for Mita's animated (skinned) meshes in this game, but it does
// outline ordinary meshes. Outline an invisible copy that is re-posed from her every frame.
// The copy is independent of the character hierarchy: her renderers, materials and any
// Outlinable owned by a quest, prop or native interaction are only read, never edited.
internal sealed class InteractionOutline
{
    private readonly List<PosedCopy> copies = new();
    private GameObject? owner;
    private Material? invisible;
    private int boundId;
    private bool failed;

    private sealed record PosedCopy(SkinnedMeshRenderer Source, Mesh Mesh, GameObject Copy);

    internal void Show(MitaPerson? mita)
    {
        try
        {
            if (failed) return;
            if (mita == null)
            {
                // Reacquire the current outfit/mesh set on the next hover.
                if (owner != null) Clear();
                return;
            }

            int id = mita.GetInstanceID();
            if (owner != null && id == boundId) return;
            Clear();
            var root = mita.animMita != null ? mita.animMita.gameObject : mita.gameObject;
            owner = new GameObject("MitaAI interaction outline");
            owner.SetActive(false);
            var outline = owner.AddComponent(Il2CppType.Of<Outlinable>()).TryCast<Outlinable>()!;
            outline.RenderStyle = RenderStyle.Single;
            outline.DrawingMode = OutlinableDrawingMode.Normal;
            outline.OutlineParameters.Enabled = true;
            outline.OutlineParameters.Color = Color.white;
            outline.OutlineParameters.DilateShift = 1f;
            outline.OutlineParameters.BlurShift = 0.5f;
            var targets = outline.OutlineTargets;
            targets.Clear();
            foreach (var component in root.GetComponentsInChildren(Il2CppType.Of<SkinnedMeshRenderer>(), false))
            {
                var source = component.TryCast<SkinnedMeshRenderer>();
                if (source == null || !source.enabled || !source.gameObject.activeInHierarchy || source.sharedMesh == null) continue;
                var renderer = AddCopy(source);
                int count = source.sharedMesh.subMeshCount;
                for (int index = 0; index < count; index++)
                    targets.Add(new OutlineTarget(renderer, index));
            }
            if (targets.Count == 0) throw new InvalidOperationException("No skinned targets");
            boundId = id;
            Pose();
            owner.SetActive(true);
            Plugin.Logger.LogInfo($"MITAAI_OUTLINE_BOUND id={id} submeshes={targets.Count} mode=posed-copy");
        }
        catch (Exception ex) { Fail(ex); }
    }

    // Call once her final pose for the frame is known. Does nothing unless the outline is showing.
    internal void Follow()
    {
        if (owner == null || failed) return;
        try { Pose(); }
        catch (Exception ex) { Fail(ex); }
    }

    private MeshRenderer AddCopy(SkinnedMeshRenderer source)
    {
        if (invisible == null)
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) throw new InvalidOperationException("No transparent shader");
            // Without a material Unity draws the copy in solid magenta. Alpha zero draws nothing.
            invisible = new Material(shader) { color = new Color(1, 1, 1, 0) };
        }
        var copy = new GameObject("MitaAI outline copy");
        copy.transform.parent = owner!.transform;
        var mesh = new Mesh();
        copies.Add(new PosedCopy(source, mesh, copy));
        copy.AddComponent(Il2CppType.Of<MeshFilter>()).TryCast<MeshFilter>()!.sharedMesh = mesh;
        var renderer = copy.AddComponent(Il2CppType.Of<MeshRenderer>()).TryCast<MeshRenderer>()!;
        int count = source.sharedMesh!.subMeshCount;
        var materials = new Material[count];
        for (int index = 0; index < count; index++) materials[index] = invisible;
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    private void Pose()
    {
        foreach (var item in copies)
        {
            bool shown = item.Source != null && item.Source.enabled && item.Source.gameObject.activeInHierarchy;
            if (item.Copy.activeSelf != shown) item.Copy.SetActive(shown);
            if (!shown) continue;
            item.Source!.BakeMesh(item.Mesh, true);
            var from = item.Source.transform;
            var to = item.Copy.transform;
            to.SetPositionAndRotation(from.position, from.rotation);
            to.localScale = from.lossyScale;
        }
    }

    private void Fail(Exception ex)
    {
        failed = true;
        Clear();
        Plugin.Logger.LogWarning("MITAAI_OUTLINE_UNAVAILABLE error=" + ex.GetType().Name);
    }

    internal void Clear()
    {
        var previous = owner;
        var material = invisible;
        owner = null;
        invisible = null;
        boundId = 0;
        try
        {
            if (previous != null)
            {
                previous.SetActive(false);
                Object.Destroy(previous);
            }
            // Meshes and materials created at runtime are not freed with their GameObject.
            foreach (var item in copies) Object.Destroy(item.Mesh);
            if (material != null) Object.Destroy(material);
        }
        catch (Exception ex) { Plugin.Logger.LogWarning("MITAAI_OUTLINE_CLEANUP error=" + ex.GetType().Name); }
        copies.Clear();
    }

    internal void ResetScene()
    {
        Clear();
        failed = false;
    }
}
