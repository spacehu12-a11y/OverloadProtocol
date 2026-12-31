using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

[Serializable]
public class RiskDiscoveryData
{
    public string[] discoveredAbilityIds = new string[0];
}

/// <summary>
/// 跨存档的能力发现记录。能力图鉴会读取这里的 id，只有遇到过的能力才显示名称、效果与获取途径。
/// </summary>
public static class RiskDiscoverySystem
{
    private static HashSet<string> cache;

    public static string FilePath
    {
        get { return Path.Combine(Application.persistentDataPath, "discoveries.json"); }
    }

    private static HashSet<string> LoadSet()
    {
        if (cache != null) return cache;
        cache = new HashSet<string>();

        try
        {
            if (File.Exists(FilePath))
            {
                string json = File.ReadAllText(FilePath, Encoding.UTF8);
                if (!string.IsNullOrWhiteSpace(json))
                {
                    RiskDiscoveryData data = JsonUtility.FromJson<RiskDiscoveryData>(json);
                    if (data != null && data.discoveredAbilityIds != null)
                    {
                        foreach (string id in data.discoveredAbilityIds)
                        {
                            if (!string.IsNullOrEmpty(id)) cache.Add(id);
                        }
                    }
                }
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[能力图鉴] 读取发现记录失败：" + exception.Message);
        }

        return cache;
    }

    public static bool IsDiscovered(string abilityId)
    {
        if (string.IsNullOrEmpty(abilityId)) return false;
        return LoadSet().Contains(abilityId);
    }

    public static bool Discover(string abilityId)
    {
        if (string.IsNullOrEmpty(abilityId)) return false;
        HashSet<string> set = LoadSet();
        if (!set.Add(abilityId)) return false;

        try
        {
            RiskDiscoveryData data = new RiskDiscoveryData();
            data.discoveredAbilityIds = new List<string>(set).ToArray();
            string json = JsonUtility.ToJson(data, true);
            string directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            string tempPath = FilePath + ".tmp";
            File.WriteAllText(tempPath, json, new UTF8Encoding(false));
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(tempPath, FilePath);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[能力图鉴] 写入发现记录失败：" + exception.Message);
        }

        return true;
    }

    public static void ResetForTests()
    {
        cache = null;
        try
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[能力图鉴] 清理发现记录失败：" + exception.Message);
        }
    }
}
