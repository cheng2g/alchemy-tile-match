namespace AlchemyTileMatch
{
    /// <summary>Nơi đọc/ghi chuỗi save. Tách riêng để test bằng bộ nhớ thay vì file thật.</summary>
    public interface ISaveStorage
    {
        /// <summary>Mô tả vị trí lưu, dùng cho log.</summary>
        string Description { get; }

        /// <summary>Đọc bản save chính. Trả về false nếu chưa có hoặc không đọc được.</summary>
        bool TryRead(out string json);

        /// <summary>Đọc bản sao lưu của lần ghi trước. Trả về false nếu không có.</summary>
        bool TryReadBackup(out string json);

        /// <summary>Ghi bản save mới; bản cũ trở thành bản sao lưu. Ném exception nếu ghi thất bại.</summary>
        void Write(string json);

        /// <summary>Giữ lại một bản sao của save chính bị hỏng để kiểm tra sau.</summary>
        void KeepBrokenCopy();

        /// <summary>Xóa save chính và bản sao lưu.</summary>
        void Delete();
    }
}
