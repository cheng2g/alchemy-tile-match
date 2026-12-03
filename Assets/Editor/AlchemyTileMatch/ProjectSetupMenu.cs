using System;
using UnityEditor;
using UnityEngine;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>Menu tiện ích: dựng toàn bộ Giai đoạn 1, xóa save, mở thư mục save; và lối vào cho batchmode.</summary>
    public static class ProjectSetupMenu
    {
        /// <summary>Menu: tạo GameDatabase (nếu chưa có), dựng scene còn thiếu, cập nhật Build Settings.</summary>
        [MenuItem("Tools/Alchemy Tile Match/Setup All (Database + Scenes)", priority = 0)]
        private static void SetupAllFromMenu()
        {
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            RunSetup();
        }

        /// <summary>
        /// Lối vào cho dòng lệnh:
        /// Unity.exe -batchmode -quit -projectPath ... -executeMethod AlchemyTileMatch.EditorTools.ProjectSetupMenu.BatchSetup
        /// Ném exception (Unity thoát với mã lỗi) nếu dữ liệu hoặc scene có lỗi.
        /// </summary>
        public static void BatchSetup()
        {
            if (!RunSetup()) throw new Exception("[Setup] Có lỗi, xem log phía trên.");
        }

        /// <summary>
        /// Lối vào dòng lệnh cho Giai đoạn 2: ghi lại GameDatabase theo số liệu mới đã chốt (Recipe 5/6/7, thưởng 10 Gold,
        /// icon Booster), dựng lại scene Gameplay và cập nhật Build Settings.
        /// </summary>
        public static void BatchSetupPhase2()
        {
            GameDatabase database = GameDatabaseBuilder.CreateOrUpdate(true);
            bool databaseValid = GameDatabaseBuilder.ValidateAndLog(database);
            GameplaySceneBuilder.Build(SceneBuilder.GetScenePath(SceneNames.Gameplay));
            bool buildSettingsOk = SceneBuilder.UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            if (!databaseValid || !buildSettingsOk) throw new Exception("[Setup] Có lỗi, xem log phía trên.");
        }

        /// <summary>
        /// Lối vào dòng lệnh cho Giai đoạn 4: dựng lại MainMenu, Workshop (và Gameplay vì popup có thêm icon),
        /// tạo prefab ItemCell/RecipeRow nếu thiếu, cập nhật Build Settings. Không ghi đè GameDatabase.
        /// </summary>
        public static void BatchSetupPhase4()
        {
            GameDatabase database = GameDatabaseBuilder.CreateOrUpdate(false);
            bool databaseValid = GameDatabaseBuilder.ValidateAndLog(database);
            MetaSceneBuilder.BuildMainMenu(SceneBuilder.GetScenePath(SceneNames.MainMenu));
            MetaSceneBuilder.BuildWorkshop(SceneBuilder.GetScenePath(SceneNames.Workshop));
            GameplaySceneBuilder.Build(SceneBuilder.GetScenePath(SceneNames.Gameplay));
            bool buildSettingsOk = SceneBuilder.UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            if (!databaseValid || !buildSettingsOk) throw new Exception("[Setup] Có lỗi, xem log phía trên.");
        }

        /// <summary>
        /// Lối vào dòng lệnh cho Giai đoạn 5: ghi lại GameDatabase (thêm mô tả Booster), dựng lại Gameplay (thanh Booster,
        /// Reserve), Store (mua Booster), MainMenu, Workshop; cập nhật Build Settings.
        /// </summary>
        public static void BatchSetupPhase5()
        {
            if (!BoosterIconSlicer.Slice()) throw new Exception("[Setup] Không cắt được icon Booster.");
            GameDatabase database = GameDatabaseBuilder.CreateOrUpdate(true);
            bool databaseValid = GameDatabaseBuilder.ValidateAndLog(database);
            MetaSceneBuilder.BuildMainMenu(SceneBuilder.GetScenePath(SceneNames.MainMenu));
            MetaSceneBuilder.BuildWorkshop(SceneBuilder.GetScenePath(SceneNames.Workshop));
            MetaSceneBuilder.BuildStore(SceneBuilder.GetScenePath(SceneNames.Store));
            GameplaySceneBuilder.Build(SceneBuilder.GetScenePath(SceneNames.Gameplay));
            bool buildSettingsOk = SceneBuilder.UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            if (!databaseValid || !buildSettingsOk) throw new Exception("[Setup] Có lỗi, xem log phía trên.");
        }

        /// <summary>
        /// Lối vào dòng lệnh cho Giai đoạn 6: ghi lại GameDatabase (thêm thông số Life) và dựng lại cả 4 scene có UI.
        /// </summary>
        public static void BatchSetupPhase6()
        {
            ProceduralUiSprites.GenerateAll();
            UiArt.Configure();
            if (!BoosterIconSlicer.Slice()) throw new Exception("[Setup] Không cắt được icon Booster.");
            GameDatabase database = GameDatabaseBuilder.CreateOrUpdate(true);
            bool databaseValid = GameDatabaseBuilder.ValidateAndLog(database);
            MetaSceneBuilder.BuildBoot(SceneBuilder.GetScenePath(SceneNames.Boot));
            MetaSceneBuilder.BuildMainMenu(SceneBuilder.GetScenePath(SceneNames.MainMenu));
            MetaSceneBuilder.BuildWorkshop(SceneBuilder.GetScenePath(SceneNames.Workshop));
            MetaSceneBuilder.BuildStore(SceneBuilder.GetScenePath(SceneNames.Store));
            MetaSceneBuilder.BuildRanking(SceneBuilder.GetScenePath(SceneNames.Ranking));
            GameplaySceneBuilder.Build(SceneBuilder.GetScenePath(SceneNames.Gameplay), rebuildTilePrefab: true);
            bool buildSettingsOk = SceneBuilder.UpdateBuildSettings();
            ButtonFeedbackInstaller.InstallAll(); // phản hồi nhấn cho mọi Button (ANIMATION_SPEC 1.4)
            AssetDatabase.SaveAssets();
            if (!databaseValid || !buildSettingsOk) throw new Exception("[Setup] Có lỗi, xem log phía trên.");
        }

        /// <summary>Chạy các bước dựng; trả về true khi không có lỗi.</summary>
        private static bool RunSetup()
        {
            GameDatabase database = GameDatabaseBuilder.CreateOrUpdate(false);
            bool databaseValid = GameDatabaseBuilder.ValidateAndLog(database);
            SceneBuilder.BuildMissingScenes();
            bool buildSettingsOk = SceneBuilder.UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Setup] Xong. Dữ liệu: {(databaseValid ? "OK" : "CÓ LỖI")}, Build Settings: {(buildSettingsOk ? "OK" : "CÓ LỖI")}.");
            return databaseValid && buildSettingsOk;
        }

        /// <summary>Menu: xóa file save của người chơi trên máy này.</summary>
        [MenuItem("Tools/Alchemy Tile Match/Delete Save", priority = 40)]
        private static void DeleteSave()
        {
            var storage = new FileSaveStorage();
            if (!EditorUtility.DisplayDialog("Xóa save", $"Xóa file save tại:\n{storage.MainPath}?", "Xóa", "Hủy")) return;
            if (Application.isPlaying && GameServices.Save != null)
            {
                GameServices.Save.ResetToNewGame();
                return;
            }
            storage.Delete();
            Debug.Log($"[Save] Đã xóa {storage.MainPath}.");
        }

        /// <summary>Menu: mở thư mục chứa file save.</summary>
        [MenuItem("Tools/Alchemy Tile Match/Open Save Folder", priority = 41)]
        private static void OpenSaveFolder() => EditorUtility.RevealInFinder(new FileSaveStorage().MainPath);
    }
}
