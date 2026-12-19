using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using HealthClient.Network;
using HealthClient.Services;

namespace HealthClient.UIToiGian
{
    // Trang Dang nhap Ban 10:
    //  - Tach Cong Nguoi dung va Cong Quan tri vien (Admin / Bac si) ro rang.
    //  - Cong Quan tri vien: an tab Dang ky, an "Nho tai khoan", doi sang nhan dien Navy #0F2647,
    //    chan tai khoan User va bat buoc xac thuc 2 lop (Ma khoa PIN kieu Zalo / Email OTP).
    internal sealed class TrangDangNhap : TrangXacThuc
    {
        private readonly TabSwitch _tabCongQuanTri = new("Quản trị viên", "Bác sĩ");
        private readonly Label _lblTd;
        private readonly Label _lblMt;
        private readonly FormField _ten = new();
        private readonly FormField _matKhau = new();
        private readonly OTich _nho = new();
        private readonly Label _lblPhienAdmin = new();
        private readonly FlatButton _quen = new();
        private readonly Label _loiChung = new();
        private readonly FlatButton _nut = new();
        private readonly Control _linkDangKy;
        private readonly FlatButton _btnChuyenCongAdmin = new();
        private readonly FlatButton _btnMayChu = new();

        private readonly string? _nhacNhoGoc;
        private readonly ToolTip _tipNho = new() { AutoPopDelay = 6000, InitialDelay = 250, ReshowDelay = 120 };
        private bool _cheDoCongQuanTri;
        private bool _laTabBacSi;

        public override IButtonControl? NutMacDinh => _nut;
        public override FormField? OBatDau => _ten.Text.Length == 0 ? _ten : _matKhau;

