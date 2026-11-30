using System.Collections.Generic;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Phần dữ liệu mà Logic (PlayerProgress, SaveService) cần biết.
    /// Tách thành interface để Logic không phụ thuộc ScriptableObject và test được bằng dữ liệu giả.
    /// </summary>
    public interface IGameCatalog
    {
        /// <summary>Level cuối cùng của game.</summary>
        int FinalLevel { get; }

        /// <summary>Gold của save mới.</summary>
        int StartingGold { get; }

        /// <summary>Life tối đa (save mới bắt đầu đầy).</summary>
        int MaxLives { get; }

        /// <summary>Số lượt mỗi Booster của save mới.</summary>
        int StartingBoosterCount { get; }

        /// <summary>Kiểm tra mã vật phẩm có tồn tại trong bảng dữ liệu tương ứng.</summary>
        bool Contains(ItemKind kind, string id);

        /// <summary>Danh sách mã vật phẩm theo thứ tự trong bảng dữ liệu.</summary>
        IReadOnlyList<string> GetIds(ItemKind kind);
    }
}
