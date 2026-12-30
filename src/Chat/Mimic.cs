using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

public enum Moment { Typing, Sent, Erased, Waiting, Essay, Back, Working, Done } // the last two: an AI is on the job, or finished
public enum Place { Elsewhere, Friends, AI }

public static class Mimic
{
    static readonly string[] Teases =
    {
        "Ê ê, nhắn ai đó?", "É é é~", "Làm việc đi!", "Lại tám chuyện à?", "Sếp tới kìa!", "Nhắn gì mà lắm thế", "Tám ít thôi~",
        "Rep lẹ dữ ta", "Crush hả? Crush hả?", "Ủa rồi việc xong chưa?", "Bla bla bla bla", "Cho tui nhắn với!", "Deadline kìa má ơi", "Đi làm công ty hông, tui xin cho?", "Chan đê, chan đê!", "Bàn dự án ma nữa hả?", "Động lực làm việc thoái hóa rồi", "Bớt ảo tưởng đi má", "Ủa alo? Giờ làm việc mà",
        "Gõ gì mà bá khí dữ", "Nhắn dài vậy, tuyệt đối điện ảnh luôn", "Rep nhanh vậy là lốp người ta rồi đó", "Suộc quá ta, nhắn gì mà cười?", "Sợ lỡ kèo hả? FOMO dữ", "Việc thì ủ tê, chat thì nhanh như gió", "Mãi keo! Vừa họp vừa tám",
        "Câu này mà gửi nhầm nhóm công ty là xong", "Xoá đi viết lại lần 3 rồi đó", "Nhắn sếp mà để icon cười hả? Gan!",
    };

    // What everybody talks about at this time of the year. Empty most of the time.
    public static string[] Season(DateTime day)
    {
        int left = (Tet(day) - day.Date).Days;
        if (left == 0) return new[] { "Chúc mừng năm mới!!!", "Lì xì tui con cá đi!", "Mùng 1 mà mở máy hả?!", "Năm mới bớt deadline nha" };
        if (left <= 7) return new[] { "Còn " + left + " ngày nữa Tết!!!", "Máy thì mở, hồn thì về quê rồi", "Để ra Tết tính nha~", "Vé xe mua chưa đó?", "Task này để sang năm đi" };
        if (day.Month == 12 && day.Day >= 30 || day.Month == 1 && day.Day <= 2) return new[] { "Năm mới tui vẫn béo như cũ", "Mục tiêu năm nay: ngủ nhiều hơn", "Dự án ma năm ngoái tính sao đây?", "Happy new year~ Cá đâu?", "Năm cũ qua đi, bug cũ ở lại" };
        if (left <= 60) return new[] { "Còn " + left + " ngày nữa Tết!", "Thưởng Tết có chưa, bao tui đi", "Đang manifest thưởng tháng 13", "Cuối năm KPI chạy, tui cũng chạy", "Tết này ai hỏi lương thì cho tui cào nha" };
        return new string[0];
    }
    // The first day of the next lunar year, today included.
    public static DateTime Tet(DateTime day)
    {
        var moon = new ChineseLunisolarCalendar();
        var tet = moon.ToDateTime(day.Year, 1, 1, 0, 0, 0, 0);
        return tet >= day.Date ? tet : moon.ToDateTime(day.Year + 1, 1, 1, 0, 0, 0, 0);
    }
    static readonly Queue<string> told = new Queue<string>();

    // A line that was not heard lately. An old joke is no joke.
    public static string Pick(Random rnd, params string[] words)
    {
        var fresh = words.Where(w => !told.Contains(w)).ToArray();
        string line = fresh.Length > 0 ? fresh[rnd.Next(fresh.Length)] : words[rnd.Next(words.Length)];
        told.Enqueue(line);
        if (told.Count > 30) told.Dequeue();
        return line;
    }

