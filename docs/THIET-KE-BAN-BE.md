# Bạn bè: thấy mèo nhau trên màn hình

Ngày 28/12/2026. Trạng thái: chờ duyệt.

## Để làm gì

Khoảng 10 đồng nghiệp kết bạn, mèo của người này sống trên màn hình người kia. Nhìn mèo là biết bạn mình đang làm gì, bấm vào là vuốt, cho ăn, chọc, nhắn được.

Ưu tiên theo thứ tự: mượt, nhẹ máy, miễn phí.

## Đợt này làm

- Mục **Bạn bè** trong app: mã của mình, ô nhập mã bạn, danh sách bạn.
- Hai bên cùng đồng ý mới thấy nhau. Huỷ lúc nào cũng được.
- Chọn một con mèo đại diện cho mình.
- Mèo của bạn chạy trên màn hình mình, luôn có bảng tên người. Hiện tối đa 8 bạn, tự ghim ai.
- Trạng thái: online, đi vắng (nằm ngủ), đang họp (đeo tai nghe), đi ăn, đi về (đeo balo chạy mất), offline (không hiện).
- Bấm vào mèo bạn để vuốt, cho ăn, chọc, hoặc nhắn tối đa 120 chữ. Lời nhắn hiện bằng bảng vàng, bấm mới tắt.

## Chưa làm

- Nuôi mèo: đói, lên cấp, chăm hộ. Đợt sau.
- Đua mèo nhiều máy, bảng xếp hạng. Đợt sau.
- Chat qua lại nhiều câu. Đã có Telegram, Zalo.

## Không bao giờ

- Gửi câu chat mèo nghe lén, tên app đang mở, lời nhắc riêng, giờ làm.
- Tự nối mạng khi chưa bật mục Bạn bè.

## Các cách đã cân nhắc

| Cách | Được | Mất |
|---|---|---|
| **Firebase Realtime Database** (chọn) | Không cần thẻ, 100 kết nối cùng lúc, có máy chủ Singapore, không phải viết và nuôi server | Phụ thuộc Google, tự làm phần phát hiện offline |
| Cloudflare Durable Objects | Cũng miễn phí, rất nhanh | Phải viết thêm và bảo trì một chương trình server |
| Mạng nội bộ | Không cần server | Hỏi tường lửa, ở nhà không chơi được |

## Cách chạy

- Mỗi máy giữ **một** kết nối duy nhất, chờ tin tới hộp riêng của mình. 10 người là 10 trên 100 kết nối cho phép.
- Chỉ gửi khi có chuyện: đổi trạng thái, vuốt, cho ăn, chọc, nhắn. Mèo đi đứng là do từng máy tự diễn, không gửi vị trí.
- Mỗi phút gửi một nhịp "còn đây". Quá 2 phút rưỡi không thấy thì coi như offline.
- Ước lượng cho 10 người, 8 tiếng: khoảng 10-20 MB mỗi ngày, hạn mức là 360 MB mỗi ngày. Hết hạn mức thì phần bạn bè ngừng, không bị tính tiền.
- Mất mạng hoặc server hỏng: mèo của mình vẫn chơi bình thường, tự nối lại sau.
- Chạy ở luồng riêng, không đụng tới luồng vẽ và chuột. Không thêm thư viện ngoài.

## An toàn

- Mỗi máy có một danh tính ẩn danh, không cần email hay mật khẩu. Khoá đăng nhập được Windows mã hoá trên máy đó.
- Luật trên server: chỉ mình đọc được hộp của mình, chỉ bạn đã đồng ý mới gửi vào được, giới hạn độ dài và loại tin.
- Có nút ẩn trạng thái: bạn bè chỉ thấy online hoặc offline.
- Người giữ tài khoản Firebase xem được dữ liệu trên server, gồm cả lời nhắn. Cần nói trước cho mọi người.

## Coi là xong khi

- Hai máy kết bạn, thấy mèo nhau, đổi trạng thái và nhắn tin tới nơi, thường dưới 1 giây.
- 8 mèo bạn cộng 5 mèo nhà vẫn mượt trên máy thường.
- Rút mạng giữa chừng app không treo, cắm lại tự nối.
- Người lạ không có mã thì không gửi được gì.
- Đo thật dung lượng mỗi ngày và ghi lại.

