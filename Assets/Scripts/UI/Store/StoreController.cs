using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Scene Store (theo Figma "08 / Shop"): mục Boosters, mua bằng Gold, mỗi lần nhận 3 lượt.
    /// Mục Coins (nạp tiền thật) và Lives chưa làm trong bản chạy thử (Life chưa chốt luật).
    /// Popup: Purchase complete, Không đủ Gold.
    /// </summary>
    public sealed class StoreController : MonoBehaviour
    {
        [SerializeField] private StoreBoosterCard[] cards;
        [SerializeField] private MessagePopup popup;
        [SerializeField] private Button workshopNavButton;
        [SerializeField] private Button homeNavButton;
        [SerializeField] private Button inventoryNavButton;
        [Header("Lives (Figma: Refill Lives 250)")]
        [SerializeField] private Button refillLifeButton;
        [SerializeField] private Text refillLifeLabel;
        [Header("Coins (nạp bằng tiền thật — Sắp có)")]
        [SerializeField] private Button[] coinPackButtons;

        private LifeService lives;

        private BoosterService boosters;
        private PlayerProgress progress;
        private GameDatabase database;
        private bool buying;

        /// <summary>Kho Booster (dùng cho test).</summary>
        public BoosterService Boosters => boosters;

        private void Start()
        {
            GameServices.EnsureInitialized();
            progress = GameServices.Progress;
            database = GameServices.Database;
            if (progress == null || database == null)
            {
                Debug.LogError("[Store] Chưa khởi tạo được dữ liệu game.");
                return;
            }
            boosters = new BoosterService(database, progress);
            lives = new LifeService(database, progress);
            refillLifeButton?.onClick.AddListener(() => LifePopups.ShowRefillOffer(popup, lives, Refresh));
            if (coinPackButtons != null)
                foreach (Button pack in coinPackButtons)
                    pack?.onClick.AddListener(() => popup?.Show("Coins", "Mua Gold bằng tiền thật chưa có trong bản chạy thử.\n(Sắp có)", ("Đã hiểu", popup.Hide)));
            progress.Changed += Refresh;

            workshopNavButton?.onClick.AddListener(() => WorkshopNavigation.Open(WorkshopTab.Brew));
            homeNavButton?.onClick.AddListener(() => GameServices.Scenes.Load(SceneNames.MainMenu));
            inventoryNavButton?.onClick.AddListener(() => WorkshopNavigation.Open(WorkshopTab.Inventory));

            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] == null) continue;
                BoosterDefinition booster = i < database.Boosters.Count ? database.Boosters[i] : null;
                cards[i].gameObject.SetActive(booster != null);
                if (booster != null) cards[i].Bind(booster, () => Buy(booster));
            }
            popup?.Hide();
            Refresh();
        }

        private void OnDestroy()
        {
            if (progress != null) progress.Changed -= Refresh;
            workshopNavButton?.onClick.RemoveAllListeners();
            homeNavButton?.onClick.RemoveAllListeners();
            inventoryNavButton?.onClick.RemoveAllListeners();
            refillLifeButton?.onClick.RemoveAllListeners();
            if (coinPackButtons != null) foreach (Button pack in coinPackButtons) pack?.onClick.RemoveAllListeners();
        }

        private void Refresh()
        {
            if (boosters == null) return;
            if (refillLifeLabel != null && lives != null)
                refillLifeLabel.text = lives.RefillCost.ToString();
            for (int i = 0; i < cards.Length && i < database.Boosters.Count; i++)
            {
                if (cards[i] == null) continue;
                BoosterDefinition booster = database.Boosters[i];
                cards[i].Refresh(booster, boosters.IsUnlocked(booster), boosters.GetCount(booster.id));
            }
        }

        /// <summary>Mua 1 gói Booster; chặn bấm liên tục; báo kết quả bằng popup.</summary>
        private void Buy(BoosterDefinition booster)
        {
            if (buying || boosters == null) return;
            buying = true;
            BoosterPurchaseResult result = boosters.TryBuy(booster.id);
            buying = false;

            switch (result)
            {
                case BoosterPurchaseResult.Bought:
                    popup?.ShowWithIcon("Mua thành công", $"×{booster.amountPerPurchase}\n{booster.displayName} đã được thêm vào Booster của bạn!",
                        booster.icon, ("Đã hiểu", () => popup.Hide()));
                    break;
                case BoosterPurchaseResult.NotEnoughGold:
                    Sfx.Play(SoundId.Invalid);
                    popup?.ShowWithIcon("Không đủ Gold", $"Cần {booster.price} Gold, bạn đang có {progress.Gold} Gold.\nBán Potion ở Inventory để có thêm Gold.",
                        booster.icon, ("Đã hiểu", () => popup.Hide()));
                    break;
                case BoosterPurchaseResult.Locked:
                    popup?.ShowWithIcon(booster.displayName, $"Mở khóa khi vào Level {booster.unlockLevel}.",
                        booster.icon, ("Đã hiểu", () => popup.Hide()));
                    break;
            }
        }
    }
}