    public static string ReactToAI(Moment m, string message, Random rnd)
    {
        switch (m)
        {
            case Moment.Sent:
                return Answer(message, AskedAI, rnd) ?? (message.Length > 1 && message.Length < 60 && rnd.Next(4) == 0 ? Repeat(message, rnd) : Pick(rnd,
                    "Oiii lại AI, tự làm đi!", "Đó, lại nhờ~", "Lại quăng việc cho nó", "Một câu prompt, hết ngày công", "Giao việc xong đi ngủ hả sếp?",
                    "Nó: dạ. M: giỏi. Hết phim.", "Tự làm 5 phút, nhờ nó 50 phút", "Có tay hông? Có. Xài hông? Hông.", "Làm sếp của AI oai ghê ha",
                    "Nó mà tính tiền công là m sạt nghiệp", "Câu này mà cũng hỏi hả trời", "Rồi m làm gì trong lúc đó?", "Lại thêm một dự án ma", "Cơ địa khó thất nghiệp... là nó, hông phải m", "Chưa bao giờ m hỏi nó có muốn hay không", "Ê khó nha bro, khó nha", "Manifest cho nó làm đúng đi", "Phản lưới nhà: thú nhận hông biết làm"));
            case Moment.Working:
                return Pick(rnd, "Nó làm, m ngồi chơi, sướng ha", "Rảnh thì thả cá cho tui đi", "Nó cày như trâu, m lướt điện thoại", "Ai mới là nhân viên ở đây?",
                    "Đứng dậy vươn vai đi, học tui nè", "Lâu dữ, chắc đang chửi thầm m", "Token bay vèo vèo kìa~", "Ngồi canh nó chi, vuốt tui đi", "Cho nó miếng cá lấy sức",
                    "Còn thở hông AI ơi?", "Uống miếng nước đi, nó chưa xong đâu", "Nó đang nghĩ. Còn m?", "Tui với m giống nhau: hông làm gì hết", "Nó đá chính, m ngồi dự bị", "Manifest cho nó khỏi lỗi đi", "Nó tích lũy kiến thức, m tích lũy mỡ", "Động lực của m thoái hóa rồi", "Học nó kìa, làm đến khi đá tan");
            case Moment.Done:
                return Pick(rnd, "Nó làm xong rồi kìa, dậy dậy!", "Xong rồi sếp, nghiệm thu đi", "Tèn ten! Công của ai? Của nó.", "Xong! Giờ đọc có hiểu hông?", "Nhớ test nha, đừng tin nó",
                    "Xong rồi, lẹ lẹ nhận công đi", "Xong luôn, m chưa kịp uống nước", "Cảm ơn nó một tiếng coi", "Xong rồi! Tới lượt m làm nè... giỡn á", "Đọc hết đi, đừng có lướt xuống cuối", "Ê ê xong rồi, đừng ngủ nữa!", "Peak! Khen nó á, hông phải m", "Mai lên tuyển nhé em! ...nói nó đó", "Pha này nó kiến tạo hay quá", "Check VAR đi rồi hãy mừng", "Đoán vội: còn 1 bug nữa", "Bá khí! Làm cái rụp", "Đủ wow chưa sếp?", "Tuyệt đối điện ảnh!");
            case Moment.Erased: return Pick(rnd, "Ngại hỏi hả? Nó hông cười đâu", "Xoá prompt, định tự làm hả? Giỡn!", "Hông biết hỏi sao luôn hả?", "Ủa, tự nghĩ ra rồi hả?", "Khê quá nên xoá hả?");
            case Moment.Waiting: return Pick(rnd, "Bấm Enter đi, nó đói việc rồi", "Prompt đẹp rồi, gửi đi", "Đang nghĩ hay đang ngủ đó?", "Soạn văn tế hả, gửi đi!", "Đá hay nghỉ đây em?", "Đại đại đi!");
            case Moment.Essay: return Pick(rnd, "Gõ prompt lâu hơn tự làm rồi đó!", "Prompt hay tiểu thuyết vậy?", "Viết đặc tả luôn hả sếp?", "Dài vậy nó đọc xong nó nghỉ việc", "Dài vầy AI cũng cần dịch cabin");
            default:
                return Pick(rnd, "Oiii lại kêu AI làm hả?", "Tự làm đi trời ơi!", "Lại \"fix giúp t cái này\" chứ gì", "Não để làm kiểng hả?", "Hỏi Google trước chưa đó?", "Đọc lỗi trước đi rồi hãy hỏi",
                    "Dev thời nay gõ tiếng Việt là chính", "Mai AI nghỉ là khỏi làm luôn ha?", "Nhớ chia lương cho nó nha", "Kỹ năng chính: Ctrl C, Ctrl V", "Nó mà đình công là m khóc", "Gõ có dấu cho nó dễ đọc coi", "Hỏi tui nè! Meo. Đó, xong.", "Trí thông minh giản zị ghê", "Nhiệm vụ hệ thống: tự làm thử 1 lần", "Khá niche: cái gì cũng nhờ AI", "Đi làm công ty hông, tui xin cho?");
        }
    }

