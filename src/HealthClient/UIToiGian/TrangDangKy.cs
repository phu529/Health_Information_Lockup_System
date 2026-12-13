using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using HealthClient.Services;
using HealthShared.Validation;

namespace HealthClient.UIToiGian
{
    // Trang Dang ky Ban 7:
    //  - Cot trai: anh minh hoa moi can bang (4:3) + 3 y noi bat gon gang + "Suc khoe la tai san quy gia nhat" dong bo voi Dang nhap
    //  - Cot phai: 1 COT DOC RONG RAI (440px) — Ho va ten, Ten dang nhap, Email, Mat khau, Do manh, Xac nhan mat khau
    //    de ten dai khong bi khuat va chu loi do 22px khong bi mat net
    //  - Placeholder mat khau ro rang (bo "8+").
    internal sealed class TrangDangKy : TrangXacThuc
    {
        private static readonly Regex RegexTenDangNhap = new(@"^[A-Za-z0-9_]{3,20}$");

        private readonly FormField _hoTen = new();
        private readonly FormField _ten = new();
        private readonly FormField _email = new();
        private readonly FormField _matKhau = new();
        private readonly ThanhDoManh _doManh = new();
        private readonly FormField _xacNhan = new();
        private readonly KhungCuonMuot _vungNhap = new();
        private readonly Panel _noiDungNhap = new();
        private readonly OTich _dongY = new();
        private readonly Label _loiChung = new();
        private readonly FlatButton _nut = new();
        private Control? _linkCtrl;
        private bool _dangBoTri;
        private bool _dangXuLy;
        private int _lastVungW = -1;
        private int _lastVungH = -1;
        private int _lastNoiDungH = -1;

        protected override bool ChoPhepCuonPhai => false;

        public override IButtonControl? NutMacDinh => _nut;
        public override FormField? OBatDau => _hoTen;

        public TrangDangKy(FrmVo shell, int tabTruoc = -1)
            : base(shell, 1, tabTruoc, 440)
        {
            Trai.DatCheDo(
                KieuMinhHoa.DangKy,
                new[]
                {
                    (LucideIconKind.ShieldCheck, AppTheme.Chinh, AppTheme.ChipXanh, "Hồ sơ bảo mật"),
                    (LucideIconKind.Clock, AppTheme.Chinh, AppTheme.ChipXanh, "Lưu lịch sử tra cứu"),
                    (LucideIconKind.HeartPulse, AppTheme.Chinh, AppTheme.ChipXanh, "Hỗ trợ tư vấn tiện lợi")
                });

            int w = Cot.Width;

            var lblTieuDe = TaoTieuDe("Tạo hồ sơ sức khỏe của bạn", this.Px(46));
            var lblMoTa = TaoMoTa("Chỉ vài bước để lưu lịch sử tra cứu và sử dụng thuận tiện hơn.", this.Px(88), 22);
            Cot.Controls.Add(lblTieuDe);
            Cot.Controls.Add(lblMoTa);

            _vungNhap.BackColor = AppTheme.NenTrang;
            _vungNhap.Location = new Point(0, this.Px(116));
            _vungNhap.Size = new Size(w, this.Px(310));
            _vungNhap.Scroll += (_, _) => AnGoiYNoi();
            _vungNhap.MouseWheel += (_, _) => AnGoiYNoi();
            _vungNhap.CanBoTriLai += () => BoTriTongThe(choPhepDeQuiCuon: false);

            _noiDungNhap.BackColor = AppTheme.NenTrang;
            typeof(Control).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(_noiDungNhap, true);
            _noiDungNhap.MouseDown += (_, _) => AnGoiYNoi();
            _vungNhap.Controls.Add(_noiDungNhap);
            Cot.Controls.Add(_vungNhap);
            Cot.Paint += (_, pe) =>
            {
                if (_lastNoiDungH > _vungNhap.Height)
                {
                    using var pSep = new Pen(Color.FromArgb(200, AppTheme.Vien), 1f);
                    pe.Graphics.DrawLine(pSep, 0, _vungNhap.Top - 1, _vungNhap.Right, _vungNhap.Top - 1);
                    pe.Graphics.DrawLine(pSep, 0, _vungNhap.Bottom, _vungNhap.Right, _vungNhap.Bottom);
                }
            };

            void CauHinhTruong(FormField f, string nhan, bool batBuoc, LucideIconKind icon, string placeholder, int maxLen, bool mk = false)
            {
                f.ThuGon = true;
                f.Nhan = nhan;
                f.BatBuoc = batBuoc;
                f.IconTrai = icon;
                f.PlaceholderText = placeholder;
                f.MaxLength = maxLen;
                f.HienNutXoa = !mk;
                f.LaMatKhau = mk;
                f.Width = w;
                _noiDungNhap.Controls.Add(f);

                // Khi roi o nhap ma bo trong hoac sai dinh dang -> hien canh bao do ngay duoi o
                f.Leave += (_, _) =>
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    BeginInvoke(() =>
                    {
                        if (IsDisposed || !Visible || _dangXuLy || !ContainsFocus) return;
                        Control? active = ActiveControl;
                        if (active == Tab || active == _linkCtrl) return;
                        KiemTraMotTruongKhiRoi(f);
                    });
                };
            }

