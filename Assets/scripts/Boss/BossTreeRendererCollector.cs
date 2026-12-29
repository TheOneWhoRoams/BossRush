using System.Collections.Generic;
using UnityEngine;

public static class BossTreeRendererCollector
{
    public static Renderer[] CollectCoreHaloRenderers(Transform corePivot)
    {
        if (corePivot == null)
        {
            return new Renderer[0];
        }

        List<Renderer> collected = new List<Renderer>(4);
        Renderer[] candidates = corePivot.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < candidates.Length; i++)
        {
            Renderer r = candidates[i];
            if (r == null)
            {
                continue;
            }

            if (r.gameObject.name.StartsWith("CoreCorruptionHalo") == true)
            {
                collected.Add(r);
            }
        }

        return collected.ToArray();
    }

    public static Renderer[] CollectAllCorruptionVeinRenderers(
        BossTreeRootGrowthRig rootGrowthRig,
        Transform trunkAnchor,
        Transform upperTrunkPivot)
    {
        List<Renderer> collected = new List<Renderer>(64);

        if (rootGrowthRig != null && rootGrowthRig.RootVeinRenderers != null)
        {
            Renderer[] rootVeins = rootGrowthRig.RootVeinRenderers;
            for (int i = 0; i < rootVeins.Length; i++)
            {
                if (rootVeins[i] != null)
                {
                    collected.Add(rootVeins[i]);
                }
            }
        }

        CollectCorruptionRenderersUnder(trunkAnchor, collected);
        CollectCorruptionRenderersUnder(upperTrunkPivot, collected);

        return collected.ToArray();
    }

    private static void CollectCorruptionRenderersUnder(Transform root, List<Renderer> destination)
    {
        if (root == null || destination == null)
        {
            return;
        }

        Renderer[] candidates = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < candidates.Length; i++)
        {
            Renderer r = candidates[i];
            if (r == null)
            {
                continue;
            }

            string objName = r.gameObject.name;
            bool isCorruptionPart = objName.StartsWith("CorruptionCrack_") == true
                || objName.StartsWith("CorruptionStreak_") == true
                || objName.StartsWith("CorruptionPod_") == true;
            if (isCorruptionPart == true)
            {
                destination.Add(r);
            }
        }
    }
}