## Gửi ảnh (30/12/2026, đã duyệt)

- Trong ô nhắn tin: Ctrl+V ảnh vừa chụp, hoặc bấm 🖼 chọn file. Mỗi lần một ảnh, kèm lời nhắn hay không cũng được. "Nhắn tất cả" cũng gửi được.
- Ảnh được thu còn tối đa 500 KB trên máy người gửi rồi mới gửi đi.
- Tấm ảnh dựng phía trước, mèo thò đầu ra sau, hai chân trước bám lên mép ảnh (đổi ngày 30/12 theo ý người dùng). Bấm vào là mở ảnh lớn, có nút Copy và Lưu.
- Đang họp (chương trình họp đang dùng mic hoặc camera, và mục giờ làm đang bật) thì chỉ thấy mặt sau tấm ảnh, lỡ đang chia sẻ màn hình.
- Ảnh tải ngay khi tới, tải xong là xoá khỏi server. Không ai mở thì 3 ngày sau tự xoá khi máy người nhận nối lại. Tắt app trước khi mở là mất, như lời nhắn.
- Bản cũ chỉ thấy lời nhắn và câu nhắc cập nhật.
- Người giữ tài khoản Firebase xem được ảnh chưa tới máy người nhận. Cần nói trước cho mọi người.

Các cách đã cân nhắc: **ngăn riêng `pics` trên Firebase** (chọn: mỗi ảnh chỉ tải một lần); nhét ảnh vào hộp tin (mỗi lần nối lại mạng phải tải lại hết); trang chứa ảnh bên ngoài (ảnh công ty lọt ra chỗ khác).

Phải dán lại `firebase-rules.json` lên Firebase trước khi phát hành, chưa dán thì server từ chối ảnh, các phần khác vẫn chạy.

## Cá khổng lồ (30/12/2026, đã duyệt)

Cứ 5-10 phút có một con cá to lên ở hồ của mọi người cùng lúc (các bản chiều 30/12 là 2,5-5 phút, dày quá nên giãn lại; vẫn gặp nhau ở đúng những con này). Mèo cả nhóm nối đuôi nhau kéo một sợi dây, mọi máy thấy y như nhau. Không cần bấm gì, nhưng bấm phải vào mèo bạn vẫn nhắn được như thường (cả lúc chạy giành cá), và nắm kéo được cả cụm sang chỗ khác. Hồ câu dời theo tới đó.

- Cá cắn câu ở hồ của một người đang câu (mỗi lần một người, ai cũng có phần như nhau). Người đó là chủ hồ: sủi bọt vài giây rồi kéo 1 phút, một mình vẫn kéo lên được. Không ai bị ép: người khác thấy một nút bàn chân ở cuối dây, bấm thì mèo chạy vào ăn ké, không bấm thì mèo cứ câu ở hồ mình hay làm gì tuỳ nó. Bấm trễ cũng được, tới khi còn 10 giây. Không ai đang câu thì không có cá.
- Ai vừa đụng phím hay chuột trong 2 giây thì mèo người đó đang kéo. Bốn lần "HÒ DÔ" mỗi vòng, càng nhiều người đang làm việc đúng lúc đó thì kéo càng khoẻ.
- Kéo được thì quay số giữa những ai có kéo, người vào ăn ké có cơ hội bằng một nửa chủ hồ: con cá vào sổ, kèm 1 con hiếm và 3 con ngon. Cá khổng lồ không tặng được.
- Cảnh kéo không có tên mèo, dòng "HÒ DÔ", đồng hồ hay thanh tiến trình (nhìn rối), chỉ có mèo nói. Kéo được rồi mới hiện chữ báo ai được cá.
- Người trúng đội cá chạy qua chạy lại ở cạnh dưới màn hình, đúng tốc độ mèo chạy bình thường, cả nhóm đuổi theo đòi chia, khóc, trêu, rồi quây lại ăn vạ. Khoảng 16 giây.
- Hiện khi bật Bạn bè. Cá trồi lên ngay trong hồ của chủ hồ trên màn hình mỗi người: mèo ngồi yên chỗ cũ, hồ rộng ra tại chỗ về phía có nước, người phụ đứng nối đuôi sau lưng (sát mép màn hình thì cả cụm nhích vào cho đủ chỗ). Kéo thả đi được. Máy bản cũ tự vào, chỉ được tính nếu người đó đang câu. Mèo to bằng cỡ đã chỉnh trong app. Đang họp, đang giấu mèo, đang mở toàn màn hình thì không hiện.