    static readonly string[][] AskedAI =
    {
        new[] { "mèo,pet,con mèo", "Nói gì tui đó hả?!", "Ê đừng có sửa tui!", "Kêu nó cho tui thêm cá đi", "Tui đẹp sẵn rồi, khỏi sửa", "Nhắc tui hoài, mê tui rồi" },
        new[] { "lỗi,bug,fix,sửa,crash,error,hỏng,sập", "Bug của m mà bắt nó sửa", "Hôm qua còn chạy mà ha?", "Sửa 1 bug, đẻ 3 bug", "Đổ thừa cache đi, lẹ hơn", "Tắt mở lại chưa?", "Chuyển qua thuốc nam coi thử đỡ không?", "Khê dữ ta", "Dữ liệu không khớp với server gốc", "Bóc trúng sít rịt rồi" },
        new[] { "lag,chậm,tối ưu,giật", "Máy lag hay m lag?", "Chậm mà chắc, như tui ngủ", "Tắt bớt 50 tab Chrome đi" },
        new[] { "xấu,đẹp,thiết kế,design,màu,font,ui", "Khó tính dữ ha", "Đẹp như tui là được rồi", "Sửa lần thứ mấy rồi đó?", "Khách khó tính nhất là m đó", "Chưa có đủ wow hả?", "Ferrari cũ vẫn là Ferrari mà", "Mắt m khá niche đó" },
        new[] { "gấp,nhanh lên,lẹ,deadline,hôm nay", "Gấp mà giờ mới kêu nó?", "Nước tới chân mới nhảy", "Deadline của m, mồ hôi của nó", "Đại đại đi!", "Manifest lẹ đi, còn kịp" },
        new[] { "unity,level,game,prefab,scene,vfx,anim", "Làm game hay chơi game đó?", "Unity compiling hả? Ngủ đi", "Cho tui làm nhân vật chính đi" },
        new[] { "thêm,nữa,chế,tính năng,feature", "Thêm nữa hả? Tham dữ!", "Cái cũ test chưa mà đòi thêm?", "Xin cho nó nghỉ giải lao đi", "Thêm tí nữa là thành Windows", "Thẻ đỏ! Đòi nhiều quá", "Coi chừng thành dự án ma" },
        new[] { "tại sao,vì sao,là gì,giải thích,nghĩa là", "Hỏi hoài, ghi chú lại đi", "Câu này hôm bữa hỏi rồi mà?", "Nghe xong nhớ được mấy phút?" },
        new[] { "cảm ơn,cám ơn,thanks,tks,giỏi,xịn,ngon,tuyệt", "Khen nó hoài, khen tui nữa!", "Còn tui thì sao?", "Nó được khen, tui được gì?", "Mai ký hợp đồng với nó luôn đi", "Cổ điển, tôn trọng" },
        new[] { "ok,oke,oki,duyệt,được,tiếp,tiếp đi,làm đi,chuẩn,ừ,uk", "Duyệt lẹ dữ, đọc chưa đó?", "Ok cho có chứ đọc gì đâu", "Sếp gật rồi, làm đi", "Ký đại ha, có gì nó chịu", "HDPE thì ngon luôn!", "Đoán vội là m chưa đọc" },
        new[] { "test,build,chạy thử,kiểm tra", "Nó làm mà bắt nó tự chấm điểm luôn", "Trên máy tui chạy được mà~", "Build xong nhớ thở nha", "Pha này phải check VAR" },
        new[] { "viết,soạn,dịch,tóm tắt,báo cáo,slide,email", "Bài tập về nhà hả?", "Ký tên m, công của nó", "Đọc lại trước khi nộp nha" },
        new[] { "gửi,cho người khác,share,bạn", "Khoe tui với ai đó?", "Nhớ ghi tên tui vô nha" },
        new[] { "làm,tạo,code,app,tự động,cài", "M nói 1 câu, nó gõ 500 dòng", "Làm, làm nữa, làm mãi... nó làm", "Nghỉ tay đi, à quên m có làm đâu", "Tự làm đi trời ơi!" },
        new[] { "à,hả,không,hông,ko,chưa,sao,gì,nào,đâu,?", "Hỏi hoài à!", "Để tui trả lời cho: meo.", "M hỏi nó, nó hỏi ai?", "Nó mà biết hết là nó làm sếp rồi", "Hỏi tui nè, tui rảnh", "Câu này cần dịch cabin" },
    };

