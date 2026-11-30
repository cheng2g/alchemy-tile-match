namespace AlchemyTileMatch
{
    /// <summary>Tab của scene Workshop. Recipes không phải tab mà là popup mở từ nút Recipes (theo Figma).</summary>
    public enum WorkshopTab
    {
        Brew,
        Inventory
    }

    /// <summary>Truyền tab cần mở khi chuyển sang scene Workshop (nút Workshop hoặc Inventory ở MainMenu).</summary>
    public static class WorkshopNavigation
    {
        /// <summary>Tab mở khi scene Workshop bắt đầu; đặt lại về Brew sau khi đọc.</summary>
        public static WorkshopTab RequestedTab { get; set; } = WorkshopTab.Brew;

        /// <summary>Mở scene Workshop ở tab chỉ định.</summary>
        public static void Open(WorkshopTab tab)
        {
            RequestedTab = tab;
            GameServices.EnsureInitialized();
            GameServices.Scenes.Load(SceneNames.Workshop);
        }

        /// <summary>Lấy tab được yêu cầu và đặt lại mặc định.</summary>
        public static WorkshopTab ConsumeRequestedTab()
        {
            WorkshopTab tab = RequestedTab;
            RequestedTab = WorkshopTab.Brew;
            return tab;
        }
    }
}