            CauHinhTruong(_hoTen, "Họ và tên", true, LucideIconKind.User, "Nhập họ và tên đầy đủ", 50);
            GanGoiY(_hoTen, "Họ và tên hợp lệ:",
                "Từ 2 đến 50 ký tự",
                "Chỉ gồm chữ cái tiếng Việt và khoảng trắng");

            CauHinhTruong(_ten, "Tên đăng nhập", true, LucideIconKind.User, "Ví dụ: nguyenvana_01", 20);
            GanGoiY(_ten, "Tên đăng nhập hợp lệ:",
                "Từ 3 đến 20 ký tự, không trùng người khác",
                "Chữ cái không dấu, chữ số hoặc dấu gạch dưới (_)");

            CauHinhTruong(_email, "Email", AppTheme.EmailBatBuoc, LucideIconKind.Mail, "ten@mien.com", 100);
            GanGoiY(_email, "Email cá nhân:",
                AppTheme.EmailBatBuoc ? "Bắt buộc nhập theo dạng ten@mien.com" : "Không bắt buộc, theo dạng ten@mien.com",
                "Dùng để xác minh và khôi phục mật khẩu");

            CauHinhTruong(_matKhau, "Mật khẩu", true, LucideIconKind.Lock, "Tối thiểu 8 ký tự, gồm chữ và số", 64, true);
            GanGoiY(_matKhau, "Quy định mật khẩu:",
                "Độ dài từ 8 đến 64 ký tự",
                "Bắt buộc có ít nhất 1 chữ cái và 1 chữ số",
                "Nên kết hợp chữ hoa và ký tự đặc biệt (@#$)");

            _doManh.Width = w;
            _doManh.Height = this.Px(52);
            _noiDungNhap.Controls.Add(_doManh);
            _matKhau.TextChanged += (_, _) => _doManh.Dat(_matKhau.Text);

            CauHinhTruong(_xacNhan, "Xác nhận mật khẩu", true, LucideIconKind.Lock, "Nhập lại mật khẩu", 64, true);
            GanGoiY(_xacNhan, "Xác nhận mật khẩu:",
                "Nhập lại giống hệt mật khẩu đã nhập ở ô phía trên");

            if (AppTheme.YeuCauDongYDieuKhoan)
            {
                _dongY.Font = AppTheme.ChuNho;
                _dongY.ForeColor = AppTheme.ChuPhu;
                _dongY.Text = "Tôi xác nhận đã đọc và đồng ý với Điều khoản sử dụng và Chính sách quyền riêng tư của hệ thống";
                _dongY.LienKet = new[] { "Điều khoản sử dụng", "Chính sách quyền riêng tư" };
                _dongY.Size = new Size(w, this.Px(44));
                _dongY.LienKetClick += lk =>
                {
                    int tab = string.Equals(lk, "Điều khoản sử dụng", StringComparison.OrdinalIgnoreCase) ? 0 : 1;
                    using var dlg = new HopThoaiChinhSach(tab);
                    dlg.ShowDialog(FindForm());
                };
                Cot.Controls.Add(_dongY);
            }

