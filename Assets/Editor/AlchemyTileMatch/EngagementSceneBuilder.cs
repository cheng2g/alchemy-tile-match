using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static AlchemyTileMatch.EditorTools.FigmaUi;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Dựng màn Login Reward ("Login Reward / Layered UI") và Daily Tasks ("Daily Tasks / Editable UI") theo đúng toạ độ Figma
    /// (khung 941 × 1672) làm popup phủ lên màn Home, mở từ hai nút tắt "Điểm danh" và "Nhiệm vụ".
    /// Chữ tiếng Việt (người dùng chọn cho các màn mới); khung, thẻ, thanh là hình chữ nhật bo góc tô màu theo Figma,
    /// ảnh minh họa (khung bảng, icon phần thưởng, tranh vườn, đóa Hoa) xuất từ Figma vào Assets/Art/UI/Figma/Engagement.
    /// </summary>
    public static class EngagementSceneBuilder
    {
        private static readonly Color Gold = Hex("#f6b633");
        private static readonly Color GoldRim = Hex("#f8b733");
        private static readonly Color Parchment = Hex("#fff0c9");
        private static readonly Color CreamLight = Hex("#fff0cf");
        private static readonly Color Brown = Hex("#8d4d2e");
        private static readonly Color LoginBrown = Hex("#84482b");
        private static readonly Color Track = Hex("#edd9a8");
        private static readonly Color Green = Hex("#32c73d");
        private static readonly Color Orange = Hex("#db7e22");

        private static Color Hex(string hex) => GameplaySceneBuilder.Hex(hex);

        // ================= Bộ icon phần thưởng =================

        /// <summary>Tạo/cập nhật Assets/Resources/RewardIconSet.asset từ ảnh Figma đã xuất.</summary>
        public static RewardIconSet EnsureRewardIconSet()
        {
            const string path = "Assets/Resources/RewardIconSet.asset";
            var set = AssetDatabase.LoadAssetAtPath<RewardIconSet>(path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<RewardIconSet>();
                AssetDatabase.CreateAsset(set, path);
            }
            var boosters = new List<RewardIconSet.BoosterIcon>
            {
                new RewardIconSet.BoosterIcon { boosterId = BoosterIds.Undo, sprite = UiArt.Load(UiArt.RewardUndo) },
                new RewardIconSet.BoosterIcon { boosterId = BoosterIds.Shuffle, sprite = UiArt.Load(UiArt.RewardShuffle) },
                new RewardIconSet.BoosterIcon { boosterId = BoosterIds.Reserve, sprite = UiArt.Load(UiArt.RewardReserve) },
                new RewardIconSet.BoosterIcon { boosterId = BoosterIds.MagicMatch, sprite = UiArt.Load(UiArt.RewardMagicMatch) },
                new RewardIconSet.BoosterIcon { boosterId = BoosterIds.ExtraSlot, sprite = UiArt.Load(UiArt.RewardExtraSlot) }
            };
            // Thứ tự theo enum DailyTaskType: MatchTiles, CompleteLevels, UseBooster, PlayLevel, CraftPotion, SellPotion.
            // Chế Potion dùng icon chai Healing Potion, Bán Potion dùng đồng xu (chưa có icon riêng trong Figma).
            var taskIcons = new[]
            {
                UiArt.Load(UiArt.QuestTiles), UiArt.Load(UiArt.QuestBackpack), UiArt.Load(UiArt.RewardUndo), UiArt.Load(UiArt.QuestScroll),
                GameDatabaseBuilder.FindSprite("ICO_P01_HealingPotion"), UiArt.Load(UiArt.RewardCoin)
            };
            set.EditorSet(UiArt.Load(UiArt.RewardCoin), UiArt.Load(UiArt.DailyFlowerReward), boosters, taskIcons);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            return set;
        }

        // ================= Thành phần dùng chung =================

        /// <summary>Hình chữ nhật bo góc (bán kính theo px Figma) tô màu.</summary>
        private static Image Rounded(Transform parent, string name, float x, float y, float w, float h, float radius, Color color)
        {
            float r = Mathf.Min(radius, Mathf.Min(w, h) * 0.5f);
            float multiplier = ProceduralUiSprites.RoundRectCorner / (r * K);
            Image image = Sliced(parent, name, UiArt.Load(ProceduralUiSprites.RoundRect), x, y, w, h, multiplier);
            image.color = color;
            return image;
        }

        private static Text Txt(Transform parent, string name, string text, float size, Color color, float x, float y, float w, float h)
        {
            Text label = Label(parent, name, text, size, color, x, y, w, h);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return label;
        }

        /// <summary>Ảnh phủ kín khung kiểu "object-cover" (cắt phần thừa ở giữa), có thể bo góc.</summary>
        private static void Cover(Transform parent, string name, string texturePath, float x, float y, float w, float h, float radius)
        {
            RectTransform holder = Place(Rect(parent, name), x, y, w, h);
            if (radius > 0f)
            {
                Image mask = holder.gameObject.AddComponent<Image>();
                mask.sprite = UiArt.Load(ProceduralUiSprites.RoundRect);
                mask.type = Image.Type.Sliced;
                mask.pixelsPerUnitMultiplier = ProceduralUiSprites.RoundRectCorner / (Mathf.Min(radius, Mathf.Min(w, h) * 0.5f) * K);
                holder.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            }
            RectTransform imageRect = Rect(holder, "Image");
            SceneBuilder.Stretch(imageRect);
            var raw = imageRect.gameObject.AddComponent<RawImage>();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            raw.texture = texture;
            raw.raycastTarget = false;
            if (texture == null) return;
            float boxAspect = w / h, textureAspect = texture.width / (float)texture.height;
            raw.uvRect = textureAspect > boxAspect
                ? new Rect((1f - boxAspect / textureAspect) * 0.5f, 0f, boxAspect / textureAspect, 1f)
                : new Rect(0f, (1f - textureAspect / boxAspect) * 0.5f, 1f, textureAspect / boxAspect);
        }

        /// <summary>Ô phần thưởng: icon (theo khung object-contain) + (tuỳ chọn) bảng kem + chữ số lượng. Toạ độ tương đối với cha.</summary>
        private static RewardSlotView Slot(RectTransform parent, string name, float iconX, float iconY, float iconW, float iconH,
            float textX, float textY, float textW, float textH, float fontSize, Color textColor, float plateX = -1f, float plateY = 0f,
            float plateW = 0f, float plateH = 0f)
        {
            RectTransform rect = Rect(parent, name);
            SceneBuilder.Stretch(rect);
            var slot = rect.gameObject.AddComponent<RewardSlotView>();
            if (plateX >= 0f) Rounded(rect, "Plate", plateX, plateY, plateW, plateH, plateH * 0.5f, CreamLight);
            Image icon = Img(rect, "Icon", null, iconX, iconY, iconW, iconH);
            Text amount = Txt(rect, "Amount", "x1", fontSize, textColor, textX, textY, textW, textH);
            var serialized = new SerializedObject(slot);
            serialized.FindProperty("icon").objectReferenceValue = icon;
            serialized.FindProperty("amount").objectReferenceValue = amount;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return slot;
        }

        private static void SetArray<T>(SerializedObject serialized, string field, IList<T> items) where T : Object
        {
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null) { Debug.LogError($"[EngagementSceneBuilder] Thiếu trường '{field}'."); return; }
            property.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static Button HitButton(Transform parent, string name, float x, float y, float w, float h)
        {
            Image hit = Sliced(parent, name, null, x, y, w, h);
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            Button button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            return button;
        }

        /// <summary>Gốc popup: lớp phủ tối (chặn bấm xuống Home) + khung 941 × 1672 chứa nội dung, có animation mở/đóng.</summary>
        private static (RectTransform host, RectTransform root, RectTransform content) PopupShell(RectTransform canvas, string name, Color overlay)
        {
            RectTransform host = Rect(canvas, name);
            SceneBuilder.Stretch(host);
            RectTransform root = Rect(host, "Root");
            SceneBuilder.Stretch(root);
            root.gameObject.AddComponent<Image>().color = overlay;
            RectTransform content = Place(Rect(root, "Content"), 0f, 0f, 941f, 1672f);
            // Khung neo vào giữa màn hình: máy dài hơn 9:16 thì phần dư chia đều trên / dưới (neo mép trên làm popup bị cao, 08/12/2026).
            // Pivot giữa để hiệu ứng phóng to mở popup xuất phát từ chính giữa.
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 0.5f);
            content.anchoredPosition = Vector2.zero;
            GameplaySceneBuilder.AddPopupAnimator(root, content);
            return (host, root, content);
        }

        // ================= Login Reward =================

        /// <summary>Dựng popup Login Reward; openButton là nút tắt "Điểm danh" ở Home.</summary>
        public static LoginRewardPopup CreateLoginRewardPopup(RectTransform canvas, Button openButton)
        {
            Color overlay = new Color(0f, 0f, 0f, 0.6f); // lớp phủ đen như các popup khác (người dùng yêu cầu)
            (RectTransform host, RectTransform root, RectTransform content) = PopupShell(canvas, "LoginRewardPopup", overlay);
            var popup = host.gameObject.AddComponent<LoginRewardPopup>();

            Img(content, "Board", UiArt.Load(UiArt.LoginBoard), 42f, 188f, 857f, 1315f);
            Txt(content, "Title", "ĐIỂM DANH", 45f, CreamLight, 188f, 310f, 565f, 67f);
            Button close = IconButton(content, "CloseButton", UiArt.Load(UiArt.CloseButton), 776f, 261f, 100f, 100f);
            Txt(content, "Subtitle", "Đăng nhập mỗi ngày để nhận quà phép thuật!", 25f, LoginBrown, 152f, 421f, 640f, 50f);

            var cards = new LoginDayCardView[7];
            float[] columns = { 135f, 365f, 595f };
            for (int day = 1; day <= 6; day++)
            {
                int index = day - 1;
                float x = columns[index % 3], y = index < 3 ? 506f : 778f;
                cards[index] = BuildDayCard(content, day, x, y);
            }
            cards[6] = BuildDaySevenCard(content);

            // Nút NHẬN: viền vàng + nút xanh lá.
            Rounded(content, "ClaimRim", 246f, 1322f, 450f, 106f, 52f, Gold);
            Image claimImage = Rounded(content, "ClaimButton", 254f, 1330f, 434f, 90f, 45f, Hex("#56d91d"));
            claimImage.raycastTarget = true;
            Button claim = claimImage.gameObject.AddComponent<Button>();
            claim.targetGraphic = claimImage;
            ColorBlock colors = claim.colors;
            colors.disabledColor = new Color(0.62f, 0.7f, 0.58f, 1f);
            claim.colors = colors;
            Text claimLabel = Txt(content, "ClaimLabel", "NHẬN", 47f, CreamLight, 273f, 1346f, 396f, 58f);
            claimLabel.transform.SetParent(claimImage.transform, true); // nhãn đi theo nút

            var serialized = new SerializedObject(popup);
            serialized.FindProperty("root").objectReferenceValue = root.gameObject;
            serialized.FindProperty("openButton").objectReferenceValue = openButton;
            serialized.FindProperty("closeButton").objectReferenceValue = close;
            serialized.FindProperty("claimButton").objectReferenceValue = claim;
            serialized.FindProperty("claimLabel").objectReferenceValue = claimLabel;
            SetArray(serialized, "days", cards);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return popup;
        }

        /// <summary>Thẻ ngày 1–6 (213 × 244): viền vàng, nền xanh, tiêu đề, icon phần thưởng, bảng số lượng.</summary>
        private static LoginDayCardView BuildDayCard(RectTransform content, int day, float x, float y)
        {
            RectTransform card = Place(Rect(content, "Day" + day), x, y, 213f, 244f);
            var view = card.gameObject.AddComponent<LoginDayCardView>();
            Image glow = Rounded(card, "Glow", -12f, -12f, 237f, 268f, 32f, new Color(1f, 0.93f, 0.55f, 0.45f));
            RectTransform group = Rect(card, "Content");
            SceneBuilder.Stretch(group);
            var canvasGroup = group.gameObject.AddComponent<CanvasGroup>();
            Rounded(group, "Rim", 0f, 0f, 213f, 244f, 24f, Gold);
            Image enamel = Rounded(group, "Enamel", 6f, 6f, 201f, 232f, 19f, Hex("#13ad9e"));
            Image header = Rounded(group, "Header", 6f, 5f, 201f, 51f, 19f, Hex("#087b77"));
            Txt(group, "DayLabel", "NGÀY " + day, 25f, CreamLight, 12f, 12f, 189f, 39f);
            RewardSlotView slot = Slot(group, "Slot", 38f, 65f, 137f, 120f, 45f, 192f, 123f, 35f, 29f, LoginBrown, 43f, 190f, 127f, 39f);
            GameObject check = CheckBadge(card, "Check", 131f, 116f, 68f);

            var serialized = new SerializedObject(view);
            serialized.FindProperty("enamel").objectReferenceValue = enamel;
            serialized.FindProperty("header").objectReferenceValue = header;
            serialized.FindProperty("glow").objectReferenceValue = glow;
            serialized.FindProperty("content").objectReferenceValue = canvasGroup;
            serialized.FindProperty("checkBadge").objectReferenceValue = check;
            SetArray(serialized, "slots", new[] { slot });
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        /// <summary>Thẻ ngày 7 (677 × 236): nền xanh rộng, tiêu đề dạng bảng nổi phía trên, hai phần thưởng (Gold + Booster).</summary>
        private static LoginDayCardView BuildDaySevenCard(RectTransform content)
        {
            RectTransform card = Place(Rect(content, "Day7"), 132f, 1061f, 677f, 236f);
            var view = card.gameObject.AddComponent<LoginDayCardView>();
            Image glow = Rounded(card, "Glow", -12f, -12f, 701f, 260f, 34f, new Color(1f, 0.93f, 0.55f, 0.45f));
            RectTransform group = Rect(card, "Content");
            SceneBuilder.Stretch(group);
            var canvasGroup = group.gameObject.AddComponent<CanvasGroup>();
            Rounded(group, "Rim", 0f, 0f, 677f, 236f, 27f, Gold);
            Image enamel = Rounded(group, "Enamel", 7f, 7f, 663f, 222f, 21f, Hex("#13ad9e"));
            Image header = Rounded(group, "Plaque", 232f, -17f, 213f, 53f, 26f, Hex("#087b77"));
            Txt(group, "DayLabel", "NGÀY 7", 27f, CreamLight, 243f, -10f, 191f, 40f);
            RewardSlotView coin = Slot(group, "SlotA", 156f, 42f, 162f, 126f, 166f, 178f, 142f, 33f, 29f, LoginBrown, 162f, 177f, 150f, 36f);
            RewardSlotView booster = Slot(group, "SlotB", 385f, 40f, 139f, 126f, 398f, 176f, 116f, 33f, 29f, LoginBrown, 394f, 175f, 122f, 36f);
            GameObject check = CheckBadge(card, "Check", 300f, 150f, 76f);

            var serialized = new SerializedObject(view);
            serialized.FindProperty("enamel").objectReferenceValue = enamel;
            serialized.FindProperty("header").objectReferenceValue = header;
            serialized.FindProperty("glow").objectReferenceValue = glow;
            serialized.FindProperty("content").objectReferenceValue = canvasGroup;
            serialized.FindProperty("checkBadge").objectReferenceValue = check;
            SetArray(serialized, "slots", new[] { coin, booster });
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static GameObject CheckBadge(Transform parent, string name, float x, float y, float size)
        {
            Image badge = Img(parent, name, UiArt.Load(ProceduralUiSprites.CheckBadge), x, y, size, size);
            badge.gameObject.SetActive(false);
            return badge.gameObject;
        }

        // ================= Daily Tasks =================

        /// <summary>Dựng popup Daily Tasks; openButton là nút tắt "Nhiệm vụ" ở Home.</summary>
        public static DailyTasksPopup CreateDailyTasksPopup(RectTransform canvas, Button openButton)
        {
            Color overlay = new Color(0f, 0f, 0f, 0.6f); // lớp phủ đen như các popup khác (người dùng yêu cầu)
            (RectTransform host, RectTransform root, RectTransform content) = PopupShell(canvas, "DailyTasksPopup", overlay);
            var popup = host.gameObject.AddComponent<DailyTasksPopup>();

            // Khung bảng: viền vàng + giấy da, tiêu đề xanh nổi phía trên.
            Rounded(content, "PopupRim", 42f, 204f, 857f, 1341f, 58f, GoldRim);
            Rounded(content, "PopupParchment", 53f, 220f, 835f, 1314f, 48f, Parchment);
            Cover(content, "Header", UiArt.DailyHeader, 115f, 159f, 698f, 121f, 61f);
            Txt(content, "Title", "NHIỆM VỤ HẰNG NGÀY", 44f, Parchment, 141f, 171f, 659f, 76f);
            Rounded(content, "TimerRim", 362f, 262f, 217f, 59f, 28f, GoldRim);
            Rounded(content, "TimerPlate", 367f, 267f, 207f, 49f, 23f, Parchment);
            Text timer = Txt(content, "TimerText", "2d 14h", 27f, Brown, 373f, 269f, 194f, 44f);
            Cover(content, "Garden", UiArt.DailyGarden, 80f, 326f, 781f, 232f, 36f);
            Img(content, "Shelf", UiArt.Load(UiArt.DailyShelf), 149f, 335f, 642f, 220f);
            Button close = IconButton(content, "CloseButton", UiArt.Load(UiArt.CloseButton), 828f, 197f, 104f, 104f);

            // Thanh mốc Hoa.
            Rounded(content, "MilestoneRim", 79f, 590f, 783f, 212f, 31f, GoldRim);
            Rounded(content, "MilestoneParchment", 85f, 596f, 771f, 200f, 27f, Parchment);
            Rounded(content, "MilestoneTrackRim", 155f, 690f, 671f, 42f, 21f, GoldRim);
            Rounded(content, "MilestoneTrack", 160f, 695f, 661f, 32f, 16f, Track);
            Image fill = Rounded(content, "MilestoneFill", 161f, 696f, 254f, 30f, 15f, Green);
            Img(content, "FlowerBadge", UiArt.Load(UiArt.DailyFlowerBadge), 105.6f, 659f, 84.9f, 98f);
            Rounded(content, "FlowerCountPlate", 104f, 753f, 84f, 38f, 13f, GoldRim);
            Text flowerCount = Txt(content, "FlowerCount", "0", 27f, Brown, 106f, 754f, 80f, 35f);

            var milestoneSlots = new RewardSlotView[5];
            var thresholds = new Text[5];
            var milestoneButtons = new Button[5];
            var marks = new GameObject[5];
            var glows = new GameObject[5];
            for (int i = 0; i < 5; i++)
            {
                float centerX = 274.5f + 128f * i;
                Rounded(content, "Tick" + i, 272f + 128f * i, 693f, 3f, 37f, 1f, Parchment);
                glows[i] = Rounded(content, "Glow" + i, centerX - 46f, 606f, 92f, 68f, 22f, new Color(1f, 0.85f, 0.3f, 0.6f)).gameObject;
                glows[i].SetActive(false);
                milestoneSlots[i] = Slot((RectTransform)content, "Milestone" + i, centerX - 52.5f, 612f, 105f, 56f,
                    centerX - 52.5f, 660f, 105f, 27f, 24f, Brown);
                thresholds[i] = Txt(content, "Threshold" + i, "0", 25f, Brown, centerX - 52.5f, 744f, 105f, 35f);
                milestoneButtons[i] = HitButton(content, "MilestoneButton" + i, centerX - 52.5f, 606f, 105f, 82f);
                marks[i] = CheckBadge(content, "MilestoneCheck" + i, centerX + 12f, 640f, 34f);
            }

            // 4 dòng nhiệm vụ (y = 819 + 149 × i).
            var rows = new QuestRowView[4];
            for (int i = 0; i < rows.Length; i++) rows[i] = BuildQuestRow(content, i, 819f + 149f * i);

            // Thanh 7 tab ngày.
            Rounded(content, "DayTabRail", 81f, 1424f, 779f, 105f, 24f, Orange);
            var tabs = new DayTabView[7];
            for (int i = 0; i < tabs.Length; i++) tabs[i] = BuildDayTab(content, i + 1, 89f + 108f * i);

            // Nút debug "Qua ngày kế tiếp" dưới bảng (DAILY_QUEST.md mục 5 việc 9); DailyTasksPopup ẩn nút ở bản phát hành.
            Image debugPlate = Rounded(content, "DebugNextDay", 300f, 1560f, 341f, 64f, 22f, new Color(0.15f, 0.15f, 0.15f, 0.85f));
            Txt(debugPlate.transform, "Label", "DEBUG: Qua ngày kế tiếp", 24f, Color.white, 0f, 0f, 341f, 64f);
            Button debugNextDay = debugPlate.gameObject.AddComponent<Button>();
            debugNextDay.targetGraphic = debugPlate;
            debugPlate.raycastTarget = true;

            var serialized = new SerializedObject(popup);
            serialized.FindProperty("root").objectReferenceValue = root.gameObject;
            serialized.FindProperty("openButton").objectReferenceValue = openButton;
            serialized.FindProperty("closeButton").objectReferenceValue = close;
            serialized.FindProperty("timerText").objectReferenceValue = timer;
            serialized.FindProperty("flowerCountText").objectReferenceValue = flowerCount;
            serialized.FindProperty("milestoneFill").objectReferenceValue = fill.rectTransform;
            SetArray(serialized, "milestoneThresholds", thresholds);
            SetArray(serialized, "milestoneRewards", milestoneSlots);
            SetArray(serialized, "milestoneButtons", milestoneButtons);
            SetArray(serialized, "milestoneClaimedMarks", marks);
            SetArray(serialized, "milestoneGlows", glows);
            SetArray(serialized, "rows", rows);
            SetArray(serialized, "tabs", tabs);
            serialized.FindProperty("debugNextDayButton").objectReferenceValue = debugNextDay;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return popup;
        }

        /// <summary>Một dòng nhiệm vụ (783 × 136) tại y; mọi toạ độ con tương đối với góc trên-trái của dòng (x = 79).</summary>
        private static QuestRowView BuildQuestRow(RectTransform content, int index, float y)
        {
            RectTransform row = Place(Rect(content, "Quest" + index), 79f, y, 783f, 136f);
            var view = row.gameObject.AddComponent<QuestRowView>();
            Image border = Rounded(row, "Border", 0f, 0f, 783f, 136f, 30f, Hex("#c98b51"));
            Image background = Rounded(row, "Background", 4f, 4f, 775f, 128f, 26f, Hex("#fff0d5"));
            RectTransform group = Rect(row, "Content");
            SceneBuilder.Stretch(group);
            var canvasGroup = group.gameObject.AddComponent<CanvasGroup>();

            Image icon = Img(group, "TaskIcon", null, 18f, 10f, 119f, 113f);
            Text title = Txt(group, "Title", "NHIỆM VỤ", 25f, Brown, 142f, 17f, 338f, 47f);
            Rounded(group, "Track", 157f, 79f, 314f, 27f, 14f, Track);
            Image fill = Rounded(group, "Fill", 159f, 81f, 310f, 23f, 12f, Green);
            fill.rectTransform.pivot = new Vector2(0f, 1f);
            Text progress = Txt(group, "Progress", "0/1", 24f, Color.white, 198f, 79f, 233f, 28f);
            Rounded(group, "Divider", 487f, 20f, 3f, 97f, 1f, Orange);
            RewardSlotView flower = Slot(group, "FlowerSlot", 523.7f, 27f, 61.5f, 71f, 514f, 98f, 82f, 29f, 24f, Brown);
            Txt(group, "Plus", "+", 37f, Orange, 606f, 47f, 47f, 45f);
            RewardSlotView item = Slot(group, "ItemSlot", 666f, 28f, 76f, 70f, 665f, 98f, 79f, 29f, 24f, Brown);
            GameObject check = CheckBadge(row, "Check", 82f, 66f, 56f);
            Button button = HitButton(row, "ClaimButton", 0f, 0f, 783f, 136f);

            var serialized = new SerializedObject(view);
            serialized.FindProperty("border").objectReferenceValue = border;
            serialized.FindProperty("background").objectReferenceValue = background;
            serialized.FindProperty("content").objectReferenceValue = canvasGroup;
            serialized.FindProperty("taskIcon").objectReferenceValue = icon;
            serialized.FindProperty("title").objectReferenceValue = title;
            serialized.FindProperty("fill").objectReferenceValue = fill.rectTransform;
            serialized.FindProperty("progressText").objectReferenceValue = progress;
            serialized.FindProperty("flowerSlot").objectReferenceValue = flower;
            serialized.FindProperty("itemSlot").objectReferenceValue = item;
            serialized.FindProperty("checkBadge").objectReferenceValue = check;
            serialized.FindProperty("button").objectReferenceValue = button;
            serialized.FindProperty("fillMaxWidth").floatValue = 310f * K;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        /// <summary>Một tab ngày: cờ 101 × 125 tại (x, 1428), số ngày ở giữa, dấu tích / ổ khóa bên dưới.</summary>
        private static DayTabView BuildDayTab(RectTransform content, int day, float x)
        {
            RectTransform tab = Place(Rect(content, "DayTab" + day), x, 1428f, 101f, 125f);
            var view = tab.gameObject.AddComponent<DayTabView>();
            Sprite normal = UiArt.Load(UiArt.DayPennant), selected = UiArt.Load(UiArt.DayPennantCurrent);
            Image pennant = Img(tab, "Pennant", normal, 0f, 0f, 101f, 125f);
            Text number = Txt(tab, "Number", day.ToString(), 39f, Color.white, 8f, 22f, 85f, 61f);
            GameObject check = Img(tab, "Check", UiArt.Load(ProceduralUiSprites.CheckMark), 33f, 83f, 36f, 36f).gameObject;
            GameObject lockIcon = Img(tab, "Lock", UiArt.Load(ProceduralUiSprites.LockIcon), 38f, 88f, 26f, 30f).gameObject;
            check.SetActive(false);
            lockIcon.SetActive(false);
            Button button = HitButton(tab, "Button", 0f, 0f, 101f, 125f);

            var serialized = new SerializedObject(view);
            serialized.FindProperty("pennant").objectReferenceValue = pennant;
            serialized.FindProperty("number").objectReferenceValue = number;
            serialized.FindProperty("checkMark").objectReferenceValue = check;
            serialized.FindProperty("lockIcon").objectReferenceValue = lockIcon;
            serialized.FindProperty("button").objectReferenceValue = button;
            serialized.FindProperty("normalSprite").objectReferenceValue = normal;
            serialized.FindProperty("selectedSprite").objectReferenceValue = selected;
            serialized.FindProperty("normalFontSize").intValue = Mathf.RoundToInt(39f * K);
            serialized.FindProperty("selectedFontSize").intValue = Mathf.RoundToInt(25f * K);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }
    }
}
