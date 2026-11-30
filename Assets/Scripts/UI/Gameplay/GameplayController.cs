using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Điều khiển scene Gameplay: nạp Level hiện tại, tạo TileView, chuyển click thành LevelSession.TrySelect,
    /// phát animation theo các bước logic trả về, hiện popup Thắng/Thua/Tạm dừng và trao thưởng khi thắng.
    /// </summary>
    public sealed class GameplayController : MonoBehaviour
    {
        /// <summary>Kích thước 1 ô ở tỉ lệ 1 (pixel của Canvas 1080 × 1920).</summary>
        public static readonly Vector2 CellSize = new Vector2(150f, 190f);
        /// <summary>Tile vẽ nhỏ hơn ô một chút để thấy khe giữa các Tile.</summary>
        private const float TileFill = 0.92f;
        private const float MinComfortableScale = 0.7f;
        private const float TraySpacing = 8f;
        private const float MoveDuration = 0.18f;
        private const float MatchDuration = 0.25f;
        private const float LayerOffset = 6f;

        [Header("Hiển thị")]
        [SerializeField] private Text levelTitleText;
        [SerializeField] private Text infoText;
        [SerializeField] private RectTransform boardArea;
        [SerializeField] private RectTransform trayArea;
        [SerializeField] private RectTransform[] traySlots;
        [SerializeField] private RectTransform tileLayer;
        [SerializeField] private TileView tilePrefab;
        [SerializeField] private GameplayPopup popup;
        [SerializeField] private Button pauseButton;

        private readonly Dictionary<string, TileView> views = new Dictionary<string, TileView>();
        private LevelDefinition levelDefinition;
        private LevelSession session;
        private int levelNumber;
        private Vector2 tileSize;
        private float boardScale = 1f;
        private Vector2 boardCenterCells;
        private bool rewardsGranted;

        /// <summary>Lượt chơi hiện tại (dùng cho test).</summary>
        public LevelSession Session => session;

        /// <summary>Tạo lượt chơi khi vào scene.</summary>
        private void Start()
        {
            GameServices.EnsureInitialized();
            if (pauseButton != null) pauseButton.onClick.AddListener(OpenPauseMenu);
            if (popup != null) popup.Hide();
            LoadCurrentLevel();
        }

        /// <summary>Gỡ sự kiện khi rời scene.</summary>
        private void OnDestroy()
        {
            if (pauseButton != null) pauseButton.onClick.RemoveListener(OpenPauseMenu);
            if (session != null) session.StateChanged -= HandleStateChanged;
        }

        /// <summary>Nạp Level tiếp theo của người chơi. Level đã qua không chơi lại.</summary>
        private void LoadCurrentLevel()
        {
            PlayerProgress progress = GameServices.Progress;
            if (progress == null || GameServices.Database == null)
            {
                ShowError("Chưa khởi tạo được dữ liệu game.");
                return;
            }
            if (progress.IsFinished)
            {
                SetTexts("Đã hoàn thành", "");
                popup?.Show("Đã qua hết Level", $"Bạn đã hoàn thành cả {progress.FinalLevel} Level.",
                    ("Về Menu", GoToMainMenu));
                return;
            }

            levelNumber = progress.CurrentLevel;
            var errors = new List<string>();
            if (!LevelLoader.TryLoad(levelNumber, GameServices.Database, out levelDefinition, errors))
            {
                foreach (string error in errors) Debug.LogError($"[Level {levelNumber}] {error}");
                ShowError($"Level {levelNumber} có lỗi dữ liệu ({errors.Count} lỗi). Xem Console.");
                return;
            }
            StartSession();
        }

        /// <summary>Tạo lượt chơi mới từ LevelDefinition đã nạp (dùng cho cả Retry).</summary>
        private void StartSession()
        {
            if (session != null) session.StateChanged -= HandleStateChanged;
            StopAllCoroutines();
            popup?.Hide();
            rewardsGranted = false;

            session = new LevelSession(levelDefinition);
            session.StateChanged += HandleStateChanged;
            BuildViews();
            session.Start();
            RefreshInfo();
            if (session.State == LevelState.Failed) HandleStateChanged(LevelState.Failed);
        }

        /// <summary>Tạo lại toàn bộ TileView, tính tỉ lệ để Board vừa khung và xếp các ô Tray.</summary>
        private void BuildViews()
        {
            foreach (TileView view in views.Values)
                if (view != null) Destroy(view.gameObject);
            views.Clear();

            if (tilePrefab == null || tileLayer == null || boardArea == null)
            {
                Debug.LogError("[Gameplay] Thiếu tham chiếu tilePrefab/tileLayer/boardArea. Chạy Tools > Alchemy Tile Match > Rebuild Gameplay Scene.");
                return;
            }

            Canvas.ForceUpdateCanvases(); // đảm bảo kích thước khung đã đúng trước khi tính bố cục
            ComputeBoardLayout();
            LayoutTraySlots();

            // Tạo theo Layer tăng dần để Tile Layer trên được vẽ đè lên Tile Layer dưới.
            var ordered = new List<BoardTile>(session.Tiles);
            ordered.Sort((a, b) => a.Layer != b.Layer ? a.Layer.CompareTo(b.Layer) : -a.Y.CompareTo(b.Y));
            foreach (BoardTile tile in ordered)
            {
                TileView view = Instantiate(tilePrefab, tileLayer);
                HerbDefinition herb = GameServices.Database.GetHerb(tile.HerbId);
                view.Setup(tile.Id, herb?.icon, herb?.displayName ?? tile.HerbId, HandleTileClicked);
                view.SetSize(tileSize);
                view.SnapTo(BoardPosition(tile));
                view.SetGlued(tile.GluePartner != null);
                views[tile.Id] = view;
            }
            RefreshBoardVisuals();
            SetTexts($"Level {levelNumber}", null);
        }

        /// <summary>Tính tỉ lệ thu nhỏ để Tile vừa khung Board (Tray dùng cùng kích thước Tile).</summary>
        private void ComputeBoardLayout()
        {
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            foreach (BoardTile tile in session.Tiles)
            {
                minX = Mathf.Min(minX, tile.X); maxX = Mathf.Max(maxX, tile.X);
                minY = Mathf.Min(minY, tile.Y); maxY = Mathf.Max(maxY, tile.Y);
            }
            boardCenterCells = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);

            Vector2 needed = new Vector2((maxX - minX + 1f) * CellSize.x, (maxY - minY + 1f) * CellSize.y);
            Rect area = boardArea.rect;
            boardScale = Mathf.Min(1f, area.width / needed.x, area.height / needed.y);
            if (boardScale < MinComfortableScale)
                Debug.LogWarning($"[Gameplay] Level {levelNumber} phải thu nhỏ Tile còn {boardScale:P0}; Tile có thể khó bấm trên điện thoại.");

            // Tray phải chứa đủ 8 ô (kể cả Extra Slot sau này) với cùng kích thước Tile.
            int slotCount = traySlots != null && traySlots.Length > 0 ? traySlots.Length : LevelSession.DefaultTrayCapacity;
            float trayLimit = trayArea != null
                ? (trayArea.rect.width - TraySpacing * (slotCount - 1)) / (CellSize.x * TileFill * slotCount)
                : 1f;
            boardScale = Mathf.Min(boardScale, trayLimit);
            // Tile vuông (theo bề ngang ô); khoảng cách giữa các hàng vẫn theo lưới 150 × 190 của dữ liệu level.
            float side = CellSize.x * TileFill * boardScale;
            tileSize = new Vector2(side, side);
        }

        /// <summary>Xếp các ô Tray thành một hàng ở giữa khung Tray; chỉ hiện đúng số ô của Tray.</summary>
        private void LayoutTraySlots()
        {
            if (traySlots == null) return;
            int visible = Mathf.Min(session.TrayCapacity, traySlots.Length);
            if (session.TrayCapacity > traySlots.Length)
                Debug.LogError($"[Gameplay] Tray có {session.TrayCapacity} ô nhưng scene chỉ có {traySlots.Length} ô.");

            float total = visible * tileSize.x + (visible - 1) * TraySpacing;
            for (int i = 0; i < traySlots.Length; i++)
            {
                RectTransform slot = traySlots[i];
                if (slot == null) continue;
                slot.gameObject.SetActive(i < visible);
                slot.sizeDelta = tileSize;
                slot.anchoredPosition = new Vector2(-total * 0.5f + tileSize.x * 0.5f + i * (tileSize.x + TraySpacing), 0f);
            }
        }

        /// <summary>Vị trí Tile trên Board trong hệ tọa độ của tileLayer.</summary>
        private Vector2 BoardPosition(BoardTile tile)
        {
            Vector2 offset = new Vector2((tile.X - boardCenterCells.x) * CellSize.x,
                                         (tile.Y - boardCenterCells.y) * CellSize.y) * boardScale;
            // Lệch nhẹ theo Layer để thấy được Tile nằm chồng.
            offset += new Vector2(0f, tile.Layer * LayerOffset * boardScale);
            return ToTileLayer(boardArea, boardArea.rect.center) + offset;
        }

        /// <summary>Vị trí ô Tray thứ index trong hệ tọa độ của tileLayer.</summary>
        private Vector2 TrayPosition(int index)
        {
            if (traySlots == null || index < 0 || index >= traySlots.Length || traySlots[index] == null)
                return Vector2.zero;
            RectTransform slot = traySlots[index];
            return ToTileLayer(slot, slot.rect.center);
        }

        /// <summary>Đổi một điểm cục bộ của rect sang tọa độ anchoredPosition trong tileLayer (tileLayer neo giữa).</summary>
        private Vector2 ToTileLayer(RectTransform rect, Vector2 localPoint)
        {
            Vector3 world = rect.TransformPoint(localPoint);
            return tileLayer.InverseTransformPoint(world);
        }

        /// <summary>Click vào Tile: gửi cho logic, nếu được chấp nhận thì phát animation.</summary>
        public void HandleTileClicked(string tileId)
        {
            if (session == null) return;
            SelectionResult result = session.TrySelect(tileId);
            if (!result.Accepted) return;
            StartCoroutine(PlaySelection(result));
        }

        /// <summary>Phát animation từng bước theo đúng thứ tự logic, sau đó báo logic đã xong.</summary>
        private IEnumerator PlaySelection(SelectionResult result)
        {
            RefreshBoardVisuals();
            foreach (SelectionStep step in result.Steps)
            {
                if (step.Kind == SelectionStepKind.MovedToTray)
                {
                    foreach (BoardTile tile in step.Tiles)
                        if (views.TryGetValue(tile.Id, out TileView view))
                        {
                            view.SetGlued(false);
                            view.SetBlocked(false);
                            view.SetInteractable(false);
                            view.transform.SetAsLastSibling();
                        }
                    yield return LayoutTray(step.TraySnapshot);
                }
                else
                {
                    var routines = new List<Coroutine>();
                    foreach (BoardTile tile in step.Tiles)
                        if (views.TryGetValue(tile.Id, out TileView view))
                            routines.Add(StartCoroutine(view.PlayMatched(MatchDuration)));
                    foreach (Coroutine routine in routines) yield return routine;
                    yield return LayoutTray(step.TraySnapshot);
                }
            }
            RefreshInfo();
            session.CompleteProcessing();
        }

        /// <summary>Di chuyển các Tile trong Tray tới đúng ô theo thứ tự snapshot.</summary>
        private IEnumerator LayoutTray(IReadOnlyList<BoardTile> snapshot)
        {
            var routines = new List<Coroutine>();
            for (int i = 0; i < snapshot.Count; i++)
                if (views.TryGetValue(snapshot[i].Id, out TileView view))
                    routines.Add(StartCoroutine(view.MoveTo(TrayPosition(i), MoveDuration)));
            foreach (Coroutine routine in routines) yield return routine;
        }

        /// <summary>Cập nhật lớp tối cho Tile bị che và viền Glue.</summary>
        private void RefreshBoardVisuals()
        {
            foreach (BoardTile tile in session.Tiles)
            {
                if (!tile.IsOnBoard || !views.TryGetValue(tile.Id, out TileView view)) continue;
                view.SetBlocked(!session.CanSelect(tile));
                view.SetGlued(tile.GluePartner != null);
            }
        }

        /// <summary>Phản ứng khi trạng thái Level đổi: hiện popup Thắng/Thua.</summary>
        private void HandleStateChanged(LevelState state)
        {
            switch (state)
            {
                case LevelState.Win:
                    GrantWinRewards();
                    if (GameServices.Progress != null && !GameServices.Progress.IsFinished)
                        popup?.Show("Hoàn thành!", BuildRewardText(true),
                            ("Level tiếp", () => GameServices.Scenes?.Load(SceneNames.Gameplay)), ("Về Menu", GoToMainMenu));
                    else
                        popup?.Show("Hoàn thành!", BuildRewardText(true), ("Về Menu", GoToMainMenu));
                    break;
                case LevelState.Failed:
                    popup?.Show("Thất bại", "Tray đã đầy.\nHerb trong lượt này không được nhận.",
                        ("Chơi lại", StartSession), ("Về Menu", GoToMainMenu));
                    break;
            }
        }

        /// <summary>
        /// Thắng: đánh dấu Level hoàn thành, cộng Herb đã ghép và Gold thưởng (chỉ 1 lần mỗi lượt).
        /// Thua thì không gọi hàm này nên Herb không vào Inventory.
        /// </summary>
        private void GrantWinRewards()
        {
            if (rewardsGranted) return;
            rewardsGranted = true;
            PlayerProgress progress = GameServices.Progress;
            if (progress == null) return;

            if (!progress.CompleteLevel(levelNumber))
            {
                Debug.LogError($"[Gameplay] Không ghi được hoàn thành Level {levelNumber}; không trao thưởng để tránh nhận 2 lần.");
                return;
            }
            foreach (KeyValuePair<string, int> herb in session.CollectedHerbs)
                progress.AddItem(ItemKind.Herb, herb.Key, herb.Value);
            int gold = GameServices.Database != null ? GameServices.Database.LevelWinGold : 0;
            if (gold > 0) progress.AddGold(gold);
        }

        /// <summary>Mở popup tạm dừng.</summary>
        private void OpenPauseMenu()
        {
            if (session == null || !session.Pause()) return;
            popup?.Show("Tạm dừng", $"Level {levelNumber}", ("Tiếp tục", ResumeFromPause), ("Về Menu", GoToMainMenu));
        }

        private void ResumeFromPause()
        {
            popup?.Hide();
            session?.Resume();
        }

        private void GoToMainMenu() => GameServices.Scenes?.Load(SceneNames.MainMenu);

        /// <summary>Dòng thông tin: số Tile còn lại và Herb đã ghép trong lượt này.</summary>
        private void RefreshInfo()
        {
            if (session == null) return;
            SetTexts(null, $"Tile còn lại: {session.BoardTileCount + session.Tray.Count}\n{BuildRewardText(false)}");
        }

        /// <summary>Danh sách Herb đã ghép; khi thắng thêm Gold thưởng.</summary>
        private string BuildRewardText(bool includeGold)
        {
            var builder = new StringBuilder("Herb: ");
            if (session == null || session.CollectedHerbs.Count == 0) builder.Append("chưa có");
            else
            {
                bool first = true;
                foreach (KeyValuePair<string, int> herb in session.CollectedHerbs)
                {
                    if (!first) builder.Append(", ");
                    builder.Append(GameServices.Database.GetDisplayName(ItemKind.Herb, herb.Key)).Append(" ×").Append(herb.Value);
                    first = false;
                }
            }
            if (includeGold && GameServices.Database != null && GameServices.Database.LevelWinGold > 0)
                builder.Append("\nGold: +").Append(GameServices.Database.LevelWinGold);
            return builder.ToString();
        }

        private void SetTexts(string title, string info)
        {
            if (title != null && levelTitleText != null) levelTitleText.text = title;
            if (info != null && infoText != null) infoText.text = info;
        }

        private void ShowError(string message)
        {
            SetTexts("Lỗi Level", message);
            popup?.Show("Không mở được Level", message, ("Về Menu", GoToMainMenu));
        }
    }
}
