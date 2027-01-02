# Kế hoạch làm giao diện cảnh game

> Cho người hoặc agent làm tiếp: dùng superpowers:executing-plans, làm lần lượt từng chặng, đánh dấu ô khi xong.

**Mục tiêu:** thay cửa sổ app bằng các cảnh trong 18 hình mẫu, không mất chức năng nào.
**Cách làm:** một sân khấu 1040 × 702 phóng theo cửa sổ. Nền tĩnh vẽ một lần ra ảnh, đồ vật là nút WPF đặt trên `Canvas`. Mỗi trang gọi lại đúng `Program`, `Guests`, `Fishing`, `Account`, `Feed` như trang cũ.
**Nền tảng:** C# 5, WPF .NET Framework 4, `csc.exe`, không thư viện ngoài.
**Thiết kế:** `docs/THIET-KE-CANH-GAME.md`. Số đo lấy từ `game.py`, `game2.py`, `game3.py` cạnh hình mẫu.
**Cách chạy:** làm thẳng trong phiên này, từng chặng một, cuối cùng có một lượt soát độc lập.

## Luôn đúng ở mọi chặng

- Nét `#7B4030` dày 3,2, ô nhỏ 2,6. Chữ `#4A2A20`. Khung trắng bo 10, cửa sổ con bo 14. Chọn `#FFE58A`, nút chính `#FFCF4A`.
- Không đổi server, luật Firebase, file lưu, giá đồ. Không thêm thư viện.
- Nút chỉ có hình: có `ToolTip` và `AutomationProperties.Name`. Việc mất đồ hoặc mất bạn: bấm hai lần.
- Chỉ dựng lại phần nào đổi dáng, nếu không nút biến mất dưới chuột. Mèo chỉ cử động qua `Cast`.
- Kiểm tra dùng `Saves.Folder` tạm, không gọi `Account.Load`, `Guests.Load`, không mạng. Bản thử xuất ra `%TEMP%`, không đè `MeoCung.exe`.

## Dễ hỏng nhất (phải có ảnh kiểm tra)

1. Tên dài, lời đăng dài, tên nhiều chữ rộng: cắt bằng dấu ba chấm, không tràn khung.
2. 20 bạn, 30 mèo, 24 bộ đồ, 40 bài: có mũi tên, không chồng lên nhau.
3. Không bạn, không bài, mất mạng, chưa đăng nhập: vẫn có câu chỉ dẫn và nút.
4. Cửa sổ 780 × 560 và 1920 × 1040: thanh dưới sát đáy, nền kín.
5. Máy không ghi được font: app vẫn mở bằng Segoe UI.

## File

| File | Việc |
|---|---|
| `src/Manager/Ui.cs` | màu, chữ, kiểu nút, các mảnh dùng chung |
| `src/Manager/Icons.cs` | bộ hình 64 × 64 của mẫu, có viền trắng khi cần |
| `src/Manager/Backdrop.cs` | nền bờ hồ, phòng, dưới nước, ảnh giữ lại theo cỡ |
| `src/Manager/Manager.cs` | sân khấu, thanh trên, thanh dưới, lớp nổi, chuông |
| `src/Manager/Closet.cs`, `ShopPage.cs` | tủ đồ, cửa hàng |
| `src/Friends/FeedPage.cs`, `Posts.cs` | dây ảnh, xem ảnh và bình luận |
| `src/Friends/FriendsPage.cs`, `HousePage.cs` | bãi cỏ bạn bè, nhà bạn |
| `src/Manager/Sheet.cs` | cửa sổ con viền nâu: `Write`, `Give`, `Photo`, `Studio`, hội |
| `src/Fishing/FishPage.cs`, `src/Manager/HomePage.cs` | dưới nước, nhà mình |
| `src/Manager/SettingsPage.cs`, `AccountCard.cs`, `src/Office/Planner.cs`, `Welcome.cs` | cài đặt, tài khoản, giờ giấc, đăng nhập |
| `test/Screens.cs` | dữ liệu giả, chụp mọi màn, tìm chữ tràn |

## Chung cho các chặng sau

- `Ui.Put(Canvas, FrameworkElement, x, y, ax = 0, ay = 0)`: đặt theo điểm neo, tự canh lại khi đổi cỡ.
- `Ui.Text, Num, Tag, Panel, Go, Pic, Tile, Field, Switch, Twice`.
- `View { Canvas Body; Tab Dock; Action<DrawingContext, Rect> Back; string Scene; Sync; Tick; Shown }`.
- `Manager.Layer(FrameworkElement, bool shade)`, `Manager.CloseLayer()`.
- `Screens.Run(string folder)`: gọi bằng `Test.exe screens <thư mục>`.

## Các chặng

Mỗi chặng: viết kiểm tra trước trong `test/Screens.cs`, chạy thấy hỏng, làm, chạy lại tới khi `OK`, xem từng ảnh cạnh hình mẫu, commit trên `giao-dien-game`, gửi ảnh.

- [x] **1. Khung chung.** Kiểm tra: thanh dưới sát đáy và nền kín ở 780 × 560, 1040 × 732, 1920 × 1040; offline không có Bảng tin và Bạn bè; mọi nút có tên. Trang cũ tạm nằm trong khung trắng.
- [x] **2. Tủ đồ, Cửa hàng.** Kiểm tra: `Closet.Shelf` chỉ có đồ đã có, `ShopPage.Shelf` chỉ có đồ chưa có, cộng lại đủ 24; 8 món một trang; lần bấm đầu chỉ hỏi "Đổi thật?".
- [x] **3. Bảng tin, xem ảnh, chuông.** Kiểm tra: 40 bài chia trang 4; bài có chữ dài 120 ký tự không tràn; `Show(id)` mở đúng bài; đang gõ bình luận thì `Sync` không xoá chữ.
- [x] **4. Bạn bè, nhà bạn, Hội, Nhắn, Tặng.** Kiểm tra: 0, 5, 20 bạn; lời mời; mất mạng; hội 10 người.
- [ ] **5. Câu cá, Nhà mình, Chụp ảnh.** Kiểm tra: đủ mọi loài qua các tầng; 1 và 30 mèo; đèn nhấp nháy tắt khi không xem.
- [ ] **6. Cài đặt, Giờ giấc, Tài khoản, Đăng nhập.** Kiểm tra: giờ sai thì ô đỏ và giờ cũ giữ nguyên; ba trạng thái đăng nhập; xoá tài khoản hỏi hai lần.
- [ ] **7. Dọn.** Bỏ `Old.cs`, `Tools.cs`, `Slim`, `Fit`; `build.cmd test` qua; soát độc lập cả nhánh; gửi đủ ảnh. Không push, không phát hành.
