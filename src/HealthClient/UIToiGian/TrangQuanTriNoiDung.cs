using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using HealthClient.Services;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Man 14: Quan tri noi dung y khoa (ContentAdmin, SystemAdmin) gom 5 tab CRUD:
    /// Benh | Trieu chung | Thuoc | Bac si | FAQ (khong lam Dashboard bieu do).
    /// </summary>
    internal sealed class TrangQuanTriNoiDung : UserControl, ITrang, ICoOverlay
    {
        private readonly FrmVo _shell;
        private readonly KhungChucNangTrai _khung;
        private readonly Panel _vungNoiDung;

        private readonly Label _lblTieuDe = new();
        private readonly Label _lblVaiTro = new();
        private readonly TabSwitch _tabs;
        private readonly OChonTimKiem _oTim = new();
        private readonly FlatButton _btnThemMoi = new();
        private readonly FlatButton _btnLuu = new();
        private readonly FlatButton _btnXoa = new();

        private readonly TheBoGocPanel _cardDanhSach = new();
        private readonly KhungCuonMuot _cuonDanhSach = new();
        private readonly PanelMuot _noiDungDs = new();

        private readonly TheBoGocPanel _cardChiTiet = new();
        private readonly KhungCuonMuot _cuonChiTiet = new();
        private readonly PanelMuot _noiDungChiTiet = new();

        // Du lieu CRUD phien
        private sealed class BenhCrudItem
        {
            public int Id { get; set; }
            public string TenBenh { get; set; } = string.Empty;
            public string TenNhom { get; set; } = "Hô hấp";
            public string MaIcd { get; set; } = string.Empty;
            public string MucDoPhoBien { get; set; } = "Thường gặp";
            public int SoTrieuChungDu { get; set; } = 3;
            public string ChuyenKhoa { get; set; } = string.Empty;
            public string TongQuan { get; set; } = string.Empty;
            public string KhiNaoDiKham { get; set; } = string.Empty;
            public string Nguon { get; set; } = string.Empty;
            public string NgayTruyCap { get; set; } = DateTime.Now.ToString("dd/MM/yyyy");
        }

        private sealed class TrieuChungCrudItem
        {
            public int Id { get; set; }
            public string Ten { get; set; } = string.Empty;
            public string TenNhom { get; set; } = "Hô hấp";
            public int MucNguyHiem { get; set; }
            public string TuDongNghia { get; set; } = string.Empty;
            public string HuongDanSoCuu { get; set; } = string.Empty;
            public string MoTa { get; set; } = string.Empty;
        }

        private sealed class ThuocCrudItem
        {
            public int Id { get; set; }
            public string TenThuoc { get; set; } = string.Empty;
            public string HoatChat { get; set; } = string.Empty;
            public string DangBaoChe { get; set; } = string.Empty;
            public bool CanKeDon { get; set; }
            public string CongDung { get; set; } = string.Empty;
            public string ChongChiDinh { get; set; } = string.Empty;
            public string TuKhoaDiUng { get; set; } = string.Empty;
            public string Nguon { get; set; } = string.Empty;
            public string NgayTruyCap { get; set; } = DateTime.Now.ToString("dd/MM/yyyy");
        }

        private sealed class BacSiCrudItem
        {
            public int Id { get; set; }
            public string HoTen { get; set; } = string.Empty;
            public string ChuyenKhoa { get; set; } = string.Empty;
            public string ChucVu { get; set; } = string.Empty;
            public string NoiCongTac { get; set; } = string.Empty;
            public string SdtCongKhai { get; set; } = string.Empty;
            public string SoCchn { get; set; } = string.Empty;
            public bool DangRanh { get; set; } = true;
            public bool LaBacSiHeThong { get; set; } = true;
            public bool IsPublished { get; set; } = true;
            public string LinkDatKham { get; set; } = string.Empty;
            public string NgayDoiChieu { get; set; } = DateTime.Now.ToString("dd/MM/yyyy");
            public string Nguon { get; set; } = string.Empty;
        }

        private readonly List<BenhCrudItem> _dsBenh = new();
        private readonly List<TrieuChungCrudItem> _dsTrieuChung = new();
        private readonly List<ThuocCrudItem> _dsThuoc = new();
        private readonly List<BacSiCrudItem> _dsBacSi = new();

        private int _tabHienTai;
        private int _selectedId = -1;
        private bool _dangThemMoi;
        private bool _dangBoTri;

        // Controls trong form chi tiet (khoi tao tai su dung)
        private readonly ONhapBoGoc _f1 = new();
        private readonly ONhapBoGoc _f2 = new();
        private readonly ONhapBoGoc _f3 = new();
        private readonly ONhapBoGoc _f4 = new();
        private readonly ONhapBoGoc _f5 = new() { Multiline = true, ScrollBars = ScrollBars.Vertical };
        private readonly ONhapBoGoc _f6 = new() { Multiline = true, ScrollBars = ScrollBars.Vertical };
        private readonly ONhapBoGoc _f7 = new();
        private readonly ONhapBoGoc _f8 = new();
        private readonly ONhapSoBoGoc _fSo = new() { MinValue = 1, MaxValue = 15, Decimals = 0, DefaultWhenEmpty = 3 };
        private readonly OChonBoGoc _cbo1 = new();
        private readonly OChonBoGoc _cbo2 = new();
        private readonly OTich _chk1 = new();
        private readonly OTich _chk2 = new();
        private readonly OTich _chkThongBao = new();
        private readonly Label _lblFormTitle = new();
        private readonly Label _lblTrangThai = new();
        private readonly List<(string Label, Control Ctrl, bool Tall)> _truongForm = new();

        public IButtonControl? NutMacDinh => _btnLuu;
        public FormField? OBatDau => null;

        public TrangQuanTriNoiDung(FrmVo shell, int tabMacDinh = 0)
        {
            _shell = shell;
            _tabs = _shell.LaSystemAdmin
                ? new TabSwitch("Bệnh", "Triệu chứng", "Thuốc", "Bác sĩ", "FAQ")
                : new TabSwitch("Bệnh", "Triệu chứng", "Thuốc");
            _tabHienTai = Math.Clamp(tabMacDinh, 0, _shell.LaSystemAdmin ? 4 : 2);

            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _khung = new KhungChucNangTrai(_shell, MucMenuTrai.QuanTriNoiDung);
            _vungNoiDung = _khung.NoiDung;

            NapDuLieuTuDanhMuc();
            TaoGiaoDien();

            Controls.Add(_khung);
            _shell.CatalogServerThayDoi += OnCatalogServerThayDoi;
            _vungNoiDung.Resize += (_, _) => BoTri();
            _cuonDanhSach.Resize += (_, _) => BoTriDanhSach();
            _cuonChiTiet.Resize += (_, _) => BoTriForm();

            ChonTab(_tabHienTai);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _shell.CatalogServerThayDoi -= OnCatalogServerThayDoi;
            base.Dispose(disposing);
        }

        private void OnCatalogServerThayDoi()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(OnCatalogServerThayDoi)); } catch { }
                return;
            }
            NapDuLieuTuDanhMuc();
            DungDanhSach();
            if (!_dangThemMoi)
                NapFormTheoMucDangChon();
        }

        public IEnumerable<Control> OverlayHienThi() => _khung.OverlayHienThi();

        internal void ChonTabChoCapture(int tab) => ChonTab(tab);

        private void NapDuLieuTuDanhMuc()
        {
            _dsBenh.Clear();
            _dsTrieuChung.Clear();
            _dsThuoc.Clear();
            _dsBacSi.Clear();

            var nhoms = _shell.TraCuuService.LayDanhSachNhomCoQuan();
            foreach (var b in _shell.TraCuuService.LayTatCaBenh())
            {
                _dsBenh.Add(new BenhCrudItem
                {
                    Id = b.Id,
                    TenBenh = b.TenBenh,
                    TenNhom = b.TenNhom,
                    MaIcd = b.MaIcd,
                    MucDoPhoBien = b.MucDoPhoBien,
                    SoTrieuChungDu = b.SoTrieuChungDu,
                    ChuyenKhoa = b.ChuyenKhoa,
                    TongQuan = b.TongQuan,
                    KhiNaoDiKham = b.KhiNaoDiKham,
                    Nguon = b.Nguon,
                    NgayTruyCap = b.NgayTruyCap
                });
            }

            foreach (var tc in _shell.TraCuuService.LayTatCaTrieuChung())
            {
                string tenNhom = nhoms.FirstOrDefault(n => n.Ma == tc.MaNhom)?.Ten ?? tc.MaNhom;
                _dsTrieuChung.Add(new TrieuChungCrudItem
                {
                    Id = tc.Id,
                    Ten = tc.Ten,
                    TenNhom = tenNhom,
                    MucNguyHiem = tc.MucNguyHiem,
                    TuDongNghia = string.Join(", ", tc.TuDongNghia),
                    HuongDanSoCuu = tc.HuongDanSoCuu,
                    MoTa = tc.MoTa
                });
            }

            foreach (var th in _shell.TraCuuService.LayTatCaThuoc())
            {
                _dsThuoc.Add(new ThuocCrudItem
                {
                    Id = th.Id,
                    TenThuoc = th.TenThuoc,
                    HoatChat = th.HoatChat,
                    DangBaoChe = th.DangBaoChe,
                    CanKeDon = th.CanKeDon,
                    CongDung = th.CongDung,
                    ChongChiDinh = th.ChongChiDinh,
                    TuKhoaDiUng = string.Join(", ", th.TuKhoaDiUng),
                    Nguon = th.Nguon,
                    NgayTruyCap = th.NgayTruyCap
                });
            }

            foreach (var bs in _shell.TraCuuService.LayTatCaBacSi())
            {
                _dsBacSi.Add(new BacSiCrudItem
                {
                    Id = bs.Id,
                    HoTen = bs.HoTen,
                    ChuyenKhoa = bs.ChuyenKhoa,
                    ChucVu = bs.ChucVu,
                    NoiCongTac = bs.NoiCongTac,
                    SdtCongKhai = bs.SoDienThoaiCongKhai,
                    SoCchn = bs.SoCchn,
                    DangRanh = bs.DangRanh,
                    LaBacSiHeThong = bs.LaBacSiAoHeThong,
                    IsPublished = bs.IsPublished,
                    LinkDatKham = bs.LinkDatKham,
                    NgayDoiChieu = bs.NgayDoiChieu,
                    Nguon = bs.Nguon
                });
            }
        }

        private void TaoGiaoDien()
        {
            _lblTieuDe.AutoSize = false;
            _lblTieuDe.UseMnemonic = false;
            _lblTieuDe.Text = "Quản trị nội dung y khoa";
            _lblTieuDe.Font = AppTheme.ChuTieuDeMan;
            _lblTieuDe.ForeColor = AppTheme.TieuDeMau;

            _lblVaiTro.AutoSize = false;
            _lblVaiTro.UseMnemonic = false;
            _lblVaiTro.Text = $"Vai trò hiện tại: {_shell.VaiTroHienTai} · Mọi thay đổi bắt buộc ghi rõ nguồn tài liệu công khai.";
            _lblVaiTro.Font = AppTheme.ChuPhuRo;
            _lblVaiTro.ForeColor = AppTheme.ChuPhu;

            _tabs.CanGiuaTheoChu = false;
            _tabs.VeDuongKeDay = true;
            _tabs.DatChiSoKhongTruot(_tabHienTai);
            _tabs.DuocChon += ChonTab;

            _oTim.PlaceholderText = "Tìm trong danh mục hiện tại...";
            _oTim.BanKinhBo = 8;
            _oTim.TextChanged += (_, _) => DungDanhSach();

            _btnThemMoi.Text = "+ Thêm mới";
            _btnThemMoi.Kieu = KieuNut.Chinh;
            _btnThemMoi.BanKinhBo = 8;
            _btnThemMoi.Font = AppTheme.ChuNhoDam;
            _btnThemMoi.Click += (_, _) => BatCheDoThemMoi();

            _btnLuu.Text = "Lưu thay đổi";
            _btnLuu.Kieu = KieuNut.Vien;
            _btnLuu.BanKinhBo = 8;
            _btnLuu.LucideIcon = LucideIconKind.Check;
            _btnLuu.Font = AppTheme.ChuNhoDam;
            _btnLuu.Click += async (_, _) => await LuuMucAsync();

            _btnXoa.Text = "Xóa";
            _btnXoa.Kieu = KieuNut.DoSang;
            _btnXoa.BanKinhBo = 8;
            _btnXoa.LucideIcon = LucideIconKind.Trash2;
            _btnXoa.Font = AppTheme.ChuNhoDam;
            _btnXoa.Click += async (_, _) => await XoaMucAsync();

            _cardDanhSach.BackColor = AppTheme.NenTrang;
            _cardDanhSach.BanKinh = 12;
            _cuonDanhSach.BackColor = AppTheme.NenTrang;
            _noiDungDs.BackColor = AppTheme.NenTrang;
            _cuonDanhSach.Controls.Add(_noiDungDs);
            _cardDanhSach.Controls.Add(_cuonDanhSach);

            _cardChiTiet.BackColor = AppTheme.NenTrang;
            _cardChiTiet.BanKinh = 12;
            _cuonChiTiet.BackColor = AppTheme.NenTrang;
            _noiDungChiTiet.BackColor = AppTheme.NenTrang;
            _cuonChiTiet.Controls.Add(_noiDungChiTiet);
            _noiDungChiTiet.Paint += (_, e) => VeNhanForm(e.Graphics);

            _lblFormTitle.AutoSize = false;
            _lblFormTitle.UseMnemonic = false;
            _lblFormTitle.Font = AppTheme.ChuTieuDeThe;
            _lblFormTitle.ForeColor = AppTheme.TieuDeMau;

            _lblTrangThai.AutoSize = false;
            _lblTrangThai.UseMnemonic = false;
            _lblTrangThai.Font = AppTheme.ChuNho;
            _lblTrangThai.ForeColor = AppTheme.PhuDam;

            _chkThongBao.Text = "Phát thông báo hệ thống tới người dùng";
            _chkThongBao.Font = AppTheme.ChuNhoDam;
            _chkThongBao.ForeColor = AppTheme.Chinh;
            _chkThongBao.BackColor = AppTheme.NenTrang;

            _cardChiTiet.Controls.Add(_cuonChiTiet);

            _vungNoiDung.Controls.AddRange(new Control[]
            {
                _lblTieuDe, _lblVaiTro, _tabs, _oTim,
                _btnThemMoi, _btnLuu, _btnXoa,
                _cardDanhSach, _cardChiTiet
            });
        }

        private void ChonTab(int tab)
        {
            _tabHienTai = Math.Clamp(tab, 0, _shell.LaSystemAdmin ? 4 : 2);
            if (_tabs.ChiSo != _tabHienTai)
                _tabs.DatChiSoKhongTruot(_tabHienTai);
            _dangThemMoi = false;
            _chkThongBao.Checked = false;
            _selectedId = LayIdDauTienCuaTab(_tabHienTai);
            _lblTrangThai.Text = string.Empty;
            _cuonDanhSach.HuyCuonMuot();
            _cuonChiTiet.HuyCuonMuot();
            _cuonDanhSach.AutoScrollPosition = Point.Empty;
            _cuonChiTiet.AutoScrollPosition = Point.Empty;

            _vungNoiDung.SuspendLayout();
            try
            {
                HieuUngChuyen.KhoaVe(_cardDanhSach, () => DungDanhSach());
                HieuUngChuyen.KhoaVe(_cardChiTiet, () => NapFormTheoMucDangChon());
                BoTri();
            }
            finally
            {
                _vungNoiDung.ResumeLayout(true);
            }
        }

        private int LayIdDauTienCuaTab(int tab) => tab switch
        {
            0 => _dsBenh.FirstOrDefault()?.Id ?? -1,
            1 => _dsTrieuChung.FirstOrDefault()?.Id ?? -1,
            2 => _dsThuoc.FirstOrDefault()?.Id ?? -1,
            3 => _dsBacSi.FirstOrDefault()?.Id ?? -1,
            _ => _shell.KhoFaqHeThong.DanhSach.FirstOrDefault()?.Id ?? -1
        };

        private void BatCheDoThemMoi()
        {
            _dangThemMoi = true;
            _selectedId = -1;
            _lblTrangThai.Text = "Đang ở chế độ thêm mới — nhập các mục dấu * đỏ rồi bấm Lưu thay đổi.";
            DungDanhSach();
            NapFormTheoMucDangChon();
        }

        private void DungDanhSach()
        {
            _noiDungDs.SuspendLayout();
            try
            {
                foreach (Control old in _noiDungDs.Controls) old.Dispose();
                _noiDungDs.Controls.Clear();

                string q = _oTim.Text.Trim();
                var rows = new List<(int Id, string TieuDe, string Phu, string Badge, Color MauBadge, Color NenBadge)>();

                if (_tabHienTai == 0)
                {
                    foreach (var b in _dsBenh.Where(x => string.IsNullOrEmpty(q) || x.TenBenh.Contains(q, StringComparison.OrdinalIgnoreCase) || x.ChuyenKhoa.Contains(q, StringComparison.OrdinalIgnoreCase)))
                    {
                        string phu = string.IsNullOrWhiteSpace(b.ChuyenKhoa) ||
                                     string.Equals(b.TenNhom.Trim(), b.ChuyenKhoa.Trim(), StringComparison.OrdinalIgnoreCase)
                            ? $"{b.TenNhom} · Đủ {b.SoTrieuChungDu} TC"
                            : $"{b.TenNhom} · {b.ChuyenKhoa} · Đủ {b.SoTrieuChungDu} TC";
                        rows.Add((b.Id, b.TenBenh, phu, b.MucDoPhoBien, AppTheme.Chinh, AppTheme.ChipXanh));
                    }
                }
                else if (_tabHienTai == 1)
                {
                    foreach (var s in _dsTrieuChung.Where(x => string.IsNullOrEmpty(q) || x.Ten.Contains(q, StringComparison.OrdinalIgnoreCase) || x.TuDongNghia.Contains(q, StringComparison.OrdinalIgnoreCase)))
                    {
                        (Color fg, Color bg, string lbl) = s.MucNguyHiem switch
                        {
                            2 => (AppTheme.Loi, Color.FromArgb(254, 226, 226), "Mức 2"),
                            1 => (AppTheme.CamDam, Color.FromArgb(255, 247, 237), "Mức 1"),
                            _ => (AppTheme.ChuPhu, AppTheme.NenHover, "Mức 0")
                        };
                        rows.Add((s.Id, s.Ten, $"{s.TenNhom} · Đồng nghĩa: {(string.IsNullOrWhiteSpace(s.TuDongNghia) ? "Không" : s.TuDongNghia)}", lbl, fg, bg));
                    }
                }
                else if (_tabHienTai == 2)
                {
                    foreach (var m in _dsThuoc.Where(x => string.IsNullOrEmpty(q) || x.TenThuoc.Contains(q, StringComparison.OrdinalIgnoreCase) || x.HoatChat.Contains(q, StringComparison.OrdinalIgnoreCase)))
                        rows.Add((m.Id, m.TenThuoc, $"{m.HoatChat} · {m.Nguon}", m.CanKeDon ? "Theo đơn" : "Không kê đơn", m.CanKeDon ? AppTheme.CamDam : AppTheme.PhuDam, m.CanKeDon ? AppTheme.ChipCam : AppTheme.ChipMint));
                }
                else if (_tabHienTai == 3)
                {
                    foreach (var d in _dsBacSi.Where(x => string.IsNullOrEmpty(q) || x.HoTen.Contains(q, StringComparison.OrdinalIgnoreCase) || x.ChuyenKhoa.Contains(q, StringComparison.OrdinalIgnoreCase)))
                        rows.Add((d.Id, d.HoTen, $"{d.ChuyenKhoa} · {d.NoiCongTac}", d.DangRanh ? "Rảnh" : "Bận", d.DangRanh ? Color.FromArgb(21, 128, 61) : AppTheme.CamDam, d.DangRanh ? Color.FromArgb(220, 252, 231) : AppTheme.ChipCam));
                }
                else
                {
                    foreach (var f in _shell.KhoFaqHeThong.DanhSach.Where(x => string.IsNullOrEmpty(q) || x.CauHoi.Contains(q, StringComparison.OrdinalIgnoreCase) || x.Nhom.Contains(q, StringComparison.OrdinalIgnoreCase)))
                        rows.Add((f.Id, f.CauHoi, f.CauTraLoi, f.Nhom, AppTheme.Chinh, AppTheme.ChipXanh));
                }

                foreach (var r in rows)
                {
                    bool active = !_dangThemMoi && r.Id == _selectedId;
                    var card = new MucDanhSachCrud(r.TieuDe, r.Phu, r.Badge, r.MauBadge, r.NenBadge, active);
                    int idCopy = r.Id;
                    card.Click += (_, _) =>
                    {
                        _dangThemMoi = false;
                        _selectedId = idCopy;
                        DungDanhSach();
                        NapFormTheoMucDangChon();
                    };
                    _noiDungDs.Controls.Add(card);
                }
            }
            finally
            {
                _noiDungDs.ResumeLayout(false);
            }

            BoTriDanhSach();
        }

        private void NapFormTheoMucDangChon()
        {
            _noiDungChiTiet.SuspendLayout();
            try
            {
                _noiDungChiTiet.Controls.Clear();
                _truongForm.Clear();
                _cuonChiTiet.AutoScrollPosition = Point.Empty;
                _noiDungChiTiet.Controls.Add(_lblFormTitle);
                _noiDungChiTiet.Controls.Add(_lblTrangThai);

                _f1.Text = _f2.Text = _f3.Text = _f4.Text = _f5.Text = _f6.Text = _f7.Text = _f8.Text = string.Empty;
                _f1.PlaceholderText = _f2.PlaceholderText = _f3.PlaceholderText = _f4.PlaceholderText = string.Empty;
                _f5.PlaceholderText = _f6.PlaceholderText = _f7.PlaceholderText = _f8.PlaceholderText = string.Empty;
                _fSo.NumericValue = 3;
                _chk1.Text = string.Empty; _chk1.Checked = false;
                _chk2.Text = string.Empty; _chk2.Checked = false;

            string[] tenNhom = { "Hô hấp", "Tiêu hóa", "Da liễu", "Toàn thân", "Tim mạch", "Thần kinh – Đột quỵ", "Cơ xương khớp" };

            if (_tabHienTai == 0)
            {
                var b = _dangThemMoi ? null : _dsBenh.FirstOrDefault(x => x.Id == _selectedId);
                _lblFormTitle.Text = _dangThemMoi ? "Thêm bệnh lý mới" : "Thông tin Bệnh lý";
                _f1.Text = b?.TenBenh ?? string.Empty; _f1.PlaceholderText = "VD: Cảm cúm";
                _cbo1.DatDanhSach(tenNhom, Math.Max(0, Array.IndexOf(tenNhom, b?.TenNhom ?? "Hô hấp")));
                _f2.Text = b?.MaIcd ?? string.Empty; _f2.PlaceholderText = "VD: J11";
                string[] phoBien = { "Rất thường gặp", "Thường gặp", "Ít gặp", "Hiếm gặp" };
                _cbo2.DatDanhSach(phoBien, Math.Max(0, Array.IndexOf(phoBien, b?.MucDoPhoBien ?? "Thường gặp")));
                _fSo.NumericValue = b?.SoTrieuChungDu ?? 3;
                _f3.Text = b?.ChuyenKhoa ?? string.Empty; _f3.PlaceholderText = "VD: Hô hấp";
                _f5.Text = b?.TongQuan ?? string.Empty; _f5.PlaceholderText = "Mô tả tổng quan bệnh lý tham khảo...";
                _f6.Text = b?.KhiNaoDiKham ?? string.Empty; _f6.PlaceholderText = "Dấu hiệu cảnh báo cần đi khám ngay...";
                _f4.Text = b?.Nguon ?? string.Empty; _f4.PlaceholderText = "VD: WHO / Bộ Y tế / Cleveland Clinic";
                _f7.Text = b?.NgayTruyCap ?? DateTime.Now.ToString("dd/MM/yyyy"); _f7.PlaceholderText = "dd/MM/yyyy";

                ThemTruong("Tên bệnh *", _f1);
                ThemTruong("Nhóm cơ quan *", _cbo1);
                ThemTruong("Mã ICD", _f2);
                ThemTruong("Mức độ phổ biến", _cbo2);
                ThemTruong("Số triệu chứng đủ đánh giá *", _fSo);
                ThemTruong("Chuyên khoa *", _f3);
                ThemTruong("Tổng quan tham khảo", _f5, true);
                ThemTruong("Khi nào nên đi khám", _f6, true);
                ThemTruong("Nguồn tài liệu *", _f4);
                ThemTruong("Ngày truy cập nguồn *", _f7);
                ThemTruong(string.Empty, _chkThongBao);
            }
            else if (_tabHienTai == 1)
            {
                var s = _dangThemMoi ? null : _dsTrieuChung.FirstOrDefault(x => x.Id == _selectedId);
                _lblFormTitle.Text = _dangThemMoi ? "Thêm triệu chứng mới" : "Thông tin Triệu chứng & Từ đồng nghĩa";
                _f1.Text = s?.Ten ?? string.Empty; _f1.PlaceholderText = "VD: Buồn nôn / Ói";
                _cbo1.DatDanhSach(tenNhom, Math.Max(0, Array.IndexOf(tenNhom, s?.TenNhom ?? "Hô hấp")));
                string[] muc = { "0 - Bình thường", "1 - Tiềm ẩn nguy cơ", "2 - Nguy hiểm cao" };
                _cbo2.DatDanhSach(muc, Math.Clamp(s?.MucNguyHiem ?? 0, 0, 2));
                _f2.Text = s?.TuDongNghia ?? string.Empty; _f2.PlaceholderText = "VD: ói, nôn, mửa (ngăn cách dấu phẩy)";
                _f5.Text = s?.HuongDanSoCuu ?? string.Empty; _f5.PlaceholderText = "Hướng dẫn sơ cứu ban đầu (nếu có cảnh báo)...";
                _f6.Text = s?.MoTa ?? string.Empty; _f6.PlaceholderText = "Mô tả nhận diện triệu chứng...";

                ThemTruong("Tên triệu chứng chuẩn *", _f1);
                ThemTruong("Nhóm cơ quan *", _cbo1);
                ThemTruong("Mức cảnh báo (0 / 1 / 2) *", _cbo2);
                ThemTruong("Từ đồng nghĩa", _f2);
                ThemTruong("Hướng dẫn sơ cứu cơ bản", _f5, true);
                ThemTruong("Mô tả chi tiết", _f6, true);
                ThemTruong(string.Empty, _chkThongBao);
            }
            else if (_tabHienTai == 2)
            {
                var m = _dangThemMoi ? null : _dsThuoc.FirstOrDefault(x => x.Id == _selectedId);
                _lblFormTitle.Text = _dangThemMoi ? "Thêm thuốc tham khảo mới" : "Thông tin Thuốc tham khảo";
                _f1.Text = m?.TenThuoc ?? string.Empty; _f1.PlaceholderText = "VD: Paracetamol";
                _f2.Text = m?.HoatChat ?? string.Empty; _f2.PlaceholderText = "Giữ tên tiếng Anh, VD: Acetaminophen";
                _f3.Text = m?.DangBaoChe ?? string.Empty; _f3.PlaceholderText = "VD: Viên nén 500mg, gói sủi";
                _chk1.Text = "Thuốc kê đơn (cần chỉ định bác sĩ)";
                _chk1.Checked = m?.CanKeDon ?? false;
                _f5.Text = m?.CongDung ?? string.Empty; _f5.PlaceholderText = "Công dụng tham khảo (không ghi liều kê đơn)...";
                _f6.Text = m?.ChongChiDinh ?? string.Empty; _f6.PlaceholderText = "Chống chỉ định & lưu ý thận trọng...";
                _f4.Text = m?.TuKhoaDiUng ?? string.Empty; _f4.PlaceholderText = "Từ khóa đối chiếu dị ứng (VD: Penicillin, Beta-lactam)";
                _f7.Text = m?.Nguon ?? string.Empty; _f7.PlaceholderText = "VD: Cục Quản lý Dược / MedlinePlus";
                _f8.Text = m?.NgayTruyCap ?? DateTime.Now.ToString("dd/MM/yyyy"); _f8.PlaceholderText = "dd/MM/yyyy";

                ThemTruong("Tên thuốc *", _f1);
                ThemTruong("Hoạt chất chính (tiếng Anh) *", _f2);
                ThemTruong("Dạng bào chế", _f3);
                ThemTruong(string.Empty, _chk1);
                ThemTruong("Công dụng tham khảo", _f5, true);
                ThemTruong("Chống chỉ định & Lưu ý", _f6, true);
                ThemTruong("Từ khóa đối chiếu dị ứng", _f4);
                ThemTruong("Nguồn tham khảo *", _f7);
                ThemTruong("Ngày truy cập nguồn *", _f8);
                ThemTruong(string.Empty, _chkThongBao);
            }
            else if (_tabHienTai == 3)
            {
                var d = _dangThemMoi ? null : _dsBacSi.FirstOrDefault(x => x.Id == _selectedId);
                _lblFormTitle.Text = _dangThemMoi ? "Thêm hồ sơ Bác sĩ mới" : "Hồ sơ Bác sĩ công khai & Tư vấn";
                _f1.Text = d?.HoTen ?? string.Empty; _f1.PlaceholderText = "VD: BS. Nguyễn Văn A";

                var nhomCk = _shell.TraCuuService.LayDanhSachNhomCoQuan().Select(n => n.Ten).ToList();
                if (!nhomCk.Contains("Đa khoa", StringComparer.OrdinalIgnoreCase)) nhomCk.Add("Đa khoa");
                string ckHienTai = string.IsNullOrWhiteSpace(d?.ChuyenKhoa) ? "Hô hấp" : d!.ChuyenKhoa.Trim();
                if (!nhomCk.Any(x => string.Equals(x, ckHienTai, StringComparison.OrdinalIgnoreCase)))
                    nhomCk.Add(ckHienTai);
                var dsCk = nhomCk.ToArray();
                int idxCk = Array.FindIndex(dsCk, x => string.Equals(x, ckHienTai, StringComparison.OrdinalIgnoreCase));
                _cbo2.DatDanhSach(dsCk, Math.Max(0, idxCk));

                _f3.Text = d?.NoiCongTac ?? string.Empty; _f3.PlaceholderText = "VD: Bệnh viện Chợ Rẫy TP.HCM";

                string sdtHienTai = d?.SdtCongKhai ?? string.Empty;
                if (string.Equals(sdtHienTai, "Chưa có dữ liệu", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(sdtHienTai, "Không có dữ liệu", StringComparison.OrdinalIgnoreCase))
                    sdtHienTai = string.Empty;
                _f4.Text = sdtHienTai;
                _f4.PlaceholderText = "Không bắt buộc (để trống = Chưa có dữ liệu; không nhập tổng đài BV)";

                string cchnHienTai = d?.SoCchn ?? string.Empty;
                if (string.Equals(cchnHienTai, "Chưa có dữ liệu", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(cchnHienTai, "Không có dữ liệu", StringComparison.OrdinalIgnoreCase))
                    cchnHienTai = string.Empty;
                _f7.Text = cchnHienTai;
                _f7.PlaceholderText = "Tùy chọn (để trống = Chưa có dữ liệu)";

                _cbo1.DatDanhSach(new[] { "Rảnh", "Bận" }, (d?.DangRanh ?? true) ? 0 : 1);
                _chk1.Text = "Bác sĩ hệ thống tiếp nhận tư vấn trực tuyến";
                _chk1.Checked = d?.LaBacSiHeThong ?? true;
                _chk2.Text = "Công bố trên hệ thống";
                _chk2.Checked = d?.IsPublished ?? true;
                _f8.Text = d?.LinkDatKham ?? string.Empty; _f8.PlaceholderText = "Link trang đặt khám / hồ sơ bệnh viện";
                _f5.Text = d?.Nguon ?? string.Empty; _f5.PlaceholderText = "Nguồn đối chiếu công khai (VD: bvchoray.vn)";

                ThemTruong("Họ và tên bác sĩ *", _f1);
                ThemTruong("Chuyên khoa *", _cbo2);
                ThemTruong("Nơi công tác *", _f3);
                ThemTruong("SĐT liên hệ bác sĩ (không bắt buộc)", _f4);
                ThemTruong("Số CCHN (để trống = Chưa có dữ liệu)", _f7);
                ThemTruong("Trạng thái hiện tại", _cbo1);
                ThemTruong(string.Empty, _chk1);
                ThemTruong(string.Empty, _chk2);
                ThemTruong("Link đặt khám / hồ sơ", _f8);
                ThemTruong("Nguồn đối chiếu *", _f5, true);
                ThemTruong(string.Empty, _chkThongBao);
            }
            else
            {
                var f = _dangThemMoi ? null : _shell.KhoFaqHeThong.DanhSach.FirstOrDefault(x => x.Id == _selectedId);
                _lblFormTitle.Text = _dangThemMoi ? "Thêm câu hỏi FAQ mới" : "Quản lý Câu hỏi thường gặp (FAQ)";
                string[] nhomFaq = { "Tài khoản", "Tra cứu", "Bảo mật", "Khẩn cấp", "Liên hệ - Góp ý" };
                _cbo1.DatDanhSach(nhomFaq, Math.Max(0, Array.IndexOf(nhomFaq, f?.Nhom ?? "Tra cứu")));
                _f5.Text = f?.CauHoi ?? string.Empty; _f5.PlaceholderText = "Nhập câu hỏi hiển thị cho người dùng...";
                _f6.Text = f?.CauTraLoi ?? string.Empty; _f6.PlaceholderText = "Nhập câu trả lời tham khảo rõ ràng...";
                _chk1.Text = "Đồng bộ ra màn hình Mở đầu & Trợ giúp / FAQ";
                _chk1.Checked = f?.DongBoTrangDau ?? true;

                ThemTruong("Nhóm câu hỏi *", _cbo1);
                ThemTruong("Nội dung câu hỏi *", _f5, true);
                ThemTruong("Câu trả lời *", _f6, true);
                ThemTruong(string.Empty, _chk1);
                ThemTruong(string.Empty, _chkThongBao);
            }
            }
            finally
            {
                _noiDungChiTiet.ResumeLayout(true);
            }

            BoTriForm();
            _noiDungChiTiet.Invalidate(true);
        }

        private void ThemTruong(string label, Control ctrl, bool tall = false)
        {
            _truongForm.Add((label, ctrl, tall));
            _noiDungChiTiet.Controls.Add(ctrl);
        }

        private async Task LuuMucAsync()
        {
            string doiTuong = _tabHienTai switch
            {
                0 => "Benh",
                1 => "TrieuChung",
                2 => "Thuoc",
                3 => "BacSi",
                _ => "FAQ"
            };

            object? duLieuGui = null;
            Action? applyLocal = null;
            if (_tabHienTai == 0)
            {
                if (string.IsNullOrWhiteSpace(_f1.Text) || string.IsNullOrWhiteSpace(_f3.Text) || string.IsNullOrWhiteSpace(_f4.Text) || string.IsNullOrWhiteSpace(_f7.Text))
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Thiếu thông tin bắt buộc", "Vui lòng nhập đầy đủ Tên bệnh *, Chuyên khoa *, Nguồn tài liệu * và Ngày truy cập nguồn *.");
                    return;
                }
                int soDu = (int)(_fSo.NumericValue ?? 3);
                if (_dangThemMoi)
                {
                    int newId = _dsBenh.Count == 0 ? 1 : _dsBenh.Max(x => x.Id) + 1;
                    var item = new BenhCrudItem
                    {
                        Id = newId,
                        TenBenh = _f1.Text.Trim(),
                        TenNhom = _cbo1.SelectedText,
                        MaIcd = _f2.Text.Trim(),
                        MucDoPhoBien = _cbo2.SelectedText,
                        SoTrieuChungDu = soDu,
                        ChuyenKhoa = _f3.Text.Trim(),
                        TongQuan = _f5.Text.Trim(),
                        KhiNaoDiKham = _f6.Text.Trim(),
                        Nguon = _f4.Text.Trim(),
                        NgayTruyCap = _f7.Text.Trim()
                    };
                    duLieuGui = item;
                    applyLocal = () =>
                    {
                        _dsBenh.Insert(0, item);
                        _selectedId = newId;
                    };
                }
                else
                {
                    var b = _dsBenh.FirstOrDefault(x => x.Id == _selectedId);
                    if (b == null) return;
                    var updated = new BenhCrudItem
                    {
                        Id = b.Id,
                        TenBenh = _f1.Text.Trim(),
                        TenNhom = _cbo1.SelectedText,
                        MaIcd = _f2.Text.Trim(),
                        MucDoPhoBien = _cbo2.SelectedText,
                        SoTrieuChungDu = soDu,
                        ChuyenKhoa = _f3.Text.Trim(),
                        TongQuan = _f5.Text.Trim(),
                        KhiNaoDiKham = _f6.Text.Trim(),
                        Nguon = _f4.Text.Trim(),
                        NgayTruyCap = _f7.Text.Trim()
                    };
                    duLieuGui = updated;
                    applyLocal = () =>
                    {
                        b.TenBenh = updated.TenBenh;
                        b.TenNhom = updated.TenNhom;
                        b.MaIcd = updated.MaIcd;
                        b.MucDoPhoBien = updated.MucDoPhoBien;
                        b.SoTrieuChungDu = updated.SoTrieuChungDu;
                        b.ChuyenKhoa = updated.ChuyenKhoa;
                        b.TongQuan = updated.TongQuan;
                        b.KhiNaoDiKham = updated.KhiNaoDiKham;
                        b.Nguon = updated.Nguon;
                        b.NgayTruyCap = updated.NgayTruyCap;
                    };
                }
            }
            else if (_tabHienTai == 1)
            {
                if (string.IsNullOrWhiteSpace(_f1.Text))
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Thiếu thông tin", "Vui lòng nhập Tên triệu chứng *.");
                    return;
                }
                if (_dangThemMoi)
                {
                    int newId = _dsTrieuChung.Count == 0 ? 1 : _dsTrieuChung.Max(x => x.Id) + 1;
                    var item = new TrieuChungCrudItem
                    {
                        Id = newId,
                        Ten = _f1.Text.Trim(),
                        TenNhom = _cbo1.SelectedText,
                        MucNguyHiem = _cbo2.SelectedIndex,
                        TuDongNghia = _f2.Text.Trim(),
                        HuongDanSoCuu = _f5.Text.Trim(),
                        MoTa = _f6.Text.Trim()
                    };
                    duLieuGui = item;
                    applyLocal = () =>
                    {
                        _dsTrieuChung.Insert(0, item);
                        _selectedId = newId;
                    };
                }
                else
                {
                    var s = _dsTrieuChung.FirstOrDefault(x => x.Id == _selectedId);
                    if (s == null) return;
                    var updated = new TrieuChungCrudItem
                    {
                        Id = s.Id,
                        Ten = _f1.Text.Trim(),
                        TenNhom = _cbo1.SelectedText,
                        MucNguyHiem = _cbo2.SelectedIndex,
                        TuDongNghia = _f2.Text.Trim(),
                        HuongDanSoCuu = _f5.Text.Trim(),
                        MoTa = _f6.Text.Trim()
                    };
                    duLieuGui = updated;
                    applyLocal = () =>
                    {
                        s.Ten = updated.Ten;
                        s.TenNhom = updated.TenNhom;
                        s.MucNguyHiem = updated.MucNguyHiem;
                        s.TuDongNghia = updated.TuDongNghia;
                        s.HuongDanSoCuu = updated.HuongDanSoCuu;
                        s.MoTa = updated.MoTa;
                    };
                }
            }
            else if (_tabHienTai == 2)
            {
                if (string.IsNullOrWhiteSpace(_f1.Text) || string.IsNullOrWhiteSpace(_f2.Text) || string.IsNullOrWhiteSpace(_f7.Text) || string.IsNullOrWhiteSpace(_f8.Text))
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Thiếu thông tin", "Vui lòng nhập Tên thuốc *, Hoạt chất tiếng Anh *, Nguồn * và Ngày truy cập nguồn *.");
                    return;
                }
                if (_dangThemMoi)
                {
                    int newId = _dsThuoc.Count == 0 ? 1 : _dsThuoc.Max(x => x.Id) + 1;
                    var item = new ThuocCrudItem
                    {
                        Id = newId,
                        TenThuoc = _f1.Text.Trim(),
                        HoatChat = _f2.Text.Trim(),
                        DangBaoChe = _f3.Text.Trim(),
                        CanKeDon = _chk1.Checked,
                        CongDung = _f5.Text.Trim(),
                        ChongChiDinh = _f6.Text.Trim(),
                        TuKhoaDiUng = _f4.Text.Trim(),
                        Nguon = _f7.Text.Trim(),
                        NgayTruyCap = _f8.Text.Trim()
                    };
                    duLieuGui = item;
                    applyLocal = () =>
                    {
                        _dsThuoc.Insert(0, item);
                        _selectedId = newId;
                    };
                }
                else
                {
                    var m = _dsThuoc.FirstOrDefault(x => x.Id == _selectedId);
                    if (m == null) return;
                    var updated = new ThuocCrudItem
                    {
                        Id = m.Id,
                        TenThuoc = _f1.Text.Trim(),
                        HoatChat = _f2.Text.Trim(),
                        DangBaoChe = _f3.Text.Trim(),
                        CanKeDon = _chk1.Checked,
                        CongDung = _f5.Text.Trim(),
                        ChongChiDinh = _f6.Text.Trim(),
                        TuKhoaDiUng = _f4.Text.Trim(),
                        Nguon = _f7.Text.Trim(),
                        NgayTruyCap = _f8.Text.Trim()
                    };
                    duLieuGui = updated;
                    applyLocal = () =>
                    {
                        m.TenThuoc = updated.TenThuoc;
                        m.HoatChat = updated.HoatChat;
                        m.DangBaoChe = updated.DangBaoChe;
                        m.CanKeDon = updated.CanKeDon;
                        m.CongDung = updated.CongDung;
                        m.ChongChiDinh = updated.ChongChiDinh;
                        m.TuKhoaDiUng = updated.TuKhoaDiUng;
                        m.Nguon = updated.Nguon;
                        m.NgayTruyCap = updated.NgayTruyCap;
                    };
                }
            }
            else if (_tabHienTai == 3)
            {
                string chuyenKhoa = _cbo2.SelectedText.Trim();
                if (string.IsNullOrWhiteSpace(_f1.Text) || string.IsNullOrWhiteSpace(chuyenKhoa) || string.IsNullOrWhiteSpace(_f3.Text) || string.IsNullOrWhiteSpace(_f5.Text))
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Thiếu thông tin", "Vui lòng nhập Họ tên *, Chuyên khoa *, Nơi công tác * và Nguồn *.");
                    return;
                }

                string sdt = _f4.Text.Trim();
                if (LaSoTongDaiBenhVien(sdt))
                {
                    HopThoaiThongBao.HienCanhBao(
                        FindForm(),
                        "Không nhập SĐT tổng đài bệnh viện",
                        "SĐT tổng đài các bệnh viện đã nằm riêng tại mục Danh bạ bệnh viện.\n\nTại đây chỉ nhập số liên hệ bác sĩ tư vấn hoặc để trống (hệ thống sẽ hiển thị \"Chưa có dữ liệu\").");
                    _f4.Focus();
                    return;
                }

                string cchn = _f7.Text.Trim();
                if (string.Equals(cchn, "Chưa có dữ liệu", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(cchn, "Không có dữ liệu", StringComparison.OrdinalIgnoreCase))
                    cchn = string.Empty;

                if (_dangThemMoi)
                {
                    int newId = _dsBacSi.Count == 0 ? 100 : _dsBacSi.Max(x => x.Id) + 1;
                    var item = new BacSiCrudItem
                    {
                        Id = newId,
                        HoTen = _f1.Text.Trim(),
                        ChuyenKhoa = chuyenKhoa,
                        NoiCongTac = _f3.Text.Trim(),
                        SdtCongKhai = sdt,
                        SoCchn = cchn,
                        DangRanh = _cbo1.SelectedIndex == 0,
                        LaBacSiHeThong = _chk1.Checked,
                        IsPublished = _chk2.Checked,
                        LinkDatKham = _f8.Text.Trim(),
                        Nguon = _f5.Text.Trim()
                    };
                    duLieuGui = item;
                    applyLocal = () =>
                    {
                        _dsBacSi.Insert(0, item);
                        _selectedId = newId;
                    };
                }
                else
                {
                    var d = _dsBacSi.FirstOrDefault(x => x.Id == _selectedId);
                    if (d == null) return;
                    var updated = new BacSiCrudItem
                    {
                        Id = d.Id,
                        HoTen = _f1.Text.Trim(),
                        ChuyenKhoa = chuyenKhoa,
                        NoiCongTac = _f3.Text.Trim(),
                        SdtCongKhai = sdt,
                        SoCchn = cchn,
                        DangRanh = _cbo1.SelectedIndex == 0,
                        LaBacSiHeThong = _chk1.Checked,
                        IsPublished = _chk2.Checked,
                        LinkDatKham = _f8.Text.Trim(),
                        Nguon = _f5.Text.Trim()
                    };
                    duLieuGui = updated;
                    applyLocal = () =>
                    {
                        d.HoTen = updated.HoTen;
                        d.ChuyenKhoa = updated.ChuyenKhoa;
                        d.NoiCongTac = updated.NoiCongTac;
                        d.SdtCongKhai = updated.SdtCongKhai;
                        d.SoCchn = updated.SoCchn;
                        d.DangRanh = updated.DangRanh;
                        d.LaBacSiHeThong = updated.LaBacSiHeThong;
                        d.IsPublished = updated.IsPublished;
                        d.LinkDatKham = updated.LinkDatKham;
                        d.Nguon = updated.Nguon;
                    };
                }
            }
            else
            {
                if (string.IsNullOrWhiteSpace(_f5.Text) || string.IsNullOrWhiteSpace(_f6.Text))
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Thiếu thông tin", "Vui lòng nhập đầy đủ Nội dung câu hỏi * và Câu trả lời *.");
                    return;
                }
                string nhomFaq = _cbo1.SelectedText;
                string cauHoi = _f5.Text.Trim();
                string cauTraLoi = _f6.Text.Trim();
                bool dongBo = _chk1.Checked;
                if (_dangThemMoi)
                {
                    duLieuGui = new { Id = 0, Nhom = nhomFaq, CauHoi = cauHoi, CauTraLoi = cauTraLoi, DongBoTrangDau = dongBo };
                    applyLocal = () =>
                    {
                        var moi = _shell.KhoFaqHeThong.ThemMoi(nhomFaq, cauHoi, cauTraLoi, dongBo);
                        _selectedId = moi.Id;
                    };
                }
                else
                {
                    int curFaqId = _selectedId;
                    duLieuGui = new { Id = curFaqId, Nhom = nhomFaq, CauHoi = cauHoi, CauTraLoi = cauTraLoi, DongBoTrangDau = dongBo };
                    applyLocal = () =>
                    {
                        _shell.KhoFaqHeThong.CapNhat(curFaqId, nhomFaq, cauHoi, cauTraLoi, dongBo);
                    };
                }
            }

            string hanhDongCrud = _dangThemMoi ? "CREATE" : "UPDATE";
            bool guiThongBao = _chkThongBao.Checked;
            var kq = await _shell.SupportAdminService.GuiLenhAdminCrudAsync(
                hanhDongCrud, doiTuong, duLieuGui!, _shell.CheDoCapture, guiThongBao);
            if (IsDisposed) return;

            if (!kq.ThanhCong)
            {
                if (kq.ThongBao.Contains("hoàn thiện", StringComparison.OrdinalIgnoreCase))
                {
                    HopThoaiThongBao.HienThongTin(FindForm(), "Chức năng đang hoàn thiện",
                        kq.ThongBao, LucideIconKind.Info, "Đã hiểu");
                }
                else
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Không thể lưu thay đổi", kq.ThongBao);
                }
                return;
            }

            applyLocal?.Invoke();

            if (kq.RecordId > 0)
                _selectedId = kq.RecordId;

            if (!kq.TuServer)
            {
                _shell.SessionService.ThemAuditLogLocal(
                    _shell.TenDangNhapHienTai ?? "admin",
                    _dangThemMoi ? "Thêm nội dung" : "Cập nhật nội dung",
                    $"{doiTuong} #{_selectedId}");
            }
            else
            {
                await _shell.TraCuuService.NapDanhMucTuServerAsync(_shell.KhoFaqHeThong);
                if (IsDisposed) return;
                NapDuLieuTuDanhMuc();
            }

            _dangThemMoi = false;
            _chkThongBao.Checked = false;
            _lblTrangThai.Text = kq.ThongBao;
            DungDanhSach();
            NapFormTheoMucDangChon();
        }

        private bool LaSoTongDaiBenhVien(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return false;
            string low = raw.Trim().ToLowerInvariant();
            if (low.Contains("tổng đài") || low.Contains("tong dai") || low.Contains("bệnh viện") || low.Contains("benh vien"))
                return true;

            string digits = new string(raw.Where(char.IsDigit).ToArray());
            if (digits.StartsWith("1900", StringComparison.Ordinal) || digits.StartsWith("1800", StringComparison.Ordinal))
                return true;
            if (digits.Length < 6) return false;

            foreach (var bv in _shell.TraCuuService.LayDanhBaBenhVien())
            {
                string bvDigits = new string(bv.SoTongDai.Where(char.IsDigit).ToArray());
                if (bvDigits.Length >= 6 && string.Equals(digits, bvDigits, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        private async Task XoaMucAsync()
        {
            if (_dangThemMoi || _selectedId < 0) return;

            string doiTuong = _tabHienTai switch
            {
                0 => "Benh",
                1 => "TrieuChung",
                2 => "Thuoc",
                3 => "BacSi",
                _ => "FAQ"
            };

            if (!HopThoaiStepUpAdmin.XacThucThaoTacNhayCam(
                FindForm(),
                _shell.TenDangNhapHienTai,
                $"Xóa mục {doiTuong} #{_selectedId}",
                "Bản ghi sẽ bị gỡ khỏi danh mục y khoa và thao tác này được lưu vết bắt buộc vào Audit Log.",
                out string lyDo,
                _shell.CheDoCapture,
                _shell.KiemTraMatKhauHienTai))
            {
                return;
            }

            int idDaXoa = _selectedId;
            var kq = await _shell.SupportAdminService.GuiLenhAdminCrudAsync(
                "DELETE", doiTuong, new { Id = idDaXoa, LyDo = lyDo }, _shell.CheDoCapture);
            if (IsDisposed) return;

            if (!kq.ThanhCong)
            {
                if (kq.ThongBao.Contains("hoàn thiện", StringComparison.OrdinalIgnoreCase))
                {
                    HopThoaiThongBao.HienThongTin(FindForm(), "Chức năng đang hoàn thiện",
                        kq.ThongBao, LucideIconKind.Info, "Đã hiểu");
                }
                else
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Không thể xóa mục", kq.ThongBao);
                }
                return;
            }

            if (_tabHienTai == 0) _dsBenh.RemoveAll(x => x.Id == idDaXoa);
            else if (_tabHienTai == 1) _dsTrieuChung.RemoveAll(x => x.Id == idDaXoa);
            else if (_tabHienTai == 2) _dsThuoc.RemoveAll(x => x.Id == idDaXoa);
            else if (_tabHienTai == 3) _dsBacSi.RemoveAll(x => x.Id == idDaXoa);
            else _shell.KhoFaqHeThong.Xoa(idDaXoa);

            if (!kq.TuServer)
            {
                _shell.SessionService.ThemAuditLogLocal(
                    _shell.TenDangNhapHienTai ?? "admin",
                    "Xóa nội dung",
                    $"{doiTuong} #{idDaXoa} · Lý do: {lyDo}");
            }
            else
            {
                await _shell.TraCuuService.NapDanhMucTuServerAsync(_shell.KhoFaqHeThong);
                if (IsDisposed) return;
                NapDuLieuTuDanhMuc();
            }

            _selectedId = LayIdDauTienCuaTab(_tabHienTai);
            _lblTrangThai.Text = kq.ThongBao;
            DungDanhSach();
            NapFormTheoMucDangChon();
        }

        private void VeNhanForm(Graphics g)
        {
            g.Clear(AppTheme.NenTrang);
            foreach (var (lbl, ctrl, _) in _truongForm)
            {
                if (string.IsNullOrEmpty(lbl)) continue;
                TextRenderer.DrawText(g, lbl, AppTheme.ChuNhoDam,
                    new Rectangle(ctrl.Left, ctrl.Top - this.Px(21), ctrl.Width, this.Px(20)),
                    AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private void BoTri()
        {
            if (IsDisposed || _dangBoTri || _vungNoiDung.Width < 120) return;
            _dangBoTri = true;
            try
            {
                int pad = this.Px(20);
                int w = Math.Max(this.Px(540), _vungNoiDung.Width - pad * 2);
                int h = Math.Max(this.Px(420), _vungNoiDung.Height - this.Px(16));

                _lblTieuDe.Bounds = new Rectangle(pad, this.Px(12), w, this.Px(32));
                _lblVaiTro.Bounds = new Rectangle(pad, _lblTieuDe.Bottom + this.Px(2), w, this.Px(20));

                int yTab = _lblVaiTro.Bottom + this.Px(8);
                int hTab = this.Px(42);
                int wActions = this.Px(316);
                _tabs.Bounds = new Rectangle(pad, yTab, Math.Max(this.Px(360), w - wActions - this.Px(12)), hTab);

                int xBtn = pad + w - this.Px(74);
                int yBtn = yTab + this.Px(3);
                _btnXoa.Bounds = new Rectangle(xBtn, yBtn, this.Px(74), this.Px(34));
                _btnLuu.Bounds = new Rectangle(_btnXoa.Left - this.Px(8) - this.Px(118), yBtn, this.Px(118), this.Px(34));
                _btnThemMoi.Bounds = new Rectangle(_btnLuu.Left - this.Px(8) - this.Px(106), yBtn, this.Px(106), this.Px(34));

                _oTim.Bounds = new Rectangle(pad, _tabs.Bottom + this.Px(10), w, this.Px(40));

                int ySplit = _oTim.Bottom + this.Px(12);
                int hSplit = Math.Max(this.Px(240), h - ySplit);
                int wTrai = (int)(w * 0.42);
                int gap = this.Px(14);
                int wPhai = w - wTrai - gap;

                _cardDanhSach.Bounds = new Rectangle(pad, ySplit, wTrai, hSplit);
                _cuonDanhSach.Bounds = new Rectangle(this.Px(4), this.Px(4), Math.Max(40, wTrai - this.Px(8)), Math.Max(40, hSplit - this.Px(8)));

                _cardChiTiet.Bounds = new Rectangle(pad + wTrai + gap, ySplit, wPhai, hSplit);
                _cuonChiTiet.Bounds = new Rectangle(this.Px(4), this.Px(4), Math.Max(40, wPhai - this.Px(8)), Math.Max(40, hSplit - this.Px(8)));

                BoTriDanhSach();
                BoTriForm();
            }
            finally
            {
                _dangBoTri = false;
            }
        }

        private void BoTriDanhSach()
        {
            if (_cuonDanhSach.ClientSize.Width < 40) return;
            int wIn = Math.Max(120, _cuonDanhSach.ClientSize.Width - this.Px(14));
            int y = this.Px(6);
            foreach (Control c in _noiDungDs.Controls)
            {
                int hCard = this.Px(68);
                c.Bounds = new Rectangle(0, y, wIn, hCard);
                y += hCard + this.Px(8);
            }
            _cuonDanhSach.CapNhatKhungCuon(_noiDungDs, this.Px(7), wIn, y + this.Px(8));
        }

        private void BoTriForm()
        {
            if (_cuonChiTiet.ClientSize.Width < 60) return;
            int wIn = Math.Max(160, _cuonChiTiet.ClientSize.Width - this.Px(28));
            int y = this.Px(10);
            _lblFormTitle.Bounds = new Rectangle(0, y, wIn, this.Px(28));
            y = _lblFormTitle.Bottom + this.Px(2);
            _lblTrangThai.TextAlign = ContentAlignment.TopLeft;
            _lblTrangThai.Bounds = new Rectangle(0, y, wIn, this.Px(36));
            y = _lblTrangThai.Bottom + this.Px(20);

            bool prevCheck = false;
            foreach (var (lbl, ctrl, tall) in _truongForm)
            {
                if (string.IsNullOrEmpty(lbl))
                {
                    int topChk = prevCheck ? y : Math.Max(this.Px(10), y - this.Px(16));
                    ctrl.Bounds = new Rectangle(0, topChk, wIn, this.Px(30));
                    y = ctrl.Bottom + this.Px(10);
                    prevCheck = true;
                }
                else
                {
                    if (prevCheck) y += this.Px(18);
                    int hCtrl = tall ? this.Px(74) : this.Px(38);
                    ctrl.Bounds = new Rectangle(0, y, wIn, hCtrl);
                    y = ctrl.Bottom + this.Px(28);
                    prevCheck = false;
                }
                ctrl.Invalidate();
            }

            _cuonChiTiet.CapNhatKhungCuon(_noiDungChiTiet, this.Px(14), wIn, y + this.Px(12));
            _noiDungChiTiet.Invalidate(true);
        }

        private sealed class MucDanhSachCrud : Control
        {
            private readonly string _tieuDe;
            private readonly string _phu;
            private readonly string _badge;
            private readonly Color _mauBadge;
            private readonly Color _nenBadge;
            private readonly bool _active;
            private bool _hover;

            public MucDanhSachCrud(string tieuDe, string phu, string badge, Color mauBadge, Color nenBadge, bool active)
            {
                _tieuDe = tieuDe;
                _phu = phu;
                _badge = badge;
                _mauBadge = mauBadge;
                _nenBadge = nenBadge;
                _active = active;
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

                Color nen = _active ? AppTheme.ChipXanh : (_hover ? AppTheme.Nen : AppTheme.NenTrang);
                Color vien = _active ? AppTheme.Chinh : (_hover ? AppTheme.VienDam : AppTheme.Vien);
                var rect = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);
                using (var p = AppTheme.DuongBoGoc(rect, this.Px(8)))
                {
                    using (var b = new SolidBrush(nen)) g.FillPath(b, p);
                    using (var pen = new Pen(vien, _active ? 1.5f : 1.1f)) g.DrawPath(pen, p);
                }

                int wBadge = Math.Clamp(
                    TextRenderer.MeasureText(g, _badge, AppTheme.ChuNhoDam, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(16),
                    this.Px(88),
                    this.Px(150));
                var rB = new RectangleF(Width - this.Px(10) - wBadge, this.Px(10), wBadge, this.Px(22));
                using (var pB = AppTheme.DuongBoGoc(rB, this.Px(5)))
                using (var bB = new SolidBrush(_nenBadge)) g.FillPath(bB, pB);
                TextRenderer.DrawText(g, _badge, AppTheme.ChuNhoDam,
                    Rectangle.Round(rB), _mauBadge,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, _tieuDe, AppTheme.ChuDam,
                    new Rectangle(this.Px(12), this.Px(8), Math.Max(60, (int)rB.Left - this.Px(18)), this.Px(24)),
                    AppTheme.TieuDeMau, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, _phu, AppTheme.ChuNho,
                    new Rectangle(this.Px(12), this.Px(35), Math.Max(60, Width - this.Px(24)), this.Px(24)),
                    AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }
}