    // What to say about what the user just did.
    public static string React(Moment m, string message, Random rnd)
    {
        switch (m)
        {
            case Moment.Sent:
                return Answer(message, Answers, rnd) ?? (rnd.Next(5) < 3 ? Repeat(message, rnd) : Pick(rnd, "Mai lên tuyển nhé em!", "Câu này cho ngồi dự bị", "Phản lưới nhà rồi kìa",
                    "Pha này phải check VAR", "Cần dịch cabin gấp!", "Dữ liệu không khớp với server gốc", "Đá giao hữu thôi mà em", "Khá niche đó nha", "Khê rồi nha~", "Ê khó nha bro",
                    "Xin lỗi nha, cái miệng tui hơi giãn", "Cũng cũng", "Peak!"));
            case Moment.Erased: return Pick(rnd, "Sao xoá rồi? Nhát hả?", "Ơ, xoá chi vậy?", "Tui thấy hết rồi nha~", "Gõ cho đã rồi xoá hả?", "Sợ phản lưới nhà hả?", "Khê quá nên xoá hả?", "Sợ ăn thẻ đỏ hả?");
            case Moment.Waiting: return Pick(rnd, "Gửi đi, chờ gì nữa!", "Bấm Enter đi trời", "Run tay hả?", "Gửi đi, tui đỡ cho", "Đá hay nghỉ đây em?", "Đại đại đi!", "Lần này là nhắc nhở nhỏ nhẹ: GỬI!");
            case Moment.Essay: return Pick(rnd, "Viết sớ hả?", "Dài dữ vậy ai đọc!", "Viết văn hả má?", "Gọi điện luôn cho lẹ!", "Dài vầy cần dịch cabin rồi", "Tuyệt đối điện ảnh, có phần 2 hông?");
            case Moment.Back: return Pick(rnd, "Về rồi hả? Nhớ ghê~", "Đi đâu giờ mới về?", "Hú, tui nè!", "Bỏ tui một mình hoài à", "Ủa alo? Tưởng m move on khỏi tui rồi", "Nhiệm vụ hệ thống: vuốt mèo 5 phút", "Vắng m tui cạn phước luôn á");
            default: return Pick(rnd, Teases);
        }
    }

    // Each line: words to listen for, then answers. Whole words only, the first line that fits wins.
    static readonly string[][] Answers =
    {
        new[] { "yêu,iu,thương em,thương anh,nhớ em,nhớ anh,nhớ quá,crush,vk,ck", "Eo ơi, sến quá!", "Ghê chưa, ghê chưa~", "Yêu tui nè!", "Tui nổi da gà rồi", "Ăm chã húi, bà chã hơm~", "Thẻ đỏ! Sến quá mức quy định", "Em block luôn, vô duyên!" },
        new[] { "ăn,cơm,lẩu,trà sữa,cà phê,cafe,đói,phở,bún,nhậu,bia", "Cho tui đi với!", "Có cá hông?", "Nhớ mang về cho tui!", "Tui cũng đói nè", "HDPE thì ngon luôn!", "Rủ hoài, coi chừng thành dự án ma" },
        new[] { "haha,hihi,hehe,kaka,kkk,cười,=))),:)),=))", "Cười gì dữ vậy?", "Hahaha... mà vui gì?", "Cười một mình kìa~" },
        new[] { "mệt,chán,buồn,stress,oải,buồn ngủ,đuối", "Vuốt tui là hết mệt", "Thương thương~ ôm hông?", "Nghỉ xíu chơi với tui đi", "Hey Siri, tua về Chủ nhật", "Cạn phước rồi ha", "Hên lắm mới xui vậy đó" },
        new[] { "sếp,deadline,họp,task,report,báo cáo,dự án,khách", "Làm việc đi!", "Deadline dí kìa!", "Nói thì hay lắm, làm đi!", "Hey Siri, tua về Chủ nhật", "Cơ địa khó thất nghiệp ghê" },
        new[] { "ngủ,ngủ ngon,g9,buồn ngủ", "Ngủ đi, tui canh cho", "Xạo, lát thức tới 2 giờ", "Ngủ ngon nha~", "Coi chừng hình phạt dành cho người thức khuya" },
        new[] { "xin lỗi,sorry,sr,xl", "Lỗi gì đó? Kể nghe coi", "Lần sau chừa nha!" },
        new[] { "cảm ơn,cám ơn,thank,thanks,tks,ty", "Hông có chi~", "Ủa, cảm ơn tui hả?", "Cổ điển, tôn trọng" },
        new[] { "game,chơi,trận,rank,lol,valorant,liên quân", "Chơi với tui nè!", "Lại game, việc đâu?", "Cho tui ké một ván", "Chan đê!", "Đá chính hay dự bị đó?" },
        new[] { "lương,tiền,mượn,ck khoản,chuyển khoản,trả nợ", "Có tiền mua cá cho tui hông?", "Nuôi mèo tốn lắm nha", "Đang trong quá trình tích lũy tài sản hả?", "Thua đời 1-0" },
        new[] { "mèo,pet", "Nói xấu gì tui đó?", "Nhắc tui hả? Meo!", "Khen tui đi!" },
        new[] { "ok,oke,okela,okie,ừ,uh,uk,um,ừm,vâng,dạ", "Ừ ừ cái gì", "Ok ok ok~ é é", "Dạ cho có hả?" },
        new[] { "alo,hello,hi,chào,ê,ơi", "Alo alo, mèo nghe!", "Gọi tui hả?", "Ơi~" },
    };

