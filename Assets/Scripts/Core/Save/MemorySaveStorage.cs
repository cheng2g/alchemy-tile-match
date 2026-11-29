namespace AlchemyTileMatch
{
    /// <summary>Lưu save trong bộ nhớ. Dùng cho test và khi không được phép ghi file.</summary>
    public sealed class MemorySaveStorage : ISaveStorage
    {
        public string MainJson { get; set; }
        public string BackupJson { get; set; }
        public string BrokenJson { get; private set; }
        public int WriteCount { get; private set; }

        public string Description => "memory";

        /// <inheritdoc />
        public bool TryRead(out string json)
        {
            json = MainJson;
            return json != null;
        }

        /// <inheritdoc />
        public bool TryReadBackup(out string json)
        {
            json = BackupJson;
            return json != null;
        }

        /// <inheritdoc />
        public void Write(string json)
        {
            if (MainJson != null) BackupJson = MainJson;
            MainJson = json;
            WriteCount++;
        }

        /// <inheritdoc />
        public void KeepBrokenCopy() => BrokenJson = MainJson;

        /// <inheritdoc />
        public void Delete()
        {
            MainJson = null;
            BackupJson = null;
        }
    }
}
