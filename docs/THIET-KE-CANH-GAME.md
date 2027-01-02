# Giao diện mới: cả cửa sổ là một cảnh game

Hình mẫu duyệt ngày 02/01/2027: 18 hình `01-bang-tin` tới `18-dang-nhap` (thư mục `pet-desktop-mau-ui/mau-C`, ngoài repo). Bản thiết kế này chờ duyệt.

## Vì sao

Giao diện đang dùng là các thẻ bo góc xếp thành danh sách, nhiều chữ, nhìn giống trang web và giống AI làm. Chủ app muốn nó giống game desktop: nhìn cảnh là hiểu, ít chữ, bấm thẳng vào đồ vật.

## Làm và không làm

- Làm: vẽ lại cửa sổ chính, các cửa sổ nhỏ (nhắn, tặng, chụp ảnh, hội, hô khẩu hiệu, xem ảnh) và màn đăng nhập theo 18 hình.
- Không đổi: mèo trên màn hình, câu cá, kết bạn, tài khoản, server, file lưu, luật giá. Không mất chức năng nào đang có.
- Không làm: bản cho điện thoại, cửa sổ hẹp một cột, khung gỗ, tai mèo trên khung.
- Hỏng nếu: lại thành danh sách thẻ, phải đọc chữ mới biết bấm đâu, hoặc mất cá, đồ, bạn bè của người đang dùng.

## Các cách đã cân nhắc

1. **Chỉ đổi màu và dời menu xuống dưới.** Nhanh nhất, nhưng vẫn là danh sách thẻ. Loại.
2. **Lớp cảnh mới trong WPF, giữ nguyên phần chạy bên dưới (chọn).** Mỗi màn là một cảnh vẽ bằng code, gọi lại đúng những hàm đang dùng. App vẫn là một file exe, mèo vẫn cử động.
3. **Nhúng trang web vào app.** Dùng lại được hình mẫu, nhưng máy phải có WebView2, mèo phải vẽ lại từ đầu. Loại.

## Khung chung

- Cảnh vẽ trên khổ cố định 1040 × 702, phóng to thu nhỏ đều theo cửa sổ. Nền trời và thanh dưới kéo dài ra hai bên cho kín. Nhờ vậy mọi cỡ cửa sổ đều giống hình mẫu, không cần bố cục thứ hai.
- Cửa sổ nhỏ nhất 780 × 560. Bỏ `Slim`, `Fit`, `Columns` và các nhánh cửa sổ hẹp.
- Khung trắng viền nâu, bo 10, không có bóng khối. Đang chọn: nền vàng `#FFE58A`. Nút chính: vàng `#FFCF4A`. Một độ dày nét 3,2 cho mọi hình và khung, 2,6 cho ô nhỏ.
- Chữ Signika, hai kiểu đậm, nhúng trong exe (giấy phép OFL, kèm file giấy phép). Mở không được thì dùng Segoe UI.
- Thanh trên: mặt mình kèm chấm online (bấm để bật tắt Online), đồng hồ (mở Giờ giấc, rê chuột thấy lời nhắc kế tiếp), cá khô (mở Câu cá), ẩn mèo, chuông, cài đặt. Có bản mới thì bánh răng có chấm đỏ.
- Thanh dưới: Bảng tin, Bạn bè, Câu cá, Tủ đồ, Cửa hàng, Nhà mình.
- Hình không có chữ đều có chú thích khi rê chuột, có tên cho trình đọc màn hình, đi tới được bằng phím Tab và thấy rõ đang đứng ở đâu. Esc đóng lớp đang mở.

## Các màn, và chỗ để những thứ hình mẫu chưa vẽ

