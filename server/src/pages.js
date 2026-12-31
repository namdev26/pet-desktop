// The two pages Google wants to see before it lets anybody sign in. No scripts, nothing from elsewhere.
const page = (title, text) => `<!doctype html>
<html lang="vi"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>${title}</title>
<style>body{margin:0;background:#FFF7E8;color:#5A3426;font:17px/1.65 "Segoe UI",system-ui,sans-serif}main{max-width:640px;margin:0 auto;padding:40px 20px 60px}h1{font-size:30px;line-height:1.25}h2{font-size:20px;margin-top:32px}a{color:#9A3F1E}a.go{display:inline-block;margin:12px 0;padding:12px 22px;border-radius:14px;background:#9A3F1E;color:#fff;text-decoration:none;font-weight:600}li{margin:6px 0}</style></head>
<body><main>${text}</main></body></html>`;

export const home = page('Mèo cưng', `
<h1>Mèo cưng</h1>
<p>Mấy bé mèo nhỏ chạy chơi trên màn hình Windows trong lúc bạn làm việc. Bạn làm thì mèo câu cá, có cá thì đổi đồ cho mèo mặc, tặng bạn bè cũng được nha.</p>
<p><a class="go" href="https://github.com/namdev26/pet-desktop">Tải về ở GitHub</a></p>
<h2>Sao phải đăng nhập Google?</h2>
<p>Để cá và đồ của mèo đi theo bạn, ngồi máy nào cũng còn đủ. Tụi mình chỉ nhận một dãy số để biết là bạn, không nhận email, tên hay ảnh. Không đăng nhập thì mèo vẫn chạy chơi như thường.</p>
<p><a href="/rieng-tu">Quyền riêng tư</a></p>`);

export const privacy = page('Mèo cưng: quyền riêng tư', `
<h1>Quyền riêng tư</h1>
<p>Trang này nói về tài khoản của app Mèo cưng: server giữ những gì, ai xem được, và xoá thế nào.</p>
<h2>Google gửi gì cho tụi mình</h2>
<p>Chỉ một dãy số riêng của bạn trong app này. Không có email, tên, ảnh hay mật khẩu. Dãy số đó chỉ dùng để nhận ra bạn khi đăng nhập.</p>
<h2>Server giữ gì</h2>
<ul>
<li>Dãy số ở trên, ngày tạo tài khoản, và tên bạn tự đặt trong app.</li>
<li>Kho cá, cá khô, đồ của mèo, con cá đang câu.</li>
<li>Danh sách mèo của bạn, mã và chìa khoá phần bạn bè, để đổi máy vẫn còn.</li>
<li>Mỗi máy đang đăng nhập một dòng: ngày đăng nhập và lần dùng gần đây. Không dùng 60 ngày thì tự xoá.</li>
<li>Lời báo quà chưa xem, và sổ ghi: lúc đăng nhập, cá hiếm, đồ đã đổi, quà đã cho và nhận, có bị khoá hay không. Giữ 90 ngày, để xử lý khi có người gian lận.</li>
</ul>
<p>App chỉ báo lúc nào mèo kéo được cá. Bạn gõ phím gì, mở gì, làm gì thì không gửi đi.</p>
<p>Địa chỉ mạng của bạn chỉ được nhớ tạm khoảng một phút lúc đăng nhập, để chặn người thử liên tục, không ghi vào kho. Server chạy trên Cloudflare, nên Cloudflare cũng thấy địa chỉ đó như với mọi trang web khác.</p>
<h2>Ai xem được</h2>
<p>Người giữ server <b>xem được tất cả những thứ ghi ở trên</b>. Bạn bè chỉ thấy tên và món quà bạn gửi. Tụi mình không bán, không quảng cáo, không đưa cho ai khác.</p>
<h2>Bạn bè, lời nhắn và ảnh</h2>
<p>Phần này hiện vẫn đi qua Firebase của Google, không nằm trên server này. Người giữ Firebase cũng xem được lời nhắn và ảnh chưa nhận.</p>
<h2>Xoá thế nào</h2>
<p>Trong app, vào phần tài khoản rồi bấm xoá tài khoản. Những thứ ghi ở trên mất ngay. Còn lại vài thứ:</p>
<ul>
<li>Quà bạn đã tặng vẫn là của người nhận. Lời báo quà có tên bạn còn tới khi họ xem, lâu nhất 90 ngày. Sổ ghi của họ chỉ có mã ngẫu nhiên của tài khoản bạn, cũng 90 ngày.</li>
<li>Nếu bạn từng chuyển đồ từ bản cũ sang, server nhớ một dấu vết không đọc ngược được, để đồ cũ không chuyển hai lần.</li>
<li>Bản dự phòng của Cloudflare tự hết sau 30 ngày.</li>
</ul>
<p>Muốn app thôi được Google cho đăng nhập thì gỡ Mèo cưng trong phần bảo mật của tài khoản Google.</p>
<p><a href="/">Về trang đầu</a></p>`);
