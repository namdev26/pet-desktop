# Giao diện mới: mạng xã hội mèo

Duyệt ngày 31/12/2026 theo bản bấm được `meo-cu/nhap-ui/layout-mang-xa-hoi-meo.html`.

## Vì sao

Cửa sổ app đang là một danh sách trang cài đặt (7 mục, 2 nút chế độ, 3 nút đáy). Người dùng muốn nó đơn giản, dễ tìm, dễ thương và giống một mạng xã hội của mèo, nhưng vẫn là đồ chơi để cạnh công việc.

## Các hướng đã cân nhắc

1. **Chỉ sơn lại màn cũ**: rẻ nhất, nhưng vẫn là danh sách cài đặt.
2. **Khung mới, dùng lại mọi phần đang chạy** (đã chọn): đổi menu và cách bày, giữ nguyên mèo, bạn bè, câu cá, tài khoản. Bài đăng đi bằng tin "gửi tất cả" đã có, nên không phải đổi server.
3. **Khung mới cộng server bài đăng**: ai cũng thấy dấu chân và bình luận của nhau. Để bước sau, vì phải deploy server trước app.

## Các màn

| Màn | Nội dung |
|---|---|
| Bảng tin | bạn online ngồi bờ hồ, ô khoe mèo, bài đăng; cột phải: đi câu, đồ chơi, mây mưa, lời nhắc, giấu mèo |
| Bạn bè | lời mời, thẻ từng bạn; cột phải: nhắn tất cả, mã, kết bạn, hội |
| Câu cá | hồ, công tắc, đổi hướng, số cá, sổ cá có lọc |
| Tủ đồ | gương thử, chọn mèo, giá và một nút; tab Trang phục, Lông, Mắt, Phụ kiện |
| Nhà mình | cả bầy, tên, bầy mèo (−/+, sửa, đại diện), ảnh đã đăng. Nhà của bạn dùng cùng khuôn |
| Cài đặt | cỡ mèo, tiếng, trạng thái, giờ giấc, gõ chữ, tài khoản, cập nhật, tắt |

Offline: không có Bảng tin và Bạn bè, app mở vào Nhà mình, cột phải của Bảng tin nằm ở đó.
Cửa sổ hẹp hơn 700: menu xuống đáy, một cột, nút bàn chân mở cột phải của Bảng tin.

## Bài đăng lấy từ đâu

- Tin gửi tất cả (chữ hoặc ảnh), của bạn bè và của mình.
- Chủ hội hô khẩu hiệu. Trùm hồ hiện tại: luôn chỉ một bài.
- Tin nhắn riêng, quà, chọc, vuốt chỉ nằm ở chuông, không lưu xuống đĩa, không lên bảng tin.
- Giữ 40 bài mới nhất trong máy (`feed.txt`, ảnh ở thư mục `bang-tin`). Đổi tài khoản thì xoá.
- Vuốt và bình luận (31/12/2026, sau khi phát bản đầu): gửi tới mọi bạn bè bằng tin `pet` có chữ, `l <bài>` vuốt, `u <bài>` bỏ, `c <bài> <chữ>` bình luận, `d <bài> <bình luận>` xoá. Không đổi luật Firebase. Mã bài là tên lá thư, giống nhau ở mọi máy.
- Bản hiểu được bình luận báo bằng độ trong 254 của màu khoang thứ hai (`Coat.Talks`). Bản cũ chỉ được báo khi bài là của chính người đó.
- Ai không kết bạn với người bình luận thì không thấy bình luận đó. Vắng quá 3 ngày thì mất, như tin nhắn.
- Xoá được bình luận của mình, và mọi bình luận dưới bài của mình.

## Kế hoạch

1. Phần chung: `Icons.cs`, `Lake.cs` (nền hồ, đầu mèo tròn), nút lớn và tab trong `Manager.cs`, `Portrait` có đồ cầm và vương miện.
2. `Feed.cs`, `News.cs` và móc vào `Guests`, `Throne`. Test: lưu rồi đọc lại, tên lạ, giới hạn 40, trùm hồ chỉ một bài, chữ chỉ thời gian.
3. Khung `Manager.cs`: menu, thanh trên, chuông, cửa sổ hẹp, `Tab` thay cho số trang.
4. `FeedPage.cs`, `Tools.cs`, `FriendsPage.cs`, `GuildCard.cs`.
5. `FishPage.cs`, `ClosetPage.cs` (gộp `Editor.cs`), `Studio.cs` thêm nút Đăng.
6. `HomePage.cs`, `SettingsPage.cs`, `Planner.cs`.
7. Test mọi màn ở 1040, 700 và 384 điểm: không tràn ngang, không lỗi khi offline, khi chưa đăng nhập, khi không có bạn nào. Chạy thử bằng thư mục cài đặt riêng.

## Dễ sai

- Chưa có bạn, chưa có bài, chưa nối mạng: màn nào cũng phải có một câu, không được trống trơn.
- Tên và chữ dài: cắt bằng dấu ba chấm, không đẩy nút ra ngoài.
- 30 con mèo, 10 bạn: chỉ con dưới chuột và vài con mỗi lượt được vẽ lại.
- Bấm nút lúc trang vừa vẽ lại: chỉ vẽ lại khi có gì khác.
- Bản cũ của bạn bè: không đổi luật Firebase, không thêm trường.

## Mây mưa cho cả nhóm (31/12/2026)

- Ai đang online thì có mây cùng giây, trên đầu cùng một con trước (`Weather.Start`, `Weather.Lot`, tính từ giờ server, không ai phải báo ai). Cứ 2 tiếng một lần. Sau con đầu tiên mây đuổi theo mèo trên từng màn hình, nên không giống nhau từng bước.
- Bấm "Mây mưa": gửi cho bạn bè đang online tin `pet` có chữ `m <giây> <mèo của ai>`. Ba phút một lần cho cả nhóm, trong lúc đó bấm thì chỉ máy mình thấy.
- Đang họp, toàn màn hình, giấu mèo hay có cá khổng lồ thì máy đó không có mây.
- Mèo đang câu cũng bị mưa, nhưng ngồi yên câu tiếp. Mèo của mình ở hồ là một cửa sổ riêng, nên có một `Brain` đứng thay (`Weather.Cats`).
