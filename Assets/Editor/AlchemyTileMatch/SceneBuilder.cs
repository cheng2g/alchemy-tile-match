using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Dựng 6 scene (Boot, MainMenu, Gameplay, Workshop, Store, Ranking) dạng placeholder và cập nhật Build Settings.
    /// Scene đã tồn tại sẽ được giữ nguyên, không ghi đè.
    /// </summary>
    public static class SceneBuilder
    {
        public const string SceneFolder = "Assets/Scenes";

        private static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);
        private static readonly Color CameraColor = new Color(0.16f, 0.11f, 0.24f);
        internal static readonly Color ButtonColor = new Color(0.47f, 0.30f, 0.66f);
        private static readonly Color TextColor = Color.white;

        /// <summary>Thông tin dựng một scene placeholder.</summary>
        private sealed class SceneSpec
        {
            public string Name;
            public string Title;
            public string BackgroundFile;
            public string[] Destinations;
        }

        private static readonly SceneSpec[] Specs =
        {
            new SceneSpec { Name = SceneNames.Boot, Title = "Alchemy Tile Match", BackgroundFile = "BG_Loading_Master", Destinations = new string[0] },
            new SceneSpec { Name = SceneNames.MainMenu, Title = "Main Menu", BackgroundFile = "BG_Home_Master",
                Destinations = new[] { SceneNames.Gameplay, SceneNames.Workshop, SceneNames.Store } },
            new SceneSpec { Name = SceneNames.Gameplay, Title = "Gameplay", BackgroundFile = "BG_Gameplay_Master",
                Destinations = new[] { SceneNames.MainMenu } },
            new SceneSpec { Name = SceneNames.Workshop, Title = "Workshop", BackgroundFile = null,
                Destinations = new[] { SceneNames.MainMenu, SceneNames.Store } },
            new SceneSpec { Name = SceneNames.Store, Title = "Store", BackgroundFile = null,
                Destinations = new[] { SceneNames.MainMenu, SceneNames.Workshop } },
            new SceneSpec { Name = SceneNames.Ranking, Title = "Ranking", BackgroundFile = null, Destinations = new string[0] }
        };

        /// <summary>Menu: dựng các scene còn thiếu và cập nhật Build Settings.</summary>
        [MenuItem("Tools/Alchemy Tile Match/Build Scenes", priority = 20)]
        private static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string previousScene = SceneManager.GetActiveScene().path;

            BuildMissingScenes();
            UpdateBuildSettings();

            if (!string.IsNullOrEmpty(previousScene) && File.Exists(previousScene))
                EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
        }

        /// <summary>Đường dẫn file scene theo tên.</summary>
        public static string GetScenePath(string sceneName) => $"{SceneFolder}/{sceneName}.unity";

        /// <summary>Dựng các scene chưa có file. Trả về số scene đã tạo.</summary>
        public static int BuildMissingScenes()
        {
            Directory.CreateDirectory(SceneFolder);
            int created = 0;
            foreach (SceneSpec spec in Specs)
            {
                string path = GetScenePath(spec.Name);
                if (File.Exists(path))
                {
                    Debug.Log($"[SceneBuilder] {path} đã có, giữ nguyên.");
                    continue;
                }
                BuildScene(spec, path);
                created++;
            }
            Debug.Log($"[SceneBuilder] Đã tạo {created} scene.");
            return created;
        }

        /// <summary>
        /// Build Settings: 6 scene (Boot đầu tiên) đều bật (scene prototype đã xóa 01/12/2026);
        /// bỏ các dòng trỏ tới file không tồn tại (ví dụ SampleScene). Trả về false nếu thiếu scene mới.
        /// </summary>
        public static bool UpdateBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            bool allPresent = true;
            foreach (string sceneName in SceneNames.All)
            {
                string path = GetScenePath(sceneName);
                if (!File.Exists(path))
                {
                    Debug.LogError($"[SceneBuilder] Thiếu {path}, chưa thêm được vào Build Settings.");
                    allPresent = false;
                    continue;
                }
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }

            foreach (EditorBuildSettingsScene old in EditorBuildSettings.scenes)
                if (!File.Exists(old.path))
                    Debug.Log($"[SceneBuilder] Bỏ khỏi Build Settings dòng trỏ tới file không tồn tại: {old.path}");

            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[SceneBuilder] Build Settings: " + string.Join(", ", scenes.ConvertAll(s => $"{Path.GetFileNameWithoutExtension(s.path)}{(s.enabled ? "" : " (tắt)")}")));
            return allPresent;
        }

        /// <summary>Tạo một scene placeholder và lưu ra file. Gameplay, MainMenu, Workshop dùng builder riêng.</summary>
        private static void BuildScene(SceneSpec spec, string path)
        {
            if (spec.Name == SceneNames.Gameplay)
            {
                GameplaySceneBuilder.Build(path);
                return;
            }
            if (spec.Name == SceneNames.MainMenu)
            {
                MetaSceneBuilder.BuildMainMenu(path);
                return;
            }
            if (spec.Name == SceneNames.Workshop)
            {
                MetaSceneBuilder.BuildWorkshop(path);
                return;
            }
            if (spec.Name == SceneNames.Store)
            {
                MetaSceneBuilder.BuildStore(path);
                return;
            }
            if (spec.Name == SceneNames.Ranking)
            {
                MetaSceneBuilder.BuildRanking(path);
                return;
            }
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            CreateEventSystem();
            RectTransform canvas = CreateCanvas(spec.Name + "Canvas");

            Sprite background = GameDatabaseBuilder.FindSprite(spec.BackgroundFile);
            if (background != null) CreateBackground(canvas, background);

            Text title = CreateText(canvas, "Title", spec.Title, 84, FontStyle.Bold);
            SetAnchored(title.rectTransform, new Vector2(0.5f, 0.82f), new Vector2(1000f, 160f));

            if (spec.Name == SceneNames.Boot)
            {
                Text loading = CreateText(canvas, "LoadingText", "Đang tải...", 48, FontStyle.Normal);
                SetAnchored(loading.rectTransform, new Vector2(0.5f, 0.2f), new Vector2(800f, 100f));
                new GameObject("Boot").AddComponent<BootController>();
            }
            else
            {
                Text status = CreateText(canvas, "StatusText", "", 48, FontStyle.Normal);
                SetAnchored(status.rectTransform, new Vector2(0.5f, 0.68f), new Vector2(1000f, 160f));
                var screen = canvas.gameObject.AddComponent<PlaceholderScreen>();
                screen.SetStatusText(status);

                Text note = CreateText(canvas, "PlaceholderNote", "Màn hình tạm (Giai đoạn 1)", 34, FontStyle.Italic);
                SetAnchored(note.rectTransform, new Vector2(0.5f, 0.08f), new Vector2(1000f, 80f));

                CreateNavigationButtons(canvas, spec.Destinations);
            }

            if (!EditorSceneManager.SaveScene(scene, path))
                Debug.LogError($"[SceneBuilder] Không lưu được {path}.");
            else
                Debug.Log($"[SceneBuilder] Đã tạo {path}.");
        }

        /// <summary>Camera 2D orthographic cho màn hình dọc 1080 × 1920 (100 pixel = 1 unit).</summary>
        internal static void CreateCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = ReferenceResolution.y / 200f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = CameraColor;
            go.transform.position = new Vector3(0f, 0f, -10f);
            go.AddComponent<AudioListener>();
        }

        /// <summary>EventSystem dùng Input System (project đang bật Input System only).</summary>
        internal static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        /// <summary>Canvas Screen Space Overlay, scale theo 1080 × 1920.</summary>
        internal static RectTransform CreateCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            // Expand: luôn thấy đủ khung 1080 × 1920, màn dài hơn (20:9) thì nới chiều cao, màn rộng hơn (máy tính bảng) thì nới chiều ngang.
            // Match 0.5 cũ làm màn 20:9 chỉ còn ~970 đơn vị ngang, cắt mép phải (04/12/2026, BlueStacks).
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            go.AddComponent<SafeAreaFitter>(); // né tai thỏ / thanh trạng thái (04/12/2026)
            return (RectTransform)go.transform;
        }

        /// <summary>Gắn SafeAreaFitter vào Canvas gốc của 6 scene đã có (không dựng lại scene). Chạy lại được, không gắn trùng.</summary>
        [MenuItem("Tools/Alchemy Tile Match/Install Safe Area", priority = 22)]
        public static void InstallSafeArea()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (string sceneName in new[] { SceneNames.Boot, SceneNames.MainMenu, SceneNames.Gameplay, SceneNames.Workshop, SceneNames.Store, SceneNames.Ranking })
            {
                Scene scene = EditorSceneManager.OpenScene(GetScenePath(sceneName), OpenSceneMode.Single);
                int added = 0;
                foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (!canvas.isRootCanvas || canvas.GetComponent<SafeAreaFitter>() != null) continue;
                    canvas.gameObject.AddComponent<SafeAreaFitter>();
                    added++;
                }
                if (added > 0) EditorSceneManager.SaveScene(scene);
                Debug.Log($"[SafeArea] {sceneName}: gắn {added} Canvas.");
            }
        }

        /// <summary>Ảnh nền phủ kín màn hình, giữ tỉ lệ ảnh.</summary>
        internal static void CreateBackground(RectTransform parent, Sprite sprite)
        {
            var go = new GameObject("Background", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            var fitter = go.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
        }

        /// <summary>Cột nút chuyển scene ở giữa màn hình.</summary>
        private static void CreateNavigationButtons(RectTransform parent, string[] destinations)
        {
            var group = new GameObject("NavigationButtons", typeof(RectTransform));
            group.transform.SetParent(parent, false);
            var rect = (RectTransform)group.transform;
            SetAnchored(rect, new Vector2(0.5f, 0.4f), new Vector2(640f, 700f));
            var layout = group.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 32f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Sprite buttonSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            foreach (string destination in destinations)
            {
                var buttonGo = new GameObject("Button_" + destination, typeof(RectTransform));
                buttonGo.transform.SetParent(group.transform, false);
                ((RectTransform)buttonGo.transform).sizeDelta = new Vector2(640f, 140f);
                var image = buttonGo.AddComponent<Image>();
                image.sprite = buttonSprite;
                image.type = Image.Type.Sliced;
                image.color = ButtonColor;
                buttonGo.AddComponent<Button>().targetGraphic = image;
                buttonGo.AddComponent<SceneNavigationButton>().TargetScene = destination;

                Text label = CreateText((RectTransform)buttonGo.transform, "Label", destination, 52, FontStyle.Bold);
                Stretch(label.rectTransform);
            }
        }

        /// <summary>Font theo Figma (Google Fonts, giấy phép OFL trong Assets/Fonts). Bản Bold/ExtraBold tách từ font biến thiên.</summary>
        internal const string FontBoldPath = "Assets/Fonts/Baloo2-Bold.ttf";
        internal const string FontExtraBoldPath = "Assets/Fonts/Baloo2-ExtraBold.ttf";
        internal const string FontPlayPath = "Assets/Fonts/Nunito-ExtraBold.ttf";

        /// <summary>Nạp font trong project; thiếu thì dùng font có sẵn của Unity.</summary>
        internal static Font LoadFont(string path)
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(path);
            return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        /// <summary>Tạo Text uGUI dùng font Baloo 2 Bold (Figma); thiếu font thì dùng font có sẵn của Unity.</summary>
        internal static Text CreateText(RectTransform parent, string name, string content, int size, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            Font figmaFont = AssetDatabase.LoadAssetAtPath<Font>(FontBoldPath);
            text.font = figmaFont != null ? figmaFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = size;
            // Font Figma đã là bản đậm: không để Unity làm đậm giả thêm lần nữa.
            text.fontStyle = figmaFont != null ? FontStyle.Normal : style;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = TextColor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            go.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.6f);
            return text;
        }

        /// <summary>Đặt phần tử tại một điểm neo (tỉ lệ màn hình) với kích thước cố định.</summary>
        internal static void SetAnchored(RectTransform rect, Vector2 anchor, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
        }

        /// <summary>Kéo phần tử phủ kín phần tử cha.</summary>
        internal static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
