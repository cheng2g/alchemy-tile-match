using System;
using System.Collections;
using System.Collections.Generic;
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
        /// <summary>Cạnh ngang khung Tile ở tỉ lệ 1 (pixel của Canvas 1080 × 1920).</summary>
        private const float TileBaseSide = 150f;
        /// <summary>Tile vẽ nhỏ hơn khung một chút để thấy khe giữa các Tile.</summary>
        private const float TileFill = 0.92f;
        /// <summary>
        /// Kích thước 1 ô của lưới level ở tỉ lệ 1 = đúng phần hình thật của 1 Tile, nên hai Tile cách nhau 1 ô thì chạm sát nhau
        /// như trên tool xếp level (trước đây ô 150 × 190 lớn hơn Tile nên Tile bị tách rời).
        /// </summary>
        public static readonly Vector2 CellSize = new Vector2(
            TileBaseSide * TileFill * (204f / 222f),
            TileBaseSide * TileFill * (236f / 222f) * (218f / 236f));
        private const float MinComfortableScale = 0.7f;
        private const float TraySpacing = 8f;
        private const float MatchDuration = 0.25f;
        private const float LayerOffset = 6f;
        /// <summary>Tile chồng trong Reserve nhích lên theo tỉ lệ chiều cao Tile để còn thấy Tile bên dưới.</summary>
        private const float ReserveStackOffset = 0.22f;

        // Vị trí 7 ô trong ảnh Tray Figma (UI_Tray_SevenSlots.png, 1839 × 463 pixel).
        private const float TrayArtWidth = 1839f;
        private const float TrayArtSlotStart = 127f;
        private const float TrayArtSlotWidth = 204f;
        private const float TrayArtSlotPitch = 228f;
        private const float TrayArtSlotTop = 92f;
        private const float TrayArtSlotBottom = 323f;
        private const float TrayArtHeight = 463f;
        /// <summary>
        /// Ảnh Tray 8 ô (UI_Tray_EightSlots.png, Figma 516:11296, 2067 × 463): cùng mật độ pixel, cùng vị trí ô với ảnh 7 ô
        /// (ô đầu x = 127, bước 228, ô 204, y 92–323), chỉ rộng hơn. Ô thứ 8 có sẵn chữ "+1" trong ảnh.
        /// </summary>
        private const float TrayArtEightWidth = 2067f;
        /// <summary>Tỉ lệ cao/rộng của khung Tile Figma (UI_Tile_Normal.png 222 × 236): Tile hơi cao hơn rộng.</summary>
        private const float TileAspect = 236f / 222f;
        /// <summary>Phần hình thật trong ảnh khung Tile (bỏ lề trong suốt và bóng): rộng 204/222, cao 218/236.</summary>
        private const float TileArtContentWidth = 204f / 222f;
        private const float TileArtContentHeight = 218f / 236f;
        /// <summary>Phần hình thật của Tile chiếm gần kín ô đậm của ảnh Tray.</summary>
        private const float TraySlotFill = 0.98f;

        [Header("Hiển thị")]
        [SerializeField] private Text levelTitleText;
        [SerializeField] private Text infoText;
        [SerializeField] private RectTransform boardArea;
        [SerializeField] private RectTransform trayArea;
        [SerializeField] private RectTransform[] traySlots;
        [Tooltip("Ảnh Tray 7 ô từ Figma; khi Extra Slot có hiệu lực thì đổi sang trayArtEightSlots (thiếu ảnh 8 ô thì dùng khung thường).")]
        [SerializeField] private Image trayArt;
        [SerializeField] private Image trayFallback;
        [Tooltip("Ảnh Tray 8 ô (Extra Slot) từ Figma, ô thứ 8 có chữ \"+1\". Chỉ hiện khi Extra Slot có hiệu lực trong Level.")]
        [SerializeField] private Sprite trayArtEightSlots;
        [Tooltip("Tray 8 ô: scale cả khung Tray (ảnh + ô) để vừa màn hình (phương án A, docs/EXTRA_SLOT_TRAY.md).")]
        [SerializeField] private float extraSlotTrayScale = 0.9f;
        [SerializeField] private RectTransform tileLayer;
        [SerializeField] private TileView tilePrefab;
        [SerializeField] private MessagePopup popup;
        [Tooltip("Nút Settings góc phải trên (Figma): mở popup Settings và tạm dừng Level.")]
        [SerializeField] private Button pauseButton;
        [SerializeField] private SettingsPopup settingsPopup;
        [Tooltip("Nút Back góc trái trên: hỏi xác nhận rồi rời Level (mất 1 Life).")]
        [SerializeField] private Button backButton;
        [Tooltip("Icon trái tim vỡ cho popup rời Level / thua (ICO_Life_Broken).")]
        [SerializeField] private Sprite lifeBrokenIcon;
        [Tooltip("Hướng dẫn chơi trực tiếp ở Level 1 (bàn tay chỉ 3 Tile cùng loại), hiện lần đầu.")]
        [SerializeField] private BoardTutorial boardTutorial;
        [Tooltip("Màn \"Booster Unlocked!\" (Figma màn 09–13). Thiếu thì dùng popup thông báo.")]
        [SerializeField] private BoosterUnlockPopup boosterUnlockPopup;

        [Header("Booster")]
        [SerializeField] private RectTransform[] reserveSlots;
        [Tooltip("Theo thứ tự Booster trong GameDatabase: Undo, Shuffle, Reserve, Magic Match, Extra Slot.")]
        [SerializeField] private BoosterButtonView[] boosterButtons;

        [Header("Animation (docs/ANIMATION_SPEC.md)")]
        [Tooltip("Tia lửa tại ô Tile vừa trống; thông số trong Assets/Resources/GameFeelConfig.asset.")]
        [SerializeField] private SparkPool sparkPool;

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
            if (sparkPool == null) Debug.LogWarning("[Gameplay] Chưa gán SparkPool: không có tia lửa khi lấy Tile. Chạy Tools > Alchemy Tile Match > Rebuild Gameplay Scene.");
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
            // Thua mà chưa xác nhận bỏ cuộc (thoát ứng dụng, chuyển scene) vẫn bị trừ Life đúng luật.
            if (session != null && session.State == LevelState.Failed) LoseLifeOnce();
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
                popup?.Show("Đã qua hết màn", $"Bạn đã hoàn thành cả {progress.FinalLevel} màn.",
                    ("Về trang chủ", GoToMainMenu));
                return;
            }

            if (lives != null && !lives.HasLife)
            {
                SetTexts("Hết mạng", "");
                LifePopups.ShowOutOfLives(popup, lives, LoadCurrentLevel, GoToMainMenu);
                return;
            }

            levelNumber = progress.CurrentLevel;
            var errors = new List<string>();
            if (!LevelLoader.TryLoad(levelNumber, GameServices.Database, out levelDefinition, errors))
            {
                foreach (string error in errors) Debug.LogError($"[Level {levelNumber}] {error}");
                ShowError($"Màn {levelNumber} có lỗi dữ liệu ({errors.Count} lỗi). Xem Console.");
                return;
            }
            StartSession();
        }

        /// <summary>Tạo lượt chơi mới từ LevelDefinition đã nạp (dùng cho cả Retry).</summary>
        private void StartSession()
        {
            if (session != null) session.StateChanged -= HandleStateChanged;
            StopAllCoroutines();
            boardTutorial?.Cancel();
            popup?.Hide();
            rewardsGranted = false;
            lifeLostThisSession = false;
            GameServices.Audio?.PlayMusic(MusicId.Gameplay); // bật lại nhạc nền khi Chơi lại (thắng/thua đã tắt)

            session = new LevelSession(levelDefinition);
            session.StateChanged += HandleStateChanged;
            BuildViews();
            session.Start();
            GameAnalytics.LevelStart(levelNumber);
            GameServices.DailyTasks?.Report(DailyTaskType.PlayLevel); // nhiệm vụ "Chơi 1 Level": tính lúc vào Level (cả Chơi lại)
            RefreshInfo();
            RefreshBoosters();
            if (session.State == LevelState.Failed) HandleStateChanged(LevelState.Failed);
            else
            {
                ShowTutorialIfNeeded();
                ShowBoosterIntroductions();
            }
        }

        /// <summary>Tạo lại toàn bộ TileView, tính tỉ lệ để Board vừa khung và xếp các ô Tray.</summary>
        private void BuildViews()
        {
            foreach (TileView view in views.Values)
                if (view != null) Destroy(view.gameObject);
            views.Clear();
            trayVisual.Clear();
            waitingToFly.Clear();
            if (sparkPool != null) sparkPool.Clear();

            if (tilePrefab == null || tileLayer == null || boardArea == null)
            {
                Debug.LogError("[Gameplay] Thiếu tham chiếu tilePrefab/tileLayer/boardArea. Chạy Tools > Alchemy Tile Match > Rebuild Gameplay Scene.");
                return;
            }

            Canvas.ForceUpdateCanvases(); // đảm bảo kích thước khung đã đúng trước khi tính bố cục
            ApplyTrayFrame(); // Level mới / Retry: Tray về 7 ô trước khi tính cỡ Tile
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
            SetTexts($"Màn {levelNumber}", null);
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
                ? (trayArea.rect.width - TraySpacing * (slotCount - 1)) / (TileBaseSide * TileFill * slotCount)
                : 1f;
            boardScale = Mathf.Min(boardScale, trayLimit);
            if (trayArt != null && trayArt.sprite != null && trayArea != null)
            {
                // Tile phải vừa ô của ảnh Tray (Board và Tray cùng cỡ Tile).
                float artScale = trayArea.rect.width / TrayArtWidth;
                float slotWidth = TrayArtSlotWidth * artScale * TraySlotFill;
                float slotHeight = (TrayArtSlotBottom - TrayArtSlotTop) * artScale * TraySlotFill;
                // Khung Tile có lề trong suốt; phóng khung sao cho phần hình thật vừa ô.
                float maxSide = Mathf.Min(slotWidth / TileArtContentWidth, slotHeight / TileArtContentHeight / TileAspect);
                boardScale = Mathf.Min(boardScale, maxSide / (TileBaseSide * TileFill));
            }
            // Cỡ Tile theo bề ngang khung; khoảng cách giữa các Tile theo lưới CellSize (= hình thật của Tile).
            float side = TileBaseSide * TileFill * boardScale;
            tileSize = new Vector2(side, side * TileAspect); // đúng tỉ lệ khung Tile Figma, Board và Tray cùng cỡ
        }

        /// <summary>Xếp các ô Tray thành một hàng ở giữa khung Tray; chỉ hiện đúng số ô của Tray.</summary>
        private void LayoutTraySlots()
        {
            if (traySlots == null) return;
            int visible = Mathf.Min(session.TrayCapacity, traySlots.Length);
            if (session.TrayCapacity > traySlots.Length)
                Debug.LogError($"[Gameplay] Tray có {session.TrayCapacity} ô nhưng scene chỉ có {traySlots.Length} ô.");

            bool eightSlotArt = ApplyTrayFrame();
            bool useArt = trayArt != null && trayArt.sprite != null && trayArea != null &&
                          (session.TrayCapacity == LevelSession.DefaultTrayCapacity || eightSlotArt);
            if (trayArt != null) trayArt.enabled = useArt;
            if (trayFallback != null) trayFallback.enabled = !useArt;

            float total = visible * tileSize.x + (visible - 1) * TraySpacing;
            float artScale = trayArea != null ? trayArea.rect.width / (eightSlotArt ? TrayArtEightWidth : TrayArtWidth) : 1f;
            trayTileScale = eightSlotArt ? EightSlotTileScale(artScale * extraSlotTrayScale) : 1f;
            float artCenterY = trayArea != null
                ? trayArea.rect.height * 0.5f - (TrayArtSlotTop + TrayArtSlotBottom) * 0.5f * (trayArea.rect.height / TrayArtHeight)
                : 0f;
            for (int i = 0; i < traySlots.Length; i++)
            {
                RectTransform slot = traySlots[i];
                if (slot == null) continue;
                slot.gameObject.SetActive(i < visible);
                slot.sizeDelta = tileSize;
                Image slotImage = slot.GetComponent<Image>();
                if (slotImage != null) slotImage.enabled = !useArt; // ảnh Tray đã vẽ sẵn ô
                slot.anchoredPosition = useArt
                    ? new Vector2((TrayArtSlotStart + TrayArtSlotWidth * 0.5f + i * TrayArtSlotPitch) * artScale - trayArea.rect.width * 0.5f, artCenterY)
                    : new Vector2(-total * 0.5f + tileSize.x * 0.5f + i * (tileSize.x + TraySpacing), 0f);
            }
        }

        private float trayBaseWidth = -1f;
        /// <summary>Tỉ lệ Tile khi nằm trong Tray: 1, hoặc nhỏ hơn khi Tray 8 ô đã thu nhỏ (người dùng chọn 03/12/2026).</summary>
        private float trayTileScale = 1f;

        /// <summary>
        /// Tray 8 ô thu nhỏ theo extraSlotTrayScale nên ô nhỏ đi: Tile trong Tray thu theo cho phần hình thật vừa ô
        /// (cùng cách tính với ComputeBoardLayout). Tile vốn đã nhỏ hơn ô thì giữ nguyên (tối đa 1).
        /// </summary>
        private float EightSlotTileScale(float shownArtScale)
        {
            if (tileSize.x <= 0f) return 1f;
            float slotWidth = TrayArtSlotWidth * shownArtScale * TraySlotFill;
            float slotHeight = (TrayArtSlotBottom - TrayArtSlotTop) * shownArtScale * TraySlotFill;
            float maxSide = Mathf.Min(slotWidth / TileArtContentWidth, slotHeight / TileArtContentHeight / TileAspect);
            return Mathf.Min(1f, maxSide / tileSize.x);
        }

        /// <summary>Tỉ lệ Tile trong Tray hiện tại (dùng cho test).</summary>
        public float TrayTileScale => trayTileScale;
        private Sprite trayArtSevenSlots;

        /// <summary>
        /// Khung Tray theo sức chứa hiện tại. Tray 8 ô (Extra Slot có hiệu lực, có ảnh 8 ô): đổi sang ảnh 8 ô, nới bề ngang theo
        /// tỉ lệ ảnh (giữ cùng cỡ ô với ảnh 7 ô) rồi scale cả TrayArea (ảnh + ô) theo extraSlotTrayScale để vừa màn hình.
        /// Còn lại: trả về ảnh 7 ô, bề ngang và scale gốc. Đổi tức thì, không animation (chờ người dùng quyết).
        /// Trả về true khi đang dùng ảnh 8 ô.
        /// </summary>
        private bool ApplyTrayFrame()
        {
            if (trayArea == null) return false;
            if (trayBaseWidth < 0f)
            {
                trayBaseWidth = trayArea.sizeDelta.x;
                trayArtSevenSlots = trayArt != null ? trayArt.sprite : null;
            }
            bool eight = session != null && session.TrayCapacity > LevelSession.DefaultTrayCapacity &&
                         trayArt != null && trayArtSevenSlots != null && trayArtEightSlots != null;
            float width = eight ? trayBaseWidth * TrayArtEightWidth / TrayArtWidth : trayBaseWidth;
            trayArea.sizeDelta = new Vector2(width, trayArea.sizeDelta.y);
            float scale = eight ? extraSlotTrayScale : 1f;
            trayArea.localScale = new Vector3(scale, scale, 1f);
            if (trayArt != null && trayArtSevenSlots != null) trayArt.sprite = eight ? trayArtEightSlots : trayArtSevenSlots;
            return eight;
        }

        /// <summary>Tray đang dùng ảnh 8 ô (dùng cho test).</summary>
        public bool IsEightSlotTrayShown => trayArt != null && trayArtEightSlots != null && trayArt.enabled && trayArt.sprite == trayArtEightSlots;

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
            // Hướng dẫn Level 1: chỉ cho chạm đúng Tile đang được chỉ.
            if (boardTutorial != null && boardTutorial.IsActive && !boardTutorial.AllowsTap(tileId))
            {
                Sfx.Play(SoundId.Invalid);
                boardTutorial.NudgeWrongTap();
                return;
            }
            BoardTile tile = session.GetTile(tileId);
            bool fromReserve = tile != null && tile.State == TileState.Reserved;
            SelectionResult result = fromReserve ? session.TryReturnFromReserve(tileId) : session.TrySelect(tileId);
            if (!result.Accepted)
            {
                if (result.RejectReason == SelectionRejectReason.TileNotSelectable ||
                    result.RejectReason == SelectionRejectReason.GluePartnerNotSelectable)
                    Sfx.Play(SoundId.Invalid);
                return;
            }
            Sfx.Play(SoundId.TileSelect);
            boardTutorial?.NotifyTapped(tileId);
            StartCoroutine(PlaySelection(result, fromReserve));
        }

        /// <summary>
        /// Phát animation từng bước theo đúng thứ tự logic (luồng SelectionStep giữ nguyên).
        /// Luật đã xử lý xong trong LevelSession trước khi hàm này chạy, nên khi nước đi không kết thúc Level thì
        /// mở thao tác ngay (CompleteProcessing) và cho animation chạy song song: người chơi chạm tiếp không phải chờ Tile bay
        /// (cách A, người dùng duyệt 01/12/2026). Nước đi làm thắng/thua thì vẫn chờ animation xong mới mở popup.
        /// </summary>
        private IEnumerator PlaySelection(SelectionResult result, bool fromReserve = false)
        {
            bool endsLevel = result.Outcome != LevelState.Playing;
            // Nhiệm vụ "Ghép Tile": mỗi bộ ghép 3 tính 3 Tile (cả ghép do Magic Match).
            foreach (SelectionStep matchStep in result.Steps)
                if (matchStep.Kind == SelectionStepKind.Matched)
                    GameServices.DailyTasks?.Report(DailyTaskType.MatchTiles, matchStep.Tiles.Count);
            if (!endsLevel) session.CompleteProcessing();
            RefreshBoardVisuals();
            RefreshBoosters();
            GameFeelConfig feel = GameFeelConfig.Current;
            // Tile của các bước bay sau (Tile thứ hai của nhóm Glue) đứng yên trên Board tới lượt bay của nó.
            foreach (SelectionStep step in result.Steps)
                if (step.Kind == SelectionStepKind.MovedToTray)
                    foreach (BoardTile tile in step.Tiles)
                    {
                        waitingToFly.Add(tile);
                        if (views.TryGetValue(tile.Id, out TileView waitingView)) waitingView.SetInteractable(false);
                    }

            IReadOnlyList<SelectionStep> steps = result.Steps;
            var launchedSteps = new HashSet<SelectionStep>();
            for (int stepIndex = 0; stepIndex < steps.Count; stepIndex++)
            {
                SelectionStep step = steps[stepIndex];
                if (step.Kind == SelectionStepKind.MovedToTray)
                {
                    if (launchedSteps.Contains(step)) continue; // đã bay cùng Tile đầu của nhóm Glue
                    // Nhóm Glue: cả 2 Tile bay cùng lúc (người dùng 03/12/2026: Tile thứ hai rơi sau trông không mượt).
                    // Gom các bước "vào Tray" của cùng lượt chạm, kể cả khi Tile đầu vừa tạo một bộ ghép 3 ở giữa.
                    var flying = new List<BoardTile>();
                    for (int j = stepIndex; j < steps.Count; j++)
                    {
                        SelectionStep move = steps[j];
                        if (move.Kind == SelectionStepKind.Matched) continue;
                        if (move.Kind != SelectionStepKind.MovedToTray) break;
                        launchedSteps.Add(move);
                        foreach (BoardTile tile in move.Tiles)
                        {
                            waitingToFly.Remove(tile);
                            // Đã bị Undo trước lượt bay (Tile đã về Board): không bay, giữ bấm được.
                            if (tile.State != TileState.Selected && tile.State != TileState.Removed) continue;
                            if (!views.TryGetValue(tile.Id, out TileView view)) continue;
                            view.SetGlued(false);
                            view.SetBlocked(false);
                            view.SetInteractable(false);
                            view.transform.SetAsLastSibling();
                            if (!fromReserve) EmitSparks(view);
                            // Tile vào Tray rồi ghép ngay trong cùng lượt: không còn trong session.Tray, giữ chỗ theo snapshot.
                            if (tile.State == TileState.Removed) InsertArrivingMatchedTile(tile, move.TraySnapshot);
                            flying.Add(tile);
                        }
                    }
                    LayoutTray(flying);
                    if (fromReserve) LayoutReserve();
                    yield return WaitArrived(flying);
                    if (AnyInTray(flying)) Sfx.Play(SoundId.TileMoveToTray); // lúc Tile chạm Tray (bỏ qua nếu đã bị Undo)
                }
                else if (step.Kind == SelectionStepKind.ReturnedToBoard)
                {
                    foreach (BoardTile tile in step.Tiles)
                        if (views.TryGetValue(tile.Id, out TileView view))
                        {
                            view.SetInteractable(true);
                            view.SetBaseScale(1f); // về Board: cỡ Tile như Board
                            view.MoveTo(BoardPosition(tile), feel.tileShiftDuration);
                        }
                    LayoutTray(null);
                    yield return WaitArrived(step.Tiles);
                    RestoreBoardDrawOrder();
                    RefreshBoardVisuals();
                }
                else if (step.Kind == SelectionStepKind.MovedToReserve)
                {
                    foreach (BoardTile tile in step.Tiles)
                        if (views.TryGetValue(tile.Id, out TileView view))
                        {
                            view.SetInteractable(true);
                            view.transform.SetAsLastSibling();
                        }
                    LayoutReserve();
                    LayoutTray(null);
                    yield return WaitArrived(step.Tiles);
                }
                else if (step.Kind == SelectionStepKind.Shuffled)
                {
                    foreach (BoardTile tile in step.Tiles)
                        if (views.TryGetValue(tile.Id, out TileView view))
                        {
                            HerbDefinition herb = GameServices.Database.GetHerb(tile.HerbId);
                            view.SetHerb(herb?.icon, herb?.displayName ?? tile.HerbId);
                        }
                    yield return Tween.Wait(MatchDuration);
                }
                else if (step.Kind == SelectionStepKind.TrayExpanded)
                {
                    LayoutTraySlots();
                    LayoutTray(null);
                }
                else
                {
                    yield return WaitArrived(step.Tiles); // Tile cuối của bộ 3 phải chạm Tray trước khi ghép
                    Sfx.Play(SoundId.Match3);
                    // Chỉ một tiếng khi ghép 3 (Match3 thật); HerbCollect là âm tạm nên không phát chồng lên.
                    var routines = new List<Coroutine>();
                    foreach (BoardTile tile in step.Tiles)
                        if (views.TryGetValue(tile.Id, out TileView view) && view.gameObject.activeSelf)
                            routines.Add(StartCoroutine(view.PlayMatched(MatchDuration)));
                    foreach (Coroutine routine in routines) yield return routine;
                    LayoutTray(null); // bộ 3 biến mất xong mới dồn chỗ trống
                }
            }
            RefreshBoardVisuals();
            RefreshInfo();
            if (endsLevel) session.CompleteProcessing();
            RefreshBoosters();
        }

        /// <summary>Chờ các Tile tới đích (không cấp phát mỗi frame).</summary>
        private IEnumerator WaitArrived(IReadOnlyList<BoardTile> tiles)
        {
            while (true)
            {
                bool moving = false;
                foreach (BoardTile tile in tiles)
                    if (views.TryGetValue(tile.Id, out TileView view) && view.IsMoving) { moving = true; break; }
                if (!moving) yield break;
                yield return null;
            }
        }

        private static bool AnyInTray(IReadOnlyList<BoardTile> tiles)
        {
            foreach (BoardTile tile in tiles)
                if (tile.State == TileState.Selected || tile.State == TileState.Removed) return true;
            return false;
        }

        /// <summary>Tia lửa ở đáy ô Tile vừa rời Board (ANIMATION_SPEC 1.2).</summary>
        private void EmitSparks(TileView view)
        {
            if (sparkPool == null) return;
            Vector2 bottom = view.Rect.anchoredPosition - new Vector2(0f, view.Rect.rect.height * 0.5f);
            sparkPool.Emit(tileLayer.TransformPoint(bottom));
        }

        // ---------------- Tray hiển thị ----------------
        // Vì animation chạy song song (nhiều lượt chạm chồng nhau), vị trí Tile trong Tray không lấy từ snapshot cũ
        // mà từ trayVisual: thứ tự Tile đang hiện trong Tray. Tile thường luôn theo đúng thứ tự session.Tray;
        // Tile đã bị ghép nhưng chưa chạy xong hiệu ứng ghép thì giữ ô của nó để bộ 3 biến mất tại chỗ rồi mới dồn.

        private readonly List<BoardTile> trayVisual = new List<BoardTile>();
        private readonly List<BoardTile> trayMerge = new List<BoardTile>();
        private readonly List<BoardTile> trayLaunched = new List<BoardTile>();
        /// <summary>Tile đã vào Tray theo logic nhưng chưa tới lượt bay (nhóm Glue bay lần lượt): chưa xếp ô.</summary>
        private readonly HashSet<BoardTile> waitingToFly = new HashSet<BoardTile>();

        /// <summary>Tile đã bị ghép (logic) nhưng còn hiện trên màn hình (chưa ghép xong hoặc đang chạy hiệu ứng ghép).</summary>
        private bool IsMatchPending(BoardTile tile) =>
            tile.State == TileState.Removed && views.TryGetValue(tile.Id, out TileView view) && view.gameObject.activeSelf;

        /// <summary>Gộp thứ tự cũ với session.Tray: giữ chỗ Tile đang chờ ghép, các chỗ còn lại theo đúng thứ tự logic.</summary>
        private void RebuildTrayVisual()
        {
            trayLaunched.Clear();
            foreach (BoardTile tile in session.Tray)
                if (!waitingToFly.Contains(tile)) trayLaunched.Add(tile);

            trayMerge.Clear();
            int next = 0;
            foreach (BoardTile tile in trayVisual)
            {
                if (IsMatchPending(tile)) trayMerge.Add(tile);
                else if (next < trayLaunched.Count) trayMerge.Add(trayLaunched[next++]);
            }
            while (next < trayLaunched.Count) trayMerge.Add(trayLaunched[next++]);
            trayVisual.Clear();
            trayVisual.AddRange(trayMerge);
        }

        /// <summary>Tile bay vào rồi bị ghép ngay trong cùng lượt: chèn vào ngay sau Tile đứng trước nó trong snapshot.</summary>
        private void InsertArrivingMatchedTile(BoardTile tile, IReadOnlyList<BoardTile> snapshot)
        {
            if (trayVisual.Contains(tile)) return;
            int indexInSnapshot = -1;
            for (int i = 0; i < snapshot.Count; i++) if (snapshot[i] == tile) { indexInSnapshot = i; break; }
            int insertAt = trayVisual.Count;
            if (indexInSnapshot == 0) insertAt = 0;
            else if (indexInSnapshot > 0)
            {
                int before = trayVisual.IndexOf(snapshot[indexInSnapshot - 1]);
                if (before >= 0) insertAt = before + 1;
            }
            trayVisual.Insert(insertAt, tile);
        }

        /// <summary>
        /// Đưa mọi Tile trong Tray tới đúng ô. Tile trong "arriving" bay (X ease-out, Y ease-in, ANIMATION_SPEC 1.1),
        /// Tile khác dồn chỗ. Gọi lại nhiều lần an toàn: Tile đang tới đúng ô thì không bị khởi động lại.
        /// </summary>
        private void LayoutTray(IReadOnlyList<BoardTile> arriving)
        {
            RebuildTrayVisual();
            GameFeelConfig feel = GameFeelConfig.Current;
            int slots = Mathf.Min(session.TrayCapacity, traySlots != null ? traySlots.Length : 0);
            // Hiếm: chạm rất nhanh khi Tray gần đầy làm số Tile hiện (kể cả bộ 3 đang ghép) vượt số ô.
            // Khi đó bộ 3 đang ghép đứng yên tại chỗ, các Tile còn lại xếp theo đúng thứ tự session.Tray.
            bool overflow = trayVisual.Count > slots;
            IReadOnlyList<BoardTile> order = overflow ? trayLaunched : trayVisual;
            for (int i = 0; i < order.Count; i++)
                MoveTileToSlot(order[i], i, arriving, feel);
            if (overflow && arriving != null)
                foreach (BoardTile tile in arriving)
                    if (IsMatchPending(tile))
                        MoveTileToSlot(tile, Mathf.Min(trayVisual.IndexOf(tile), slots - 1), arriving, feel);
        }

        private void MoveTileToSlot(BoardTile tile, int slot, IReadOnlyList<BoardTile> arriving, GameFeelConfig feel)
        {
            if (!views.TryGetValue(tile.Id, out TileView view)) return;
            bool fly = false;
            if (arriving != null)
                foreach (BoardTile candidate in arriving)
                    if (candidate == tile) { fly = true; break; }
            view.SetBaseScale(trayTileScale);
            view.MoveTo(TrayPosition(slot), fly ? feel.tileFlyDuration : feel.tileShiftDuration,
                fly ? TileView.MoveStyle.Fly : TileView.MoveStyle.Shift);
        }

        /// <summary>Tile đang hiện trong Tray theo thứ tự ô (dùng cho test).</summary>
        public IReadOnlyList<BoardTile> TrayVisual => trayVisual;

        /// <summary>Vị trí ô Tray thứ index trong lớp Tile (dùng cho test).</summary>
        public Vector2 GetTraySlotPosition(int index) => TrayPosition(index);

        /// <summary>TileView của một Tile (dùng cho test).</summary>
        public TileView GetView(string tileId) => views.TryGetValue(tileId, out TileView view) ? view : null;

        /// <summary>Còn Tile nào đang di chuyển hoặc đang chạy hiệu ứng ghép (dùng cho test).</summary>
        public bool IsAnimating
        {
            get
            {
                if (session == null) return false;
                foreach (KeyValuePair<string, TileView> pair in views)
                    if (pair.Value != null && pair.Value.IsMoving) return true;
                foreach (BoardTile tile in session.Tiles)
                    if (IsMatchPending(tile)) return true;
                return false;
            }
        }

        /// <summary>Cập nhật lớp tối cho Tile bị che và viền Glue.</summary>
        private void RefreshBoardVisuals()
        {
            foreach (BoardTile tile in session.Tiles)
            {
                if (!tile.IsOnBoard || !views.TryGetValue(tile.Id, out TileView view)) continue;
                view.SetBlocked(!session.CanSelect(tile), animate: true); // hết bị che thì sáng dần
                view.SetGlued(tile.GluePartner != null);
            }
        }

        /// <summary>Phản ứng khi trạng thái Level đổi: hiện popup Thắng/Thua.</summary>
        private void HandleStateChanged(LevelState state)
        {
            switch (state)
            {
                case LevelState.Win:
                    GameServices.Audio?.PlayMusic(MusicId.None); // tắt nhạc nền để nghe rõ nhạc thắng
                    Sfx.Play(SoundId.LevelComplete);
                    GameAnalytics.LevelEnd(levelNumber, "win");
                    GrantWinRewards();
                    ShowLevelComplete();
                    break;
                case LevelState.Failed:
                    GameServices.Audio?.PlayMusic(MusicId.None); // tắt nhạc nền để nghe rõ nhạc thua
                    Sfx.Play(SoundId.LevelFailed);
                    GameAnalytics.LevelEnd(levelNumber, "fail");
                    Sfx.Vibrate();
                    ShowOutOfSpace();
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
            GameServices.DailyTasks?.Report(DailyTaskType.CompleteLevels); // nhiệm vụ "Hoàn thành Level"
            GameServices.SubmitRankingScore(); // Ranking: điểm = số Level đã thắng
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
            popup?.Show("Tạm dừng", $"Màn {levelNumber}", ("Tiếp tục", ResumeFromPause), ("Rời màn", ConfirmLeave));
        }

        private void ResumeFromPause()
        {
            popup?.Hide();
            session?.Resume();
        }

        private void GoToMainMenu() => GameServices.Scenes?.Load(SceneNames.MainMenu);

        /// <summary>
        /// Popup "Level Complete" (Figma "Win / Level Complete — Collected herbs"), bỏ lọ thuốc trang trí: nhãn "Đã thu thập",
        /// lưới Herb ×số lượng, Gold thưởng (hàng xu "+gold" dưới nhãn "Phần thưởng"), nút "Tiếp tục" về Home.
        /// </summary>
        private void ShowLevelComplete()
        {
            if (popup == null) return;
            var items = new List<MessagePopup.Item>();
            foreach (KeyValuePair<string, int> herb in session.CollectedHerbs)
            {
                HerbDefinition definition = GameServices.Database.GetHerb(herb.Key);
                // Herb mở khóa đúng ở Level vừa thắng thì gắn "MỚI" (Level đã thắng không chơi lại nên chỉ hiện 1 lần).
                bool isNew = definition != null && definition.unlockLevel == levelNumber;
                items.Add(new MessagePopup.Item(definition?.icon, herb.Value, definition?.displayName ?? herb.Key, isNew));
            }
            int gold = GameServices.Database != null ? GameServices.Database.LevelWinGold : 0;
            string bodyWhenNoItems = items.Count == 0 ? "Không ghép được Herb nào." : string.Empty;
            // Bố cục Figma "Gold reward" (02/12/2026): nhãn "Phần thưởng" + hàng xu "+gold" (số lấy từ LevelWinGold, không gán cứng),
            // rồi "Đã thu thập" + lưới Herb. Không có lọ thuốc trang trí trên đỉnh bảng (người dùng bỏ 01/12/2026).
            popup.ShowLevelReward("Hoàn thành màn", gold, bodyWhenNoItems, items,
                new MessagePopup.ButtonSpec("Tiếp tục", ShouldOpenWorkshopAfterWin() ? OpenWorkshopForTutorial : GoToMainMenu));
        }

        /// <summary>
        /// Vừa thắng Level mở Workshop (Level 5) mà chưa xem hướng dẫn pha chế: "Tiếp tục" đưa thẳng vào Workshop để hướng dẫn pha chế
        /// chạy ngay, cho người chơi biết Workshop đã mở (người dùng 03/12/2026).
        /// </summary>
        private bool ShouldOpenWorkshopAfterWin()
        {
            GameDatabase database = GameServices.Database;
            PlayerProgress progress = GameServices.Progress;
            return database != null && progress != null && levelNumber == database.WorkshopUnlockLevel &&
                   progress.HighestCompletedLevel >= database.WorkshopUnlockLevel && !progress.BrewTutorialDone;
        }

        private void OpenWorkshopForTutorial() => WorkshopNavigation.Open(WorkshopTab.Brew);

        /// <summary>
        /// Popup "Hết chỗ!" (Figma "Lose / Out of Space"): "Chơi tiếp · 250" (chỉ khi còn dùng được trong lượt này)
        /// và "Bỏ cuộc" (đỏ). Bỏ cuộc hoặc X → popup xác nhận mất 1 Life.
        /// </summary>
        private void ShowOutOfSpace()
        {
            if (popup == null) return;
            var buttons = new List<MessagePopup.ButtonSpec>(2);
            if (session != null && session.CanPlayOn)
                buttons.Add(new MessagePopup.ButtonSpec($"Chơi tiếp · {LevelSession.PlayOnCost}", PlayOn));
            buttons.Add(new MessagePopup.ButtonSpec("Bỏ cuộc", ShowConfirmGiveUp, MessagePopup.ButtonStyle.Red));
            popup.Present("Hết chỗ!", "Khay đã đầy.\nHerb trong lượt này sẽ không được nhận.", null, null, null,
                buttons.ToArray(), ShowConfirmGiveUp);
        }

        /// <summary>
        /// Chơi tiếp (người dùng xác nhận 07/12/2026): trả 250 Gold, 3 Tile ngoài cùng bên phải bay lên Reserve, không mất Life.
        /// Không đủ Gold thì báo rồi quay lại popup thua; không có nút "Đến Shop" vì rời Level là bỏ lượt chơi.
        /// </summary>
        private void PlayOn()
        {
            PlayerProgress progress = GameServices.Progress;
            if (session == null || progress == null || !session.CanPlayOn) return;
            if (!progress.TrySpendGold(LevelSession.PlayOnCost))
            {
                Sfx.Play(SoundId.Invalid);
                popup.Present("Không đủ vàng",
                    $"Cần {LevelSession.PlayOnCost} vàng, bạn đang có {progress.Gold} vàng.",
                    LifePopups.FindIcon("ICO_Coin"), null, null,
                    new[] { new MessagePopup.ButtonSpec("Đã hiểu", ShowOutOfSpace) }, ShowOutOfSpace);
                return;
            }
            popup.Hide();
            GameAnalytics.PlayOn(levelNumber, LevelSession.PlayOnCost);
            GameServices.Audio?.PlayMusic(MusicId.Gameplay); // nhạc nền đã tắt lúc thua
            StartCoroutine(PlaySelection(session.TryPlayOn()));
        }

        /// <summary>Popup "Bạn chắc chứ?" (Figma "Lose / Confirm Give Up"): tim vỡ, nút "Rời đi" (đỏ) trừ 1 Life rồi về Home.</summary>
        private void ShowConfirmGiveUp()
        {
            if (popup == null) return;
            popup.PresentWarning("Bạn chắc chứ?", "Bạn sẽ mất 1 mạng!", lifeBrokenIcon,
                new[] { new MessagePopup.ButtonSpec("Rời đi", () => { LoseLifeOnce(); GoToMainMenu(); }, MessagePopup.ButtonStyle.Red) },
                ShowOutOfSpace);
        }

        /// <summary>
        /// Hướng dẫn chơi trực tiếp lần đầu ở Level 1: chọn 3 Tile cùng loại đang chọn được rồi để BoardTutorial chỉ từng Tile.
        /// Không có đủ 3 Tile như vậy thì bỏ qua (không chặn người chơi). Xem xong mới đánh dấu đã xem.
        /// </summary>
        private void ShowTutorialIfNeeded()
        {
            PlayerProgress progress = GameServices.Progress;
            if (boardTutorial == null || progress == null || progress.TutorialDone || levelNumber != 1) return;
            List<string> targets = PickTutorialTargets();
            if (targets.Count < 3) return;
            boardTutorial.Begin(targets,
                id => views.TryGetValue(id, out TileView view) && view != null ? (RectTransform)view.transform : null,
                progress.MarkTutorialDone, trayArea);
        }

        /// <summary>3 Tile cùng loại đang chọn được (ưu tiên loại của Tile chọn được đầu tiên); rỗng nếu không có.</summary>
        private List<string> PickTutorialTargets()
        {
            var result = new List<string>();
            foreach (BoardTile first in session.Tiles)
            {
                if (first.State != TileState.Selectable || first.GluePartner != null) continue;
                result.Clear();
                foreach (BoardTile tile in session.Tiles)
                    if (tile.State == TileState.Selectable && tile.GluePartner == null && tile.HerbId == first.HerbId)
                    {
                        result.Add(tile.Id);
                        if (result.Count == 3) return result;
                    }
            }
            result.Clear();
            return result;
        }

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
            Action stay = () =>
            {
                popup.Hide();
                if (paused) session?.Resume();
            };
            popup?.PresentWarning("Rời màn?", "Bạn sẽ mất 1 mạng\nvà Herb của lượt chơi này.", lifeBrokenIcon,
                new[]
                {
                    new MessagePopup.ButtonSpec("Ở lại", stay),
                    new MessagePopup.ButtonSpec("Rời đi", () => { GameAnalytics.LevelEnd(levelNumber, "quit"); LoseLifeOnce(); GoToMainMenu(); }, MessagePopup.ButtonStyle.Red)
                },
                stay);
        }

        /// <summary>
        /// Dòng thông tin dưới tên Level: không hiện "Tile còn lại" và danh sách Herb (người dùng bỏ 01/12/2026).
        /// Chỉ còn dùng để báo lỗi Level (ShowError) nên khi chơi thì để trống.
        /// </summary>
        private void RefreshInfo()
        {
            if (session == null) return;
            SetTexts(null, "");
        }

        private void SetTexts(string title, string info)
        {
            if (title != null && levelTitleText != null) levelTitleText.text = title;
            if (info != null && infoText != null) infoText.text = info;
        }

        private void ShowError(string message)
        {
            SetTexts("Lỗi màn", message);
            popup?.Show("Không mở được màn", message, ("Về trang chủ", GoToMainMenu));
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

        /// <summary>
        /// Di chuyển các Tile trong Reserve tới đúng cột (không chờ; Tile đã đúng chỗ thì đứng yên). Tile chồng lên nhau
        /// được nhích lên như Layer trên Board; Tile bên dưới bị làm tối. Tile cất sau đã được vẽ trên Tile cất trước.
        /// </summary>
        private void LayoutReserve()
        {
            if (reserveSlots == null || session == null) return;
            float duration = GameFeelConfig.Current.tileShiftDuration;
            foreach (BoardTile tile in session.Reserve)
            {
                RectTransform slot = tile.ReserveSlot < reserveSlots.Length ? reserveSlots[tile.ReserveSlot] : null;
                if (slot == null || !views.TryGetValue(tile.Id, out TileView view)) continue;
                view.SetBaseScale(1f); // ô Reserve cùng cỡ Tile Board
                view.SetBlocked(session.IsCoveredInReserve(tile), animate: true);
                Vector2 stack = new Vector2(0f, session.ReserveDepth(tile) * tileSize.y * ReserveStackOffset);
                view.MoveTo(ToTileLayer(slot, slot.rect.center) + stack, duration);
            }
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
            TryStartBoosterTutorial();
        }

        /// <summary>
        /// Hướng dẫn dùng thử Booster (người dùng 03/12/2026, học theo game mẫu): Booster mới mở còn lượt tặng mà chưa dùng lần nào thì
        /// chờ tới lúc nó có tác dụng (ví dụ Undo cần đã có Tile trong Tray, Reserve chờ Tray có 3 Tile), rồi phủ tối màn, chỉ sáng nút
        /// Booster, bàn tay chỉ vào nút kèm lời nhắc. Người chơi bấm nút thì dùng Booster và xong hướng dẫn. Mỗi Booster chỉ 1 lần.
        /// </summary>
        private float boosterTutorialCheckTimer;

        /// <summary>Kiểm tra lại định kỳ (ví dụ sau khi đóng popup Settings, Level tiếp tục mà không có nước đi mới).</summary>
        private void Update()
        {
            boosterTutorialCheckTimer -= Time.unscaledDeltaTime;
            if (boosterTutorialCheckTimer > 0f) return;
            boosterTutorialCheckTimer = 0.3f;
            TryStartBoosterTutorial();
        }

        private void TryStartBoosterTutorial()
        {
            if (boardTutorial == null || boardTutorial.IsActive || boosters == null || boosterButtons == null) return;
            if (session == null || session.State != LevelState.Playing) return;
            if ((popup != null && popup.IsOpen) || (boosterUnlockPopup != null && boosterUnlockPopup.IsOpen)) return;
            IReadOnlyList<BoosterDefinition> definitions = GameServices.Database.Boosters;
            for (int i = 0; i < boosterButtons.Length && i < definitions.Count; i++)
            {
                BoosterDefinition booster = definitions[i];
                if (boosterButtons[i] == null || !boosters.NeedsTutorial(booster) || !ReadyForBoosterTutorial(booster.id)) continue;
                string id = booster.id;
                boardTutorial.BeginBooster(id, (RectTransform)boosterButtons[i].transform, BoosterTutorialMessage(booster),
                    () => boosters.CompleteTutorial(id));
                return;
            }
        }

        /// <summary>Lúc Booster có tác dụng rõ ràng để chỉ. Reserve chờ Tray có đủ 3 Tile để thấy cả 3 Tile được cất đi.</summary>
        private bool ReadyForBoosterTutorial(string boosterId)
        {
            if (!CanUseNow(boosterId)) return false;
            if (boosterId == BoosterIds.Reserve) return session.Tray.Count >= LevelSession.ReserveCapacity;
            return true;
        }

        private static string BoosterTutorialMessage(BoosterDefinition booster)
        {
            switch (booster.id)
            {
                case BoosterIds.Undo: return "Chạm Undo để đưa ô vừa chọn về lại bàn chơi!";
                case BoosterIds.Shuffle: return "Chạm Shuffle để xáo trộn các ô trên bàn chơi!";
                case BoosterIds.Reserve: return "Chạm Reserve để cất 3 ô ra khỏi khay!";
                case BoosterIds.MagicMatch: return "Chạm Magic Match để tự động ghép một bộ 3 ô!";
                case BoosterIds.ExtraSlot: return "Chạm Extra Slot để khay có thêm 1 ô chứa!";
                default: return $"Chạm {booster.displayName} để dùng thử!";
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
            // Đang hướng dẫn Booster khác (hoặc hướng dẫn Level 1): chỉ cho bấm đúng nút được chỉ.
            if (boardTutorial != null && !boardTutorial.AllowsBooster(boosterId))
            {
                Sfx.Play(SoundId.Invalid);
                boardTutorial.NudgeWrongTap();
                return;
            }

            if (!boosters.IsUnlocked(booster))
            {
                ShowInfo(booster.displayName, $"Mở khóa khi vào màn {booster.unlockLevel}.", booster.icon);
                return;
            }
            if (boosters.GetCount(boosterId) <= 0)
            {
                ShowOutOfBooster(booster);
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
            Sfx.Play(SoundId.UseBooster);
            GameAnalytics.BoosterUse(boosterId, levelNumber);
            // Đã dùng thử: xong hướng dẫn (kể cả khi tự bấm trước lúc được chỉ).
            if (boardTutorial != null && boardTutorial.PointedBoosterId == boosterId) boardTutorial.Finish();
            boosters.CompleteTutorial(boosterId);
            GameServices.DailyTasks?.Report(DailyTaskType.UseBooster);
            StartCoroutine(PlaySelection(result));
        }

        private static string BoosterUnavailableReason(string boosterId)
        {
            switch (boosterId)
            {
                case BoosterIds.Undo: return "Không có ô nào để hoàn tác (ô vừa chọn đã được ghép hoặc đã vào Reserve).";
                case BoosterIds.Shuffle: return "Trên bàn chơi không còn đủ loại Herb để xáo.";
                case BoosterIds.Reserve: return "Reserve đang có ô hoặc khay đang trống. Lấy hết ô trong Reserve về khay trước.";
                case BoosterIds.MagicMatch: return "Không còn đủ ô cùng loại để ghép.";
                case BoosterIds.ExtraSlot: return "Extra Slot chỉ dùng được 1 lần mỗi màn.";
                default: return "Không dùng được lúc này.";
            }
        }

        /// <summary>
        /// Popup "Hết Booster" có nút mua ngay trong Level (người dùng xác nhận 03/12/2026): cùng giá và số lượt như Store
        /// (BoosterService.TryBuy). Mua xong đóng popup, chơi tiếp, số lượt trên nút tự cập nhật. Không đủ Gold thì báo,
        /// không có nút "Đến Shop" (rời Level giữa chừng sẽ mất Life).
        /// </summary>
        private void ShowOutOfBooster(BoosterDefinition booster)
        {
            if (popup == null) return;
            bool paused = session != null && session.Pause();
            void Close()
            {
                popup.Hide();
                if (paused) session?.Resume();
            }
            void Buy()
            {
                if (boosters == null) return;
                switch (boosters.TryBuy(booster.id))
                {
                    case BoosterPurchaseResult.Bought:
                        Sfx.Play(SoundId.GoldReceive);
                        Close();
                        break;
                    case BoosterPurchaseResult.NotEnoughGold:
                        Sfx.Play(SoundId.Invalid);
                        int gold = GameServices.Progress?.Gold ?? 0;
                        popup.Present("Không đủ vàng",
                            $"Cần {booster.price} vàng, bạn đang có {gold} vàng.\nBán Potion ở Túi đồ để có thêm vàng.",
                            LifePopups.FindIcon("ICO_Coin"), null, null,
                            new[] { new MessagePopup.ButtonSpec("Đã hiểu", Close) }, Close);
                        break;
                    default:
                        Close();
                        break;
                }
            }
            popup.Present($"Hết {booster.displayName}",
                $"Bạn đã hết lượt {booster.displayName}.\nMua {booster.amountPerPurchase} lượt với {booster.price} vàng?",
                booster.icon, null, null,
                new[]
                {
                    new MessagePopup.ButtonSpec($"Mua · {booster.price}", Buy, MessagePopup.ButtonStyle.Teal,
                        LifePopups.FindIcon("ICO_Coin")),
                    new MessagePopup.ButtonSpec("Đã hiểu", Close, MessagePopup.ButtonStyle.Cream)
                }, Close);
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
                if (boosterUnlockPopup != null) boosterUnlockPopup.Hide();
                else popup.Hide();
                if (resumeAfter) session?.Resume();
                RefreshBoosters();
                return;
            }
            BoosterDefinition booster = pending[index];
            boosters.Introduce(booster.id); // tặng 1 lượt dùng thử (CLAUDE.md mục 6)
            Sfx.Play(SoundId.PotionComplete);
            if (boosterUnlockPopup != null)
            {
                boosterUnlockPopup.Show(booster, () => ShowNextIntroduction(pending, index + 1, resumeAfter));
                return;
            }
            popup.ShowWithIcon($"Booster mới: {booster.displayName}",
                $"{booster.description}\nBạn được tặng {BoosterService.IntroductionGift} lượt dùng thử!", booster.icon,
                ("Dùng thử", () => ShowNextIntroduction(pending, index + 1, resumeAfter)));
        }
    }
}
