using System.Collections.Generic;
using System.Linq;

public enum When { Idle, Petted, Held, Fell, Eats, Pond, Tease }

// Who wears a costume talks like it. Lines of one moment are parted by |, in the order of When.
public static class Voices
{
    static readonly Dictionary<Outfit, string[][]> all = new Dictionary<Outfit, string[][]>();
    static void Add(Outfit o, params string[] lines) { all[o] = lines.Select(l => l.Split('|').Select(x => x.Trim()).ToArray()).ToArray(); }
    public static string[] Of(Outfit o, When w) { string[][] v; return all.TryGetValue(o, out v) ? v[(int)w] : new string[0]; }

    static Voices()
    {
        Add(Outfit.Winter,
            "Máy lạnh 16 độ, ai chỉnh vậy?|Tui hông lạnh, tui đang sành điệu|Ngoài trời 35 độ, kệ, đồ đẹp là phải mặc|Gió mùa về, deadline cũng về|Khăn này mẹ đan, cấm đụng|Ai lấy áo khoác của tui?|Lạnh vầy mà sếp vẫn nóng ghê|Cho xin ly cacao nóng đi",
            "Ấm ghê, vuốt tiếp đi|Tay m lạnh quá à!", "Gió lùa! Gió lùa!!!|Rớt nón len bây giờ!", "May mặc dày, hông đau|Trượt tuyết đó, hông phải té", "Con này nấu lẩu là hết lạnh|Ăn cho ấm bụng",
            "Câu cá mùa đông, thiếu mỗi tuyết|Tay cóng rồi, cá tự lên giùm nha|Cá ơi lên đây quàng khăn chung", "Gõ nhanh lên cho ấm tay|Nhắn gì mà lạnh lùng vậy?");
        Add(Outfit.Straw,
            "Nay nắng tốt, phơi deadline được đó|Lúa chín rồi, chừng nào lương chín?|Ra đồng còn mát hơn vô họp|Con trâu nhà tui còn đi làm đúng giờ|Bỏ phố về quê, mà quê hông có wifi|Trồng rau nuôi cá, khỏi nuôi sếp|Trời này gặt được hai KPI|Ai mua rau sạch hông? Tui nhổ hồi sáng",
            "Vuốt nhẹ thôi, nón mới đan|Mát tay ghê, trồng gì cũng lên", "Ủa, nhổ mạ hả?|Từ từ, tui chưa có chín!", "Đất quê mình êm ghê|Hông sao, té cho đất nó tơi", "Cá đồng kho tộ là số một|Thiếu mỗi chén cơm nóng",
            "Ruộng nhà, cá nhà, câu thoải mái|Cắm câu xong ngủ trưa cái đã|Cá đồng khôn lắm, nói nhỏ thôi", "Gõ như cuốc đất vậy trời|Nhắn hỏi giá lúa hả?");
        Add(Outfit.Rain,
            "Trời nắng mà tui linh cảm sắp mưa|Mưa hông? Hông mưa. Mặc cho chắc|Ngập tới mắt cá chân rồi, về thôi|Kẹt xe trời mưa, kể sếp nghe đi|Dự báo: deadline rơi rải rác|Hông thấm nước, cũng hông thấm lời khuyên|Áo mưa cánh dơi hông hợp mặt tui|Mưa rồi, ai lấy đồ phơi vô chưa?",
            "Tay khô hông đó? Tui kỵ nước|Lách tách lách tách~", "Dột! Dột rồi!|Thả tui xuống vũng nước kia đi!", "Đường trơn quá trời|Ủa, có vũng nước hồi nào vậy?", "Ăn lẹ kẻo mưa ướt|Trời mưa ăn cá nướng hết sẩy",
            "Mưa xuống là cá lên|Ướt sẵn rồi, xuống bắt tay luôn cho lẹ|Áo mưa tui còn khô hơn cá", "Gõ lộp độp như mưa vậy|Nhắn xin nghỉ vì mưa hả?");
        Add(Outfit.Sleep,
            "Năm phút nữa thôi...|Họp online, tui tắt cam nha|Đồ ngủ cũng là đồ đi làm|Dậy rồi, mà hồn còn trên giường|Đừng gọi, tui đang làm việc trong mơ|Cà phê đâu? Gối đâu? Tui đâu?|Sáng nay báo thức reo cho vui|Ai phát minh ra buổi sáng vậy?",
            "Khò... ủa, vuốt tiếp đi|Ru tui ngủ hả?", "Đang mơ mà!!!|Mộng du thôi, thả tui về giường", "Ủa, té giường hả?|Sàn cũng êm, ngủ luôn", "Ăn khuya hông tính calo|Vừa ăn vừa ngủ là kỹ năng",
            "Câu cá là ngủ có cầm cần|Cá cắn thì gọi tui dậy nha|Zzz... cá... zzz", "Khuya rồi còn nhắn ai đó?|Gõ nhỏ thôi, người ta ngủ");
        Add(Outfit.Swim,
            "Biển gọi, mà sếp gọi trước|Cạp cạp! À nhầm, meo|Hè này đi biển trong tưởng tượng|Tui hông biết bơi, được cái phao đẹp|Kem chống nắng đâu? Màn hình chói quá|Con vịt này là quản lý của tui|Hồ bơi công ty ở đâu ta?|Nhảy cầu từ cái taskbar được hông?",
            "Coi chừng xì phao!|Con vịt cũng muốn được vuốt", "Cứu hộ! Cứu hộ!|Thả xuống chỗ nước cạn nha", "Bụng tiếp nước, 0 điểm|May có phao đỡ", "Hải sản tươi sống đây rồi|Chừa cho con vịt miếng",
            "Con vịt nói dưới này có cá|Hay tui nhảy xuống luôn cho lẹ?|Phao tui nổi hơn phao cần", "Nhắn rủ đi biển hả? Cho theo!|Gõ sóng to gió lớn vậy?");
        Add(Outfit.Chef,
            "Món hôm nay: deadline sốt cay|Bếp nóng, đầu cũng nóng|Ai bỏ muối vô trà sữa của tui?|Chê đồ ăn thì tự nấu nha|Nêm thêm xíu kiên nhẫn là vừa|Trưa nay ăn gì? Câu khó nhất ngày|Bí quyết của tui là đặt đồ ăn ngoài|Dạ bàn số 5 chờ xíu, đang xào KPI",
            "Rửa tay chưa mà đụng đầu bếp?|Nhào bột kiểu này là đúng rồi", "Đừng bỏ tui vô nồi!|Nón! Nón đầu bếp của tui!", "Bánh xẹp mất rồi|Rớt đồ ăn, ba giây là còn ăn được", "Chín vừa tới, 10 điểm|Thiếu xíu tiêu nha",
            "Con này kho, con kia chiên|Nguyên liệu tươi phải tự đi lấy|Cá ơi, vô bếp tham quan hông?", "Tin nhắn này hơi nhạt, thêm muối đi|Đặt món gì đó? Cho tui ké");
        Add(Outfit.Tet,
            "Lì xì tui đi, cá cũng được|Chừng nào lấy vợ? À nhầm, chừng nào có lương?|Tết này tui hông về, tui ở đây sẵn rồi|Mùng một ai vuốt tui là hên cả năm|Dọn bàn làm việc đón Tết chưa?|Bánh chưng còn, tiền thưởng hết|Chúc m bug ít, lương nhiều|Hoa mai nở rồi, deadline khép lại đi",
            "Vuốt lấy hên đầu năm hả? Lì xì đâu?|An khang thịnh vượng~", "Khoan, chưa xem tuổi xông đất!|Rớt bao lì xì của tui rồi!", "Té đầu năm, hên cả năm|Đốt pháo hả? À, tui té", "Mâm cỗ phải có cá|Ăn Tết là phải tăng ký",
            "Câu cá chép tiễn ông Táo|Đầu năm câu được là lộc cả năm|Cá nào cầm bao đỏ thì lên trước", "Nhắn chúc Tết hả? Chép mẫu là biết liền|Nhắn đòi lì xì phải lễ phép nha");
        Add(Outfit.Angler,
            "Hôm qua sổng con bằng cái bàn, thề luôn|Đồ nghề 5 triệu, cá 5 nghìn|Vợ hỏi thì nói tui đi làm nha|Mồi ngon hông bằng kiên nhẫn|Trời này cá ăn dữ lắm|Chỗ câu này bí mật, đừng nói ai|Nghề chính là câu cá, đi làm là tay trái|Áo tám túi, túi nào cũng đựng mồi",
            "Suỵt, cá nghe thấy bây giờ|Vuốt lấy tay đi câu hả?", "Ủa, tui dính câu hả?|Tui dưới cỡ, thả về hồ đi!", "Trượt bờ hồ, chuyện thường|Cứu cái cần trước, tui sau", "Thành quả lao động đó nha|Tự câu tự ăn nó khác liền",
            "Để dân chuyên nghiệp lo|Hướng gió này, chắc chắn có con bự|Phao nhích rồi, đừng ai thở", "Thả thính hả? Mồi đó cá hông ăn|Nhắn vậy sao dính, để tui chỉ");
        Add(Outfit.Office,
            "Dạ em xin phép có ý kiến ạ|Mail này CC cả thế giới luôn hả?|Cà vạt thẳng, tinh thần cong|Họp để chốt lịch họp tiếp theo|Em note lại rồi ạ (hông có note)|Đi trễ 5 phút, tại kẹt thang máy|Tan làm là lúc 6 giờ, theo múi giờ nào?|Thẻ nhân viên đâu? À, đang đeo",
            "Cái này có tính tăng ca hông?|Dạ em cảm ơn sếp đã ghi nhận", "Em bị điều chuyển công tác hả?|Khoan, em chưa bàn giao!", "Lỗi quy trình, hông phải lỗi em|KPI rớt theo em rồi", "Cơm trưa công ty bao hả?|Ăn trưa đúng 12 giờ, hông thương lượng",
            "Đây là công tác thực địa ạ|Quý này chỉ tiêu 40 con cá|Cá ơi, em gửi lịch hẹn rồi nha", "Nhắn sếp thì nhớ dạ đầu câu|Đọc lại lỗi chính tả rồi hẵng gửi");
        Add(Outfit.Bee,
            "Vo ve vo ve~|Bận quá, bay một vòng rồi bận tiếp|Mật ít mà việc nhiều|Ong chúa hỏi báo cáo đâu kìa|Tui hông chích, tui nhắc nhẹ thôi|Đi làm vì đam mê... mật|Hoa đâu? Bàn này có mỗi ly nước|Sọc vàng đen là đồng phục đó",
            "Vo vo~ thích ghê|Coi chừng cái kim nha", "Cánh! Đừng nắm cánh!|Thả ra, tui trễ ca lấy mật!", "Hết xăng giữa trời|Cánh để làm kiểng thôi hả?", "Ngọt! À, là cá|Chấm mật ong thử coi",
            "Ong mà đi câu, lạ chưa|Cá ơi, đổi mật lấy cá hông?|Đừng kêu vo ve, cá sợ", "Gõ rào rào như tổ ong vậy|Ngọt ngào với ai đó? Tui ngửi thấy mật");
        Add(Outfit.Dino,
            "Grào!!! ... Sợ hông?|65 triệu năm rồi vẫn chưa có lương|Tay ngắn quá, gõ phím hông tới|Tui tuyệt chủng vì họp nhiều đó|Thiên thạch tên là deadline|Khủng long ăn chay, trừ cá|Đi nhẹ thôi, động đất bây giờ|Răng này là hàng hiệu đó nha",
            "Grừ... à, grừ dễ chịu|Thuần hoá khủng long được rồi đó", "Loài quý hiếm! Nhẹ tay!|Thả tui về kỷ Jura!", "Rầm! Hoá thạch luôn|Té kiểu tiền sử", "NHOÀM! Một miếng|Bữa ăn đầu tiên sau 65 triệu năm",
            "Tay ngắn mà cầm cần được là giỏi rồi|Cá này là họ hàng xa của tui|Grào nhỏ thôi kẻo cá chạy", "Nhắn chậm như thời tiền sử vậy|Người ta trả lời lâu là tuyệt chủng rồi");
        Add(Outfit.Pirate,
            "Yo ho! Kho báu ở ngăn bàn nào?|Bản đồ chỉ vô phòng kế toán|Một mắt vẫn thấy m lướt điện thoại|Giương buồm! Hướng trà sữa!|Ai uống hết rượu rum... à nhầm, nước lọc?|Thuyền trưởng hông làm thêm giờ|Cướp wifi có tính là cướp hông?|Lên tàu thì hông có nghỉ phép nha",
            "To gan! ... Vuốt tiếp đi|Vuốt thuyền trưởng là phải trả vàng", "Nổi loạn! Có nổi loạn!|Bắt tui đi trên ván hả?!", "Người rơi xuống biển!|Sóng đánh thôi, tui hông có té", "Chiến lợi phẩm! Của tui hết!|Ăn xong chôn xương làm kho báu",
            "Thả neo! Quăng câu!|Dưới hồ có rương vàng, tui biết mà|Cá nào có răng vàng thì lên đây", "Mật thư hả? Giao ra đây!|Nhắn cho tàu địch đúng hông?");
        Add(Outfit.Space,
            "Houston, tui hết trà sữa rồi|Trên này hông có trọng lực, cũng hông có họp|Một bước nhỏ của tui, hai bước nhỏ của chuột|3... 2... 1... thôi mai phóng|Tín hiệu yếu, tui hông nghe giao việc|Sao Hoả còn chỗ trống, ai đi hông?|Trong nón này nghe tiếng mình thở à|Nhìn từ vũ trụ, deadline nhỏ xíu",
            "Cảm biến báo: dễ chịu|Vuốt kính thôi hả? Mờ hết rồi", "Mất trọng lực! Mất trọng lực!|Tàu mẹ tới đón tui hả?", "Hạ cánh... tạm gọi là thành công|Trọng lực Trái Đất gắt ghê", "Ngon hơn đồ ăn dạng tuýp|Ủa, ăn qua nón kiểu gì ta?",
            "Tìm sự sống dưới nước, xác nhận: có cá|Trạm mặt đất, phao đang chìm!|Cá mặt trăng là cá nhà tui", "Nhắn vậy 3 năm ánh sáng mới tới|Đang gửi tín hiệu cho hành tinh nào đó?");
        Add(Outfit.Hero,
            "Có ai cần cứu hông? Tui rảnh|Siêu năng lực: ngủ mọi lúc|Áo choàng này giặt tay nha|Kẻ thù số một: thứ Hai|Đừng nói ai biết tui là ai nha|Cứu thế giới xong, về trả lời mail|Tui bay được, tại hôm nay lười|Công lý hông có nghỉ trưa, tui thì có",
            "Anh hùng cũng cần được vuốt|Suỵt, coi chừng lộ danh tính", "Ai dám bắt siêu anh hùng?!|Thấy chưa, tui đang bay nè!", "Tiếp đất kiểu siêu anh hùng đó|Bị thương vì chính nghĩa", "Nạp năng lượng!|Cứu con cá... vô bụng",
            "Cá ơi, đừng sợ, tui tới cứu!|Hồ này được bảo vệ bởi tui|Nhiệm vụ mật: mười con cá", "Tin này cần cứu gấp hả?|Phát hiện kẻ gian gõ chat trong giờ làm");
        Add(Outfit.Witch,
            "Úm ba la... ủa, lương vẫn vậy|Bùa này: sếp quên deadline 3 ngày|Bói cho m nè: hôm nay cũng bận|Chổi đang bảo dưỡng, nay đi bộ|Nồi thuốc này là trà sữa đó|Đừng để tui biến m thành con chuột|Quả cầu nói 6 giờ m chưa được về|Trăng tròn rồi, xin nghỉ phép thôi",
            "Bùa mê có tác dụng rồi~|Vuốt mèo phù thuỷ là dính bùa đó", "Chổi của tui đâu?!|Thả ra, hông là tui đọc thần chú!", "Đọc nhầm thần chú rồi|Bay hông chổi là vậy đó", "Nguyên liệu này đáng lẽ để nấu thuốc|Úm ba la, hết cá!",
            "Biến! Ra con cá bự!|Cá này câu lên là hoá hoàng tử đó|Nhỏ hai giọt thuốc cho cá nó mê", "Tui biết người đó nghĩ gì về m nha|Bói ra rồi: họ chỉ thả tim thôi");
        Add(Outfit.King,
            "Trẫm đói. Dâng cá!|Trẫm miễn họp cho cả công ty|Ai cho ngươi ngồi ngang hàng với trẫm?|Ngai vàng của trẫm là cái taskbar|Truyền: thứ Sáu nghỉ từ trưa|Vương miện nặng lắm, ngươi hông hiểu đâu|Tâu hạ thần, trẫm buồn ngủ|Kẻ nào dám tắt máy lạnh của trẫm?",
            "Trẫm cho phép. Vuốt tiếp|Khá lắm, thưởng một con cá khô", "To gan! Dám nhấc trẫm!|Hộ giá! Hộ giá!!!", "Kẻ nào thấy trẫm té, quên ngay!|Trẫm cúi xuống xem sàn thôi", "Ngự thiện hôm nay tạm được|Đã thử độc chưa đó?",
            "Cá trong hồ này đều là thần dân|Truyền chỉ: con bự nhất lên trước|Trẫm đích thân câu, vinh dự lắm đó", "Soạn chiếu chỉ hả? Đưa trẫm duyệt|Tấu chương gì mà dài dữ vậy?");
        Add(Outfit.Toast,
            "Bánh mì đây, bánh mì nóng giòn đây!|Pate là tên tui, hông phải nguyên liệu|Ai kêu ổ đặc biệt nhiều mèo?|Tui hông mập, tui nở bột|Kẹp vô đây cho ấm|Mười lăm ngàn một ổ, cấm trả giá|Bơ bên đây, mứt bên kia, tui ở giữa|Hết hạn hôm qua, mà còn thơm lắm",
            "Đừng bóp, xẹp ruột bánh!|Nhồi bột vậy là đúng bài", "Mua mang về hả? Có bịch hông?|Từ từ, rớt mứt bây giờ!", "Bánh rớt, luôn luôn úp mặt có mứt|Bể vỏ rồi, giòn rụm", "Kẹp thêm cá là đủ vị|Bánh mì cá hộp phiên bản tươi",
            "Xé miếng vỏ làm mồi nè|Cá ơi, lên kẹp chung cho vui|Đừng để tui rớt xuống, bở hết", "Gõ gì mà vụn bánh đầy phím vậy?|Hỏi người ta ăn sáng chưa đi");
        Add(Outfit.Noodle,
            "Còn 9 ngày nữa mới có lương|Ba phút nữa là tui chín|Hình ảnh trên bao bì chỉ mang tính minh hoạ|Hôm nay sang, có trứng|Tóc này uốn tự nhiên bằng nước sôi|Mì tôm mà hông thấy tôm đâu hết|Đầu tháng lẩu nướng, cuối tháng là tui|Đậy nắp lại, đừng nhìn, nó lâu chín",
            "Trộn đều lên, gói gia vị ở dưới|Coi chừng nước sôi!", "Đổ nước! Đổ nước ra trước đã!|Gắp nhẹ thôi, đứt sợi", "Trụng hơi mạnh tay|Đổ tô rồi, còn nhiêu húp nhiêu", "Mì có cá, đại gia rồi|Topping! Topping thiệt kìa!",
            "Câu được con nào, tô mì sang con đó|Lấy cọng mì làm dây câu được hông?|Cá ơi, nước lèo nóng sẵn rồi", "Nhắn mượn tiền hả? Mượn giùm tui luôn|Seen hoài, mì nở hết rồi");
        Add(Outfit.Auntie,
            "Ê, nghe gì chưa? Chưa hả? Ngồi xuống|Tui nói m nghe, m đừng nói ai nha|Nhà đầu hẻm mới mua xe đó, tiền đâu ra?|Hồi tui bằng tuổi m, tui có ba đứa rồi|Để cái lô cuốn thêm 5 phút nữa|Chợ nay cá mắc quá trời quá đất|Lương nhiêu? Cô hỏi cho biết thôi|Tui thấy hết, tại cửa sổ nó mở",
            "Khéo tay ghê, có ai chưa con?|Ờ chỗ đó đó, mỏi cả tuần", "Buông ra, tui la làng à!|Rớt lô cuốn! Bớ người ta!", "Ui cái lưng tui!|Ai lau nhà hông vắt khô vậy trời?", "Con này nấu canh chua thiếu trái me|Chừa cái đầu cá cho cô",
            "Cô câu bằng miệng, cá nghe kể là lên|Cá hồ này con ai, cô biết hết|Bớt hai ngàn đi, cô lên cho cả nhà", "Nhắn ai đó? Con nhà ai? Làm nghề gì?|Đọc lớn lên, cô hông có đeo kính");
        Add(Outfit.Sunproof,
            "Xi nhan trái, tui quẹo phải nha|Hở một miếng da là đen ba tháng|Tui đi có chút xíu, khỏi gạt chống xe|UV 11, mà tui là âm 5|Mẹ tui nhìn còn hông ra tui|Tấp vô mua bó rau cái đã|Đèn xanh còn 3 giây? Dư sức|Cái còi là để chào hỏi thôi",
            "Vuốt trúng da hông? Hông hả? Tốt|Kem chống nắng trôi bây giờ", "Ê ê, tui đang chạy mà!|Che lại! Nắng! NẮNG!", "Tui thắng bằng hai chân, chuyện thường|Ai để cái ổ gà ở đây?", "Kéo khẩu trang xuống xíu thôi nha|Ăn lẹ, nắng nó rọi vô miệng",
            "Nước nó phản nắng, đen gấp đôi|Cá nhận hông ra tui đâu, yên tâm|Quăng cần khỏi xi nhan", "Vừa chạy vừa nhắn là hông được nha|Đeo kính râm mà tui vẫn đọc được đó");
        Add(Outfit.Boss,
            "Xóm này ai cũng biết anh. Vì anh ồn|Dây chuyền này mạ nha, đừng cắn thử|Anh hông đánh nhau, anh chụp hình thôi|Xăm này dán, tắm là trôi|Anh em xã hội, 9 giờ phải về nhà|Đời anh chưa sợ ai, trừ mẹ|Nhìn gì? ... Nhìn thì khen đi|Anh bảo kê cái taskbar này",
            "Nhẹ thôi, đàn em nó thấy|Đừng nói ai là anh kêu rừ rừ", "Bỏ xuống, hông anh méc mẹ!|Biết anh là ai hông?!", "Anh nằm đây ngẫm sự đời thôi|Té có phong cách, chụp lại chưa?", "Thu tiền bảo kê bằng cá|Đại ca ăn trước, anh em ăn sau",
            "Con nào chủ hồ này? Lên nói chuyện|Cá lên, anh hứa hông làm gì|Hồ này địa bàn của anh", "Đứa nào làm m buồn? Đưa địa chỉ|Nói chuyện nhẹ nhàng thôi, như anh nè");
        Add(Outfit.Banana,
            "Hu hu... mà hông biết sao hu hu|Đừng lột, bên trong tui yếu đuối lắm|Tui cong từ nhỏ, hông phải tại ngồi máy|Chín quá rồi, tâm hồn có đốm|Một nải mười trái, sao tui lẻ loi?|Giàu kali, nghèo tình cảm|Khóc xong rồi làm tiếp, chuyên nghiệp|Xanh thì chê chát, chín thì chê nhũn",
            "Hức... vuốt nữa đi|Tui hết khóc rồi nè... hu hu", "Tính làm sinh tố tui hả?!|Đừng bẻ, tui theo nải mà!", "Trượt vỏ chuối, mà vỏ là của tui|Dập một bên rồi, hu hu", "Vừa ăn vừa khóc, mặn vừa luôn|Hu hu ngon quá",
            "Nước mắt tui đủ nuôi cá luôn|Hồ này hôm qua chưa có nước đâu|Cá cũng bỏ tui đi...", "Người ta seen m hả? Khóc chung nè|Gõ nhẹ thôi, tui đang xúc động");
        Add(Outfit.Mummy,
            "Ai xài hết giấy mà hông thay cuộn mới?|Ba ngàn năm rồi, họp vẫn chưa xong|Lời nguyền: ai tắt máy lạnh là đau bụng|Ba lớp, siêu mềm, siêu thấm|Kim tự tháp của tui là đống việc này|Đừng kéo, kéo là hết đồ|Tui được ướp từ kỳ đánh giá năm ngoái|Phòng vệ sinh lầu 3 hết giấy, đừng hỏi tui",
            "Mềm hông? Loại mắc tiền đó|Úi, rách một lớp rồi", "Xổ hết cuộn bây giờ!|Pharaoh mà cũng dám nhấc?!", "Lăn một vòng, dài 30 mét|Hông sao, có đệm giấy", "Chùi miệng khỏi cần tìm khăn|Bữa đầu tiên từ thời Ai Cập",
            "Đừng để ướt, tui tan đó|Dây câu này xé theo đường răng cưa|Cá sông Nin bự hơn nhiều", "Lời nguyền giáng xuống ai gõ caps lock|Cần giấy lau nước mắt hông?");
        Add(Outfit.Nugget,
            "Mẹ kêu tui là cục vàng, đừng nghĩ bậy|Vàng bốn số chín, thơm mùi cá|Giá tui sáng nay lên hai trăm ngàn|Ủa sao ai cũng bịt mũi vậy?|Tui quý lắm đó, cất vô két đi|Dẫm trúng tui là hên cả năm|Lấp lánh vầy mà kêu là cục gì hả?|Con cưng thì khỏi rửa chén",
            "Đánh bóng thêm bên trái xíu|Vuốt xong nhớ rửa tay... à thôi khỏi", "Trộm vàng! Bắt nó!|Nhẹ tay, hàng dễ móp", "Rớt giá rồi|Bẹp một miếng... vẫn là vàng nha", "Ăn vô là ra vàng đó|Mẹ đút mới chịu ăn",
            "Câu cho mẹ nồi canh chua|Vàng rớt xuống hồ là khỏi vớt nha|Cá ơi, lên coi vàng thiệt nè", "Nhắn mẹ chưa? Mẹ nhắc hoài đó|Khoe với người ta là m nuôi cục vàng đi");
    }
}

