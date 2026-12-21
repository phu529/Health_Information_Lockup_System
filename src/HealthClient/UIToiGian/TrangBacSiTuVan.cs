using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using HealthClient.Network;
using HealthClient.Services;
using HealthShared;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Man 11 & 11b: Bac si & Tu van tham khao (thiet ke toan chieu ngang thoang rong, tach biet ro rang):
    ///  - Tab 0 (Tu van truc tuyen): chi hien thi bac si tu van truc tuyen co ho tro nhan tin & phieu A-F;
    ///    khi chon bac si se mo khung tro chuyen toan man hinh co nut Quay lai danh sach va khung Phieu thu gon/mo rong.
    ///  - Tab 1 (Danh ba tong dai benh vien): chi hien thi so tong dai & link dat kham cong khai cua benh vien that,
    ///    KHONG dat nut nhan tin bi khoa gay roi.
    ///  - ContentAdmin (Vai Bac si): hop thu benh nhan toan chieu ngang + mo hoi thoai & nut gat Ranh/Ban.
    /// </summary>
    internal sealed class TrangBacSiTuVan : UserControl, ITrang, ICoOverlay
    {
        private readonly FrmVo _shell;
        private readonly KhungChucNangTrai _khung;
        private readonly Panel _vungNoiDung;

        private readonly Label _lblTieuDe = new();
        private readonly Label _lblMoTa = new();
        private readonly FlatButton _btnDoiTenBs = new();
        private readonly FlatButton _btnToggleTrangThaiBs = new();
        private readonly TabSwitch _tabsUser = new("Tư vấn trực tuyến", "Danh bạ tổng đài bệnh viện");
        private readonly TabSwitch _tabsBacSi = new("Hộp thư tư vấn", "Bác sĩ chuyên khoa", "Lịch tái khám đã hẹn");

        // Thanh tim kiem + loc chuyen khoa cho che do danh sach
        private readonly OChonTimKiem _oTim = new();
        private readonly FlowLayoutPanel _flpChuyenKhoa = new();
        private readonly List<(PillLocNho Pill, string MaKhoa, bool ChiDanhBa)> _pillsKhoa = new();
        private readonly FlowLayoutPanel _flpKhuVuc = new();
        private readonly List<(PillLocNho Pill, string KhuVuc)> _pillsKhuVuc = new();
        private readonly Panel _bannerDanhBa = new();
        private readonly Panel _bannerLichHomNay = new();
        private readonly FlowLayoutPanel _flpLocLichBs = new();
        private readonly List<(PillLocNho Pill, string Ma)> _pillsLocLichBs = new();
        private readonly Label _lblDemDanhSach = new();

        // Luoi danh sach toan chieu ngang
        private readonly KhungCuonMuot _cuonGrid = new();
        private readonly PanelMuot _noiDungGrid = new();

        // Khung tro chuyen toan chieu ngang
        private readonly TheBoGocPanel _cardChat = new();
        private readonly PanelMuot _pnlHeadChat = new();
        private readonly FlatButton _btnQuayLaiChat = new();
        private readonly FlatButton _btnHienPhieu = new();
        private readonly FlatButton _btnDatLichTaiKham = new();
        private readonly TheBoGocPanel _cardPhieu = new();
        private readonly OTich _chkDinhKemPhieu = new() { Checked = true };
        private readonly FlatButton _btnMoRongPhieu = new();
        private readonly FlatButton _btnBungRongPhieu = new();
        private readonly FlatButton _btnAnPhieu = new();
        private readonly FlatButton _btnMoKhaoSat = new();
        private readonly Panel _pnlCuonPhieu = new();
        private readonly DoanChuThoang _lblTomTatPhieu = new();
        private readonly Panel _bannerBan = new();

        private readonly KhungCuonMuot _cuonChat = new();
        private readonly PanelMuot _noiDungChat = new();
        private readonly Panel _pnlNhapChat = new();
        private readonly ONhapBoGoc _txtTinNhan = new()
        {
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            PlaceholderText = "Nhập câu hỏi hoặc tư vấn tham khảo..."
        };
        private readonly FlatButton _btnGuiTin = new();

        private readonly List<BacSiGoiYItem> _dsBacSi = new();
        private string _khoaDangLoc = string.Empty;
        private string _khuVucDangLoc = string.Empty;
        private int _tabUser; // 0 = Tu van truc tuyen, 1 = Danh ba benh vien
        private int _tabBacSi; // 0 = Hop thu tu van, 1 = Bac si chuyen khoa, 2 = Lich tai kham da hen
        private string _locLichBs = "TatCa";
        private int _soLichHomNayBs;
        private bool _dangMoChat;
        private bool _phieuMoRong;
        private bool _anKhungPhieu;
        private int _selectedDoctorId;
        private int _selectedPatientUserId;
        private string _selectedPatientUsername = string.Empty;
        private int _selectedPatientDoctorId;
        private bool _dangBoTri;
        private int _bacSiIdCuaToi;
        private string _chuyenKhoaBacSiCuaToi = "Đa khoa";
        private bool _laBacSiTong = true;
        private bool _daTaiChuyenKhoaBacSi;

        public IButtonControl? NutMacDinh => null;
        public FormField? OBatDau => null;

        public TrangBacSiTuVan(FrmVo shell, int? doctorIdMacDinh = null, string? benhNhanMacDinh = null)
        {
            _shell = shell;

            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _khung = new KhungChucNangTrai(_shell, MucMenuTrai.BacSiTuVan);
            _vungNoiDung = _khung.NoiDung;

            NapDanhSachBacSi();

            var onlineDoctors = _dsBacSi.Where(b => b.HopLeNhanPhieu).ToList();
            if (!_shell.LaContentAdmin && doctorIdMacDinh.HasValue)
            {
                var found = _dsBacSi.FirstOrDefault(b => b.Id == doctorIdMacDinh.Value);
                if (found != null && found.HopLeNhanPhieu)
                {
                    _selectedDoctorId = found.Id;
                    _tabUser = 0;
                    _dangMoChat = true;
                }
                else if (found != null)
                {
                    _tabUser = 1;
                    _dangMoChat = false;
                    _selectedDoctorId = onlineDoctors.FirstOrDefault()?.Id ?? 0;
                }
            }
            else
            {
                _selectedDoctorId = onlineDoctors.FirstOrDefault()?.Id ?? 0;
            }

            _shell.KhoChatBacSi.DongBoNeuCoThayDoiTuBenNgoai();
            var dsInbox = _shell.KhoChatBacSi.LayHopThuChoBacSi(_shell.TenDangNhapHienTai);
            HoiThoaiBenhNhanItem? matchInbox = null;
            if (_shell.LaContentAdmin && !string.IsNullOrWhiteSpace(benhNhanMacDinh))
            {
                string bnTarget = benhNhanMacDinh.Trim();
                matchInbox = dsInbox.FirstOrDefault(x =>
                    string.Equals(x.TenDangNhap, bnTarget, StringComparison.OrdinalIgnoreCase) &&
                    (!doctorIdMacDinh.HasValue || doctorIdMacDinh.Value <= 0 || x.DoctorId == doctorIdMacDinh.Value))
                    ?? dsInbox.FirstOrDefault(x => string.Equals(x.TenDangNhap, bnTarget, StringComparison.OrdinalIgnoreCase));
            }
            var dauInbox = matchInbox ?? dsInbox.FirstOrDefault();
            _selectedPatientUserId = dauInbox?.UserId ?? 10;
            _selectedPatientUsername = dauInbox?.TenDangNhap ?? string.Empty;
            _selectedPatientDoctorId = dauInbox?.DoctorId ?? 0;
            if (_shell.LaContentAdmin)
            {
                if (matchInbox != null)
                {
                    _tabBacSi = 0;
                    _dangMoChat = true;
                    _phieuMoRong = matchInbox.PhieuKhaoSat != null;
                }
                else
                {
                    _phieuMoRong = true;
                }
            }

            TaoGiaoDien();

            Controls.Add(_khung);
            _shell.KhoChatBacSi.ThayDoi += OnKhoChatThayDoi;
            if (_shell.LaContentAdmin)
                _shell.KhoNhacTaiKham.ThayDoi += OnKhoChatThayDoi;
            _shell.TrangThaiBacSiServerThayDoi += OnTrangThaiBacSiServerThayDoi;
            _shell.CatalogServerThayDoi += OnCatalogServerThayDoi;
            _vungNoiDung.Resize += (_, _) => BoTri();
            _cuonGrid.Resize += (_, _) => BoTriGrid();
            _cuonGrid.CanBoTriLai += () => { if (!IsDisposed && !_dangMoChat) BoTriGrid(); };
            _cuonChat.Resize += (_, _) => BoTriKhungChat();
            _cuonChat.CanBoTriLai += () => { if (!IsDisposed && _dangMoChat) BoTriKhungChat(); };
            if (_shell.LaContentAdmin)
                HandleCreated += (_, _) => { if (!_daTaiChuyenKhoaBacSi) _ = TaiChuyenKhoaBacSiCuaToiAsync(); };

            CapNhatHienThiTheoVaiTro();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _shell.KhoChatBacSi.ThayDoi -= OnKhoChatThayDoi;
                if (_shell.LaContentAdmin)
                    _shell.KhoNhacTaiKham.ThayDoi -= OnKhoChatThayDoi;
                _shell.TrangThaiBacSiServerThayDoi -= OnTrangThaiBacSiServerThayDoi;
                _shell.CatalogServerThayDoi -= OnCatalogServerThayDoi;
            }
            base.Dispose(disposing);
        }

        private static bool LaChuyenKhoaTong(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return true;
            string t = s.Trim();
            return t.Contains("Tư vấn chung", StringComparison.OrdinalIgnoreCase)
                || t.Contains("Đa khoa", StringComparison.OrdinalIgnoreCase)
                || t.Contains("Tổng quát", StringComparison.OrdinalIgnoreCase);
        }

        private static bool LaCungChuyenKhoa(string? a, string? b)
        {
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b))
                return false;
            string ta = a.Trim();
            string tb = b.Trim();
            return ta.Contains(tb, StringComparison.OrdinalIgnoreCase) ||
                   tb.Contains(ta, StringComparison.OrdinalIgnoreCase);
        }

        private bool LaHoiThoaiThuocPhamViBacSi(string? chuyenKhoa)
        {
            if (_laBacSiTong) return LaChuyenKhoaTong(chuyenKhoa);
            if (LaChuyenKhoaTong(chuyenKhoa)) return false;
            return LaCungChuyenKhoa(chuyenKhoa, _chuyenKhoaBacSiCuaToi);
        }

        private async Task TaiChuyenKhoaBacSiCuaToiAsync()
        {
            if (!_shell.LaContentAdmin || _shell.LaCheDoGiaoDienThuan || _shell.CheDoCapture)
                return;
            _daTaiChuyenKhoaBacSi = true;

            var (bacSiId, ck, laTong) = await _shell.SupportAdminService.LayChuyenKhoaBacSiHienTaiAsync();
            if (IsDisposed) return;

            _bacSiIdCuaToi = bacSiId;
            _chuyenKhoaBacSiCuaToi = string.IsNullOrWhiteSpace(ck) ? "Đa khoa" : ck.Trim();
            _laBacSiTong = laTong;

            if (_laBacSiTong)
            {
                _khoaDangLoc = string.Empty;
            }
            else
            {
                _khoaDangLoc = _chuyenKhoaBacSiCuaToi;
                var dau = _shell.KhoChatBacSi.LayHopThuChoBacSi(_shell.TenDangNhapHienTai)
                    .FirstOrDefault(h => LaHoiThoaiThuocPhamViBacSi(h.ChuyenKhoa));
                if (dau != null && (_selectedPatientUserId <= 0 || !LaHoiThoaiThuocPhamViBacSi(LayHoiThoaiDangChonChoBacSi()?.ChuyenKhoa)))
                {
                    _selectedPatientUserId = dau.UserId;
                    _selectedPatientUsername = dau.TenDangNhap;
                    _selectedPatientDoctorId = dau.DoctorId;
                }
            }

            if (IsHandleCreated)
                BeginInvoke(() => { NapDanhSachBacSi(); CapNhatHienThiTheoVaiTro(); });
            else
            {
                NapDanhSachBacSi();
                CapNhatHienThiTheoVaiTro();
            }
        }

        private HoiThoaiBenhNhanItem? LayHoiThoaiDangChonChoBacSi()
        {
            var ds = _shell.KhoChatBacSi.LayHopThuChoBacSi(_shell.TenDangNhapHienTai)
                .Where(h => LaHoiThoaiThuocPhamViBacSi(h.ChuyenKhoa))
                .ToList();
            return ds.FirstOrDefault(x =>
                !string.IsNullOrEmpty(_selectedPatientUsername) &&
                string.Equals(x.TenDangNhap, _selectedPatientUsername, StringComparison.OrdinalIgnoreCase) &&
                (_selectedPatientDoctorId <= 0 || x.DoctorId == _selectedPatientDoctorId))
                ?? ds.FirstOrDefault(x => x.UserId == _selectedPatientUserId)
                ?? ds.FirstOrDefault();
        }

        private void OnKhoChatThayDoi()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(OnKhoChatThayDoi));
                return;
            }
            CapNhatHienThiTheoVaiTro();
        }

        private void OnTrangThaiBacSiServerThayDoi(bool _)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action<bool>(OnTrangThaiBacSiServerThayDoi), _);
                return;
            }
            NapDanhSachBacSi();
            CapNhatNutTrangThaiBs();
            CapNhatHienThiTheoVaiTro();
        }

        private void OnCatalogServerThayDoi()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(OnCatalogServerThayDoi));
                return;
            }
            NapDanhSachBacSi();
            CapNhatNutTrangThaiBs();
            CapNhatHienThiTheoVaiTro();
        }

        public IEnumerable<Control> OverlayHienThi() => _khung.OverlayHienThi();

        internal void ChonCheDoChoCapture(int tabUser, bool moChat, bool moRongPhieu = false)
        {
            _tabUser = Math.Clamp(tabUser, 0, 1);
            _tabsUser.DatChiSoKhongTruot(_tabUser);
            _dangMoChat = moChat && (_shell.LaContentAdmin || _tabUser == 0);
            _phieuMoRong = moRongPhieu || _shell.LaContentAdmin;
            CapNhatHienThiTheoVaiTro();
        }

        private void NapDanhSachBacSi()
        {
            _dsBacSi.Clear();
            _dsBacSi.AddRange(_shell.TraCuuService.LayTatCaBacSi());
            DongBoPillChuyenKhoaDong();
            CapNhatNutTrangThaiBs();
        }

        private void DongBoPillChuyenKhoaDong()
        {
            if (_pillsKhoa.Count == 0) return;
            foreach (var bs in _dsBacSi.Where(x => x.HopLeNhanPhieu && !string.IsNullOrWhiteSpace(x.ChuyenKhoa)))
            {
                string ck = bs.ChuyenKhoa.Trim();
                if (!_pillsKhoa.Any(p =>
                        string.Equals(p.MaKhoa, ck, StringComparison.OrdinalIgnoreCase) ||
                        (!string.IsNullOrEmpty(p.MaKhoa) && ck.Contains(p.MaKhoa, StringComparison.OrdinalIgnoreCase))))
                {
                    var p = new PillLocNho(ck, _khoaDangLoc == ck);
                    string khoaCopy = ck;
                    p.Click += (_, _) =>
                    {
                        _khoaDangLoc = khoaCopy;
                        foreach (var x in _pillsKhoa) x.Pill.DangChon = x.MaKhoa == khoaCopy;
                        DungDanhSachGrid();
                    };
                    _pillsKhoa.Add((p, ck, false));
                    _flpChuyenKhoa.Controls.Add(p);
                }
            }
        }

        private static string ChuaCoDuLieu(string? s) =>
            string.IsNullOrWhiteSpace(s) || string.Equals(s.Trim(), "Không có dữ liệu", StringComparison.OrdinalIgnoreCase)
                ? "Chưa có dữ liệu"
                : s.Trim();

        private void TaoGiaoDien()
        {
            _lblTieuDe.AutoSize = false;
            _lblTieuDe.UseMnemonic = false;
            _lblTieuDe.Text = _shell.LaContentAdmin
                ? "Tư vấn người dùng (Vai Bác sĩ)"
                : "Bác sĩ & Tư vấn tham khảo";
            _lblTieuDe.Font = AppTheme.ChuTieuDeMan;
            _lblTieuDe.ForeColor = AppTheme.TieuDeMau;

            _lblMoTa.AutoSize = false;
            _lblMoTa.UseMnemonic = false;
            _lblMoTa.Text = _shell.LaContentAdmin
                ? "Tiếp nhận phiếu khảo sát nhanh 6 phần A–F và trả lời câu hỏi tham khảo của người dùng."
                : "Tư vấn trực tuyến kèm phiếu khảo sát hoặc tra cứu danh bạ số tổng đài bệnh viện công khai.";
            _lblMoTa.Font = AppTheme.ChuPhuRo;
            _lblMoTa.ForeColor = AppTheme.ChuPhu;

            _btnDoiTenBs.Text = "Đổi tên hiển thị";
            _btnDoiTenBs.Kieu = KieuNut.Vien;
            _btnDoiTenBs.BanKinhBo = 8;
            _btnDoiTenBs.LucideIcon = LucideIconKind.UserCog;
            _btnDoiTenBs.Font = AppTheme.ChuNhoDam;
            _btnDoiTenBs.Visible = _shell.LaContentAdmin;
            _btnDoiTenBs.Click += (_, _) => MoHopThoaiDoiTenBacSi();

            _btnToggleTrangThaiBs.Kieu = KieuNut.Vien;
            _btnToggleTrangThaiBs.BanKinhBo = 8;
            _btnToggleTrangThaiBs.Font = AppTheme.ChuNhoDam;
            _btnToggleTrangThaiBs.Visible = _shell.LaContentAdmin;
            _btnToggleTrangThaiBs.Click += async (_, _) => await DoiTrangThaiBacSiAsync();
            CapNhatNutTrangThaiBs();

            _tabsUser.CanGiuaTheoChu = false;
            _tabsUser.VeDuongKeDay = true;
            _tabsUser.DatChiSoKhongTruot(_tabUser);
            _tabsUser.Visible = !_shell.LaContentAdmin;
            _tabsUser.DuocChon += idx =>
            {
                if (_tabUser == idx && !_dangMoChat) return;
                _tabUser = idx;
                _dangMoChat = false;
                _cuonGrid.HuyCuonMuot();
                _cuonGrid.AutoScrollPosition = Point.Empty;
                _vungNoiDung.SuspendLayout();
                try
                {
                    HieuUngChuyen.KhoaVe(_cuonGrid, CapNhatHienThiTheoVaiTro);
                }
                finally
                {
                    _vungNoiDung.ResumeLayout(true);
                }
            };

            _tabsBacSi.CanGiuaTheoChu = false;
            _tabsBacSi.VeDuongKeDay = true;
            _tabsBacSi.MauNhanTuyChinh = Color.FromArgb(15, 118, 110);
            _tabsBacSi.MauNenTabChonTuyChinh = AppTheme.ChipMint;
            _tabsBacSi.DatChiSoKhongTruot(0);
            _tabsBacSi.Visible = _shell.LaContentAdmin;
            _tabsBacSi.DuocChon += idx =>
            {
                if (_tabBacSi == idx && !_dangMoChat) return;
                _tabBacSi = idx;
                _dangMoChat = false;
                _cuonGrid.HuyCuonMuot();
                _cuonGrid.AutoScrollPosition = Point.Empty;
                _vungNoiDung.SuspendLayout();
                try
                {
                    HieuUngChuyen.KhoaVe(_cuonGrid, CapNhatHienThiTheoVaiTro);
                }
                finally
                {
                    _vungNoiDung.ResumeLayout(true);
                }
            };

            _bannerLichHomNay.BackColor = AppTheme.Nen;
            _bannerLichHomNay.Visible = false;
            _bannerLichHomNay.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(0.6f, 0.6f, _bannerLichHomNay.Width - 1.5f, _bannerLichHomNay.Height - 1.5f);
                using var p = AppTheme.DuongBoGoc(r, this.Px(8));
                using (var b = new SolidBrush(Color.FromArgb(240, 253, 250))) g.FillPath(b, p);
                using (var pen = new Pen(Color.FromArgb(153, 246, 228), 1.15f)) g.DrawPath(pen, p);
                string msg = _soLichHomNayBs > 0
                    ? $"Hôm nay có {_soLichHomNayBs} bệnh nhân đến lịch tái khám cần theo dõi."
                    : "Hôm nay chưa có bệnh nhân nào đến lịch tái khám.";
                TextRenderer.DrawText(g, msg, AppTheme.ChuNhoDam,
                    new Rectangle(this.Px(14), 0, Math.Max(100, _bannerLichHomNay.Width - this.Px(28)), _bannerLichHomNay.Height),
                    Color.FromArgb(15, 118, 110),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };

            _flpLocLichBs.BackColor = AppTheme.Nen;
            _flpLocLichBs.WrapContents = true;
            _flpLocLichBs.Visible = false;
            var boLocLich = new (string Nhan, string Ma)[]
            {
                ("Tất cả", "TatCa"),
                ("Hôm nay", "HomNay"),
                ("Sắp tới", "SapToi"),
                ("Đã xong / Hủy", "DaXong")
            };
            foreach (var (nhan, ma) in boLocLich)
            {
                var p = new PillLocNho(nhan, ma == _locLichBs);
                string maCopy = ma;
                p.Click += (_, _) =>
                {
                    _locLichBs = maCopy;
                    foreach (var x in _pillsLocLichBs) x.Pill.DangChon = x.Ma == maCopy;
                    DungDanhSachGrid();
                };
                _pillsLocLichBs.Add((p, ma));
                _flpLocLichBs.Controls.Add(p);
            }

            _oTim.PlaceholderText = _shell.LaContentAdmin
                ? "Tìm theo tên người dùng hoặc chuyên khoa..."
                : "Tìm bác sĩ, chuyên khoa, bệnh viện hoặc số tổng đài...";
            _oTim.BanKinhBo = 8;
            _oTim.TextChanged += (_, _) => DungDanhSachGrid();

            _flpChuyenKhoa.BackColor = AppTheme.Nen;
            _flpChuyenKhoa.WrapContents = true;
            var khoas = new (string Ma, bool ChiDanhBa)[]
            {
                (string.Empty, false),
                ("Đa khoa", false),
                ("Hô hấp", false),
                ("Tiêu hóa", false),
                ("Tim mạch", false),
                ("Da liễu", false),
                ("Thần kinh – Đột quỵ", false),
                ("Cơ xương khớp", false),
                ("Tư vấn chung", false),
                ("Nhi – Sản", true)
            };
            foreach (var (k, chiDanhBa) in khoas)
            {
                var p = new PillLocNho(string.IsNullOrEmpty(k) ? "Tất cả" : k, k == _khoaDangLoc);
                string khoaCopy = k;
                p.Click += (_, _) =>
                {
                    _khoaDangLoc = khoaCopy;
                    foreach (var x in _pillsKhoa) x.Pill.DangChon = x.MaKhoa == khoaCopy;
                    DungDanhSachGrid();
                };
                _pillsKhoa.Add((p, k, chiDanhBa));
                _flpChuyenKhoa.Controls.Add(p);
            }
            DongBoPillChuyenKhoaDong();

            _flpKhuVuc.BackColor = AppTheme.Nen;
            _flpKhuVuc.WrapContents = false;
            string[] khuVucs = { string.Empty, "Miền Nam", "Miền Trung", "Miền Bắc" };
            foreach (string kv in khuVucs)
            {
                var p = new PillLocNho(string.IsNullOrEmpty(kv) ? "Toàn quốc" : kv, kv == _khuVucDangLoc, padNgangPx: 20);
                string kvCopy = kv;
                p.Click += (_, _) =>
                {
                    _khuVucDangLoc = kvCopy;
                    foreach (var x in _pillsKhuVuc) x.Pill.DangChon = x.KhuVuc == kvCopy;
                    DungDanhSachGrid();
                };
                _pillsKhuVuc.Add((p, kv));
                _flpKhuVuc.Controls.Add(p);
            }

            _bannerDanhBa.BackColor = AppTheme.Nen;
            _bannerDanhBa.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(0.6f, 0.6f, _bannerDanhBa.Width - 1.5f, _bannerDanhBa.Height - 1.5f);
                using var p = AppTheme.DuongBoGoc(r, this.Px(8));
                using (var b = new SolidBrush(AppTheme.ChipXanh)) g.FillPath(b, p);
                using (var pen = new Pen(Color.FromArgb(191, 219, 254), 1.1f)) g.DrawPath(pen, p);
                TextRenderer.DrawText(g,
                    "Tổng hợp bệnh viện uy tín toàn quốc (trọng tâm TP.HCM, Miền Bắc, Miền Trung) — bấm \"Mở trang bệnh viện\" để xem trang chính thức.",
                    AppTheme.ChuNhoDam,
                    new Rectangle(this.Px(14), 0, Math.Max(100, _bannerDanhBa.Width - this.Px(28)), _bannerDanhBa.Height),
                    AppTheme.Chinh, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };

            _lblDemDanhSach.AutoSize = false;
            _lblDemDanhSach.UseMnemonic = false;
            _lblDemDanhSach.Font = AppTheme.ChuNho;
            _lblDemDanhSach.ForeColor = AppTheme.ChuPhu;
            _lblDemDanhSach.BackColor = AppTheme.Nen;

            _cuonGrid.BackColor = AppTheme.Nen;
            _noiDungGrid.BackColor = AppTheme.Nen;
            _cuonGrid.Controls.Add(_noiDungGrid);

            // Khung chat toan chieu ngang
            _cardChat.BackColor = AppTheme.NenTrang;
            _cardChat.BanKinh = 12;

            _pnlHeadChat.BackColor = AppTheme.NenTrang;
            _pnlHeadChat.Paint += (_, e) => VeHeaderChat(e.Graphics);
            _pnlHeadChat.Resize += (_, _) => _pnlHeadChat.Invalidate();

            _btnQuayLaiChat.Text = _shell.LaContentAdmin ? "Quay lại hộp thư" : "Quay lại danh sách";
            _btnQuayLaiChat.Kieu = KieuNut.Vien;
            _btnQuayLaiChat.BanKinhBo = 8;
            _btnQuayLaiChat.LucideIcon = LucideIconKind.ArrowLeft;
            _btnQuayLaiChat.Font = AppTheme.ChuNhoDam;
            _btnQuayLaiChat.Click += (_, _) =>
            {
                _dangMoChat = false;
                CapNhatHienThiTheoVaiTro();
            };
            _pnlHeadChat.Controls.Add(_btnQuayLaiChat);

            _btnHienPhieu.Text = "Hiện khảo sát";
            _btnHienPhieu.Kieu = KieuNut.Vien;
            _btnHienPhieu.BanKinhBo = 8;
            _btnHienPhieu.Font = AppTheme.ChuNhoDam;
            _btnHienPhieu.Visible = false;
            _btnHienPhieu.Click += (_, _) =>
            {
                _anKhungPhieu = false;
                CapNhatPhieuTomTat();
                BoTriKhungChatWrapper();
                _pnlHeadChat.Invalidate();
            };
            _pnlHeadChat.Controls.Add(_btnHienPhieu);

            _btnDatLichTaiKham.Text = "Đặt lịch nhắc tái khám";
            _btnDatLichTaiKham.Kieu = KieuNut.Chinh;
            _btnDatLichTaiKham.MauNenTuyChinh = Color.FromArgb(15, 118, 110);
            _btnDatLichTaiKham.MauNenHoverTuyChinh = Color.FromArgb(17, 94, 89);
            _btnDatLichTaiKham.BanKinhBo = 8;
            _btnDatLichTaiKham.LucideIcon = LucideIconKind.Calendar;
            _btnDatLichTaiKham.Font = AppTheme.ChuNhoDam;
            _btnDatLichTaiKham.Visible = _shell.LaContentAdmin;
            _btnDatLichTaiKham.Click += (_, _) => _ = MoHopThoaiDatLichTuChatAsync();
            _pnlHeadChat.Controls.Add(_btnDatLichTaiKham);

            _cardPhieu.BackColor = Color.FromArgb(240, 253, 250);
            _cardPhieu.MauNen = Color.FromArgb(240, 253, 250);
            _cardPhieu.MauVien = Color.FromArgb(153, 246, 228);
            _cardPhieu.BanKinh = 10;
            _cardPhieu.Paint += (_, e) =>
            {
                if (_chkDinhKemPhieu.Visible) return;
                TextRenderer.DrawText(e.Graphics, "Phiếu khảo sát nhanh đính kèm (6 phần A–F)", AppTheme.ChuDam,
                    new Rectangle(this.Px(12), this.Px(8), Math.Max(140, _cardPhieu.Width - this.Px(260)), this.Px(26)),
                    AppTheme.PhuDam, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };

            _chkDinhKemPhieu.Text = "Đính kèm phiếu khảo sát nhanh (6 phần A–F)";
            _chkDinhKemPhieu.Font = AppTheme.ChuDam;
            _chkDinhKemPhieu.ForeColor = AppTheme.PhuDam;
            _chkDinhKemPhieu.BackColor = _cardPhieu.MauNen;
            _chkDinhKemPhieu.CheckedChanged += (_, _) => CapNhatPhieuTomTat();

            _btnMoRongPhieu.Text = "Xem chi tiết phiếu";
            _btnMoRongPhieu.Kieu = KieuNut.Vien;
            _btnMoRongPhieu.BanKinhBo = 6;
            _btnMoRongPhieu.Font = AppTheme.ChuNhoDam;
            _btnMoRongPhieu.Click += (_, _) =>
            {
                _phieuMoRong = !_phieuMoRong;
                CapNhatPhieuTomTat();
                BoTriKhungChatWrapper();
            };

            _btnBungRongPhieu.Text = "Bung rộng ↗";
            _btnBungRongPhieu.Kieu = KieuNut.Vien;
            _btnBungRongPhieu.BanKinhBo = 6;
            _btnBungRongPhieu.Font = AppTheme.ChuNhoDam;
            _btnBungRongPhieu.Click += (_, _) => MoHopThoaiXemPhieuDayDu();

            _btnAnPhieu.Text = "Ẩn khung";
            _btnAnPhieu.Kieu = KieuNut.Vien;
            _btnAnPhieu.BanKinhBo = 6;
            _btnAnPhieu.Font = AppTheme.ChuNhoDam;
            _btnAnPhieu.Click += (_, _) =>
            {
                _anKhungPhieu = true;
                CapNhatPhieuTomTat();
                BoTriKhungChatWrapper();
                _pnlHeadChat.Invalidate();
            };

            _btnMoKhaoSat.Text = "Mở Khảo sát nhanh";
            _btnMoKhaoSat.Kieu = KieuNut.Vien;
            _btnMoKhaoSat.BanKinhBo = 6;
            _btnMoKhaoSat.Font = AppTheme.ChuNhoDam;
            _btnMoKhaoSat.Click += (_, _) => _shell.MoTrangKhaoSatNhanh();

            _pnlCuonPhieu.BackColor = _cardPhieu.MauNen;
            _pnlCuonPhieu.AutoScroll = true;
            _pnlCuonPhieu.HorizontalScroll.Enabled = false;
            _pnlCuonPhieu.HorizontalScroll.Visible = false;
            _pnlCuonPhieu.Visible = false;

            _lblTomTatPhieu.Font = AppTheme.ChuNho;
            _lblTomTatPhieu.ForeColor = AppTheme.Chu;
            _lblTomTatPhieu.BackColor = _cardPhieu.MauNen;
            _lblTomTatPhieu.GianDongPx = this.Px(4);
            _lblTomTatPhieu.GianDoanPx = this.Px(2);

            _pnlCuonPhieu.Controls.Add(_lblTomTatPhieu);
            _cardPhieu.Controls.AddRange(new Control[]
            {
                _chkDinhKemPhieu, _btnBungRongPhieu, _btnMoRongPhieu, _btnMoKhaoSat, _btnAnPhieu, _pnlCuonPhieu
            });

            _bannerBan.BackColor = AppTheme.DemoNen;
            _bannerBan.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(0.6f, 0.6f, _bannerBan.Width - 1.5f, _bannerBan.Height - 1.5f);
                using var p = AppTheme.DuongBoGoc(r, this.Px(8));
                using (var b = new SolidBrush(AppTheme.DemoNen)) g.FillPath(b, p);
                using (var pen = new Pen(AppTheme.DemoVien, 1f)) g.DrawPath(pen, p);
                TextRenderer.DrawText(g, "Bác sĩ hiện đang bận — vui lòng nhắn lại sau hoặc chọn Bác sĩ tư vấn chung đang Rảnh.",
                    AppTheme.ChuNhoDam, new Rectangle(this.Px(12), 0, Math.Max(60, _bannerBan.Width - this.Px(24)), _bannerBan.Height),
                    AppTheme.DemoChu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };

            _cuonChat.BackColor = AppTheme.NenTrang;
            _noiDungChat.BackColor = AppTheme.NenTrang;
            _cuonChat.Controls.Add(_noiDungChat);

            _pnlNhapChat.BackColor = AppTheme.NenTrang;
            _pnlNhapChat.Paint += (_, e) =>
            {
                using var pen = new Pen(AppTheme.Vien, 1f);
                e.Graphics.DrawLine(pen, 0, 0, _pnlNhapChat.Width, 0);
            };

            _txtTinNhan.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter && !e.Shift && !e.Control)
                {
                    e.SuppressKeyPress = true;
                    e.Handled = true;
                    _ = GuiTinNhanAsync();
                }
            };

            _btnGuiTin.Text = "Gửi tin nhắn";
            _btnGuiTin.Kieu = KieuNut.Chinh;
            _btnGuiTin.BanKinhBo = 8;
            _btnGuiTin.LucideIcon = LucideIconKind.Send;
            _btnGuiTin.Font = AppTheme.ChuNhoDam;
            _btnGuiTin.Click += async (_, _) => await GuiTinNhanAsync();

            _pnlNhapChat.Controls.AddRange(new Control[] { _txtTinNhan, _btnGuiTin });
            _cardChat.Controls.AddRange(new Control[]
            {
                _pnlHeadChat, _cardPhieu, _bannerBan, _cuonChat, _pnlNhapChat
            });

            _vungNoiDung.Controls.AddRange(new Control[]
            {
                _lblTieuDe, _lblMoTa, _btnDoiTenBs, _btnToggleTrangThaiBs, _tabsUser, _tabsBacSi,
                _oTim, _flpChuyenKhoa, _flpKhuVuc, _bannerDanhBa, _bannerLichHomNay, _flpLocLichBs, _lblDemDanhSach,
                _cuonGrid, _cardChat
            });
        }

        private string LayTenBacSiTheoHoiThoai(string? chuyenKhoa)
        {
            string? custom = CauHinhCucBo.DocTenHienThiBacSi(_shell.TenDangNhapHienTai)?.Trim();
            string tenKhoa = _laBacSiTong
                ? "Tư vấn chung"
                : (!string.IsNullOrWhiteSpace(chuyenKhoa) ? chuyenKhoa.Trim() : _chuyenKhoaBacSiCuaToi);

            if (!string.IsNullOrWhiteSpace(custom))
            {
                return custom.Contains(tenKhoa, StringComparison.OrdinalIgnoreCase)
                    ? custom
                    : $"{custom} · {tenKhoa}";
            }

            if (_laBacSiTong)
                return "Bác sĩ tổng · Tư vấn chung";

            string hoTen = (_shell.HoTenHienTai ?? string.Empty).Trim();
            bool tenChung = string.IsNullOrWhiteSpace(hoTen)
                || hoTen.Contains("Quản trị", StringComparison.OrdinalIgnoreCase)
                || hoTen.Contains("Content", StringComparison.OrdinalIgnoreCase)
                || hoTen.Contains("Admin", StringComparison.OrdinalIgnoreCase)
                || hoTen.Contains("Hệ thống", StringComparison.OrdinalIgnoreCase);

            return tenChung ? $"Bác sĩ {tenKhoa}" : $"{hoTen} · {tenKhoa}";
        }

        private void MoHopThoaiDoiTenBacSi()
        {
            string? hienTai = CauHinhCucBo.DocTenHienThiBacSi(_shell.TenDangNhapHienTai);
            using var dlg = new HopThoaiDoiTenBacSi(hienTai);
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

            CauHinhCucBo.LuuTenHienThiBacSi(_shell.TenDangNhapHienTai, dlg.TenHienThiMoi);
            string thongBao = string.IsNullOrWhiteSpace(dlg.TenHienThiMoi)
                ? "Hệ thống sẽ tự hiển thị tên theo từng chuyên khoa (ví dụ: Bác sĩ Tim mạch) khi trả lời."
                : $"Tên hiển thị khi trả lời tư vấn và đặt lịch đã đổi thành \"{dlg.TenHienThiMoi}\".";
            HopThoaiThongBao.HienThanhCong(FindForm(), "Đã cập nhật tên hiển thị", thongBao);
        }

        private BacSiGoiYItem? TimTheBacSiCuaToi(IEnumerable<BacSiGoiYItem> nguon)
        {
            var dsHeThong = nguon.Where(b => b.LaBacSiAoHeThong).ToList();
            if (_bacSiIdCuaToi > 0)
            {
                var exact = dsHeThong.FirstOrDefault(b => b.Id == _bacSiIdCuaToi);
                if (exact != null) return exact;
            }
            if (_laBacSiTong)
                return dsHeThong.FirstOrDefault(b => LaChuyenKhoaTong(b.ChuyenKhoa));

            return dsHeThong.FirstOrDefault(b => LaCungChuyenKhoa(b.ChuyenKhoa, _chuyenKhoaBacSiCuaToi));
        }

        private void CapNhatNutTrangThaiBs()
        {
            var nguon = _dsBacSi.Count > 0
                ? (IEnumerable<BacSiGoiYItem>)_dsBacSi
                : _shell.TraCuuService.LayTatCaBacSi();
            var theCuaToi = TimTheBacSiCuaToi(nguon);
            bool ranh = theCuaToi?.DangRanh ?? _shell.KhoChatBacSi.TrangThaiBacSiCuaToiRanh;
            _shell.KhoChatBacSi.TrangThaiBacSiCuaToiRanh = ranh;

            string nhan = _laBacSiTong ? "Bác sĩ tổng" : "Trạng thái của tôi";
            _btnToggleTrangThaiBs.Text = ranh ? $"● {nhan}: Rảnh" : $"● {nhan}: Bận";
            _btnToggleTrangThaiBs.MauChuTuyChinh = ranh ? Color.FromArgb(21, 128, 61) : AppTheme.CamDam;
        }

        private async Task DoiTrangThaiBacSiAsync()
        {
            var nguon = _dsBacSi.Count > 0
                ? (IEnumerable<BacSiGoiYItem>)_dsBacSi
                : _shell.TraCuuService.LayTatCaBacSi();
            var theCuaToi = TimTheBacSiCuaToi(nguon);
            bool ranhHienTai = theCuaToi?.DangRanh ?? _shell.KhoChatBacSi.TrangThaiBacSiCuaToiRanh;
            bool moi = !ranhHienTai;
            int targetDocId = _bacSiIdCuaToi > 0 ? _bacSiIdCuaToi : (theCuaToi?.Id ?? 0);

            var (ok, msg) = await _shell.SupportAdminService.CapNhatTrangThaiBacSiAsync(moi, _shell.CheDoCapture, targetDocId);
            if (IsDisposed) return;
            if (!ok)
            {
                HopThoaiThongBao.HienCanhBao(FindForm(), "Chưa cập nhật được trạng thái", msg);
                return;
            }

            if (targetDocId > 0)
                _shell.TraCuuService.CapNhatTrangThaiBacSiHeThong(moi, targetDocId);
            _shell.KhoChatBacSi.TrangThaiBacSiCuaToiRanh = moi;
            NapDanhSachBacSi();
            CapNhatHienThiTheoVaiTro();
        }

        private async Task DoiTrangThaiMotBacSiAsync(BacSiGoiYItem bs)
        {
            bool moi = !bs.DangRanh;
            var (ok, msg) = await _shell.SupportAdminService.CapNhatTrangThaiBacSiAsync(moi, _shell.CheDoCapture, bs.Id);
            if (IsDisposed) return;
            if (!ok)
            {
                HopThoaiThongBao.HienCanhBao(FindForm(), "Chưa cập nhật được trạng thái bác sĩ", msg);
                return;
            }

            _shell.TraCuuService.CapNhatTrangThaiBacSiHeThong(moi, bs.Id);
            var theCuaToi = TimTheBacSiCuaToi(_shell.TraCuuService.LayTatCaBacSi());
            if (theCuaToi != null)
                _shell.KhoChatBacSi.TrangThaiBacSiCuaToiRanh = theCuaToi.DangRanh;
            BeginInvoke(new Action(() =>
            {
                if (IsDisposed) return;
                NapDanhSachBacSi();
                CapNhatHienThiTheoVaiTro();
            }));
        }

        private void CapNhatHienThiTheoVaiTro()
        {
            bool laAdmin = _shell.LaContentAdmin;
            _tabsUser.Visible = !laAdmin;
            _tabsBacSi.Visible = laAdmin && !_dangMoChat;
            _oTim.Visible = !_dangMoChat;
            _oTim.PlaceholderText = laAdmin
                ? (_tabBacSi == 2
                    ? "Tìm theo tên bệnh nhân, tài khoản, nội dung hẹn..."
                    : (_tabBacSi == 1
                        ? "Tìm bác sĩ chuyên khoa, bệnh viện..."
                        : "Tìm theo tên người dùng hoặc chuyên khoa..."))
                : "Tìm bác sĩ, chuyên khoa, bệnh viện hoặc số tổng đài...";
            _flpChuyenKhoa.Visible = !_dangMoChat && (!laAdmin || _tabBacSi == 0 || _tabBacSi == 1);
            _flpKhuVuc.Visible = !laAdmin && !_dangMoChat && _tabUser == 1;
            _bannerDanhBa.Visible = false;
            _bannerLichHomNay.Visible = laAdmin && !_dangMoChat && _tabBacSi == 2;
            _flpLocLichBs.Visible = laAdmin && !_dangMoChat && _tabBacSi == 2;
            _lblDemDanhSach.Visible = !_dangMoChat && (_shell.LaContentAdmin || _tabUser == 0);
            _cuonGrid.Visible = !_dangMoChat;
            _cardChat.Visible = _dangMoChat;
            _btnDatLichTaiKham.Visible = laAdmin && _dangMoChat;
            _btnHienPhieu.Visible = _dangMoChat && _anKhungPhieu;

            if ((laAdmin || _tabUser == 0) && _khoaDangLoc == "Nhi – Sản")
                _khoaDangLoc = string.Empty;

            bool gioiHanKhoaBacSi = laAdmin && _tabBacSi == 0 && !_laBacSiTong;
            if (gioiHanKhoaBacSi && !string.IsNullOrEmpty(_khoaDangLoc) &&
                !string.Equals(_khoaDangLoc, "Tư vấn chung", StringComparison.OrdinalIgnoreCase) &&
                !LaCungChuyenKhoa(_khoaDangLoc, _chuyenKhoaBacSiCuaToi))
            {
                _khoaDangLoc = _chuyenKhoaBacSiCuaToi;
            }

            foreach (var (pill, maKhoa, chiDanhBa) in _pillsKhoa)
            {
                bool choPhep = !chiDanhBa || (!laAdmin && _tabUser == 1);
                if (choPhep && string.Equals(maKhoa, "Tư vấn chung", StringComparison.OrdinalIgnoreCase))
                    choPhep = (laAdmin && _tabBacSi == 0) || (!laAdmin && _tabUser == 0);
                if (choPhep && gioiHanKhoaBacSi)
                {
                    choPhep = string.IsNullOrEmpty(maKhoa)
                        || string.Equals(maKhoa, "Tư vấn chung", StringComparison.OrdinalIgnoreCase)
                        || LaCungChuyenKhoa(maKhoa, _chuyenKhoaBacSiCuaToi);
                }
                pill.Visible = choPhep;
                pill.DangChon = string.Equals(maKhoa, _khoaDangLoc, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrEmpty(maKhoa) && !string.IsNullOrEmpty(_khoaDangLoc) && LaCungChuyenKhoa(maKhoa, _khoaDangLoc));
            }

            if (_dangMoChat)
            {
                CapNhatKhungChat();
            }
            else
            {
                DungDanhSachGrid();
            }

            BoTri();
        }

        private void DungDanhSachGrid()
        {
            _noiDungGrid.SuspendLayout();
            try
            {
                foreach (Control old in _noiDungGrid.Controls) old.Dispose();
                _noiDungGrid.Controls.Clear();

                string q = _oTim.Text.Trim();
                if (_shell.LaContentAdmin && _tabBacSi == 2)
                {
                    var allLich = _shell.KhoNhacTaiKham.LayDoBacSiDat(_shell.TenDangNhapHienTai);
                    _soLichHomNayBs = allLich.Count(x =>
                        x.ThoiGian.Date == DateTime.Today &&
                        !x.DaHoanThanh &&
                        !string.Equals(x.TrangThai, "DaKham", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(x.TrangThai, "DaHuy", StringComparison.OrdinalIgnoreCase));
                    _bannerLichHomNay.Invalidate();

                    IEnumerable<LichNhacTaiKhamItem> qLich = allLich;
                    if (_locLichBs == "HomNay")
                    {
                        qLich = qLich.Where(x =>
                            x.ThoiGian.Date == DateTime.Today &&
                            !x.DaHoanThanh &&
                            !string.Equals(x.TrangThai, "DaKham", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(x.TrangThai, "DaHuy", StringComparison.OrdinalIgnoreCase));
                    }
                    else if (_locLichBs == "SapToi")
                    {
                        qLich = qLich.Where(x =>
                            !x.DaHoanThanh &&
                            !string.Equals(x.TrangThai, "DaKham", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(x.TrangThai, "DaHuy", StringComparison.OrdinalIgnoreCase));
                    }
                    else if (_locLichBs == "DaXong")
                    {
                        qLich = qLich.Where(x =>
                            x.DaHoanThanh ||
                            string.Equals(x.TrangThai, "DaKham", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(x.TrangThai, "DaHuy", StringComparison.OrdinalIgnoreCase));
                    }

                    if (!string.IsNullOrEmpty(q))
                    {
                        qLich = qLich.Where(x =>
                            x.HoTenUser.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                            x.UserTenDangNhap.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                            x.TieuDe.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                            x.DiaDiem.Contains(q, StringComparison.OrdinalIgnoreCase));
                    }

                    var dsLich = qLich.ToList();
                    _lblDemDanhSach.Text = $"Hiển thị {dsLich.Count} / {allLich.Count} lịch tái khám do bạn đặt cho bệnh nhân";

                    if (dsLich.Count == 0)
                    {
                        _noiDungGrid.Controls.Add(TaoCardTrong(
                            "Chưa có lịch tái khám phù hợp",
                            allLich.Count == 0
                                ? "Mở hội thoại tư vấn 1-1 với bệnh nhân rồi bấm \"Đặt lịch nhắc tái khám\" để tạo lịch hẹn."
                                : "Thử đổi bộ lọc trạng thái hoặc xóa từ khóa tìm kiếm."));
                    }
                    else
                    {
                        foreach (var item in dsLich)
                        {
                            var cur = item;
                            _noiDungGrid.Controls.Add(new TheLichTaiKhamBacSiCard(
                                cur,
                                onDoiGio: async () =>
                                {
                                    string tenBn = string.IsNullOrWhiteSpace(cur.HoTenUser) ? cur.UserTenDangNhap : cur.HoTenUser;
                                    using var dlg = new HopThoaiDatLichTaiKhamBacSi(tenBn, cur.UserTenDangNhap, cur);
                                    if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                                    {
                                        bool ketNoiServer = !_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture;
                                        if (ketNoiServer)
                                        {
                                            var (ok, khongHoTro, msg) = await _shell.SupportAdminService.CapNhatLichNhacServerAsync(
                                                cur.Id, cur.UserTenDangNhap, dlg.ThoiGianChon, dlg.TieuDeChon, dlg.DiaDiemChon);
                                            if (IsDisposed) return;
                                            if (!ok)
                                            {
                                                if (khongHoTro)
                                                {
                                                    HopThoaiThongBao.HienThongTin(FindForm(), "Chức năng đang hoàn thiện",
                                                        msg, LucideIconKind.Info, "Đã hiểu");
                                                }
                                                else
                                                {
                                                    HopThoaiThongBao.HienCanhBao(FindForm(), "Không cập nhật được lịch hẹn", msg);
                                                }
                                                return;
                                            }
                                        }
                                        _shell.KhoNhacTaiKham.CapNhatGioHen(
                                            cur.Id,
                                            dlg.ThoiGianChon,
                                            dlg.TieuDeChon,
                                            dlg.DiaDiemChon);
                                        string tenBs = string.IsNullOrWhiteSpace(cur.TenBacSi)
                                            ? LayTenBacSiTheoHoiThoai(null)
                                            : cur.TenBacSi;
                                        string diaDiemMoi = string.IsNullOrWhiteSpace(dlg.DiaDiemChon) ? "Theo lịch hẹn phòng khám" : dlg.DiaDiemChon;
                                        if (!ketNoiServer)
                                        {
                                            _shell.KhoThongBaoCaNhan.Them(
                                                cur.UserTenDangNhap,
                                                LoaiThongBaoCaNhan.LichNhacMoi,
                                                $"Bác sĩ đổi giờ tái khám: {dlg.TieuDeChon}",
                                                $"Bác sĩ phụ trách: {tenBs}\nThời gian hẹn mới: {dlg.ThoiGianChon:dd/MM/yyyy HH:mm}\nĐịa điểm: {diaDiemMoi}",
                                                tenBacSi: tenBs,
                                                thoiGian: DateTime.Now,
                                                reminderId: cur.Id);
                                        }
                                    }
                                },
                                onHuyLich: async () =>
                                {
                                    bool ketNoiServer = !_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture;
                                    if (ketNoiServer)
                                    {
                                        var (ok, khongHoTro, msg) = await _shell.SupportAdminService.HuyLichNhacServerAsync(cur.Id, cur.UserTenDangNhap);
                                        if (IsDisposed) return;
                                        if (!ok)
                                        {
                                            if (khongHoTro)
                                            {
                                                HopThoaiThongBao.HienThongTin(FindForm(), "Chức năng đang hoàn thiện",
                                                    msg, LucideIconKind.Info, "Đã hiểu");
                                            }
                                            else
                                            {
                                                HopThoaiThongBao.HienCanhBao(FindForm(), "Không hủy được lịch hẹn", msg);
                                            }
                                            return;
                                        }
                                    }
                                    _shell.KhoNhacTaiKham.HuyLich(cur.Id);
                                    string tenBs = string.IsNullOrWhiteSpace(cur.TenBacSi)
                                        ? LayTenBacSiTheoHoiThoai(null)
                                        : cur.TenBacSi;
                                    if (!ketNoiServer)
                                    {
                                        _shell.KhoThongBaoCaNhan.Them(
                                            cur.UserTenDangNhap,
                                            LoaiThongBaoCaNhan.LichNhacMoi,
                                            $"Bác sĩ đã hủy lịch tái khám: {cur.TieuDe}",
                                            $"Bác sĩ phụ trách: {tenBs}\nLịch hẹn lúc {cur.ThoiGian:dd/MM/yyyy HH:mm} đã được hủy.",
                                            tenBacSi: tenBs,
                                            thoiGian: DateTime.Now,
                                            reminderId: cur.Id);
                                    }
                                }));
                        }
                    }
                }
                else if (_shell.LaContentAdmin && _tabBacSi == 1)
                {
                    var dsBsKhoa = _dsBacSi.Where(bs =>
                        bs.HopLeNhanPhieu &&
                        (string.IsNullOrEmpty(_khoaDangLoc) || bs.ChuyenKhoa.Contains(_khoaDangLoc, StringComparison.OrdinalIgnoreCase)) &&
                        (string.IsNullOrEmpty(q) ||
                         bs.HoTen.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                         bs.ChuyenKhoa.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                         bs.NoiCongTac.Contains(q, StringComparison.OrdinalIgnoreCase)))
                        .ToList();

                    _lblDemDanhSach.Text = $"Hiển thị {dsBsKhoa.Count} bác sĩ chuyên khoa đang tiếp nhận tư vấn trực tuyến";
                    if (dsBsKhoa.Count == 0)
                    {
                        _noiDungGrid.Controls.Add(TaoCardTrong(
                            "Không tìm thấy bác sĩ chuyên khoa phù hợp",
                            "Thử xóa từ khóa tìm kiếm hoặc chọn thẻ chuyên khoa \"Tất cả\"."));
                    }
                    else
                    {
                        foreach (var bs in dsBsKhoa)
                        {
                            var bsCopy = bs;
                            _noiDungGrid.Controls.Add(new TheBacSiTuVanCard(
                                bsCopy,
                                onCopy: () =>
                                {
                                    if (string.IsNullOrWhiteSpace(bsCopy.SoDienThoaiCongKhai))
                                    {
                                        HopThoaiThongBao.HienThongTin(FindForm(), "Chưa có số điện thoại công khai",
                                            $"{bsCopy.HoTen} hiện chỉ tiếp nhận tư vấn trực tuyến qua ứng dụng.");
                                        return;
                                    }
                                    Clipboard.SetText(bsCopy.SoDienThoaiCongKhai);
                                    HopThoaiThongBao.HienSaoChepThanhCong(FindForm(), "Đã sao chép số liên hệ",
                                        $"Số tư vấn của {bsCopy.HoTen}: {bsCopy.SoDienThoaiCongKhai}");
                                },
                                onChat: () =>
                                {
                                    if (!LaHoiThoaiThuocPhamViBacSi(bsCopy.ChuyenKhoa))
                                    {
                                        HopThoaiThongBao.HienThongTin(
                                            FindForm(),
                                            "Phân quyền chuyên khoa",
                                            "Hội thoại chuyên khoa này được phân quyền riêng cho bác sĩ phụ trách chuyên khoa đó.");
                                        return;
                                    }

                                    var dsHopThu = _shell.KhoChatBacSi.LayHopThuChoBacSi(_shell.TenDangNhapHienTai);
                                    var match = dsHopThu.FirstOrDefault(h => h.DoctorId == bsCopy.Id)
                                             ?? dsHopThu.FirstOrDefault(h =>
                                                    !string.IsNullOrWhiteSpace(bsCopy.ChuyenKhoa) &&
                                                    string.Equals(h.ChuyenKhoa, bsCopy.ChuyenKhoa, StringComparison.OrdinalIgnoreCase));
                                    if (match != null)
                                    {
                                        _selectedPatientUserId = match.UserId;
                                        _selectedPatientUsername = match.TenDangNhap;
                                        _selectedPatientDoctorId = match.DoctorId;
                                        _phieuMoRong = match.PhieuKhaoSat != null;
                                        _dangMoChat = true;
                                        CapNhatHienThiTheoVaiTro();
                                        _txtTinNhan.Focus();
                                        return;
                                    }

                                    var pillMatch = _pillsKhoa.FirstOrDefault(p =>
                                        !string.IsNullOrEmpty(p.MaKhoa) &&
                                        (string.Equals(p.MaKhoa, bsCopy.ChuyenKhoa.Trim(), StringComparison.OrdinalIgnoreCase) ||
                                         bsCopy.ChuyenKhoa.Contains(p.MaKhoa, StringComparison.OrdinalIgnoreCase)));
                                    _khoaDangLoc = !string.IsNullOrEmpty(pillMatch.MaKhoa) ? pillMatch.MaKhoa : bsCopy.ChuyenKhoa.Trim();
                                    _tabBacSi = 0;
                                    _tabsBacSi.DatChiSoKhongTruot(0);
                                    CapNhatHienThiTheoVaiTro();
                                    HopThoaiThongBao.HienThongTin(
                                        FindForm(),
                                        $"Hộp thư {bsCopy.HoTen}",
                                        $"Bác sĩ {bsCopy.HoTen} ({bsCopy.ChuyenKhoa}) đang ở trạng thái {(bsCopy.DangRanh ? "Rảnh" : "Bận")}.\nHiện chưa có bệnh nhân nào nhắn tin cho bác sĩ này — ngay khi người dùng gửi câu hỏi, hội thoại sẽ hiển thị tại đây.");
                                },
                                nutChatText: LaHoiThoaiThuocPhamViBacSi(bsCopy.ChuyenKhoa) ? "Mở hộp thư / Nhắn tin" : "Chuyên khoa riêng",
                                onToggleStatus: (_laBacSiTong || (_bacSiIdCuaToi > 0 && bsCopy.Id == _bacSiIdCuaToi) || (!_laBacSiTong && _bacSiIdCuaToi <= 0 && LaCungChuyenKhoa(bsCopy.ChuyenKhoa, _chuyenKhoaBacSiCuaToi)))
                                    ? () => _ = DoiTrangThaiMotBacSiAsync(bsCopy)
                                    : null));
                        }
                    }
                }
                else if (_shell.LaContentAdmin)
                {
                    _shell.KhoChatBacSi.DongBoNeuCoThayDoiTuBenNgoai();
                    var dsBn = _shell.KhoChatBacSi.LayHopThuChoBacSi(_shell.TenDangNhapHienTai)
                        .Where(h => LaHoiThoaiThuocPhamViBacSi(h.ChuyenKhoa))
                        .Where(h =>
                            (string.IsNullOrEmpty(_khoaDangLoc) ||
                             string.Equals(h.ChuyenKhoa, _khoaDangLoc, StringComparison.OrdinalIgnoreCase) ||
                             h.ChuyenKhoa.Contains(_khoaDangLoc, StringComparison.OrdinalIgnoreCase) ||
                             _khoaDangLoc.Contains(h.ChuyenKhoa, StringComparison.OrdinalIgnoreCase)) &&
                            (string.IsNullOrEmpty(q) ||
                             h.TenBenhNhan.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                             h.TenDangNhap.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                             h.ChuyenKhoa.Contains(q, StringComparison.OrdinalIgnoreCase)))
                        .ToList();

                    _lblDemDanhSach.Text = _laBacSiTong
                        ? $"Bác sĩ tổng (Tư vấn chung) · Đang có {dsBn.Count} hội thoại"
                        : $"Chuyên khoa {_chuyenKhoaBacSiCuaToi} · Đang có {dsBn.Count} hội thoại";

                    if (dsBn.Count == 0)
                    {
                        _noiDungGrid.Controls.Add(TaoCardTrong(
                            "Chưa có hội thoại tư vấn phù hợp",
                            string.IsNullOrEmpty(_khoaDangLoc) && string.IsNullOrEmpty(q)
                                ? "Chuyển sang tab \"Bác sĩ chuyên khoa\" để xem danh sách bác sĩ đang trực hoặc chờ người dùng gửi câu hỏi."
                                : "Hiện chưa có người dùng nào nhắn tin khớp bộ lọc này. Bạn có thể chọn lại \"Tất cả\" hoặc mở tab \"Bác sĩ chuyên khoa\"."));
                    }
                    else
                    {
                        foreach (var bn in dsBn)
                        {
                            string lastMsg = bn.TinNhan.LastOrDefault()?.NoiDung ?? "Chưa có tin nhắn";
                            int uidCopy = bn.UserId;
                            string userCopy = bn.TenDangNhap;
                            int docCopy = bn.DoctorId;
                            _noiDungGrid.Controls.Add(new TheBenhNhanInboxCard(bn, lastMsg, () =>
                            {
                                _selectedPatientUserId = uidCopy;
                                _selectedPatientUsername = userCopy;
                                _selectedPatientDoctorId = docCopy;
                                _phieuMoRong = bn.PhieuKhaoSat != null;
                                _dangMoChat = true;
                                CapNhatHienThiTheoVaiTro();
                            }));
                        }
                    }
                }
                else if (_tabUser == 0)
                {
                    // CHI hien thi bac si tu van truc tuyen hop le (tuyet doi KHONG dua tong dai BV bi khoa nhan tin vao day)
                    var dsOnline = _dsBacSi.Where(bs =>
                        bs.HopLeNhanPhieu &&
                        (string.IsNullOrEmpty(_khoaDangLoc) || bs.ChuyenKhoa.Contains(_khoaDangLoc, StringComparison.OrdinalIgnoreCase)) &&
                        (string.IsNullOrEmpty(q) ||
                         bs.HoTen.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                         bs.ChuyenKhoa.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                         bs.NoiCongTac.Contains(q, StringComparison.OrdinalIgnoreCase)))
                        .ToList();

                    _lblDemDanhSach.Text = $"Hiển thị {dsOnline.Count} bác sĩ tư vấn trực tuyến · Bấm \"Nhắn tin tư vấn\" để mở khung chat toàn chiều ngang";

                    if (dsOnline.Count == 0)
                    {
                        _noiDungGrid.Controls.Add(TaoCardTrong(
                            "Không tìm thấy bác sĩ tư vấn trực tuyến phù hợp",
                            "Thử xóa từ khóa tìm kiếm hoặc chọn chuyên khoa khác. Bạn cũng có thể chuyển sang tab \"Danh bạ tổng đài bệnh viện\"."));
                    }
                    else
                    {
                        foreach (var bs in dsOnline)
                        {
                            var bsCopy = bs;
                            _noiDungGrid.Controls.Add(new TheBacSiTuVanCard(
                                bsCopy,
                                onCopy: () =>
                                {
                                    if (string.IsNullOrWhiteSpace(bsCopy.SoDienThoaiCongKhai))
                                    {
                                        HopThoaiThongBao.HienThongTin(FindForm(), "Chưa có số điện thoại công khai",
                                            $"{bsCopy.HoTen} hiện chỉ tiếp nhận tư vấn trực tuyến qua ứng dụng.");
                                        return;
                                    }
                                    Clipboard.SetText(bsCopy.SoDienThoaiCongKhai);
                                    HopThoaiThongBao.HienSaoChepThanhCong(FindForm(), "Đã sao chép số liên hệ",
                                        $"Số tư vấn của {bsCopy.HoTen}: {bsCopy.SoDienThoaiCongKhai}");
                                },
                                onChat: () =>
                                {
                                    _selectedDoctorId = bsCopy.Id;
                                    _phieuMoRong = false;
                                    _dangMoChat = true;
                                    CapNhatHienThiTheoVaiTro();
                                    _txtTinNhan.Focus();
                                }));
                        }
                    }
                }
                else
                {
                    // Tab 1: Danh ba tong dai benh vien gon gang theo chuyen khoa & khu vuc
                    var dsBv = _shell.TraCuuService.LayDanhBaBenhVien().Where(bv =>
                        (string.IsNullOrEmpty(_khuVucDangLoc) || string.Equals(bv.KhuVuc, _khuVucDangLoc, StringComparison.OrdinalIgnoreCase)) &&
                        (string.IsNullOrEmpty(_khoaDangLoc) || bv.ChuyenKhoa.Contains(_khoaDangLoc, StringComparison.OrdinalIgnoreCase)) &&
                        (string.IsNullOrEmpty(q) ||
                         bv.TenBenhVien.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                         bv.ChuyenKhoa.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                         bv.KhuVuc.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                         bv.SoTongDai.Contains(q, StringComparison.OrdinalIgnoreCase)))
                        .ToList();

                    _lblDemDanhSach.Text = string.Empty;

                    if (dsBv.Count == 0)
                    {
                        _noiDungGrid.Controls.Add(TaoCardTrong(
                            "Không tìm thấy bệnh viện hoặc chuyên khoa phù hợp",
                            "Vui lòng thử từ khóa khác hoặc chọn lại chuyên khoa \"Tất cả\" / \"Toàn quốc\"."));
                    }
                    else
                    {
                        foreach (var bv in dsBv)
                        {
                            var bvCopy = bv;
                            _noiDungGrid.Controls.Add(new TheTongDaiBenhVienCard(
                                bvCopy,
                                onCopy: () =>
                                {
                                    try { Clipboard.SetText(bvCopy.SoTongDai); } catch { }
                                    HopThoaiThongBao.HienSaoChepThanhCong(FindForm(), "Đã sao chép số tổng đài",
                                        $"{bvCopy.TenBenhVien}: {bvCopy.SoTongDai}");
                                },
                                onBook: () => AppTheme.MoUrlAnToan(this, bvCopy.TrangWeb)));
                        }
                    }
                }
            }
            finally
            {
                _noiDungGrid.ResumeLayout(false);
            }

            BoTriGrid();
        }

        private Panel TaoCardTrong(string tieuDe, string moTa)
        {
            var card = new TheBoGocPanel { BackColor = AppTheme.NenTrang, BanKinh = 12, Tag = "FULL_EMPTY" };
            card.Paint += (_, e) =>
            {
                TextRenderer.DrawText(e.Graphics, tieuDe, AppTheme.ChuMuc,
                    new Rectangle(this.Px(20), this.Px(46), Math.Max(120, card.Width - this.Px(40)), this.Px(28)),
                    AppTheme.TieuDeMau, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics, moTa, AppTheme.ChuThuong,
                    new Rectangle(this.Px(40), this.Px(82), Math.Max(140, card.Width - this.Px(80)), this.Px(44)),
                    AppTheme.ChuPhu, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            };
            return card;
        }

        private void CapNhatKhungChat()
        {
            _pnlHeadChat.Invalidate();
            CapNhatPhieuTomTat();
            NapLuongTinNhan();
            BoTriKhungChatWrapper();
        }

        private void CapNhatPhieuTomTat()
        {
            if (_shell.LaContentAdmin)
            {
                var bn = LayHoiThoaiDangChonChoBacSi();
                _chkDinhKemPhieu.Visible = false;
                _btnMoKhaoSat.Visible = false;
                _bannerBan.Visible = false;

                if (bn?.PhieuKhaoSat != null)
                {
                    _cardPhieu.Visible = !_anKhungPhieu;
                    _btnMoRongPhieu.Visible = true;
                    _btnBungRongPhieu.Visible = true;
                    _btnMoRongPhieu.Text = _phieuMoRong ? "Thu gọn phiếu" : "Xem chi tiết A–F";
                    _lblTomTatPhieu.Text = "Phiếu tóm tắt khảo sát nhanh (6 phần A–F):\n" + bn.PhieuKhaoSat.TaoTomTatSauPhan();
                }
                else
                {
                    _cardPhieu.Visible = !_anKhungPhieu;
                    _btnMoRongPhieu.Visible = false;
                    _btnBungRongPhieu.Visible = false;
                    _phieuMoRong = false;
                    _lblTomTatPhieu.Text = string.Empty;
                }
                _btnAnPhieu.Visible = true;
                _btnHienPhieu.Visible = _dangMoChat && _anKhungPhieu;
                _btnGuiTin.Text = "Trả lời";
                _btnGuiTin.Enabled = bn != null;
                _txtTinNhan.PlaceholderText = "Nhập tư vấn tham khảo trả lời người dùng...";
                return;
            }

            var bs = _dsBacSi.FirstOrDefault(x => x.Id == _selectedDoctorId && x.HopLeNhanPhieu);
            var phieu = _shell.PhieuKhaoSatGanNhat;

            _chkDinhKemPhieu.Visible = true;
            _chkDinhKemPhieu.Enabled = phieu != null;
            if (phieu == null) _chkDinhKemPhieu.Checked = false;
            _btnMoKhaoSat.Visible = phieu == null;
            _btnMoRongPhieu.Visible = true;
            _btnBungRongPhieu.Visible = phieu != null;
            _btnAnPhieu.Visible = true;
            _btnHienPhieu.Visible = _dangMoChat && _anKhungPhieu;
            _btnMoRongPhieu.Text = _phieuMoRong ? "Thu gọn phiếu" : (phieu != null ? "Xem chi tiết phiếu" : "Hướng dẫn");

            _lblTomTatPhieu.Text = phieu != null
                ? phieu.TaoTomTatSauPhan()
                : "Bạn chưa làm Khảo sát sức khỏe nhanh. Bấm \"Mở Khảo sát nhanh\" để tạo tóm tắt 6 phần A–F gửi trước cho bác sĩ.";

            _cardPhieu.Visible = !_anKhungPhieu;
            _bannerBan.Visible = bs != null && !bs.DangRanh;

            if (bs == null)
            {
                _btnGuiTin.Text = "Gửi tin nhắn";
                _btnGuiTin.Enabled = false;
                _txtTinNhan.PlaceholderText = "Vui lòng chọn một bác sĩ tư vấn trực tuyến.";
            }
            else if (bs.DangRanh)
            {
                _btnGuiTin.Text = "Gửi tin nhắn";
                _btnGuiTin.Enabled = true;
                _txtTinNhan.PlaceholderText = $"Nhập câu hỏi gửi {bs.HoTen}...";
            }
            else
            {
                _btnGuiTin.Text = "Bác sĩ đang bận";
                _btnGuiTin.Enabled = true;
                _txtTinNhan.PlaceholderText = "Bác sĩ hiện đang bận — vui lòng nhắn lại sau hoặc chọn Bác sĩ tư vấn chung đang Rảnh...";
            }
        }

        private void NapLuongTinNhan()
        {
            _noiDungChat.SuspendLayout();
            try
            {
                foreach (Control old in _noiDungChat.Controls) old.Dispose();
                _noiDungChat.Controls.Clear();

                IReadOnlyList<TinNhanTuVanItem> list;
                _shell.KhoChatBacSi.DongBoNeuCoThayDoiTuBenNgoai();
                if (_shell.LaContentAdmin)
                {
                    list = LayHoiThoaiDangChonChoBacSi()?.TinNhan
                        ?? new List<TinNhanTuVanItem>();
                }
                else
                {
                    list = _shell.KhoChatBacSi.LayTinVoiBacSi(_selectedDoctorId, _shell.TenDangNhapHienTai);
                    if (list.Count == 0 && _shell.CheDoCapture)
                    {
                        var bs = _dsBacSi.FirstOrDefault(x => x.Id == _selectedDoctorId && x.HopLeNhanPhieu);
                        if (bs != null)
                        {
                            list = new List<TinNhanTuVanItem>
                            {
                                new(0, bs.Id, _shell.HoTenHienTai ?? "Nguyễn Văn A", true,
                                    "Chào bác sĩ, em bị đau bụng và sốt nhẹ từ tối qua, em có đính kèm phiếu khảo sát nhờ bác sĩ xem giúp ạ.",
                                    DateTime.Now.AddMinutes(-6), !bs.DangRanh, _shell.PhieuKhaoSatGanNhat),
                                new(1, bs.Id, bs.HoTen, false,
                                    "Chào bạn, tôi đã xem phiếu khảo sát. Bạn nên bù nước điện giải, nghỉ ngơi và đi khám sớm nếu sốt cao trên 39°C hoặc đau tăng nhé (gợi ý tham khảo).",
                                    DateTime.Now.AddMinutes(-3), false, null)
                            };
                        }
                    }
                }

                if (list.Count == 0)
                {
                    _noiDungChat.Controls.Add(TaoPanelGoiYChatTrong());
                }
                else
                {
                    foreach (var msg in list)
                    {
                        bool laCuaToi = _shell.LaContentAdmin ? !msg.TuBenhNhan : msg.TuBenhNhan;
                        _noiDungChat.Controls.Add(new BongBongChat(msg, laCuaToi));
                    }
                }
            }
            finally
            {
                _noiDungChat.ResumeLayout(false);
            }

            BoTriKhungChat();
        }

        private Panel TaoPanelGoiYChatTrong()
        {
            var pnl = new Panel { BackColor = AppTheme.NenTrang, Tag = "EMPTY_CHAT" };
            pnl.Paint += (_, e) =>
            {
                TextRenderer.DrawText(e.Graphics,
                    "Chưa có tin nhắn nào trong cuộc hội thoại này",
                    AppTheme.ChuDam,
                    new Rectangle(this.Px(20), this.Px(20), Math.Max(120, pnl.Width - this.Px(40)), this.Px(24)),
                    AppTheme.TieuDeMau, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics,
                    "Bạn có thể nhập câu hỏi trực tiếp bên dưới hoặc bấm nhanh một gợi ý:",
                    AppTheme.ChuNho,
                    new Rectangle(this.Px(20), this.Px(46), Math.Max(120, pnl.Width - this.Px(40)), this.Px(22)),
                    AppTheme.ChuPhu, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };

            if (!_shell.LaContentAdmin)
            {
                string[] goiYs =
                {
                    "Tôi cần tư vấn thêm về triệu chứng vừa tra cứu",
                    "Thuốc tôi đang dùng có cần lưu ý tương tác hay dị ứng gì không?"
                };
                int idx = 0;
                foreach (var g in goiYs)
                {
                    var btn = new FlatButton
                    {
                        Text = g,
                        Kieu = KieuNut.Vien,
                        BanKinhBo = 16,
                        Font = AppTheme.ChuNhoDam,
                        Tag = idx++
                    };
                    string textCopy = g;
                    btn.Click += (_, _) =>
                    {
                        _txtTinNhan.Text = textCopy;
                        _txtTinNhan.Focus();
                    };
                    pnl.Controls.Add(btn);
                }
            }

            pnl.Resize += (_, _) =>
            {
                var btns = pnl.Controls.OfType<FlatButton>().ToList();
                if (btns.Count == 0) return;
                int gap = this.Px(10);
                int wEach = Math.Min(this.Px(390), Math.Max(this.Px(200), (pnl.Width - this.Px(48) - gap) / 2));
                int totalW = btns.Count == 1 ? wEach : wEach * 2 + gap;
                int x = Math.Max(this.Px(16), (pnl.Width - totalW) / 2);
                int y = this.Px(78);
                foreach (var b in btns)
                {
                    b.Bounds = new Rectangle(x, y, wEach, this.Px(34));
                    x += wEach + gap;
                }
            };
            return pnl;
        }

        private async Task GuiTinNhanAsync()
        {
            string noiDung = _txtTinNhan.Text.Trim();
            if (string.IsNullOrWhiteSpace(noiDung)) return;

            if (_shell.LaContentAdmin)
            {
                var bn = LayHoiThoaiDangChonChoBacSi();
                if (bn == null) return;
                string tenBs = LayTenBacSiTheoHoiThoai(bn.ChuyenKhoa);
                _btnGuiTin.Enabled = false;
                try
                {
                    bool chiThuCucBo = false;
                    bool ketNoiServer = !_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture;
                    if (ketNoiServer)
                    {
                        var (ok, status, msg, _) = await _shell.SupportAdminService.GuiTraLoiTuVanAsync(
                            bn.UserId, bn.TenDangNhap, bn.DoctorId, noiDung, tenBs);
                        if (IsDisposed) return;
                        if (!ok)
                        {
                            if (status == ErrorCode.NotFound)
                            {
                                chiThuCucBo = true;
                            }
                            else
                            {
                                HopThoaiThongBao.HienCanhBao(FindForm(), "Không gửi được phản hồi", msg);
                                return;
                            }
                        }
                    }
                    else if (!_shell.LaCheDoGiaoDienThuan)
                    {
                        chiThuCucBo = true;
                    }

                    _shell.KhoChatBacSi.BacSiTraLoiBenhNhan(bn.TenDangNhap, bn.DoctorId, tenBs, noiDung);
                    _txtTinNhan.Text = string.Empty;
                    NapLuongTinNhan();

                    if (chiThuCucBo)
                    {
                        HopThoaiThongBao.HienCanhBao(FindForm(), "Không gửi được tới máy chủ",
                            "Không gửi được tới máy chủ: luồng tư vấn trực tuyến chưa kết nối (tin nhắn chỉ hiển thị thử trên cửa sổ này).");
                    }
                }
                finally
                {
                    if (!IsDisposed)
                        _btnGuiTin.Enabled = true;
                }
                return;
            }

            var bs = _dsBacSi.FirstOrDefault(x => x.Id == _selectedDoctorId && x.HopLeNhanPhieu);
            if (bs == null) return;

            if (!bs.DangRanh)
            {
                HopThoaiThongBao.HienCanhBao(
                    FindForm(),
                    "Bác sĩ hiện đang bận",
                    "Bác sĩ hiện đang bận, vui lòng nhắn lại sau hoặc chọn Bác sĩ tư vấn chung đang Rảnh.");
                return;
            }

            PhieuKhaoSatNhanh? phieuDinhKem = _chkDinhKemPhieu.Checked ? _shell.PhieuKhaoSatGanNhat : null;
            bool dinhKem = phieuDinhKem != null;

            _btnGuiTin.Enabled = false;
            try
            {
                bool chiThuCucBo = false;
                bool ketNoiServer = !_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture;
                if (ketNoiServer)
                {
                    var (ok, status, msg, _) = await _shell.TraCuuService.GuiTinBacSiAsync(
                        bs.Id, bs.ChuyenKhoa, noiDung, dinhKem, phieuDinhKem?.SurveyId);
                    if (IsDisposed) return;

                    if (!ok)
                    {
                        if (status == ErrorCode.NotFound)
                        {
                            chiThuCucBo = true;
                        }
                        else
                        {
                            HopThoaiThongBao.HienCanhBao(FindForm(), "Không gửi được tin nhắn", msg);
                            return;
                        }
                    }
                }
                else if (!_shell.LaCheDoGiaoDienThuan)
                {
                    chiThuCucBo = true;
                }

                _shell.KhoChatBacSi.ThemTinBenhNhanGui(
                    bs.Id,
                    bs.ChuyenKhoa,
                    _shell.UserIdHienTai,
                    _shell.TenDangNhapHienTai ?? string.Empty,
                    _shell.HoTenHienTai ?? "Người dùng",
                    noiDung,
                    !bs.DangRanh,
                    phieuDinhKem,
                    bs.TaiKhoanPhuTrach);

                _txtTinNhan.Text = string.Empty;
                NapLuongTinNhan();

                if (chiThuCucBo)
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Không gửi được tới máy chủ",
                        "Không gửi được tới máy chủ: luồng tư vấn trực tuyến chưa kết nối (tin nhắn chỉ hiển thị thử trên cửa sổ này).");
                }
            }
            finally
            {
                if (!IsDisposed)
                    _btnGuiTin.Enabled = true;
            }
        }

        private async Task MoHopThoaiDatLichTuChatAsync()
        {
            var bn = LayHoiThoaiDangChonChoBacSi();
            if (bn == null) return;

            using var dlg = new HopThoaiDatLichTaiKhamBacSi(bn.TenBenhNhan, bn.TenDangNhap, banCu: null);
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

            string tenBs = LayTenBacSiTheoHoiThoai(bn.ChuyenKhoa);
            string bsUser = _shell.TenDangNhapHienTai ?? "bacsi01";
            bool ketNoiServer = !_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture;
            LichNhacTaiKhamItem? svCreated = null;
            if (ketNoiServer)
            {
                var (okLich, khongHoTroLich, msgLich, svRes) = await _shell.SupportAdminService.TaoLichNhacServerAsync(
                    bn.TenDangNhap,
                    bn.TenBenhNhan,
                    bsUser,
                    dlg.ThoiGianChon,
                    dlg.TieuDeChon,
                    dlg.DiaDiemChon,
                    "BacSiDat",
                    tenBs);
                if (IsDisposed) return;
                if (!okLich)
                {
                    if (khongHoTroLich)
                    {
                        HopThoaiThongBao.HienThongTin(FindForm(), "Chức năng đang hoàn thiện",
                            msgLich, LucideIconKind.Info, "Đã hiểu");
                    }
                    else
                    {
                        HopThoaiThongBao.HienCanhBao(FindForm(), "Không tạo được lịch tái khám", msgLich);
                    }
                    return;
                }
                svCreated = svRes;
            }

            var created = _shell.KhoNhacTaiKham.ThemChoUser(
                bn.TenDangNhap,
                bn.TenBenhNhan,
                bsUser,
                dlg.ThoiGianChon,
                dlg.TieuDeChon,
                dlg.DiaDiemChon,
                "BacSiDat",
                tenBs,
                fixedId: svCreated?.Id);

            string diaDiemMsg = string.IsNullOrWhiteSpace(created.DiaDiem) ? "Phòng khám theo lịch hẹn" : created.DiaDiem;
            string chatMsg = $"[Lịch nhắc tái khám] {created.TieuDe} · Thời gian: {created.ThoiGian:dd/MM/yyyy HH:mm} · Địa điểm: {diaDiemMsg}.";
            bool appendChat = !ketNoiServer;
            if (ketNoiServer && TcpClientHelper.Shared.DangNoi)
            {
                var (okChat, _, _, _) = await _shell.SupportAdminService.GuiTraLoiTuVanAsync(
                    bn.UserId, bn.TenDangNhap, bn.DoctorId, chatMsg, tenBs);
                if (IsDisposed) return;
                appendChat = okChat;
            }
            if (appendChat)
            {
                _shell.KhoChatBacSi.BacSiTraLoiBenhNhan(
                    bn.TenDangNhap,
                    bn.DoctorId,
                    tenBs,
                    chatMsg);
            }

            if (!ketNoiServer)
            {
                _shell.KhoThongBaoCaNhan.Them(
                    bn.TenDangNhap,
                    LoaiThongBaoCaNhan.LichNhacMoi,
                    $"Bác sĩ đặt lịch tái khám: {created.TieuDe}",
                    $"Bác sĩ phụ trách: {tenBs}\nThời gian hẹn: {created.ThoiGian:dd/MM/yyyy HH:mm}\nĐịa điểm: {diaDiemMsg}",
                    tenBacSi: tenBs,
                    thoiGian: DateTime.Now,
                    reminderId: created.Id);
            }
        }

        private void VeHeaderChat(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(AppTheme.NenTrang);
            using (var pen = new Pen(AppTheme.Vien, 1f))
                g.DrawLine(pen, 0, _pnlHeadChat.Height - 1, _pnlHeadChat.Width, _pnlHeadChat.Height - 1);

            int xInfo = _btnQuayLaiChat.Right + this.Px(14);
            int wBadge = this.Px(104);

            if (_shell.LaContentAdmin)
            {
                int xEnd = _btnHienPhieu.Visible
                    ? _btnHienPhieu.Left - this.Px(12)
                    : (_btnDatLichTaiKham.Visible ? _btnDatLichTaiKham.Left - this.Px(12) : _pnlHeadChat.Width - this.Px(16));
                int wTextAdmin = Math.Max(120, xEnd - xInfo);
                var bn = LayHoiThoaiDangChonChoBacSi();
                string ten = bn == null ? "Chưa chọn người dùng" : $"Bệnh nhân: {bn.TenBenhNhan}";
                string sub = bn == null ? string.Empty : $"Chuyên khoa: {bn.ChuyenKhoa} · Tài khoản: {bn.TenDangNhap}";
                TextRenderer.DrawText(g, ten, AppTheme.ChuTieuDeThe,
                    new Rectangle(xInfo, this.Px(8), wTextAdmin, this.Px(24)),
                    AppTheme.TieuDeMau, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, sub, AppTheme.ChuNho,
                    new Rectangle(xInfo, this.Px(33), wTextAdmin, this.Px(20)),
                    AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                return;
            }

            int xBadgeLeft = _pnlHeadChat.Width - this.Px(16) - wBadge;
            int wInfo = Math.Max(140, (_btnHienPhieu.Visible ? _btnHienPhieu.Left : xBadgeLeft) - xInfo - this.Px(12));

            var bs = _dsBacSi.FirstOrDefault(x => x.Id == _selectedDoctorId && x.HopLeNhanPhieu);
            if (bs == null) return;

            if (!bs.DangRanh)
            {
                HopThoaiThongBao.HienCanhBao(
                    FindForm(),
                    "Bác sĩ hiện đang bận",
                    "Bác sĩ hiện đang bận, vui lòng nhắn lại sau hoặc chọn Bác sĩ tư vấn chung đang Rảnh.");
                return;
            }

            TextRenderer.DrawText(g, bs.HoTen, AppTheme.ChuTieuDeThe,
                new Rectangle(xInfo, this.Px(8), wInfo, this.Px(24)),
                AppTheme.TieuDeMau, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, $"{bs.ChuyenKhoa} · {ChuaCoDuLieu(bs.NoiCongTac)} · SĐT: {ChuaCoDuLieu(bs.SoDienThoaiCongKhai)}", AppTheme.ChuNho,
                new Rectangle(xInfo, this.Px(33), wInfo, this.Px(20)),
                AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            string badgeText = bs.DangRanh ? "● Rảnh" : "● Bận";
            (Color bg, Color fg) = bs.DangRanh
                ? (Color.FromArgb(220, 252, 231), Color.FromArgb(21, 128, 61))
                : (AppTheme.ChipCam, AppTheme.CamDam);

            var rB = new RectangleF(_pnlHeadChat.Width - this.Px(16) - wBadge, (_pnlHeadChat.Height - this.Px(28)) / 2f, wBadge, this.Px(28));
            using var pB = AppTheme.DuongBoGoc(rB, this.Px(6));
            using (var bB = new SolidBrush(bg)) g.FillPath(bB, pB);
            TextRenderer.DrawText(g, badgeText, AppTheme.ChuNhoDam,
                Rectangle.Round(rB), fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        private void BoTri()
        {
            if (IsDisposed || _dangBoTri || _vungNoiDung.Width < 160) return;
            _dangBoTri = true;
            try
            {
                int pad = this.Px(22);
                int w = Math.Max(this.Px(540), _vungNoiDung.Width - pad * 2);
                int hAvail = Math.Max(this.Px(420), _vungNoiDung.Height);

                _lblTieuDe.Bounds = new Rectangle(pad, this.Px(10), _shell.LaContentAdmin ? w - this.Px(380) : w, this.Px(32));
                if (_btnToggleTrangThaiBs.Visible)
                {
                    _btnToggleTrangThaiBs.Bounds = new Rectangle(pad + w - this.Px(228), this.Px(10), this.Px(228), this.Px(34));
                    _btnDoiTenBs.Bounds = new Rectangle(_btnToggleTrangThaiBs.Left - this.Px(8) - this.Px(136), this.Px(10), this.Px(136), this.Px(34));
                }

                _lblMoTa.Bounds = new Rectangle(pad, _lblTieuDe.Bottom + this.Px(2), w, this.Px(20));

                int y = _lblMoTa.Bottom + this.Px(8);
                if (_tabsUser.Visible)
                {
                    _tabsUser.Bounds = new Rectangle(pad, y, Math.Min(w, this.Px(480)), this.Px(40));
                    y = _tabsUser.Bottom + this.Px(10);
                }

                if (_tabsBacSi.Visible)
                {
                    _tabsBacSi.Bounds = new Rectangle(pad, y, Math.Min(w, this.Px(680)), this.Px(40));
                    y = _tabsBacSi.Bottom + this.Px(10);
                }

                if (!_dangMoChat)
                {
                    if (_flpKhuVuc.Visible)
                    {
                        int prefKv = _flpKhuVuc.GetPreferredSize(Size.Empty).Width;
                        int wKv = Math.Max(prefKv + this.Px(6), Math.Min(this.Px(440), (int)(w * 0.50)));
                        _oTim.Bounds = new Rectangle(pad, y, Math.Max(this.Px(200), w - wKv - this.Px(10)), this.Px(38));
                        _flpKhuVuc.Bounds = new Rectangle(_oTim.Right + this.Px(10), y + this.Px(3), wKv, this.Px(34));
                        y = _oTim.Bottom + this.Px(6);
                    }
                    else
                    {
                        _oTim.Bounds = new Rectangle(pad, y, w, this.Px(38));
                        y = _oTim.Bottom + this.Px(6);
                    }

                    if (_flpChuyenKhoa.Visible)
                    {
                        _flpChuyenKhoa.Width = w;
                        int prefH = _flpChuyenKhoa.GetPreferredSize(new Size(w, 0)).Height;
                        int rowH = Math.Max(this.Px(34), prefH + this.Px(2));
                        _flpChuyenKhoa.Bounds = new Rectangle(pad, y, w, rowH);
                        y = _flpChuyenKhoa.Bottom + this.Px(4);
                    }

                    if (_bannerDanhBa.Visible)
                    {
                        _bannerDanhBa.Bounds = new Rectangle(pad, y, w, this.Px(30));
                        y = _bannerDanhBa.Bottom + this.Px(6);
                    }

                    if (_bannerLichHomNay.Visible)
                    {
                        _bannerLichHomNay.Bounds = new Rectangle(pad, y, w, this.Px(36));
                        y = _bannerLichHomNay.Bottom + this.Px(6);
                    }

                    if (_flpLocLichBs.Visible)
                    {
                        _flpLocLichBs.Bounds = new Rectangle(pad, y, w, this.Px(36));
                        y = _flpLocLichBs.Bottom + this.Px(4);
                    }

                    if (_lblDemDanhSach.Visible)
                    {
                        _lblDemDanhSach.Bounds = new Rectangle(pad, y, w, this.Px(20));
                        y = _lblDemDanhSach.Bottom + this.Px(4);
                    }

                    int hGrid = Math.Max(this.Px(220), hAvail - y - this.Px(6));
                    _cuonGrid.Bounds = new Rectangle(pad, y, w, hGrid);
                    BoTriGrid();
                }
                else
                {
                    int hChatCard = Math.Max(this.Px(260), hAvail - y - this.Px(12));
                    _cardChat.Bounds = new Rectangle(pad, y, w, hChatCard);
                    BoTriKhungChatWrapper();
                }
            }
            finally
            {
                _dangBoTri = false;
            }
        }

        private void BoTriGrid()
        {
            if (_cuonGrid.ClientSize.Width < 80) return;
            int wIn = Math.Max(this.Px(260), _cuonGrid.ClientSize.Width - this.Px(10));
            var items = _noiDungGrid.Controls.Cast<Control>().ToList();
            if (items.Count == 0)
            {
                _cuonGrid.CapNhatKhungCuon(_noiDungGrid, 0, wIn, this.Px(60));
                return;
            }

            if (items[0].Tag as string == "FULL_EMPTY")
            {
                items[0].Bounds = new Rectangle(0, this.Px(6), wIn, this.Px(166));
                _cuonGrid.CapNhatKhungCuon(_noiDungGrid, 0, wIn, items[0].Bottom + this.Px(14));
                return;
            }

            if (_shell.LaContentAdmin && _tabBacSi != 1)
            {
                int rowH = _tabBacSi == 2 ? this.Px(96) : this.Px(88);
                int y = this.Px(4);
                foreach (var c in items)
                {
                    c.Bounds = new Rectangle(0, y, wIn, rowH);
                    y += rowH + this.Px(10);
                }
                _cuonGrid.CapNhatKhungCuon(_noiDungGrid, 0, wIn, y + this.Px(10));
                return;
            }

            int gap = this.Px(14);
            int cols = wIn >= this.Px(680) ? 2 : 1;
            int colW = cols == 2 ? (wIn - gap) / 2 : wIn;
            int cardH = (_shell.LaContentAdmin || _tabUser == 0) ? this.Px(168) : this.Px(134);

            int yPos = this.Px(4);
            for (int i = 0; i < items.Count; i++)
            {
                int row = i / cols;
                int col = i % cols;
                int xPos = col * (colW + gap);
                int cY = yPos + row * (cardH + gap);
                items[i].Bounds = new Rectangle(xPos, cY, colW, cardH);
            }

            int totalRows = (items.Count + cols - 1) / cols;
            int totalH = yPos + totalRows * (cardH + gap) + this.Px(10);
            _cuonGrid.CapNhatKhungCuon(_noiDungGrid, 0, wIn, totalH);
        }

        private void BoTriKhungChatWrapper()
        {
            if (_cardChat.Width < 160 || _cardChat.Height < 180) return;
            int wCard = _cardChat.Width;
            int hCard = _cardChat.Height;
            int padIn = this.Px(14);
            int wIn = Math.Max(200, wCard - padIn * 2);

            _pnlHeadChat.Bounds = new Rectangle(1, 1, wCard - 2, this.Px(58));
            _btnQuayLaiChat.Bounds = new Rectangle(this.Px(14), (_pnlHeadChat.Height - this.Px(34)) / 2, this.Px(164), this.Px(34));
            int xRightHead = _pnlHeadChat.Width - this.Px(14);
            if (_btnDatLichTaiKham.Visible)
            {
                int wDat = this.Px(194);
                _btnDatLichTaiKham.Bounds = new Rectangle(xRightHead - wDat, (_pnlHeadChat.Height - this.Px(34)) / 2, wDat, this.Px(34));
                xRightHead = _btnDatLichTaiKham.Left - this.Px(8);
            }
            else if (!_shell.LaContentAdmin)
            {
                xRightHead = _pnlHeadChat.Width - this.Px(16) - this.Px(104) - this.Px(10);
            }
            if (_btnHienPhieu.Visible)
            {
                int wHien = this.Px(124);
                _btnHienPhieu.Bounds = new Rectangle(xRightHead - wHien, (_pnlHeadChat.Height - this.Px(34)) / 2, wHien, this.Px(34));
            }

            int hNhap = this.Px(64);
            _pnlNhapChat.Bounds = new Rectangle(1, hCard - hNhap - 1, wCard - 2, hNhap);
            int wBtn = this.Px(132);
            _btnGuiTin.Bounds = new Rectangle(_pnlNhapChat.Width - this.Px(14) - wBtn, this.Px(12), wBtn, this.Px(40));
            _txtTinNhan.Bounds = new Rectangle(this.Px(14), this.Px(10), Math.Max(100, _btnGuiTin.Left - this.Px(24)), this.Px(44));

            int y = _pnlHeadChat.Bottom + this.Px(10);
            int chatBottom = _pnlNhapChat.Top - this.Px(6);

            if (_cardPhieu.Visible)
            {
                int padP = this.Px(12);
                int wPIn = Math.Max(140, wIn - padP * 2);
                int yRowP = this.Px(8);
                int xRightP = wIn - padP;

                if (_btnAnPhieu.Visible)
                {
                    int wAn = this.Px(86);
                    _btnAnPhieu.Bounds = new Rectangle(xRightP - wAn, yRowP - this.Px(1), wAn, this.Px(28));
                    xRightP = _btnAnPhieu.Left - this.Px(8);
                }
                if (_btnMoKhaoSat.Visible)
                {
                    int wMoKs = this.Px(150);
                    _btnMoKhaoSat.Bounds = new Rectangle(xRightP - wMoKs, yRowP - this.Px(1), wMoKs, this.Px(28));
                    xRightP = _btnMoKhaoSat.Left - this.Px(8);
                }
                if (_btnMoRongPhieu.Visible)
                {
                    int wMoRong = this.Px(136);
                    _btnMoRongPhieu.Bounds = new Rectangle(xRightP - wMoRong, yRowP - this.Px(1), wMoRong, this.Px(28));
                    xRightP = _btnMoRongPhieu.Left - this.Px(8);
                }
                if (_btnBungRongPhieu.Visible)
                {
                    int wBung = this.Px(112);
                    _btnBungRongPhieu.Bounds = new Rectangle(xRightP - wBung, yRowP - this.Px(1), wBung, this.Px(28));
                    xRightP = _btnBungRongPhieu.Left - this.Px(8);
                }

                if (_chkDinhKemPhieu.Visible)
                {
                    _chkDinhKemPhieu.Bounds = new Rectangle(padP, yRowP, Math.Max(120, xRightP - padP), this.Px(26));
                }
                else
                {
                    // Header tinh khi la ContentAdmin xem phieu
                    _chkDinhKemPhieu.Visible = false;
                }

                if (_phieuMoRong && !string.IsNullOrWhiteSpace(_lblTomTatPhieu.Text))
                {
                    _pnlCuonPhieu.Visible = true;
                    _lblTomTatPhieu.Visible = true;
                    int bannerH = _bannerBan.Visible ? this.Px(38) : 0;
                    int wScrollIn = Math.Max(140, wPIn - SystemInformation.VerticalScrollBarWidth - this.Px(6));
                    int hFullTxt = Math.Max(this.Px(36), _lblTomTatPhieu.TinhChieuCao(wScrollIn) + this.Px(8));
                    int maxCardH = Math.Max(this.Px(140), chatBottom - y - bannerH - this.Px(96));
                    int hView = Math.Min(hFullTxt, Math.Max(this.Px(84), maxCardH - this.Px(48)));
                    _pnlCuonPhieu.Bounds = new Rectangle(padP, this.Px(38), wPIn, hView);
                    _lblTomTatPhieu.Bounds = new Rectangle(0, 0, wScrollIn, hFullTxt);
                    _pnlCuonPhieu.AutoScrollMinSize = hFullTxt > hView ? new Size(0, hFullTxt + this.Px(4)) : Size.Empty;
                    _cardPhieu.Bounds = new Rectangle(padIn, y, wIn, _pnlCuonPhieu.Bottom + this.Px(10));
                }
                else
                {
                    _pnlCuonPhieu.Visible = false;
                    _lblTomTatPhieu.Visible = false;
                    _cardPhieu.Bounds = new Rectangle(padIn, y, wIn, this.Px(44));
                }

                y = _cardPhieu.Bottom + this.Px(8);
            }

            if (_bannerBan.Visible)
            {
                _bannerBan.Bounds = new Rectangle(padIn, y, wIn, this.Px(34));
                y = _bannerBan.Bottom + this.Px(6);
            }

            int hChat = Math.Max(this.Px(60), chatBottom - y);
            _cuonChat.Bounds = new Rectangle(this.Px(8), y, wCard - this.Px(16), hChat);
            BoTriKhungChat();
        }

        private void BoTriKhungChat()
        {
            if (_cuonChat.ClientSize.Width < 80) return;
            int wIn = Math.Max(160, _cuonChat.ClientSize.Width - this.Px(16));
            int y = this.Px(8);
            foreach (Control c in _noiDungChat.Controls)
            {
                int hMsg = c is BongBongChat b
                    ? b.TinhChieuCao(wIn)
                    : (c.Tag as string == "EMPTY_CHAT" ? this.Px(134) : this.Px(48));
                c.Bounds = new Rectangle(0, y, wIn, hMsg);
                y += hMsg + this.Px(10);
            }
            _cuonChat.CapNhatKhungCuon(_noiDungChat, this.Px(8), wIn, y + this.Px(8));
        }

        private void MoHopThoaiXemPhieuDayDu()
        {
            string noiDung = _lblTomTatPhieu.Text;
            if (string.IsNullOrWhiteSpace(noiDung)) return;

            Form? owner = FindForm();
            Rectangle workArea = (owner != null ? Screen.FromControl(owner) : Screen.PrimaryScreen)?.WorkingArea
                ?? new Rectangle(0, 0, 1280, 720);

            using var dlg = new Form
            {
                Text = "Chi tiết Phiếu khảo sát nhanh (6 phần A–F)",
                AutoScaleMode = AutoScaleMode.None,
                StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = AppTheme.Nen,
                Font = AppTheme.ChuThuong
            };

            int pad = dlg.Px(20);
            int wDlg = Math.Min(dlg.Px(680), Math.Max(dlg.Px(460), workArea.Width - dlg.Px(48)));
            int hFoot = dlg.Px(56);
            int wScroll = wDlg - pad * 2 - SystemInformation.VerticalScrollBarWidth - dlg.Px(6);

            var pnlBody = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Nen,
                AutoScroll = true
            };
            pnlBody.HorizontalScroll.Enabled = false;
            pnlBody.HorizontalScroll.Visible = false;

            var card = new TheBoGocPanel
            {
                BackColor = AppTheme.NenTrang,
                MauNen = Color.FromArgb(240, 253, 250),
                MauVien = Color.FromArgb(153, 246, 228),
                BanKinh = 10
            };
            var lbl = new DoanChuThoang
            {
                Font = AppTheme.ChuDoc,
                ForeColor = AppTheme.Chu,
                BackColor = Color.FromArgb(240, 253, 250),
                Text = noiDung,
                GianDongPx = dlg.Px(6),
                GianDoanPx = dlg.Px(6)
            };
            int wTxt = Math.Max(dlg.Px(220), wScroll - dlg.Px(32));
            int hTxt = Math.Max(dlg.Px(120), lbl.TinhChieuCao(wTxt) + dlg.Px(8));
            lbl.Bounds = new Rectangle(dlg.Px(16), dlg.Px(14), wTxt, hTxt);
            card.Controls.Add(lbl);
            card.Bounds = new Rectangle(pad, dlg.Px(16), wScroll, hTxt + dlg.Px(28));
            pnlBody.Controls.Add(card);

            var pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = hFoot,
                BackColor = AppTheme.NenTrang
            };
            pnlFooter.Paint += (_, e) =>
            {
                using var p = new Pen(AppTheme.Vien, 1.2f);
                e.Graphics.DrawLine(p, 0, 0, pnlFooter.Width, 0);
            };
            var btnDong = new FlatButton
            {
                Text = "Đóng",
                Kieu = KieuNut.Chinh,
                BanKinhBo = 8,
                Font = AppTheme.ChuNut,
                Bounds = new Rectangle(wDlg - pad - dlg.Px(116), (hFoot - dlg.Px(38)) / 2, dlg.Px(116), dlg.Px(38))
            };
            btnDong.Click += (_, _) => dlg.Close();
            pnlFooter.Controls.Add(btnDong);

            int chromeH = SystemInformation.CaptionHeight + SystemInformation.FixedFrameBorderSize.Height * 2 + dlg.Px(36);
            int maxClientH = Math.Max(dlg.Px(320), Math.Min(dlg.Px(580), workArea.Height - chromeH));
            int idealH = card.Bottom + dlg.Px(16) + hFoot;
            pnlBody.AutoScrollMinSize = idealH > maxClientH ? new Size(0, card.Bottom + dlg.Px(16)) : Size.Empty;

            dlg.Controls.Add(pnlBody);
            dlg.Controls.Add(pnlFooter);
            dlg.ClientSize = new Size(wDlg, Math.Min(idealH, maxClientH));
            dlg.AcceptButton = btnDong;
            dlg.CancelButton = btnDong;
            dlg.Shown += (_, _) =>
            {
                pnlBody.AutoScrollPosition = Point.Empty;
                int cx = Math.Clamp(dlg.Left, workArea.Left + 8, Math.Max(workArea.Left + 8, workArea.Right - dlg.Width - 8));
                int cy = Math.Clamp(dlg.Top, workArea.Top + 8, Math.Max(workArea.Top + 8, workArea.Bottom - dlg.Height - 8));
                dlg.Location = new Point(cx, cy);
            };
            dlg.ShowDialog(owner);
        }

        private sealed class PillLocNho : Control
        {
            private bool _dangChon;
            private bool _hover;
            [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
            public bool DangChon { get => _dangChon; set { _dangChon = value; Invalidate(); } }

            public PillLocNho(string text, bool dangChon, int padNgangPx = 28)
            {
                Text = text;
                _dangChon = dangChon;
                Cursor = Cursors.Hand;
                BackColor = AppTheme.Nen;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                int w = TextRenderer.MeasureText(text, AppTheme.ChuNhoDam, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(padNgangPx);
                Size = new Size(Math.Max(this.Px(58), w), this.Px(32));
                Margin = new Padding(0, 0, this.Px(6), this.Px(4));
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.Nen);

                Color bg = _dangChon ? AppTheme.Chinh : (_hover ? AppTheme.NenHover : AppTheme.NenTrang);
                Color bd = _dangChon ? AppTheme.Chinh : (_hover ? AppTheme.Chinh : AppTheme.VienO);
                Color fg = _dangChon ? Color.White : AppTheme.Chu;

                var rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
                using var p = AppTheme.DuongBoGoc(rect, this.Px(15));
                using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                using (var pen = new Pen(bd, 1.1f)) g.DrawPath(pen, p);
                TextRenderer.DrawText(g, Text, AppTheme.ChuNhoDam, ClientRectangle, fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class TheBacSiTuVanCard : Control, HealthClient.UI.INenChoCon
        {
            private readonly BacSiGoiYItem _bs;
            private readonly FlatButton _btnCopy = new();
            private readonly FlatButton _btnChat = new();
            private readonly FlatButton _btnToggleTrangThai = new();
            private bool _hover;

            public void VeNenChoCon(Graphics g, Rectangle vung) => g.Clear(AppTheme.NenTrang);

            public TheBacSiTuVanCard(
                BacSiGoiYItem bs,
                Action onCopy,
                Action onChat,
                string? nutChatText = null,
                Action? onToggleStatus = null)
            {
                _bs = bs;
                Cursor = Cursors.Hand;
                BackColor = AppTheme.Nen;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                bool coSdt = !string.IsNullOrWhiteSpace(bs.SoDienThoaiCongKhai)
                          && !string.Equals(bs.SoDienThoaiCongKhai.Trim(), "Không có dữ liệu", StringComparison.OrdinalIgnoreCase);

                _btnCopy.Text = "Sao chép số";
                _btnCopy.Kieu = KieuNut.Vien;
                _btnCopy.BanKinhBo = 8;
                _btnCopy.Font = AppTheme.ChuNhoDam;
                _btnCopy.Visible = coSdt;
                _btnCopy.Click += (_, _) => onCopy();

                _btnChat.Text = !string.IsNullOrWhiteSpace(nutChatText)
                    ? nutChatText
                    : (bs.DangRanh ? "Nhắn tin tư vấn" : "Bác sĩ đang bận");
                _btnChat.Kieu = bs.DangRanh ? KieuNut.Chinh : KieuNut.Vien;
                _btnChat.BanKinhBo = 8;
                _btnChat.LucideIcon = LucideIconKind.MessageSquare;
                _btnChat.MuiTen = true;
                _btnChat.Font = AppTheme.ChuNhoDam;
                _btnChat.Click += (_, _) => onChat();

                _btnToggleTrangThai.Visible = onToggleStatus != null;
                if (onToggleStatus != null)
                {
                    _btnToggleTrangThai.Text = bs.DangRanh ? "● Rảnh · Đổi" : "● Bận · Đổi";
                    _btnToggleTrangThai.Kieu = KieuNut.Vien;
                    _btnToggleTrangThai.BanKinhBo = 8;
                    _btnToggleTrangThai.Font = AppTheme.ChuNhoDam;
                    _btnToggleTrangThai.MauChuTuyChinh = bs.DangRanh ? Color.FromArgb(21, 128, 61) : AppTheme.CamDam;
                    _btnToggleTrangThai.Click += (_, _) => onToggleStatus();
                }

                Controls.AddRange(new Control[] { _btnCopy, _btnChat, _btnToggleTrangThai });
                MouseDown += (_, _) => onChat();
                MouseEnter += (_, _) => { _hover = true; Invalidate(); };
                MouseLeave += (_, _) => { _hover = false; Invalidate(); };
                Resize += (_, _) => BoTriNut();
                BoTriNut();
            }

            private void BoTriNut()
            {
                if (_btnToggleTrangThai.Visible)
                {
                    int wTog = this.Px(112);
                    _btnToggleTrangThai.Bounds = new Rectangle(Math.Max(this.Px(14), Width - this.Px(14) - wTog), this.Px(10), wTog, this.Px(26));
                }

                int h = this.Px(34);
                int y = Height - this.Px(12) - h;
                if (_btnCopy.Visible)
                {
                    int wCopy = this.Px(116);
                    _btnCopy.Bounds = new Rectangle(this.Px(14), y, wCopy, h);
                    _btnChat.Bounds = new Rectangle(_btnCopy.Right + this.Px(8), y, Math.Max(this.Px(150), Width - _btnCopy.Right - this.Px(22)), h);
                }
                else
                {
                    _btnChat.Bounds = new Rectangle(this.Px(14), y, Math.Max(this.Px(160), Width - this.Px(28)), h);
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.Nen);

                Color vien = _hover ? AppTheme.Chinh : AppTheme.Vien;
                var rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
                using (var p = AppTheme.DuongBoGoc(rect, this.Px(12)))
                {
                    using (var b = new SolidBrush(AppTheme.NenTrang)) g.FillPath(b, p);
                    using (var pen = new Pen(vien, _hover ? 1.5f : 1.15f)) g.DrawPath(pen, p);
                }

                int dAv = this.Px(42);
                int xAv = this.Px(14);
                int yAv = this.Px(14);
                using (var bAv = new SolidBrush(AppTheme.ChipXanh))
                    g.FillEllipse(bAv, xAv, yAv, dAv, dAv);
                TextRenderer.DrawText(g, "BS", AppTheme.ChuDam, new Rectangle(xAv, yAv, dAv, dAv),
                    AppTheme.Chinh, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                int rightLimit = Width - this.Px(14);
                if (_btnToggleTrangThai.Visible)
                {
                    rightLimit = _btnToggleTrangThai.Left - this.Px(8);
                }
                else
                {
                    string badge = _bs.DangRanh ? "● Rảnh" : "● Bận";
                    (Color bg, Color fg) = _bs.DangRanh
                        ? (Color.FromArgb(220, 252, 231), Color.FromArgb(21, 128, 61))
                        : (AppTheme.ChipCam, AppTheme.CamDam);
                    int wBadge = this.Px(82);
                    var rB = new RectangleF(Width - this.Px(14) - wBadge, this.Px(14), wBadge, this.Px(24));
                    using (var pB = AppTheme.DuongBoGoc(rB, this.Px(6)))
                    using (var bB = new SolidBrush(bg)) g.FillPath(bB, pB);
                    TextRenderer.DrawText(g, badge, AppTheme.ChuNhoDam, Rectangle.Round(rB), fg,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    rightLimit = (int)rB.Left - this.Px(8);
                }

                int xText = xAv + dAv + this.Px(12);
                int wTitle = Math.Max(80, rightLimit - xText);
                TextRenderer.DrawText(g, _bs.HoTen, AppTheme.ChuDam,
                    new Rectangle(xText, this.Px(12), wTitle, this.Px(24)),
                    AppTheme.TieuDeMau, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, $"{_bs.ChuyenKhoa} · {ChuaCoDuLieu(_bs.NoiCongTac)}", AppTheme.ChuNhoDam,
                    new Rectangle(xText, this.Px(37), Width - xText - this.Px(14), this.Px(20)),
                    AppTheme.Chinh, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                string sdt = ChuaCoDuLieu(_bs.SoDienThoaiCongKhai);
                string cchn = _bs.CoSoCchnCongKhai ? ChuaCoDuLieu(_bs.SoCchn) : "Chưa có dữ liệu";
                TextRenderer.DrawText(g, $"SĐT: {sdt} · CCHN: {cchn}", AppTheme.ChuNho,
                    new Rectangle(this.Px(14), this.Px(66), Width - this.Px(28), this.Px(20)),
                    AppTheme.Chu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, $"Đối chiếu {ChuaCoDuLieu(_bs.NgayDoiChieu)} · Nguồn: {ChuaCoDuLieu(_bs.Nguon)}", AppTheme.ChuNho,
                    new Rectangle(this.Px(14), this.Px(89), Width - this.Px(28), this.Px(20)),
                    AppTheme.PhuDam, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class TheTongDaiBenhVienCard : Control, HealthClient.UI.INenChoCon
        {
            private readonly DanhBaBenhVienItem _bv;
            private readonly FlatButton _btnCopy = new();
            private readonly FlatButton _btnWeb = new();
            private bool _hover;

            public void VeNenChoCon(Graphics g, Rectangle vung) => g.Clear(AppTheme.NenTrang);

            public TheTongDaiBenhVienCard(DanhBaBenhVienItem bv, Action onCopy, Action onBook)
            {
                _bv = bv;
                BackColor = AppTheme.Nen;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                _btnCopy.Text = "Sao chép số";
                _btnCopy.Kieu = KieuNut.Vien;
                _btnCopy.BanKinhBo = 8;
                _btnCopy.Font = AppTheme.ChuNhoDam;
                _btnCopy.Click += (_, _) => onCopy();

                _btnWeb.Text = "Mở trang bệnh viện";
                _btnWeb.Kieu = KieuNut.Chinh;
                _btnWeb.BanKinhBo = 8;
                _btnWeb.LucideIcon = LucideIconKind.ExternalLink;
                _btnWeb.Font = AppTheme.ChuNhoDam;
                _btnWeb.Click += (_, _) => onBook();

                Controls.AddRange(new Control[] { _btnCopy, _btnWeb });
                MouseEnter += (_, _) => { _hover = true; Invalidate(); };
                MouseLeave += (_, _) => { _hover = false; Invalidate(); };
                Resize += (_, _) => BoTriNut();
                BoTriNut();
            }

            private void BoTriNut()
            {
                int h = this.Px(34);
                int y = Height - this.Px(12) - h;
                int gap = this.Px(8);
                int wCopy = this.Px(120);
                _btnCopy.Bounds = new Rectangle(this.Px(14), y, wCopy, h);
                _btnWeb.Bounds = new Rectangle(_btnCopy.Right + gap, y, Math.Max(this.Px(140), Width - _btnCopy.Right - gap - this.Px(14)), h);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.Nen);

                Color vien = _hover ? AppTheme.Chinh : AppTheme.Vien;
                var rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
                using (var p = AppTheme.DuongBoGoc(rect, this.Px(12)))
                {
                    using (var b = new SolidBrush(AppTheme.NenTrang)) g.FillPath(b, p);
                    using (var pen = new Pen(vien, _hover ? 1.5f : 1.15f)) g.DrawPath(pen, p);
                }

                bool laMienNam = string.Equals(_bv.KhuVuc, "Miền Nam", StringComparison.OrdinalIgnoreCase);
                int wBadge = this.Px(92);
                var rB = new RectangleF(Width - this.Px(14) - wBadge, this.Px(12), wBadge, this.Px(22));
                using (var pB = AppTheme.DuongBoGoc(rB, this.Px(6)))
                using (var bB = new SolidBrush(laMienNam ? AppTheme.ChipXanh : AppTheme.NenHover)) g.FillPath(bB, pB);
                TextRenderer.DrawText(g, _bv.KhuVuc, AppTheme.ChuNhoDam, Rectangle.Round(rB),
                    laMienNam ? AppTheme.Chinh : AppTheme.ChuPhu,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, _bv.TenBenhVien, AppTheme.ChuDam,
                    new Rectangle(this.Px(14), this.Px(11), Math.Max(100, (int)rB.Left - this.Px(20)), this.Px(24)),
                    AppTheme.TieuDeMau, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, $"Chuyên khoa: {_bv.ChuyenKhoa}", AppTheme.ChuNho,
                    new Rectangle(this.Px(14), this.Px(37), Width - this.Px(28), this.Px(20)),
                    AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, $"Tổng đài công khai: {_bv.SoTongDai}", AppTheme.ChuDam,
                    new Rectangle(this.Px(14), this.Px(60), Width - this.Px(28), this.Px(22)),
                    AppTheme.Chinh, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class TheBenhNhanInboxCard : Control, HealthClient.UI.INenChoCon
        {
            private readonly HoiThoaiBenhNhanItem _item;
            private readonly string _last;
            private readonly FlatButton _btnMo = new();
            private bool _hover;

            public void VeNenChoCon(Graphics g, Rectangle vung) => g.Clear(AppTheme.NenTrang);

            public TheBenhNhanInboxCard(HoiThoaiBenhNhanItem item, string last, Action onOpen)
            {
                _item = item;
                _last = last;
                Cursor = Cursors.Hand;
                BackColor = AppTheme.Nen;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                _btnMo.Text = "Mở hội thoại";
                _btnMo.Kieu = KieuNut.Chinh;
                _btnMo.BanKinhBo = 7;
                _btnMo.MuiTen = true;
                _btnMo.Font = AppTheme.ChuNhoDam;
                _btnMo.Click += (_, _) => onOpen();
                Controls.Add(_btnMo);

                MouseDown += (_, _) => onOpen();
                MouseEnter += (_, _) => { _hover = true; Invalidate(); };
                MouseLeave += (_, _) => { _hover = false; Invalidate(); };
                Resize += (_, _) => _btnMo.Bounds = new Rectangle(Width - this.Px(162), (Height - this.Px(34)) / 2, this.Px(146), this.Px(34));
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.Nen);

                var r = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
                using (var p = AppTheme.DuongBoGoc(r, this.Px(11)))
                {
                    using (var b = new SolidBrush(AppTheme.NenTrang)) g.FillPath(b, p);
                    using (var pen = new Pen(_hover ? AppTheme.Chinh : AppTheme.Vien, _hover ? 1.5f : 1.15f)) g.DrawPath(pen, p);
                }

                string tag = _item.PhieuKhaoSat != null ? "Kèm phiếu A–F" : "Tin nhắn";
                var rB = new RectangleF(Width - this.Px(276), (Height - this.Px(24)) / 2f, this.Px(104), this.Px(24));
                using (var pB = AppTheme.DuongBoGoc(rB, this.Px(6)))
                using (var bB = new SolidBrush(_item.PhieuKhaoSat != null ? AppTheme.ChipMint : AppTheme.NenHover)) g.FillPath(bB, pB);
                TextRenderer.DrawText(g, tag, AppTheme.ChuNhoDam, Rectangle.Round(rB),
                    _item.PhieuKhaoSat != null ? AppTheme.PhuDam : AppTheme.ChuPhu,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                int wTextInbox = Math.Max(120, (int)rB.Left - this.Px(28));
                TextRenderer.DrawText(g, $"{_item.TenBenhNhan} · Chuyên khoa {_item.ChuyenKhoa}", AppTheme.ChuDam,
                    new Rectangle(this.Px(16), this.Px(14), wTextInbox, this.Px(24)),
                    AppTheme.TieuDeMau, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, _last, AppTheme.ChuThuong,
                    new Rectangle(this.Px(16), this.Px(46), wTextInbox, this.Px(26)),
                    AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class BongBongChat : Control
        {
            private static readonly Font FontMeta = new("Segoe UI", 8.2F);
            private readonly TinNhanTuVanItem _msg;
            private readonly bool _laCuaToi;

            public BongBongChat(TinNhanTuVanItem msg, bool laCuaToi)
            {
                _msg = msg;
                _laCuaToi = laCuaToi;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            public int TinhChieuCao(int wTong)
            {
                int wBox = Math.Max(160, (int)(wTong * 0.68) - this.Px(24));
                int hTxt = ChuThoang.DoCao(_msg.NoiDung, AppTheme.ChuThuong, wBox, this.Px(4), 0);
                return hTxt + this.Px(38);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                int wBox = Math.Min(Width - this.Px(24), Math.Max(this.Px(180), (int)(Width * 0.68)));
                int x = _laCuaToi ? Width - wBox - this.Px(6) : this.Px(6);
                var r = new RectangleF(x, 1, wBox, Height - 2);

                Color bg = _laCuaToi ? AppTheme.Chinh : AppTheme.Nen;
                Color fg = _laCuaToi ? Color.White : AppTheme.Chu;
                Color sub = _laCuaToi ? Color.FromArgb(207, 224, 247) : AppTheme.ChuPhu;

                using var p = AppTheme.DuongBoGoc(r, this.Px(11));
                using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                if (!_laCuaToi)
                {
                    using var pen = new Pen(AppTheme.Vien, 1f);
                    g.DrawPath(pen, p);
                }

                ChuThoang.Ve(g, _msg.NoiDung, AppTheme.ChuThuong,
                    new Rectangle(x + this.Px(14), this.Px(8), wBox - this.Px(28), Height - this.Px(28)),
                    fg, this.Px(4), 0);

                string meta = $"{_msg.NguoiGui} · {_msg.ThoiGian:HH:mm}" + (_msg.TinCho ? " · Tin chờ" : string.Empty);
                TextRenderer.DrawText(g, meta, FontMeta,
                    new Rectangle(x + this.Px(14), Height - this.Px(21), wBox - this.Px(28), this.Px(16)),
                    sub, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class TheLichTaiKhamBacSiCard : Control, HealthClient.UI.INenChoCon
        {
            private readonly LichNhacTaiKhamItem _item;
            private readonly FlatButton _btnDoiGio = new();
            private readonly FlatButton _btnHuy = new();
            private bool _hover;
            private static readonly Font FontTag = new("Segoe UI", 8.2F, FontStyle.Bold);

            public void VeNenChoCon(Graphics g, Rectangle vung) => g.Clear(AppTheme.NenTrang);

            public TheLichTaiKhamBacSiCard(LichNhacTaiKhamItem item, Action onDoiGio, Action onHuyLich)
            {
                _item = item;
                BackColor = AppTheme.Nen;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                bool daHuy = string.Equals(item.TrangThai, "DaHuy", StringComparison.OrdinalIgnoreCase);
                bool daKham = item.DaHoanThanh || string.Equals(item.TrangThai, "DaKham", StringComparison.OrdinalIgnoreCase);

                _btnDoiGio.Text = "Đổi giờ";
                _btnDoiGio.Kieu = KieuNut.Vien;
                _btnDoiGio.BanKinhBo = 7;
                _btnDoiGio.Font = AppTheme.ChuNhoDam;
                _btnDoiGio.MauChuTuyChinh = Color.FromArgb(15, 118, 110);
                _btnDoiGio.Visible = !daHuy && !daKham;
                _btnDoiGio.Click += (_, _) => onDoiGio();

                _btnHuy.Text = "Hủy lịch";
                _btnHuy.Kieu = KieuNut.Vien;
                _btnHuy.BanKinhBo = 7;
                _btnHuy.Font = AppTheme.ChuNhoDam;
                _btnHuy.MauChuTuyChinh = Color.FromArgb(185, 28, 28);
                _btnHuy.Visible = !daHuy && !daKham;
                _btnHuy.Click += (_, _) => onHuyLich();

                Controls.AddRange(new Control[] { _btnDoiGio, _btnHuy });
                MouseEnter += (_, _) => { _hover = true; Invalidate(); };
                MouseLeave += (_, _) => { _hover = false; Invalidate(); };
                Resize += (_, _) => BoTriNut();
                BoTriNut();
            }

            private void BoTriNut()
            {
                int h = this.Px(34);
                int y = (Height - h) / 2;
                int xRight = Width - this.Px(14);
                if (_btnHuy.Visible)
                {
                    int wHuy = this.Px(88);
                    _btnHuy.Bounds = new Rectangle(xRight - wHuy, y, wHuy, h);
                    xRight = _btnHuy.Left - this.Px(8);
                }
                if (_btnDoiGio.Visible)
                {
                    int wDoi = this.Px(90);
                    _btnDoiGio.Bounds = new Rectangle(xRight - wDoi, y, wDoi, h);
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.Nen);

                Color mauTeal = Color.FromArgb(15, 118, 110);
                var r = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
                using (var p = AppTheme.DuongBoGoc(r, this.Px(11)))
                {
                    using (var b = new SolidBrush(AppTheme.NenTrang)) g.FillPath(b, p);
                    using (var pen = new Pen(_hover ? mauTeal : AppTheme.Vien, _hover ? 1.5f : 1.15f)) g.DrawPath(pen, p);
                }

                var rDate = new RectangleF(this.Px(14), (Height - this.Px(58)) / 2f, this.Px(64), this.Px(58));
                using (var pD = AppTheme.DuongBoGoc(rDate, this.Px(8)))
                using (var bD = new SolidBrush(AppTheme.ChipMint)) g.FillPath(bD, pD);
                TextRenderer.DrawText(g, _item.ThoiGian.ToString("dd/MM"), AppTheme.ChuDam,
                    new Rectangle((int)rDate.X, (int)rDate.Y + this.Px(6), (int)rDate.Width, this.Px(22)), mauTeal,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, _item.ThoiGian.ToString("HH:mm"), AppTheme.ChuNhoDam,
                    new Rectangle((int)rDate.X, (int)rDate.Y + this.Px(30), (int)rDate.Width, this.Px(20)), mauTeal,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                int xTxt = (int)rDate.Right + this.Px(14);
                int xLimit = (_btnDoiGio.Visible ? _btnDoiGio.Left : (_btnHuy.Visible ? _btnHuy.Left : Width)) - this.Px(14);
                int wTxt = Math.Max(140, xLimit - xTxt);

                string tenBn = string.IsNullOrWhiteSpace(_item.HoTenUser) ? _item.UserTenDangNhap : $"{_item.HoTenUser} (@{_item.UserTenDangNhap})";

                string badgeText;
                Color badgeFg;
                Color badgeBg;
                if (string.Equals(_item.TrangThai, "DaHuy", StringComparison.OrdinalIgnoreCase))
                {
                    badgeText = "Đã hủy";
                    badgeFg = Color.FromArgb(100, 116, 139);
                    badgeBg = Color.FromArgb(241, 245, 249);
                }
                else if (_item.DaHoanThanh || string.Equals(_item.TrangThai, "DaKham", StringComparison.OrdinalIgnoreCase))
                {
                    badgeText = "Đã khám";
                    badgeFg = Color.FromArgb(21, 128, 61);
                    badgeBg = Color.FromArgb(220, 252, 231);
                }
                else
                {
                    double phutQua = (DateTime.Now - _item.ThoiGian).TotalMinutes;
                    if (phutQua > 15)
                    {
                        badgeText = "Quá giờ hẹn";
                        badgeFg = Color.FromArgb(185, 28, 28);
                        badgeBg = Color.FromArgb(254, 242, 242);
                    }
                    else if (phutQua >= 0)
                    {
                        badgeText = "Đến giờ khám";
                        badgeFg = Color.FromArgb(30, 64, 175);
                        badgeBg = Color.FromArgb(239, 246, 255);
                    }
                    else if (_item.ThoiGian.Date == DateTime.Today)
                    {
                        badgeText = "Hôm nay";
                        badgeFg = Color.FromArgb(15, 118, 110);
                        badgeBg = AppTheme.ChipMint;
                    }
                    else
                    {
                        badgeText = "Sắp tới";
                        badgeFg = Color.FromArgb(30, 64, 175);
                        badgeBg = Color.FromArgb(239, 246, 255);
                    }
                }

                int wBadge = TextRenderer.MeasureText(g, badgeText, FontTag, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(16);
                var rB = new Rectangle(xLimit - wBadge, this.Px(12), wBadge, this.Px(22));
                using (var pB = AppTheme.DuongBoGoc(rB, this.Px(5)))
                using (var bB = new SolidBrush(badgeBg)) g.FillPath(bB, pB);
                TextRenderer.DrawText(g, badgeText, FontTag, rB, badgeFg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                int wTen = Math.Max(100, rB.Left - xTxt - this.Px(10));
                TextRenderer.DrawText(g, $"Bệnh nhân: {tenBn}", AppTheme.ChuNhoDam,
                    new Rectangle(xTxt, this.Px(12), wTen, this.Px(22)), mauTeal,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, _item.TieuDe, AppTheme.ChuDam,
                    new Rectangle(xTxt, this.Px(37), wTxt, this.Px(23)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                string diaDiem = string.IsNullOrWhiteSpace(_item.DiaDiem) ? "Địa điểm: Theo lịch phòng khám" : $"Địa điểm: {_item.DiaDiem}";
                TextRenderer.DrawText(g, diaDiem, AppTheme.ChuNho,
                    new Rectangle(xTxt, this.Px(62), wTxt, this.Px(20)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class HopThoaiDatLichTaiKhamBacSi : Form
        {
            private readonly string _tenBenhNhan;
            private readonly string _tenDangNhap;
            private readonly bool _laChinhSua;
            private readonly ONhapBoGoc _txtTieuDe = new() { PlaceholderText = "VD: Tái khám kiểm tra triệu chứng & đơn thuốc" };
            private readonly ONhapBoGoc _txtDiaDiem = new() { PlaceholderText = "VD: Phòng khám Nội tổng quát - Tầng 2" };
            private readonly ONhapBoGoc _txtNgay = new() { PlaceholderText = "dd/MM/yyyy" };
            private readonly ONhapBoGoc _txtGio = new() { PlaceholderText = "HH:mm" };
            private readonly FlatButton _btnLuu = new();
            private readonly FlatButton _btnHuy = new();

            public DateTime ThoiGianChon { get; private set; }
            public string TieuDeChon { get; private set; } = string.Empty;
            public string DiaDiemChon { get; private set; } = string.Empty;

            public HopThoaiDatLichTaiKhamBacSi(string tenBenhNhan, string tenDangNhap, LichNhacTaiKhamItem? banCu = null)
            {
                _tenBenhNhan = string.IsNullOrWhiteSpace(tenBenhNhan) ? tenDangNhap : tenBenhNhan;
                _tenDangNhap = tenDangNhap;
                _laChinhSua = banCu != null;

                Text = _laChinhSua ? "Đổi giờ lịch tái khám" : "Đặt lịch nhắc tái khám cho bệnh nhân";
                AutoScaleMode = AutoScaleMode.None;
                FormBorderStyle = FormBorderStyle.None;
                StartPosition = FormStartPosition.CenterParent;
                ShowInTaskbar = false;
                BackColor = AppTheme.NenTrang;
                Font = AppTheme.ChuThuong;
                DoubleBuffered = true;

                int w = this.Px(460);
                int pad = this.Px(24);
                int wIn = w - pad * 2;
                int half = (wIn - this.Px(12)) / 2;

                DateTime macDinh = banCu != null
                    ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(banCu.ThoiGian)
                    : DateTime.Now.Date.AddDays(7).AddHours(8).AddMinutes(30);
                _txtNgay.Text = macDinh.ToString("dd/MM/yyyy");
                _txtGio.Text = macDinh.ToString("HH:mm");
                if (banCu != null)
                {
                    _txtTieuDe.Text = banCu.TieuDe;
                    _txtDiaDiem.Text = banCu.DiaDiem;
                }

                _txtTieuDe.Bounds = new Rectangle(pad, this.Px(126), wIn, this.Px(38));
                _txtDiaDiem.Bounds = new Rectangle(pad, _txtTieuDe.Bottom + this.Px(28), wIn, this.Px(38));
                _txtNgay.Bounds = new Rectangle(pad, _txtDiaDiem.Bottom + this.Px(28), half, this.Px(38));
                _txtGio.Bounds = new Rectangle(pad + half + this.Px(12), _txtDiaDiem.Bottom + this.Px(28), wIn - half - this.Px(12), this.Px(38));

                int yNhanh = _txtNgay.Bottom + this.Px(10);
                int gapNhanh = this.Px(8);
                int wNhanh1 = this.Px(90);
                int wNhanh2 = this.Px(148);
                int wNhanh3 = wIn - wNhanh1 - wNhanh2 - gapNhanh * 2;
                FlatButton TaoNutMoc(string nhan, int xNh, int wNh, Func<DateTime> layDt)
                {
                    var b = new FlatButton
                    {
                        Text = nhan,
                        Kieu = KieuNut.Vien,
                        BanKinhBo = 6,
                        Font = AppTheme.ChuNho,
                        Bounds = new Rectangle(xNh, yNhanh, wNh, this.Px(28))
                    };
                    b.Click += (_, _) =>
                    {
                        DateTime chon = layDt();
                        _txtNgay.Text = chon.ToString("dd/MM/yyyy");
                        _txtGio.Text = chon.ToString("HH:mm");
                    };
                    return b;
                }
                var btn15Phut = TaoNutMoc("+15 phút", pad, wNhanh1, () => DateTime.Now.AddMinutes(15));
                var btnNgayMai = TaoNutMoc("Ngày mai 08:30", pad + wNhanh1 + gapNhanh, wNhanh2, () => DateTime.Now.Date.AddDays(1).AddHours(8).AddMinutes(30));
                var btn7Ngay = TaoNutMoc("+7 ngày 08:30", btnNgayMai.Right + gapNhanh, wNhanh3, () => DateTime.Now.Date.AddDays(7).AddHours(8).AddMinutes(30));

                int yBtn = yNhanh + this.Px(46);
                _btnHuy.Text = "Hủy";
                _btnHuy.Kieu = KieuNut.Vien;
                _btnHuy.BanKinhBo = 6;
                _btnHuy.Bounds = new Rectangle(w - pad - this.Px(234), yBtn, this.Px(96), this.Px(38));
                _btnHuy.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

                _btnLuu.Text = _laChinhSua ? "Cập nhật lịch" : "Đặt lịch hẹn";
                _btnLuu.Kieu = KieuNut.Chinh;
                _btnLuu.MauNenTuyChinh = Color.FromArgb(15, 118, 110);
                _btnLuu.MauNenHoverTuyChinh = Color.FromArgb(17, 94, 89);
                _btnLuu.BanKinhBo = 6;
                _btnLuu.Bounds = new Rectangle(w - pad - this.Px(130), yBtn, this.Px(130), this.Px(38));
                _btnLuu.Click += (_, _) => XacNhanLuu();

                ClientSize = new Size(w, _btnLuu.Bottom + this.Px(22));
                Controls.AddRange(new Control[]
                {
                    _txtTieuDe, _txtDiaDiem, _txtNgay, _txtGio,
                    btn15Phut, btnNgayMai, btn7Ngay,
                    _btnHuy, _btnLuu
                });
                AcceptButton = _btnLuu;
                CancelButton = _btnHuy;
            }

            protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
            {
                if (keyData == Keys.Enter &&
                    BoTroNhapLieu.XuLyEnterChuyenO(ActiveControl, new Control[] { _txtTieuDe, _txtDiaDiem, _txtNgay, _txtGio }))
                {
                    return true;
                }
                return base.ProcessCmdKey(ref msg, keyData);
            }

            private void XacNhanLuu()
            {
                if (string.IsNullOrWhiteSpace(_txtTieuDe.Text))
                {
                    HopThoaiThongBao.HienCanhBao(this, "Thiếu nội dung", "Vui lòng nhập nội dung tái khám cần nhắc bệnh nhân.");
                    return;
                }
                if (!DateTime.TryParseExact(
                    $"{_txtNgay.Text.Trim()} {_txtGio.Text.Trim()}",
                    new[] { "dd/MM/yyyy HH:mm", "d/M/yyyy H:mm" },
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AssumeLocal,
                    out DateTime dt))
                {
                    HopThoaiThongBao.HienCanhBao(this, "Sai ngày giờ", "Vui lòng nhập ngày dd/MM/yyyy và giờ HH:mm hợp lệ.");
                    return;
                }

                ThoiGianChon = dt;
                TieuDeChon = _txtTieuDe.Text.Trim();
                DiaDiemChon = _txtDiaDiem.Text.Trim();
                DialogResult = DialogResult.OK;
                Close();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Color mauTeal = Color.FromArgb(15, 118, 110);
                using (var b = new SolidBrush(mauTeal)) g.FillRectangle(b, 0, 0, Width, this.Px(4));
                using (var p = new Pen(AppTheme.VienO, 1.2f)) g.DrawRectangle(p, 0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

                TextRenderer.DrawText(g, _laChinhSua ? "Đổi giờ tái khám" : "Đặt lịch nhắc tái khám", AppTheme.ChuMucLon,
                    new Rectangle(this.Px(24), this.Px(16), Width - this.Px(48), this.Px(30)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                var rBn = new RectangleF(this.Px(24), this.Px(52), Width - this.Px(48), this.Px(42));
                using (var pathBn = AppTheme.DuongBoGoc(rBn, this.Px(8)))
                {
                    using (var bBn = new SolidBrush(Color.FromArgb(240, 253, 250))) g.FillPath(bBn, pathBn);
                    using (var penBn = new Pen(Color.FromArgb(153, 246, 228), 1f)) g.DrawPath(penBn, pathBn);
                }
                TextRenderer.DrawText(g, $"Bệnh nhân đang tư vấn: {_tenBenhNhan} (@{_tenDangNhap})", AppTheme.ChuNhoDam,
                    Rectangle.Round(new RectangleF(rBn.X + this.Px(12), rBn.Y, rBn.Width - this.Px(24), rBn.Height)),
                    mauTeal, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                void Nhan(string t, Control c) =>
                    TextRenderer.DrawText(g, t, AppTheme.ChuNhoDam,
                        new Rectangle(c.Left, c.Top - this.Px(20), c.Width, this.Px(19)), AppTheme.ChuPhu,
                        TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.NoPrefix);

                Nhan("Nội dung tái khám *", _txtTieuDe);
                Nhan("Bệnh viện / Phòng khám", _txtDiaDiem);
                Nhan("Ngày hẹn (dd/MM/yyyy)", _txtNgay);
                Nhan("Giờ nhắc (HH:mm)", _txtGio);
            }
        }

        // Hop thoai doi ten hien thi bac si
        private sealed class HopThoaiDoiTenBacSi : Form
        {
            private readonly ONhapBoGoc _txtTen = new() { PlaceholderText = "Ví dụ: BS. Nguyễn Văn An (để trống để tự đặt theo chuyên khoa)" };
            public string? TenHienThiMoi => string.IsNullOrWhiteSpace(_txtTen.Text) ? null : _txtTen.Text.Trim();

            public HopThoaiDoiTenBacSi(string? tenHienTai)
            {
                Text = "Đổi tên hiển thị tư vấn";
                FormBorderStyle = FormBorderStyle.FixedDialog;
                StartPosition = FormStartPosition.CenterParent;
                MaximizeBox = false;
                MinimizeBox = false;
                BackColor = AppTheme.NenTrang;
                AutoScaleMode = AutoScaleMode.Dpi;
                ClientSize = new Size(this.Px(460), this.Px(218));

                int pad = this.Px(20);
                int wIn = ClientSize.Width - pad * 2;

                var lblHead = new Label
                {
                    AutoSize = false, UseMnemonic = false,
                    Text = "Tên hiển thị của bác sĩ khi tư vấn & đặt lịch",
                    Font = AppTheme.ChuMuc, ForeColor = AppTheme.TieuDeMau, BackColor = AppTheme.NenTrang,
                    Bounds = new Rectangle(pad, this.Px(16), wIn, this.Px(24))
                };
                var lblSub = new Label
                {
                    AutoSize = false, UseMnemonic = false,
                    Text = "Để trống nếu muốn tự động dùng tên theo chuyên khoa của bệnh nhân (VD: Bác sĩ Tim mạch).",
                    Font = AppTheme.ChuNho, ForeColor = AppTheme.ChuPhu, BackColor = AppTheme.NenTrang,
                    Bounds = new Rectangle(pad, lblHead.Bottom + this.Px(4), wIn, this.Px(34))
                };
                _txtTen.Text = tenHienTai ?? string.Empty;
                _txtTen.Bounds = new Rectangle(pad, lblSub.Bottom + this.Px(10), wIn, this.Px(38));

                var btnLuu = new FlatButton
                {
                    Text = "Lưu thay đổi", Kieu = KieuNut.Chinh, BanKinhBo = 8, Font = AppTheme.ChuNut,
                    Bounds = new Rectangle(pad + wIn - this.Px(136), _txtTen.Bottom + this.Px(18), this.Px(136), this.Px(36))
                };
                btnLuu.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };

                var btnHuy = new FlatButton
                {
                    Text = "Hủy", Kieu = KieuNut.Vien, BanKinhBo = 8, Font = AppTheme.ChuNut,
                    Bounds = new Rectangle(btnLuu.Left - this.Px(10) - this.Px(88), btnLuu.Top, this.Px(88), this.Px(36))
                };
                btnHuy.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

                Controls.AddRange(new Control[] { lblHead, lblSub, _txtTen, btnHuy, btnLuu });
                AcceptButton = btnLuu;
                CancelButton = btnHuy;
            }
        }
    }
}