| Màn | Theo hình | Bổ sung |
|---|---|---|
| Bảng tin | 01, 02, 03 | Dây ảnh mỗi lần 4 bài, mũi tên hoặc lăn chuột xem tiếp tới 40 bài. Khẩu hiệu hội là tờ giấy có cờ, trùm hồ là ảnh có vương miện. Bấm bạn bè hiện vòng nút như hình 04. Bấm len, cá, thùng, mây để thả hoặc cất |
| Bạn bè | 04, 05 | Mỗi bãi cỏ 7 bạn, đông hơn thì có mũi tên. Loa là nhắn tất cả. Lời báo lỗi hoặc "đã gửi" hiện dưới ô mã |
| Câu cá | 08 | Loài chưa gặp là bóng đen. Lăn chuột hoặc mũi tên lặn sâu hơn để thấy hết loài. Rê chuột: tên, độ hiếm, cân nặng, đã câu mấy con. Còn câu được mấy con hôm nay hiện cạnh nút dừng |
| Tủ đồ | 09 tới 12 | Chỉ đồ đã có. Bấm mèo to để đổi dáng, nút máy ảnh ở góc. Có ô "màu khác" và màu khoang thứ hai cho mèo tam thể. Xoá mèo phải bấm hai lần |
| Cửa hàng | 13 | Chỉ đồ chưa có, 8 món một trang. Bấm "Đổi" lần đầu hỏi "Đổi thật?" |
| Nhà mình | 14 | Thảm 3 con, nhiều hơn thì có mũi tên. Mặt trăng cho ngủ hết, mặt trời gọi cả bầy. Khung ảnh là bài đã đăng. Tối đa 30 mèo |
| Chụp ảnh | 15 | Giữ sao chép, lưu, đăng, xoá phông, sáng ở giữa |
| Cài đặt, Giờ giấc | 16, 17 | Lời nhắc có thêm nút cuối tuần. Tài khoản mở khung trắng: trạng thái, đăng xuất, đăng xuất máy khác, xoá tài khoản (hỏi hai lần) |
| Hội | 06 | Giữ nhận làm chủ hội, mời ra, rời hội, giải tán. Việc không lấy lại được phải bấm hai lần |
| Nhắn, Tặng | 07 | Nút "Hết" nằm cạnh dấu cộng. Dán ảnh bằng Ctrl+V vẫn chạy |
| Đăng nhập | 18 | Giữ đang chờ, huỷ, báo lỗi, cập nhật |

Trạng thái trống: chưa có bạn thì mèo mình ngồi một mình cạnh cột mã. Chưa có bài thì dây chỉ có khung máy ảnh. Mất mạng thì có một câu ở khung nói của mèo và nút đổi, tặng bị mờ. Offline thì ẩn Bảng tin và Bạn bè, mở vào Nhà mình, đồ chơi nằm trên sàn nhà.

## Cách kiểm tra

- Bài kiểm tra cũ phải qua hết.
- Thêm bài kiểm tra vẽ mọi màn bằng dữ liệu giả, ở cỡ nhỏ nhất, cỡ thường và toàn màn hình: không lỗi, không chữ tràn. Lưu thành ảnh để so với 18 hình mẫu. Các trường hợp: không bạn, 20 bạn, 1 và 30 mèo, tên dài, chưa đăng nhập, mất mạng.
- Bản thử để ngoài repo, không đè `MeoCung.exe` và không đụng bản đang chạy. Bài kiểm tra không ghi vào file lưu thật.

## Thứ tự làm

Mỗi chặng xong gửi ảnh chụp thật từ app để xem.

1. Khung chung: cảnh co giãn, chữ, bộ hình, thanh trên, thanh dưới, khung trắng.
2. Tủ đồ và Cửa hàng.
3. Bảng tin, xem ảnh, chuông.
4. Bạn bè, nhà bạn, Hội, Nhắn, Tặng.
5. Câu cá, Nhà mình, Chụp ảnh.
6. Cài đặt, Giờ giấc, Tài khoản, Đăng nhập.
7. Dọn code cũ, chạy hết kiểm tra, chụp đủ các trường hợp.

Làm trên nhánh `giao-dien-game`. Chỉ phát hành khi chủ app nói phát hành.
