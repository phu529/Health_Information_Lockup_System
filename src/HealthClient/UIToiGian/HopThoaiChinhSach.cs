using System.Drawing;
using System.Windows.Forms;

namespace HealthClient.UIToiGian
{
    // Hop thoai "Dieu khoan su dung & Chinh sach quyen rieng tu" 2 tab:
    //  - Tab 0: Dieu khoan su dung (mien tru y khoa, cap cuu 115, bao mat tai khoan, quy tac ung xu, gioi han bao dam).
    //  - Tab 1: Chinh sach quyen rieng tu & du lieu suc khoe (nhom du lieu nhay cam, muc dich phi thuong mai, quyen kiem soat & xoa du lieu).
    internal sealed class HopThoaiChinhSach : Form
    {
        private readonly Label _lblTieuDe = new();
        private readonly Label _lblMoTa = new();
        private readonly TabSwitch _tabs = new("Điều khoản sử dụng", "Chính sách quyền riêng tư");
        private readonly Panel _cuonDieuKhoan;
        private readonly Panel _cuonQuyenRiengTu;

        public HopThoaiChinhSach(int tabMacDinh = 1)
        {
            Text = "Điều khoản sử dụng & Chính sách quyền riêng tư — Hệ thống tra cứu sức khỏe";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = AppTheme.NenTrang;
            Font = AppTheme.ChuThuong;

            Rectangle vung = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
            ClientSize = new Size(
                Math.Min(this.Px(720), vung.Width - this.Px(60)),
                Math.Min(this.Px(650), vung.Height - this.Px(80)));

            int pad = this.Px(28);
            int w = ClientSize.Width - pad * 2;

            var dau = new Panel
            {
                Dock = DockStyle.Top,
                Height = this.Px(176),
                BackColor = AppTheme.NenTrang
            };

            _lblTieuDe.AutoSize = false;
            _lblTieuDe.UseMnemonic = false;
            _lblTieuDe.Font = AppTheme.TieuDe;
            _lblTieuDe.ForeColor = AppTheme.TieuDeMau;
            _lblTieuDe.TextAlign = ContentAlignment.MiddleLeft;
            _lblTieuDe.Bounds = new Rectangle(pad, this.Px(10), w, this.Px(42));
            dau.Controls.Add(_lblTieuDe);

            _lblMoTa.AutoSize = false;
            _lblMoTa.UseMnemonic = false;
            _lblMoTa.Font = AppTheme.ChuThuong;
            _lblMoTa.ForeColor = AppTheme.ChuPhu;
            _lblMoTa.Bounds = new Rectangle(pad, this.Px(54), w, this.Px(40));
            dau.Controls.Add(_lblMoTa);

            dau.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuNhoDam,
                ForeColor = AppTheme.Chinh,
                Text = "• Đồ án học tập phi thương mại     • Chỉ phục vụ tra cứu tham khảo     • Bảo vệ dữ liệu sức khỏe nhạy cảm",
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(pad, this.Px(96), w, this.Px(24))
            });

            _tabs.CanGiuaTheoChu = false;
            _tabs.VeDuongKeDay = true;
            _tabs.Bounds = new Rectangle(pad, this.Px(126), w, this.Px(46));
            _tabs.DuocChon += ApDungTab;
            dau.Controls.Add(_tabs);