        public TrangDangNhap(FrmVo shell, string? nhacNho, string? tenGoiY, int tabTruoc = -1)
            : base(shell, 0, tabTruoc, 440)
        {
            _nhacNhoGoc = nhacNho;

            Trai.DatCheDo(
                KieuMinhHoa.DangNhap,
                new[]
                {
                    (LucideIconKind.BookOpen, AppTheme.Chinh, AppTheme.ChipXanh, "Thông tin dễ hiểu"),
                    (LucideIconKind.ListChecks, AppTheme.Chinh, AppTheme.ChipXanh, "Nội dung chọn lọc"),
                    (LucideIconKind.Search, AppTheme.Chinh, AppTheme.ChipXanh, "Tra cứu thuận tiện")
                });

            int w = Cot.Width;

            _tabCongQuanTri.CanGiuaTheoChu = false;
            _tabCongQuanTri.VeDuongKeDay = true;
            _tabCongQuanTri.Bounds = new Rectangle(0, 0, w, this.Px(46));
            _tabCongQuanTri.Visible = false;
            _tabCongQuanTri.DuocChon += idx => ApDungTabCongQuanTri(idx == 1);
            Cot.Controls.Add(_tabCongQuanTri);

            _lblTd = TaoTieuDe("Chào mừng trở lại", this.Px(46));
            _lblMt = TaoMoTa(_nhacNhoGoc ?? "Đăng nhập để tiếp tục hành trình chăm sóc sức khỏe của bạn.", _lblTd.Bottom + this.Px(2), 30);
            Cot.Controls.Add(_lblTd);
            Cot.Controls.Add(_lblMt);

            _ten.Nhan = "Tên đăng nhập";
            _ten.BatBuoc = true;
            _ten.IconTrai = LucideIconKind.User;
            _ten.HienNutXoa = true;
            _ten.PlaceholderText = "Nhập tên đăng nhập";
            _ten.MaxLength = 20;
            _ten.Location = new Point(0, _lblMt.Bottom + this.Px(4));
            _ten.Width = w;
            GanGoiY(_ten, "Tên đăng nhập hợp lệ gồm:",
                "Từ 3 đến 20 ký tự",
                "Chữ cái không dấu, chữ số hoặc dấu gạch dưới (_)",
                "Là tên bạn đã đặt khi đăng ký tài khoản");

            _matKhau.Nhan = "Mật khẩu";
            _matKhau.BatBuoc = true;
            _matKhau.IconTrai = LucideIconKind.Lock;
            _matKhau.LaMatKhau = true;
            _matKhau.PlaceholderText = "Nhập mật khẩu";
            _matKhau.MaxLength = 64;
            _matKhau.Location = new Point(0, _ten.Bottom + this.Px(2));
            _matKhau.Width = w;
            GanGoiY(_matKhau, "Quy tắc mật khẩu:",
                "Độ dài từ 8 đến 64 ký tự",
                "Có ít nhất một chữ cái và một chữ số",
                "Nhấn biểu tượng con mắt để xem hoặc ẩn mật khẩu");

            int yHangNho = _matKhau.Bottom + this.Px(2);
            _nho.Text = "Ghi nhớ đăng nhập";
            _nho.Font = AppTheme.ChuNhoDam;
            _nho.ForeColor = AppTheme.ChuPhu;
            _nho.Bounds = new Rectangle(0, yHangNho, this.Px(210), this.Px(28));
            _tipNho.SetToolTip(_nho, "Bỏ tích: chỉ giữ đăng nhập trong phiên này.");

            _lblPhienAdmin.AutoSize = false;
            _lblPhienAdmin.UseMnemonic = false;
            _lblPhienAdmin.Text = "Bảo vệ bằng mã xác minh Email";
            _lblPhienAdmin.Font = AppTheme.ChuNhoDam;
            _lblPhienAdmin.ForeColor = AppTheme.Chinh;
            _lblPhienAdmin.TextAlign = ContentAlignment.MiddleLeft;
            _lblPhienAdmin.Bounds = new Rectangle(0, yHangNho, this.Px(260), this.Px(28));
            _lblPhienAdmin.Visible = false;

            _quen.Kieu = KieuNut.Chu;
            _quen.CanPhai = true;
            _quen.Text = "Quên mật khẩu?";
            _quen.Font = AppTheme.ChuDam;
            _quen.Bounds = new Rectangle(w - this.Px(148), yHangNho, this.Px(147), this.Px(28));
            _quen.Click += (_, _) => MoQuenMatKhau();

            _loiChung.AutoSize = false;
            _loiChung.UseMnemonic = false;
            _loiChung.Font = AppTheme.ChuNhoDam;
            _loiChung.ForeColor = AppTheme.Loi;
            _loiChung.TextAlign = ContentAlignment.TopLeft;
            _loiChung.Bounds = new Rectangle(0, _nho.Bottom + this.Px(2), w, this.Px(38));

            _nut.Text = "Đăng nhập";
            _nut.Kieu = KieuNut.Chinh;
            _nut.BanKinhBo = 10;
            _nut.MuiTen = true;
            _nut.Font = AppTheme.ChuNut;
            _nut.Bounds = new Rectangle(0, _loiChung.Bottom + this.Px(2), w, this.Px(44));
            _nut.Click += NutDangNhap_Click;

            Cot.Controls.AddRange(new Control[]
            {
                _ten, _matKhau, _nho, _lblPhienAdmin, _quen, _loiChung, _nut
            });

            int yLink = _nut.Bottom + this.Px(6);
            ThemDongLienKet("Chưa có tài khoản?", "Bấm vào đây để đăng ký", yLink, () => Shell.HienDangKy());
            _linkDangKy = Cot.Controls[Cot.Controls.Count - 1];

            _btnChuyenCongAdmin.Text = "Cổng Quản trị viên (Admin / Bác sĩ) →";
            _btnChuyenCongAdmin.Kieu = KieuNut.Chu;
            _btnChuyenCongAdmin.LucideIcon = LucideIconKind.UserCog;
            _btnChuyenCongAdmin.Font = AppTheme.ChuNhoDam;
            _btnChuyenCongAdmin.Bounds = new Rectangle(0, _linkDangKy.Bottom, w, this.Px(26));
            _btnChuyenCongAdmin.Click += (_, _) => DatCheDoCongQuanTri(!_cheDoCongQuanTri);
            Cot.Controls.Add(_btnChuyenCongAdmin);

            _btnMayChu.Kieu = KieuNut.Chu;
            _btnMayChu.LucideIcon = LucideIconKind.Monitor;
            _btnMayChu.MauChuTuyChinh = AppTheme.ChuPhu;
            _btnMayChu.Font = AppTheme.ChuNho;
            _btnMayChu.Bounds = new Rectangle(0, _btnChuyenCongAdmin.Bottom, w, this.Px(24));
            _btnMayChu.Click += (_, _) => MoCauHinhMayChu();
            CapNhatNhanMayChu();
            Cot.Controls.Add(_btnMayChu);

            Cot.Height = _btnMayChu.Bottom + this.Px(6);

            TcpClientHelper.Shared.EndpointChanged += OnEndpointChanged;

            string? daNho = CauHinhCucBo.DocTenDaNho();
            bool chiPhienNay = CauHinhCucBo.DocCheDoChiPhienNay();
            if (!string.IsNullOrEmpty(tenGoiY))
            {
                _ten.Text = tenGoiY;
                _nho.Checked = !chiPhienNay && string.Equals(tenGoiY, daNho, StringComparison.OrdinalIgnoreCase);
            }
            else if (!chiPhienNay && !string.IsNullOrEmpty(daNho))
            {
                _ten.Text = daNho;
                _nho.Checked = true;

                string? matKhauDaNho = CauHinhCucBo.DocMatKhauDaNho();
                if (!string.IsNullOrEmpty(matKhauDaNho))
                    _matKhau.Text = matKhauDaNho;
            }
            else
            {
                _nho.Checked = !chiPhienNay && false;
            }

            CanGiua();
        }

