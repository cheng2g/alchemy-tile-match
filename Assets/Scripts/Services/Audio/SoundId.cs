namespace AlchemyTileMatch
{
    /// <summary>
    /// Các âm thanh hiệu ứng (docs/AUDIO_SYSTEM.md mục 3–4). Tên enum cũng là tên file thay thế:
    /// đặt Assets/Resources/Audio/SFX/{Tên}.wav (hoặc .ogg/.mp3) thì AudioManager dùng file đó thay cho âm thanh tạm.
    /// </summary>
    public enum SoundId
    {
        ButtonClick,
        /// <summary>Thao tác không hợp lệ (chạm Tile bị che, Booster không dùng được, pha sai công thức).</summary>
        Invalid,
        TileSelect,
        TileMoveToTray,
        Match3,
        /// <summary>Dùng chung cho cả 5 Booster (người dùng 08/12/2026).</summary>
        UseBooster,
        LevelComplete,
        LevelFailed,
        /// <summary>Pha xong Potion; dùng chung cho mọi lần mở khóa / nhận thưởng không phải Gold (người dùng 08/12/2026).</summary>
        PotionComplete,
        GoldReceive
    }

    /// <summary>Nhạc nền (AUDIO_SYSTEM.md mục 2). File thay thế: Assets/Resources/Audio/BGM/{Tên}.</summary>
    public enum MusicId
    {
        None,
        /// <summary>Dùng chung cho MainMenu, Workshop, Store.</summary>
        Menu,
        Gameplay
    }
}
