using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Chụp ảnh bố cục các scene (1080 × 1920) để so với Figma, không lưu thay đổi vào scene.
    /// Ảnh lưu ở Library/SceneSnapshots (không vào git). Dùng khi soát giao diện sau mỗi lần dựng lại scene.
    /// </summary>
    public static class SceneSnapshot
    {
        private const string OutputFolder = "Library/SceneSnapshots";

        [MenuItem("Tools/Alchemy Tile Match/Debug/Chụp ảnh các scene", priority = 90)]
        public static void CaptureAll()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(OutputFolder);
            Capture(SceneNames.Boot);
            Capture(SceneNames.MainMenu);
            Capture(SceneNames.Store);
            Capture(SceneNames.Workshop, "Brew", "WorkshopCanvas/InventoryPanel");
            Capture(SceneNames.Workshop, "Inventory", "WorkshopCanvas/BrewPanel", "WorkshopCanvas/InventoryPanel");
            Capture(SceneNames.Workshop, "Recipes", "WorkshopCanvas/InventoryPanel", "WorkshopCanvas/RecipesPopup");
            Capture(SceneNames.Workshop, "NewPotion", "WorkshopCanvas/InventoryPanel", "WorkshopCanvas/NewPotionPopup/Root");
            Capture(SceneNames.Gameplay);
            Capture(SceneNames.Gameplay, "Settings", null, "GameplayCanvas/SettingsPopup/PopupRoot");
            Capture(SceneNames.Gameplay, "Tutorial", null, "GameplayCanvas/TutorialPopup/Root");
            Capture(SceneNames.Gameplay, "Popup", null, "GameplayCanvas/Popup/PopupRoot");
            Capture(SceneNames.Gameplay, "Win", null, null, ShowSampleWin);
            Debug.Log($"[SceneSnapshot] Đã chụp vào {Path.GetFullPath(OutputFolder)}");
        }

        /// <summary>Mở scene, ẩn/hiện đối tượng theo đường dẫn, render Canvas qua camera ra PNG.</summary>
        private static void Capture(string sceneName, string suffix = null, string hide = null, string show = null,
            System.Action prepare = null)
        {
            EditorSceneManager.OpenScene(SceneBuilder.GetScenePath(sceneName), OpenSceneMode.Single);
            if (hide != null) GameObject.Find(hide)?.SetActive(false);
            if (show != null) FindIncludingInactive(show)?.SetActive(true);
            prepare?.Invoke();

            Camera camera = Object.FindFirstObjectByType<Camera>();
            var texture = new RenderTexture(1080, 1920, 24);
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 5f;
            }
            camera.targetTexture = texture;
            Canvas.ForceUpdateCanvases();
            camera.Render();

            RenderTexture.active = texture;
            var image = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
            string file = Path.Combine(OutputFolder, sceneName + (suffix != null ? "_" + suffix : "") + ".png");
            File.WriteAllBytes(file, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            texture.Release();
        }

        /// <summary>Popup Level Complete mẫu với 5 Herb ×3 (giống lúc thắng), không có lọ trang trí.</summary>
        private static void ShowSampleWin()
        {
            MessagePopup popup = Object.FindFirstObjectByType<MessagePopup>(FindObjectsInactive.Include);
            var database = Resources.Load<GameDatabase>(GameDatabase.ResourcePath);
            if (popup == null || database == null) return;
            var items = new System.Collections.Generic.List<MessagePopup.Item>();
            foreach (string id in new[] { "crystal_dew", "moon_mint", "dawn_flower", "vital_root", "ember_mushroom" })
            {
                HerbDefinition herb = database.GetHerb(id);
                items.Add(new MessagePopup.Item(herb?.icon, 3, herb?.displayName ?? id));
            }
            popup.Present("Level Complete", "Gold +10", null, null, items,
                new[] { new MessagePopup.ButtonSpec("Tiếp tục", null) }, null);
        }

        private static GameObject FindIncludingInactive(string path)
        {
            string[] parts = path.Split('/');
            GameObject rootObject = null;
            foreach (GameObject candidate in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (candidate.name == parts[0]) rootObject = candidate;
            if (rootObject == null) return null;
            Transform current = rootObject.transform;
            for (int i = 1; i < parts.Length && current != null; i++) current = current.Find(parts[i]);
            return current != null ? current.gameObject : null;
        }
    }
}
