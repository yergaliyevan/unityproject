using System.Collections.Generic;
using System.IO;
using UnityEngine;

// everything that is saved between games
[System.Serializable]
public class SaveData
{
    public int day = 1;
    public int coins = 0;
    public float rating = 3f;          // 0 to 5 stars
    public int location = 0;           // 0 Green Bazaar, 1 Arbat, 2 Dostyk
    public int unlockedLocation = 0;   // best location bought so far
    public int patienceLevel = 0;      // "Comfy bench" upgrade
    public int tipsLevel = 0;          // "Pretty showcase" upgrade
    public List<string> unlockedFlowers = new List<string>();   // bought flowers, e.g. "Sunflower"
}

// saves the game to a JSON file (save.json in Application.persistentDataPath)
public static class SaveSystem
{
    private static SaveData data;

    public static SaveData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    private static string GetPath()
    {
        return Path.Combine(Application.persistentDataPath, "save.json");
    }

    public static bool HasSave()
    {
        return File.Exists(GetPath());
    }

    public static void Load()
    {
        if (HasSave())
        {
            string json = File.ReadAllText(GetPath());
            data = JsonUtility.FromJson<SaveData>(json);
        }
        else
        {
            data = new SaveData();
        }
    }

    public static void Save()
    {
        string json = JsonUtility.ToJson(Data, true);
        File.WriteAllText(GetPath(), json);
    }

    // "New Game": start again from day 1
    public static void ResetProgress()
    {
        data = new SaveData();
        Save();
    }
}
