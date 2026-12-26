using EPOOutline;
using Il2CppInterop.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MitaAI.Plugin;

// The owner is independent of the character hierarchy. Never edit an Outlinable
// belonging to a quest, prop, or native interaction.
internal sealed class InteractionOutline
{
    private GameObject? owner;
    private int boundId;
    private bool failed;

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
            outline.RenderStyle = RenderStyle.FrontBack;
            outline.DrawingMode = OutlinableDrawingMode.Normal;
            outline.FrontParameters.Enabled = true;
            outline.FrontParameters.Color = Color.white;
            outline.FrontParameters.DilateShift = 0.8f;
            outline.FrontParameters.BlurShift = 0.1f;
            outline.BackParameters.Enabled = false;
            var targets = outline.OutlineTargets;
            targets.Clear();
            foreach (var component in root.GetComponentsInChildren(Il2CppType.Of<SkinnedMeshRenderer>(), false))
            {
                var mesh = component.TryCast<SkinnedMeshRenderer>();
                if (mesh == null || !mesh.enabled || !mesh.gameObject.activeInHierarchy || mesh.sharedMesh == null) continue;
                int count = mesh.sharedMesh.subMeshCount;
                for (int index = 0; index < count; index++)
                    targets.Add(new OutlineTarget(mesh, index));
            }
            if (targets.Count == 0) throw new InvalidOperationException("No skinned targets");
            boundId = id;
            owner.SetActive(true);
            Plugin.Logger.LogInfo($"MITAAI_OUTLINE_BOUND id={id} submeshes={targets.Count}");
        }
        catch (Exception ex)
        {
            failed = true;
            Clear();
            Plugin.Logger.LogWarning("MITAAI_OUTLINE_UNAVAILABLE error=" + ex.GetType().Name);
        }
    }

    internal void Clear()
    {
        var previous = owner;
        owner = null;
        boundId = 0;
        try
        {
            if (previous != null)
            {
                previous.SetActive(false);
                Object.Destroy(previous);
            }
        }
        catch (Exception ex) { Plugin.Logger.LogWarning("MITAAI_OUTLINE_CLEANUP error=" + ex.GetType().Name); }
    }

    internal void ResetScene()
    {
        Clear();
        failed = false;
    }
}
