using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AlchemyTileMatch.Tests
{
    /// <summary>Chơi Level 1 qua GameplayController (bấm Tile như người chơi) với save trong bộ nhớ.</summary>
    public sealed class GameplaySceneTests
    {
        [SetUp]
        public void UseMemorySave()
        {
            GameServices.UseSaveStorageForTests(new MemorySaveStorage());
            GameServices.Progress.MarkTutorialDone(); // hướng dẫn Level 1 tạm dừng Level; test riêng bên dưới
        }

        private static Rect WorldBox(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        [UnityTest]
        public IEnumerator NewPlayer_LevelOne_GuidesThreeTilesAndBlocksOthers()
        {
            GameServices.UseSaveStorageForTests(new MemorySaveStorage());
            SceneManager.LoadScene(SceneNames.Gameplay);
            yield return null;
            yield return null;
            var controller = Object.FindFirstObjectByType<GameplayController>();
            var tutorial = Object.FindFirstObjectByType<BoardTutorial>();
            Assert.AreEqual(LevelState.Playing, controller.Session.State, "Hướng dẫn trực tiếp không tạm dừng Level");
            Assert.IsTrue(tutorial.IsActive, "Người chơi mới thấy hướng dẫn ở Level 1");

            // Khung chữ nằm ở khoảng trống ngay trên Tray, không đè tiêu đề Level (người dùng 08/12/2026, máy có tai thỏ).
            Canvas.ForceUpdateCanvases();
            Rect bubble = WorldBox((RectTransform)tutorial.transform.Find("Bubble"));
            Rect tray = WorldBox((RectTransform)GameObject.Find("TrayArea").transform);
            Rect title = WorldBox((RectTransform)GameObject.Find("LevelTitle").transform);
            Assert.GreaterOrEqual(bubble.yMin, tray.yMax, "khung chữ không đè Tray");
            Assert.Less(bubble.center.y, title.yMin - (title.yMin - tray.yMax) * 0.5f, "khung chữ nằm ở nửa dưới, gần Tray");
            Assert.AreEqual(tray.center.x, bubble.center.x, 2f, "khung chữ căn giữa ngang");

            string target = tutorial.CurrentTargetId;
            string targetHerb = controller.Session.GetTile(target).HerbId;
            string wrong = controller.Session.Tiles.First(t => t.State == TileState.Selectable && t.Id != target && t.HerbId != targetHerb).Id;
            controller.HandleTileClicked(wrong);
            Assert.AreEqual(TileState.Selectable, controller.Session.GetTile(wrong).State, "Tile không được chỉ thì không chọn được");
            Assert.AreEqual(0, controller.Session.Tray.Count, "Tray vẫn trống");

            for (int i = 0; i < 3; i++)
            {
                string id = tutorial.CurrentTargetId;
                Assert.IsNotNull(id, "còn Tile được chỉ ở bước " + (i + 1));
                controller.HandleTileClicked(id);
                yield return null;
            }
            Assert.IsNull(tutorial.CurrentTargetId, "hết 3 bước chỉ");
            Assert.AreEqual(0, controller.Session.Tray.Count, "3 Tile cùng loại đã tự ghép");
            Assert.IsFalse(GameServices.Progress.TutorialDone, "chưa đánh dấu xong khi lời kết còn hiện");
            yield return new WaitForSecondsRealtime(6.5f);
            Assert.IsFalse(tutorial.IsActive, "lời kết tự tắt");
            Assert.IsTrue(GameServices.Progress.TutorialDone, "xem xong thì đánh dấu đã xem, lần sau không hiện lại");
        }

        /// <summary>
        /// ANIMATION_SPEC mục 4 (cách A): chạm Tile tiếp theo khi Tile trước còn đang bay vẫn được nhận,
        /// có tia lửa, và khi mọi animation xong thì mỗi Tile nằm đúng ô Tray theo thứ tự logic.
        /// </summary>
        [UnityTest]
        public IEnumerator RapidTaps_AcceptedWhileFlying_AndLandInCorrectSlots()
        {
            SceneManager.LoadScene(SceneNames.Gameplay);
            yield return null;
            yield return null;
            var controller = Object.FindFirstObjectByType<GameplayController>();
            LevelSession session = controller.Session;
            Assert.AreEqual(LevelState.Playing, session.State);

            BoardTile first = NextTile(session);
            controller.HandleTileClicked(first.Id);
            var sparks = Object.FindFirstObjectByType<SparkPool>();
            Assert.IsNotNull(sparks, "Scene Gameplay phải có SparkPool");
            Assert.Greater(sparks.ActiveCount, 0, "Lấy Tile khỏi Board phải có tia lửa");
            yield return null;

            Assert.IsTrue(controller.GetView(first.Id).IsMoving, "Tile đầu còn đang bay");
            Assert.AreEqual(LevelState.Playing, session.State, "Không khóa thao tác trong lúc Tile bay");
            BoardTile second = NextTile(session);
            controller.HandleTileClicked(second.Id);
            Assert.AreNotEqual(TileState.Selectable, second.State, "Lần chạm thứ hai phải được nhận ngay");

            // Chạm liên tục mỗi frame thêm vài Tile (có thể có ghép 3 chồng lên nhau).
            for (int i = 0; i < 6 && session.State == LevelState.Playing; i++)
            {
                BoardTile next = NextTile(session);
                if (next == null) break;
                controller.HandleTileClicked(next.Id);
                yield return null;
            }

            float deadline = Time.realtimeSinceStartup + 5f;
            while (controller.IsAnimating && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(controller.IsAnimating, "Animation phải kết thúc");
            Assert.AreEqual(session.Tray.Count, controller.TrayVisual.Count);
            for (int i = 0; i < session.Tray.Count; i++)
            {
                Assert.AreSame(session.Tray[i], controller.TrayVisual[i], $"Thứ tự ô {i} khớp logic");
                Vector2 position = controller.GetView(session.Tray[i].Id).Rect.anchoredPosition;
                Assert.Less(Vector2.Distance(position, controller.GetTraySlotPosition(i)), 0.5f, $"Tile ô {i} nằm đúng chỗ");
            }
        }

        /// <summary>ANIMATION_SPEC 1.3: popup mở có phóng to + nền tối hiện dần; đóng thì báo đóng ngay, tắt hẳn sau animation.</summary>
        [UnityTest]
        public IEnumerator Popup_AnimatesOpenAndClose()
        {
            SceneManager.LoadScene(SceneNames.Gameplay);
            yield return null;
            yield return null;
            var popup = Object.FindFirstObjectByType<MessagePopup>();
            popup.Hide();
            yield return Wait(0.4f);
            var animator = popup.GetComponentInChildren<PopupAnimator>(true);
            Assert.IsNotNull(animator, "Popup phải có PopupAnimator");
            Transform panel = animator.transform.Find("Panel");
            var overlay = animator.GetComponent<UnityEngine.UI.Image>();
            float overlayAlpha = overlay.color.a;

            popup.Show("Test", "Nội dung", ("OK", popup.Hide));
            Assert.IsTrue(popup.IsOpen);
            Assert.Less(panel.localScale.x, 0.9f, "Bảng bắt đầu từ scale 0.85");
            Assert.Less(overlay.color.a, overlayAlpha * 0.5f, "Nền tối bắt đầu từ trong suốt");
            yield return Wait(0.6f);
            Assert.AreEqual(1f, panel.localScale.x, 1e-3f, "Mở xong bảng về scale 1");
            Assert.AreEqual(overlayAlpha, overlay.color.a, 1e-3f, "Nền tối về alpha gốc");

            popup.Hide();
            Assert.IsFalse(popup.IsOpen, "Đang chạy animation đóng thì coi như đã đóng");
            Assert.IsTrue(animator.gameObject.activeSelf, "Còn hiện trong lúc chạy animation đóng");
            yield return Wait(0.4f);
            Assert.IsFalse(animator.gameObject.activeSelf, "Đóng xong thì tắt hẳn");
            Assert.AreEqual(overlayAlpha, overlay.color.a, 1e-3f, "Lần mở sau bắt đầu lại từ trạng thái chuẩn");
        }

        /// <summary>P3: popup đang mở chuyển sang nội dung khác thì nền tối giữ nguyên, nội dung mới hiện dần; Tile hết bị che thì sáng dần.</summary>
        [UnityTest]
        public IEnumerator Popup_SwapCrossfades_AndTileRevealsGradually()
        {
            SceneManager.LoadScene(SceneNames.Gameplay);
            yield return null;
            yield return null;
            var popup = Object.FindFirstObjectByType<MessagePopup>();
            popup.Show("Một", "Nội dung 1", ("OK", popup.Hide));
            yield return Wait(0.6f);
            var animator = popup.GetComponentInChildren<PopupAnimator>(true);
            var overlay = animator.GetComponent<UnityEngine.UI.Image>();
            var panelGroup = animator.transform.Find("Panel").GetComponent<CanvasGroup>();
            float overlayAlpha = overlay.color.a;

            popup.Show("Hai", "Nội dung 2", ("OK", popup.Hide));
            Assert.IsTrue(popup.IsOpen);
            Assert.AreEqual(overlayAlpha, overlay.color.a, 1e-3f, "Nền tối giữ nguyên khi chuyển popup");
            Assert.Less(panelGroup.alpha, 0.5f, "Nội dung mới bắt đầu mờ");
            Assert.AreEqual(1f, animator.transform.Find("Panel").localScale.x, 1e-3f, "Chuyển popup không phóng lại");
            yield return Wait(0.3f);
            Assert.AreEqual(1f, panelGroup.alpha, 1e-3f, "Nội dung mới hiện hẳn");
            popup.Hide();

            TileView view = Object.FindObjectsByType<TileView>(FindObjectsSortMode.None).First();
            view.SetBlocked(true);
            view.SetBlocked(false, animate: true);
            Assert.IsTrue(view.IsRevealing, "Hết bị che thì sáng dần");
            view.SetBlocked(true, animate: true);
            Assert.IsFalse(view.IsRevealing, "Bị che lại thì tối ngay");
            view.SetBlocked(false, animate: true);
            yield return Wait(0.4f);
            Assert.IsFalse(view.IsRevealing, "Sáng dần xong sau ~0.25 s");
        }

        /// <summary>ANIMATION_SPEC 1.4: mọi nút (trừ Tile) có phản hồi nhấn; nhấn co lại và giữ, nhả nảy rồi về 1; nút khóa không phản hồi.</summary>
        [UnityTest]
        public IEnumerator Buttons_HavePressFeedback()
        {
            SceneManager.LoadScene(SceneNames.Gameplay);
            yield return null;
            yield return null;
            foreach (var sceneButton in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bool isTile = sceneButton.GetComponentInParent<TileView>(true) != null;
                Assert.AreEqual(!isTile, sceneButton.GetComponent<ButtonPressFeedback>() != null,
                    $"{sceneButton.name}: nút thường phải có phản hồi nhấn, Tile thì không");
            }

            var canvas = Object.FindFirstObjectByType<Canvas>();
            var go = new GameObject("TestButton", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            go.transform.SetParent(canvas.transform, false);
            var button = go.GetComponent<UnityEngine.UI.Button>();
            var feedback = go.AddComponent<ButtonPressFeedback>();
            int clicks = 0;
            button.onClick.AddListener(() => clicks++);
            var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left, pointerId = 0 };

            feedback.OnPointerDown(data);
            yield return Wait(0.25f);
            Assert.AreEqual(0.94f, go.transform.localScale.x, 1e-3f, "Nhấn giữ ở scale 0.94");

            feedback.OnPointerUp(data);
            button.OnPointerClick(data);
            Assert.AreEqual(1, clicks, "onClick chạy ngay khi nhả, không chờ animation");
            float peak = 0f;
            float end = Time.realtimeSinceStartup + 0.4f;
            while (Time.realtimeSinceStartup < end)
            {
                peak = Mathf.Max(peak, go.transform.localScale.x);
                yield return null;
            }
            Assert.Greater(peak, 1.02f, "Nhả thì nảy lên ~1.04");
            Assert.AreEqual(1f, go.transform.localScale.x, 1e-4f, "Xong thì về 1");

            button.interactable = false;
            feedback.OnPointerDown(data);
            yield return Wait(0.15f);
            Assert.AreEqual(1f, go.transform.localScale.x, 1e-4f, "Nút khóa thì không phản hồi");
            Object.Destroy(go);
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static BoardTile NextTile(LevelSession session) => session.Tiles
            .Where(session.CanSelect)
            .OrderByDescending(t => session.Tray.Count(x => x.HerbId == t.HerbId))
            .FirstOrDefault();

        [UnityTest]
        public IEnumerator LevelOne_PlayToWin_GrantsHerbsAndGold()
        {
            Assert.AreEqual(1, GameServices.Progress.CurrentLevel);
            SceneManager.LoadScene(SceneNames.Gameplay);
            yield return null;
            yield return null;

            var controller = Object.FindFirstObjectByType<GameplayController>();
            Assert.IsNotNull(controller);
            LevelSession session = controller.Session;
            Assert.IsNotNull(session, "Level 1 phải nạp được");
            Assert.AreEqual(session.Tiles.Count, Object.FindObjectsByType<TileView>(FindObjectsSortMode.None).Length);

            float deadline = Time.realtimeSinceStartup + 30f;
            while (session.State != LevelState.Win && session.State != LevelState.Failed && Time.realtimeSinceStartup < deadline)
            {
                if (session.State == LevelState.Playing)
                {
                    BoardTile next = session.Tiles
                        .Where(session.CanSelect)
                        .OrderByDescending(t => session.Tray.Count(x => x.HerbId == t.HerbId))
                        .First();
                    controller.HandleTileClicked(next.Id);
                }
                yield return null;
            }

            Assert.AreEqual(LevelState.Win, session.State);
            PlayerProgress progress = GameServices.Progress;
            Assert.AreEqual(2, progress.CurrentLevel, "Level 1 đã hoàn thành");
            Assert.AreEqual(GameServices.Database.LevelWinGold, progress.Gold);
            Assert.AreEqual(2, progress.GetCount(ItemKind.Herb, "moon_mint"));
            Assert.AreEqual(2, progress.GetCount(ItemKind.Herb, "dawn_flower"));
        }

        /// <summary>Booster chưa mở khóa không bấm được (người dùng 08/12/2026); đã mở thì bấm được. Nút khóa không bị làm mờ thêm.</summary>
        [UnityTest]
        public IEnumerator LockedBoosterButtons_CannotBePressed()
        {
            GameServices.Progress.SetCurrentLevelForDebug(6); // chỉ Undo đã mở
            SceneManager.LoadScene(SceneNames.Gameplay);
            yield return null;
            yield return null;

            var buttons = Object.FindObjectsByType<BoosterButtonView>(FindObjectsSortMode.None)
                .OrderBy(view => view.name)
                .Select(view => view.GetComponent<UnityEngine.UI.Button>())
                .ToArray();
            Assert.AreEqual(5, buttons.Length);
            Assert.IsTrue(buttons[0].interactable, "Undo đã mở ở màn 6");
            for (int i = 1; i < buttons.Length; i++)
            {
                Assert.IsFalse(buttons[i].interactable, buttons[i].name + " còn khóa thì không bấm được");
                Assert.AreEqual(Color.white, buttons[i].colors.disabledColor, "giữ nguyên màu xám theo Figma, không mờ thêm");
            }
        }

        [UnityTest]
        public IEnumerator LeavingLevel_GivesNoReward_AndReloadStartsFresh()
        {
            SceneManager.LoadScene(SceneNames.Gameplay);
            yield return null;
            yield return null;
            var controller = Object.FindFirstObjectByType<GameplayController>();
            LevelSession first = controller.Session;

            // Level 1 chỉ có 2 loại Herb nên không thể làm đầy Tray để thua; kiểm tra rời Level giữa chừng:
            // không nhận thưởng, vào lại thì bắt đầu lượt mới.
            controller.HandleTileClicked(first.Tiles.First(first.CanSelect).Id);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, first.Tray.Count);

            SceneManager.LoadScene(SceneNames.Gameplay);
            yield return null;
            yield return null;
            LevelSession second = Object.FindFirstObjectByType<GameplayController>().Session;
            Assert.AreEqual(0, second.Tray.Count);
            Assert.AreEqual(1, GameServices.Progress.CurrentLevel);
            Assert.AreEqual(0, GameServices.Progress.GetCount(ItemKind.Herb, "moon_mint"));
        }

        /// <summary>
        /// Tray 8 ô (Extra Slot) thu nhỏ Tile trong Tray (người dùng chọn 03/12/2026): Tile đổi cỡ dần theo chuyển động,
        /// tới ô là đúng cỡ; về Board thì trở lại cỡ 1; hiệu ứng ghép nhân theo cỡ hiện tại.
        /// </summary>
        [UnityTest]
        public IEnumerator TileView_BaseScale_FollowsMoveAndRestores()
        {
            var go = new GameObject("TileScaleTest", typeof(RectTransform));
            TileView view = go.AddComponent<TileView>();
            view.SetBaseScale(0.9f);
            Assert.AreEqual(1f, go.transform.localScale.x, 0.001f, "Chưa di chuyển: chưa đổi cỡ");
            view.MoveTo(Vector2.zero, 0.3f); // đã ở đích: đổi cỡ ngay
            Assert.AreEqual(0.9f, go.transform.localScale.x, 0.001f, "Không cần di chuyển: đổi cỡ ngay");

            view.SetBaseScale(1f);
            view.MoveTo(Vector2.zero, 0.3f);
            view.SetBaseScale(0.85f);
            view.MoveTo(new Vector2(300f, 0f), 0.3f);
            yield return null;
            yield return null;
            float mid = go.transform.localScale.x;
            Assert.Less(mid, 1f);
            Assert.Greater(mid, 0.85f, "Đang di chuyển: đổi cỡ dần, không nhảy");
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0.85f, go.transform.localScale.x, 0.001f, "Tới đích: đúng cỡ Tray");

            view.SetBaseScale(1f);
            view.MoveTo(Vector2.zero, 0.2f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1f, go.transform.localScale.x, 0.001f, "Về Board: cỡ 1");
            Object.Destroy(go);
        }
    }
}
