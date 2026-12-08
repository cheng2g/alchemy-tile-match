# Alchemy Tile Match

Game giải đố ghép ô 2D chủ đề phép thuật và giả kim, làm bằng Unity cho điện thoại Android (màn hình dọc).

## Cách chơi

1. Chạm vào ô thảo mộc không bị che để đưa xuống khay (7 chỗ).
2. Đủ 3 ô cùng loại thì bộ ô biến mất và bạn thu được Herb.
3. Dọn hết bàn chơi là thắng, khay đầy là thua.
4. Dùng Herb pha Potion trong Xưởng, bán Potion lấy Gold để mua Booster hoặc hồi Life.

## Tính năng

- 10 màn chơi xếp thủ công, ô nhiều lớp và ô dính (Glue)
- 5 Booster: Undo, Shuffle, Reserve, Magic Match, Extra Slot
- Xưởng pha chế, kho đồ và cửa hàng
- Life, điểm danh 7 ngày, nhiệm vụ hằng ngày
- Bảng xếp hạng online, thống kê và báo lỗi bằng Firebase
- Nhạc nền, hiệu ứng âm thanh qua Audio Mixer, cài đặt bật tắt âm thanh và rung

## Công nghệ

- Unity 6000.3.14f1 (Unity 6.3), C#
- uGUI, Universal Render Pipeline 2D, Input System
- Unity Test Framework
- Firebase Unity SDK 13.16.0 (Authentication, Firestore, Analytics, Crashlytics)

## Cách chạy

1. Tải mã nguồn về máy.
2. Mở thư mục dự án bằng Unity Hub, dùng đúng phiên bản 6000.3.14f1. Lần mở đầu Unity cần thời gian nạp thư viện.
3. Mở scene `Assets/Scenes/Boot.unity` rồi bấm Play.
4. Trong cửa sổ Game, chọn tỉ lệ dọc 1080 x 1920.

Đóng gói APK: menu **Tools > Alchemy Tile Match > Build Android APK (Release)**. Máy cần cài Android Build Support trong Unity Hub.

Kiểm thử: menu **Window > General > Test Runner**, chạy cả EditMode và PlayMode.

## Cấu trúc thư mục

```
Assets/
  Scenes/      Boot, MainMenu, Gameplay, Workshop, Store, Ranking
  Scripts/
    Core/      dữ liệu game, lưu và tải, tiến trình
    Gameplay/  đọc dữ liệu màn và luật chơi
    Meta/      Booster, Life, pha chế, điểm danh, nhiệm vụ, xếp hạng
    Services/  khởi tạo, chuyển scene, âm thanh, Firebase
    UI/        giao diện và hoạt ảnh
  Resources/   dữ liệu màn chơi (JSON) và âm thanh
  Editor/      công cụ dựng scene và đóng gói
  Tests/       kiểm thử tự động
```

## Tài nguyên

- Nhạc nền và hiệu ứng âm thanh: [Pixabay](https://pixabay.com/), theo [Pixabay Content License](https://pixabay.com/service/license-summary/)
- Font Baloo 2 và Nunito: SIL Open Font License (xem `Assets/Fonts/`)
