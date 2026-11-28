using System;
using UnityEngine;

public static class PrototypeProgressStore
{
    private const string SaveKey = "AlchemyTileMatch.Progress.v1";

#if UNITY_EDITOR
    public static void ResetForEditorTesting()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }
#endif

    public static PrototypeProgress Load()
    {
        string json = PlayerPrefs.GetString(SaveKey, string.Empty);
        if (string.IsNullOrEmpty(json)) return new PrototypeProgress();
        try { return new PrototypeProgress(JsonUtility.FromJson<PrototypeSaveData>(json)); }
        catch (Exception error)
        {
            Debug.LogWarning("GameplayPrototype: invalid progress save: " + error.Message);
            return new PrototypeProgress();
        }
    }

    public static void Save(PrototypeProgress progress)
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(progress.Snapshot()));
        PlayerPrefs.Save();
    }
}
