using System;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// 10 个独立存档位的读写。存档位于 persistentDataPath/saves/slot_01.json ... slot_10.json。
/// </summary>
public static class RiskSaveSystem
{
    public const int SlotCount = 10;

    public static string SaveDirectory
    {
        get { return Path.Combine(Application.persistentDataPath, "saves"); }
    }

    public static string SlotPath(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= SlotCount)
        {
            return null;
        }

        return Path.Combine(SaveDirectory, $"slot_{slotIndex + 1:00}.json");
    }

    public static RiskDuelSaveData LoadSlot(int slotIndex)
    {
        string path = SlotPath(slotIndex);
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return null;
        }

        try
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            RiskDuelSaveData data = JsonUtility.FromJson<RiskDuelSaveData>(json);
            if (data == null)
            {
                return null;
            }

            data.slotIndex = slotIndex;
            return data;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[存档] 读取存档位 {slotIndex + 1} 失败：{exception.Message}");
            return null;
        }
    }

    public static bool SaveSlot(int slotIndex, RiskDuelSaveData data)
    {
        if (data == null)
        {
            return false;
        }

        string path = SlotPath(slotIndex);
        if (string.IsNullOrEmpty(path))
        {
            return false;
        }

        try
        {
            data.slotIndex = slotIndex;
            data.version = 5;
            data.savedAtUtc = DateTime.UtcNow.ToString("o");

            if (!Directory.Exists(SaveDirectory))
            {
                Directory.CreateDirectory(SaveDirectory);
            }

            string json = JsonUtility.ToJson(data, true);
            string tempPath = path + ".tmp";
            File.WriteAllText(tempPath, json, new UTF8Encoding(false));
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            File.Move(tempPath, path);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[存档] 写入存档位 {slotIndex + 1} 失败：{exception.Message}");
            return false;
        }
    }

    public static bool DeleteSlot(int slotIndex)
    {
        string path = SlotPath(slotIndex);
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return true;
        }

        try
        {
            File.Delete(path);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[存档] 删除存档位 {slotIndex + 1} 失败：{exception.Message}");
            return false;
        }
    }
}