            _loiChung.AutoSize = false;
            _loiChung.UseMnemonic = false;
            _loiChung.Font = AppTheme.ChuNhoDam;
            _loiChung.ForeColor = AppTheme.Loi;
            _loiChung.TextAlign = ContentAlignment.MiddleLeft;
            _loiChung.Width = w;

            _nut.Text = "Tạo tài khoản";
            _nut.Kieu = KieuNut.Chinh;
            _nut.BanKinhBo = 6;
            _nut.MuiTen = true;
            _nut.Font = AppTheme.ChuNut;
            _nut.Size = new Size(w, this.Px(42));
            _nut.Click += NutDangKy_Click;

            Cot.Controls.Add(_loiChung);
            Cot.Controls.Add(_nut);
            ThemDongLienKet("Đã có tài khoản?", "Đăng nhập ngay", this.Px(550), () => Shell.HienDangNhap());
            _linkCtrl = Cot.Controls.Count > 0 ? Cot.Controls[^1] : null;

            foreach (var f in new[] { _hoTen, _ten, _email, _matKhau, _xacNhan })
                f.SizeChanged += (_, _) => BoTriTongThe(choPhepDeQuiCuon: true);
            _loiChung.TextChanged += (_, _) => BoTriTongThe(choPhepDeQuiCuon: true);

            BoTriTongThe(choPhepDeQuiCuon: true);
        }

        protected override void OnSauKhiResize()
        {
            BoTriTongThe(choPhepDeQuiCuon: true);
        }

        private void BoTriTongThe(bool choPhepDeQuiCuon)
        {
            if (_dangBoTri || IsDisposed) return;
            _dangBoTri = true;
            try
            {
                int w = Cot.Width;
                int yStartVung = this.Px(116);
                int gapTruong = this.Px(13);

                // Uoc luong chieu cao chan trang co dinh (khong bao gio cuon theo khung nhap)
                bool coLoiChung = _loiChung.Text.Length > 0;
                int hLoi = 0;
                if (coLoiChung)
                {
                    var szLoi = TextRenderer.MeasureText(
                        _loiChung.Text,
                        _loiChung.Font,
                        new Size(Math.Max(120, w), 2000),
                        TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix);
                    hLoi = Math.Max(this.Px(24), szLoi.Height + this.Px(4));
                }
                int hChanCoDinh = this.Px(14);
                if (AppTheme.YeuCauDongYDieuKhoan) hChanCoDinh += _dongY.Height + this.Px(10);
                if (coLoiChung) hChanCoDinh += hLoi + this.Px(6);
                hChanCoDinh += _nut.Height + this.Px(10);
                if (_linkCtrl != null) hChanCoDinh += _linkCtrl.Height + this.Px(2);

                int padTheY = this.Px(12);
                int maxFormH = Math.Max(this.Px(460), Phai.ClientSize.Height - this.Px(20));
                int hKhaDungVung = Math.Max(this.Px(180), maxFormH - padTheY * 2 - yStartVung - hChanCoDinh);

                // Do chieu cao thuc te cua danh sach o nhap lieu gian thoang
                int DoNoiDung(int wField)
                {
                    int yy = this.Px(4);
                    foreach (var f in new[] { _hoTen, _ten, _email, _matKhau })
                    {
                        if (f.Width != wField) f.Width = wField;
                        if (f.Location.Y != yy || f.Location.X != 0) f.Location = new Point(0, yy);
                        yy = f.Bottom + gapTruong;
                    }
                    if (_doManh.Width != wField) _doManh.Width = wField;
                    if (_doManh.Location.Y != yy || _doManh.Location.X != 0) _doManh.Location = new Point(0, yy);
                    yy = _doManh.Bottom + gapTruong;

                    if (_xacNhan.Width != wField) _xacNhan.Width = wField;
                    if (_xacNhan.Location.Y != yy || _xacNhan.Location.X != 0) _xacNhan.Location = new Point(0, yy);
                    yy = _xacNhan.Bottom + this.Px(16);
                    return yy;
                }

                int hNoiDung = DoNoiDung(w);
                bool canCuon = hNoiDung > hKhaDungVung;
                int wFieldCan = canCuon ? Math.Max(this.Px(260), w - SystemInformation.VerticalScrollBarWidth - this.Px(6)) : w;
                if (wFieldCan != w)
                    hNoiDung = DoNoiDung(wFieldCan);

                int hVung = Math.Clamp(hKhaDungVung, this.Px(180), hNoiDung);
                var rectVung = new Rectangle(0, yStartVung, w, hVung);
                if (_vungNhap.Bounds != rectVung)
                    _vungNhap.Bounds = rectVung;

                if (choPhepDeQuiCuon || _lastVungW != wFieldCan || _lastVungH != hVung || _lastNoiDungH != hNoiDung)
                {
                    _lastVungW = wFieldCan;
                    _lastVungH = hVung;
                    _lastNoiDungH = hNoiDung;
                    _vungNhap.CapNhatKhungCuon(_noiDungNhap, 0, wFieldCan, hNoiDung);
                }

                int y = _vungNhap.Bottom + this.Px(14);
                if (AppTheme.YeuCauDongYDieuKhoan)
                {
                    _dongY.Location = new Point(0, y);
                    y = _dongY.Bottom + this.Px(10);
                }
                _loiChung.Visible = coLoiChung;
                _loiChung.TextAlign = ContentAlignment.TopLeft;
                _loiChung.Bounds = new Rectangle(0, y, w, hLoi);
                if (coLoiChung) y = _loiChung.Bottom + this.Px(6);

                _nut.Location = new Point(0, y);
                y = _nut.Bottom + this.Px(10);
                if (_linkCtrl != null)
                {
                    _linkCtrl.Location = new Point(0, y);
                    y = _linkCtrl.Bottom + this.Px(2);
                }
                if (Cot.Height != y)
                    Cot.Height = y;
                CanGiua();
            }
            finally
            {
                _dangBoTri = false;
            }
        }