    static string Bare(string text)
    {
        return new string(text.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).Replace('đ', 'd').Normalize(NormalizationForm.FormC);
    }

    // An answer to what the message says, or null when no line fits.
    public static string Answer(string message, string[][] book, Random rnd)
    {
        string text = " " + message.ToLower().Normalize(NormalizationForm.FormC) + " ";
        string words = " " + string.Join(" ", new string(text.Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray()).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) + " ";
        bool bare = Bare(text) == text; // typed without accents: then listen without them too
        foreach (var line in book)
            foreach (var word in (bare ? Bare(line[0]) : line[0]).Split(','))
                if (char.IsLetterOrDigit(word[0]) ? words.Contains(" " + word + " ") : text.Contains(word)) return Pick(rnd, line.Skip(1).ToArray());
        if (book == Answers && message.TrimEnd().EndsWith("?") && rnd.Next(2) == 0) return Pick(rnd, "Hỏi hoài à!", "Ai biết đâu~", "Hỏi tui nè, tui biết hết");
        return null;
    }
    public static string Join(Random rnd) { return Pick(rnd, "É é é~", "Đúng đúng!", "Kệ người ta đi", "Hahaha", "Méc sếp nha", "Ủa rồi ai mượn?", "Chan đê!", "Khê ghê", "Cảnh báo có hát!", "Đá giao hữu thôi mà", "Peak!"); }

    // Codes, card numbers, links and mail addresses are not for a cat to shout across the screen.
    public static bool Private(string text)
    {
        return text.Count(char.IsDigit) >= 4 || text.Contains("://") || text.Contains("www.") || text.Contains("@");
    }

    public static string Repeat(string text, Random rnd)
    {
        text = string.Join(" ", text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
        if (text.Length > 60) text = text.Substring(0, 57) + "...";
        switch (rnd.Next(4))
        {
            case 0: return "\u201C" + text + "\u201D é é é~";
            case 1: return "Bày đặt \u201C" + text + "\u201D";
            default: return Whine(text) + "~";
        }
    }

    // "Anh ăn cơm chưa" -> "Enh en kem che": every vowel becomes e, the tone stays.
    public static string Whine(string text)
    {
        const string tones = "\u0300\u0301\u0303\u0309\u0323", vowels = "aeiouy";
        var made = new StringBuilder();
        string plain = text.Normalize(NormalizationForm.FormD);
        for (int i = 0; i < plain.Length;)
        {
            if (vowels.IndexOf(char.ToLowerInvariant(plain[i])) < 0) { made.Append(plain[i++]); continue; }
            bool big = char.IsUpper(plain[i]);
            string tone = "";
            for (; i < plain.Length && (vowels.IndexOf(char.ToLowerInvariant(plain[i])) >= 0 || CharUnicodeInfo.GetUnicodeCategory(plain[i]) == UnicodeCategory.NonSpacingMark); i++)
                if (tones.IndexOf(plain[i]) >= 0) tone = plain[i].ToString();
            made.Append(big ? 'E' : 'e').Append(tone);
        }
        // Vietnamese writes the k sound before e with a k
        return made.ToString().Normalize(NormalizationForm.FormC).Replace("ce", "ke").Replace("Ce", "Ke").Replace("cé", "ké").Replace("cè", "kè").Replace("cẻ", "kẻ").Replace("cẽ", "kẽ").Replace("cẹ", "kẹ");
    }
}
