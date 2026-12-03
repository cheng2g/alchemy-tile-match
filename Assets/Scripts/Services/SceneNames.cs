namespace AlchemyTileMatch
{
    /// <summary>Tên 6 scene của game (ROADMAP mục 2). Phải trùng tên file trong Assets/Scenes.</summary>
    public static class SceneNames
    {
        public const string Boot = "Boot";
        public const string MainMenu = "MainMenu";
        public const string Gameplay = "Gameplay";
        public const string Workshop = "Workshop";
        public const string Store = "Store";
        public const string Ranking = "Ranking";

        /// <summary>Thứ tự trong Build Settings; Boot phải đứng đầu.</summary>
        public static readonly string[] All = { Boot, MainMenu, Gameplay, Workshop, Store, Ranking };
    }
}