        private void KiemTraMotTruongKhiRoi(FormField f)
        {
            if (f == _hoTen)
            {
                string v = _hoTen.Text.Trim();
                if (v.Length == 0) _hoTen.Loi = "Vui lòng nhập họ và tên.";
                else if (v.Length < 2 || v.Length > 50 || !v.All(c => char.IsLetter(c) || c == ' '))
                    _hoTen.Loi = "Họ tên cần 2-50 ký tự, gồm chữ cái và khoảng trắng.";
            }
            else if (f == _ten)
            {
                string v = _ten.Text.Trim();
                if (v.Length == 0) _ten.Loi = "Vui lòng nhập tên đăng nhập.";
                else if (!RegexTenDangNhap.IsMatch(v))
                    _ten.Loi = "Tên đăng nhập 3-20 ký tự: chữ không dấu, số, dấu _.";
            }
            else if (f == _email)
            {
                string v = _email.Text.Trim();
                if (v.Length == 0)
                {
                    if (AppTheme.EmailBatBuoc) _email.Loi = "Vui lòng nhập email.";
                }
                else if (!CauHinhCucBo.KiemTraEmailHopLe(v, out string loiEmail, choPhepNoiBo: false))
                {
                    _email.Loi = loiEmail;
                }
            }
            else if (f == _matKhau)
            {
                string v = _matKhau.Text;
                if (v.Length == 0) _matKhau.Loi = "Vui lòng nhập mật khẩu.";
                else if (v.Length < 8 || v.Length > 64 || !v.Any(char.IsLetter) || !v.Any(char.IsDigit))
                    _matKhau.Loi = "Mật khẩu cần 8-64 ký tự, có ít nhất một chữ và một số.";
            }
            else if (f == _xacNhan)
            {
                string v = _xacNhan.Text;
                if (v.Length == 0) _xacNhan.Loi = "Vui lòng nhập lại mật khẩu.";
                else if (v != _matKhau.Text)
                    _xacNhan.Loi = "Hai ô mật khẩu không giống nhau.";
            }
        }

        private void XoaLoi()
        {
            _hoTen.Loi = string.Empty;
            _ten.Loi = string.Empty;
            _email.Loi = string.Empty;
            _matKhau.Loi = string.Empty;
            _xacNhan.Loi = string.Empty;
            _loiChung.Text = string.Empty;
        }