        internal void DatCheDoCongQuanTriChoCapture(bool bat)
        {
            DatCheDoCongQuanTri(bat);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Shift | Keys.A))
            {
                DatCheDoCongQuanTri(!_cheDoCongQuanTri);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void DatCheDoCongQuanTri(bool bat)
        {
            _cheDoCongQuanTri = bat;
            CheDoNenQuanTri = bat;
            CapNhatNenXacThuc();
            _loiChung.Text = string.Empty;
            _ten.Loi = string.Empty;
            _matKhau.Loi = string.Empty;

            Tab.Visible = !bat;
            _tabCongQuanTri.Visible = bat;
            _nho.Visible = !bat;
            _lblPhienAdmin.Visible = bat;
            _linkDangKy.Visible = !bat;

            if (bat)
            {
                Trai.DatCheDo(
                    KieuMinhHoa.QuanTri,
                    new[]
                    {
                        (LucideIconKind.ShieldCheck, AppTheme.Chinh, AppTheme.ChipXanh, "Truy cập ủy quyền"),
                        (LucideIconKind.Database, AppTheme.Chinh, AppTheme.ChipXanh, "Dữ liệu tin cậy"),
                        (LucideIconKind.Lock, AppTheme.Chinh, AppTheme.ChipXanh, "Vận hành an toàn")
                    });
                _nho.Checked = false;
                _matKhau.Clear();
                _tabCongQuanTri.Bounds = new Rectangle(0, 0, Cot.Width, this.Px(46));
                _tabCongQuanTri.DatChiSoKhongTruot(0);
                _lblTd.Top = this.Px(54);
                _lblMt.Top = _lblTd.Bottom + this.Px(2);
                _ten.Top = _lblMt.Bottom + this.Px(6);
                _matKhau.Top = _ten.Bottom + this.Px(3);
                int yHang = _matKhau.Bottom + this.Px(3);
                _lblPhienAdmin.Top = yHang;
                _quen.Top = yHang;
                _loiChung.Bounds = new Rectangle(0, yHang + this.Px(30), Cot.Width, this.Px(46));
                _nut.BanKinhBo = 10;
                _nut.Bounds = new Rectangle(0, _loiChung.Bottom + this.Px(4), Cot.Width, this.Px(46));
                _btnChuyenCongAdmin.Text = "Quay lại Cổng Người dùng";
                _btnChuyenCongAdmin.LucideIcon = LucideIconKind.ArrowLeft;
                _btnChuyenCongAdmin.Height = this.Px(26);
                _btnChuyenCongAdmin.Top = _nut.Bottom + this.Px(8);
                _btnMayChu.Height = this.Px(24);
                _btnMayChu.Top = _btnChuyenCongAdmin.Bottom;
                Cot.Height = _btnMayChu.Bottom + this.Px(8);
                ApDungTabCongQuanTri(false);
            }
            else
            {
                _laTabBacSi = false;
                Trai.DatCheDo(
                    KieuMinhHoa.DangNhap,
                    new[]
                    {
                        (LucideIconKind.BookOpen, AppTheme.Chinh, AppTheme.ChipXanh, "Thông tin dễ hiểu"),
                        (LucideIconKind.ListChecks, AppTheme.Chinh, AppTheme.ChipXanh, "Nội dung chọn lọc"),
                        (LucideIconKind.Search, AppTheme.Chinh, AppTheme.ChipXanh, "Tra cứu thuận tiện")
                    });
                _lblTd.Text = "Chào mừng trở lại";
                _lblTd.Top = this.Px(46);
                _lblMt.Text = _nhacNhoGoc ?? "Đăng nhập để tiếp tục hành trình chăm sóc sức khỏe của bạn.";
                _lblMt.Height = this.Px(30);
                _lblMt.Top = _lblTd.Bottom + this.Px(2);
                _ten.Top = _lblMt.Bottom + this.Px(4);
                _matKhau.Top = _ten.Bottom + this.Px(2);
                int yHang = _matKhau.Bottom + this.Px(2);
                _nho.Top = yHang;
                _nho.Checked = !CauHinhCucBo.DocCheDoChiPhienNay() && !string.IsNullOrEmpty(CauHinhCucBo.DocTenDaNho());
                _quen.Top = yHang;
                _loiChung.Bounds = new Rectangle(0, _nho.Bottom + this.Px(2), Cot.Width, this.Px(38));
                _nut.Text = "Đăng nhập";
                _nut.BanKinhBo = 10;
                _nut.MauNenTuyChinh = null;
                _nut.MauNenGradCuoiTuyChinh = null;
                _nut.MauNenHoverTuyChinh = null;
                _nut.Bounds = new Rectangle(0, _loiChung.Bottom + this.Px(2), Cot.Width, this.Px(44));
                _linkDangKy.Top = _nut.Bottom + this.Px(6);
                _btnChuyenCongAdmin.Text = "Cổng Quản trị viên (Admin / Bác sĩ) →";
                _btnChuyenCongAdmin.LucideIcon = LucideIconKind.UserCog;
                _btnChuyenCongAdmin.Height = this.Px(26);
                _btnChuyenCongAdmin.Top = _linkDangKy.Bottom;
                _btnMayChu.Height = this.Px(24);
                _btnMayChu.Top = _btnChuyenCongAdmin.Bottom;
                Cot.Height = _btnMayChu.Bottom + this.Px(6);
            }

            CanGiua();
            _ten.Focus();
        }

        private void ApDungTabCongQuanTri(bool laBacSi)
        {
            _laTabBacSi = laBacSi;
            _loiChung.Text = string.Empty;
            _ten.Loi = string.Empty;
            _matKhau.Loi = string.Empty;

            if (laBacSi)
            {
                Color teal = Color.FromArgb(15, 118, 110);
                _tabCongQuanTri.MauNhanTuyChinh = teal;
                _tabCongQuanTri.MauNenTabChonTuyChinh = AppTheme.ChipMint;
                _lblTd.Text = "Đăng nhập Bác sĩ";
                _lblMt.Text = "Dành cho bác sĩ biên tập y khoa và tư vấn người dùng.";
                _lblPhienAdmin.ForeColor = teal;
                _nut.Text = "Đăng nhập Bác sĩ";
                _nut.MauNenTuyChinh = teal;
                _nut.MauNenGradCuoiTuyChinh = null;
                _nut.MauNenHoverTuyChinh = Color.FromArgb(17, 94, 89);
            }
            else
            {
                _tabCongQuanTri.MauNhanTuyChinh = null;
                _tabCongQuanTri.MauNenTabChonTuyChinh = null;
                _lblTd.Text = "Đăng nhập Quản trị viên";
                _lblMt.Text = "Dành cho tài khoản quản trị hệ thống được cấp quyền.";
                _lblPhienAdmin.ForeColor = AppTheme.Chinh;
                _nut.Text = "Đăng nhập Quản trị";
                _nut.MauNenTuyChinh = null;
                _nut.MauNenGradCuoiTuyChinh = null;
                _nut.MauNenHoverTuyChinh = null;
            }

            _nut.Invalidate();
            _ten.Focus();
        }

        private async void NutDangNhap_Click(object? sender, EventArgs e)
        {
            _ten.Loi = string.Empty;
            _matKhau.Loi = string.Empty;
            _loiChung.Text = string.Empty;

            string ten = _ten.Text.Trim();
            string matKhau = _matKhau.Text;

            bool thieu = false;
            if (ten.Length == 0)
            {
                _ten.Loi = "Vui lòng nhập tên đăng nhập.";
                thieu = true;
            }
            if (matKhau.Length == 0)
            {
                _matKhau.Loi = "Vui lòng nhập mật khẩu.";
                thieu = true;
            }
            if (thieu)
            {
                if (ten.Length == 0) _ten.Focus(); else _matKhau.Focus();
                return;
            }

            DatDangXuLy(true);
            try
            {
                if (_cheDoCongQuanTri)
                {
                    string hoTen = string.Empty;
                    string vaiTro = string.Empty;
                    int userId = 0;

                    KetQuaXacThuc? kqSrv = null;
                    bool laAdminServer = false;
                    if (Shell.LaCheDoGiaoDienThuan)
                    {
                        vaiTro = _laTabBacSi ? "ContentAdmin" : "SystemAdmin";
                        hoTen = _laTabBacSi ? $"Bác sĩ ({ten})" : $"Quản trị viên ({ten})";
                        userId = _laTabBacSi ? 2 : 1;
                    }
                    else
                    {
                        kqSrv = await AppServices.Auth.DangNhapAsync(ten, matKhau);

                        if (kqSrv.Ma == MaKetQua.CanXacThuc2FaAdmin)
                        {
                            string vaiTroTab = _laTabBacSi ? "ContentAdmin" : "SystemAdmin";
                            bool daXacThuc = HopThoaiXacThuc2LopAdmin.HienXacThucDangNhap(
                                owner: FindForm(),
                                username: ten,
                                vaiTro: vaiTroTab,
                                ketQua: out var ketQuaOtp,
                                cheDoCapture: false,
                                laAdminServer: true,
                                needBindEmail: kqSrv.NeedBindEmail,
                                maskedEmail: kqSrv.MaskedEmail,
                                pendingAuthToken: kqSrv.PendingAuthToken);

                            if (!daXacThuc)
                                return;

                            // Lấy thông tin thật từ Server sau khi verify OTP
                            hoTen = ketQuaOtp?.HoTen ?? kqSrv.HoTen ?? ten;
                            vaiTro = ketQuaOtp?.VaiTro ?? kqSrv.VaiTro ?? vaiTroTab;
                            userId = ketQuaOtp?.UserId ?? kqSrv.UserId;
                            laAdminServer = true;
                        }
                        else
                        {
                            laAdminServer = kqSrv.Ma == MaKetQua.ThanhCong &&
                                (string.Equals(kqSrv.VaiTro, "ContentAdmin", StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(kqSrv.VaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(kqSrv.VaiTro, "Doctor", StringComparison.OrdinalIgnoreCase));


                            if (laAdminServer)
                            {
                                hoTen = kqSrv.HoTen ?? ten;
                                vaiTro = kqSrv.VaiTro!;
                                userId = kqSrv.UserId;
                            }
                            else if (kqSrv.Ma == MaKetQua.ThanhCong)
                            {
                                _ = AppServices.Auth.DangXuatAsync();
                                Shell.SessionService.ThemAuditLogLocal(ten, "Từ chối Cổng Quản trị", "Tài khoản User không có quyền quản trị");
                                _matKhau.Clear();
                                _loiChung.Text = "Tài khoản này không có quyền Quản trị. Vui lòng quay lại Cổng Người dùng.";
                                return;
                            }
                            else if (kqSrv.Ma == MaKetQua.LoiKetNoi)
                            {
                                _loiChung.Text = string.IsNullOrWhiteSpace(kqSrv.ThongBao)
                                    ? "Không kết nối được tới máy chủ. Bấm \"Máy chủ\" bên dưới để kiểm tra IP/cổng."
                                    : kqSrv.ThongBao;
                                return;
                            }
                            else if (kqSrv.Ma == MaKetQua.LoiKhac)
                            {
                                _matKhau.Clear();
                                _loiChung.Text = string.IsNullOrWhiteSpace(kqSrv.ThongBao)
                                    ? "Không thể đăng nhập lúc này."
                                    : kqSrv.ThongBao;
                                _matKhau.Focus();
                                return;
                            }
                            else
                            {
                                _matKhau.Clear();
                                _matKhau.Loi = "Tên đăng nhập hoặc mật khẩu Quản trị chưa đúng.";
                                _loiChung.Text = "Liên hệ Quản trị viên hệ thống nếu bạn chưa được cấp tài khoản.";
                                _matKhau.Focus();
                                return;
                            }
                        }
                    }

                    bool dungVaiTroTab = _laTabBacSi
                        ? string.Equals(vaiTro, "ContentAdmin", StringComparison.OrdinalIgnoreCase)
                        : string.Equals(vaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase);
                    if (!dungVaiTroTab)
                    {
                        if (laAdminServer) _ = AppServices.Auth.DangXuatAsync();
                        _matKhau.Clear();
                        _loiChung.Text = _laTabBacSi
                            ? "Tài khoản này thuộc Quản trị viên. Vui lòng chuyển sang tab \"Quản trị viên\"."
                            : "Tài khoản này thuộc vai trò Bác sĩ. Vui lòng chuyển sang tab \"Bác sĩ\".";
                        _matKhau.Focus();
                        return;
                    }

                    bool serverYeuCau2Fa = laAdminServer &&
                        kqSrv?.Ma != MaKetQua.CanXacThuc2FaAdmin &&
                        (kqSrv?.NeedBindEmail.HasValue == true || !string.IsNullOrWhiteSpace(kqSrv?.PendingAuthToken));
                    if (Shell.LaCheDoGiaoDienThuan || serverYeuCau2Fa)
                    {
                        bool? needBindEmail = laAdminServer ? kqSrv?.NeedBindEmail : null;
                        string? maskedEmail = laAdminServer ? kqSrv?.MaskedEmail : null;
                        string? pendingAuthToken = laAdminServer ? kqSrv?.PendingAuthToken : null;

                        if (!HopThoaiXacThuc2LopAdmin.HienXacThucDangNhap(
                                FindForm(), ten, vaiTro, out _, Shell.LaCheDoGiaoDienThuan, laAdminServer,
                                needBindEmail, maskedEmail, pendingAuthToken))
                        {
                            if (laAdminServer) _ = AppServices.Auth.DangXuatAsync();
                            _loiChung.Text = "Đã hủy bước xác thực Email OTP.";
                            return;
                        }
                    }

                    Shell.ChiPhienNay = true;
                    Shell.GhiNhanMatKhauPhien(matKhau);
                    Shell.SessionService.ThemAuditLogLocal(ten, "Đăng nhập Cổng Quản trị", $"Vai trò: {vaiTro}");
                    Shell.MoTrangChu(hoTen, ten, vaiTro, userId, tuCongQuanTri: true);
                    return;
                }

                KetQuaXacThuc kq = await AppServices.Auth.DangNhapAsync(ten, matKhau);

                switch (kq.Ma)
                {
                    case MaKetQua.CanXacThuc2FaAdmin:
                        {
                            bool daXacThuc = HopThoaiXacThuc2LopAdmin.HienXacThucDangNhap(
                                owner: FindForm(),
                                username: ten,
                                vaiTro: kq.VaiTro ?? string.Empty,
                                ketQua: out var ketQuaOtp,
                                cheDoCapture: false,
                                laAdminServer: true,
                                needBindEmail: kq.NeedBindEmail,
                                maskedEmail: kq.MaskedEmail,
                                pendingAuthToken: kq.PendingAuthToken);

                            if (!daXacThuc)
                                return;

                            string hoTenThuc = ketQuaOtp?.HoTen ?? kq.HoTen ?? ten;
                            string vaiTroThuc = ketQuaOtp?.VaiTro ?? kq.VaiTro ?? string.Empty;
                            int userIdThuc = ketQuaOtp?.UserId ?? kq.UserId;

                            Shell.ChiPhienNay = true;
                            Shell.GhiNhanMatKhauPhien(matKhau);
                            Shell.MoTrangChu(hoTenThuc, ten, vaiTroThuc, userIdThuc, tuCongQuanTri: true);
                            return;
                        }

                    case MaKetQua.ThanhCong:
                        CauHinhCucBo.LuuCheDoChiPhienNay(!_nho.Checked);
                        CauHinhCucBo.LuuTenDaNho(_nho.Checked ? ten : null);
                        CauHinhCucBo.LuuMatKhauDaNho(_nho.Checked ? matKhau : null);
                        Shell.ChiPhienNay = !_nho.Checked;
                        Shell.GhiNhanMatKhauPhien(matKhau);
                        Shell.MoTrangChu(kq.HoTen ?? ten, ten, kq.VaiTro, kq.UserId, tuCongQuanTri: false);
                        return;

                    case MaKetQua.SaiThongTin:
                        _matKhau.Clear();
                        _matKhau.Loi = "Tên đăng nhập hoặc mật khẩu không đúng.";
                        _matKhau.Focus();
                        break;

                    case MaKetQua.LoiKetNoi:
                        _loiChung.Text = string.IsNullOrWhiteSpace(kq.ThongBao)
                            ? "Không kết nối được tới máy chủ. Bấm \"Máy chủ\" bên dưới để kiểm tra IP/cổng."
                            : kq.ThongBao;
                        break;

                    default:
                        _loiChung.Text = kq.ThongBao
                            ?? "Đã xảy ra lỗi không mong muốn. Vui lòng thử lại.";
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
            _nut.DangXuLy = dangXuLy;
            _nut.Enabled = !dangXuLy;
            _nut.Text = dangXuLy
                ? "Đang xác thực..."
                : (_cheDoCongQuanTri ? (_laTabBacSi ? "Đăng nhập Bác sĩ" : "Đăng nhập Quản trị") : "Đăng nhập");
            _quen.Enabled = !dangXuLy;
            _tabCongQuanTri.Enabled = !dangXuLy;
            _btnChuyenCongAdmin.Enabled = !dangXuLy;
            _btnMayChu.Enabled = !dangXuLy;
        }

        private void CapNhatNhanMayChu()
        {
            if (IsDisposed) return;
            _btnMayChu.Text = $"Máy chủ: {TcpClientHelper.Shared.Host}:{TcpClientHelper.Shared.Port} · Đổi / Kiểm tra";
        }

        private void OnEndpointChanged()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(CapNhatNhanMayChu); } catch { }
                return;
            }
            CapNhatNhanMayChu();
        }

        private void MoCauHinhMayChu()
        {
            Form? chu = FindForm();
            using var nenToi = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Bounds = chu?.Bounds ?? Screen.FromControl(this).Bounds,
                BackColor = Color.Black,
                Opacity = 0.35
            };
            if (chu != null) nenToi.Show(chu);

            try
            {
                using var dlg = new HopThoaiKetNoiServer();
                dlg.ShowDialog(nenToi);
                CapNhatNhanMayChu();
            }
            finally
            {
                nenToi.Close();
                chu?.Activate();
            }
        }

        private void MoQuenMatKhau()
        {
            if (!AppTheme.BatHopThoaiQuenMatKhau)
            {
                _loiChung.Text = "Chức năng khôi phục mật khẩu đang được hoàn thiện.";
                return;
            }

            Form? chu = FindForm();
            using var nenToi = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Bounds = chu?.Bounds ?? Screen.FromControl(this).Bounds,
                BackColor = Color.Black,
                Opacity = 0.35
            };
            if (chu != null) nenToi.Show(chu);

            try
            {
                string? emailGoiY = _cheDoCongQuanTri
                    ? CauHinhCucBo.TimTaiKhoanQuanTri(_ten.Text.Trim())?.Email
                    : null;
                using var dlg = new HopThoaiQuenMatKhau(_ten.Text.Trim(), laTaiKhoanQuanTri: _cheDoCongQuanTri, emailGoiY: emailGoiY);
                if (dlg.ShowDialog(nenToi) == DialogResult.OK && !string.IsNullOrEmpty(dlg.TenDaDatLai))
                {
                    _ten.Text = dlg.TenDaDatLai;
                    _matKhau.Clear();
                    _matKhau.Focus();
                }
            }
            finally
            {
                nenToi.Close();
                chu?.Activate();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                TcpClientHelper.Shared.EndpointChanged -= OnEndpointChanged;
                _tipNho.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
