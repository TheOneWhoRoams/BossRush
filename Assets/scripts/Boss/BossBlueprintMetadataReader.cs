using System;
using System.Collections.Generic;

public class BossBlueprintSummary
{
    private readonly string _fileName;
    private readonly string _blueprintName;
    private readonly BossArchetypeId _archetype;
    private readonly int _ruleCount;
    private readonly int _baseThreatCost;
    private readonly int _enrageThreatCost;
    private readonly bool _hasEnrage;

    public string FileName { get { return _fileName; } }
    public string BlueprintName { get { return _blueprintName; } }
    public BossArchetypeId Archetype { get { return _archetype; } }
    public int RuleCount { get { return _ruleCount; } }
    public int BaseThreatCost { get { return _baseThreatCost; } }
    public int EnrageThreatCost { get { return _enrageThreatCost; } }
    public bool HasEnrage { get { return _hasEnrage; } }

    public BossBlueprintSummary(
        string fileName,
        string blueprintName,
        BossArchetypeId archetype,
        int ruleCount,
        int baseThreatCost,
        int enrageThreatCost,
        bool hasEnrage)
    {
        _fileName = fileName;
        _blueprintName = blueprintName;
        _archetype = archetype;
        _ruleCount = ruleCount;
        _baseThreatCost = baseThreatCost;
        _enrageThreatCost = enrageThreatCost;
        _hasEnrage = hasEnrage;
    }
}

public static class BossBlueprintMetadataReader
{
    public static List<BossBlueprintSummary> ReadAllValidSummaries(BossBlueprintStorage storage)
    {
        List<BossBlueprintSummary> results = new List<BossBlueprintSummary>();
        if (storage == null)
        {
            return results;
        }

        List<string> fileNames = storage.GetSavedBlueprintFileNames();
        for (int i = 0; i < fileNames.Count; i++)
        {
            string fileName = fileNames[i];
            BossBlueprintData loaded;
            string errorMessage;
            bool ok = storage.TryLoadFromFile(fileName, out loaded, out errorMessage);
            if (ok == false || loaded == null)
            {
                continue;
            }

            BossBlueprintSummary summary = BuildSummary(fileName, loaded);
            if (summary != null)
            {
                results.Add(summary);
            }
        }

        SortByFileName(results);
        return results;
    }

    public static List<BossBlueprintSummary> ReadValidSummariesForArchetype(
        BossBlueprintStorage storage,
        BossArchetypeId archetype)
    {
        List<BossBlueprintSummary> all = ReadAllValidSummaries(storage);
        List<BossBlueprintSummary> filtered = new List<BossBlueprintSummary>();

        for (int i = 0; i < all.Count; i++)
        {
            BossBlueprintSummary item = all[i];
            if (item != null && item.Archetype == archetype)
            {
                filtered.Add(item);
            }
        }

        return filtered;
    }

    public static BossBlueprintSummary BuildSummary(string fileName, BossBlueprintData blueprint)
    {
        if (blueprint == null)
        {
            return null;
        }

        string safeFileName = fileName;
        if (string.IsNullOrWhiteSpace(safeFileName) == true)
        {
            safeFileName = "untitled" + BossBlueprintStorage.BlueprintExtension;
        }

        string displayName = blueprint.blueprintName;
        if (string.IsNullOrWhiteSpace(displayName) == true)
        {
            displayName = StripExtension(safeFileName);
        }

        int ruleCount = 0;
        if (blueprint.rules != null)
        {
            ruleCount = blueprint.rules.Count;
        }

        bool hasEnrage = blueprint.enrageHealthRatio > 0.001f;
        int baseThreat = blueprint.CalculateBaseThreatCost();
        int enrageThreat = blueprint.CalculateEnrageTotalThreatCost();

        return new BossBlueprintSummary(
            safeFileName,
            displayName,
            blueprint.bossArchetype,
            ruleCount,
            baseThreat,
            enrageThreat,
            hasEnrage
        );
    }

    private static string StripExtension(string fileName)
    {
        if (string.IsNullOrEmpty(fileName) == true)
        {
            return "Boss";
        }

        if (fileName.EndsWith(BossBlueprintStorage.BlueprintExtension, StringComparison.OrdinalIgnoreCase) == true)
        {
            return fileName.Substring(0, fileName.Length - BossBlueprintStorage.BlueprintExtension.Length);
        }

        return fileName;
    }

    private static void SortByFileName(List<BossBlueprintSummary> list)
    {
        for (int i = 1; i < list.Count; i++)
        {
            BossBlueprintSummary current = list[i];
            int j = i - 1;
            while (j >= 0 && string.Compare(current.FileName, list[j].FileName, StringComparison.OrdinalIgnoreCase) < 0)
            {
                list[j + 1] = list[j];
                j = j - 1;
            }
            list[j + 1] = current;
        }
    }
}