        private FormField? KiemTraDuLieu(
            string hoTen, string ten, string email, string matKhau, string xacNhan)
        {
            Dictionary<string, string> loi;
            if (AppTheme.EmailBatBuoc)
            {
                loi = InputValidator.KiemTraDangKy(hoTen, ten, matKhau, xacNhan, email);
                if (!loi.ContainsKey(InputValidator.Truong.Email) &&
                    !CauHinhCucBo.KiemTraEmailHopLe(email, out string loiMailChuan, choPhepNoiBo: false))
                {
                    loi[InputValidator.Truong.Email] = loiMailChuan;
                }
            }
            else
            {
                loi = new Dictionary<string, string>();
                if (hoTen.Length == 0)
                    loi[InputValidator.Truong.HoTen] = "Vui lòng nhập họ và tên.";
                else if (hoTen.Length < 2 || hoTen.Length > 50 || !hoTen.All(c => char.IsLetter(c) || c == ' '))
                    loi[InputValidator.Truong.HoTen] = "Họ tên cần 2-50 ký tự, gồm chữ cái và khoảng trắng.";

                if (ten.Length == 0)
                    loi[InputValidator.Truong.TenDangNhap] = "Vui lòng nhập tên đăng nhập.";
                else if (!RegexTenDangNhap.IsMatch(ten))
                    loi[InputValidator.Truong.TenDangNhap] = "Tên đăng nhập 3-20 ký tự: chữ không dấu, số, dấu _.";

                if (email.Length > 0 && !CauHinhCucBo.KiemTraEmailHopLe(email, out string loiMailOpt, choPhepNoiBo: false))
                    loi[InputValidator.Truong.Email] = loiMailOpt;

                if (matKhau.Length == 0)
                    loi[InputValidator.Truong.MatKhau] = "Vui lòng nhập mật khẩu.";
                else if (matKhau.Length < 8 || matKhau.Length > 64 || !matKhau.Any(char.IsLetter) || !matKhau.Any(char.IsDigit))
                    loi[InputValidator.Truong.MatKhau] = "Mật khẩu cần 8-64 ký tự, có ít nhất một chữ và một số.";

                if (xacNhan.Length == 0)
                    loi[InputValidator.Truong.XacNhanMatKhau] = "Vui lòng nhập lại mật khẩu.";
                else if (xacNhan != matKhau)
                    loi[InputValidator.Truong.XacNhanMatKhau] = "Hai ô mật khẩu không giống nhau.";
            }

            FormField? dau = null;
            void Gan(string khoa, FormField o)
            {
                if (loi.TryGetValue(khoa, out string? tb))
                {
                    o.Loi = tb;
                    dau ??= o;
                }
            }

            Gan(InputValidator.Truong.HoTen, _hoTen);
            Gan(InputValidator.Truong.TenDangNhap, _ten);
            Gan(InputValidator.Truong.Email, _email);
            Gan(InputValidator.Truong.MatKhau, _matKhau);
            Gan(InputValidator.Truong.XacNhanMatKhau, _xacNhan);
            return dau;
        }

