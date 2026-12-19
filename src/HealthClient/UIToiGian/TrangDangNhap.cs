using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using HealthClient.Network;
using HealthClient.Services;

namespace HealthClient.UIToiGian
{
    // Trang Dang nhap hop nhat:
    //  - Chung 1 man hinh cho User, Bac si (ContentAdmin) va Quan tri vien (SystemAdmin).
    //  - Phan quyen va xac thuc OTP (khi Server bat 2FA) duoc nhan dien tu VaiTro tra ve tu Server.
    internal sealed class TrangDangNhap : TrangXacThuc
    {
        private readonly Label _lblTd;
        private readonly Label _lblMt;
        private readonly FormField _ten = new();
        private readonly FormField _matKhau = new();
        private readonly OTich _nho = new();
        private readonly FlatButton _quen = new();
        private readonly Label _loiChung = new();
        private readonly FlatButton _nut = new();
        private readonly Control _linkDangKy;

        private readonly string? _nhacNhoGoc;
        private readonly ToolTip _tipNho = new() { AutoPopDelay = 6000, InitialDelay = 250, ReshowDelay = 120 };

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
                _ten, _matKhau, _nho, _quen, _loiChung, _nut
            });

            int yLink = _nut.Bottom + this.Px(6);
            ThemDongLienKet("Chưa có tài khoản?", "Bấm vào đây để đăng ký", yLink, () => Shell.HienDangKy());
            _linkDangKy = Cot.Controls[Cot.Controls.Count - 1];

            Cot.Height = _linkDangKy.Bottom + this.Px(6);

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
                                maskedEmail: kq.MaskedEmail);

                            if (!daXacThuc)
                            {
                                _loiChung.Text = "Đã hủy bước xác thực Email OTP.";
                                return;
                            }

                            string hoTenThuc = ketQuaOtp?.HoTen ?? kq.HoTen ?? ten;
                            string vaiTroThuc = ketQuaOtp?.VaiTro ?? kq.VaiTro ?? string.Empty;
                            int userIdThuc = ketQuaOtp?.UserId ?? kq.UserId;

                            Shell.ChiPhienNay = true;
                            Shell.GhiNhanMatKhauPhien(matKhau);
                            Shell.SessionService.ThemAuditLogLocal(ten, "Đăng nhập hệ thống", $"Vai trò: {vaiTroThuc}");
                            Shell.MoTrangChu(hoTenThuc, ten, vaiTroThuc, userIdThuc, tuCongQuanTri: true);
                            return;
                        }

                    case MaKetQua.ThanhCong:
                        string vaiTro = kq.VaiTro ?? "User";
                        bool laQuanTri = string.Equals(vaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase) ||
                                         string.Equals(vaiTro, "ContentAdmin", StringComparison.OrdinalIgnoreCase);

                        if (laQuanTri)
                        {
                            if (!Shell.CheDoCapture)
                            {
                                if (!HopThoaiXacThuc2LopAdmin.HienXacThucDangNhap(
                                        FindForm(), ten, vaiTro, out _, Shell.LaCheDoGiaoDienThuan, laAdminServer: true,
                                        kq.MaskedEmail))
                                {
                                    _ = AppServices.Auth.DangXuatAsync();
                                    _loiChung.Text = "Đã hủy bước xác thực Email OTP.";
                                    return;
                                }
                            }

                            Shell.ChiPhienNay = true;
                            Shell.GhiNhanMatKhauPhien(matKhau);
                            Shell.SessionService.ThemAuditLogLocal(ten, "Đăng nhập hệ thống", $"Vai trò: {vaiTro}");
                            Shell.MoTrangChu(kq.HoTen ?? ten, ten, vaiTro, kq.UserId, tuCongQuanTri: true);
                            return;
                        }

                        CauHinhCucBo.LuuCheDoChiPhienNay(!_nho.Checked);
                        CauHinhCucBo.LuuTenDaNho(_nho.Checked ? ten : null);
                        CauHinhCucBo.LuuMatKhauDaNho(_nho.Checked ? matKhau : null);
                        Shell.ChiPhienNay = !_nho.Checked;
                        Shell.GhiNhanMatKhauPhien(matKhau);
                        Shell.MoTrangChu(kq.HoTen ?? ten, ten, vaiTro, kq.UserId, tuCongQuanTri: false);
                        return;

                    case MaKetQua.SaiThongTin:
                        _matKhau.Clear();
                        _matKhau.Loi = "Tên đăng nhập hoặc mật khẩu không đúng.";
                        _matKhau.Focus();
                        break;

                    case MaKetQua.LoiKetNoi:
                        _loiChung.Text = string.IsNullOrWhiteSpace(kq.ThongBao)
                            ? "Không kết nối được tới máy chủ. Vui lòng kiểm tra kết nối và thử lại."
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
            _nut.Text = dangXuLy ? "Đang xác thực..." : "Đăng nhập";
            _quen.Enabled = !dangXuLy;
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
                using var dlg = new HopThoaiQuenMatKhau(_ten.Text.Trim(), laTaiKhoanQuanTri: false, emailGoiY: null);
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
                _tipNho.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
