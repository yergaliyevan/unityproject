using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Everything that is kept between sessions
[System.Serializable]
public class SaveData
{
    public int day = 1;
    public int coins = 0;
    public float rating = 3f;          // shop rating from 0 to 5 stars
    public int location = 0;           // where the shop is now: 0 = Green Bazaar, 1 = Arbat, 2 = Dostyk
    public int unlockedLocation = 0;   // best location bought so far (all up to it can be visited)
    public int patienceLevel = 0;      // "Comfy bench" upgrade
    public int tipsLevel = 0;          // "Pretty showcase" upgrade
    public List<string> unlockedFlowers = new(); // names of bought flowers, e.g. "Sunflower"
}

// Saves the game to a JSON file: <persistentDataPath>/save.json
public static class SaveSystem
{
    private static SaveData data;

    private static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

    public static bool HasSave => File.Exists(FilePath);

    public static SaveData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    public static void Load()
    {
        data = null;
        if (File.Exists(FilePath))
        {
            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Save file is broken, starting a new game: " + e.Message);
            }
        }

        if (data == null)
        {
            data = new SaveData();
            data.coins = PlayerPrefs.GetInt("coins", 0); // coins earned in the first prototype
        }
        data.unlockedLocation = Mathf.Max(data.unlockedLocation, data.location); // older saves
    }

    public static void Save()
    {
        File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
    }

    public static void ResetProgress()
    {
        data = new SaveData();
        PlayerPrefs.DeleteKey("coins");
        Save();
    }
}
