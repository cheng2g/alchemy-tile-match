#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Bảng debug vẽ bằng IMGUI, chỉ có trong Editor và Development Build.
    /// Nút "DEBUG" ở góc phải trên mở bảng: đặt Level, Gold, Herb, Potion, Booster; mở khóa tất cả;
    /// chuyển scene; xóa save. Mọi thao tác đi qua PlayerProgress nên save được ghi ngay.
    /// </summary>
    public sealed class DebugPanel : MonoBehaviour
    {
        private const float ReferenceWidth = 1080f;

        private bool isOpen;
        private bool confirmReset;
        private ItemKind selectedKind = ItemKind.Herb;
        private Vector2 scroll;
        private GUIStyle labelStyle;
        private GUIStyle buttonStyle;
        private GUIStyle headerStyle;
        private GUIStyle boxStyle;
        private Texture2D backgroundTexture;

        private static readonly string[] KindLabels = { "Herb", "Potion", "Booster" };

        /// <summary>Vẽ nút mở bảng hoặc toàn bộ bảng debug mỗi frame GUI.</summary>
        private void OnGUI()
        {
            PlayerProgress progress = GameServices.Progress;
            if (progress == null) return;

            EnsureStyles();
            // Vẽ trong hệ tọa độ rộng 1080 rồi phóng theo màn hình thật để chữ đủ lớn trên điện thoại.
            float scale = Screen.width / ReferenceWidth;
            float virtualHeight = Screen.height / scale;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            if (!isOpen)
            {
                // Đặt ở cạnh phải giữa màn hình để không che thanh Gold/Settings và thanh điều hướng.
                if (GUI.Button(new Rect(ReferenceWidth - 150f, virtualHeight * 0.55f, 140f, 72f), "DEBUG", buttonStyle)) isOpen = true;
                GUI.matrix = previousMatrix;
                return;
            }

            GUILayout.BeginArea(new Rect(20f, 20f, ReferenceWidth - 40f, virtualHeight - 40f), boxStyle);
            DrawHeader();
            scroll = GUILayout.BeginScrollView(scroll);
            DrawSummary(progress);
            DrawLevelSection(progress);
            DrawGoldSection(progress);
            DrawItemSection(progress);
            DrawSceneSection();
            DrawFirebaseSection();
            DrawResetSection();
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            GUI.matrix = previousMatrix;
        }

        /// <summary>Tiêu đề và nút đóng.</summary>
        private void DrawHeader()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("BẢNG DEBUG", headerStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Đóng", buttonStyle, GUILayout.Width(180f))) { isOpen = false; confirmReset = false; }
            GUILayout.EndHorizontal();
        }

        /// <summary>Thông tin nhanh về tiến trình hiện tại.</summary>
        private void DrawSummary(PlayerProgress progress)
        {
            string level = progress.IsFinished
                ? $"Đã qua hết {progress.FinalLevel} level"
                : $"Level hiện tại: {progress.CurrentLevel}/{progress.FinalLevel}";
            GUILayout.Label($"{level}   ·   Gold: {progress.Gold}", labelStyle);
            if (GameServices.Save != null && !GameServices.Save.WritingEnabled)
                GUILayout.Label("CẢNH BÁO: Save đang TẮT vì thiếu GameDatabase.", labelStyle);
        }

        /// <summary>Đặt Level hiện tại và mở khóa tất cả.</summary>
        private void DrawLevelSection(PlayerProgress progress)
        {
            Section("Đặt Level hiện tại (các level trước coi như đã qua)");
            int columns = 5;
            for (int start = 1; start <= progress.FinalLevel; start += columns)
            {
                GUILayout.BeginHorizontal();
                for (int level = start; level < start + columns && level <= progress.FinalLevel; level++)
                {
                    string label = level == progress.CurrentLevel ? $"[{level}]" : level.ToString();
                    if (GUILayout.Button(label, buttonStyle)) progress.SetCurrentLevelForDebug(level);
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"Mở khóa tất cả (tới Level {progress.FinalLevel})", buttonStyle))
                progress.SetCurrentLevelForDebug(progress.FinalLevel);
            if (GUILayout.Button("Qua hết level", buttonStyle))
                progress.SetCurrentLevelForDebug(progress.FinalLevel + 1);
            GUILayout.EndHorizontal();
        }

        /// <summary>Cộng hoặc đặt lại Gold.</summary>
        private void DrawGoldSection(PlayerProgress progress)
        {
            Section("Gold");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+100", buttonStyle)) progress.AddGold(100);
            if (GUILayout.Button("+1000", buttonStyle)) progress.AddGold(1000);
            if (GUILayout.Button("= 0", buttonStyle)) progress.SetGoldForDebug(0);
            GUILayout.EndHorizontal();

            Section($"Life (đã lưu: {progress.Lives}/{progress.MaxLives})");
            GUILayout.BeginHorizontal();
            long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (GUILayout.Button("Life = 0", buttonStyle)) progress.SetLifeState(0, now);
            if (GUILayout.Button("Life - 1", buttonStyle)) progress.SetLifeState(progress.Lives - 1, progress.Lives >= progress.MaxLives ? now : progress.LifeRegenStartUtc);
            if (GUILayout.Button("Life đầy", buttonStyle)) progress.SetLifeState(progress.MaxLives, 0);
            GUILayout.EndHorizontal();
        }

        /// <summary>Danh sách Herb/Potion/Booster với nút +1, +10, = 0.</summary>
        private void DrawItemSection(PlayerProgress progress)
        {
            Section("Vật phẩm");
            selectedKind = (ItemKind)GUILayout.Toolbar((int)selectedKind, KindLabels, buttonStyle);

            GameDatabase database = GameServices.Database;
            IReadOnlyList<string> ids = database != null ? database.GetIds(selectedKind) : null;
            if (ids == null || ids.Count == 0)
            {
                GUILayout.Label("Không có dữ liệu.", labelStyle);
                return;
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"Tất cả {KindLabels[(int)selectedKind]} +10", buttonStyle))
                foreach (string id in ids) progress.AddItem(selectedKind, id, 10);
            if (GUILayout.Button("Tất cả = 0", buttonStyle))
                foreach (string id in ids) progress.SetItemCountForDebug(selectedKind, id, 0);
            GUILayout.EndHorizontal();

            foreach (string id in ids)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{database.GetDisplayName(selectedKind, id)}: {progress.GetCount(selectedKind, id)}",
                    labelStyle, GUILayout.Width(470f));
                if (GUILayout.Button("+1", buttonStyle)) progress.AddItem(selectedKind, id, 1);
                if (GUILayout.Button("+10", buttonStyle)) progress.AddItem(selectedKind, id, 10);
                if (GUILayout.Button("= 0", buttonStyle)) progress.SetItemCountForDebug(selectedKind, id, 0);
                GUILayout.EndHorizontal();
            }
        }

        /// <summary>Nút chuyển nhanh tới từng scene.</summary>
        private void DrawSceneSection()
        {
            Section("Chuyển scene");
            GUILayout.BeginHorizontal();
            foreach (string sceneName in SceneNames.All)
                if (GUILayout.Button(sceneName, buttonStyle)) GameServices.Scenes?.Load(sceneName);
            GUILayout.EndHorizontal();
        }

        /// <summary>Trạng thái Firebase và nút gửi lỗi thử lên Crashlytics.</summary>
        private void DrawFirebaseSection()
        {
            Section("Firebase");
            string state = !FirebaseServices.SdkInstalled ? "chưa cài SDK"
                : FirebaseServices.IsReady ? "đã sẵn sàng" : "chưa sẵn sàng (xem Console)";
            GUILayout.Label($"Firebase: {state}", labelStyle);
            if (GameServices.Online?.PlayerId != null) GUILayout.Label($"UID: {GameServices.Online.PlayerId}", labelStyle);
            // Ném lỗi ở frame sau (ngoài OnGUI) để không làm hỏng bố cục GUI.
            if (GUILayout.Button("Gửi lỗi thử (Crashlytics)", buttonStyle)) StartCoroutine(ThrowTestException());
        }

        private static System.Collections.IEnumerator ThrowTestException()
        {
            yield return null;
            throw new System.InvalidOperationException("[Crashlytics] Lỗi thử từ bảng DEBUG.");
        }

        /// <summary>Xóa save, cần bấm xác nhận lần hai.</summary>
        private void DrawResetSection()
        {
            Section("Save");
            if (!confirmReset)
            {
                if (GUILayout.Button("Xóa save", buttonStyle)) confirmReset = true;
                return;
            }

            GUILayout.Label("Xóa toàn bộ tiến trình? Không hoàn tác được.", labelStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Xóa", buttonStyle))
            {
                GameServices.Save?.ResetToNewGame();
                confirmReset = false;
            }
            if (GUILayout.Button("Hủy", buttonStyle)) confirmReset = false;
            GUILayout.EndHorizontal();
        }

        /// <summary>Tiêu đề một nhóm chức năng.</summary>
        private void Section(string title)
        {
            GUILayout.Space(18f);
            GUILayout.Label(title, headerStyle);
        }

        /// <summary>Tạo style chữ lớn một lần (GUI.skin chỉ dùng được trong OnGUI).</summary>
        private void EnsureStyles()
        {
            if (labelStyle != null) return;
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 30, wordWrap = true };
            headerStyle = new GUIStyle(GUI.skin.label) { fontSize = 32, fontStyle = FontStyle.Bold };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 30, fixedHeight = 72f };
            boxStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(20, 20, 20, 20) };
            backgroundTexture = new Texture2D(1, 1);
            backgroundTexture.SetPixel(0, 0, new Color(0.08f, 0.06f, 0.12f, 0.94f));
            backgroundTexture.Apply();
            boxStyle.normal.background = backgroundTexture;
        }

        /// <summary>Giải phóng texture nền tạo lúc runtime.</summary>
        private void OnDestroy()
        {
            if (backgroundTexture != null) Destroy(backgroundTexture);
        }
    }
}
#endif
