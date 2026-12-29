using UnityEngine;
using UnityEngine.Rendering;

public static class BossTreeRootGrowthSetup
{
    public static void CountHierarchyTargets(
        Transform[] all,
        out int growCount,
        out int offshootCount,
        out int veinCount)
    {
        growCount = 0;
        offshootCount = 0;
        veinCount = 0;

        for (int i = 0; i < all.Length; i++)
        {
            string n = all[i].name;
            if (n.StartsWith("Seg_") == true || n.StartsWith("Knuckle_") == true || n.StartsWith("Fork_") == true)
            {
                growCount = growCount + 1;
            }
            else if (IsEnrageTendrilName(n) == true)
            {
                offshootCount = offshootCount + 1;
            }
            else if (n.StartsWith("RootVein_") == true)
            {
                veinCount = veinCount + 1;
            }
        }
    }

    public static void PopulateTargets(
        Transform rootsRoot,
        Transform[] all,
        int rootSpeedBiasCount,
        Transform[] rootGrowSegments,
        Vector3[] rootGrowBaseScales,
        Vector3[] rootGrowBasePositions,
        bool[] rootGrowIsFork,
        Transform[] enrageOffshoots,
        Vector3[] enrageOffshootBaseScales,
        float[] enrageOffshootDistNorms,
        float[] enrageOffshootAttachFractions,
        int[] enrageOffshootParentIndices,
        int[] enrageOffshootGenerations,
        int[] enrageOffshootRootGroups,
        Renderer[] rootVeinRenderers)
    {
        Vector3 centerXZ = new Vector3(rootsRoot.position.x, 0f, rootsRoot.position.z);
        int gi = 0;
        int oi = 0;
        int vi = 0;

        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            string n = t.name;

            if (n.StartsWith("Seg_") == true || n.StartsWith("Knuckle_") == true || n.StartsWith("Fork_") == true)
            {
                rootGrowSegments[gi] = t;
                rootGrowBaseScales[gi] = t.localScale;
                rootGrowBasePositions[gi] = t.localPosition;
                rootGrowIsFork[gi] = n.StartsWith("Fork_");
                gi = gi + 1;
            }
            else if (IsEnrageTendrilName(n) == true)
            {
                enrageOffshoots[oi] = t;
                enrageOffshootBaseScales[oi] = t.localScale;

                Vector3 offXZ = new Vector3(t.position.x, 0f, t.position.z);
                enrageOffshootDistNorms[oi] = Mathf.Clamp01(Vector3.Distance(centerXZ, offXZ) / 26f);
                enrageOffshootParentIndices[oi] = -1;
                enrageOffshootAttachFractions[oi] = 0f;
                enrageOffshootRootGroups[oi] = ResolveRootGroupIndex(t.parent, rootsRoot, rootSpeedBiasCount);

                if (n.StartsWith("EnrageGen2_") == true)
                {
                    enrageOffshootGenerations[oi] = 2;
                    if (n.EndsWith("_1") == true)
                    {
                        enrageOffshootAttachFractions[oi] = 0.92f;
                    }
                    else
                    {
                        enrageOffshootAttachFractions[oi] = 0.52f;
                    }
                }
                else if (n.StartsWith("EnrageGen3_") == true)
                {
                    enrageOffshootGenerations[oi] = 3;
                    enrageOffshootAttachFractions[oi] = 0.80f;
                }
                else
                {
                    enrageOffshootGenerations[oi] = 1;
                }

                DisableTendrilShadows(t);
                t.localScale = Vector3.zero;
                t.gameObject.SetActive(false);
                oi = oi + 1;
            }
            else if (n.StartsWith("RootVein_") == true)
            {
                rootVeinRenderers[vi] = t.GetComponent<Renderer>();
                vi = vi + 1;
            }
        }
    }

    public static void LinkCreepingTendrilParents(
        Transform[] enrageOffshoots,
        int[] enrageOffshootGenerations,
        int[] enrageOffshootParentIndices)
    {
        if (enrageOffshoots == null)
        {
            return;
        }

        for (int i = 0; i < enrageOffshoots.Length; i++)
        {
            int gen = enrageOffshootGenerations[i];
            if (gen <= 1)
            {
                enrageOffshootParentIndices[i] = -1;
                continue;
            }

            Transform current = enrageOffshoots[i];
            if (current == null)
            {
                continue;
            }

            string targetParentName = BuildExpectedParentTendrilName(current.name, gen);
            if (string.IsNullOrEmpty(targetParentName) == true)
            {
                continue;
            }

            Transform sharedRoot = current.parent;
            for (int j = 0; j < enrageOffshoots.Length; j++)
            {
                Transform candidate = enrageOffshoots[j];
                if (candidate == null)
                {
                    continue;
                }

                if (candidate.parent == sharedRoot && candidate.name == targetParentName)
                {
                    enrageOffshootParentIndices[i] = j;
                    break;
                }
            }
        }
    }

    private static void DisableTendrilShadows(Transform tendrilRoot)
    {
        Renderer[] renderers = tendrilRoot.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].shadowCastingMode = ShadowCastingMode.Off;
                renderers[i].receiveShadows = false;
            }
        }
    }

    private static int ResolveRootGroupIndex(Transform rootParent, Transform rootsRoot, int rootSpeedBiasCount)
    {
        if (rootParent == null || rootsRoot == null)
        {
            return 0;
        }

        int idx = rootParent.GetSiblingIndex();
        if (idx < 0)
        {
            idx = 0;
        }

        return idx % rootSpeedBiasCount;
    }

    private static string BuildExpectedParentTendrilName(string childName, int generation)
    {
        if (generation == 2 && childName.StartsWith("EnrageGen2_") == true)
        {
            string suffix = childName.Substring("EnrageGen2_".Length);
            int underscore = suffix.IndexOf('_');
            if (underscore > 0)
            {
                string segPart = suffix.Substring(0, underscore);
                return "EnrageGen1_" + segPart;
            }
        }
        else if (generation == 3 && childName.StartsWith("EnrageGen3_") == true)
        {
            string suffix = childName.Substring("EnrageGen3_".Length);
            return "EnrageGen2_" + suffix;
        }

        return "";
    }

    private static bool IsEnrageTendrilName(string objectName)
    {
        if (objectName.StartsWith("EnrageGen1_") == true)
        {
            return true;
        }
        if (objectName.StartsWith("EnrageGen2_") == true)
        {
            return true;
        }
        if (objectName.StartsWith("EnrageGen3_") == true)
        {
            return true;
        }
        if (objectName.StartsWith("EnrageOffshoot_") == true)
        {
            return true;
        }
        return false;
    }
}