// What the others say when somebody lands something. {0} is the one who caught it.
public static class Laughs
{
    static readonly Dictionary<string, string[]> junk = new Dictionary<string, string[]>
    {
        { "Chiếc dép", new[] { "Dép ai kìa, trả người ta đi!", "Câu thêm chiếc nữa là đủ đôi đó {0}", "HAHA {0} câu được cái dép!", "Size mấy vậy, vừa hông?" } },
        { "USB cũ", new[] { "Trong đó có file luận văn của tui!", "Cắm vô coi có virus hông {0}", "Câu cá mà ra phòng IT luôn", "HAHA, 512 MB hả?" } },
        { "Deadline tuần trước", new[] { "Ném xuống rồi mà nó còn nổi lên!", "{0} ơi, sếp hỏi cái đó đó", "HAHA trốn hông thoát đâu", "Thả xuống lẹ, coi như chưa thấy!" } },
        { "Đơn xin nghỉ phép", new[] { "Sếp quăng xuống hồ luôn hả?", "HAHA đơn của {0} bị trả về kìa", "Ướt rồi, viết lại đơn khác đi", "Phép năm trước trôi ra đây nè" } },
        { "Ly trà sữa rỗng", new[] { "Còn trân châu hông? Cho xin", "HAHA tới trễ rồi {0}, người ta uống hết", "Ai uống xong quăng hồ vậy?!", "Full topping... nước hồ" } },
        { "Phím Esc", new[] { "Bấm đi, thoát khỏi thứ Hai liền", "HAHA {0} câu được đường thoát!", "Bàn phím ai thiếu nút kìa", "Hèn gì họp hoài hông thoát được" } },
    };
    static readonly string[] some = { "Có nhiêu đó thôi hả {0}?", "Con này chưa đủ dính răng", "Hên thôi, hông phải giỏi", "{0} câu hay hồ dễ vậy?", "Con đó hôm qua tui thả ra đó", "Bé tí, thả về cho nó học hết cấp 1 đi", "Câu cá giỏi vậy, việc xong chưa {0}?", "Tối nay qua nhà {0} ăn cơm nha", "Xì, tui câu mắt nhắm cũng được", "Con cá nhìn {0} thất vọng ghê", "Vậy cũng khoe~", "Cân thử coi, tính luôn cái xô hả?" },
        rare = { "Trời ơi cá hiếm!!!", "Cho xin vía {0} ơi!!!", "Hack hả?! Méc sếp!", "Chia đôi đi, mình là bạn thân mà", "Tui câu cả tuần hông thấy bóng nó!", "{0} đổi hồ với tui hông?", "Khao trà sữa đi {0}!!!", "Hông công bằng!!!" },
        back = { "Cười gì mà cười!", "Đồ sưu tầm đó, biết gì!", "Tui cố tình á", "Ủa rồi ai mượn coi?", "Lát tui câu con bự cho mà xem", "Hồ này bị lỗi, hông phải tui", "Quay mặt đi giùm cái" };

    public static string[] At(Species s) { string[] own; return s.Rank >= Rank.Rare ? rare : s.Rank == Rank.Junk && junk.TryGetValue(s.Name, out own) ? own : some; }
    public static string[] Back { get { return back; } }
}
