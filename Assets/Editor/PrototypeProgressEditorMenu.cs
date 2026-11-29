using UnityEditor;
using UnityEngine;

public static class PrototypeProgressEditorMenu
{
    [MenuItem("Tools/Alchemy Tile Match/Reset Prototype Progress")]
    private static void ResetProgress()
    {
        if (!EditorUtility.DisplayDialog("Reset prototype progress?",
                "This clears the local level progress and stored herb rewards for testing.",
                "Reset", "Cancel"))
            return;
        PrototypeProgressStore.ResetForEditorTesting();
        Debug.Log("Alchemy Tile Match: prototype progress reset. Restart Play Mode to load Level 1.");
    }
}