Máy của chủ hồ cộng sức kéo, quay số rồi báo ai được cá, các máy khác làm theo. Lúc đầu mỗi máy tự cộng, nhưng chỉ cần hai máy nhận khác nhau một chút là ra hai người trúng (gặp thật ngày 30/12). Giờ cá lên, loại cá, đường chạy, lời mèo nói vẫn tính từ đồng hồ của server. Ai đang câu thì trước 15 giây gửi "cá cắn ở đây cũng được", rồi mọi máy chọn cùng một người trong số đó. Mỗi máy gửi sức của mình vào ngăn `pull` của từng bạn, khoảng 1,5 giây một lần lúc đang kéo. Vai trò và "trùm hồ mới nhất mà tôi biết" nằm sau dấu phẩy của số giây (Giant.Mark), vì luật của server không cho thêm ô mới.

Các cách đã cân nhắc: **máy chủ hồ quyết** (chọn: ai cũng thấy cùng một kết quả; chủ hồ tắt máy giữa chừng thì con đó sẩy); mỗi máy tự cộng (đã dùng, bị lệch); một ngăn chung cho tất cả (người lạ cũng thấy và phá được).

Phải dán lại `firebase-rules.json` trước khi phát hành. Chưa dán thì không có cá khổng lồ, các phần khác vẫn chạy.

## Trùm hồ và cá xịn (30/12/2026, người dùng chọn hướng "oai ngay một lúc")

Vì sao: cá to được rồi chỉ nằm trong sổ, cá hiếm và huyền thoại câu lên trông như nhau, không có hứng.

- **Trùm hồ:** ai được cá to thì mèo đội vương miện, sau lưng có hào quang, tới khi có người khác được cá to. Cả nhóm lúc nào cũng chỉ có một trùm: máy chủ hồ báo ai là trùm, và mỗi lượt sau ai cũng nhắc lại trùm mới nhất mình biết, nên máy nào lỡ (đang họp, toàn màn hình, chưa mở app) cũng biết theo. Cá voi: đài phun nước, cầu vồng và một con cá voi con bơi quanh. Cá mập: vòng nước chảy quanh chân, hai con cá mập con đi tuần, mèo khác né ra. Bạch tuộc: tám cái tua sau lưng, bốn cái cầm đồ nghề văn phòng. Trong lúc đó dễ gặp cá hiếm gấp rưỡi.
- **Cá hiếm:** cột sáng dựng trên mặt hồ khi cắn câu, lên khỏi nước thì toé một vòng sáng, mỗi con một cảnh: deadline bốc cháy và rung, trăng rằm mang cả trời đêm, wifi phát sóng đầy vạch, cà phê sữa bốc khói với hạt cà phê và tim.
- **Huyền thoại:** cá thứ Sáu có hoàng hôn, cá thưởng Tết có hoa mai hoa đào và đồng xu. Kèm pháo hoa trên hồ 7 giây rưỡi, mưa giấy màu hoặc bao lì xì, mèo chạy vòng quanh ăn mừng.
- Khung cá hiếm trong sổ có vệt sáng chạy quanh, chỉ chạy khi đang mở trang.
- Không có tiếng, chuột bấm xuyên qua, không gửi thêm gì ngoài những gì lượt kéo đã gửi.

Các cách đã cân nhắc: **oai ngay một lúc** (chọn: vui ngay lúc trúng, cả phòng thấy); để dành đổi đồ độc (có cái để cày nhưng lúc trúng vẫn nhạt).
