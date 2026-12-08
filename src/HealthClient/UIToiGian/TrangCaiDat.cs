using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;
using HealthClient.Network;
using HealthClient.Services;
using HealthShared;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Man 2 & Man 3a: Cai dat tai khoan (4 tab):
    /// Tab 0: Thiet bi dang nhap / Thiet bi & Phien dang nhap (voi Admin & Bac si gop chung sub-tab Lich su dang nhap)
    /// Tab 1: Tu khoa & Ma PIN (6 so) khi khong hoat dong
    /// Tab 2: Am thanh, Giao dien & Trang thai dich vu (+ Cau hinh nang cao thu gon cho SystemAdmin)
    /// Tab 3: Bao mat & Du lieu (Che do phien, Email OTP, Dong bo & du lieu)
    /// </summary>
    internal sealed class TrangCaiDat : UserControl, ITrang, ICoOverlay
    {
        private readonly FrmVo _shell;
        private readonly KhungChucNangTrai _khung;
        private readonly Panel _vungNoiDung;
        private readonly KhungCuonMuot _cuon = new();
        private readonly PanelMuot _noiDungCuon = new();

        private readonly Label _lblTieuDe = new();
        private readonly TabSwitch _tabs;

        // Tab 0: Thiet bi dang nhap / Thiet bi & Phien dang nhap
        private readonly Panel _pnlTabThietBi = new();
        private readonly TabSwitch _subTabsThietBi = new("Thiết bị đang hoạt động", "Lịch sử đăng nhập");
        private readonly TheBoGocPanel _bannerCanhBaoMoi = new();
        private readonly Label _lblBannerMoi = new();
        private readonly FlatButton _btnLaToi = new();
        private readonly FlatButton _btnKhongPhaiToi = new();
        private readonly TheBoGocPanel _cardThietBi = new();
        private readonly Label _lblTieuDeTb = new();
        private readonly Label _lblBadgeSoMay = new();
        private readonly FlatButton _btnLamMoiTb = new();
        private readonly Panel _pnlDsThietBi = new();
        private readonly Label _lblGhiChuOtp = new();
        private readonly FlatButton _btnXemLichSuDangNhap = new();
        private readonly FlatButton _btnDangXuatAll = new();
        private readonly TheBoGocPanel _cardLichSuPhien = new();
        private readonly Label _lblTieuDeLsPhien = new();
        private readonly OChonBoGoc _cboMocLsPhien = new();
        private readonly OChonNgayBoGoc _dtTuLsPhien = new();
        private readonly Label _lblDenLsPhien = new();
        private readonly OChonNgayBoGoc _dtDenLsPhien = new();
        private readonly FlatButton _btnLamMoiLsPhien = new();
        private readonly Panel _pnlDsLsPhien = new();

        // Tab 1: Tu khoa & Ma PIN
        private readonly Panel _pnlTabTuDangXuat = new();
        private readonly TheBoGocPanel _cardTuDangXuat = new();
        private readonly NhomNutChonDon _chonHanhDongHetGio = new("Khóa màn hình bằng PIN 6 số", "Tự động đăng xuất");
        private readonly Label _lblGhiChuHetGio = new();
        private readonly OChonBoGoc _cboThoiGian = new();
        private readonly FlatButton _btnXemThu30s = new();
        private readonly FlatButton _btnLuuThoiGian = new();
        private readonly TheBoGocPanel _cardPinKhoaManHinh = new();
        private readonly Label _lblTrangThaiPinTab1 = new();
        private readonly FlatButton _btnTaoDoiPinTab1 = new();
        private readonly FlatButton _btnXoaPinTab1 = new();

        // Tab 2: Am thanh & Giao dien
        private readonly Panel _pnlTabAmThanh = new();
        private readonly TheBoGocPanel _cardAmThanh = new();
        private readonly OTich _chkBatAmThanh = new();
        private readonly List<NutAmDieuCard> _dsAmDieu = new();
        private readonly Label _lblTepTuyChinh = new();
        private readonly FlatButton _btnChonTepWav = new();
        private readonly FlatButton _btnNgheThu = new();
        private readonly OTich _chkLuonPhat115 = new();
        private readonly FlatButton _btnNgheThu115 = new();
        private readonly TheBoGocPanel _cardTuyChonThongBao = new();
        private readonly List<OTich> _dsTuyChonThongBao = new();
        private bool _dangNapTuyChonThongBao;
        private readonly TheBoGocPanel _cardGiaoDien = new();
        private readonly Label _lblCheDoHienThi = new();
        private readonly NhomNutChonDon _chonCheDoHienThi = new("Sáng tiêu chuẩn", "Dịu mắt ấm áp", "Tương phản cao");
        private readonly List<NutBangMauCard> _dsBangMau = new();
        private readonly Label _lblCoChuDoc = new();
        private readonly NhomNutChonDon _chonCoChuDoc = new("Thu gọn", "Bình thường", "Lớn dễ đọc");
        private readonly Label _lblBoGocNut = new();
        private readonly NhomNutChonDon _chonBoGocNut = new("Gọn gàng (8px)", "Bo tròn mềm (12px)");
        private readonly OTich _chkGiamChuyenDong = new();
        private readonly TheBoGocPanel _cardKetNoiServer = new();
        private readonly Label _lblTrangThaiDichVu = new();
        private readonly FlatButton _btnKiemTraDichVu = new();
        private readonly FlatButton _btnMoNangCao = new();
        private readonly Panel _pnlKetNoiNangCao = new();
        private readonly OTich _chkTuDongDoLan = new();
        private readonly FlatButton _btnDoLan8888 = new();
        private readonly Label _lblServerHost = new();
        private readonly ONhapBoGoc _txtServerHost = new();
        private readonly Label _lblServerPort = new();
        private readonly ONhapBoGoc _txtServerPort = new();
        private readonly FlatButton _btnLuuKetNoi = new();
        private readonly Label _lblTrangThaiServer = new();

        // Tab 3: Bao mat & Du lieu
        private readonly Panel _pnlTabBaoMat = new();
        private readonly TheBoGocPanel _cardBaoMat = new();
        private readonly NhomNutChonDon _chonCheDoPhien = new("Ghi nhớ đăng nhập", "Chỉ phiên này");
        private readonly Label _lblCheDoKhoaAdmin = new();
        private readonly Label _lblMoTaCheDoPhien = new();
        private readonly FlatButton _btnDoiMkOtp = new();
        private readonly Label _lblGhiChuDoiMk = new();
        private readonly TheBoGocPanel _cardDongBoDuLieu = new();
        private readonly Label _lblTieuDeDongBo = new();
        private readonly Label _lblCapNhatGanNhat = new();
        private readonly Label _lblDungLuongDem = new();
        private readonly FlatButton _btnDongBoNgay = new();
        private readonly FlatButton _btnTaiBanSaoDuLieu = new();
        private readonly FlatButton _btnXuatNhatKyCsv = new();
        private readonly FlatButton _btnDonBoNhoDem = new();
        private readonly FlatButton _btnXoaToanBoLichSu = new();
        private readonly FlatButton _btnKhoaManHinh = new();

        private static readonly (int Phut, string Nhan)[] CacMucThoiGian =
        {
            (1, "1 phút"), (2, "2 phút"), (3, "3 phút"), (5, "5 phút"), (10, "10 phút"),
            (15, "15 phút"), (20, "20 phút"), (25, "25 phút"), (30, "30 phút"), (45, "45 phút"),
            (60, "1 giờ"), (120, "2 giờ"), (180, "3 giờ"), (240, "4 giờ"), (300, "5 giờ")
        };

        private int _tabHienTai;
        private int _subTabThietBi;
        private int _phutDangChon;
        private bool _coBannerMoi;
        private bool _moCauHinhNangCao;
        private List<SessionInfoPayload> _dsPhien = new();
        private List<LichSuPhienItem> _dsLichSuPhien = new();
        private bool _dangBoTri;

        public IButtonControl? NutMacDinh => null;
        public FormField? OBatDau => null;

        public TrangCaiDat(FrmVo shell, int tabMacDinh = 0)
        {
            _shell = shell;
            _tabHienTai = Math.Clamp(tabMacDinh, 0, 3);
            _phutDangChon = _shell.SoPhutTuDangXuat;
            _tabs = new TabSwitch(
                _shell.CoQuyenQuanTri ? "Thiết bị & Phiên đăng nhập" : "Thiết bị đăng nhập",
                "Tự khóa & Mã PIN",
                "Âm thanh & Giao diện",
                "Bảo mật & Dữ liệu");

            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _khung = new KhungChucNangTrai(_shell, MucMenuTrai.CaiDat);
            _vungNoiDung = _khung.NoiDung;

            TaoGiaoDien();
            _vungNoiDung.Controls.Add(_cuon);
            Controls.Add(_khung);

            _shell.CanhBaoDangNhapMoiThayDoi += OnCanhBaoThayDoi;
            CauHinhCucBo.CaiDatAmThanhThayDoi += OnAmThanhThayDoi;
            _vungNoiDung.Resize += (_, _) => BoTri();
            _cuon.Resize += (_, _) => BoTri();
            _cuon.CanBoTriLai += () => { if (!IsDisposed) BoTri(); };

            ChonTab(_tabHienTai);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _shell.CanhBaoDangNhapMoiThayDoi -= OnCanhBaoThayDoi;
                CauHinhCucBo.CaiDatAmThanhThayDoi -= OnAmThanhThayDoi;
            }
            base.Dispose(disposing);
        }

        private void OnAmThanhThayDoi()
        {
            if (!IsDisposed) DongBoTrangThaiAmThanh();
        }

        private void OnCanhBaoThayDoi(NewLoginAlertPayload? alert)
        {
            _ = alert;
            if (IsDisposed) return;
            _ = CapNhatBannerVaTaiPhienAsync();
        }

        private async Task CapNhatBannerVaTaiPhienAsync()
        {
            CapNhatBannerDangNhapMoi();
            await TaiDanhSachPhienAsync();
        }

        public IEnumerable<Control> OverlayHienThi() => _khung.OverlayHienThi();

        internal void ChonTabChoCapture(int tab) => ChonTab(tab);

        internal void CuonXuongGiaoDienChoCapture(bool cuonDenKetNoi = false)
        {
            ChonTab(2);
            int targetY = cuonDenKetNoi
                ? Math.Max(0, _cuon.AutoScrollMinSize.Height - _cuon.ClientSize.Height)
                : Math.Max(0, _pnlTabAmThanh.Top + _cardGiaoDien.Top - this.Px(8));
            _cuon.AutoScrollPosition = new Point(0, targetY);
            _cuon.DongBoThanhCuon();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _ = TaiDanhSachPhienAsync();
        }

        private void TaoGiaoDien()
        {
            _cuon.Dock = DockStyle.Fill;
            _cuon.BackColor = AppTheme.Nen;
            _noiDungCuon.BackColor = AppTheme.Nen;
            _cuon.Controls.Add(_noiDungCuon);

            _lblTieuDe.AutoSize = false;
            _lblTieuDe.UseMnemonic = false;
            _lblTieuDe.Text = "Cài đặt tài khoản";
            _lblTieuDe.Font = AppTheme.ChuTieuDeMan;
            _lblTieuDe.ForeColor = AppTheme.TieuDeMau;

            _tabs.CanGiuaTheoChu = false;
            _tabs.VeDuongKeDay = true;
            _tabs.DatChiSoKhongTruot(_tabHienTai);
            _tabs.DuocChon += ChonTab;

            TaoTabThietBi();
            TaoTabTuDangXuat();
            TaoTabAmThanh();
            TaoTabBaoMat();

            _noiDungCuon.Controls.AddRange(new Control[]
            {
                _lblTieuDe, _tabs, _pnlTabThietBi, _pnlTabTuDangXuat, _pnlTabAmThanh, _pnlTabBaoMat
            });
        }

        private void TaoTabThietBi()
        {
            _pnlTabThietBi.BackColor = AppTheme.Nen;

            _subTabsThietBi.CanGiuaTheoChu = false;
            _subTabsThietBi.VeDuongKeDay = true;
            _subTabsThietBi.DatChiSoKhongTruot(_subTabThietBi);
            _subTabsThietBi.Visible = _shell.CoQuyenQuanTri;
            _subTabsThietBi.DuocChon += idx =>
            {
                _subTabThietBi = idx;
                _cuon.HuyCuonMuot();
                _cuon.AutoScrollPosition = Point.Empty;
                HieuUngChuyen.KhoaVe(_cardThietBi, () => BoTri());
            };

            _bannerCanhBaoMoi.BackColor = AppTheme.DemoNen;
            _bannerCanhBaoMoi.MauNen = AppTheme.DemoNen;
            _bannerCanhBaoMoi.MauVien = AppTheme.DemoVien;
            _bannerCanhBaoMoi.BanKinh = 10;

            _lblBannerMoi.AutoSize = false;
            _lblBannerMoi.UseMnemonic = false;
            _lblBannerMoi.Font = AppTheme.ChuDam;
            _lblBannerMoi.ForeColor = AppTheme.DemoChu;
            _lblBannerMoi.BackColor = AppTheme.DemoNen;
            _lblBannerMoi.TextAlign = ContentAlignment.MiddleLeft;

            _btnLaToi.Text = "Là tôi";
            _btnLaToi.Kieu = KieuNut.Chinh;
            _btnLaToi.BanKinhBo = 6;
            _btnLaToi.Font = AppTheme.ChuNhoDam;
            _btnLaToi.Click += (_, _) => _shell.XoaCanhBaoDangNhapMoi();

            _btnKhongPhaiToi.Text = "Không phải tôi";
            _btnKhongPhaiToi.Kieu = KieuNut.DoSang;
            _btnKhongPhaiToi.BanKinhBo = 6;
            _btnKhongPhaiToi.Font = AppTheme.ChuNhoDam;
            _btnKhongPhaiToi.Click += async (_, _) => await XuLyKhongPhaiToiAsync();

            _bannerCanhBaoMoi.Controls.AddRange(new Control[] { _lblBannerMoi, _btnLaToi, _btnKhongPhaiToi });

            _cardThietBi.BackColor = AppTheme.NenTrang;
            _cardThietBi.BanKinh = 12;

            _lblTieuDeTb.AutoSize = false;
            _lblTieuDeTb.UseMnemonic = false;
            _lblTieuDeTb.Text = "Bạn đang đăng nhập trên các thiết bị này";
            _lblTieuDeTb.Font = AppTheme.ChuTieuDeThe;
            _lblTieuDeTb.ForeColor = AppTheme.TieuDeMau;

            _lblBadgeSoMay.AutoSize = false;
            _lblBadgeSoMay.UseMnemonic = false;
            _lblBadgeSoMay.Font = AppTheme.ChuNhoDam;
            _lblBadgeSoMay.ForeColor = AppTheme.Chinh;
            _lblBadgeSoMay.BackColor = AppTheme.ChipXanh;
            _lblBadgeSoMay.TextAlign = ContentAlignment.MiddleCenter;

            _btnLamMoiTb.Text = "Làm mới";
            _btnLamMoiTb.Kieu = KieuNut.Vien;
            _btnLamMoiTb.BanKinhBo = 6;
            _btnLamMoiTb.Font = AppTheme.ChuNhoDam;
            _btnLamMoiTb.Click += async (_, _) => await TaiDanhSachPhienAsync();

            _pnlDsThietBi.BackColor = AppTheme.NenTrang;

            _lblGhiChuOtp.AutoSize = false;
            _lblGhiChuOtp.UseMnemonic = false;
            _lblGhiChuOtp.Text = "Đổi mật khẩu qua Email OTP sẽ tự thu hồi toàn bộ phiên cũ trên thiết bị khác.";
            _lblGhiChuOtp.Font = AppTheme.ChuNho;
            _lblGhiChuOtp.ForeColor = AppTheme.ChuPhu;
            _lblGhiChuOtp.TextAlign = ContentAlignment.MiddleLeft;

            _btnDangXuatAll.Text = "Đăng xuất tất cả thiết bị khác";
            _btnDangXuatAll.Kieu = KieuNut.DoSang;
            _btnDangXuatAll.BanKinhBo = 8;
            _btnDangXuatAll.Font = AppTheme.ChuNhoDam;
            _btnDangXuatAll.Click += async (_, _) => await DangXuatTatCaKhacAsync();

            _btnXemLichSuDangNhap.Text = "Xem lịch sử đăng nhập →";
            _btnXemLichSuDangNhap.Kieu = KieuNut.Chu;
            _btnXemLichSuDangNhap.CanTrai = true;
            _btnXemLichSuDangNhap.Font = AppTheme.ChuNhoDam;
            _btnXemLichSuDangNhap.Visible = !_shell.CoQuyenQuanTri;
            _btnXemLichSuDangNhap.Click += (_, _) => _shell.MoTrangLichSu(1);

            _cardThietBi.Controls.AddRange(new Control[]
            {
                _lblTieuDeTb, _lblBadgeSoMay, _btnLamMoiTb, _pnlDsThietBi, _lblGhiChuOtp, _btnXemLichSuDangNhap, _btnDangXuatAll
            });

            _cardLichSuPhien.BackColor = AppTheme.NenTrang;
            _cardLichSuPhien.BanKinh = 12;
            _cardLichSuPhien.Visible = false;

            _lblTieuDeLsPhien.AutoSize = false;
            _lblTieuDeLsPhien.UseMnemonic = false;
            _lblTieuDeLsPhien.Text = "Lịch sử đăng nhập gần đây";
            _lblTieuDeLsPhien.Font = AppTheme.ChuTieuDeThe;
            _lblTieuDeLsPhien.ForeColor = AppTheme.TieuDeMau;
            _lblTieuDeLsPhien.BackColor = AppTheme.NenTrang;

            _btnLamMoiLsPhien.Text = "Làm mới";
            _btnLamMoiLsPhien.Kieu = KieuNut.Vien;
            _btnLamMoiLsPhien.BanKinhBo = 6;
            _btnLamMoiLsPhien.Font = AppTheme.ChuNhoDam;
            _btnLamMoiLsPhien.Click += async (_, _) => await TaiDanhSachPhienAsync();

            _cboMocLsPhien.DatDanhSach(new[]
            {
                "Tất cả thời gian",
                "Hôm nay",
                "Hôm qua",
                "7 ngày qua",
                "30 ngày qua",
                "Tùy chọn khoảng ngày"
            }, 0);
            _cboMocLsPhien.SelectedIndexChanged += (_, _) =>
            {
                DungDanhSachLichSuPhien();
                BoTri();
            };

            _dtTuLsPhien.Value = DateTime.Today.AddDays(-6);
            _dtDenLsPhien.Value = DateTime.Today;
            _dtTuLsPhien.Font = AppTheme.ChuNhap;
            _dtDenLsPhien.Font = AppTheme.ChuNhap;
            _dtTuLsPhien.ValueChanged += (_, _) => DungDanhSachLichSuPhien();
            _dtDenLsPhien.ValueChanged += (_, _) => DungDanhSachLichSuPhien();

            _lblDenLsPhien.AutoSize = false;
            _lblDenLsPhien.UseMnemonic = false;
            _lblDenLsPhien.Text = "→";
            _lblDenLsPhien.Font = AppTheme.ChuDam;
            _lblDenLsPhien.ForeColor = AppTheme.ChuPhu;
            _lblDenLsPhien.BackColor = AppTheme.NenTrang;
            _lblDenLsPhien.TextAlign = ContentAlignment.MiddleCenter;

            _pnlDsLsPhien.BackColor = AppTheme.NenTrang;
            _cardLichSuPhien.Controls.AddRange(new Control[]
            {
                _lblTieuDeLsPhien, _cboMocLsPhien, _dtTuLsPhien, _lblDenLsPhien, _dtDenLsPhien, _btnLamMoiLsPhien, _pnlDsLsPhien
            });

            _pnlTabThietBi.Controls.AddRange(new Control[]
            {
                _subTabsThietBi, _bannerCanhBaoMoi, _cardThietBi, _cardLichSuPhien
            });
            CapNhatBannerDangNhapMoi();
            DungDanhSachLichSuPhien();
        }

        private void TaoTabTuDangXuat()
        {
            _pnlTabTuDangXuat.BackColor = AppTheme.Nen;
            _cardTuDangXuat.BackColor = AppTheme.NenTrang;
            _cardTuDangXuat.BanKinh = 12;

            _cardTuDangXuat.Paint += (_, e) =>
            {
                int pad = this.Px(22);
                int w = _cardTuDangXuat.Width - pad * 2;
                TextRenderer.DrawText(e.Graphics, "Tự khóa & Mã PIN khi không hoạt động", AppTheme.ChuTieuDeThe,
                    new Rectangle(pad, this.Px(18), w, this.Px(26)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics,
                    "Bảo vệ tài khoản khi rời máy mà quên khóa. \"Không hoạt động\" nghĩa là không bấm chuột và không gõ phím trong ứng dụng.",
                    AppTheme.ChuThuong, new Rectangle(pad, this.Px(46), w, this.Px(38)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics, "Hành động sau hộp đếm 30 giây:", AppTheme.ChuDam,
                    new Rectangle(pad, this.Px(92), w, this.Px(24)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics, "Thời gian chờ không hoạt động:", AppTheme.ChuDam,
                    new Rectangle(pad, _cboThoiGian.Top, this.Px(230), _cboThoiGian.Height), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics, "Máy chủ cũng tự đóng phiên nếu ứng dụng bị treo quá hạn.", AppTheme.ChuNho,
                    new Rectangle(pad, _btnLuuThoiGian.Top, Math.Max(140, _btnKhoaManHinh.Left - pad - this.Px(12)), _btnLuuThoiGian.Height),
                    AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };

            bool macDinhKhoa = CauHinhCucBo.DocKhoaManHinhKhiHetGio(_shell.TenDangNhapHienTai, _shell.VaiTroHienTai);
            if (!CauHinhCucBo.DaCoMaPinAdmin(_shell.TenDangNhapHienTai) && !_shell.LaSystemAdmin)
                macDinhKhoa = false;

            _chonHanhDongHetGio.AccentColor = AppTheme.Chinh;
            _chonHanhDongHetGio.AccentBg = AppTheme.ChipXanh;
            _chonHanhDongHetGio.BackColor = AppTheme.NenTrang;
            _chonHanhDongHetGio.SelectedIndex = macDinhKhoa ? 0 : 1;
            _chonHanhDongHetGio.SelectedIndexChanged += (_, _) => CapNhatGhiChuHetGio();

            _lblGhiChuHetGio.AutoSize = false;
            _lblGhiChuHetGio.UseMnemonic = false;
            _lblGhiChuHetGio.Font = AppTheme.ChuNho;
            _lblGhiChuHetGio.BackColor = AppTheme.NenTrang;

            _cboThoiGian.DatDanhSach(CacMucThoiGian.Select(x => x.Nhan), TimIndexThoiGian(_phutDangChon));
            _cboThoiGian.SelectedIndexChanged += (_, _) =>
            {
                if (_cboThoiGian.SelectedIndex >= 0 && _cboThoiGian.SelectedIndex < CacMucThoiGian.Length)
                    ChonMucThoiGian(CacMucThoiGian[_cboThoiGian.SelectedIndex].Phut, capNhatCombo: false);
            };

            _btnKhoaManHinh.Text = "Khóa màn hình ngay";
            _btnKhoaManHinh.Kieu = KieuNut.Vien;
            _btnKhoaManHinh.BanKinhBo = 8;
            _btnKhoaManHinh.LucideIcon = LucideIconKind.Lock;
            _btnKhoaManHinh.Font = AppTheme.ChuNhoDam;
            _btnKhoaManHinh.Click += (_, _) => _shell.KhoaManHinhBangPin();

            _btnXemThu30s.Text = "Xem thử hộp 30s";
            _btnXemThu30s.Kieu = KieuNut.Vien;
            _btnXemThu30s.BanKinhBo = 8;
            _btnXemThu30s.Font = AppTheme.ChuNhoDam;
            _btnXemThu30s.Click += (_, _) =>
            {
                bool cheDoKhoa = _chonHanhDongHetGio.SelectedIndex == 0 && CauHinhCucBo.DaCoMaPinAdmin(_shell.TenDangNhapHienTai);
                HopThoaiDemNguocDangXuat.HienDemNguoc(FindForm(), _phutDangChon, cheDoKhoa);
                _shell.DatLaiBoDemNhanRoi();
            };

            _btnLuuThoiGian.Text = "Lưu cài đặt";
            _btnLuuThoiGian.Kieu = KieuNut.Chinh;
            _btnLuuThoiGian.BanKinhBo = 8;
            _btnLuuThoiGian.Font = AppTheme.ChuNut;
            _btnLuuThoiGian.Click += (_, _) =>
            {
                bool muonKhoa = _chonHanhDongHetGio.SelectedIndex == 0;
                if (muonKhoa && !CauHinhCucBo.DaCoMaPinAdmin(_shell.TenDangNhapHienTai))
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Chưa có Mã PIN 6 số",
                        "Để bật chế độ Khóa màn hình bằng PIN 6 số (giữ kết nối), bạn cần tạo Mã PIN ở thẻ \"Mã PIN 6 số khóa màn hình\" bên dưới trước.");
                    _btnTaoDoiPinTab1.Focus();
                    return;
                }

                _shell.SoPhutTuDangXuat = _phutDangChon;
                CauHinhCucBo.LuuKhoaManHinhKhiHetGio(_shell.TenDangNhapHienTai, muonKhoa);
                _shell.DatLaiBoDemNhanRoi();
                string nhan = CacMucThoiGian.FirstOrDefault(x => x.Phut == _phutDangChon).Nhan ?? $"{_phutDangChon} phút";
                string ketQuaTxt = muonKhoa
                    ? $"Hệ thống sẽ hiện hộp đếm ngược 30 giây và tự khóa màn hình (giữ kết nối) nếu không thao tác trong {nhan}."
                    : $"Hệ thống sẽ hiện hộp đếm ngược 30 giây và tự động đăng xuất nếu không thao tác trong {nhan}.";
                HopThoaiThongBao.HienThanhCong(FindForm(), "Đã lưu cài đặt Tự khóa & Mã PIN", ketQuaTxt, "Đã hiểu");
            };

            _cardTuDangXuat.Controls.AddRange(new Control[]
            {
                _chonHanhDongHetGio, _lblGhiChuHetGio, _cboThoiGian, _btnKhoaManHinh, _btnXemThu30s, _btnLuuThoiGian
            });

            _cardPinKhoaManHinh.BackColor = AppTheme.NenTrang;
            _cardPinKhoaManHinh.BanKinh = 12;
            _cardPinKhoaManHinh.Paint += (_, e) =>
            {
                int pad = this.Px(22);
                int w = _cardPinKhoaManHinh.Width - pad * 2;
                TextRenderer.DrawText(e.Graphics, "Mã PIN 6 số khóa màn hình (dùng chung 3 vai trò)", AppTheme.ChuTieuDeThe,
                    new Rectangle(pad, this.Px(18), w, this.Px(26)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics,
                    "Dùng mở khóa màn hình khi rời máy hoặc hết giờ nhàn rỗi (giữ nguyên kết nối). Mọi thao tác Tạo, Đổi hoặc Xóa PIN đều bắt buộc nhập đúng mật khẩu tài khoản hiện tại.",
                    AppTheme.ChuThuong, new Rectangle(pad, this.Px(48), w, this.Px(40)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            };

            _lblTrangThaiPinTab1.AutoSize = false;
            _lblTrangThaiPinTab1.UseMnemonic = false;
            _lblTrangThaiPinTab1.Font = AppTheme.ChuDam;
            _lblTrangThaiPinTab1.BackColor = AppTheme.NenTrang;

            _btnTaoDoiPinTab1.Kieu = KieuNut.Chinh;
            _btnTaoDoiPinTab1.BanKinhBo = 8;
            _btnTaoDoiPinTab1.LucideIcon = LucideIconKind.KeyRound;
            _btnTaoDoiPinTab1.Font = AppTheme.ChuNut;
            _btnTaoDoiPinTab1.Click += (_, _) => MoTaoHoacDoiPin();

            _btnXoaPinTab1.Text = "Xóa mã PIN";
            _btnXoaPinTab1.Kieu = KieuNut.DoSang;
            _btnXoaPinTab1.BanKinhBo = 8;
            _btnXoaPinTab1.Font = AppTheme.ChuNhoDam;
            _btnXoaPinTab1.Click += (_, _) => MoXoaPin();

            _cardPinKhoaManHinh.Controls.AddRange(new Control[]
            {
                _lblTrangThaiPinTab1, _btnTaoDoiPinTab1, _btnXoaPinTab1
            });

            _pnlTabTuDangXuat.Controls.AddRange(new Control[] { _cardTuDangXuat, _cardPinKhoaManHinh });
            DongBoTrangThaiPinKhoaManHinh();
        }

        private void TaoTabAmThanh()
        {
            _pnlTabAmThanh.BackColor = AppTheme.Nen;
            _cardAmThanh.BackColor = AppTheme.NenTrang;
            _cardAmThanh.BanKinh = 12;

            _cardAmThanh.Paint += (_, e) =>
            {
                int pad = this.Px(22);
                int w = _cardAmThanh.Width - pad * 2;
                TextRenderer.DrawText(e.Graphics, "Tùy chỉnh âm thanh thông báo", AppTheme.ChuTieuDeThe,
                    new Rectangle(pad, this.Px(18), w, this.Px(26)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics,
                    "Chọn âm thanh mặc định của Windows, chuông ứng dụng tích hợp hoặc tệp .wav riêng và kiểm tra còi báo khẩn cấp 115.",
                    AppTheme.ChuThuong, new Rectangle(pad, this.Px(46), w, this.Px(24)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };

            _chkBatAmThanh.Text = "Bật âm thanh khi có thông báo mới, nhắc tái khám hoặc tin nhắn bác sĩ";
            _chkBatAmThanh.Font = AppTheme.ChuDam;
            _chkBatAmThanh.ForeColor = AppTheme.TieuDeMau;
            _chkBatAmThanh.BackColor = AppTheme.NenTrang;
            _chkBatAmThanh.Checked = CauHinhCucBo.BatAmThanhThongBao;
            _chkBatAmThanh.CheckedChanged += (_, _) =>
            {
                CauHinhCucBo.BatAmThanhThongBao = _chkBatAmThanh.Checked;
                if (_chkBatAmThanh.Checked)
                    TrinhPhatAmThanh.PhatThongBao(_shell.CheDoCapture);
            };

            var presets = new (string Ma, string Ten, string MoTa)[]
            {
                (TrinhPhatAmThanh.KieuMacDinhWindows, "Âm thanh mặc định của Windows", "Sử dụng chuông thông báo hệ thống chuẩn của Windows (mặc định)."),
                (TrinhPhatAmThanh.KieuChuongHeThong, "Âm chuông tích hợp của ứng dụng", "Chuông 2 nốt nhẹ nhàng tích hợp sẵn (phát ổn định kể cả khi tắt âm hệ thống Windows)."),
                (TrinhPhatAmThanh.KieuTepTuyChinh, "Âm thanh người dùng tự tải lên (.wav)", "Chọn tệp âm thanh .wav từ máy tính của bạn (tối đa 5 MB).")
            };

            foreach (var p in presets)
            {
                string maCopy = p.Ma;
                var card = new NutAmDieuCard(
                    maCopy, p.Ten, p.MoTa,
                    string.Equals(CauHinhCucBo.KieuAmThanhThongBao, maCopy, StringComparison.Ordinal),
                    onChon: () =>
                    {
                        if (maCopy == TrinhPhatAmThanh.KieuTepTuyChinh && string.IsNullOrWhiteSpace(CauHinhCucBo.DuongDanAmThanhTuyChinh))
                            ChonTepWavTuyChinh();
                        else
                        {
                            CauHinhCucBo.KieuAmThanhThongBao = maCopy;
                            DongBoTrangThaiAmThanh();
                            if (!_shell.CheDoCapture)
                                TrinhPhatAmThanh.PhatThu(maCopy, CauHinhCucBo.DuongDanAmThanhTuyChinh);
                        }
                    },
                    onNgheThu: () => TrinhPhatAmThanh.PhatThu(maCopy, CauHinhCucBo.DuongDanAmThanhTuyChinh));
                _dsAmDieu.Add(card);
                _cardAmThanh.Controls.Add(card);
            }

            _lblTepTuyChinh.AutoSize = false;
            _lblTepTuyChinh.UseMnemonic = false;
            _lblTepTuyChinh.Font = AppTheme.ChuNho;
            _lblTepTuyChinh.ForeColor = AppTheme.ChuPhu;
            _lblTepTuyChinh.BackColor = AppTheme.NenTrang;
            _lblTepTuyChinh.TextAlign = ContentAlignment.MiddleLeft;

            _btnChonTepWav.Text = "Chọn tệp .wav...";
            _btnChonTepWav.Kieu = KieuNut.Vien;
            _btnChonTepWav.BanKinhBo = 8;
            _btnChonTepWav.Font = AppTheme.ChuNhoDam;
            _btnChonTepWav.Click += (_, _) => ChonTepWavTuyChinh();

            _btnNgheThu.Text = "Nghe thử âm đang chọn";
            _btnNgheThu.Kieu = KieuNut.Chinh;
            _btnNgheThu.BanKinhBo = 8;
            _btnNgheThu.LucideIcon = LucideIconKind.Volume2;
            _btnNgheThu.Font = AppTheme.ChuNhoDam;
            _btnNgheThu.Click += (_, _) =>
                TrinhPhatAmThanh.PhatThu(CauHinhCucBo.KieuAmThanhThongBao, CauHinhCucBo.DuongDanAmThanhTuyChinh);

            _chkLuonPhat115.Text = "Luôn phát còi xe cấp cứu 115 đối với tín hiệu khẩn cấp (ngay cả khi tắt tiếng thường)";
            _chkLuonPhat115.Font = AppTheme.ChuNhoDam;
            _chkLuonPhat115.ForeColor = AppTheme.Loi;
            _chkLuonPhat115.BackColor = AppTheme.NenTrang;
            _chkLuonPhat115.Checked = CauHinhCucBo.LuonPhatAm115;
            _chkLuonPhat115.CheckedChanged += (_, _) => CauHinhCucBo.LuonPhatAm115 = _chkLuonPhat115.Checked;

            _btnNgheThu115.Text = "Nghe thử còi 115";
            _btnNgheThu115.Kieu = KieuNut.Vien;
            _btnNgheThu115.BanKinhBo = 8;
            _btnNgheThu115.Font = AppTheme.ChuNhoDam;
            _btnNgheThu115.Click += (_, _) => TrinhPhatAmThanh.PhatThuCanhBao115();

            _cardAmThanh.Controls.AddRange(new Control[]
            {
                _chkBatAmThanh, _lblTepTuyChinh, _btnChonTepWav, _btnNgheThu, _chkLuonPhat115, _btnNgheThu115
            });

            _cardTuyChonThongBao.BackColor = AppTheme.NenTrang;
            _cardTuyChonThongBao.BanKinh = 12;
            _cardTuyChonThongBao.Paint += (_, e) =>
            {
                int pad = this.Px(22);
                int w = _cardTuyChonThongBao.Width - pad * 2;
                TextRenderer.DrawText(e.Graphics, "Tùy chọn nhận thông báo", AppTheme.ChuTieuDeThe,
                    new Rectangle(pad, this.Px(18), w, this.Px(26)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics,
                    "Tắt riêng từng nhóm thông báo nếu không muốn bị làm phiền (lưu riêng theo tài khoản hiện tại).",
                    AppTheme.ChuThuong, new Rectangle(pad, this.Px(46), w, this.Px(24)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };

            void ThemTuyChonThongBao(
                string nhan,
                Func<TuyChonThongBaoNguoiDung, bool> doc,
                Action<TuyChonThongBaoNguoiDung, bool> ghi,
                bool khoaBatCung = false)
            {
                var chk = new OTich
                {
                    Text = nhan,
                    Font = khoaBatCung ? AppTheme.ChuNhoDam : AppTheme.ChuThuong,
                    ForeColor = khoaBatCung ? AppTheme.Loi : AppTheme.TieuDeMau,
                    BackColor = AppTheme.NenTrang
                };
                if (khoaBatCung)
                {
                    _dangNapTuyChonThongBao = true;
                    chk.Checked = true;
                    _dangNapTuyChonThongBao = false;
                    chk.Enabled = false;
                }
                else
                {
                    _dangNapTuyChonThongBao = true;
                    chk.Checked = doc(CauHinhCucBo.DocTuyChonThongBao(_shell.TenDangNhapHienTai));
                    _dangNapTuyChonThongBao = false;
                    chk.CheckedChanged += (_, _) =>
                    {
                        if (_dangNapTuyChonThongBao) return;
                        var tc = CauHinhCucBo.DocTuyChonThongBao(_shell.TenDangNhapHienTai);
                        ghi(tc, chk.Checked);
                        CauHinhCucBo.LuuTuyChonThongBao(_shell.TenDangNhapHienTai, tc);
                    };
                }
                _dsTuyChonThongBao.Add(chk);
                _cardTuyChonThongBao.Controls.Add(chk);
            }

            if (_shell.LaSystemAdmin)
            {
                ThemTuyChonThongBao("Báo lỗi & Góp ý mới (Hỗ trợ hệ thống)",
                    t => t.BaoLoiHoTroMoi, (t, v) => t.BaoLoiHoTroMoi = v);
                ThemTuyChonThongBao("Yêu cầu xin cấp quyền Bác sĩ / Quản trị",
                    t => t.YeuCauCapQuyenMoi, (t, v) => t.YeuCauCapQuyenMoi = v);
                ThemTuyChonThongBao("Thông báo y tế & Bảo trì hệ thống",
                    t => t.ThongBaoYTe && t.ThongBaoBaoTri,
                    (t, v) => { t.ThongBaoYTe = v; t.ThongBaoBaoTri = v; });
                ThemTuyChonThongBao("Cảnh báo bảo mật tài khoản (Đăng nhập mới)",
                    t => t.CanhBaoBaoMat, (t, v) => t.CanhBaoBaoMat = v);
                ThemTuyChonThongBao("Cảnh báo khẩn cấp 115 (Luôn BẬT — khóa cứng để đảm bảo trực cấp cứu)",
                    _ => true, (_, _) => { }, khoaBatCung: true);
            }
            else if (_shell.LaContentAdmin)
            {
                ThemTuyChonThongBao("Tin nhắn tư vấn mới từ người dùng",
                    t => t.TinNhanTuVanMoi, (t, v) => t.TinNhanTuVanMoi = v);
                ThemTuyChonThongBao("Thông báo y tế (Dịch bệnh, Thuốc, Bác sĩ)",
                    t => t.ThongBaoYTe, (t, v) => t.ThongBaoYTe = v);
                ThemTuyChonThongBao("Thông báo bảo trì hệ thống",
                    t => t.ThongBaoBaoTri, (t, v) => t.ThongBaoBaoTri = v);
                ThemTuyChonThongBao("Cảnh báo bảo mật tài khoản (Đăng nhập mới)",
                    t => t.CanhBaoBaoMat, (t, v) => t.CanhBaoBaoMat = v);
            }
            else
            {
                ThemTuyChonThongBao("Nhắc lịch tái khám (đến giờ / quá giờ)",
                    t => t.NhacTaiKham, (t, v) => t.NhacTaiKham = v);
                ThemTuyChonThongBao("Thông báo y tế (Dịch bệnh, Thuốc, Bác sĩ)",
                    t => t.ThongBaoYTe, (t, v) => t.ThongBaoYTe = v);
                ThemTuyChonThongBao("Thông báo bảo trì hệ thống",
                    t => t.ThongBaoBaoTri, (t, v) => t.ThongBaoBaoTri = v);
                ThemTuyChonThongBao("Cảnh báo bảo mật tài khoản (Đăng nhập mới)",
                    t => t.CanhBaoBaoMat, (t, v) => t.CanhBaoBaoMat = v);
            }

            _cardGiaoDien.BackColor = AppTheme.NenTrang;
            _cardGiaoDien.BanKinh = 12;
            _cardGiaoDien.Paint += (_, e) =>
            {
                int pad = this.Px(22);
                int w = _cardGiaoDien.Width - pad * 2;
                TextRenderer.DrawText(e.Graphics, "Tùy chỉnh giao diện, Trợ năng & Kết nối", AppTheme.ChuTieuDeThe,
                    new Rectangle(pad, this.Px(18), w, this.Px(26)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics,
                    "Áp dụng cho mọi tài khoản: chế độ hiển thị, bảng màu, cỡ chữ đọc và bo góc (giữ nguyên đỏ 115 để an toàn).",
                    AppTheme.ChuThuong, new Rectangle(pad, this.Px(46), w, this.Px(24)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };

            _lblCheDoHienThi.AutoSize = false;
            _lblCheDoHienThi.UseMnemonic = false;
            _lblCheDoHienThi.Text = "Chế độ hiển thị:";
            _lblCheDoHienThi.Font = AppTheme.ChuDam;
            _lblCheDoHienThi.ForeColor = AppTheme.TieuDeMau;
            _lblCheDoHienThi.BackColor = AppTheme.NenTrang;
            _lblCheDoHienThi.TextAlign = ContentAlignment.MiddleLeft;

            _chonCheDoHienThi.SelectedIndex = CauHinhCucBo.CheDoHienThi switch
            {
                "DiuMat" => 1,
                "TuongPhanCao" => 2,
                _ => 0
            };
            _chonCheDoHienThi.AccentColor = AppTheme.Chinh;
            _chonCheDoHienThi.AccentBg = AppTheme.ChipXanh;
            _chonCheDoHienThi.SelectedIndexChanged += (_, _) =>
            {
                CauHinhCucBo.CheDoHienThi = _chonCheDoHienThi.SelectedIndex switch
                {
                    1 => "DiuMat",
                    2 => "TuongPhanCao",
                    _ => "Sang"
                };
                ApDungTuyChinhGiaoDien();
            };

            var palettes = new (string Ma, string Ten, string MoTa, Color Mau)[]
            {
                ("NavyYTe", "Xanh Navy Y Tế", "Mặc định · Y khoa", Color.FromArgb(31, 75, 130)),
                ("XanhHienDai", "Xanh Dương Hiện Đại", "Năng động · Sắc nét", Color.FromArgb(37, 99, 235)),
                ("NgocLamSang", "Xanh Ngọc Lâm Sàng", "Dịu mắt · Cân bằng", Color.FromArgb(15, 118, 110)),
                ("ChamThanhLich", "Chàm Thanh Lịch", "Tương phản cao", Color.FromArgb(55, 48, 163)),
                ("DoRuouTinhGon", "Đỏ Đô Tối Giản", "Tối giản · Sắc nét", Color.FromArgb(122, 31, 61))
            };
            foreach (var pal in palettes)
            {
                string maCopy = pal.Ma;
                var card = new NutBangMauCard(
                    maCopy, pal.Ten, pal.MoTa, pal.Mau,
                    string.Equals(CauHinhCucBo.MaBangMauGiaoDien, maCopy, StringComparison.Ordinal),
                    onChon: () =>
                    {
                        CauHinhCucBo.MaBangMauGiaoDien = maCopy;
                        ApDungTuyChinhGiaoDien();
                    });
                _dsBangMau.Add(card);
                _cardGiaoDien.Controls.Add(card);
            }

            _lblCoChuDoc.AutoSize = false;
            _lblCoChuDoc.UseMnemonic = false;
            _lblCoChuDoc.Text = "Cỡ chữ đọc & Trợ năng:";
            _lblCoChuDoc.Font = AppTheme.ChuDam;
            _lblCoChuDoc.ForeColor = AppTheme.TieuDeMau;
            _lblCoChuDoc.BackColor = AppTheme.NenTrang;
            _lblCoChuDoc.TextAlign = ContentAlignment.MiddleLeft;

            _chonCoChuDoc.SelectedIndex = Math.Clamp(CauHinhCucBo.CoChuDoc + 1, 0, 2);
            _chonCoChuDoc.AccentColor = AppTheme.Chinh;
            _chonCoChuDoc.AccentBg = AppTheme.ChipXanh;
            _chonCoChuDoc.SelectedIndexChanged += (_, _) =>
            {
                CauHinhCucBo.CoChuDoc = _chonCoChuDoc.SelectedIndex - 1;
                ApDungTuyChinhGiaoDien();
            };

            _lblBoGocNut.AutoSize = false;
            _lblBoGocNut.UseMnemonic = false;
            _lblBoGocNut.Text = "Kiểu bo góc nút bấm:";
            _lblBoGocNut.Font = AppTheme.ChuDam;
            _lblBoGocNut.ForeColor = AppTheme.TieuDeMau;
            _lblBoGocNut.BackColor = AppTheme.NenTrang;
            _lblBoGocNut.TextAlign = ContentAlignment.MiddleLeft;

            _chonBoGocNut.SelectedIndex = CauHinhCucBo.KieuBoGocNut;
            _chonBoGocNut.AccentColor = AppTheme.Chinh;
            _chonBoGocNut.AccentBg = AppTheme.ChipXanh;
            _chonBoGocNut.SelectedIndexChanged += (_, _) =>
            {
                CauHinhCucBo.KieuBoGocNut = _chonBoGocNut.SelectedIndex;
                ApDungTuyChinhGiaoDien();
            };

            _chkGiamChuyenDong.Text = "Giảm hiệu ứng chuyển động (chuyển tab & menu tức thì, mượt hơn trên máy cấu hình yếu)";
            _chkGiamChuyenDong.Font = AppTheme.ChuThuong;
            _chkGiamChuyenDong.ForeColor = AppTheme.Chu;
            _chkGiamChuyenDong.BackColor = AppTheme.NenTrang;
            _chkGiamChuyenDong.Checked = CauHinhCucBo.GiamChuyenDong;
            _chkGiamChuyenDong.CheckedChanged += (_, _) =>
            {
                CauHinhCucBo.GiamChuyenDong = _chkGiamChuyenDong.Checked;
            };

            _cardGiaoDien.Controls.AddRange(new Control[]
            {
                _lblCheDoHienThi, _chonCheDoHienThi,
                _lblCoChuDoc, _chonCoChuDoc,
                _lblBoGocNut, _chonBoGocNut,
                _chkGiamChuyenDong
            });

            _cardKetNoiServer.BackColor = AppTheme.NenTrang;
            _cardKetNoiServer.BanKinh = 12;
            _cardKetNoiServer.Paint += (_, e) =>
            {
                int pad = this.Px(22);
                int w = _cardKetNoiServer.Width - pad * 2;
                TextRenderer.DrawText(e.Graphics, "Trạng thái dịch vụ", AppTheme.ChuTieuDeThe,
                    new Rectangle(pad, this.Px(18), w, this.Px(26)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics,
                    "Kiểm tra khả năng kết nối tới máy chủ của hệ thống.",
                    AppTheme.ChuThuong, new Rectangle(pad, this.Px(46), w, this.Px(24)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };

            _lblTrangThaiDichVu.AutoSize = false;
            _lblTrangThaiDichVu.UseMnemonic = false;
            _lblTrangThaiDichVu.Font = AppTheme.ChuDam;
            _lblTrangThaiDichVu.ForeColor = TcpClientHelper.Shared.DangNoi ? AppTheme.ThanhCong : AppTheme.Chu;
            _lblTrangThaiDichVu.BackColor = AppTheme.NenTrang;
            _lblTrangThaiDichVu.TextAlign = ContentAlignment.MiddleLeft;
            _lblTrangThaiDichVu.Text = TcpClientHelper.Shared.DangNoi
                ? "Trạng thái dịch vụ: Đã kết nối ổn định"
                : "Trạng thái dịch vụ: Sẵn sàng kết nối máy chủ";

            _btnKiemTraDichVu.Text = "Kiểm tra kết nối";
            _btnKiemTraDichVu.Kieu = KieuNut.Chinh;
            _btnKiemTraDichVu.BanKinhBo = 8;
            _btnKiemTraDichVu.LucideIcon = LucideIconKind.Monitor;
            _btnKiemTraDichVu.Font = AppTheme.ChuNhoDam;
            _btnKiemTraDichVu.Click += async (_, _) => await KiemTraDichVuChungAsync();

            _btnMoNangCao.Text = "Cấu hình kết nối nâng cao ▾";
            _btnMoNangCao.Kieu = KieuNut.Chu;
            _btnMoNangCao.CanTrai = true;
            _btnMoNangCao.Font = AppTheme.ChuNhoDam;
            _btnMoNangCao.Visible = _shell.LaSystemAdmin;
            _btnMoNangCao.Click += (_, _) =>
            {
                _moCauHinhNangCao = !_moCauHinhNangCao;
                _btnMoNangCao.Text = _moCauHinhNangCao ? "Thu gọn cấu hình nâng cao ▴" : "Cấu hình kết nối nâng cao ▾";
                BoTri();
            };

            _pnlKetNoiNangCao.BackColor = AppTheme.NenTrang;
            _pnlKetNoiNangCao.Visible = false;

            _chkTuDongDoLan.Text = "Tự động tìm máy chủ nội bộ";
            _chkTuDongDoLan.Font = AppTheme.ChuThuong;
            _chkTuDongDoLan.ForeColor = AppTheme.Chu;
            _chkTuDongDoLan.BackColor = AppTheme.NenTrang;
            _chkTuDongDoLan.Checked = CauHinhCucBo.TuDongDoServerLan;
            _chkTuDongDoLan.CheckedChanged += (_, _) =>
            {
                CauHinhCucBo.TuDongDoServerLan = _chkTuDongDoLan.Checked;
            };

            _btnDoLan8888.Text = "Tìm tự động";
            _btnDoLan8888.Kieu = KieuNut.Vien;
            _btnDoLan8888.BanKinhBo = 8;
            _btnDoLan8888.Font = AppTheme.ChuNhoDam;
            _btnDoLan8888.Click += async (_, _) => await DoServerLanAsync();

            _lblServerHost.AutoSize = false;
            _lblServerHost.UseMnemonic = false;
            _lblServerHost.Text = "Địa chỉ máy chủ:";
            _lblServerHost.Font = AppTheme.ChuNhoDam;
            _lblServerHost.ForeColor = AppTheme.ChuPhu;
            _lblServerHost.BackColor = AppTheme.NenTrang;
            _lblServerHost.TextAlign = ContentAlignment.BottomLeft;

            _txtServerHost.PlaceholderText = "VD: 127.0.0.1 hoặc tên miền máy chủ";
            _txtServerHost.Text = string.IsNullOrWhiteSpace(CauHinhCucBo.DiaChiServerThuCong)
                ? TcpClientHelper.Shared.Host
                : CauHinhCucBo.DiaChiServerThuCong;

            _lblServerPort.AutoSize = false;
            _lblServerPort.UseMnemonic = false;
            _lblServerPort.Text = "Cổng kết nối:";
            _lblServerPort.Font = AppTheme.ChuNhoDam;
            _lblServerPort.ForeColor = AppTheme.ChuPhu;
            _lblServerPort.BackColor = AppTheme.NenTrang;
            _lblServerPort.TextAlign = ContentAlignment.BottomLeft;

            _txtServerPort.PlaceholderText = "5000";
            _txtServerPort.Text = (CauHinhCucBo.CongTcpServer > 0 ? CauHinhCucBo.CongTcpServer : TcpClientHelper.Shared.Port).ToString();

            _btnLuuKetNoi.Text = "Lưu & Áp dụng";
            _btnLuuKetNoi.Kieu = KieuNut.Vien;
            _btnLuuKetNoi.BanKinhBo = 8;
            _btnLuuKetNoi.Font = AppTheme.ChuNhoDam;
            _btnLuuKetNoi.Click += async (_, _) => await LuuVaPingServerAsync(tuLuu: true);

            _lblTrangThaiServer.AutoSize = false;
            _lblTrangThaiServer.UseMnemonic = false;
            _lblTrangThaiServer.Font = AppTheme.ChuNho;
            _lblTrangThaiServer.ForeColor = TcpClientHelper.Shared.DangNoi ? AppTheme.ThanhCong : AppTheme.ChuPhu;
            _lblTrangThaiServer.BackColor = AppTheme.NenTrang;
            _lblTrangThaiServer.TextAlign = ContentAlignment.MiddleLeft;
            _lblTrangThaiServer.Text = TcpClientHelper.Shared.DangNoi
                ? "Kết nối máy chủ đang hoạt động bình thường."
                : "Nhập địa chỉ máy chủ rồi bấm \"Lưu & Áp dụng\" để cập nhật đích kết nối.";

            _pnlKetNoiNangCao.Controls.AddRange(new Control[]
            {
                _chkTuDongDoLan, _btnDoLan8888,
                _lblServerHost, _txtServerHost,
                _lblServerPort, _txtServerPort,
                _btnLuuKetNoi, _lblTrangThaiServer
            });

            _cardKetNoiServer.Controls.AddRange(new Control[]
            {
                _lblTrangThaiDichVu, _btnKiemTraDichVu, _btnMoNangCao, _pnlKetNoiNangCao
            });

            _pnlTabAmThanh.Controls.AddRange(new Control[] { _cardAmThanh, _cardTuyChonThongBao, _cardGiaoDien, _cardKetNoiServer });
            DongBoTrangThaiAmThanh();
        }

        private async Task KiemTraDichVuChungAsync()
        {
            _btnKiemTraDichVu.Enabled = false;
            _lblTrangThaiDichVu.ForeColor = AppTheme.ChuPhu;
            _lblTrangThaiDichVu.Text = "Trạng thái dịch vụ: Đang kiểm tra kết nối...";
            try
            {
                bool ok = await TcpClientHelper.Shared.PingAsync(TimeSpan.FromSeconds(4));
                if (IsDisposed) return;

                _lblTrangThaiDichVu.ForeColor = ok ? AppTheme.ThanhCong : AppTheme.Loi;
                _lblTrangThaiDichVu.Text = ok
                    ? "Trạng thái dịch vụ: Đã kết nối ổn định"
                    : "Trạng thái dịch vụ: Không thể kết nối máy chủ";
            }
            finally
            {
                if (!IsDisposed)
                    _btnKiemTraDichVu.Enabled = true;
            }
        }

        private async Task DoServerLanAsync()
        {
            _btnDoLan8888.Enabled = false;
            _lblTrangThaiServer.ForeColor = AppTheme.ChuPhu;
            _lblTrangThaiServer.Text = "Đang tìm máy chủ trong mạng nội bộ...";
            try
            {
                bool found = await TcpClientHelper.Shared.ThuDoServerQuaUdpAsync(1500);
                if (IsDisposed) return;
                if (found)
                {
                    CauHinhCucBo.DiaChiServerThuCong = TcpClientHelper.Shared.Host;
                    _txtServerHost.Text = TcpClientHelper.Shared.Host;
                    _lblTrangThaiServer.ForeColor = AppTheme.ThanhCong;
                    _lblTrangThaiServer.Text = $"Đã tìm thấy máy chủ nội bộ ({TcpClientHelper.Shared.Host}). Bấm \"Kiểm tra kết nối\" để xác nhận.";
                }
                else
                {
                    _lblTrangThaiServer.ForeColor = AppTheme.CamDam;
                    _lblTrangThaiServer.Text = "Chưa tìm thấy máy chủ nội bộ. Bạn có thể nhập tay địa chỉ máy chủ bên dưới.";
                }
            }
            finally
            {
                if (!IsDisposed)
                    _btnDoLan8888.Enabled = true;
            }
        }

        private async Task LuuVaPingServerAsync(bool tuLuu)
        {
            _ = tuLuu;
            string host = _txtServerHost.Text.Trim();
            if (string.IsNullOrWhiteSpace(host))
            {
                _lblTrangThaiServer.ForeColor = AppTheme.Loi;
                _lblTrangThaiServer.Text = "Vui lòng nhập địa chỉ máy chủ.";
                return;
            }
            if (!int.TryParse(_txtServerPort.Text.Trim(), out int port) || port < 1 || port > 65535)
            {
                _lblTrangThaiServer.ForeColor = AppTheme.Loi;
                _lblTrangThaiServer.Text = "Cổng kết nối phải là số nguyên từ 1 đến 65535.";
                return;
            }

            bool daDoiDich = !string.Equals(TcpClientHelper.Shared.Host, host, StringComparison.OrdinalIgnoreCase)
                             || TcpClientHelper.Shared.Port != port;

            CauHinhCucBo.DiaChiServerThuCong = host;
            CauHinhCucBo.CongTcpServer = port;
            TcpClientHelper.Shared.Host = host;
            TcpClientHelper.Shared.Port = port;
            if (daDoiDich)
                TcpClientHelper.Shared.NgatKetNoi();

            _btnLuuKetNoi.Enabled = false;
            _btnKiemTraDichVu.Enabled = false;
            _lblTrangThaiServer.ForeColor = AppTheme.ChuPhu;
            _lblTrangThaiServer.Text = "Đang áp dụng và kiểm tra kết nối...";
            try
            {
                bool ok = await TcpClientHelper.Shared.PingAsync(TimeSpan.FromSeconds(4));
                if (IsDisposed) return;

                if (ok)
                {
                    _lblTrangThaiDichVu.ForeColor = AppTheme.ThanhCong;
                    _lblTrangThaiDichVu.Text = "Trạng thái dịch vụ: Đã kết nối ổn định";
                    if (daDoiDich && _shell.DaDangNhap)
                    {
                        _lblTrangThaiServer.ForeColor = AppTheme.CamDam;
                        _lblTrangThaiServer.Text = "Đã cập nhật địa chỉ máy chủ mới. Hãy Đăng xuất rồi Đăng nhập lại để đồng bộ phiên.";
                    }
                    else
                    {
                        _lblTrangThaiServer.ForeColor = AppTheme.ThanhCong;
                        _lblTrangThaiServer.Text = "Kết nối ổn định.";
                    }
                }
                else
                {
                    _lblTrangThaiDichVu.ForeColor = AppTheme.Loi;
                    _lblTrangThaiDichVu.Text = "Trạng thái dịch vụ: Không thể kết nối máy chủ";
                    _lblTrangThaiServer.ForeColor = AppTheme.Loi;
                    _lblTrangThaiServer.Text = "Không thể kết nối máy chủ. Kiểm tra lại địa chỉ và cổng kết nối.";
                }
            }
            finally
            {
                if (!IsDisposed)
                {
                    _btnLuuKetNoi.Enabled = true;
                    _btnKiemTraDichVu.Enabled = true;
                }
            }
        }

        private void ApDungTuyChinhGiaoDien()
        {
            AppTheme.ApDungGiaoDien(
                CauHinhCucBo.MaBangMauGiaoDien,
                CauHinhCucBo.KieuBoGocNut,
                CauHinhCucBo.CheDoHienThi,
                CauHinhCucBo.CoChuDoc);
            foreach (var c in _dsBangMau)
                c.DangChon = string.Equals(c.Ma, CauHinhCucBo.MaBangMauGiaoDien, StringComparison.Ordinal);

            foreach (var chon in new[] { _chonCheDoHienThi, _chonCoChuDoc, _chonBoGocNut })
            {
                chon.AccentColor = AppTheme.Chinh;
                chon.AccentBg = AppTheme.ChipXanh;
                chon.BackColor = AppTheme.NenTrang;
                chon.Invalidate();
            }

            _cardAmThanh.MauNen = AppTheme.NenTrang;
            _cardAmThanh.MauVien = AppTheme.Vien;
            _cardGiaoDien.MauNen = AppTheme.NenTrang;
            _cardGiaoDien.MauVien = AppTheme.Vien;
            _cardKetNoiServer.MauNen = AppTheme.NenTrang;
            _cardKetNoiServer.MauVien = AppTheme.Vien;
            _cardThietBi.MauNen = AppTheme.NenTrang;
            _cardThietBi.MauVien = AppTheme.Vien;
            _cardLichSuPhien.MauNen = AppTheme.NenTrang;
            _cardLichSuPhien.MauVien = AppTheme.Vien;
            _cardBaoMat.MauNen = AppTheme.NenTrang;
            _cardBaoMat.MauVien = AppTheme.Vien;
            _cardDongBoDuLieu.MauNen = AppTheme.NenTrang;
            _cardDongBoDuLieu.MauVien = AppTheme.Vien;
            _cardTuDangXuat.MauNen = AppTheme.NenTrang;
            _cardTuDangXuat.MauVien = AppTheme.Vien;
            _cardPinKhoaManHinh.MauNen = AppTheme.NenTrang;
            _cardPinKhoaManHinh.MauVien = AppTheme.Vien;

            _chonCheDoPhien.AccentColor = AppTheme.Chinh;
            _chonCheDoPhien.AccentBg = AppTheme.ChipXanh;
            _chonCheDoPhien.BackColor = AppTheme.NenTrang;
            _chonCheDoPhien.Invalidate();

            _chonHanhDongHetGio.AccentColor = AppTheme.Chinh;
            _chonHanhDongHetGio.AccentBg = AppTheme.ChipXanh;
            _chonHanhDongHetGio.BackColor = AppTheme.NenTrang;
            _chonHanhDongHetGio.Invalidate();

            foreach (var lbl in new[]
            {
                _lblCheDoHienThi, _lblCoChuDoc, _lblBoGocNut, _lblTepTuyChinh,
                _lblTrangThaiDichVu, _lblServerHost, _lblServerPort, _lblTrangThaiServer,
                _lblTieuDeTb, _lblGhiChuOtp,
                _lblTieuDeLsPhien, _lblGhiChuHetGio, _lblTrangThaiPinTab1, _lblCheDoKhoaAdmin, _lblMoTaCheDoPhien, _lblGhiChuDoiMk,
                _lblTieuDeDongBo, _lblCapNhatGanNhat, _lblDungLuongDem
            })
            {
                lbl.BackColor = AppTheme.NenTrang;
            }
            _pnlKetNoiNangCao.BackColor = AppTheme.NenTrang;
            _pnlDsThietBi.BackColor = AppTheme.NenTrang;
            _pnlDsLsPhien.BackColor = AppTheme.NenTrang;
            _lblCheDoHienThi.ForeColor = AppTheme.TieuDeMau;
            _lblCoChuDoc.ForeColor = AppTheme.TieuDeMau;
            _lblBoGocNut.ForeColor = AppTheme.TieuDeMau;
            _lblTieuDeDongBo.ForeColor = AppTheme.TieuDeMau;
            _chkGiamChuyenDong.BackColor = AppTheme.NenTrang;
            _chkGiamChuyenDong.ForeColor = AppTheme.Chu;
            _chkTuDongDoLan.BackColor = AppTheme.NenTrang;
            _chkTuDongDoLan.ForeColor = AppTheme.Chu;

            _lblBadgeSoMay.ForeColor = AppTheme.Chinh;
            _lblBadgeSoMay.BackColor = AppTheme.ChipXanh;
        }

        private void ChonTepWavTuyChinh()
        {
            using var ofd = new OpenFileDialog
            {
                Title = "Chọn tệp âm thanh thông báo (.wav)",
                Filter = "Tệp âm thanh WAV (*.wav)|*.wav",
                CheckFileExists = true
            };
            if (ofd.ShowDialog(FindForm()) != DialogResult.OK) return;

            if (!TrinhPhatAmThanh.KiemTraTepWavHopLe(ofd.FileName, out string loi))
            {
                HopThoaiThongBao.HienCanhBao(FindForm(), "Tệp âm thanh không hợp lệ", loi);
                return;
            }

            CauHinhCucBo.DuongDanAmThanhTuyChinh = ofd.FileName;
            CauHinhCucBo.KieuAmThanhThongBao = TrinhPhatAmThanh.KieuTepTuyChinh;
            DongBoTrangThaiAmThanh();
            TrinhPhatAmThanh.PhatThu(TrinhPhatAmThanh.KieuTepTuyChinh, ofd.FileName);
        }

        private void DongBoTrangThaiAmThanh()
        {
            if (_chkBatAmThanh.Checked != CauHinhCucBo.BatAmThanhThongBao)
                _chkBatAmThanh.Checked = CauHinhCucBo.BatAmThanhThongBao;
            if (_chkLuonPhat115.Checked != CauHinhCucBo.LuonPhatAm115)
                _chkLuonPhat115.Checked = CauHinhCucBo.LuonPhatAm115;

            foreach (var c in _dsAmDieu)
                c.DangChon = string.Equals(c.Ma, CauHinhCucBo.KieuAmThanhThongBao, StringComparison.Ordinal);

            string? path = CauHinhCucBo.DuongDanAmThanhTuyChinh;
            _lblTepTuyChinh.Text = string.IsNullOrWhiteSpace(path)
                ? (string.Equals(CauHinhCucBo.KieuAmThanhThongBao, TrinhPhatAmThanh.KieuChuongHeThong, StringComparison.Ordinal)
                    ? "Chưa chọn .wav riêng (đang dùng âm chuông tích hợp)."
                    : "Chưa chọn .wav riêng (đang dùng âm mặc định Windows).")
                : $"Tệp tùy chỉnh: {Path.GetFileName(path)}";
        }

        private void CapNhatMoTaCheDoPhien()
        {
            bool chiPhienNay = _shell.CoQuyenQuanTri || _shell.ChiPhienNay;
            string cheDoText = chiPhienNay
                ? "• Chế độ hiện tại: Chỉ phiên này (tự đăng xuất và xóa thông tin tạm khi đóng ứng dụng — phù hợp khi dùng máy tính dùng chung)."
                : "• Chế độ hiện tại: Ghi nhớ đăng nhập (thuận tiện cho máy tính cá nhân của bạn).";
            string gioiHanText = _shell.CoQuyenQuanTri
                ? "• Tài khoản quản trị hỗ trợ tối đa 2 thiết bị trực tuyến và tự khóa hoặc tự đăng xuất sau thời gian không hoạt động."
                : "• Một tài khoản hỗ trợ tối đa 5 thiết bị hoạt động cùng lúc; thiết bị thứ 6 sẽ bị từ chối cho tới khi bạn đăng xuất bớt một máy.";
            _lblMoTaCheDoPhien.Text = $"{cheDoText}\n{gioiHanText}";
        }

        private static string TinhDungLuongDemText()
        {
            long bytes = 0;
            try
            {
                string cacheDir = Path.Combine(Path.GetTempPath(), "HealthClientCache");
                if (Directory.Exists(cacheDir))
                {
                    foreach (string f in Directory.EnumerateFiles(cacheDir, "*", SearchOption.AllDirectories))
                        bytes += new FileInfo(f).Length;
                }
            }
            catch { }

            double kb = bytes / 1024.0;
            return $"{kb:0.#} KB";
        }

        private void CapNhatNhanDungLuongDem()
        {
            int cachedHist = _shell.TraCuuService.LayLichSuCucBo().Count;
            _lblDungLuongDem.Text = $"Bộ nhớ đệm cục bộ: {TinhDungLuongDemText()} · {cachedHist} mục đệm trong phiên";
        }

        private void TaoTabBaoMat()
        {
            _pnlTabBaoMat.BackColor = AppTheme.Nen;
            _cardBaoMat.BackColor = AppTheme.NenTrang;
            _cardBaoMat.BanKinh = 12;

            _cardBaoMat.Paint += (_, e) =>
            {
                int pad = this.Px(22);
                int w = _cardBaoMat.Width - pad * 2;
                TextRenderer.DrawText(e.Graphics, "Bảo mật tài khoản & Chế độ phiên", AppTheme.ChuTieuDeThe,
                    new Rectangle(pad, this.Px(18), w, this.Px(26)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };

            _chonCheDoPhien.Visible = !_shell.CoQuyenQuanTri;
            _chonCheDoPhien.SelectedIndex = _shell.ChiPhienNay ? 1 : 0;
            _chonCheDoPhien.AccentColor = AppTheme.Chinh;
            _chonCheDoPhien.AccentBg = AppTheme.ChipXanh;
            _chonCheDoPhien.SelectedIndexChanged += (_, _) =>
            {
                if (_shell.CoQuyenQuanTri) return;
                bool chiPhienNay = _chonCheDoPhien.SelectedIndex == 1;
                _shell.ChiPhienNay = chiPhienNay;
                CauHinhCucBo.LuuCheDoChiPhienNay(chiPhienNay);
                if (chiPhienNay)
                {
                    CauHinhCucBo.LuuTenDaNho(null);
                    CauHinhCucBo.LuuMatKhauDaNho(null);
                }
                else
                {
                    CauHinhCucBo.LuuTenDaNho(_shell.TenDangNhapHienTai);
                }
                CapNhatMoTaCheDoPhien();
                BoTri();
            };

            _lblCheDoKhoaAdmin.AutoSize = false;
            _lblCheDoKhoaAdmin.UseMnemonic = false;
            _lblCheDoKhoaAdmin.Visible = _shell.CoQuyenQuanTri;
            _lblCheDoKhoaAdmin.Text = "Chế độ phiên: Chỉ phiên này (mặc định an toàn cho Cổng Quản trị & Bác sĩ)";
            _lblCheDoKhoaAdmin.Font = AppTheme.ChuDam;
            _lblCheDoKhoaAdmin.ForeColor = AppTheme.Chinh;
            _lblCheDoKhoaAdmin.BackColor = AppTheme.NenTrang;
            _lblCheDoKhoaAdmin.TextAlign = ContentAlignment.MiddleLeft;

            _lblMoTaCheDoPhien.AutoSize = false;
            _lblMoTaCheDoPhien.UseMnemonic = false;
            _lblMoTaCheDoPhien.Font = AppTheme.ChuNho;
            _lblMoTaCheDoPhien.ForeColor = AppTheme.ChuPhu;
            _lblMoTaCheDoPhien.BackColor = AppTheme.NenTrang;
            CapNhatMoTaCheDoPhien();

            _btnDoiMkOtp.Text = "Đổi mật khẩu qua Email OTP";
            _btnDoiMkOtp.Kieu = KieuNut.Chinh;
            _btnDoiMkOtp.BanKinhBo = 8;
            _btnDoiMkOtp.LucideIcon = LucideIconKind.Lock;
            _btnDoiMkOtp.Font = AppTheme.ChuNut;
            _btnDoiMkOtp.Click += (_, _) =>
            {
                var qtInfo = CauHinhCucBo.TimTaiKhoanQuanTri(_shell.TenDangNhapHienTai);
                string? emailGoiY = !string.IsNullOrWhiteSpace(qtInfo?.Email) &&
                                    !qtInfo.Email.EndsWith(".local", StringComparison.OrdinalIgnoreCase)
                    ? qtInfo.Email
                    : null;
                using var dlg = new HopThoaiQuenMatKhau(
                    _shell.TenDangNhapHienTai ?? string.Empty,
                    laTaiKhoanQuanTri: _shell.CoQuyenQuanTri,
                    emailGoiY: emailGoiY);
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _shell.GhiNhanSuKienBaoMatCucBo(
                        "Đổi mật khẩu tài khoản qua Email OTP",
                        $"Mật khẩu tài khoản @{_shell.TenDangNhapHienTai} vừa được cập nhật lúc {DateTime.Now:HH:mm:ss dd/MM/yyyy} trên thiết bị {Environment.MachineName}.");
                }
            };

            _lblGhiChuDoiMk.AutoSize = false;
            _lblGhiChuDoiMk.UseMnemonic = false;
            _lblGhiChuDoiMk.Text = "Đổi mật khẩu sẽ tự động đăng xuất toàn bộ thiết bị khác.";
            _lblGhiChuDoiMk.Font = AppTheme.ChuNho;
            _lblGhiChuDoiMk.ForeColor = AppTheme.ChuPhu;
            _lblGhiChuDoiMk.BackColor = AppTheme.NenTrang;
            _lblGhiChuDoiMk.TextAlign = ContentAlignment.MiddleLeft;

            _cardBaoMat.Controls.AddRange(new Control[]
            {
                _chonCheDoPhien, _lblCheDoKhoaAdmin, _lblMoTaCheDoPhien, _btnDoiMkOtp, _lblGhiChuDoiMk
            });

            _cardDongBoDuLieu.BackColor = AppTheme.NenTrang;
            _cardDongBoDuLieu.BanKinh = 12;

            _lblTieuDeDongBo.AutoSize = false;
            _lblTieuDeDongBo.UseMnemonic = false;
            _lblTieuDeDongBo.Text = "Đồng bộ & Quản lý dữ liệu";
            _lblTieuDeDongBo.Font = AppTheme.ChuTieuDeThe;
            _lblTieuDeDongBo.ForeColor = AppTheme.TieuDeMau;
            _lblTieuDeDongBo.BackColor = AppTheme.NenTrang;

            _lblCapNhatGanNhat.AutoSize = false;
            _lblCapNhatGanNhat.UseMnemonic = false;
            _lblCapNhatGanNhat.Text = "Cập nhật gần nhất: Chưa đồng bộ trong phiên";
            _lblCapNhatGanNhat.Font = AppTheme.ChuNhoDam;
            _lblCapNhatGanNhat.ForeColor = AppTheme.Chinh;
            _lblCapNhatGanNhat.BackColor = AppTheme.NenTrang;
            _lblCapNhatGanNhat.TextAlign = ContentAlignment.MiddleRight;

            _lblDungLuongDem.AutoSize = false;
            _lblDungLuongDem.UseMnemonic = false;
            _lblDungLuongDem.Font = AppTheme.ChuNho;
            _lblDungLuongDem.ForeColor = AppTheme.ChuPhu;
            _lblDungLuongDem.BackColor = AppTheme.NenTrang;
            CapNhatNhanDungLuongDem();

            _btnDongBoNgay.Text = "Đồng bộ ngay";
            _btnDongBoNgay.Kieu = KieuNut.Chinh;
            _btnDongBoNgay.BanKinhBo = 8;
            _btnDongBoNgay.Font = AppTheme.ChuNhoDam;
            _btnDongBoNgay.Click += async (_, _) => await DongBoDuLieuNgayAsync();

            _btnTaiBanSaoDuLieu.Text = "Tải bản sao dữ liệu";
            _btnTaiBanSaoDuLieu.Kieu = KieuNut.Vien;
            _btnTaiBanSaoDuLieu.BanKinhBo = 8;
            _btnTaiBanSaoDuLieu.LucideIcon = LucideIconKind.FileText;
            _btnTaiBanSaoDuLieu.Font = AppTheme.ChuNhoDam;
            _btnTaiBanSaoDuLieu.Visible = !_shell.CoQuyenQuanTri;
            _btnTaiBanSaoDuLieu.Click += async (_, _) => await TaiBanSaoDuLieuJsonAsync();

            _btnXuatNhatKyCsv.Text = "Xuất Nhật ký thao tác (.csv)";
            _btnXuatNhatKyCsv.Kieu = KieuNut.Vien;
            _btnXuatNhatKyCsv.BanKinhBo = 8;
            _btnXuatNhatKyCsv.LucideIcon = LucideIconKind.FileText;
            _btnXuatNhatKyCsv.Font = AppTheme.ChuNhoDam;
            _btnXuatNhatKyCsv.Visible = _shell.LaSystemAdmin;
            _btnXuatNhatKyCsv.Click += (_, _) => XuatNhatKyCsv();

            _btnDonBoNhoDem.Text = "Dọn bộ nhớ đệm";
            _btnDonBoNhoDem.Kieu = KieuNut.Vien;
            _btnDonBoNhoDem.BanKinhBo = 8;
            _btnDonBoNhoDem.Font = AppTheme.ChuNhoDam;
            _btnDonBoNhoDem.Click += (_, _) => DonBoNhoDem();

            _btnXoaToanBoLichSu.Text = "Xóa dữ liệu cá nhân";
            _btnXoaToanBoLichSu.Kieu = KieuNut.DoSang;
            _btnXoaToanBoLichSu.BanKinhBo = 8;
            _btnXoaToanBoLichSu.Font = AppTheme.ChuNhoDam;
            _btnXoaToanBoLichSu.Visible = !_shell.CoQuyenQuanTri;
            _btnXoaToanBoLichSu.Click += async (_, _) => await XoaDuLieuCaNhanAsync();

            _cardDongBoDuLieu.Controls.AddRange(new Control[]
            {
                _lblTieuDeDongBo, _lblCapNhatGanNhat, _lblDungLuongDem,
                _btnDongBoNgay, _btnTaiBanSaoDuLieu, _btnXuatNhatKyCsv, _btnDonBoNhoDem, _btnXoaToanBoLichSu
            });

            _pnlTabBaoMat.Controls.AddRange(new Control[] { _cardBaoMat, _cardDongBoDuLieu });
            DongBoTrangThaiPinKhoaManHinh();
        }

        private void CapNhatGhiChuHetGio()
        {
            bool chonKhoa = _chonHanhDongHetGio.SelectedIndex == 0;
            bool daCoPin = CauHinhCucBo.DaCoMaPinAdmin(_shell.TenDangNhapHienTai);
            if (chonKhoa && !daCoPin)
            {
                _lblGhiChuHetGio.Text = "Chưa có Mã PIN 6 số — hãy tạo Mã PIN ở thẻ bên dưới để bật chế độ khóa màn hình (giữ kết nối).";
                _lblGhiChuHetGio.ForeColor = AppTheme.CamDam;
            }
            else if (chonKhoa)
            {
                _lblGhiChuHetGio.Text = "Hết giờ sẽ tự khóa màn hình (vẫn giữ kết nối máy chủ); nhập đúng PIN 6 số để mở lại nhanh.";
                _lblGhiChuHetGio.ForeColor = Color.FromArgb(21, 128, 61);
            }
            else
            {
                _lblGhiChuHetGio.Text = "Hết giờ sẽ hiện hộp đếm 30 giây và tự đăng xuất về màn hình Đăng nhập.";
                _lblGhiChuHetGio.ForeColor = AppTheme.ChuPhu;
            }
        }

        private void DongBoTrangThaiPinKhoaManHinh()
        {
            bool daCo = CauHinhCucBo.DaCoMaPinAdmin(_shell.TenDangNhapHienTai);
            string txtTrangThai = daCo
                ? "● Trạng thái mã PIN: Đã thiết lập PIN 6 chữ số"
                : "○ Trạng thái mã PIN: Chưa thiết lập PIN 6 chữ số";
            Color mauTrangThai = daCo ? Color.FromArgb(21, 128, 61) : AppTheme.CamDam;

            _lblTrangThaiPinTab1.Text = txtTrangThai;
            _lblTrangThaiPinTab1.ForeColor = mauTrangThai;
            _btnTaoDoiPinTab1.Text = daCo ? "Đổi mã PIN" : "Tạo mã PIN 6 số";
            _btnXoaPinTab1.Visible = daCo;
            _btnKhoaManHinh.Visible = _shell.LaSystemAdmin || daCo;

            CapNhatGhiChuHetGio();
        }

        private void MoTaoHoacDoiPin()
        {
            if (string.IsNullOrWhiteSpace(_shell.TenDangNhapHienTai)) return;
            bool daCoTruoc = CauHinhCucBo.DaCoMaPinAdmin(_shell.TenDangNhapHienTai);
            if (!HopThoaiXacThuc2LopAdmin.HienTaoHoacDoiMaPin(
                FindForm(), _shell.TenDangNhapHienTai, _shell.KiemTraMatKhauHienTai))
            {
                return;
            }

            if (!daCoTruoc && _shell.LaSystemAdmin)
                CauHinhCucBo.LuuKhoaManHinhKhiHetGio(_shell.TenDangNhapHienTai, true);
            if (CauHinhCucBo.DocKhoaManHinhKhiHetGio(_shell.TenDangNhapHienTai, _shell.VaiTroHienTai))
                _chonHanhDongHetGio.SelectedIndex = 0;

            DongBoTrangThaiPinKhoaManHinh();
            BoTri();
            _shell.GhiNhanSuKienBaoMatCucBo(
                daCoTruoc ? "Đổi Mã PIN khóa màn hình 6 số" : "Thiết lập Mã PIN khóa màn hình 6 số",
                $"Mã PIN khóa màn hình của @{_shell.TenDangNhapHienTai} đã được lưu lúc {DateTime.Now:HH:mm:ss dd/MM/yyyy} trên {Environment.MachineName}.");
            HopThoaiThongBao.HienThanhCong(FindForm(), "Đã cập nhật Mã PIN 6 số",
                "Mã PIN 6 chữ số đã được lưu an toàn và sẵn sàng dùng để khóa nhanh màn hình.");
        }

        private void MoXoaPin()
        {
            if (string.IsNullOrWhiteSpace(_shell.TenDangNhapHienTai)) return;
            if (!HopThoaiXacThuc2LopAdmin.HienXoaMaPin(
                FindForm(), _shell.TenDangNhapHienTai, _shell.KiemTraMatKhauHienTai))
            {
                return;
            }

            _chonHanhDongHetGio.SelectedIndex = 1;
            DongBoTrangThaiPinKhoaManHinh();
            BoTri();
            _shell.GhiNhanSuKienBaoMatCucBo(
                "Đã gỡ Mã PIN khóa màn hình",
                $"Mã PIN 6 số bảo vệ của @{_shell.TenDangNhapHienTai} đã được xóa lúc {DateTime.Now:HH:mm:ss dd/MM/yyyy} trên {Environment.MachineName}.");
            HopThoaiThongBao.HienThanhCong(FindForm(), "Đã xóa Mã PIN",
                "Đã gỡ bỏ Mã PIN 6 số. Hệ thống sẽ tự động đăng xuất khi hết thời gian chờ.");
        }

        private static int TimIndexThoiGian(int phut)
        {
            for (int i = 0; i < CacMucThoiGian.Length; i++)
                if (CacMucThoiGian[i].Phut == phut) return i;
            return 5; // 15 phut
        }

        private void ChonMucThoiGian(int phut, bool capNhatCombo)
        {
            _phutDangChon = phut;
            if (capNhatCombo)
                _cboThoiGian.SelectedIndex = TimIndexThoiGian(phut);
        }

        private void ChonTab(int tab)
        {
            _tabHienTai = Math.Clamp(tab, 0, 3);
            if (_tabs.ChiSo != _tabHienTai)
                _tabs.DatChiSoKhongTruot(_tabHienTai);
            _cuon.HuyCuonMuot();
            _cuon.AutoScrollPosition = Point.Empty;

            Panel activePanel = _tabHienTai switch
            {
                0 => _pnlTabThietBi,
                1 => _pnlTabTuDangXuat,
                2 => _pnlTabAmThanh,
                _ => _pnlTabBaoMat
            };

            _noiDungCuon.SuspendLayout();
            try
            {
                _pnlTabThietBi.Visible = _tabHienTai == 0;
                _pnlTabTuDangXuat.Visible = _tabHienTai == 1;
                _pnlTabAmThanh.Visible = _tabHienTai == 2;
                _pnlTabBaoMat.Visible = _tabHienTai == 3;
                HieuUngChuyen.KhoaVe(activePanel, () => BoTri());
            }
            finally
            {
                _noiDungCuon.ResumeLayout(true);
            }
        }

        private void CapNhatBannerDangNhapMoi()
        {
            var alert = _shell.CanhBaoDangNhapMoi;
            if (alert == null && (_shell.CheDoCapture || ThanhThongBaoHeThong.CheDoDuLieuMauDemo))
                alert = new NewLoginAlertPayload("PC-TRAM-02", "192.168.1.35", DateTime.Now.AddMinutes(-5));

            if (alert == null)
            {
                _coBannerMoi = false;
                _bannerCanhBaoMoi.Visible = false;
            }
            else
            {
                DateTime local = UserProfileHistoryService.ChuanHoaGioDiaPhuong(alert.ThoiGian);
                _lblBannerMoi.Text = $"Phát hiện đăng nhập mới: Máy {alert.TenMay} ({alert.DiaChiIP}) vừa đăng nhập lúc {local:HH:mm}.";
                _coBannerMoi = true;
                _bannerCanhBaoMoi.Visible = true;
            }
            BoTri();
        }

        private async Task XuLyKhongPhaiToiAsync()
        {
            var alert = _shell.CanhBaoDangNhapMoi;
            if (alert != null)
            {
                var target = _dsPhien.FirstOrDefault(p => !p.LaThietBiNay &&
                    string.Equals(p.TenMay, alert.TenMay, StringComparison.OrdinalIgnoreCase));
                if (target != null)
                    await DangXuatMotThietBiAsync(target, hoiLai: false);
            }
            _shell.XoaCanhBaoDangNhapMoi();
        }

        private async Task TaiDanhSachPhienAsync()
        {
            int toiDa = _shell.CoQuyenQuanTri ? 2 : 5;
            var tPhien = _shell.SessionService.LayDanhSachPhienAsync(null, _shell.CheDoCapture, toiDa);
            var tLs = _shell.SessionService.LayLichSuPhienAsync(_shell.CheDoCapture, toiDa);
            await Task.WhenAll(tPhien, tLs);
            if (IsDisposed) return;

            var (_, _, ds) = await tPhien;
            _dsPhien = ds;
            _dsLichSuPhien = await tLs;
            DungDanhSachThietBi();
            DungDanhSachLichSuPhien();
            BoTri();
        }

        private (DateTime? Tu, DateTime? Den) LayKhoangThoiGianLsPhien()
        {
            switch (_cboMocLsPhien.SelectedIndex)
            {
                case 1: return (DateTime.Today, DateTime.Today.AddDays(1).AddTicks(-1));
                case 2: return (DateTime.Today.AddDays(-1), DateTime.Today.AddTicks(-1));
                case 3: return (DateTime.Today.AddDays(-6), DateTime.Today.AddDays(1).AddTicks(-1));
                case 4: return (DateTime.Today.AddDays(-29), DateTime.Today.AddDays(1).AddTicks(-1));
                case 5:
                    DateTime d1 = _dtTuLsPhien.Value.Date;
                    DateTime d2 = _dtDenLsPhien.Value.Date;
                    if (d1 > d2) (d1, d2) = (d2, d1);
                    return (d1, d2.AddDays(1).AddTicks(-1));
                default: return (null, null);
            }
        }

        private void DungDanhSachLichSuPhien()
        {
            foreach (Control old in _pnlDsLsPhien.Controls) old.Dispose();
            _pnlDsLsPhien.Controls.Clear();

            (DateTime? tuNgay, DateTime? denNgay) = LayKhoangThoiGianLsPhien();
            var dsLoc = _dsLichSuPhien.Where(ls =>
            {
                DateTime local = UserProfileHistoryService.ChuanHoaGioDiaPhuong(ls.ThoiGianDangNhap);
                if (tuNgay.HasValue && local < tuNgay.Value) return false;
                if (denNgay.HasValue && local > denNgay.Value) return false;
                return true;
            }).ToList();

            if (dsLoc.Count == 0)
            {
                _pnlDsLsPhien.Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Text = "Không có dữ liệu lịch sử đăng nhập nào phù hợp trong khoảng thời gian đã chọn.",
                    Font = AppTheme.ChuNho,
                    ForeColor = AppTheme.ChuPhu,
                    BackColor = AppTheme.NenTrang,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Tag = "EMPTY"
                });
                return;
            }

            foreach (var ls in dsLoc)
                _pnlDsLsPhien.Controls.Add(new DongLichSuPhienCaiDat(ls));
        }

        private async Task DongBoDuLieuNgayAsync()
        {
            _btnDongBoNgay.Enabled = false;
            _btnDongBoNgay.Text = "Đang đồng bộ...";
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(8));
                int toiDa = _shell.CoQuyenQuanTri ? 2 : 5;

                var tCat = _shell.TraCuuService.NapDanhMucTuServerAsync(cts.Token);
                var tTb = _shell.TraCuuService.TaiThongBaoHeThongAsync(cts.Token);
                var tPhien = _shell.SessionService.LayDanhSachPhienAsync(null, _shell.CheDoCapture, toiDa, cts.Token);

                if (_shell.CoQuyenQuanTri)
                {
                    await Task.WhenAll(tCat, tTb, tPhien);
                }
                else
                {
                    var tHs = _shell.ProfileHistoryService.LayHoSoAsync(cts.Token);
                    var tLs = _shell.ProfileHistoryService.LayLichSuAsync(50, cts.Token);
                    await Task.WhenAll(tCat, tTb, tPhien, tHs, tLs);
                    if (!IsDisposed && tHs.Result.ThanhCong && tHs.Result.DuLieu != null)
                    {
                        var p = tHs.Result.DuLieu;
                        _shell.HoSoHienTai.NhomMau = string.IsNullOrWhiteSpace(p.NhomMau) ? _shell.HoSoHienTai.NhomMau : p.NhomMau;
                    }
                }

                if (IsDisposed) return;

                var tbList = await tTb;
                var (_, _, dsPhien) = await tPhien;
                if (tbList != null && !ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
                    _shell.KhoThongBaoHeThong.NapTuServer(tbList);
                _dsPhien = dsPhien;
                _dsLichSuPhien = await _shell.SessionService.LayLichSuPhienAsync(_shell.CheDoCapture, toiDa, cts.Token);

                void CapNhatUi()
                {
                    if (IsDisposed) return;
                    _lblCapNhatGanNhat.Text = $"Cập nhật gần nhất: {DateTime.Now:HH:mm}";
                    CapNhatNhanDungLuongDem();
                    DungDanhSachThietBi();
                    DungDanhSachLichSuPhien();
                    BoTri();
                }

                if (IsHandleCreated) BeginInvoke(new Action(CapNhatUi));
                else CapNhatUi();

                HopThoaiThongBao.HienThanhCong(FindForm(), "Đồng bộ hoàn tất",
                    $"Đã đồng bộ dữ liệu mới nhất lúc {DateTime.Now:HH:mm:ss}.", "Đã hiểu");
            }
            catch
            {
                if (!IsDisposed)
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Chưa thể đồng bộ", "Hiện chưa kết nối được tới máy chủ để đồng bộ dữ liệu.");
            }
            finally
            {
                if (!IsDisposed)
                {
                    _btnDongBoNgay.Enabled = true;
                    _btnDongBoNgay.Text = "Đồng bộ ngay";
                }
            }
        }

        private async Task TaiBanSaoDuLieuJsonAsync()
        {
            _btnTaiBanSaoDuLieu.Enabled = false;
            try
            {
                var hsKq = !_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi
                    ? await _shell.ProfileHistoryService.LayHoSoAsync()
                    : null;
                var lsKq = !_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi
                    ? await _shell.ProfileHistoryService.LayLichSuAsync(100)
                    : null;

                var payload = new
                {
                    NgayXuat = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
                    TaiKhoan = new
                    {
                        TenDangNhap = _shell.TenDangNhapHienTai ?? string.Empty,
                        HoTen = _shell.HoTenHienTai ?? string.Empty,
                        VaiTro = _shell.VaiTroHienTai
                    },
                    HoSoSucKhoe = hsKq?.DuLieu != null
                        ? (object)hsKq.DuLieu
                        : new
                        {
                            _shell.HoSoHienTai.HoTen,
                            _shell.HoSoHienTai.NhomMau,
                            DiUng = _shell.HoSoHienTai.DiUngThuoc,
                            _shell.HoSoHienTai.BenhNen,
                            _shell.HoSoHienTai.ThuocDangDung,
                            _shell.HoSoHienTai.LienHeKhanCap
                        },
                    LichSuTraCuu = lsKq?.DuLieu != null
                        ? (object)lsKq.DuLieu
                        : _shell.TraCuuService.LayLichSuCucBo(),
                    ThietBiTinCay = CauHinhCucBo.LayDanhSachThietBiTinCay(_shell.TenDangNhapHienTai)
                };

                using var sfd = new SaveFileDialog
                {
                    Title = "Tải bản sao dữ liệu cá nhân (.json)",
                    Filter = "Tệp dữ liệu JSON (*.json)|*.json",
                    FileName = $"du_lieu_suc_khoe_{_shell.TenDangNhapHienTai ?? "user"}_{DateTime.Today:yyyyMMdd}.json",
                    DefaultExt = "json"
                };
                if (sfd.ShowDialog(FindForm()) != DialogResult.OK) return;

                string json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(sfd.FileName, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
                HopThoaiThongBao.HienThanhCong(FindForm(), "Đã tải bản sao dữ liệu",
                    $"Đã lưu bản sao dữ liệu cá nhân (không chứa mật khẩu) tại:\n{sfd.FileName}", "Đã hiểu");
            }
            finally
            {
                if (!IsDisposed) _btnTaiBanSaoDuLieu.Enabled = true;
            }
        }

        private void XuatNhatKyCsv()
        {
            var ds = _shell.SessionService.LayAuditLogs();
            using var sfd = new SaveFileDialog
            {
                Title = "Xuất Nhật ký thao tác (.csv)",
                Filter = "Tệp CSV (Excel UTF-8) (*.csv)|*.csv",
                FileName = $"nhat_ky_thao_tac_{DateTime.Today:yyyyMMdd}.csv",
                DefaultExt = "csv"
            };
            if (sfd.ShowDialog(FindForm()) != DialogResult.OK) return;

            static string Csv(string? v) => $"\"{(v ?? string.Empty).Replace("\"", "\"\"")}\"";
            var sb = new StringBuilder();
            sb.AppendLine("ThoiGian,NguoiThucHien,HanhDong,DoiTuong,KetQua");
            foreach (var a in ds)
            {
                string tt = a.ThanhCong ? "Thanh cong" : "That bai";
                sb.AppendLine($"{Csv(a.ThoiGian.ToString("dd/MM/yyyy HH:mm:ss"))},{Csv(a.NguoiThucHien)},{Csv(a.HanhDong)},{Csv(a.DoiTuong)},{Csv(tt)}");
            }
            File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            HopThoaiThongBao.HienThanhCong(FindForm(), "Đã xuất Nhật ký thao tác",
                $"Đã lưu {ds.Count} dòng nhật ký vào:\n{sfd.FileName}", "Đã hiểu");
        }

        private void DonBoNhoDem()
        {
            string dungLuongText = TinhDungLuongDemText();
            using var dlg = new HopThoaiDonBoNhoDem(dungLuongText);
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK)
                return;

            var daDon = new List<string>();
            if (dlg.XoaTepTam)
            {
                XoaThuMucCacheTam();
                daDon.Add($"tệp tạm và ảnh xem trước ({dungLuongText})");
            }

            if (dlg.DatLaiThongBaoAn)
            {
                CauHinhCucBo.XoaDanhSachThongBaoDaAn(_shell.TenDangNhapHienTai);
                _shell.KhoThongBaoHeThong.BannerDangAn = false;
                daDon.Add("thông báo đã ẩn và trạng thái thanh thông báo");
            }

            if (dlg.LamMoiCacheDanhMuc)
            {
                if (!_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi)
                    _ = _shell.TraCuuService.NapDanhMucTuServerAsync(_shell.KhoFaqHeThong);
                daDon.Add("dữ liệu danh mục tạm trong phiên làm việc");
            }

            if (daDon.Count == 0)
                return;

            CapNhatNhanDungLuongDem();
            HopThoaiThongBao.HienThanhCong(
                FindForm(),
                "Đã dọn bộ nhớ đệm",
                $"Đã dọn sạch các mục đã chọn:\n• {string.Join("\n• ", daDon)}\n\nTài khoản, nhật ký thao tác và dữ liệu hệ thống vẫn được giữ nguyên.",
                "Đã hiểu");
        }

        private async Task XoaDuLieuCaNhanAsync()
        {
            if (_shell.CoQuyenQuanTri) return;

            using var dlg = new HopThoaiXoaDuLieuCaNhan();
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK)
                return;

            bool xoaLichSu = dlg.XoaLichSuKhaoSat;
            bool xoaHoSo = dlg.XoaHoSoSucKhoe;
            bool xoaNhacThongBao = dlg.XoaNhacVaThongBao;
            if (!xoaLichSu && !xoaHoSo && !xoaNhacThongBao)
                return;

            _btnXoaToanBoLichSu.Enabled = false;
            try
            {
                var daXoa = new List<string>();
                string username = _shell.TenDangNhapHienTai ?? string.Empty;

                if (xoaLichSu)
                {
                    if (!_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi)
                    {
                        var kq = await _shell.ProfileHistoryService.XoaTatCaLichSuAsync();
                        if (IsDisposed) return;
                        if (!kq.ThanhCong)
                        {
                            HopThoaiThongBao.HienCanhBao(FindForm(), "Không thể xóa lịch sử", kq.ThongBao);
                            return;
                        }
                    }

                    _shell.TraCuuService.XoaLichSuCucBo();
                    _shell.PhieuKhaoSatGanNhat = null;
                    XoaThuMucCacheTam();
                    daXoa.Add("lịch sử tra cứu & khảo sát nhanh");
                }

                if (xoaHoSo)
                {
                    string hoTenGiu = string.IsNullOrWhiteSpace(_shell.HoTenHienTai)
                        ? (string.IsNullOrWhiteSpace(_shell.HoSoHienTai.HoTen) ? "Người dùng" : _shell.HoSoHienTai.HoTen)
                        : _shell.HoTenHienTai!;
                    string emailGiu = !string.IsNullOrWhiteSpace(_shell.EmailHienTai)
                        ? _shell.EmailHienTai!
                        : (!string.IsNullOrWhiteSpace(_shell.HoSoHienTai.Email)
                            ? _shell.HoSoHienTai.Email
                            : CauHinhCucBo.DocEmailNguoiDung(username));

                    if (!_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi)
                    {
                        if (string.IsNullOrWhiteSpace(emailGiu))
                        {
                            var hsRes = await _shell.ProfileHistoryService.LayHoSoAsync();
                            if (IsDisposed) return;
                            if (hsRes.ThanhCong && hsRes.DuLieu != null)
                            {
                                if (!string.IsNullOrWhiteSpace(hsRes.DuLieu.HoTen))
                                    hoTenGiu = hsRes.DuLieu.HoTen.Trim();
                                if (!string.IsNullOrWhiteSpace(hsRes.DuLieu.Email))
                                    emailGiu = hsRes.DuLieu.Email.Trim();
                            }
                        }

                        var payload = new UpdateProfilePayload(
                            hoTenGiu,
                            string.IsNullOrWhiteSpace(emailGiu) ? null : emailGiu,
                            null, null, null, null, null, null, null, null, null, null);
                        var kqHoSo = await _shell.ProfileHistoryService.CapNhatHoSoAsync(payload);
                        if (IsDisposed) return;
                        if (!kqHoSo.ThanhCong)
                        {
                            HopThoaiThongBao.HienCanhBao(FindForm(), "Không thể làm trắng hồ sơ", kqHoSo.ThongBao);
                            return;
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(emailGiu))
                    {
                        _shell.EmailHienTai = emailGiu;
                        CauHinhCucBo.LuuEmailNguoiDung(username, emailGiu);
                    }

                    CauHinhCucBo.DatDaXoaHoSoSucKhoe(username, true);
                    _shell.HoSoHienTai = HoSoSucKhoeTomTat.TaoTrong(hoTenGiu, emailGiu);
                    KhoHoSoKhanCapUser.XoaHoSo(username);
                    daXoa.Add("hồ sơ sức khỏe, liên hệ khẩn cấp & Thẻ QR y tế");
                }

                if (xoaNhacThongBao)
                {
                    _shell.KhoNhacTaiKham.XoaTatCaCuaUser(username);
                    _shell.KhoThongBaoCaNhan.XoaTatCaTheoUser(username);
                    XoaThuMucCacheTam();
                    daXoa.Add("nhắc tái khám & thông báo cá nhân");
                }

                CapNhatNhanDungLuongDem();
                HopThoaiThongBao.HienThanhCong(
                    FindForm(),
                    "Đã xóa dữ liệu cá nhân",
                    $"Đã làm sạch: {string.Join("; ", daXoa)}.\n\nTên đăng nhập, họ tên, email, mật khẩu và mã PIN của bạn vẫn được giữ nguyên.",
                    "Đã hiểu");
            }
            finally
            {
                if (!IsDisposed) _btnXoaToanBoLichSu.Enabled = true;
            }
        }

        private static void XoaThuMucCacheTam()
        {
            try
            {
                string cacheDir = Path.Combine(Path.GetTempPath(), "HealthClientCache");
                if (Directory.Exists(cacheDir))
                    Directory.Delete(cacheDir, recursive: true);
            }
            catch { }
        }

        private void DungDanhSachThietBi()
        {
            foreach (Control old in _pnlDsThietBi.Controls) old.Dispose();
            _pnlDsThietBi.Controls.Clear();

            int toiDa = _shell.CoQuyenQuanTri ? 2 : 5;
            _lblBadgeSoMay.Text = $"Đang hoạt động: {_dsPhien.Count} / {toiDa} thiết bị";
            var ordered = _dsPhien.OrderByDescending(x => x.LaThietBiNay).ThenByDescending(x => x.ThoiGianDangNhap).ToList();
            foreach (var p in ordered)
            {
                var item = p;
                var row = new DongThietBi(item, false, () => _ = DangXuatMotThietBiAsync(item, hoiLai: true));
                _pnlDsThietBi.Controls.Add(row);
            }
            _btnDangXuatAll.Enabled = ordered.Any(x => !x.LaThietBiNay);
        }

        private async Task DangXuatMotThietBiAsync(SessionInfoPayload item, bool hoiLai)
        {
            if (hoiLai && !HopThoaiThongBao.HoiXacNhan(
                FindForm(),
                $"Đăng xuất {item.TenMay}?",
                $"Thiết bị {item.TenMay} ({item.DiaChiIP}) sẽ nhận thông báo phiên đã kết thúc và quay về màn hình đăng nhập.",
                "Có",
                "Hủy",
                LucideIconKind.LogOut,
                AppTheme.Loi,
                Color.FromArgb(254, 226, 226),
                KieuNut.DoSang))
            {
                return;
            }

            var (ok, msg) = await _shell.SessionService.DangXuatPhienAsync(
                item.SessionId, "Phiên đã bị đăng xuất từ thiết bị khác", _shell.CheDoCapture);
            if (IsDisposed) return;

            if (!ok)
            {
                HopThoaiThongBao.HienCanhBao(FindForm(), "Không đăng xuất được thiết bị", msg);
                if (_shell.SessionService.LanCuoiBiMatPhien)
                {
                    _shell.DangXuat(guiLenServer: false);
                    _shell.HienDangNhap("Phiên làm việc hiện tại với máy chủ đã hết hạn. Vui lòng đăng nhập lại.");
                }
                return;
            }

            _dsPhien.RemoveAll(x => x.SessionId == item.SessionId);
            DungDanhSachThietBi();
            BoTri();
        }

        private async Task DangXuatTatCaKhacAsync()
        {
            if (!HopThoaiThongBao.HoiXacNhan(
                FindForm(),
                "Đăng xuất tất cả thiết bị khác?",
                "Mọi phiên đăng nhập trên các máy khác sẽ kết thúc ngay lập tức. Chỉ thiết bị hiện tại được giữ lại.",
                "Đăng xuất tất cả",
                "Hủy",
                LucideIconKind.LogOut,
                AppTheme.Loi,
                Color.FromArgb(254, 226, 226),
                KieuNut.DoSang))
            {
                return;
            }

            var (ok, msg) = await _shell.SessionService.DangXuatTatCaPhienKhacAsync(_shell.CheDoCapture);
            if (IsDisposed) return;

            if (!ok)
            {
                HopThoaiThongBao.HienCanhBao(FindForm(), "Không đăng xuất được thiết bị khác", msg);
                if (_shell.SessionService.LanCuoiBiMatPhien)
                {
                    _shell.DangXuat(guiLenServer: false);
                    _shell.HienDangNhap("Phiên làm việc hiện tại với máy chủ đã hết hạn. Vui lòng đăng nhập lại.");
                }
                return;
            }

            _dsPhien.RemoveAll(x => !x.LaThietBiNay);
            DungDanhSachThietBi();
            BoTri();
        }

        private void BoTri()
        {
            if (IsDisposed || _dangBoTri || _vungNoiDung.Width < 120) return;
            _dangBoTri = true;
            try
            {
                int wAvail = Math.Max(this.Px(600), _cuon.ClientSize.Width);
                int padX = this.Px(22);
                int wNoiDung = Math.Clamp(wAvail - padX * 2, this.Px(560), this.Px(1040));
                int xNoiDung = Math.Max(padX, (wAvail - wNoiDung) / 2);

                int y = this.Px(14);
                _lblTieuDe.Bounds = new Rectangle(0, y, wNoiDung, this.Px(34));
                y = _lblTieuDe.Bottom + this.Px(6);
                _tabs.Bounds = new Rectangle(0, y, wNoiDung, this.Px(44));
                y = _tabs.Bottom + this.Px(14);

                int hTong = y;
                if (_tabHienTai == 0)
                {
                    int yTb = 0;
                    _subTabsThietBi.Visible = _shell.CoQuyenQuanTri;
                    if (_subTabsThietBi.Visible)
                    {
                        _subTabsThietBi.Bounds = new Rectangle(0, yTb, wNoiDung, this.Px(40));
                        yTb = _subTabsThietBi.Bottom + this.Px(12);
                    }

                    bool xemLsPhien = _shell.CoQuyenQuanTri && _subTabThietBi == 1;
                    _bannerCanhBaoMoi.Visible = !xemLsPhien && _coBannerMoi;
                    _cardThietBi.Visible = !xemLsPhien;
                    _cardLichSuPhien.Visible = xemLsPhien;

                    int padC = this.Px(20);
                    int wCIn = wNoiDung - padC * 2;

                    if (xemLsPhien)
                    {
                        _btnLamMoiLsPhien.Bounds = new Rectangle(wNoiDung - padC - this.Px(88), this.Px(16), this.Px(88), this.Px(34));
                        int wMoc = this.Px(198);
                        _cboMocLsPhien.Bounds = new Rectangle(_btnLamMoiLsPhien.Left - this.Px(8) - wMoc, this.Px(15), wMoc, this.Px(36));
                        _lblTieuDeLsPhien.Bounds = new Rectangle(padC, this.Px(16), Math.Max(120, _cboMocLsPhien.Left - padC - this.Px(10)), this.Px(34));

                        bool tuyChonLs = _cboMocLsPhien.SelectedIndex == 5;
                        _dtTuLsPhien.Visible = _lblDenLsPhien.Visible = _dtDenLsPhien.Visible = tuyChonLs;
                        int yLsStart = this.Px(58);
                        if (tuyChonLs)
                        {
                            int wDt = this.Px(156);
                            int hDt = this.Px(36);
                            _dtTuLsPhien.Bounds = new Rectangle(padC, yLsStart, wDt, hDt);
                            _lblDenLsPhien.Bounds = new Rectangle(_dtTuLsPhien.Right + this.Px(6), yLsStart, this.Px(26), hDt);
                            _dtDenLsPhien.Bounds = new Rectangle(_lblDenLsPhien.Right + this.Px(6), yLsStart, wDt, hDt);
                            yLsStart = _dtTuLsPhien.Bottom + this.Px(10);
                        }

                        int yLsRow = 0;
                        foreach (Control c in _pnlDsLsPhien.Controls)
                        {
                            int hLsRow = c.Tag as string == "EMPTY" ? this.Px(36) : this.Px(62);
                            c.Bounds = new Rectangle(0, yLsRow, wCIn, hLsRow);
                            yLsRow += hLsRow + this.Px(6);
                        }
                        _pnlDsLsPhien.Bounds = new Rectangle(padC, yLsStart, wCIn, Math.Max(this.Px(48), yLsRow));
                        _cardLichSuPhien.Bounds = new Rectangle(0, yTb, wNoiDung, _pnlDsLsPhien.Bottom + this.Px(16));
                        _pnlTabThietBi.Bounds = new Rectangle(0, y, wNoiDung, _cardLichSuPhien.Bottom + this.Px(4));
                    }
                    else
                    {
                        if (_bannerCanhBaoMoi.Visible)
                        {
                            int hBan = this.Px(54);
                            _btnKhongPhaiToi.Bounds = new Rectangle(wNoiDung - this.Px(124), this.Px(10), this.Px(112), this.Px(34));
                            _btnLaToi.Bounds = new Rectangle(_btnKhongPhaiToi.Left - this.Px(8) - this.Px(76), this.Px(10), this.Px(76), this.Px(34));
                            _lblBannerMoi.Bounds = new Rectangle(this.Px(14), 0, Math.Max(120, _btnLaToi.Left - this.Px(22)), hBan);
                            _bannerCanhBaoMoi.Bounds = new Rectangle(0, yTb, wNoiDung, hBan);
                            yTb = _bannerCanhBaoMoi.Bottom + this.Px(12);
                        }

                        _btnLamMoiTb.Bounds = new Rectangle(wNoiDung - padC - this.Px(88), this.Px(16), this.Px(88), this.Px(32));
                        _lblBadgeSoMay.Bounds = new Rectangle(_btnLamMoiTb.Left - this.Px(8) - this.Px(188), this.Px(18), this.Px(188), this.Px(28));
                        _lblTieuDeTb.Bounds = new Rectangle(padC, this.Px(16), Math.Max(120, _lblBadgeSoMay.Left - padC - this.Px(8)), this.Px(32));

                        int yRow = 0;
                        foreach (Control c in _pnlDsThietBi.Controls)
                        {
                            int hRow = this.Px(66);
                            c.Bounds = new Rectangle(0, yRow, wCIn, hRow);
                            yRow += hRow + this.Px(8);
                        }
                        _pnlDsThietBi.Bounds = new Rectangle(padC, this.Px(60), wCIn, Math.Max(this.Px(66), yRow));

                        int yBot = _pnlDsThietBi.Bottom + this.Px(12);
                        _btnDangXuatAll.Bounds = new Rectangle(wNoiDung - padC - this.Px(220), yBot, this.Px(220), this.Px(36));
                        _lblGhiChuOtp.Bounds = new Rectangle(padC, yBot, Math.Max(140, _btnDangXuatAll.Left - padC - this.Px(12)), this.Px(36));

                        int yCardTbBottom = Math.Max(_btnDangXuatAll.Bottom, _lblGhiChuOtp.Bottom);
                        _btnXemLichSuDangNhap.Visible = !_shell.CoQuyenQuanTri;
                        if (_btnXemLichSuDangNhap.Visible)
                        {
                            _btnXemLichSuDangNhap.Bounds = new Rectangle(padC, _lblGhiChuOtp.Bottom + this.Px(4), this.Px(220), this.Px(28));
                            yCardTbBottom = Math.Max(yCardTbBottom, _btnXemLichSuDangNhap.Bottom);
                        }
                        _cardThietBi.Bounds = new Rectangle(0, yTb, wNoiDung, yCardTbBottom + this.Px(16));
                        _pnlTabThietBi.Bounds = new Rectangle(0, y, wNoiDung, _cardThietBi.Bottom + this.Px(4));
                    }

                    hTong = _pnlTabThietBi.Bottom + this.Px(24);
                }
                else if (_tabHienTai == 1)
                {
                    int padC = this.Px(22);
                    int wCIn = wNoiDung - padC * 2;

                    _chonHanhDongHetGio.Bounds = new Rectangle(padC, this.Px(122), Math.Min(wCIn, this.Px(500)), this.Px(38));
                    int hGhiChu = TextRenderer.MeasureText(
                        _lblGhiChuHetGio.Text, _lblGhiChuHetGio.Font, new Size(wCIn, int.MaxValue),
                        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + this.Px(6);
                    _lblGhiChuHetGio.Bounds = new Rectangle(padC, _chonHanhDongHetGio.Bottom + this.Px(8), wCIn, Math.Max(this.Px(22), hGhiChu));

                    _cboThoiGian.Bounds = new Rectangle(padC + this.Px(236), _lblGhiChuHetGio.Bottom + this.Px(14), this.Px(190), this.Px(36));

                    int yBtn = _cboThoiGian.Bottom + this.Px(20);
                    _btnLuuThoiGian.Bounds = new Rectangle(wNoiDung - padC - this.Px(132), yBtn, this.Px(132), this.Px(38));
                    _btnXemThu30s.Bounds = new Rectangle(_btnLuuThoiGian.Left - this.Px(10) - this.Px(146), yBtn, this.Px(146), this.Px(38));
                    if (_btnKhoaManHinh.Visible)
                        _btnKhoaManHinh.Bounds = new Rectangle(_btnXemThu30s.Left - this.Px(10) - this.Px(182), yBtn, this.Px(182), this.Px(38));
                    else
                        _btnKhoaManHinh.Bounds = new Rectangle(_btnXemThu30s.Left, yBtn, 0, 0);

                    _cardTuDangXuat.Bounds = new Rectangle(0, 0, wNoiDung, _btnLuuThoiGian.Bottom + this.Px(20));

                    int yCardPin = _cardTuDangXuat.Bottom + this.Px(14);
                    _lblTrangThaiPinTab1.Bounds = new Rectangle(padC, this.Px(94), wCIn, this.Px(24));
                    _btnTaoDoiPinTab1.Bounds = new Rectangle(padC, _lblTrangThaiPinTab1.Bottom + this.Px(12), this.Px(196), this.Px(40));
                    if (_btnXoaPinTab1.Visible)
                        _btnXoaPinTab1.Bounds = new Rectangle(_btnTaoDoiPinTab1.Right + this.Px(12), _btnTaoDoiPinTab1.Top, this.Px(132), this.Px(40));
                    _cardPinKhoaManHinh.Bounds = new Rectangle(0, yCardPin, wNoiDung, _btnTaoDoiPinTab1.Bottom + this.Px(20));

                    _pnlTabTuDangXuat.Bounds = new Rectangle(0, y, wNoiDung, _cardPinKhoaManHinh.Bottom + this.Px(4));
                    hTong = _pnlTabTuDangXuat.Bottom + this.Px(24);
                }
                else if (_tabHienTai == 2)
                {
                    int padC = this.Px(22);
                    int wCIn = wNoiDung - padC * 2;
                    _chkBatAmThanh.Bounds = new Rectangle(padC, this.Px(74), wCIn, this.Px(26));

                    int yCardA = _chkBatAmThanh.Bottom + this.Px(8);
                    foreach (var c in _dsAmDieu)
                    {
                        c.Bounds = new Rectangle(padC, yCardA, wCIn, this.Px(56));
                        yCardA += this.Px(62);
                    }

                    _btnNgheThu.Bounds = new Rectangle(wNoiDung - padC - this.Px(196), yCardA + this.Px(2), this.Px(196), this.Px(34));
                    _btnChonTepWav.Bounds = new Rectangle(_btnNgheThu.Left - this.Px(10) - this.Px(148), yCardA + this.Px(2), this.Px(148), this.Px(34));
                    _lblTepTuyChinh.Bounds = new Rectangle(padC, yCardA + this.Px(4), Math.Max(140, _btnChonTepWav.Left - padC - this.Px(10)), this.Px(30));

                    int y115 = _btnNgheThu.Bottom + this.Px(10);
                    _btnNgheThu115.Bounds = new Rectangle(wNoiDung - padC - this.Px(168), y115, this.Px(168), this.Px(34));
                    _chkLuonPhat115.Bounds = new Rectangle(padC, y115 + this.Px(3), Math.Max(180, _btnNgheThu115.Left - padC - this.Px(12)), this.Px(28));

                    _cardAmThanh.Bounds = new Rectangle(0, 0, wNoiDung, _btnNgheThu115.Bottom + this.Px(16));

                    int yCardTb = _cardAmThanh.Bottom + this.Px(14);
                    int ySw = this.Px(74);
                    foreach (var sw in _dsTuyChonThongBao)
                    {
                        sw.Bounds = new Rectangle(padC, ySw, wCIn, this.Px(28));
                        ySw = sw.Bottom + this.Px(6);
                    }
                    _cardTuyChonThongBao.Bounds = new Rectangle(0, yCardTb, wNoiDung, ySw + this.Px(10));

                    int yCardTheme = _cardTuyChonThongBao.Bottom + this.Px(14);
                    int yMode = this.Px(82);
                    _lblCheDoHienThi.Bounds = new Rectangle(padC, yMode, this.Px(174), this.Px(38));
                    _chonCheDoHienThi.Bounds = new Rectangle(_lblCheDoHienThi.Right + this.Px(10), yMode,
                        Math.Min(this.Px(490), Math.Max(this.Px(260), wNoiDung - padC - _lblCheDoHienThi.Right - this.Px(10))), this.Px(38));

                    int gapPal = this.Px(10);
                    int palCols = wCIn >= this.Px(520) ? 3 : 2;
                    int palW = (wCIn - gapPal * (palCols - 1)) / palCols;
                    int palH = this.Px(68);
                    int yPal = _chonCheDoHienThi.Bottom + this.Px(14);
                    for (int i = 0; i < _dsBangMau.Count; i++)
                    {
                        int r = i / palCols;
                        int col = i % palCols;
                        _dsBangMau[i].Bounds = new Rectangle(padC + col * (palW + gapPal), yPal + r * (palH + gapPal), palW, palH);
                    }
                    int palRows = (_dsBangMau.Count + palCols - 1) / palCols;
                    int yCoChu = yPal + palRows * (palH + gapPal) + this.Px(8);
                    _lblCoChuDoc.Bounds = new Rectangle(padC, yCoChu, this.Px(174), this.Px(38));
                    _chonCoChuDoc.Bounds = new Rectangle(_lblCoChuDoc.Right + this.Px(10), yCoChu,
                        Math.Min(this.Px(430), Math.Max(this.Px(240), wNoiDung - padC - _lblCoChuDoc.Right - this.Px(10))), this.Px(38));

                    int yBoGoc = _chonCoChuDoc.Bottom + this.Px(10);
                    _lblBoGocNut.Bounds = new Rectangle(padC, yBoGoc, this.Px(174), this.Px(38));
                    _chonBoGocNut.Bounds = new Rectangle(_lblBoGocNut.Right + this.Px(10), yBoGoc,
                        Math.Min(this.Px(390), Math.Max(this.Px(220), wNoiDung - padC - _lblBoGocNut.Right - this.Px(10))), this.Px(38));

                    int yMotion = _chonBoGocNut.Bottom + this.Px(12);
                    _chkGiamChuyenDong.Bounds = new Rectangle(padC, yMotion, wCIn, this.Px(28));

                    _cardGiaoDien.Bounds = new Rectangle(0, yCardTheme, wNoiDung, _chkGiamChuyenDong.Bottom + this.Px(16));

                    int yCardSrv = _cardGiaoDien.Bottom + this.Px(14);
                    int yDichVu = this.Px(78);
                    int wBtnKt = this.Px(168);
                    _btnKiemTraDichVu.Bounds = new Rectangle(wNoiDung - padC - wBtnKt, yDichVu, wBtnKt, this.Px(36));
                    _lblTrangThaiDichVu.Bounds = new Rectangle(padC, yDichVu + this.Px(2), Math.Max(180, _btnKiemTraDichVu.Left - padC - this.Px(12)), this.Px(32));

                    int yCardSrvBottom = _btnKiemTraDichVu.Bottom;
                    _btnMoNangCao.Visible = _shell.LaSystemAdmin;
                    _pnlKetNoiNangCao.Visible = _shell.LaSystemAdmin && _moCauHinhNangCao;
                    if (_btnMoNangCao.Visible)
                    {
                        _btnMoNangCao.Bounds = new Rectangle(padC, yCardSrvBottom + this.Px(8), this.Px(244), this.Px(28));
                        yCardSrvBottom = _btnMoNangCao.Bottom;

                        if (_pnlKetNoiNangCao.Visible)
                        {
                            int yLan = this.Px(8);
                            int wBtnDoLan = this.Px(136);
                            _btnDoLan8888.Bounds = new Rectangle(wCIn - wBtnDoLan, yLan, wBtnDoLan, this.Px(34));
                            _chkTuDongDoLan.Bounds = new Rectangle(0, yLan + this.Px(3), Math.Max(180, _btnDoLan8888.Left - this.Px(12)), this.Px(28));

                            int yLblSrv = _btnDoLan8888.Bottom + this.Px(10);
                            int wPort = this.Px(116);
                            int wHost = Math.Max(200, wCIn - wPort - this.Px(12));
                            _lblServerHost.Bounds = new Rectangle(0, yLblSrv, wHost, this.Px(20));
                            _lblServerPort.Bounds = new Rectangle(wHost + this.Px(12), yLblSrv, wPort, this.Px(20));

                            int yInpSrv = _lblServerHost.Bottom + this.Px(4);
                            _txtServerHost.Bounds = new Rectangle(0, yInpSrv, wHost, this.Px(38));
                            _txtServerPort.Bounds = new Rectangle(_txtServerHost.Right + this.Px(12), yInpSrv, wPort, this.Px(38));

                            int yBtnSrv = _txtServerHost.Bottom + this.Px(12);
                            int wLuuSrv = this.Px(148);
                            _btnLuuKetNoi.Bounds = new Rectangle(wCIn - wLuuSrv, yBtnSrv, wLuuSrv, this.Px(36));
                            _lblTrangThaiServer.Bounds = new Rectangle(0, yBtnSrv + this.Px(2), Math.Max(140, _btnLuuKetNoi.Left - this.Px(12)), this.Px(32));

                            _pnlKetNoiNangCao.Bounds = new Rectangle(padC, _btnMoNangCao.Bottom + this.Px(6), wCIn, Math.Max(_btnLuuKetNoi.Bottom, _lblTrangThaiServer.Bottom) + this.Px(6));
                            yCardSrvBottom = _pnlKetNoiNangCao.Bottom;
                        }
                    }

                    _cardKetNoiServer.Bounds = new Rectangle(0, yCardSrv, wNoiDung, yCardSrvBottom + this.Px(16));

                    _pnlTabAmThanh.Bounds = new Rectangle(0, y, wNoiDung, _cardKetNoiServer.Bottom + this.Px(4));
                    hTong = _pnlTabAmThanh.Bottom + this.Px(24);
                }
                else
                {
                    int padC = this.Px(22);
                    int wCIn = wNoiDung - padC * 2;

                    // Card 1: Bao mat & Che do phien
                    int yCheDo = this.Px(54);
                    if (_chonCheDoPhien.Visible)
                    {
                        _chonCheDoPhien.Bounds = new Rectangle(padC, yCheDo, Math.Min(this.Px(450), wCIn), this.Px(38));
                        yCheDo = _chonCheDoPhien.Bottom + this.Px(10);
                    }
                    else
                    {
                        _lblCheDoKhoaAdmin.Bounds = new Rectangle(padC, yCheDo, wCIn, this.Px(26));
                        yCheDo = _lblCheDoKhoaAdmin.Bottom + this.Px(8);
                    }

                    int hMoTaBm = TextRenderer.MeasureText(
                        _lblMoTaCheDoPhien.Text, _lblMoTaCheDoPhien.Font, new Size(wCIn, int.MaxValue),
                        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + this.Px(8);
                    _lblMoTaCheDoPhien.Bounds = new Rectangle(padC, yCheDo, wCIn, Math.Max(this.Px(36), hMoTaBm));

                    int yOtpBtn = _lblMoTaCheDoPhien.Bottom + this.Px(12);
                    _btnDoiMkOtp.Bounds = new Rectangle(padC, yOtpBtn, this.Px(236), this.Px(40));
                    _lblGhiChuDoiMk.Bounds = new Rectangle(_btnDoiMkOtp.Right + this.Px(12), yOtpBtn + this.Px(4), Math.Max(160, wNoiDung - padC - _btnDoiMkOtp.Right - this.Px(12)), this.Px(32));
                    _cardBaoMat.Bounds = new Rectangle(0, 0, wNoiDung, _btnDoiMkOtp.Bottom + this.Px(18));

                    // Card 2: Dong bo & Quan ly du lieu
                    int yDongBoCard = _cardBaoMat.Bottom + this.Px(14);
                    int wCapNhatDo = TextRenderer.MeasureText(
                        _lblCapNhatGanNhat.Text,
                        _lblCapNhatGanNhat.Font,
                        new Size(wCIn, int.MaxValue),
                        TextFormatFlags.NoPrefix).Width + this.Px(14);
                    int wCapNhat = Math.Clamp(wCapNhatDo, this.Px(260), Math.Max(this.Px(260), wCIn - this.Px(220)));
                    _lblCapNhatGanNhat.Bounds = new Rectangle(wNoiDung - padC - wCapNhat, this.Px(18), wCapNhat, this.Px(26));
                    _lblTieuDeDongBo.Bounds = new Rectangle(padC, this.Px(18), Math.Max(160, _lblCapNhatGanNhat.Left - padC - this.Px(10)), this.Px(26));
                    _lblDungLuongDem.Bounds = new Rectangle(padC, _lblTieuDeDongBo.Bottom + this.Px(6), wCIn, this.Px(22));

                    int xAct = padC;
                    int yAct = _lblDungLuongDem.Bottom + this.Px(12);
                    int hAct = this.Px(36);
                    int gapAct = this.Px(10);

                    void DatNutDuLieu(FlatButton btn, int widthPx)
                    {
                        if (!btn.Visible) return;
                        int bw = this.Px(widthPx);
                        if (xAct > padC && xAct + bw > wNoiDung - padC)
                        {
                            xAct = padC;
                            yAct += hAct + this.Px(8);
                        }
                        btn.Bounds = new Rectangle(xAct, yAct, bw, hAct);
                        xAct += bw + gapAct;
                    }

                    DatNutDuLieu(_btnDongBoNgay, 138);
                    DatNutDuLieu(_btnTaiBanSaoDuLieu, 206);
                    DatNutDuLieu(_btnXuatNhatKyCsv, 212);
                    DatNutDuLieu(_btnDonBoNhoDem, 152);
                    DatNutDuLieu(_btnXoaToanBoLichSu, 186);

                    _cardDongBoDuLieu.Bounds = new Rectangle(0, yDongBoCard, wNoiDung, yAct + hAct + this.Px(18));

                    int hTab = _cardDongBoDuLieu.Bottom + this.Px(4);
                    _pnlTabBaoMat.Bounds = new Rectangle(0, y, wNoiDung, hTab);
                    hTong = _pnlTabBaoMat.Bottom + this.Px(24);
                }

                _cuon.CapNhatKhungCuon(_noiDungCuon, xNoiDung, wNoiDung, hTong);
            }
            finally
            {
                _dangBoTri = false;
            }
        }

        private sealed class DongThietBi : Panel, HealthClient.UI.INenChoCon
        {
            private readonly SessionInfoPayload _item;
            private readonly bool _laTinCay;
            private readonly FlatButton _btnDx = new();

            public void VeNenChoCon(Graphics g, Rectangle vung) => g.Clear(AppTheme.NenTrang);

            public DongThietBi(SessionInfoPayload item, bool laTinCay, Action onDangXuat)
            {
                _item = item;
                _laTinCay = laTinCay;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                if (!item.LaThietBiNay)
                {
                    _btnDx.Text = "Đăng xuất";
                    _btnDx.Kieu = KieuNut.DoSang;
                    _btnDx.BanKinhBo = 6;
                    _btnDx.Font = AppTheme.ChuNhoDam;
                    _btnDx.Click += (_, _) => onDangXuat();
                    Controls.Add(_btnDx);
                }

                Resize += (_, _) =>
                {
                    if (!item.LaThietBiNay)
                        _btnDx.Bounds = new Rectangle(Width - this.Px(106), (Height - this.Px(32)) / 2, this.Px(96), this.Px(32));
                };
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                using (var pen = new Pen(Color.FromArgb(238, 242, 247), 1f))
                    g.DrawLine(pen, 0, Height - 1, Width, Height - 1);

                int szIc = this.Px(20);
                LucideIcons.Draw(g, LucideIconKind.Monitor,
                    new RectangleF(this.Px(6), (Height - szIc) / 2f, szIc, szIc),
                    _item.LaThietBiNay ? AppTheme.Chinh : AppTheme.ChuPhu, 1.9f);

                int xTxt = this.Px(36);
                int wTen = TextRenderer.MeasureText(_item.TenMay, AppTheme.ChuDam).Width + this.Px(8);
                TextRenderer.DrawText(g, _item.TenMay, AppTheme.ChuDam,
                    new Rectangle(xTxt, this.Px(10), wTen, this.Px(24)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                int xPill = xTxt + wTen + this.Px(4);
                if (_item.LaThietBiNay)
                {
                    var rBadge = new RectangleF(xPill, this.Px(11), this.Px(92), this.Px(22));
                    using var pB = AppTheme.DuongBoGoc(rBadge, this.Px(6));
                    using (var bB = new SolidBrush(Color.FromArgb(220, 252, 231))) g.FillPath(bB, pB);
                    TextRenderer.DrawText(g, "Thiết bị này", AppTheme.ChuNhoDam, Rectangle.Round(rBadge),
                        Color.FromArgb(21, 128, 61), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    xPill += this.Px(98);

                    TextRenderer.DrawText(g, "Đang hoạt động", AppTheme.ChuNhoDam,
                        new Rectangle(Width - this.Px(130), 0, this.Px(120), Height),
                        Color.FromArgb(21, 128, 61), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
                if (_laTinCay)
                {
                    var rTrust = new RectangleF(xPill, this.Px(11), this.Px(68), this.Px(22));
                    using var pT = AppTheme.DuongBoGoc(rTrust, this.Px(6));
                    using (var bT = new SolidBrush(AppTheme.ChipXanh)) g.FillPath(bT, pT);
                    TextRenderer.DrawText(g, "Tin cậy", AppTheme.ChuNhoDam, Rectangle.Round(rTrust),
                        AppTheme.Chinh, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }

                DateTime local = UserProfileHistoryService.ChuanHoaGioDiaPhuong(_item.ThoiGianDangNhap);
                string info = $"{SessionClientService.ChuanHoaOs(_item.HeDieuHanh)} · IP: {_item.DiaChiIP} · Đăng nhập: {local:dd/MM/yyyy HH:mm}";
                TextRenderer.DrawText(g, info, AppTheme.ChuNho,
                    new Rectangle(xTxt, this.Px(36), Math.Max(140, Width - xTxt - this.Px(120)), this.Px(20)),
                    AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class NutMucThoiGian : Control
        {
            private bool _hover;
            private bool _dangChon;

            public int Phut { get; }
            [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
            public bool DangChon { get => _dangChon; set { _dangChon = value; Invalidate(); } }

            public NutMucThoiGian(int phut, string nhan, bool dangChon)
            {
                Phut = phut;
                Text = nhan;
                _dangChon = dangChon;
                Cursor = Cursors.Hand;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                Color bg = _dangChon ? AppTheme.Chinh : (_hover ? AppTheme.NenHover : AppTheme.NenTrang);
                Color bd = _dangChon ? AppTheme.Chinh : AppTheme.VienO;
                Color fg = _dangChon ? Color.White : AppTheme.Chu;

                var r = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);
                using var p = AppTheme.DuongBoGoc(r, this.Px(8));
                using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                using (var pen = new Pen(bd, 1.2f)) g.DrawPath(pen, p);

                TextRenderer.DrawText(g, Text, _dangChon ? AppTheme.ChuDam : AppTheme.ChuThuong,
                    ClientRectangle, fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class NutAmDieuCard : Control, HealthClient.UI.INenChoCon
        {
            private readonly string _ten;
            private readonly string _moTa;
            private readonly FlatButton _btnThu = new();
            private bool _hover;
            private bool _dangChon;

            public string Ma { get; }
            [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
            public bool DangChon
            {
                get => _dangChon;
                set
                {
                    if (_dangChon == value) return;
                    _dangChon = value;
                    Invalidate();
                    _btnThu.Invalidate();
                }
            }

            private Color MauNenHienTai() =>
                _dangChon ? AppTheme.ChipXanh : (_hover ? AppTheme.Nen : AppTheme.NenTrang);

            public void VeNenChoCon(Graphics g, Rectangle vung) => g.Clear(MauNenHienTai());

            public NutAmDieuCard(string ma, string ten, string moTa, bool dangChon, Action onChon, Action onNgheThu)
            {
                Ma = ma;
                _ten = ten;
                _moTa = moTa;
                _dangChon = dangChon;
                Cursor = Cursors.Hand;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                _btnThu.Text = "Nghe thử";
                _btnThu.Kieu = KieuNut.Vien;
                _btnThu.BanKinhBo = 8;
                _btnThu.Font = AppTheme.ChuNhoDam;
                _btnThu.Click += (_, _) => onNgheThu();
                Controls.Add(_btnThu);

                MouseDown += (_, _) => onChon();
                MouseEnter += (_, _) => { _hover = true; Invalidate(); _btnThu.Invalidate(); };
                MouseLeave += (_, _) => { _hover = false; Invalidate(); _btnThu.Invalidate(); };
                Resize += (_, _) => _btnThu.Bounds = new Rectangle(Width - this.Px(106), (Height - this.Px(30)) / 2, this.Px(94), this.Px(30));
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                Color bg = MauNenHienTai();
                Color bd = _dangChon ? AppTheme.Chinh : (_hover ? AppTheme.VienDam : AppTheme.Vien);
                var r = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);
                using (var p = AppTheme.DuongBoGoc(r, this.Px(10)))
                {
                    using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                    using (var pen = new Pen(bd, _dangChon ? 1.5f : 1.1f)) g.DrawPath(pen, p);
                }

                int dDot = this.Px(16);
                int xDot = this.Px(14);
                int yDot = (Height - dDot) / 2;
                using (var penDot = new Pen(_dangChon ? AppTheme.Chinh : AppTheme.VienDam, 1.6f))
                    g.DrawEllipse(penDot, xDot, yDot, dDot, dDot);
                if (_dangChon)
                {
                    using var bDot = new SolidBrush(AppTheme.Chinh);
                    g.FillEllipse(bDot, xDot + this.Px(4), yDot + this.Px(4), dDot - this.Px(8), dDot - this.Px(8));
                }

                int xText = xDot + dDot + this.Px(12);
                int wText = Math.Max(120, _btnThu.Left - xText - this.Px(10));
                TextRenderer.DrawText(g, _ten, AppTheme.ChuDam,
                    new Rectangle(xText, this.Px(8), wText, this.Px(22)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, _moTa, AppTheme.ChuNho,
                    new Rectangle(xText, this.Px(31), wText, this.Px(20)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class NutBangMauCard : Control
        {
            private readonly string _ten;
            private readonly string _moTa;
            private readonly Color _mauMau;
            private bool _hover;
            private bool _dangChon;

            public string Ma { get; }
            [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
            public bool DangChon { get => _dangChon; set { _dangChon = value; Invalidate(); } }

            public NutBangMauCard(string ma, string ten, string moTa, Color mauMau, bool dangChon, Action onChon)
            {
                Ma = ma;
                _ten = ten;
                _moTa = moTa;
                _mauMau = mauMau;
                _dangChon = dangChon;
                Cursor = Cursors.Hand;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                MouseDown += (_, _) => onChon();
                MouseEnter += (_, _) => { _hover = true; Invalidate(); };
                MouseLeave += (_, _) => { _hover = false; Invalidate(); };
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                Color bg = _dangChon ? AppTheme.ChipXanh : (_hover ? AppTheme.Nen : AppTheme.NenTrang);
                Color bd = _dangChon ? AppTheme.Chinh : (_hover ? AppTheme.VienDam : AppTheme.Vien);
                var r = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);
                using (var p = AppTheme.DuongBoGoc(r, this.Px(10)))
                {
                    using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                    using (var pen = new Pen(bd, _dangChon ? 1.6f : 1.1f)) g.DrawPath(pen, p);
                }

                int dSwatch = this.Px(22);
                int xSw = this.Px(12);
                int ySw = (Height - dSwatch) / 2;
                using (var bSw = new SolidBrush(_mauMau))
                    g.FillEllipse(bSw, xSw, ySw, dSwatch, dSwatch);

                int xText = xSw + dSwatch + this.Px(10);
                int wText = Math.Max(40, Width - xText - this.Px(10));
                TextRenderer.DrawText(g, _ten, AppTheme.ChuNhoDam,
                    new Rectangle(xText, this.Px(12), wText, this.Px(20)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, _moTa, AppTheme.ChuNho,
                    new Rectangle(xText, this.Px(34), wText, this.Px(20)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class DongLichSuPhienCaiDat : Panel, HealthClient.UI.INenChoCon
        {
            private readonly LichSuPhienItem _item;

            public void VeNenChoCon(Graphics g, Rectangle vung) => g.Clear(AppTheme.NenTrang);

            public DongLichSuPhienCaiDat(LichSuPhienItem item)
            {
                _item = item;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                using (var pen = new Pen(Color.FromArgb(238, 242, 247), 1f))
                    g.DrawLine(pen, 0, Height - 1, Width, Height - 1);

                bool hoatDong = _item.TrangThai.Contains("hoạt động", StringComparison.OrdinalIgnoreCase);
                (Color bg, Color fg) = hoatDong
                    ? (Color.FromArgb(220, 252, 231), Color.FromArgb(21, 128, 61))
                    : (AppTheme.NenHover, AppTheme.ChuPhu);

                int wBadge = this.Px(124);
                var rB = new RectangleF(Width - this.Px(8) - wBadge, (Height - this.Px(24)) / 2f, wBadge, this.Px(24));
                using (var pB = AppTheme.DuongBoGoc(rB, this.Px(6)))
                using (var bB = new SolidBrush(bg)) g.FillPath(bB, pB);
                TextRenderer.DrawText(g, _item.TrangThai, AppTheme.ChuNhoDam, Rectangle.Round(rB), fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                int szIc = this.Px(18);
                LucideIcons.Draw(g, LucideIconKind.Clock,
                    new RectangleF(this.Px(6), (Height - szIc) / 2f, szIc, szIc),
                    hoatDong ? AppTheme.Chinh : AppTheme.ChuPhu, 1.9f);

                int xTxt = this.Px(34);
                int wText = Math.Max(120, (int)rB.Left - xTxt - this.Px(12));
                TextRenderer.DrawText(g, _item.TenMay, AppTheme.ChuDam,
                    new Rectangle(xTxt, this.Px(9), wText, this.Px(22)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                DateTime local = UserProfileHistoryService.ChuanHoaGioDiaPhuong(_item.ThoiGianDangNhap);
                string sub = $"{_item.HeDieuHanh} · Địa chỉ: {_item.DiaChiIP} · {local:dd/MM/yyyy HH:mm}";
                TextRenderer.DrawText(g, sub, AppTheme.ChuNho,
                    new Rectangle(xTxt, this.Px(33), wText, this.Px(20)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class HopThoaiXoaDuLieuCaNhan : Form
        {
            private readonly OTichVienBo _chkLichSu;
            private readonly OTichVienBo _chkHoSo;
            private readonly OTichVienBo _chkNhac;
            private readonly FlatButton _btnXoa;

            public bool XoaLichSuKhaoSat => _chkLichSu.Checked;
            public bool XoaHoSoSucKhoe => _chkHoSo.Checked;
            public bool XoaNhacVaThongBao => _chkNhac.Checked;

            public HopThoaiXoaDuLieuCaNhan()
            {
                Text = "Xóa dữ liệu cá nhân";
                AutoScaleMode = AutoScaleMode.None;
                FormBorderStyle = FormBorderStyle.None;
                StartPosition = FormStartPosition.CenterParent;
                ShowInTaskbar = false;
                BackColor = AppTheme.NenTrang;
                Font = AppTheme.ChuThuong;
                DoubleBuffered = true;

                int w = this.Px(492);
                int pad = this.Px(26);
                int wIn = w - pad * 2;

                var lblTd = new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuMucLon,
                    ForeColor = AppTheme.TieuDeMau,
                    BackColor = AppTheme.NenTrang,
                    Text = "Xóa dữ liệu cá nhân?",
                    TextAlign = ContentAlignment.MiddleCenter,
                    Bounds = new Rectangle(pad, this.Px(90), wIn, this.Px(32))
                };

                var lblSub = new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuThuong,
                    ForeColor = AppTheme.ChuPhu,
                    BackColor = AppTheme.NenTrang,
                    Text = "Chọn các nhóm dữ liệu bạn muốn xóa khỏi tài khoản và thiết bị:",
                    TextAlign = ContentAlignment.MiddleCenter,
                    Bounds = new Rectangle(pad, lblTd.Bottom + this.Px(4), wIn, this.Px(22))
                };

                Color redAccent = AppTheme.Loi;
                Color redBg = Color.FromArgb(254, 226, 226);

                _chkLichSu = new OTichVienBo("Lịch sử tra cứu & khảo sát nhanh", checkedInitial: true)
                {
                    AccentColor = redAccent,
                    AccentBg = redBg,
                    Font = AppTheme.ChuDam,
                    Bounds = new Rectangle(pad, lblSub.Bottom + this.Px(14), wIn, this.Px(40))
                };
                _chkHoSo = new OTichVienBo("Hồ sơ sức khỏe & liên hệ khẩn cấp (làm trắng)", checkedInitial: false)
                {
                    AccentColor = redAccent,
                    AccentBg = redBg,
                    Font = AppTheme.ChuDam,
                    Bounds = new Rectangle(pad, _chkLichSu.Bottom + this.Px(8), wIn, this.Px(40))
                };
                _chkNhac = new OTichVienBo("Nhắc tái khám & thông báo cá nhân", checkedInitial: false)
                {
                    AccentColor = redAccent,
                    AccentBg = redBg,
                    Font = AppTheme.ChuDam,
                    Bounds = new Rectangle(pad, _chkHoSo.Bottom + this.Px(8), wIn, this.Px(40))
                };

                var pnlNote = new Panel
                {
                    BackColor = Color.FromArgb(248, 250, 252),
                    Bounds = new Rectangle(pad, _chkNhac.Bottom + this.Px(12), wIn, this.Px(44))
                };
                pnlNote.Paint += (_, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using var p = AppTheme.DuongBoGoc(new RectangleF(0.6f, 0.6f, pnlNote.Width - 1.5f, pnlNote.Height - 1.5f), this.Px(8));
                    using (var b = new SolidBrush(Color.FromArgb(248, 250, 252))) e.Graphics.FillPath(b, p);
                    using (var pen = new Pen(AppTheme.Vien, 1f)) e.Graphics.DrawPath(pen, p);
                    TextRenderer.DrawText(
                        e.Graphics,
                        "Tài khoản đăng nhập, họ tên và email vẫn được giữ nguyên; thao tác không thể hoàn tác.",
                        AppTheme.ChuNho,
                        new Rectangle(this.Px(12), this.Px(4), Math.Max(80, pnlNote.Width - this.Px(24)), pnlNote.Height - this.Px(8)),
                        AppTheme.ChuPhu,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                };

                int yBtn = pnlNote.Bottom + this.Px(18);
                int gapBtn = this.Px(12);
                int wBtnHuy = this.Px(148);
                int wBtnXoa = this.Px(198);
                int xStart = (w - (wBtnHuy + gapBtn + wBtnXoa)) / 2;

                var btnHuy = new FlatButton
                {
                    Kieu = KieuNut.Vien,
                    BanKinhBo = 6,
                    Text = "Hủy",
                    Font = AppTheme.ChuDocDam,
                    Bounds = new Rectangle(xStart, yBtn, wBtnHuy, this.Px(42))
                };
                btnHuy.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

                _btnXoa = new FlatButton
                {
                    Kieu = KieuNut.DoSang,
                    BanKinhBo = 6,
                    Text = "Xóa mục đã chọn",
                    Font = AppTheme.ChuDocDam,
                    Bounds = new Rectangle(btnHuy.Right + gapBtn, yBtn, wBtnXoa, this.Px(42))
                };
                _btnXoa.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };

                void CapNhatNut() => _btnXoa.Enabled = _chkLichSu.Checked || _chkHoSo.Checked || _chkNhac.Checked;
                _chkLichSu.CheckedChanged += (_, _) => CapNhatNut();
                _chkHoSo.CheckedChanged += (_, _) => CapNhatNut();
                _chkNhac.CheckedChanged += (_, _) => CapNhatNut();
                CapNhatNut();

                ClientSize = new Size(w, _btnXoa.Bottom + this.Px(24));
                Controls.AddRange(new Control[] { lblTd, lblSub, _chkLichSu, _chkHoSo, _chkNhac, pnlNote, btnHuy, _btnXoa });
                AcceptButton = _btnXoa;
                CancelButton = btnHuy;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                using (var bDai = new SolidBrush(AppTheme.Loi))
                    g.FillRectangle(bDai, 0, 0, Width, this.Px(4));
                using (var pVien = new Pen(AppTheme.VienO, 1.2f))
                    g.DrawRectangle(pVien, 0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

                int dNgoai = this.Px(54);
                int dTrong = this.Px(42);
                float cx = Width / 2f;
                float cy = this.Px(48);
                Color bgNen = Color.FromArgb(254, 226, 226);

                using (var bNgoai = new SolidBrush(Color.FromArgb(145, bgNen)))
                    g.FillEllipse(bNgoai, cx - dNgoai / 2f, cy - dNgoai / 2f, dNgoai, dNgoai);
                using (var bTrong = new SolidBrush(bgNen))
                    g.FillEllipse(bTrong, cx - dTrong / 2f, cy - dTrong / 2f, dTrong, dTrong);
                using (var pVong = new Pen(Color.FromArgb(120, AppTheme.Loi), 1.4f))
                    g.DrawEllipse(pVong, cx - dTrong / 2f, cy - dTrong / 2f, dTrong, dTrong);

                int szIc = this.Px(21);
                LucideIcons.Draw(g, LucideIconKind.Trash2,
                    new RectangleF(cx - szIc / 2f, cy - szIc / 2f, szIc, szIc), AppTheme.Loi, 2.3f);
            }
        }

        private sealed class HopThoaiDonBoNhoDem : Form
        {
            private readonly OTichVienBo _chkTepTam;
            private readonly OTichVienBo _chkThongBaoAn;
            private readonly OTichVienBo _chkCacheDanhMuc;
            private readonly FlatButton _btnDon;

            public bool XoaTepTam => _chkTepTam.Checked;
            public bool DatLaiThongBaoAn => _chkThongBaoAn.Checked;
            public bool LamMoiCacheDanhMuc => _chkCacheDanhMuc.Checked;

            public HopThoaiDonBoNhoDem(string dungLuongText)
            {
                Text = "Dọn bộ nhớ đệm cục bộ";
                AutoScaleMode = AutoScaleMode.None;
                FormBorderStyle = FormBorderStyle.None;
                StartPosition = FormStartPosition.CenterParent;
                ShowInTaskbar = false;
                BackColor = AppTheme.NenTrang;
                Font = AppTheme.ChuThuong;
                DoubleBuffered = true;

                int w = this.Px(524);
                int pad = this.Px(26);
                int wIn = w - pad * 2;

                var lblTd = new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuMucLon,
                    ForeColor = AppTheme.TieuDeMau,
                    BackColor = AppTheme.NenTrang,
                    Text = "Dọn bộ nhớ đệm?",
                    TextAlign = ContentAlignment.MiddleCenter,
                    Bounds = new Rectangle(pad, this.Px(90), wIn, this.Px(32))
                };

                var lblSub = new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuThuong,
                    ForeColor = AppTheme.ChuPhu,
                    BackColor = AppTheme.NenTrang,
                    Text = "Chọn các mục tạm trên máy bạn muốn dọn sạch:",
                    TextAlign = ContentAlignment.MiddleCenter,
                    Bounds = new Rectangle(pad, lblTd.Bottom + this.Px(4), wIn, this.Px(22))
                };

                Color accent = AppTheme.Chinh;
                Color accentBg = AppTheme.ChipXanh;

                _chkTepTam = new OTichVienBo($"Tệp tạm và ảnh xem trước ({dungLuongText})", checkedInitial: true)
                {
                    AccentColor = accent,
                    AccentBg = accentBg,
                    Font = AppTheme.ChuDam,
                    Bounds = new Rectangle(pad, lblSub.Bottom + this.Px(14), wIn, this.Px(42))
                };
                _chkThongBaoAn = new OTichVienBo("Thông báo đã ẩn và trạng thái thanh thông báo", checkedInitial: true)
                {
                    AccentColor = accent,
                    AccentBg = accentBg,
                    Font = AppTheme.ChuDam,
                    Bounds = new Rectangle(pad, _chkTepTam.Bottom + this.Px(8), wIn, this.Px(42))
                };
                _chkCacheDanhMuc = new OTichVienBo("Dữ liệu danh mục tạm trong phiên làm việc", checkedInitial: true)
                {
                    AccentColor = accent,
                    AccentBg = accentBg,
                    Font = AppTheme.ChuDam,
                    Bounds = new Rectangle(pad, _chkThongBaoAn.Bottom + this.Px(8), wIn, this.Px(42))
                };

                var pnlNote = new Panel
                {
                    BackColor = Color.FromArgb(248, 250, 252),
                    Bounds = new Rectangle(pad, _chkCacheDanhMuc.Bottom + this.Px(12), wIn, this.Px(64))
                };
                pnlNote.Paint += (_, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using var p = AppTheme.DuongBoGoc(new RectangleF(0.6f, 0.6f, pnlNote.Width - 1.5f, pnlNote.Height - 1.5f), this.Px(8));
                    using (var b = new SolidBrush(Color.FromArgb(248, 250, 252))) e.Graphics.FillPath(b, p);
                    using (var pen = new Pen(AppTheme.Vien, 1f)) e.Graphics.DrawPath(pen, p);
                    TextRenderer.DrawText(
                        e.Graphics,
                        "Chỉ dọn dữ liệu tạm trên máy này. Tài khoản, mật khẩu, nhật ký thao tác và dữ liệu hệ thống vẫn được giữ nguyên.",
                        AppTheme.ChuNho,
                        new Rectangle(this.Px(12), this.Px(6), Math.Max(80, pnlNote.Width - this.Px(24)), pnlNote.Height - this.Px(12)),
                        AppTheme.ChuPhu,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                };

                int yBtn = pnlNote.Bottom + this.Px(18);
                int gapBtn = this.Px(12);
                int wBtnHuy = this.Px(148);
                int wBtnDon = this.Px(198);
                int xStart = (w - (wBtnHuy + gapBtn + wBtnDon)) / 2;

                var btnHuy = new FlatButton
                {
                    Kieu = KieuNut.Vien,
                    BanKinhBo = 6,
                    Text = "Hủy",
                    Font = AppTheme.ChuDocDam,
                    Bounds = new Rectangle(xStart, yBtn, wBtnHuy, this.Px(42))
                };
                btnHuy.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

                _btnDon = new FlatButton
                {
                    Kieu = KieuNut.Chinh,
                    BanKinhBo = 6,
                    Text = "Dọn mục đã chọn",
                    Font = AppTheme.ChuDocDam,
                    Bounds = new Rectangle(btnHuy.Right + gapBtn, yBtn, wBtnDon, this.Px(42))
                };
                _btnDon.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };

                void CapNhatNut() => _btnDon.Enabled = _chkTepTam.Checked || _chkThongBaoAn.Checked || _chkCacheDanhMuc.Checked;
                _chkTepTam.CheckedChanged += (_, _) => CapNhatNut();
                _chkThongBaoAn.CheckedChanged += (_, _) => CapNhatNut();
                _chkCacheDanhMuc.CheckedChanged += (_, _) => CapNhatNut();
                CapNhatNut();

                ClientSize = new Size(w, _btnDon.Bottom + this.Px(24));
                Controls.AddRange(new Control[] { lblTd, lblSub, _chkTepTam, _chkThongBaoAn, _chkCacheDanhMuc, pnlNote, btnHuy, _btnDon });
                AcceptButton = _btnDon;
                CancelButton = btnHuy;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                using (var bDai = new SolidBrush(AppTheme.Chinh))
                    g.FillRectangle(bDai, 0, 0, Width, this.Px(4));
                using (var pVien = new Pen(AppTheme.VienO, 1.2f))
                    g.DrawRectangle(pVien, 0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

                int dNgoai = this.Px(54);
                int dTrong = this.Px(42);
                float cx = Width / 2f;
                float cy = this.Px(48);
                Color bgNen = AppTheme.ChipXanh;

                using (var bNgoai = new SolidBrush(Color.FromArgb(145, bgNen)))
                    g.FillEllipse(bNgoai, cx - dNgoai / 2f, cy - dNgoai / 2f, dNgoai, dNgoai);
                using (var bTrong = new SolidBrush(bgNen))
                    g.FillEllipse(bTrong, cx - dTrong / 2f, cy - dTrong / 2f, dTrong, dTrong);
                using (var pVong = new Pen(Color.FromArgb(120, AppTheme.Chinh), 1.4f))
                    g.DrawEllipse(pVong, cx - dTrong / 2f, cy - dTrong / 2f, dTrong, dTrong);

                int szIc = this.Px(21);
                LucideIcons.Draw(g, LucideIconKind.Database,
                    new RectangleF(cx - szIc / 2f, cy - szIc / 2f, szIc, szIc), AppTheme.Chinh, 2.2f);
            }
        }
    }
}
