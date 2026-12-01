using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Gắn ButtonPressFeedback (docs/ANIMATION_SPEC.md mục 1.4) vào mọi Button trong các scene của Build Settings
    /// và các prefab UI (Assets/Prefabs/UI). Tile trên Board được bỏ qua. Chạy lại nhiều lần không sao (chỉ thêm khi thiếu).
    /// Nút tạo lúc chạy được gắn thêm ở runtime (AudioManager khi nạp scene, WorkshopController / MessagePopup khi Instantiate).
    /// </summary>
    public static class ButtonFeedbackInstaller
    {
        private const string PrefabFolder = "Assets/Prefabs/UI";

        [MenuItem("Tools/Alchemy Tile Match/Gắn phản hồi nhấn cho mọi Button", priority = 30)]
        private static void InstallFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string openScene = SceneManager.GetActiveScene().path;
            int added = InstallAll();
            if (!string.IsNullOrEmpty(openScene)) EditorSceneManager.OpenScene(openScene, OpenSceneMode.Single);
            EditorUtility.DisplayDialog("Phản hồi nhấn nút", $"Đã gắn ButtonPressFeedback cho {added} Button mới.", "OK");
        }

        /// <summary>Gắn cho mọi scene trong Build Settings và prefab UI; trả về số Button vừa được gắn.</summary>
        public static int InstallAll()
        {
            int added = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                int count = InstallIn(root);
                if (count > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
                added += count;
            }

            foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
            {
                if (!buildScene.enabled) continue;
                Scene scene = EditorSceneManager.OpenScene(buildScene.path, OpenSceneMode.Single);
                int count = 0;
                foreach (GameObject root in scene.GetRootGameObjects()) count += InstallIn(root);
                if (count > 0) EditorSceneManager.SaveScene(scene);
                added += count;
            }
            Debug.Log($"[GameFeel] Đã gắn ButtonPressFeedback cho {added} Button.");
            return added;
        }

        private static int InstallIn(GameObject root)
        {
            int count = 0;
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (!ButtonPressFeedback.ShouldAttach(button) || button.GetComponent<ButtonPressFeedback>() != null) continue;
                button.gameObject.AddComponent<ButtonPressFeedback>();
                count++;
            }
            return count;
        }
    }
}
