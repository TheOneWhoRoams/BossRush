using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public class BossBlueprintStorage
{
    public const string BlueprintExtension = ".bossrush";
    private const string BlueprintsFolderName = "BossRush";
    private const string FallbackFileName = "untitled_boss";

    public string GetBlueprintsDirectory()
    {
        string documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        if (string.IsNullOrWhiteSpace(documentsPath) == false)
        {
            return Path.Combine(documentsPath, BlueprintsFolderName);
        }

        return Path.Combine(Application.persistentDataPath, BlueprintsFolderName);
    }

    public string ToJson(BossBlueprintData blueprint)
    {
        if (blueprint == null)
        {
            return "{}";
        }

        return JsonUtility.ToJson(blueprint, true);
    }

    public bool TryFromJson(string json, out BossBlueprintData blueprint, out string errorMessage)
    {
        blueprint = null;
        errorMessage = "";

        if (string.IsNullOrWhiteSpace(json) == true)
        {
            errorMessage = "The clipboard is empty.";
            return false;
        }

        try
        {
            BossBlueprintData parsed = JsonUtility.FromJson<BossBlueprintData>(json);
            if (parsed == null)
            {
                errorMessage = "Could not read the boss code.";
                return false;
            }

            if (parsed.rules == null)
            {
                parsed.rules = new List<BossRuleData>();
            }

            blueprint = parsed;
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = "Invalid boss code: " + ex.Message;
            return false;
        }
    }

    public bool TrySaveToFile(BossBlueprintData blueprint, out string savedFilePath, out string errorMessage)
    {
        savedFilePath = "";
        errorMessage = "";

        if (blueprint == null)
        {
            errorMessage = "No boss blueprint to save.";
            return false;
        }

        try
        {
            string directoryPath = GetBlueprintsDirectory();
            if (Directory.Exists(directoryPath) == false)
            {
                Directory.CreateDirectory(directoryPath);
            }

            string safeBaseName = SanitizeFileName(blueprint.blueprintName);
            string fullFileName = safeBaseName + BlueprintExtension;
            string fullPath = Path.Combine(directoryPath, fullFileName);

            string jsonText = ToJson(blueprint);
            File.WriteAllText(fullPath, jsonText, Encoding.UTF8);

            savedFilePath = fullPath;
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = "Failed to save file: " + ex.Message;
            return false;
        }
    }

    public bool TryLoadFromFile(string fileNameOrName, out BossBlueprintData blueprint, out string errorMessage)
    {
        blueprint = null;
        errorMessage = "";

        if (string.IsNullOrWhiteSpace(fileNameOrName) == true)
        {
            errorMessage = "File name is empty.";
            return false;
        }

        try
        {
            string directoryPath = GetBlueprintsDirectory();
            string resolvedName = fileNameOrName.Trim();

            if (resolvedName.EndsWith(BlueprintExtension, StringComparison.OrdinalIgnoreCase) == false)
            {
                resolvedName = SanitizeFileName(resolvedName) + BlueprintExtension;
            }

            string fullPath = Path.Combine(directoryPath, resolvedName);
            if (File.Exists(fullPath) == false)
            {
                errorMessage = "File not found: " + fullPath;
                return false;
            }

            string jsonText = File.ReadAllText(fullPath, Encoding.UTF8);
            return TryFromJson(jsonText, out blueprint, out errorMessage);
        }
        catch (Exception ex)
        {
            errorMessage = "Failed to load file: " + ex.Message;
            return false;
        }
    }

    public List<string> GetSavedBlueprintFileNames()
    {
        List<string> fileNames = new List<string>();
        string directoryPath = GetBlueprintsDirectory();

        if (Directory.Exists(directoryPath) == false)
        {
            return fileNames;
        }

        string searchPattern = "*" + BlueprintExtension;
        string[] fullPaths = Directory.GetFiles(directoryPath, searchPattern);

        for (int i = 0; i < fullPaths.Length; i++)
        {
            string fileName = Path.GetFileName(fullPaths[i]);
            if (string.IsNullOrEmpty(fileName) == false)
            {
                fileNames.Add(fileName);
            }
        }

        return fileNames;
    }

    public string SanitizeFileName(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName) == true)
        {
            return FallbackFileName;
        }

        string trimmed = rawName.Trim();
        char[] invalidChars = Path.GetInvalidFileNameChars();
        StringBuilder builder = new StringBuilder(trimmed.Length);

        for (int i = 0; i < trimmed.Length; i++)
        {
            char currentChar = trimmed[i];
            if (IsInvalidFileChar(currentChar, invalidChars) == true)
            {
                builder.Append('_');
            }
            else if (currentChar == ' ')
            {
                builder.Append('_');
            }
            else
            {
                builder.Append(currentChar);
            }
        }

        string sanitized = builder.ToString();
        if (string.IsNullOrEmpty(sanitized) == true)
        {
            return FallbackFileName;
        }

        return sanitized;
    }

    private bool IsInvalidFileChar(char candidate, char[] invalidChars)
    {
        for (int i = 0; i < invalidChars.Length; i++)
        {
            if (candidate == invalidChars[i])
            {
                return true;
            }
        }

        return false;
    }
}