            var chan = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = this.Px(62),
                BackColor = AppTheme.NenTrang
            };
            chan.Paint += (_, e) =>
            {
                using var but = new Pen(AppTheme.Vien, 1f);
                e.Graphics.DrawLine(but, 0, 0, chan.Width, 0);
            };
            var btnDong = new FlatButton
            {
                Kieu = KieuNut.Chinh,
                BanKinhBo = 4,
                Text = "Đã hiểu",
                Bounds = new Rectangle(ClientSize.Width - pad - this.Px(124), this.Px(11), this.Px(124), this.Px(40))
            };
            btnDong.Click += (_, _) => Close();
            chan.Controls.Add(btnDong);

            _cuonDieuKhoan = TaoVungNoiDung(
                pad,
                w,
                "Hệ thống tra cứu sức khỏe là sản phẩm đồ án môn học phi thương mại. " +
                "Khi tạo tài khoản và sử dụng ứng dụng, bạn đồng ý tuân thủ các quy định sử dụng an toàn, nguyên tắc ứng xử và giới hạn trách nhiệm y khoa dưới đây.",
                new (string TieuDe, string NoiDung)[]
                {
                    ("1. Phạm vi dịch vụ & Tuyên bố miễn trừ y khoa",
                     "• Mọi nội dung về triệu chứng, bệnh lý, thuốc tham khảo, bài viết Góc sức khỏe và trao đổi tư vấn chỉ phục vụ mục đích cung cấp thông tin tham khảo và nâng cao kiến thức.\n" +
                     "• Việc sử dụng ứng dụng không tạo ra quan hệ bác sĩ – bệnh nhân chính thức và không thay thế khám trực tiếp, xét nghiệm, chẩn đoán hay đơn thuốc của bác sĩ.\n" +
                     "• Tuyệt đối không tự ý dùng thuốc, đổi liều, ngừng điều trị hoặc trì hoãn việc đi khám chỉ dựa trên thông tin tra cứu từ ứng dụng."),

                    ("2. Tình huống cấp cứu y tế & Chức năng Khẩn cấp 115",
                     "• Ứng dụng không thay thế dịch vụ cấp cứu ngoại viện hoặc tiếp nhận điều trị trực tiếp. Khi xuất hiện dấu hiệu nguy kịch (đau thắt ngực, khó thở nặng, méo miệng, tê yếu nửa người, nôn ra máu, ngất...), hãy gọi ngay 115 hoặc tới cơ sở y tế gần nhất.\n" +
                     "• Chức năng Khẩn cấp 115, hướng dẫn sơ cứu và Thẻ QR y tế chỉ đóng vai trò hỗ trợ truyền đạt nhanh thông tin tiền sử và liên hệ người thân."),

                    ("3. Tài khoản, bảo mật đăng nhập & Giới hạn phiên",
                     "• Bạn chịu trách nhiệm bảo mật mật khẩu, mã PIN khóa màn hình và mã OTP gửi qua email; không chia sẻ thông tin đăng nhập cho người khác.\n" +
                     "• Hệ thống áp dụng giới hạn tối đa 5 thiết bị đăng nhập đồng thời đối với tài khoản người dùng, tự khóa/đăng xuất khi hết thời gian chờ và có quyền tạm khóa khi phát hiện đăng nhập hoặc nhập OTP sai liên tiếp.\n" +
                     "• Tài khoản Quản trị viên và Bác sĩ là tài khoản nội bộ được cấp quyền riêng; người dùng thông thường không tự ý truy cập trái phép khu vực quản trị."),

                    ("4. Quy tắc ứng xử & Hành vi bị nghiêm cấm",
                     "• Nghiêm cấm sử dụng ứng dụng để phát tán thông tin y tế sai lệch gây hoang mang, quấy rối bác sĩ/người dùng khác, giả mạo danh tính hoặc gửi yêu cầu khẩn cấp 115 giả mạo.\n" +
                     "• Không tải lên tệp chứa mã độc qua chức năng báo lỗi, không dò quét lỗ hổng, làm gián đoạn hoặc can thiệp trái phép vào giao thức và máy chủ hệ thống.\n" +
                     "• Tài khoản vi phạm có thể bị thu hồi quyền, ngắt phiên hoạt động hoặc khóa vĩnh viễn."),

                    ("5. Độ chính xác nội dung & Giới hạn bảo đảm",
                     "• Tri thức y khoa được biên tập từ các tài liệu công khai uy tín (Bộ Y tế, WHO, MSD Manual...) nhưng không cam kết phù hợp tuyệt đối với từng thể trạng riêng biệt.\n" +
                     "• Ứng dụng hoàn toàn không chạy quảng cáo và không chứng thực thương mại cho bất kỳ nhãn thuốc, phòng khám hay dịch vụ y tế cụ thể nào.")
                });

            _cuonQuyenRiengTu = TaoVungNoiDung(
                pad,
                w,
                "Chúng tôi xem thông tin tình trạng sức khỏe là dữ liệu cá nhân nhạy cảm (theo tinh thần Nghị định 13/2023/NĐ-CP và chuẩn bảo vệ dữ liệu sức khỏe người tiêu dùng). " +
                "Ứng dụng không bán dữ liệu, không dùng cho quảng cáo và không chia sẻ thông tin của bạn cho bên thứ ba.",
                new (string TieuDe, string NoiDung)[]
                {
                    ("1. Các nhóm dữ liệu được thu thập",
                     "• Thông tin định danh tài khoản: Họ và tên, tên đăng nhập, địa chỉ email (phục vụ đăng nhập, xác thực 2 lớp OTP và khôi phục mật khẩu).\n" +
                     "• Dữ liệu sức khỏe tự nguyện khai báo (dữ liệu cá nhân nhạy cảm): Nhóm máu, chiều cao, cân nặng, tiền sử dị ứng thuốc/thực phẩm, bệnh nền, thuốc đang dùng, phiếu khảo sát triệu chứng 6 phần, lịch nhắc tái khám và liên hệ khẩn cấp.\n" +
                     "• Dữ liệu sử dụng & phiên kỹ thuật: Lịch sử tra cứu triệu chứng/bệnh/thuốc, tin nhắn tư vấn tham khảo, tệp đính kèm khi báo lỗi và thông tin thiết bị đăng nhập (tên máy, hệ điều hành, thời điểm đăng nhập)."),

                    ("2. Mục đích xử lý & Cam kết không thương mại hóa",
                     "• Dữ liệu chỉ được xử lý để cung cấp đúng các tính năng bạn sử dụng: cảnh báo dị ứng thuốc, gợi ý bệnh/thuốc tham khảo, đính kèm khảo sát khi hỏi bác sĩ, tạo Thẻ QR y tế và nhắc lịch tái khám.\n" +
                     "• Cam kết không mua bán dữ liệu, không chạy quảng cáo nhắm mục tiêu và không đưa hồ sơ sức khỏe của bạn sang dịch vụ bên ngoài hay dùng để huấn luyện các mô hình AI khác."),

                    ("3. Kiểm soát truy cập, Liên hệ khẩn cấp & Thẻ QR y tế",
                     "• Dữ liệu hồ sơ và lịch sử tra cứu được cô lập theo từng tài khoản; người dùng khác không thể xem hồ sơ cá nhân của bạn.\n" +
                     "• Thông tin liên hệ khẩn cấp chỉ được Quản trị viên hệ thống mở xem khi xử lý tín hiệu cứu hộ 115, yêu cầu xác thực lại bằng mã PIN và có ghi nhận lịch sử truy cập để kiểm soát an toàn.\n" +
                     "• Thẻ QR y tế chỉ nhúng đúng các mục bạn tự đánh dấu chọn và tuyệt đối không chứa mật khẩu hay thông tin đăng nhập."),

                    ("4. Quyền của bạn đối với dữ liệu cá nhân",
                     "• Quyền xem, chỉnh sửa & sao lưu: Bạn có thể xem, cập nhật hồ sơ sức khỏe bất kỳ lúc nào hoặc tải về bản sao dữ liệu cá nhân trong mục Cài đặt.\n" +
                     "• Quyền rút lại sự đồng ý & xóa dữ liệu: Bạn có quyền tắt riêng từng nhóm thông báo, tắt chế độ ghi nhớ đăng nhập, xóa lịch sử tra cứu, làm trắng hồ sơ sức khỏe hoặc xóa dữ liệu cá nhân trong Cài đặt.\n" +
                     "• Quyền không bị phân biệt đối xử: Việc từ chối khai báo hồ sơ sức khỏe mở rộng không làm mất quyền tra cứu triệu chứng, bệnh lý và thuốc cơ bản."),

                    ("5. Biện pháp bảo vệ & Khuyến cáo an toàn thông tin",
                     "• Mật khẩu, mã PIN khóa màn hình và mã xác nhận đều được mã hóa bảo vệ an toàn (không lưu dưới dạng chữ thông thường); mã xác nhận chỉ có hiệu lực 15 phút và tự vô hiệu sau 5 lần nhập sai.\n" +
                     "• Khuyến cáo trong phạm vi đồ án môn học: Hệ thống nỗ lực bảo vệ dữ liệu trong phạm vi đồ án sinh viên; bạn không nên nhập số CCCD, thông tin ngân hàng hoặc tài liệu bệnh án pháp lý vượt ngoài nhu cầu tra cứu.")
                });

            Controls.Add(_cuonDieuKhoan);
            Controls.Add(_cuonQuyenRiengTu);
            Controls.Add(dau);
            Controls.Add(chan);

            int tabBanDau = tabMacDinh == 0 ? 0 : 1;
            _tabs.DatChiSoKhongTruot(tabBanDau);
            ApDungTab(tabBanDau);

            AcceptButton = btnDong;
            CancelButton = btnDong;
        }

        private void ApDungTab(int idx)
        {
            bool laDieuKhoan = idx == 0;
            _lblTieuDe.Text = laDieuKhoan ? "Điều khoản sử dụng" : "Chính sách quyền riêng tư";
            _lblMoTa.Text = laDieuKhoan
                ? "Quy định phạm vi tra cứu tham khảo, miễn trừ y khoa, an toàn tài khoản và quy tắc sử dụng hệ thống."
                : "Cách hệ thống thu thập, sử dụng, bảo vệ dữ liệu sức khỏe nhạy cảm và các quyền kiểm soát của bạn.";
            _cuonDieuKhoan.Visible = laDieuKhoan;
            _cuonQuyenRiengTu.Visible = !laDieuKhoan;
            (_cuonDieuKhoan.Visible ? _cuonDieuKhoan : _cuonQuyenRiengTu).BringToFront();
        }

        private Panel TaoVungNoiDung(
            int pad,
            int w,
            string tomTatChu,
            (string TieuDe, string NoiDung)[] muc)
        {
            var cuon = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.NenTrang,
                AutoScroll = true
            };

            int y = this.Px(18);
            int wNoiDung = w - this.Px(20);

            Size szTomTat = TextRenderer.MeasureText(tomTatChu, AppTheme.ChuThuong,
                new Size(wNoiDung - this.Px(26), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            int hTomTat = szTomTat.Height + this.Px(24);

            var tomTat = new Panel
            {
                BackColor = AppTheme.Nen,
                Bounds = new Rectangle(pad, y, wNoiDung, hTomTat)
            };
            tomTat.Paint += (_, e) =>
            {
                using var bTrai = new SolidBrush(AppTheme.Chinh);
                e.Graphics.FillRectangle(bTrai, 0, 0, this.Px(3), tomTat.Height);
            };
            tomTat.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuThuong,
                ForeColor = AppTheme.Chu,
                BackColor = AppTheme.Nen,
                Text = tomTatChu,
                Bounds = new Rectangle(this.Px(14), this.Px(10), wNoiDung - this.Px(22), szTomTat.Height + this.Px(12))
            });
            cuon.Controls.Add(tomTat);
            y += tomTat.Height + this.Px(20);

            foreach (var (td, nd) in muc)
            {
                cuon.Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuMuc,
                    ForeColor = AppTheme.TieuDeMau,
                    Text = td,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Bounds = new Rectangle(pad, y, wNoiDung, this.Px(30))
                });
                y += this.Px(32);

                Size sz = TextRenderer.MeasureText(nd, AppTheme.ChuThuong,
                    new Size(wNoiDung - this.Px(4), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                int hNd = sz.Height + this.Px(18);
                cuon.Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuThuong,
                    ForeColor = AppTheme.ChuPhu,
                    Text = nd,
                    Bounds = new Rectangle(pad, y, wNoiDung, hNd)
                });
                y += hNd + this.Px(12);
            }

            cuon.AutoScrollMinSize = new Size(0, y + this.Px(16));
            return cuon;
        }
    }
}