        private async void NutDangKy_Click(object? sender, EventArgs e)
        {
            XoaLoi();

            string hoTen = _hoTen.Text.Trim();
            string ten = _ten.Text.Trim();
            string email = _email.Text.Trim();
            string matKhau = _matKhau.Text;
            string xacNhan = _xacNhan.Text;

            FormField? oLoi = KiemTraDuLieu(hoTen, ten, email, matKhau, xacNhan);
            if (oLoi != null)
            {
                if (oLoi == _xacNhan && xacNhan.Length > 0)
                {
                    string thongBao = _xacNhan.Loi;
                    _matKhau.Clear();
                    _xacNhan.Clear();
                    _xacNhan.Loi = thongBao;
                    oLoi = _matKhau;
                }
                _vungNhap.ScrollControlIntoView(oLoi);
                oLoi.Focus();
                return;
            }

            if (AppTheme.YeuCauDongYDieuKhoan && !_dongY.Checked)
            {
                _loiChung.Text = "Vui lòng đồng ý với Điều khoản sử dụng và Chính sách quyền riêng tư.";
                _dongY.Focus();
                return;
            }

            DatDangXuLy(true);
            try
            {
                KetQuaXacThuc kq = await AppServices.Auth.DangKyAsync(
                    ten, matKhau, hoTen, email.Length == 0 ? null : email);

                switch (kq.Ma)
                {
                    case MaKetQua.ThanhCong:
                        HopThoaiThongBao.HienThanhCong(
                            FindForm(),
                            "Tạo tài khoản thành công",
                            $"Chào mừng {hoTen}! Tài khoản \"{ten}\" đã được tạo và sẵn sàng để đăng nhập.",
                            "Tiếp tục đăng nhập");

                        Shell.HienDangNhap("Tạo tài khoản thành công. Hãy đăng nhập để tiếp tục.", ten);
                        return;

                    case MaKetQua.TenDaTonTai:
                        _ten.Loi = "Tên đăng nhập này đã có người sử dụng.";
                        _vungNhap.ScrollControlIntoView(_ten);
                        _ten.Focus();
                        break;

                    case MaKetQua.EmailDaTonTai:
                        _email.Loi = string.IsNullOrWhiteSpace(kq.ThongBao)
                            ? "Email này đã gắn với tài khoản khác (mỗi tài khoản chỉ dùng 1 Email duy nhất để khôi phục mật khẩu OTP)."
                            : kq.ThongBao;
                        _vungNhap.ScrollControlIntoView(_email);
                        _email.Focus();
                        break;

                    case MaKetQua.TenHoacEmailDaTonTai:
                    {
                        bool coEmail = !string.IsNullOrWhiteSpace(kq.ThongBao) &&
                                       kq.ThongBao.Contains("email", StringComparison.OrdinalIgnoreCase);
                        bool coTen = !string.IsNullOrWhiteSpace(kq.ThongBao) &&
                                     kq.ThongBao.Contains("tên đăng nhập", StringComparison.OrdinalIgnoreCase);
                        if (coEmail && !coTen)
                        {
                            _ten.Loi = string.Empty;
                            _loiChung.Text = string.Empty;
                            _email.Loi = kq.ThongBao!;
                            _vungNhap.ScrollControlIntoView(_email);
                            _email.Focus();
                        }
                        else if (coTen && !coEmail)
                        {
                            _email.Loi = string.Empty;
                            _loiChung.Text = string.Empty;
                            _ten.Loi = kq.ThongBao!;
                            _vungNhap.ScrollControlIntoView(_ten);
                            _ten.Focus();
                        }
                        else
                        {
                            _ten.Loi = "Tên đăng nhập này có thể đã tồn tại.";
                            _email.Loi = "Hoặc email này đã gắn với tài khoản khác.";
                            _loiChung.Text = string.IsNullOrWhiteSpace(kq.ThongBao)
                                ? "Tên đăng nhập hoặc email đã được sử dụng. Vui lòng kiểm tra lại cả hai ô."
                                : kq.ThongBao;
                            _vungNhap.ScrollControlIntoView(_ten);
                            _ten.Focus();
                        }
                        break;
                    }

                    case MaKetQua.LoiKetNoi:
                        _loiChung.Text = string.IsNullOrWhiteSpace(kq.ThongBao)
                            ? "Không kết nối được tới máy chủ. Kiểm tra lại IP/cổng ở màn hình Đăng nhập."
                            : kq.ThongBao;
                        break;

                    default:
                        string tb = kq.ThongBao
                            ?? "Đã xảy ra lỗi không mong muốn. Vui lòng thử lại.";
                        if (tb.Contains("email", StringComparison.OrdinalIgnoreCase) &&
                            !tb.Contains("tên đăng nhập", StringComparison.OrdinalIgnoreCase))
                        {
                            _email.Loi = "Email này đã gắn với tài khoản khác (mỗi tài khoản chỉ dùng 1 Email duy nhất để khôi phục mật khẩu OTP).";
                            _vungNhap.ScrollControlIntoView(_email);
                            _email.Focus();
                        }
                        else
                        {
                            _loiChung.Text = tb;
                        }
                        break;
                }
            }
            catch (Exception)
            {
                _loiChung.Text = "Đã xảy ra lỗi không mong muốn. Vui lòng thử lại.";
            }
            finally
            {
                if (!IsDisposed)
                    DatDangXuLy(false);
            }
        }

        private void DatDangXuLy(bool dangXuLy)
        {
            _dangXuLy = dangXuLy;
            _nut.DangXuLy = dangXuLy;
            _nut.Enabled = !dangXuLy;
            _nut.Text = dangXuLy ? "Đang tạo tài khoản..." : "Tạo tài khoản";
        }
    }
}
