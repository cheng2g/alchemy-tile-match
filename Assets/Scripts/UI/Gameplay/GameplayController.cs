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
    /// Thanh Booster: Undo, Shuffle, Reserve, Magic Match, Extra Slot (luật trong LevelSession.Boosters.cs);
    /// lượt Booster chỉ bị trừ khi thao tác được chấp nhận. Popup giới thiệu Booster khi vào Level mở khóa.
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
        [SerializeField] private MessagePopup popup;
        [Tooltip("Nút Settings góc phải trên (Figma): mở popup Settings và tạm dừng Level.")]
        [SerializeField] private Button pauseButton;
        [SerializeField] private SettingsPopup settingsPopup;
        [Tooltip("Nút Back góc trái trên: hỏi xác nhận rồi rời Level (mất 1 Life).")]
        [SerializeField] private Button backButton;

        [Header("Booster")]
        [SerializeField] private RectTransform[] reserveSlots;
        [Tooltip("Theo thứ tự Booster trong GameDatabase: Undo, Shuffle, Reserve, Magic Match, Extra Slot.")]
        [SerializeField] private BoosterButtonView[] boosterButtons;

        private readonly Dictionary<string, TileView> views = new Dictionary<string, TileView>();
        private LevelDefinition levelDefinition;
        private LevelSession session;
        private int levelNumber;
        private Vector2 tileSize;
        private float boardScale = 1f;
        private Vector2 boardCenterCells;
        private bool rewardsGranted;
        private BoosterService boosters;
        private LifeService lives;
        private bool lifeLostThisSession;
        private PlayerProgress subscribedProgress;

        /// <summary>Lượt chơi hiện tại (dùng cho test).</summary>
        public LevelSession Session => session;

        /// <summary>Tạo lượt chơi khi vào scene.</summary>
        private void Start()
        {
            GameServices.EnsureInitialized();
            if (pauseButton != null) pauseButton.onClick.AddListener(OpenPauseMenu);
            if (backButton != null) backButton.onClick.AddListener(ConfirmLeave);
            if (GameServices.Database != null && GameServices.Progress != null)
                lives = new LifeService(GameServices.Database, GameServices.Progress);
            if (popup != null) popup.Hide();
            if (GameServices.Database != null && GameServices.Progress != null)
            {
                boosters = new BoosterService(GameServices.Database, GameServices.Progress);
                subscribedProgress = GameServices.Progress;
                subscribedProgress.Changed += RefreshBoosters;
                BindBoosterButtons();
            }
            LoadCurrentLevel();
        }

        /// <summary>Gỡ sự kiện khi rời scene.</summary>
        private void OnDestroy()
        {
            if (pauseButton != null) pauseButton.onClick.RemoveListener(OpenPauseMenu);
            if (backButton != null) backButton.onClick.RemoveListener(ConfirmLeave);
            if (session != null) session.StateChanged -= HandleStateChanged;
            if (subscribedProgress != null) subscribedProgress.Changed -= RefreshBoosters;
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

            if (lives != null && !lives.HasLife)
            {
                SetTexts("Hết Life", "");
                LifePopups.ShowOutOfLives(popup, lives, LoadCurrentLevel, GoToMainMenu);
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
            lifeLostThisSession = false;

            session = new LevelSession(levelDefinition);
            session.StateChanged += HandleStateChanged;
            BuildViews();
            session.Start();
            RefreshInfo();
            RefreshBoosters();
            if (session.State == LevelState.Failed) HandleStateChanged(LevelState.Failed);
            else ShowBoosterIntroductions();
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
            LayoutReserveSlots();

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

        /// <summary>Click vào Tile: Tile trong Reserve thì đưa về Tray, Tile trên Board thì chọn. Được chấp nhận thì phát animation.</summary>
        public void HandleTileClicked(string tileId)
        {
            if (session == null) return;
            BoardTile tile = session.GetTile(tileId);
            SelectionResult result = tile != null && tile.State == TileState.Reserved
                ? session.TryReturnFromReserve(tileId)
                : session.TrySelect(tileId);
            if (!result.Accepted)
            {
                if (result.RejectReason == SelectionRejectReason.TileNotSelectable ||
                    result.RejectReason == SelectionRejectReason.GluePartnerNotSelectable)
                    Sfx.Play(SoundId.Invalid);
                return;
            }
            Sfx.Play(SoundId.TileSelect);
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
                    Sfx.Play(SoundId.TileMoveToTray);
                    yield return LayoutTray(step.TraySnapshot);
                    yield return LayoutReserve();
                }
                else if (step.Kind == SelectionStepKind.ReturnedToBoard)
                {
                    var returning = new List<Coroutine>();
                    foreach (BoardTile tile in step.Tiles)
                        if (views.TryGetValue(tile.Id, out TileView view))
                        {
                            view.SetInteractable(true);
                            returning.Add(StartCoroutine(view.MoveTo(BoardPosition(tile), MoveDuration)));
                        }
                    foreach (Coroutine routine in returning) yield return routine;
                    RestoreBoardDrawOrder();
                    RefreshBoardVisuals();
                    yield return LayoutTray(step.TraySnapshot);
                }
                else if (step.Kind == SelectionStepKind.MovedToReserve)
                {
                    foreach (BoardTile tile in step.Tiles)
                        if (views.TryGetValue(tile.Id, out TileView view)) view.SetInteractable(true);
                    yield return LayoutReserve();
                    yield return LayoutTray(step.TraySnapshot);
                }
                else if (step.Kind == SelectionStepKind.Shuffled)
                {
                    foreach (BoardTile tile in step.Tiles)
                        if (views.TryGetValue(tile.Id, out TileView view))
                        {
                            HerbDefinition herb = GameServices.Database.GetHerb(tile.HerbId);
                            view.SetHerb(herb?.icon, herb?.displayName ?? tile.HerbId);
                        }
                    yield return new WaitForSeconds(MatchDuration);
                }
                else if (step.Kind == SelectionStepKind.TrayExpanded)
                {
                    LayoutTraySlots();
                    yield return LayoutTray(step.TraySnapshot);
                }
                else
                {
                    Sfx.Play(SoundId.Match3);
                    if (step.RewardHerbId != null) Sfx.Play(SoundId.HerbCollect);
                    var routines = new List<Coroutine>();
                    foreach (BoardTile tile in step.Tiles)
                        if (views.TryGetValue(tile.Id, out TileView view))
                            routines.Add(StartCoroutine(view.PlayMatched(MatchDuration)));
                    foreach (Coroutine routine in routines) yield return routine;
                    yield return LayoutTray(step.TraySnapshot);
                }
            }
            RefreshBoardVisuals();
            RefreshInfo();
            if (result.Outcome == LevelState.Playing && session.Tray.Count >= session.TrayCapacity - 1)
                Sfx.Play(SoundId.TrayAlmostFull);
            session.CompleteProcessing();
            RefreshBoosters();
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
                    Sfx.Play(SoundId.LevelComplete);
                    GrantWinRewards();
                    if (GameServices.Progress != null && !GameServices.Progress.IsFinished)
                        popup?.Show("Hoàn thành!", BuildRewardText(true),
                            ("Level tiếp", () => GameServices.Scenes?.Load(SceneNames.Gameplay)), ("Về Menu", GoToMainMenu));
                    else
                        popup?.Show("Hoàn thành!", BuildRewardText(true), ("Về Menu", GoToMainMenu));
                    break;
                case LevelState.Failed:
                    Sfx.Play(SoundId.LevelFailed);
                    Sfx.Vibrate();
                    LoseLifeOnce();
                    string lifeLine = lives != null ? $"\n-1 Life (còn {lives.Lives}/{lives.MaxLives})." : string.Empty;
                    popup?.Show("Thất bại", "Tray đã đầy.\nHerb trong lượt này không được nhận." + lifeLine,
                        ("Chơi lại", Retry), ("Về Menu", GoToMainMenu));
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

        /// <summary>Nút Settings: tạm dừng Level và mở popup Settings; đóng thì chơi tiếp.</summary>
        private void OpenPauseMenu()
        {
            if (session == null || !session.Pause()) return;
            if (settingsPopup != null)
            {
                settingsPopup.Show(() => session?.Resume());
                return;
            }
            popup?.Show("Tạm dừng", $"Level {levelNumber}", ("Tiếp tục", ResumeFromPause), ("Rời Level", ConfirmLeave));
        }

        private void ResumeFromPause()
        {
            popup?.Hide();
            session?.Resume();
        }

        private void GoToMainMenu() => GameServices.Scenes?.Load(SceneNames.MainMenu);

        /// <summary>Trừ 1 Life một lần cho lượt chơi này (thua hoặc rời Level).</summary>
        private void LoseLifeOnce()
        {
            if (lifeLostThisSession || lives == null) return;
            lifeLostThisSession = true;
            lives.TryLoseLife();
        }

        /// <summary>Chơi lại sau khi thua: cần còn Life, hết thì hiện popup hết Life.</summary>
        private void Retry()
        {
            if (lives != null && !lives.HasLife)
            {
                LifePopups.ShowOutOfLives(popup, lives, StartSession, GoToMainMenu);
                return;
            }
            StartSession();
        }

        /// <summary>
        /// Rời Level giữa chừng (Figma "14 / Leave Confirmation"): hỏi xác nhận; đồng ý thì mất 1 Life và Herb của lượt này.
        /// Level đã thắng hoặc đã thua thì về Menu luôn (Life đã được tính).
        /// </summary>
        public void ConfirmLeave()
        {
            if (session == null || session.State == LevelState.Win || session.State == LevelState.Failed)
            {
                GoToMainMenu();
                return;
            }
            bool paused = session.State == LevelState.Paused || session.Pause();
            popup?.Show("Rời Level?", "Bạn sẽ mất 1 Life\nvà Herb của lượt chơi này.",
                ("Ở lại", () =>
                {
                    popup.Hide();
                    if (paused) session?.Resume();
                }),
                ("Rời đi", () =>
                {
                    LoseLifeOnce();
                    GoToMainMenu();
                }));
        }

        /// <summary>Dòng thông tin: số Tile còn lại và Herb đã ghép trong lượt này.</summary>
        private void RefreshInfo()
        {
            if (session == null) return;
            int remaining = session.BoardTileCount + session.Tray.Count + session.Reserve.Count;
            SetTexts(null, $"Tile còn lại: {remaining}\n{BuildRewardText(false)}");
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
    
        // ---------------- Reserve ----------------

        /// <summary>Xếp 3 ô Reserve thành hàng ở giữa khung Reserve, cùng cỡ Tile.</summary>
        private void LayoutReserveSlots()
        {
            if (reserveSlots == null) return;
            float total = reserveSlots.Length * tileSize.x + (reserveSlots.Length - 1) * TraySpacing;
            for (int i = 0; i < reserveSlots.Length; i++)
            {
                if (reserveSlots[i] == null) continue;
                reserveSlots[i].sizeDelta = tileSize;
                reserveSlots[i].anchoredPosition = new Vector2(-total * 0.5f + tileSize.x * 0.5f + i * (tileSize.x + TraySpacing), 0f);
            }
        }

        /// <summary>Di chuyển các Tile trong Reserve tới ô Reserve tương ứng.</summary>
        private IEnumerator LayoutReserve()
        {
            if (reserveSlots == null || session == null) yield break;
            var routines = new List<Coroutine>();
            for (int i = 0; i < session.Reserve.Count && i < reserveSlots.Length; i++)
                if (reserveSlots[i] != null && views.TryGetValue(session.Reserve[i].Id, out TileView view))
                {
                    view.transform.SetAsLastSibling();
                    routines.Add(StartCoroutine(view.MoveTo(ToTileLayer(reserveSlots[i], reserveSlots[i].rect.center), MoveDuration)));
                }
            foreach (Coroutine routine in routines) yield return routine;
        }

        /// <summary>Sắp lại thứ tự vẽ Tile trên Board theo Layer (sau Undo); Tile trong Tray/Reserve vẽ trên cùng.</summary>
        private void RestoreBoardDrawOrder()
        {
            var ordered = new List<BoardTile>(session.Tiles);
            ordered.Sort((a, b) => a.Layer != b.Layer ? a.Layer.CompareTo(b.Layer) : -a.Y.CompareTo(b.Y));
            int index = 0;
            foreach (BoardTile tile in ordered)
                if (tile.IsOnBoard && views.TryGetValue(tile.Id, out TileView view)) view.transform.SetSiblingIndex(index++);
        }

        // ---------------- Booster ----------------

        /// <summary>Gán từng nút Booster với Booster tương ứng trong GameDatabase.</summary>
        private void BindBoosterButtons()
        {
            if (boosterButtons == null) return;
            IReadOnlyList<BoosterDefinition> definitions = GameServices.Database.Boosters;
            for (int i = 0; i < boosterButtons.Length; i++)
            {
                if (boosterButtons[i] == null) continue;
                BoosterDefinition booster = i < definitions.Count ? definitions[i] : null;
                boosterButtons[i].gameObject.SetActive(booster != null);
                if (booster != null) boosterButtons[i].Bind(booster, () => UseBooster(booster.id));
            }
        }

        /// <summary>Cập nhật số lượt và trạng thái từng nút Booster.</summary>
        private void RefreshBoosters()
        {
            if (boosterButtons == null || boosters == null) return;
            IReadOnlyList<BoosterDefinition> definitions = GameServices.Database.Boosters;
            for (int i = 0; i < boosterButtons.Length && i < definitions.Count; i++)
            {
                if (boosterButtons[i] == null) continue;
                BoosterDefinition booster = definitions[i];
                boosterButtons[i].Refresh(boosters.IsUnlocked(booster), booster.unlockLevel, boosters.GetCount(booster.id),
                    CanUseNow(booster.id));
            }
        }

        /// <summary>Booster có dùng được ở trạng thái Level hiện tại không (chưa xét số lượt).</summary>
        private bool CanUseNow(string boosterId)
        {
            if (session == null) return false;
            switch (boosterId)
            {
                case BoosterIds.Undo: return session.CanUndo;
                case BoosterIds.Shuffle: return session.CanShuffle;
                case BoosterIds.Reserve: return session.CanReserve;
                case BoosterIds.MagicMatch: return session.CanMagicMatch;
                case BoosterIds.ExtraSlot: return session.CanExtraSlot;
                default: return false;
            }
        }

        /// <summary>Bấm nút Booster: kiểm tra mở khóa và số lượt, chạy Booster, trừ 1 lượt nếu thành công.</summary>
        public void UseBooster(string boosterId)
        {
            if (session == null || boosters == null || session.State != LevelState.Playing) return;
            BoosterDefinition booster = GameServices.Database.GetBooster(boosterId);
            if (booster == null) return;

            if (!boosters.IsUnlocked(booster))
            {
                ShowInfo(booster.displayName, $"Mở khóa khi vào Level {booster.unlockLevel}.", booster.icon);
                return;
            }
            if (boosters.GetCount(boosterId) <= 0)
            {
                ShowInfo($"Hết {booster.displayName}",
                    $"Bạn đã hết lượt {booster.displayName}.\nMua thêm ở Store ({booster.price} Gold / {booster.amountPerPurchase} lượt).",
                    booster.icon);
                return;
            }

            SelectionResult result;
            switch (boosterId)
            {
                case BoosterIds.Undo: result = session.TryUndo(); break;
                case BoosterIds.Shuffle: result = session.TryShuffle(); break;
                case BoosterIds.Reserve: result = session.TryReserve(); break;
                case BoosterIds.MagicMatch: result = session.TryMagicMatch(); break;
                case BoosterIds.ExtraSlot: result = session.TryExtraSlot(); break;
                default: return;
            }
            if (!result.Accepted)
            {
                Sfx.Play(SoundId.Invalid);
                ShowInfo(booster.displayName, BoosterUnavailableReason(boosterId), booster.icon);
                return;
            }
            if (!boosters.TryConsume(boosterId))
                Debug.LogError($"[Gameplay] Đã dùng {boosterId} nhưng không trừ được lượt.");
            Sfx.Play(BoosterSound(boosterId));
            StartCoroutine(PlaySelection(result));
        }

        private static SoundId BoosterSound(string boosterId)
        {
            switch (boosterId)
            {
                case BoosterIds.Undo: return SoundId.BoosterUndo;
                case BoosterIds.Shuffle: return SoundId.BoosterShuffle;
                case BoosterIds.Reserve: return SoundId.BoosterReserve;
                case BoosterIds.MagicMatch: return SoundId.BoosterMagicMatch;
                default: return SoundId.BoosterExtraSlot;
            }
        }

        private static string BoosterUnavailableReason(string boosterId)
        {
            switch (boosterId)
            {
                case BoosterIds.Undo: return "Không có Tile nào để hoàn tác (Tile vừa chọn đã được ghép hoặc đã vào Reserve).";
                case BoosterIds.Shuffle: return "Trên Board không còn đủ loại Herb để xáo.";
                case BoosterIds.Reserve: return "Reserve đang có Tile hoặc Tray đang trống. Lấy hết Tile trong Reserve về Tray trước.";
                case BoosterIds.MagicMatch: return "Không còn đủ Tile cùng loại để ghép.";
                case BoosterIds.ExtraSlot: return "Extra Slot chỉ dùng được 1 lần mỗi Level.";
                default: return "Không dùng được lúc này.";
            }
        }

        /// <summary>Popup thông báo ngắn; tạm dừng Level trong lúc popup mở.</summary>
        private void ShowInfo(string title, string body, Sprite icon)
        {
            if (popup == null) return;
            bool paused = session != null && session.Pause();
            popup.ShowWithIcon(title, body, icon, ("Đã hiểu", () =>
            {
                popup.Hide();
                if (paused) session?.Resume();
            }));
        }

        /// <summary>
        /// Khi vào Level mở khóa Booster: hiện popup giới thiệu từng Booster mới và tặng 1 lượt dùng thử (mỗi Booster 1 lần).
        /// Level tạm dừng đến khi đóng popup cuối.
        /// </summary>
        private void ShowBoosterIntroductions()
        {
            if (boosters == null || popup == null) return;
            List<BoosterDefinition> pending = boosters.GetPendingIntroductions();
            if (pending.Count == 0) return;
            bool paused = session != null && session.Pause();
            ShowNextIntroduction(pending, 0, paused);
        }

        private void ShowNextIntroduction(List<BoosterDefinition> pending, int index, bool resumeAfter)
        {
            if (index >= pending.Count)
            {
                popup.Hide();
                if (resumeAfter) session?.Resume();
                RefreshBoosters();
                return;
            }
            BoosterDefinition booster = pending[index];
            boosters.Introduce(booster.id);
            Sfx.Play(SoundId.Unlock);
            popup.ShowWithIcon($"Booster mới: {booster.displayName}",
                $"{booster.description}\nBạn được tặng {BoosterService.IntroductionGift} lượt dùng thử!", booster.icon,
                ("Dùng thử", () => ShowNextIntroduction(pending, index + 1, resumeAfter)));
        }
    }
}
