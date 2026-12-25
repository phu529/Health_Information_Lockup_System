using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using HealthClient.Services;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Luong Tra cuu hop nhat (Man 6, 7/7c, 8, 9) nam trong KhungChucNangTrai:
    ///  - Duy nhat 1 thanh tim kiem o Man 6 (kem kiem tra rong bao do tai cho).
    ///  - Man 7 chi giu Bo loc, dai pill, chip dieu kien, loc pheu & highlight Thuoc/Benh khop.
    ///  - Man 8 & Man 9 hien thi day du link nguon y khoa da xac minh va bac si cong khai.
    /// </summary>
    internal sealed class TrangTraCuu : UserControl, ITrang
    {
        private enum CheDoManTraCuu
        {
            ChonTrieuChung,
            KetQuaLoc,
            ChiTietBenh,
            ChiTietThuoc
        }

        private readonly FrmVo _shell;
        private readonly KhungChucNangTrai _khung;
        private readonly Panel _vungNoiDung;

        private readonly KhungCuonMuot _viewMan6 = new();
        private readonly KhungCuonMuot _viewMan7 = new();
        private readonly KhungCuonMuot _viewMan8 = new();
        private readonly KhungCuonMuot _viewMan9 = new();

        private readonly string? _initTuKhoa;
        private readonly string? _initNhom;
        private readonly PhieuKhaoSatNhanh? _initKhaoSat;
        private bool _daKhoiTaoTuDong;

        private CancellationTokenSource? _ctsTimKiem;
        private int _searchVersion;

        // State dung chung giua Man 6 & Man 7
        private string _nhomDangChonMan6 = "hohap";
        private string? _nhomLocMan7;
        private string _tuKhoaHienTai = string.Empty;
        private bool _tuKhaoSatFlag;
        private KieuSapXepTraCuu _kieuSapXep = KieuSapXepTraCuu.MucKhopGiamDan;
        private bool _locChiDuVaVua;
        private bool _locChiCanhBao115;
        private bool _locChiThuocKhongKeDon;
        private bool _locChiBacSiDangRanh;
        private readonly HashSet<int> _trieuChungChon = new();

        private KetQuaTraCuuTongHop? _ketQuaGanNhat;
        private BenhLyItem? _benhDangXem;
        private List<ThuocThamKhaoItem> _thuocBenhDangXem = new();
        private List<BacSiGoiYItem> _bacSiBenhDangXem = new();
        private int _idxBacSiMan8;
        private ThuocThamKhaoItem? _thuocDangXem;
        private int _tabMan8;
        private bool _thuHoSoTrongMan9;
        private string _trangThaiKetNoi = "Sẵn sàng";
        private bool LaCheDoXemTruoc => _shell.CoQuyenQuanTri;
        private bool _daNoiServerTcp;
        private bool _hienKetQuaIt;
        private BacSiGoiYItem? _bacSiHopLeMan7;
        private bool _daTatGoiYKhaoSat;
        private int _mucNguyHiemMan7;
        private bool _dangBoTriMan6;
        private bool _dangBoTriMan7;
        private bool _dangTaiChiTiet;

        // Popover bo loc gon gang co nguyen tac
        private readonly HopBoLocTraCuu _popoverBoLoc;

        // Man 6 controls
        private const int SoTheNhomHienThi = 4;
        private readonly TheBoGocPanel _man6Inner = new();
        private readonly TheBoGocPanel _cardSearchMan6 = new();
        private readonly Label _lblTitleMan6 = new();
        private readonly OChonTimKiem _searchBarMan6 = new();
        private readonly FlatButton _btnSearchMan6 = new();
        private readonly FlatButton _btnBoLocMan6 = new();
        private readonly Label _lblLoiTimKiemMan6 = new();
        private readonly FlowLayoutPanel _flpChipMan6 = new();
        private readonly ThanhGoiYKhaoSatMan6 _bannerKhaoSatMan6 = new();
        private readonly TheBoGocPanel _cardTrieuChung = new();
        private readonly Label _lblTrieuChungHead = new();
        private readonly Label _lblTrieuChungHint = new();
        private readonly FlatButton _btnPrevNhom = new();
        private readonly FlatButton _btnNextNhom = new();
        private readonly List<TheNhomCoQuan> _cardsNhom = new();
        private int _carouselOffset;
        private readonly FlowLayoutPanel _flpTrieuChungMan6 = new();
        private readonly List<OTichVienBo> _tilesTrieuChung = new();
        private readonly ToolTip _tipTrieuChung = new();
        private readonly Label _lblChonTomTat = new();
        private readonly FlatButton _btnXoaChonMan6 = new();
        private readonly FlatButton _btnTraCuuTrieuChung = new();

        // Man 7 controls (KHONG lap lai o tim kiem o Man 7)
        private readonly TheBoGocPanel _man7Inner = new();
        private readonly TheBoGocPanel _cardBoLocMan7 = new();
        private readonly FlatButton _btnQuayMan6 = new();
        private readonly Label _lblTieuDeMan7 = new();
        private readonly FlatButton _btnBoLocMan7 = new();
        private readonly FlowLayoutPanel _flpPills = new();
        private readonly FlowLayoutPanel _flpChipMan7 = new();
        private readonly Panel _pnlDongNghia = new();
        private readonly Label _lblDongNghia = new();
        private readonly Panel _pnlCanhBao115 = new();
        private readonly Label _lblCanhBao115 = new();
        private readonly FlatButton _btnGoi115 = new();
        private readonly Panel _pnlLocPheu = new();
        private readonly Label _lblLocPheu = new();
        private readonly FlowLayoutPanel _flpPheuButtons = new();
        private readonly Panel _pnlThuocKhop = new();
        private readonly Panel _pnlRowDem = new();
        private readonly Label _lblDemKetQua = new();
        private readonly FlatButton _btnNhanBacSiMan7 = new();
        private readonly Panel _pnlDanhSachKetQua = new();

        // Man 8 & Man 9 containers
        private readonly TheBoGocPanel _man8Inner = new();
        private readonly TheBoGocPanel _man9Inner = new();

        private CheDoManTraCuu _cheDo = CheDoManTraCuu.ChonTrieuChung;

        public IButtonControl? NutMacDinh => _cheDo == CheDoManTraCuu.ChonTrieuChung ? _btnSearchMan6 : null;
        public FormField? OBatDau => null;

        public TrangTraCuu(
            FrmVo shell,
            string? tuKhoaKhoiTao = null,
            string? nhomCoQuanKhoiTao = null,
            PhieuKhaoSatNhanh? tuKhaoSat = null)
        {
            _shell = shell;
            _initTuKhoa = tuKhoaKhoiTao;
            _initNhom = nhomCoQuanKhoiTao;
            _initKhaoSat = tuKhaoSat;

            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _khung = new KhungChucNangTrai(_shell, MucMenuTrai.TraCuu);
            _vungNoiDung = _khung.NoiDung;
            _popoverBoLoc = new HopBoLocTraCuu(
                _shell.TraCuuService.LayDanhSachNhomCoQuan(),
                LaCheDoXemTruoc ? "Bộ lọc xem trước" : "Bộ lọc tra cứu");
            _popoverBoLoc.Visible = false;
            _popoverBoLoc.ApDung += (nhom, kieuSort, duVua, canhBao, khongKeDon, bsRanh) =>
            {
                _nhomLocMan7 = nhom;
                if (!string.IsNullOrEmpty(nhom))
                {
                    _nhomDangChonMan6 = nhom;
                    foreach (var c in _cardsNhom)
                        c.DangChon = c.Ma == nhom;
                    CuonCarouselDenNhom(nhom);
                    NapTrieuChungMan6();
                }
                _kieuSapXep = kieuSort;
                _locChiDuVaVua = duVua;
                _locChiCanhBao115 = canhBao;
                _locChiThuocKhongKeDon = khongKeDon;
                _locChiBacSiDangRanh = bsRanh;
                _popoverBoLoc.Visible = false;
                _lblLoiTimKiemMan6.Visible = false;
                CapNhatNhanNutBoLoc();

                // Tai Man 6: ap dung bo loc chi cap nhat chip tren Man 6, CHUA tu nhay sang Man 7
                if (_cheDo == CheDoManTraCuu.KetQuaLoc)
                {
                    _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async);
                }
                else
                {
                    CapNhatChipMan6();
                }
            };
            _popoverBoLoc.DatLai += () =>
            {
                DatLaiBoLoc();
                _popoverBoLoc.Visible = false;
                CapNhatNhanNutBoLoc();
                if (_cheDo == CheDoManTraCuu.KetQuaLoc)
                    _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async);
                else
                    CapNhatChipMan6();
            };

            TaoViewMan6();
            TaoViewMan7();
            TaoViewMan8();
            TaoViewMan9();

            Controls.Add(_khung);
            Controls.Add(_popoverBoLoc);
            _popoverBoLoc.BringToFront();

            _vungNoiDung.MouseDown += (_, _) => _popoverBoLoc.Visible = false;
            _vungNoiDung.Resize += (_, _) =>
            {
                if (IsDisposed) return;
                _popoverBoLoc.Visible = false;
                BoTri();
            };

            _viewMan6.CanBoTriLai += () => { if (!IsDisposed && _cheDo == CheDoManTraCuu.ChonTrieuChung) BoTriMan6(); };
            _viewMan7.CanBoTriLai += () => { if (!IsDisposed && _cheDo == CheDoManTraCuu.KetQuaLoc) BoTriMan7(); };
            _viewMan8.CanBoTriLai += () => { if (!IsDisposed && _cheDo == CheDoManTraCuu.ChiTietBenh) NapGiaoDienMan8(); };
            _viewMan9.CanBoTriLai += () => { if (!IsDisposed && _cheDo == CheDoManTraCuu.ChiTietThuoc) NapGiaoDienMan9(); };

            _viewMan6.SizeChanged += (_, _) => { if (!IsDisposed && _cheDo == CheDoManTraCuu.ChonTrieuChung) BoTriMan6(); };
            _viewMan7.SizeChanged += (_, _) => { if (!IsDisposed && _cheDo == CheDoManTraCuu.KetQuaLoc) BoTriMan7(); };
            _viewMan8.SizeChanged += (_, _) => { if (!IsDisposed && _cheDo == CheDoManTraCuu.ChiTietBenh) NapGiaoDienMan8(); };
            _viewMan9.SizeChanged += (_, _) => { if (!IsDisposed && _cheDo == CheDoManTraCuu.ChiTietThuoc) NapGiaoDienMan9(); };

            NapTrieuChungMan6();
            CapNhatChipMan6();
            CapNhatNhanNutBoLoc();
            ChuyenCheDo(CheDoManTraCuu.ChonTrieuChung);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_daKhoiTaoTuDong) return;
            _daKhoiTaoTuDong = true;

            if (_initKhaoSat != null)
            {
                _nhomDangChonMan6 = string.IsNullOrWhiteSpace(_initKhaoSat.MaNhomCoQuan) ? "hohap" : _initKhaoSat.MaNhomCoQuan;
                _nhomLocMan7 = _initKhaoSat.MaNhomCoQuan;
                _tuKhaoSatFlag = true;
                _trieuChungChon.Clear();
                foreach (int id in _initKhaoSat.TrieuChungIds)
                    _trieuChungChon.Add(id);
                BeginInvoke(() => _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async));
            }
            else if (!string.IsNullOrWhiteSpace(_initTuKhoa))
            {
                _tuKhoaHienTai = _initTuKhoa.Trim();
                _searchBarMan6.Text = _tuKhoaHienTai;
                BeginInvoke(() => _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async));
            }
            else if (!string.IsNullOrWhiteSpace(_initNhom))
            {
                var nhom = _shell.TraCuuService.TimNhomTheoTenHoacMa(_initNhom);
                if (nhom != null)
                {
                    _nhomDangChonMan6 = nhom.Ma;
                    _nhomLocMan7 = nhom.Ma;
                    foreach (var c in _cardsNhom)
                        c.DangChon = c.Ma == nhom.Ma;
                    CuonCarouselDenNhom(nhom.Ma);
                    NapTrieuChungMan6();
                }
                else
                {
                    _tuKhoaHienTai = _initNhom.Trim();
                    _searchBarMan6.Text = _tuKhoaHienTai;
                }
                BeginInvoke(() => _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try
                {
                    _ctsTimKiem?.Cancel();
                    _ctsTimKiem?.Dispose();
                    _ctsTimKiem = null;
                    _tipTrieuChung.Dispose();
                }
                catch { }
            }
            base.Dispose(disposing);
        }

        internal IEnumerable<Control> OverlayHienThi()
        {
            if (_popoverBoLoc.Visible) yield return _popoverBoLoc;
            foreach (var ov in _khung.OverlayHienThi())
                yield return ov;
        }

        internal void MoThongBaoHeaderChoCapture() => _khung.MoThongBaoNgayChoCapture();
        internal void MoTaiKhoanHeaderChoCapture() => _khung.MoTaiKhoanNgayChoCapture();

        private void DatLaiBoLoc()
        {
            _nhomLocMan7 = null;
            _kieuSapXep = KieuSapXepTraCuu.MucKhopGiamDan;
            _locChiDuVaVua = false;
            _locChiCanhBao115 = false;
            _locChiThuocKhongKeDon = false;
            _locChiBacSiDangRanh = false;
        }

        private int DemBoLocTrenPopOver() =>
            (!string.IsNullOrEmpty(_nhomLocMan7) ? 1 : 0) +
            (_kieuSapXep != KieuSapXepTraCuu.MucKhopGiamDan ? 1 : 0) +
            (_locChiDuVaVua ? 1 : 0) +
            (_locChiCanhBao115 ? 1 : 0) +
            (_locChiThuocKhongKeDon ? 1 : 0) +
            (_locChiBacSiDangRanh ? 1 : 0);

        private int DemBoLocNangCao() =>
            DemBoLocTrenPopOver() + _trieuChungChon.Count + (_tuKhaoSatFlag ? 1 : 0);

        private void CapNhatNhanNutBoLoc()
        {
            int n6 = DemBoLocTrenPopOver();
            _btnBoLocMan6.Text = n6 > 0 ? $"Bộ lọc ({n6}) ▾" : "Bộ lọc ▾";

            int n7 = DemBoLocNangCao();
            _btnBoLocMan7.Text = n7 > 0 ? $"Bộ lọc ({n7}) ▾" : "Bộ lọc ▾";
        }

        private void BatTatPopoverBoLoc(Control anchor)
        {
            if (IsDisposed) return;
            _khung.DongMenuNgay();
            if (_popoverBoLoc.Visible)
            {
                _popoverBoLoc.Visible = false;
                return;
            }
            _popoverBoLoc.DongBoTrangThai(
                _nhomLocMan7, _kieuSapXep,
                _locChiDuVaVua, _locChiCanhBao115,
                _locChiThuocKhongKeDon, _locChiBacSiDangRanh);

            Point pt = PointToClient(anchor.PointToScreen(new Point(anchor.Width - _popoverBoLoc.Width, anchor.Height + this.Px(6))));
            int maxX = Math.Max(this.Px(16), ClientSize.Width - _popoverBoLoc.Width - this.Px(16));
            int maxY = Math.Max(this.Px(64), ClientSize.Height - _popoverBoLoc.Height - this.Px(12));
            int x = Math.Clamp(pt.X, this.Px(16), maxX);
            int y = Math.Clamp(pt.Y, this.Px(64), maxY);
            _popoverBoLoc.Location = new Point(x, y);
            _popoverBoLoc.Visible = true;
            _popoverBoLoc.BringToFront();
        }

        private void ChaySauSuKien(Action act)
        {
            if (IsDisposed) return;
            if (IsHandleCreated)
                BeginInvoke(() => { if (!IsDisposed) act(); });
            else
                act();
        }

        private async Task ChayAsyncAnToan(Func<Task> work)
        {
            try
            {
                await work();
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    await RunOnUiAsync(() =>
                    {
                        _lblLoiTimKiemMan6.Text = $"Không thể xử lý yêu cầu lúc này: {ex.Message}";
                        _lblLoiTimKiemMan6.Visible = true;
                        if (_cheDo == CheDoManTraCuu.ChonTrieuChung) BoTriMan6();
                    });
                }
            }
        }

        private static void XoaVaHuyCon(Control parent)
        {
            if (parent.Controls.Count == 0) return;
            var old = parent.Controls.Cast<Control>().ToArray();
            parent.Controls.Clear();
            foreach (var c in old)
                c.Dispose();
        }

        private void ChuyenCheDo(CheDoManTraCuu moi)
        {
            if (IsDisposed) return;
            _cheDo = moi;
            _popoverBoLoc.Visible = false;
            _khung.DongMenuNgay();

            Control active = moi switch
            {
                CheDoManTraCuu.ChonTrieuChung => _viewMan6,
                CheDoManTraCuu.KetQuaLoc => _viewMan7,
                CheDoManTraCuu.ChiTietBenh => _viewMan8,
                CheDoManTraCuu.ChiTietThuoc => _viewMan9,
                _ => _viewMan6
            };

            HieuUngChuyen.Chay(
                _vungNoiDung,
                () =>
                {
                    _vungNoiDung.Controls.Clear();
                    active.Visible = true;
                    _vungNoiDung.Controls.Add(active);
                },
                khiTruocVe: () =>
                {
                    if (active is ScrollableControl sc) sc.AutoScrollPosition = Point.Empty;
                    BoTri();
                    if (active is KhungCuonMuot km) km.DongBoThanhCuon();
                    active.PerformLayout();
                });
        }

        // ==================== MAN 6: CHON NHOM CO QUAN & TRIEU CHUNG ====================
        private void TaoViewMan6()
        {
            _viewMan6.Dock = DockStyle.Fill;
            _viewMan6.BackColor = AppTheme.Nen;
            _viewMan6.AutoScroll = true;

            _man6Inner.BackColor = AppTheme.Nen;

            _cardSearchMan6.BackColor = AppTheme.NenTrang;
            _cardSearchMan6.Paint += VeVienThe(_cardSearchMan6, 12);

            _lblTitleMan6.AutoSize = false;
            _lblTitleMan6.UseMnemonic = false;
            _lblTitleMan6.Font = AppTheme.ChuTieuDeMan;
            _lblTitleMan6.ForeColor = AppTheme.TieuDeMau;
            _lblTitleMan6.BackColor = AppTheme.NenTrang;
            _lblTitleMan6.Text = LaCheDoXemTruoc
                ? "Xem trước hiển thị bệnh lý, triệu chứng và thuốc"
                : "Tra cứu triệu chứng, bệnh lý và thuốc";

            _searchBarMan6.PlaceholderText = LaCheDoXemTruoc
                ? "Nhập tên bệnh, thuốc hoặc triệu chứng cần kiểm tra hiển thị..."
                : "Nhập tên bệnh, tên thuốc hoặc triệu chứng (VD: Cảm cúm, Ói, Paracetamol)...";
            _searchBarMan6.TextChanged += (_, _) =>
            {
                if (_lblLoiTimKiemMan6.Visible)
                {
                    _lblLoiTimKiemMan6.Visible = false;
                    BoTriMan6();
                }
            };
            _searchBarMan6.EnterPressed += (_, _) => _ = ChayAsyncAnToan(ThucHienTimKiemTuMan6Async);

            _btnSearchMan6.Text = "Tìm kiếm";
            _btnSearchMan6.Kieu = KieuNut.Chinh;
            _btnSearchMan6.BanKinhBo = 10;
            _btnSearchMan6.Font = AppTheme.ChuNut;
            _btnSearchMan6.Click += (_, _) => _ = ChayAsyncAnToan(ThucHienTimKiemTuMan6Async);

            _btnBoLocMan6.Text = "Bộ lọc ▾";
            _btnBoLocMan6.Kieu = KieuNut.Vien;
            _btnBoLocMan6.BanKinhBo = 10;
            _btnBoLocMan6.Font = AppTheme.ChuNut;
            _btnBoLocMan6.LucideIcon = LucideIconKind.Filter;
            _btnBoLocMan6.Click += (_, _) => BatTatPopoverBoLoc(_btnBoLocMan6);

            _lblLoiTimKiemMan6.AutoSize = false;
            _lblLoiTimKiemMan6.UseMnemonic = false;
            _lblLoiTimKiemMan6.Font = AppTheme.ChuNhoDam;
            _lblLoiTimKiemMan6.ForeColor = AppTheme.Loi;
            _lblLoiTimKiemMan6.BackColor = AppTheme.NenTrang;
            _lblLoiTimKiemMan6.Visible = false;
            _lblLoiTimKiemMan6.Text = LaCheDoXemTruoc
                ? "Vui lòng nhập tên bệnh/thuốc hoặc chọn ít nhất 1 triệu chứng hay bộ lọc để xem trước."
                : "Vui lòng nhập tên bệnh/thuốc hoặc chọn ít nhất 1 triệu chứng hay bộ lọc để tra cứu.";

            _flpChipMan6.BackColor = AppTheme.NenTrang;
            _flpChipMan6.WrapContents = true;

            _cardSearchMan6.Controls.AddRange(new Control[]
            {
                _lblTitleMan6, _searchBarMan6, _btnSearchMan6, _btnBoLocMan6, _lblLoiTimKiemMan6, _flpChipMan6
            });

            _bannerKhaoSatMan6.MoKhaoSat += () => _shell.MoTrangKhaoSatNhanh();
            _bannerKhaoSatMan6.DaTat += () =>
            {
                _daTatGoiYKhaoSat = true;
                _bannerKhaoSatMan6.Visible = false;
                BoTriMan6();
            };

            _cardTrieuChung.BackColor = AppTheme.NenTrang;
            _cardTrieuChung.Paint += VeVienThe(_cardTrieuChung, 12);

            _lblTrieuChungHead.AutoSize = false;
            _lblTrieuChungHead.UseMnemonic = false;
            _lblTrieuChungHead.Font = AppTheme.ChuTieuDeThe;
            _lblTrieuChungHead.ForeColor = AppTheme.TieuDeMau;
            _lblTrieuChungHead.BackColor = AppTheme.NenTrang;
            _lblTrieuChungHead.Text = "Chọn triệu chứng theo nhóm cơ quan";

            _lblTrieuChungHint.AutoSize = false;
            _lblTrieuChungHint.UseMnemonic = false;
            _lblTrieuChungHint.Font = AppTheme.ChuNhoDam;
            _lblTrieuChungHint.ForeColor = AppTheme.Chinh;
            _lblTrieuChungHint.BackColor = AppTheme.NenTrang;
            _lblTrieuChungHint.TextAlign = ContentAlignment.MiddleRight;
            _lblTrieuChungHint.Text = "Có thể kết hợp nhiều nhóm cơ quan";

            var nhoms = _shell.TraCuuService.LayDanhSachNhomCoQuan();
            static (LucideIconKind Icon, Color Mau, Color Bg) StyleNhom(string ma) => ma.ToLowerInvariant() switch
            {
                "hohap" => (LucideIconKind.Lungs, Color.FromArgb(29, 99, 184), Color.FromArgb(225, 240, 255)),
                "tieuhoa" => (LucideIconKind.Stomach, Color.FromArgb(15, 118, 110), Color.FromArgb(220, 247, 243)),
                "dalieu" => (LucideIconKind.SkinCare, Color.FromArgb(180, 83, 9), Color.FromArgb(254, 243, 199)),
                "toanthan" => (LucideIconKind.BodyOutline, Color.FromArgb(67, 56, 202), Color.FromArgb(238, 242, 255)),
                "timmach" => (LucideIconKind.HeartPulse, Color.FromArgb(190, 18, 60), Color.FromArgb(255, 228, 230)),
                "thankinh" => (LucideIconKind.Brain, Color.FromArgb(109, 40, 217), Color.FromArgb(237, 233, 254)),
                "coxuongkhop" => (LucideIconKind.Bone, Color.FromArgb(4, 120, 87), Color.FromArgb(209, 250, 229)),
                _ => (LucideIconKind.Stomach, Color.FromArgb(29, 99, 184), Color.FromArgb(225, 240, 255))
            };

            for (int i = 0; i < nhoms.Count; i++)
            {
                var n = nhoms[i];
                var st = StyleNhom(n.Ma);
                var card = new TheNhomCoQuan(n, st.Icon, st.Mau, st.Bg)
                {
                    DangChon = n.Ma == _nhomDangChonMan6
                };
                string ma = n.Ma;
                card.Click += (_, _) =>
                {
                    _popoverBoLoc.Visible = false;
                    _nhomDangChonMan6 = ma;
                    foreach (var c in _cardsNhom)
                        c.DangChon = c.Ma == ma;
                    CuonCarouselDenNhom(ma);
                    NapTrieuChungMan6();
                    CapNhatChipMan6();
                };
                _cardsNhom.Add(card);
                _cardTrieuChung.Controls.Add(card);
            }

            _btnPrevNhom.Text = string.Empty;
            _btnPrevNhom.Kieu = KieuNut.Vien;
            _btnPrevNhom.BanKinhBo = 8;
            _btnPrevNhom.LucideIcon = LucideIconKind.ChevronLeft;
            _btnPrevNhom.Click += (_, _) =>
            {
                if (_carouselOffset > 0)
                {
                    _carouselOffset--;
                    BoTriMan6();
                }
            };

            _btnNextNhom.Text = string.Empty;
            _btnNextNhom.Kieu = KieuNut.Vien;
            _btnNextNhom.BanKinhBo = 8;
            _btnNextNhom.LucideIcon = LucideIconKind.ChevronRight;
            _btnNextNhom.Click += (_, _) =>
            {
                int maxOff = Math.Max(0, _cardsNhom.Count - SoTheNhomHienThi);
                if (_carouselOffset < maxOff)
                {
                    _carouselOffset++;
                    BoTriMan6();
                }
            };

            _flpTrieuChungMan6.BackColor = AppTheme.NenTrang;
            _flpTrieuChungMan6.WrapContents = true;

            _lblChonTomTat.AutoSize = false;
            _lblChonTomTat.UseMnemonic = false;
            _lblChonTomTat.Font = AppTheme.ChuThuong;
            _lblChonTomTat.ForeColor = AppTheme.ChuPhu;
            _lblChonTomTat.BackColor = AppTheme.NenTrang;
            _lblChonTomTat.TextAlign = ContentAlignment.MiddleLeft;

            _btnXoaChonMan6.Text = "Xóa chọn";
            _btnXoaChonMan6.Kieu = KieuNut.Vien;
            _btnXoaChonMan6.BanKinhBo = 8;
            _btnXoaChonMan6.Font = AppTheme.ChuNut;
            _btnXoaChonMan6.Click += (_, _) =>
            {
                _trieuChungChon.Clear();
                DatLaiBoLoc();
                _lblLoiTimKiemMan6.Visible = false;
                ChaySauSuKien(() =>
                {
                    NapTrieuChungMan6();
                    CapNhatChipMan6();
                    CapNhatNhanNutBoLoc();
                });
            };

            _btnTraCuuTrieuChung.Text = LaCheDoXemTruoc ? "Xem trước kết quả →" : "Tra cứu triệu chứng →";
            _btnTraCuuTrieuChung.Kieu = KieuNut.Chinh;
            _btnTraCuuTrieuChung.BanKinhBo = 8;
            _btnTraCuuTrieuChung.Font = AppTheme.ChuNut;
            _btnTraCuuTrieuChung.Click += (_, _) => _ = ChayAsyncAnToan(ThucHienTimKiemTuMan6Async);

            _cardTrieuChung.Controls.AddRange(new Control[]
            {
                _lblTrieuChungHead, _lblTrieuChungHint, _btnPrevNhom, _btnNextNhom,
                _flpTrieuChungMan6, _lblChonTomTat, _btnXoaChonMan6, _btnTraCuuTrieuChung
            });

            _man6Inner.Controls.AddRange(new Control[] { _cardSearchMan6, _bannerKhaoSatMan6, _cardTrieuChung });
            _viewMan6.Controls.Add(_man6Inner);
        }

        private async Task ThucHienTimKiemTuMan6Async()
        {
            _tuKhoaHienTai = _searchBarMan6.Text.Trim();
            _tuKhaoSatFlag = false;

            bool coDuLieu =
                !string.IsNullOrWhiteSpace(_tuKhoaHienTai) ||
                _trieuChungChon.Count > 0 ||
                !string.IsNullOrEmpty(_nhomLocMan7) ||
                _locChiDuVaVua ||
                _locChiCanhBao115 ||
                _locChiThuocKhongKeDon ||
                _locChiBacSiDangRanh;

            if (!coDuLieu)
            {
                _lblLoiTimKiemMan6.Text = "Bạn chưa nhập thông tin tìm kiếm hoặc chọn triệu chứng/bộ lọc nào.";
                _lblLoiTimKiemMan6.Visible = true;
                BoTriMan6();
                _searchBarMan6.FocusNhap();
                return;
            }

            _lblLoiTimKiemMan6.Visible = false;
            await ThucHienTimKiemVaHienMan7Async();
        }

        private void NapTrieuChungMan6()
        {
            var nhom = _shell.TraCuuService.LayDanhSachNhomCoQuan().First(n => n.Ma == _nhomDangChonMan6);
            _lblTrieuChungHead.Text = $"Chọn triệu chứng nhóm {nhom.Ten}";

            _flpTrieuChungMan6.SuspendLayout();
            XoaVaHuyCon(_flpTrieuChungMan6);
            _tilesTrieuChung.Clear();

            foreach (var tc in _shell.TraCuuService.LayTrieuChungTheoNhom(_nhomDangChonMan6))
            {
                var tile = new OTichVienBo(tc.Ten, _trieuChungChon.Contains(tc.Id))
                {
                    ChoPhepXuongDong = true,
                    Margin = new Padding(0, 0, this.Px(10), this.Px(8))
                };
                _tipTrieuChung.SetToolTip(tile, string.IsNullOrWhiteSpace(tc.MoTa) ? tc.Ten : $"{tc.Ten}\n{tc.MoTa}");
                int id = tc.Id;
                tile.CheckedChanged += (_, _) =>
                {
                    if (tile.Checked) _trieuChungChon.Add(id);
                    else _trieuChungChon.Remove(id);
                    _lblLoiTimKiemMan6.Visible = false;
                    CapNhatChipMan6();
                    CapNhatNhanNutBoLoc();
                };
                _tilesTrieuChung.Add(tile);
                _flpTrieuChungMan6.Controls.Add(tile);
            }
            _flpTrieuChungMan6.ResumeLayout();
            BoTriMan6();
        }

        private void CapNhatChipMan6()
        {
            _flpChipMan6.SuspendLayout();
            XoaVaHuyCon(_flpChipMan6);

            bool coDieuKien = _trieuChungChon.Count > 0 || !string.IsNullOrEmpty(_nhomLocMan7) ||
                              _locChiDuVaVua || _locChiCanhBao115 ||
                              _locChiThuocKhongKeDon || _locChiBacSiDangRanh ||
                              _kieuSapXep != KieuSapXepTraCuu.MucKhopGiamDan;

            if (coDieuKien)
            {
                _flpChipMan6.Controls.Add(new Label
                {
                    AutoSize = true,
                    UseMnemonic = false,
                    Font = AppTheme.ChuNhoDam,
                    ForeColor = AppTheme.ChuPhu,
                    Margin = new Padding(0, this.Px(6), this.Px(8), 0),
                    Text = "Đang áp dụng:"
                });

                if (!string.IsNullOrEmpty(_nhomLocMan7))
                {
                    var nh = _shell.TraCuuService.TimNhomTheoTenHoacMa(_nhomLocMan7);
                    var chipNh = new ChipDieuKien($"Nhóm: {nh?.Ten ?? _nhomLocMan7}", false);
                    chipNh.Click += (_, _) => ChaySauSuKien(() => { _nhomLocMan7 = null; CapNhatChipMan6(); CapNhatNhanNutBoLoc(); });
                    _flpChipMan6.Controls.Add(chipNh);
                }
                if (_kieuSapXep != KieuSapXepTraCuu.MucKhopGiamDan)
                {
                    var chipSort = new ChipDieuKien($"Xếp: {TenSapXep(_kieuSapXep)}", false);
                    chipSort.Click += (_, _) => ChaySauSuKien(() => { _kieuSapXep = KieuSapXepTraCuu.MucKhopGiamDan; CapNhatChipMan6(); CapNhatNhanNutBoLoc(); });
                    _flpChipMan6.Controls.Add(chipSort);
                }
                if (_locChiDuVaVua)
                {
                    var c = new ChipDieuKien("Mức Đủ & Vừa", false);
                    c.Click += (_, _) => ChaySauSuKien(() => { _locChiDuVaVua = false; CapNhatChipMan6(); CapNhatNhanNutBoLoc(); });
                    _flpChipMan6.Controls.Add(c);
                }
                if (_locChiCanhBao115)
                {
                    var c = new ChipDieuKien("Cảnh báo nguy cơ", true);
                    c.Click += (_, _) => ChaySauSuKien(() => { _locChiCanhBao115 = false; CapNhatChipMan6(); CapNhatNhanNutBoLoc(); });
                    _flpChipMan6.Controls.Add(c);
                }
                if (_locChiThuocKhongKeDon)
                {
                    var c = new ChipDieuKien("Có thuốc không kê đơn", false);
                    c.Click += (_, _) => ChaySauSuKien(() => { _locChiThuocKhongKeDon = false; CapNhatChipMan6(); CapNhatNhanNutBoLoc(); });
                    _flpChipMan6.Controls.Add(c);
                }
                if (_locChiBacSiDangRanh)
                {
                    var c = new ChipDieuKien("Bác sĩ đang rảnh", false, mauMint: true);
                    c.Click += (_, _) => ChaySauSuKien(() => { _locChiBacSiDangRanh = false; CapNhatChipMan6(); CapNhatNhanNutBoLoc(); });
                    _flpChipMan6.Controls.Add(c);
                }

                foreach (int id in _trieuChungChon.ToList())
                {
                    var tc = _shell.TraCuuService.TimTrieuChungTheoId(id);
                    if (tc == null) continue;
                    int cap = id;
                    var chip = new ChipDieuKien(tc.Ten, tc.MucNguyHiem > 0);
                    chip.Click += (_, _) => ChaySauSuKien(() =>
                    {
                        _trieuChungChon.Remove(cap);
                        NapTrieuChungMan6();
                        CapNhatChipMan6();
                        CapNhatNhanNutBoLoc();
                    });
                    _flpChipMan6.Controls.Add(chip);
                }

                var nutXoa = new FlatButton
                {
                    Text = "Xóa lọc",
                    Kieu = KieuNut.DoSang,
                    BanKinhBo = 7,
                    Font = new Font(AppTheme.ChuNhoDam.FontFamily, 8.8F, FontStyle.Bold),
                    Size = new Size(this.Px(78), this.Px(26)),
                    Margin = new Padding(this.Px(4), this.Px(2), 0, 0)
                };
                nutXoa.Click += (_, _) => ChaySauSuKien(() =>
                {
                    _trieuChungChon.Clear();
                    DatLaiBoLoc();
                    NapTrieuChungMan6();
                    CapNhatChipMan6();
                    CapNhatNhanNutBoLoc();
                });
                _flpChipMan6.Controls.Add(nutXoa);
            }

            if (_trieuChungChon.Count == 0)
            {
                _lblChonTomTat.Text = "Chưa chọn triệu chứng nào — chọn các ô bên trên hoặc dùng thanh tìm kiếm.";
            }
            else
            {
                var tenList = _trieuChungChon
                    .Select(id => _shell.TraCuuService.TimTrieuChungTheoId(id)?.Ten ?? "")
                    .Where(s => s.Length > 0);
                _lblChonTomTat.Text = $"Đã chọn ({_trieuChungChon.Count}): {string.Join(", ", tenList)}";
            }

            _btnXoaChonMan6.Visible = _trieuChungChon.Count > 0;
            _flpChipMan6.ResumeLayout();
            BoTriMan6();
        }

        // ==================== MAN 7 & 7c: KET QUA & BO LOC PILL + CHIP (1 THANH TIM KIEM DUY NHAT O MAN 6) ====================
        private void TaoViewMan7()
        {
            _viewMan7.Dock = DockStyle.Fill;
            _viewMan7.BackColor = AppTheme.Nen;
            _viewMan7.AutoScroll = true;

            _man7Inner.BackColor = AppTheme.Nen;

            _cardBoLocMan7.BackColor = AppTheme.NenTrang;
            _cardBoLocMan7.Paint += VeVienThe(_cardBoLocMan7, 12);

            _btnQuayMan6.Text = LaCheDoXemTruoc ? "Quay lại xem trước" : "Quay lại tra cứu";
            _btnQuayMan6.Kieu = KieuNut.Vien;
            _btnQuayMan6.BanKinhBo = 8;
            _btnQuayMan6.LucideIcon = LucideIconKind.ArrowLeft;
            _btnQuayMan6.Font = AppTheme.ChuNhoDam;
            _btnQuayMan6.Click += (_, _) =>
            {
                _searchBarMan6.Text = _tuKhoaHienTai;
                NapTrieuChungMan6();
                CapNhatChipMan6();
                ChuyenCheDo(CheDoManTraCuu.ChonTrieuChung);
            };

            _lblTieuDeMan7.AutoSize = false;
            _lblTieuDeMan7.UseMnemonic = false;
            _lblTieuDeMan7.Font = AppTheme.ChuTieuDeThe;
            _lblTieuDeMan7.ForeColor = AppTheme.TieuDeMau;
            _lblTieuDeMan7.BackColor = AppTheme.NenTrang;
            _lblTieuDeMan7.Text = LaCheDoXemTruoc ? "Kết quả xem trước y khoa" : "Kết quả tra cứu";
            _lblTieuDeMan7.TextAlign = ContentAlignment.MiddleLeft;

            _btnBoLocMan7.Text = "Bộ lọc ▾";
            _btnBoLocMan7.Kieu = KieuNut.Vien;
            _btnBoLocMan7.BanKinhBo = 8;
            _btnBoLocMan7.Font = AppTheme.ChuNut;
            _btnBoLocMan7.LucideIcon = LucideIconKind.Filter;
            _btnBoLocMan7.Click += (_, _) => BatTatPopoverBoLoc(_btnBoLocMan7);

            _flpPills.BackColor = AppTheme.NenTrang;
            _flpPills.WrapContents = true;

            _flpChipMan7.BackColor = AppTheme.NenTrang;
            _flpChipMan7.WrapContents = true;

            _cardBoLocMan7.Controls.AddRange(new Control[]
            {
                _btnQuayMan6, _lblTieuDeMan7, _btnBoLocMan7, _flpPills, _flpChipMan7
            });

            // Banner tu dong nghia (chen trong _lbl... 4px de khong che mat vien)
            _pnlDongNghia.BackColor = AppTheme.Nen;
            _pnlDongNghia.Visible = false;
            _pnlDongNghia.Paint += VeBanner(_pnlDongNghia, AppTheme.ChipXanh, AppTheme.ChinhNhat, 1.4f);
            _pnlDongNghia.Resize += (_, _) => _pnlDongNghia.Invalidate();
            _lblDongNghia.AutoSize = false;
            _lblDongNghia.UseMnemonic = false;
            _lblDongNghia.Font = AppTheme.ChuNhoDam;
            _lblDongNghia.ForeColor = AppTheme.Chinh;
            _lblDongNghia.BackColor = AppTheme.ChipXanh;
            _lblDongNghia.TextAlign = ContentAlignment.MiddleLeft;
            _pnlDongNghia.Controls.Add(_lblDongNghia);

            // Banner canh bao muc 1 / 2 -> khuyen cao den benh vien + hoi mo huong dan so cuu & QR y te (KHONG goi 115)
            _pnlCanhBao115.BackColor = AppTheme.Nen;
            _pnlCanhBao115.Visible = false;
            _pnlCanhBao115.Paint += (_, e) =>
            {
                bool muc2 = _mucNguyHiemMan7 >= 2;
                Color bg = muc2 ? Color.FromArgb(254, 242, 242) : Color.FromArgb(255, 247, 237);
                Color bd = muc2 ? Color.FromArgb(220, 38, 38) : Color.FromArgb(234, 88, 12);
                VeBanner(_pnlCanhBao115, bg, bd, 1.55f)(_pnlCanhBao115, e);
            };
            _pnlCanhBao115.Resize += (_, _) => _pnlCanhBao115.Invalidate();
            _lblCanhBao115.AutoSize = false;
            _lblCanhBao115.UseMnemonic = false;
            _lblCanhBao115.Font = AppTheme.ChuDam;
            _lblCanhBao115.ForeColor = AppTheme.Loi;
            _lblCanhBao115.BackColor = Color.FromArgb(254, 242, 242);
            _lblCanhBao115.TextAlign = ContentAlignment.MiddleLeft;
            _btnGoi115.Text = "Sơ cứu & In nhanh QR";
            _btnGoi115.Kieu = KieuNut.DoSang;
            _btnGoi115.BanKinhBo = 8;
            _btnGoi115.LucideIcon = LucideIconKind.QrCode;
            _btnGoi115.Click += (_, _) => MoHopCanhBaoYTe();
            _pnlCanhBao115.Controls.AddRange(new Control[] { _lblCanhBao115, _btnGoi115 });

            // Banner vang thieu du lieu + loc pheu: Vang dam net ro ca 4 canh
            Color nenVangDam = Color.FromArgb(254, 243, 199);   // #FEF3C7
            Color vienVangDam = Color.FromArgb(217, 119, 6);    // #D97706
            Color chuVangDam = Color.FromArgb(146, 64, 14);     // #92400E
            _pnlLocPheu.BackColor = AppTheme.Nen;
            _pnlLocPheu.Visible = false;
            _pnlLocPheu.Paint += VeBanner(_pnlLocPheu, nenVangDam, vienVangDam, 1.65f);
            _pnlLocPheu.Resize += (_, _) => _pnlLocPheu.Invalidate();
            _lblLocPheu.AutoSize = false;
            _lblLocPheu.UseMnemonic = false;
            _lblLocPheu.Font = AppTheme.ChuNhoDam;
            _lblLocPheu.ForeColor = chuVangDam;
            _lblLocPheu.BackColor = nenVangDam;
            _lblLocPheu.Text = "Dữ liệu triệu chứng còn ít, vui lòng chọn thêm:";
            _lblLocPheu.TextAlign = ContentAlignment.MiddleLeft;
            _flpPheuButtons.BackColor = nenVangDam;
            _flpPheuButtons.WrapContents = true;
            _pnlLocPheu.Controls.AddRange(new Control[] { _lblLocPheu, _flpPheuButtons });

            // Khoi thuoc khop truc tiep (khi tim theo ten thuoc nhu Paracetamol)
            _pnlThuocKhop.BackColor = AppTheme.NenTrang;
            _pnlThuocKhop.Visible = false;
            _pnlThuocKhop.Paint += VeVienThe(_pnlThuocKhop, 12);

            _pnlRowDem.BackColor = AppTheme.Nen;
            _lblDemKetQua.AutoSize = false;
            _lblDemKetQua.UseMnemonic = false;
            _lblDemKetQua.Font = AppTheme.ChuDam;
            _lblDemKetQua.ForeColor = AppTheme.TieuDeMau;
            _lblDemKetQua.BackColor = AppTheme.Nen;
            _lblDemKetQua.TextAlign = ContentAlignment.MiddleLeft;

            _btnNhanBacSiMan7.Text = "Nhắn tin bác sĩ (kèm phiếu)";
            _btnNhanBacSiMan7.Kieu = KieuNut.Chinh;
            _btnNhanBacSiMan7.BanKinhBo = 8;
            _btnNhanBacSiMan7.LucideIcon = LucideIconKind.MessageSquare;
            _btnNhanBacSiMan7.Visible = false;
            _btnNhanBacSiMan7.Click += (_, _) =>
            {
                if (_bacSiHopLeMan7 != null)
                {
                    HopThoaiXemTruocGuiBacSi.Hien(this, _bacSiHopLeMan7, _shell.PhieuKhaoSatGanNhat, _shell.TraCuuService);
                }
                else
                {
                    HopThoaiThongBao.Hien(FindForm(),
                        "Chưa có bác sĩ nhận phiếu",
                        "Hiện chưa có bác sĩ chuyên khoa phù hợp đang nhận phiếu.\n\nVui lòng vào phần Báo lỗi / Góp ý gửi yêu cầu để được hỗ trợ bổ sung. Phiếu khảo sát nhanh của bạn vẫn được lưu lại trong phiên để gửi sau.",
                        LucideIconKind.Lock,
                        AppTheme.Chinh,
                        AppTheme.ChipXanh,
                        "Đã hiểu");
                }
            };
            _pnlRowDem.Controls.AddRange(new Control[] { _lblDemKetQua, _btnNhanBacSiMan7 });

            _pnlDanhSachKetQua.BackColor = AppTheme.Nen;

            _man7Inner.Controls.AddRange(new Control[]
            {
                _cardBoLocMan7, _pnlDongNghia, _pnlCanhBao115, _pnlLocPheu, _pnlThuocKhop, _pnlRowDem, _pnlDanhSachKetQua
            });
            _viewMan7.Controls.Add(_man7Inner);
        }

        private Task RunOnUiAsync(Action action)
        {
            if (IsDisposed || !IsHandleCreated) return Task.CompletedTask;
            if (!InvokeRequired)
            {
                action();
                return Task.CompletedTask;
            }
            var tcs = new TaskCompletionSource();
            BeginInvoke(new Action(() =>
            {
                try
                {
                    if (!IsDisposed) action();
                    tcs.TrySetResult();
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
            }));
            return tcs.Task;
        }

        // Tra cứu: bấm tìm kiếm bất đồng bộ (async/await) -> gọi Server và đổ kết quả + banner 115 lên màn hình.
        private async Task ThucHienTimKiemVaHienMan7Async()
        {
            // Hủy yêu cầu tìm kiếm cũ nếu người dùng gõ hoặc bấm liên tiếp để không đè kết quả.
            int version = Interlocked.Increment(ref _searchVersion);
            CancellationTokenSource? prev = _ctsTimKiem;
            var cts = new CancellationTokenSource();
            _ctsTimKiem = cts;
            try { prev?.Cancel(); prev?.Dispose(); } catch { }

            // Gửi từ khóa, thẻ triệu chứng và bộ lọc qua TraCuuClientService.
            var kq = await _shell.TraCuuService.TimKiemAsync(
                _tuKhoaHienTai,
                _trieuChungChon,
                _nhomLocMan7,
                _kieuSapXep,
                _locChiDuVaVua,
                _locChiCanhBao115,
                _locChiThuocKhongKeDon,
                _locChiBacSiDangRanh,
                cts.Token);

            var fullRes = string.IsNullOrEmpty(_nhomLocMan7)
                ? kq
                : await _shell.TraCuuService.TimKiemAsync(
                    _tuKhoaHienTai, _trieuChungChon, null, _kieuSapXep,
                    _locChiDuVaVua, _locChiCanhBao115, _locChiThuocKhongKeDon, _locChiBacSiDangRanh, cts.Token);

            if (IsDisposed || cts.IsCancellationRequested || version != _searchVersion) return;

            await RunOnUiAsync(() =>
            {
                if (IsDisposed || version != _searchVersion) return;
                _ketQuaGanNhat = kq;
                _hienKetQuaIt = false;
                _daNoiServerTcp = _ketQuaGanNhat.DaKetNoiServerTcp;
                _trangThaiKetNoi = _daNoiServerTcp ? "Đã kết nối máy chủ" : "Chế độ giao diện cục bộ";

                if (!_shell.CheDoCapture)
                    GhiLichSuTimKiem(kq);

                CapNhatNhanNutBoLoc();
                NapGiaoDienMan7DongBo(_ketQuaGanNhat, fullRes);
                ChuyenCheDo(CheDoManTraCuu.KetQuaLoc);
            });
        }

        private void GhiLichSuTimKiem(KetQuaTraCuuTongHop kq)
        {
            var dsTenTc = _trieuChungChon
                .Select(id => _shell.TraCuuService.TimTrieuChungTheoId(id)?.Ten)
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Cast<string>()
                .ToList();

            var boLocLabels = new List<string>();
            if (!string.IsNullOrWhiteSpace(_nhomLocMan7))
            {
                string tenNhom = _shell.TraCuuService.TimNhomTheoTenHoacMa(_nhomLocMan7)?.Ten ?? _nhomLocMan7!;
                boLocLabels.Add($"Nhóm {tenNhom}");
            }
            if (_locChiDuVaVua) boLocLabels.Add("Đủ & Vừa");
            if (_locChiCanhBao115) boLocLabels.Add("Cảnh báo 115");
            if (_locChiThuocKhongKeDon) boLocLabels.Add("Thuốc không kê đơn");
            if (_locChiBacSiDangRanh) boLocLabels.Add("Bác sĩ đang rảnh");
            if (_kieuSapXep != KieuSapXepTraCuu.MucKhopGiamDan) boLocLabels.Add(TenSapXep(_kieuSapXep));

            string loai;
            string tuKhoa;
            if (_tuKhaoSatFlag)
            {
                loai = "Khảo sát nhanh";
                string tenNhom = !string.IsNullOrWhiteSpace(_nhomLocMan7)
                    ? (_shell.TraCuuService.TimNhomTheoTenHoacMa(_nhomLocMan7)?.Ten ?? _nhomLocMan7!)
                    : (_shell.TraCuuService.TimNhomTheoTenHoacMa(_nhomDangChonMan6)?.Ten ?? "Tổng quát");
                string tcText = dsTenTc.Count > 0 ? string.Join(", ", dsTenTc) : "Phiếu 6 phần A–F";
                tuKhoa = $"[Khảo sát nhanh] {tenNhom}: {tcText}";
            }
            else if (!string.IsNullOrWhiteSpace(_tuKhoaHienTai))
            {
                loai = (kq.ThuocKhopTuKhoa.Count > 0 && kq.KetQua.Count == 0) ? "Thuốc" : "Bệnh";
                tuKhoa = dsTenTc.Count > 0
                    ? $"{_tuKhoaHienTai} ({string.Join(", ", dsTenTc)})"
                    : _tuKhoaHienTai;
            }
            else if (dsTenTc.Count > 0)
            {
                loai = "Triệu chứng";
                tuKhoa = string.Join(", ", dsTenTc);
            }
            else if (boLocLabels.Count > 0)
            {
                loai = "Bộ lọc";
                tuKhoa = "Lọc: " + string.Join(" · ", boLocLabels);
            }
            else
            {
                return;
            }

            string moTa = kq.KetQua.Count > 0
                ? $"Gợi ý hàng đầu: {kq.KetQua[0].Benh.TenBenh} · {kq.KetQua.Count} kết quả"
                : (kq.ThuocKhopTuKhoa.Count > 0
                    ? $"Thuốc {kq.ThuocKhopTuKhoa[0].TenThuoc} · {kq.ThuocKhopTuKhoa[0].HoatChat}"
                    : "Chưa có kết quả khớp hoàn toàn");

            _shell.TraCuuService.GhiLichSuTraCuu(
                tuKhoa,
                loai,
                moTa,
                kq.KetQua.FirstOrDefault()?.Benh.Id,
                kq.KetQua.Count + kq.ThuocKhopTuKhoa.Count);
        }

        internal async Task MoKetQuaLocCanhBaoChoCaptureAsync()
        {
            _tuKhoaHienTai = string.Empty;
            _trieuChungChon.Clear();
            _nhomLocMan7 = null;
            _kieuSapXep = KieuSapXepTraCuu.MucKhopGiamDan;
            _locChiDuVaVua = false;
            _locChiCanhBao115 = true;
            _locChiThuocKhongKeDon = false;
            _locChiBacSiDangRanh = false;
            _tuKhaoSatFlag = false;
            await ThucHienTimKiemVaHienMan7Async();
        }

        internal async Task MoKetQuaBoLocBsRanhDuVuaChoCaptureAsync(
            int[]? symptomIds,
            bool chiDuVaVua,
            bool chiBsRanh,
            bool chiOtc = false)
        {
            _tuKhoaHienTai = string.Empty;
            _trieuChungChon.Clear();
            if (symptomIds != null)
            {
                foreach (int id in symptomIds) _trieuChungChon.Add(id);
            }
            _nhomLocMan7 = null;
            _kieuSapXep = KieuSapXepTraCuu.MucKhopGiamDan;
            _locChiDuVaVua = chiDuVaVua;
            _locChiCanhBao115 = false;
            _locChiThuocKhongKeDon = chiOtc;
            _locChiBacSiDangRanh = chiBsRanh;
            _tuKhaoSatFlag = false;
            await ThucHienTimKiemVaHienMan7Async();
        }

        private static string TenSapXep(KieuSapXepTraCuu kieu) => kieu switch
        {
            KieuSapXepTraCuu.PhoBienNhat => "Phổ biến nhất",
            KieuSapXepTraCuu.MoiNhat => "Mới nhất",
            KieuSapXepTraCuu.TenBenhAZ => "Tên bệnh (A–Z)",
            _ => "Mức khớp giảm dần"
        };

        private void NapGiaoDienMan7DongBo(KetQuaTraCuuTongHop res, KetQuaTraCuuTongHop fullRes)
        {
            string nhanMacDinhMan7 = LaCheDoXemTruoc ? "Kết quả xem trước y khoa" : "Kết quả tra cứu";
            string nhanTuKhoaMan7 = LaCheDoXemTruoc
                ? $"Kết quả xem trước · \"{_tuKhoaHienTai}\""
                : $"Kết quả tra cứu · \"{_tuKhoaHienTai}\"";
            _lblTieuDeMan7.Text = string.IsNullOrWhiteSpace(_tuKhoaHienTai)
                ? nhanMacDinhMan7
                : nhanTuKhoaMan7;

            _flpPills.SuspendLayout();
            XoaVaHuyCon(_flpPills);
            void ThemPill(string? ma, string text)
            {
                var p = new PillBoLocButton(text, string.Equals(_nhomLocMan7, ma, StringComparison.OrdinalIgnoreCase));
                p.Click += (_, _) => ChaySauSuKien(() =>
                {
                    _nhomLocMan7 = ma;
                    _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async);
                });
                _flpPills.Controls.Add(p);
            }
            ThemPill(null, $"Tất cả ({fullRes.KetQua.Count})");
            foreach (var nhom in _shell.TraCuuService.LayDanhSachNhomCoQuan())
            {
                int cnt = fullRes.KetQua.Count(x => string.Equals(x.Benh.MaNhom, nhom.Ma, StringComparison.OrdinalIgnoreCase));
                ThemPill(nhom.Ma, $"{nhom.Ten} ({cnt})");
            }
            _flpPills.ResumeLayout();

            // Dai chip dieu kien dang ap dung
            _flpChipMan7.SuspendLayout();
            XoaVaHuyCon(_flpChipMan7);
            bool coChip = _tuKhaoSatFlag || !string.IsNullOrEmpty(_nhomLocMan7) ||
                          !string.IsNullOrWhiteSpace(_tuKhoaHienTai) || _trieuChungChon.Count > 0 ||
                          _locChiDuVaVua || _locChiCanhBao115 || _locChiThuocKhongKeDon || _locChiBacSiDangRanh ||
                          _kieuSapXep != KieuSapXepTraCuu.MucKhopGiamDan;

            if (coChip)
            {
                _flpChipMan7.Controls.Add(new Label
                {
                    AutoSize = true,
                    UseMnemonic = false,
                    Font = AppTheme.ChuNhoDam,
                    ForeColor = AppTheme.ChuPhu,
                    Margin = new Padding(0, this.Px(5), this.Px(8), 0),
                    Text = "Đang lọc:"
                });

                if (_tuKhaoSatFlag)
                {
                    // Sau khao sat xong chi hien chip [Tu khao sat X] de gon gang va ro nguon
                    var chipKs = new ChipDieuKien("Từ khảo sát", false, mauMint: true);
                    chipKs.Click += (_, _) => ChaySauSuKien(() =>
                    {
                        _tuKhaoSatFlag = false;
                        _trieuChungChon.Clear();
                        _nhomLocMan7 = null;
                        NapTrieuChungMan6();
                        CapNhatChipMan6();
                        CapNhatNhanNutBoLoc();
                        ChuyenCheDo(CheDoManTraCuu.ChonTrieuChung);
                    });
                    _flpChipMan7.Controls.Add(chipKs);
                }
                else
                {
                    if (!string.IsNullOrEmpty(_nhomLocMan7))
                    {
                        var nh = _shell.TraCuuService.TimNhomTheoTenHoacMa(_nhomLocMan7);
                        var chipNh = new ChipDieuKien(nh?.Ten ?? _nhomLocMan7, false);
                        chipNh.Click += (_, _) => ChaySauSuKien(() => { _nhomLocMan7 = null; _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async); });
                        _flpChipMan7.Controls.Add(chipNh);
                    }
                    if (!string.IsNullOrWhiteSpace(_tuKhoaHienTai))
                    {
                        var tokens = TachTuKhoaHienThi(_tuKhoaHienTai);
                        if (tokens.Count <= 1)
                        {
                            var chipKw = new ChipDieuKien($"Từ khóa: {_tuKhoaHienTai.Trim()}", false);
                            chipKw.Click += (_, _) => ChaySauSuKien(() =>
                            {
                                _tuKhoaHienTai = string.Empty;
                                _searchBarMan6.Text = string.Empty;
                                if (_trieuChungChon.Count == 0 && string.IsNullOrEmpty(_nhomLocMan7))
                                {
                                    CapNhatChipMan6();
                                    CapNhatNhanNutBoLoc();
                                    ChuyenCheDo(CheDoManTraCuu.ChonTrieuChung);
                                }
                                else
                                {
                                    _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async);
                                }
                            });
                            _flpChipMan7.Controls.Add(chipKw);
                        }
                        else
                        {
                            foreach (string tok in tokens)
                            {
                                string capTok = tok;
                                var chipTok = new ChipDieuKien($"Từ khóa: {capTok}", false);
                                chipTok.Click += (_, _) => ChaySauSuKien(() =>
                                {
                                    var conLai = TachTuKhoaHienThi(_tuKhoaHienTai)
                                        .Where(t => !string.Equals(t, capTok, StringComparison.OrdinalIgnoreCase))
                                        .ToList();
                                    _tuKhoaHienTai = string.Join(", ", conLai);
                                    _searchBarMan6.Text = _tuKhoaHienTai;
                                    if (conLai.Count == 0 && _trieuChungChon.Count == 0 && string.IsNullOrEmpty(_nhomLocMan7))
                                    {
                                        CapNhatChipMan6();
                                        CapNhatNhanNutBoLoc();
                                        ChuyenCheDo(CheDoManTraCuu.ChonTrieuChung);
                                    }
                                    else
                                    {
                                        _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async);
                                    }
                                });
                                _flpChipMan7.Controls.Add(chipTok);
                            }
                        }
                    }
                    if (_kieuSapXep != KieuSapXepTraCuu.MucKhopGiamDan)
                    {
                        var chipS = new ChipDieuKien($"Xếp: {TenSapXep(_kieuSapXep)}", false);
                        chipS.Click += (_, _) => ChaySauSuKien(() => { _kieuSapXep = KieuSapXepTraCuu.MucKhopGiamDan; _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async); });
                        _flpChipMan7.Controls.Add(chipS);
                    }
                    if (_locChiDuVaVua)
                    {
                        var chipDv = new ChipDieuKien("Chỉ mức Đủ & Vừa", false);
                        chipDv.Click += (_, _) => ChaySauSuKien(() => { _locChiDuVaVua = false; _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async); });
                        _flpChipMan7.Controls.Add(chipDv);
                    }
                    if (_locChiCanhBao115)
                    {
                        var chip115 = new ChipDieuKien("Cảnh báo nguy cơ", true);
                        chip115.Click += (_, _) => ChaySauSuKien(() => { _locChiCanhBao115 = false; _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async); });
                        _flpChipMan7.Controls.Add(chip115);
                    }
                    if (_locChiThuocKhongKeDon)
                    {
                        var chipOtc = new ChipDieuKien("Thuốc không kê đơn", false);
                        chipOtc.Click += (_, _) => ChaySauSuKien(() => { _locChiThuocKhongKeDon = false; _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async); });
                        _flpChipMan7.Controls.Add(chipOtc);
                    }
                    if (_locChiBacSiDangRanh)
                    {
                        var chipBs = new ChipDieuKien("Bác sĩ đang rảnh", false, mauMint: true);
                        chipBs.Click += (_, _) => ChaySauSuKien(() => { _locChiBacSiDangRanh = false; _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async); });
                        _flpChipMan7.Controls.Add(chipBs);
                    }
                    foreach (int id in _trieuChungChon.ToList())
                    {
                        var tc = _shell.TraCuuService.TimTrieuChungTheoId(id);
                        if (tc == null) continue;
                        int cap = id;
                        var chipTc = new ChipDieuKien(tc.Ten, tc.MucNguyHiem > 0);
                        chipTc.Click += (_, _) => ChaySauSuKien(() =>
                        {
                            _trieuChungChon.Remove(cap);
                            if (_trieuChungChon.Count == 0 && string.IsNullOrWhiteSpace(_tuKhoaHienTai) && string.IsNullOrEmpty(_nhomLocMan7))
                            {
                                NapTrieuChungMan6();
                                CapNhatChipMan6();
                                CapNhatNhanNutBoLoc();
                                ChuyenCheDo(CheDoManTraCuu.ChonTrieuChung);
                            }
                            else
                            {
                                _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async);
                            }
                        });
                        _flpChipMan7.Controls.Add(chipTc);
                    }
                }

                var nutXoa = new FlatButton
                {
                    Text = "Xóa lọc",
                    Kieu = KieuNut.DoSang,
                    BanKinhBo = 7,
                    Font = new Font(AppTheme.ChuNhoDam.FontFamily, 8.8F, FontStyle.Bold),
                    Size = new Size(this.Px(78), this.Px(26)),
                    Margin = new Padding(this.Px(4), this.Px(2), 0, 0)
                };
                nutXoa.Click += (_, _) => ChaySauSuKien(() =>
                {
                    _trieuChungChon.Clear();
                    DatLaiBoLoc();
                    _tuKhaoSatFlag = false;
                    _tuKhoaHienTai = string.Empty;
                    _searchBarMan6.Text = string.Empty;
                    NapTrieuChungMan6();
                    CapNhatChipMan6();
                    CapNhatNhanNutBoLoc();
                    ChuyenCheDo(CheDoManTraCuu.ChonTrieuChung);
                });
                _flpChipMan7.Controls.Add(nutXoa);
            }
            _flpChipMan7.ResumeLayout();

            // Banners
            var ghiChuPhu = new List<string>();
            if (!string.IsNullOrEmpty(res.GhiChuDongNghia))
                ghiChuPhu.Add(res.GhiChuDongNghia);

            if (_locChiDuVaVua)
            {
                if (_trieuChungChon.Count == 0)
                    ghiChuPhu.Add("Lọc Đủ & Vừa: chọn thêm triệu chứng để tính tỉ lệ khớp (≥ 50%).");
                else if (res.SoBenhAnDoLocDuVua > 0)
                    ghiChuPhu.Add($"Lọc Đủ & Vừa: đã ẩn {res.SoBenhAnDoLocDuVua} bệnh mức Ít (< 50%).");
                else
                    ghiChuPhu.Add("Lọc Đủ & Vừa: chỉ giữ kết quả khớp ≥ 50%.");
            }

            if (_locChiBacSiDangRanh && res.KetQua.Count > 0)
                ghiChuPhu.Add("Lọc BS rảnh: chỉ hiện chuyên khoa có BS tư vấn đang trực.");

            if (res.MucNguyHiemCaoNhat == 0 && _locChiCanhBao115 && _trieuChungChon.Count == 0 && res.KetQua.Count > 0)
                ghiChuPhu.Add("Lọc cảnh báo nguy cơ: xếp bệnh có dấu hiệu Mức 2 trước Mức 1 (tham khảo).");

            if (ghiChuPhu.Count > 0)
            {
                _pnlDongNghia.Visible = true;
                _lblDongNghia.Text = string.Join(" · ", ghiChuPhu);
            }
            else
            {
                _pnlDongNghia.Visible = false;
                _lblDongNghia.Text = string.Empty;
            }

            _mucNguyHiemMan7 = res.MucNguyHiemCaoNhat;
            _pnlCanhBao115.Visible = _mucNguyHiemMan7 >= 1;
            if (_mucNguyHiemMan7 >= 2)
            {
                Color bg2 = Color.FromArgb(254, 242, 242);
                _lblCanhBao115.ForeColor = AppTheme.Loi;
                _lblCanhBao115.BackColor = bg2;
                _lblCanhBao115.Text = "CẢNH BÁO MỨC 2 – Nguy hiểm cao: Triệu chứng có dấu hiệu nặng, khuyến cáo bạn đến ngay khoa cấp cứu hoặc bệnh viện gần nhất để kiểm tra.";
                _btnGoi115.Kieu = KieuNut.DoSang;
                _btnGoi115.LucideIcon = LucideIconKind.TriangleAlert;
                _btnGoi115.Text = "Sơ cứu & In nhanh QR";
            }
            else if (_mucNguyHiemMan7 == 1)
            {
                Color bg1 = Color.FromArgb(255, 247, 237);
                _lblCanhBao115.ForeColor = Color.FromArgb(154, 52, 18);
                _lblCanhBao115.BackColor = bg1;
                _lblCanhBao115.Text = "CẢNH BÁO MỨC 1 – Tiềm ẩn nguy cơ: Triệu chứng cần theo dõi sát; bạn nên đến bệnh viện hoặc cơ sở y tế gần nhất để được thăm khám sớm.";
                _btnGoi115.Kieu = KieuNut.Chinh;
                _btnGoi115.LucideIcon = LucideIconKind.QrCode;
                _btnGoi115.Text = "Sơ cứu & In nhanh QR";
            }
            _pnlCanhBao115.Invalidate();

            _pnlLocPheu.Visible = res.GoiYPheu.Count > 0;
            _flpPheuButtons.SuspendLayout();
            XoaVaHuyCon(_flpPheuButtons);
            foreach (var tc in res.GoiYPheu)
            {
                int idAdd = tc.Id;
                var btn = new FlatButton
                {
                    Text = $"+ {tc.Ten}",
                    Kieu = KieuNut.Chinh,
                    BanKinhBo = 7,
                    Font = new Font(AppTheme.ChuNhoDam.FontFamily, 8.8F, FontStyle.Bold),
                    Size = new Size(TextRenderer.MeasureText($"+ {tc.Ten}", AppTheme.ChuNhoDam).Width + this.Px(24), this.Px(28)),
                    Margin = new Padding(0, 0, this.Px(8), this.Px(4))
                };
                btn.Click += (_, _) => ChaySauSuKien(() =>
                {
                    _trieuChungChon.Add(idAdd);
                    _ = ChayAsyncAnToan(ThucHienTimKiemVaHienMan7Async);
                });
                _flpPheuButtons.Controls.Add(btn);
            }
            _flpPheuButtons.ResumeLayout();

            // Matched Drug Highlight Card (khi nguoi dung tim thuoc nhu Paracetamol)
            XoaVaHuyCon(_pnlThuocKhop);
            _pnlThuocKhop.Visible = res.ThuocKhopTuKhoa.Count > 0;
            if (res.ThuocKhopTuKhoa.Count > 0)
            {
                _pnlThuocKhop.Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuTieuDeThe,
                    ForeColor = AppTheme.PhuDam,
                    BackColor = AppTheme.NenTrang,
                    Text = $"Thuốc tham khảo khớp từ khóa \"{_tuKhoaHienTai}\" ({res.ThuocKhopTuKhoa.Count})",
                    Tag = "HEAD"
                });
                foreach (var med in res.ThuocKhopTuKhoa)
                {
                    int medId = med.Id;
                    var btnXem = new FlatButton
                    {
                        Text = "Xem chi tiết thuốc →",
                        Kieu = KieuNut.Vien,
                        BanKinhBo = 8,
                        Font = AppTheme.ChuNhoDam,
                        Tag = "MEDBTN"
                    };
                    btnXem.Click += (_, _) => ChaySauSuKien(() => MoChiTietThuoc(medId));

                    var rowMed = new Panel
                    {
                        BackColor = Color.FromArgb(245, 250, 249),
                        Tag = "MEDROW"
                    };
                    rowMed.Paint += (_, e) =>
                    {
                        var g = e.Graphics;
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        using var p = AppTheme.DuongBoGoc(new RectangleF(0.6f, 0.6f, Math.Max(4f, rowMed.Width - 1.5f), Math.Max(4f, rowMed.Height - 1.5f)), rowMed.Px(8));
                        using (var b = new SolidBrush(Color.FromArgb(242, 250, 248))) g.FillPath(b, p);
                        using (var pen = new Pen(Color.FromArgb(167, 224, 214), 1.15f)) g.DrawPath(pen, p);
                    };
                    rowMed.Controls.Add(new Label
                    {
                        AutoSize = false,
                        UseMnemonic = false,
                        Font = AppTheme.ChuDam,
                        ForeColor = AppTheme.TieuDeMau,
                        BackColor = Color.FromArgb(242, 250, 248),
                        Text = $"{med.TenThuoc} · Hoạt chất: {med.HoatChat}",
                        Tag = "T1"
                    });
                    rowMed.Controls.Add(new Label
                    {
                        AutoSize = false,
                        UseMnemonic = false,
                        Font = AppTheme.ChuNho,
                        ForeColor = AppTheme.ChuPhu,
                        BackColor = Color.FromArgb(242, 250, 248),
                        Text = $"{(med.CanKeDon ? "Thuốc kê đơn" : "Thuốc không kê đơn")} · {med.CongDung}",
                        Tag = "T2"
                    });
                    rowMed.Controls.Add(btnXem);
                    _pnlThuocKhop.Controls.Add(rowMed);
                }
            }

            _lblDemKetQua.Text = $"Tìm thấy {res.KetQua.Count} bệnh lý liên quan (gợi ý tham khảo) · Sắp xếp: {TenSapXep(_kieuSapXep)} · {_trangThaiKetNoi}";

            string? ckUuTien = res.KetQua.FirstOrDefault()?.Benh.ChuyenKhoa
                ?? (!string.IsNullOrEmpty(_nhomLocMan7) ? _shell.TraCuuService.TimNhomTheoTenHoacMa(_nhomLocMan7)?.Ten : null);
            _bacSiHopLeMan7 = _shell.TraCuuService.TimBacSiHeThongHopLe(ckUuTien);
            _btnNhanBacSiMan7.Visible = _shell.PhieuKhaoSatGanNhat != null;
            if (_btnNhanBacSiMan7.Visible)
            {
                if (_bacSiHopLeMan7 != null)
                {
                    _btnNhanBacSiMan7.Text = _bacSiHopLeMan7.DangRanh ? "Nhắn tin bác sĩ (kèm phiếu)" : "Gửi tin chờ bác sĩ (kèm phiếu)";
                    _btnNhanBacSiMan7.Kieu = KieuNut.Chinh;
                    _btnNhanBacSiMan7.LucideIcon = LucideIconKind.MessageSquare;
                }
                else
                {
                    _btnNhanBacSiMan7.Text = "Chưa có bác sĩ nhận phiếu";
                    _btnNhanBacSiMan7.Kieu = KieuNut.Vien;
                    _btnNhanBacSiMan7.LucideIcon = LucideIconKind.Lock;
                }
            }

            DoDanhSachKetQuaMan7(res);
        }

        private void DoDanhSachKetQuaMan7(KetQuaTraCuuTongHop res)
        {
            XoaVaHuyCon(_pnlDanhSachKetQua);
            if (res.KetQua.Count == 0)
            {
                var emptyCard = new TheBoGocPanel
                {
                    BackColor = AppTheme.NenTrang,
                    Height = this.Px(148)
                };
                emptyCard.Paint += VeVienThe(emptyCard, 12);
                var lbl1 = new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuTieuDeThe,
                    ForeColor = AppTheme.TieuDeMau,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Text = "Không tìm thấy kết quả phù hợp",
                    Tag = "E1"
                };
                var lbl2 = new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuThuong,
                    ForeColor = AppTheme.ChuPhu,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Text = "Hệ thống không tự sửa chính tả để tránh hiểu nhầm y khoa. Vui lòng kiểm tra lại từ khóa (tên bệnh, triệu chứng, từ đồng nghĩa hoặc tên thuốc) hoặc đổi bộ lọc.",
                    Tag = "E2"
                };
                var btnReset = new FlatButton
                {
                    Text = LaCheDoXemTruoc ? "Xóa bộ lọc & Quay lại xem trước" : "Xóa bộ lọc & Quay lại tra cứu",
                    Kieu = KieuNut.Vien,
                    BanKinhBo = 8,
                    Size = new Size(this.Px(260), this.Px(36)),
                    Tag = "EB"
                };
                btnReset.Click += (_, _) => ChaySauSuKien(() =>
                {
                    _trieuChungChon.Clear();
                    DatLaiBoLoc();
                    _tuKhaoSatFlag = false;
                    _tuKhoaHienTai = string.Empty;
                    _searchBarMan6.Text = string.Empty;
                    NapTrieuChungMan6();
                    CapNhatChipMan6();
                    CapNhatNhanNutBoLoc();
                    ChuyenCheDo(CheDoManTraCuu.ChonTrieuChung);
                });
                emptyCard.Resize += (_, _) =>
                {
                    int w = Math.Max(200, emptyCard.Width);
                    lbl1.Bounds = new Rectangle(emptyCard.Px(20), emptyCard.Px(20), w - emptyCard.Px(40), emptyCard.Px(28));
                    lbl2.Bounds = new Rectangle(emptyCard.Px(20), emptyCard.Px(52), w - emptyCard.Px(40), emptyCard.Px(36));
                    btnReset.Location = new Point((w - btnReset.Width) / 2, emptyCard.Px(96));
                };
                emptyCard.Controls.AddRange(new Control[] { lbl1, lbl2, btnReset });
                _pnlDanhSachKetQua.Controls.Add(emptyCard);
                return;
            }

            bool coPhanLoaiKhop = _trieuChungChon.Count > 0 || res.KetQua.Any(k => k.SoKhop > 0);
            var nhomChinh = coPhanLoaiKhop ? res.KetQua.Where(k => k.NhomMuc >= 2).ToList() : res.KetQua;
            var nhomIt = coPhanLoaiKhop ? res.KetQua.Where(k => k.NhomMuc < 2).ToList() : new List<KetQuaTraCuuBenh>();

            foreach (var kq in nhomChinh)
            {
                int diseaseId = kq.Benh.Id;
                var card = new TheKetQuaBenh(kq, coPhanLoaiKhop, _locChiCanhBao115, _locChiBacSiDangRanh, _locChiThuocKhongKeDon);
                card.YeuCauXemChiTiet += () => _ = ChayAsyncAnToan(() => MoChiTietBenhAsync(diseaseId));
                _pnlDanhSachKetQua.Controls.Add(card);
            }

            if (nhomIt.Count > 0 && nhomChinh.Count > 0)
            {
                var btnToggleIt = new FlatButton
                {
                    Text = _hienKetQuaIt
                        ? $"Ẩn {nhomIt.Count} kết quả ít liên quan ▴"
                        : $"Hiện thêm {nhomIt.Count} kết quả ít liên quan ▾",
                    Kieu = KieuNut.Nhat,
                    BanKinhBo = 8,
                    Font = AppTheme.ChuNhoDam,
                    Height = this.Px(38)
                };
                btnToggleIt.Click += (_, _) => ChaySauSuKien(() =>
                {
                    _hienKetQuaIt = !_hienKetQuaIt;
                    DoDanhSachKetQuaMan7(res);
                    BoTriMan7();
                });
                _pnlDanhSachKetQua.Controls.Add(btnToggleIt);
            }

            if (_hienKetQuaIt || nhomChinh.Count == 0)
            {
                foreach (var kq in nhomIt)
                {
                    int diseaseId = kq.Benh.Id;
                    var card = new TheKetQuaBenh(kq, coPhanLoaiKhop, _locChiCanhBao115, _locChiBacSiDangRanh, _locChiThuocKhongKeDon);
                    card.YeuCauXemChiTiet += () => _ = ChayAsyncAnToan(() => MoChiTietBenhAsync(diseaseId));
                    _pnlDanhSachKetQua.Controls.Add(card);
                }
            }
        }

        private static List<string> TachTuKhoaHienThi(string? raw)
        {
            var list = new List<string>();
            if (string.IsNullOrWhiteSpace(raw))
                return list;

            string normalized = raw
                .Replace('\t', ' ')
                .Replace("\r", ",")
                .Replace("\n", ",")
                .Replace(';', ',')
                .Replace('+', ',')
                .Replace('/', ',');

            foreach (string piece in normalized.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                foreach (string sub in piece.Split(new[] { " và ", " VÀ ", " Và " }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (!string.IsNullOrWhiteSpace(sub) && !list.Contains(sub, StringComparer.OrdinalIgnoreCase))
                        list.Add(sub);
                }
            }
            return list;
        }

        private async Task MoChiTietBenhAsync(int diseaseId, int tabIdx = 0)
        {
            if (_dangTaiChiTiet) return;
            _dangTaiChiTiet = true;
            if (!IsDisposed) Cursor = Cursors.WaitCursor;
            try
            {
                var detail = await _shell.TraCuuService.LayChiTietBenhAsync(diseaseId);
                if (IsDisposed || detail.Benh == null) return;

                await RunOnUiAsync(() =>
                {
                    if (IsDisposed) return;
                    _benhDangXem = detail.Benh;
                    _thuocBenhDangXem = detail.ThuocLienQuan;
                    _bacSiBenhDangXem = detail.BacSiLienQuan;
                    _idxBacSiMan8 = 0;
                    _tabMan8 = Math.Clamp(tabIdx, 0, 3);

                    if (!_shell.CheDoCapture)
                    {
                        _shell.TraCuuService.GhiLichSuTraCuu(
                            detail.Benh.TenBenh,
                            "Bệnh",
                            $"Xem chi tiết bệnh · Nhóm {detail.Benh.TenNhom}",
                            detail.Benh.Id,
                            1);
                    }

                    NapGiaoDienMan8();
                    ChuyenCheDo(CheDoManTraCuu.ChiTietBenh);
                });
            }
            finally
            {
                _dangTaiChiTiet = false;
                if (!IsDisposed) Cursor = Cursors.Default;
            }
        }

        private void MoChiTietThuoc(int medicineId)
        {
            var thuoc = _shell.TraCuuService.LayThuocTheoId(medicineId);
            if (thuoc == null) return;
            _thuocDangXem = thuoc;
            if (!_shell.CheDoCapture)
            {
                _shell.TraCuuService.GhiLichSuTraCuu(
                    thuoc.TenThuoc,
                    "Thuốc",
                    $"Xem chi tiết thuốc · {thuoc.HoatChat}",
                    null,
                    1);
            }
            NapGiaoDienMan9();
            ChuyenCheDo(CheDoManTraCuu.ChiTietThuoc);
        }

        // ==================== MAN 8: CHI TIET BENH ====================
        private void TaoViewMan8()
        {
            _viewMan8.Dock = DockStyle.Fill;
            _viewMan8.BackColor = AppTheme.Nen;
            _viewMan8.AutoScroll = true;
            _man8Inner.BackColor = AppTheme.Nen;
            _viewMan8.Controls.Add(_man8Inner);
        }

        private void NapGiaoDienMan8()
        {
            if (IsDisposed || _benhDangXem == null) return;
            if (InvokeRequired) { BeginInvoke(NapGiaoDienMan8); return; }
            var b = _benhDangXem;
            _viewMan8.SuspendLayout();
            _man8Inner.SuspendLayout();
            XoaVaHuyCon(_man8Inner);

            int wClient = Math.Max(this.Px(680), _vungNoiDung.ClientSize.Width);
            int wTotal = Math.Clamp(wClient - this.Px(44), this.Px(660), this.Px(1060));
            int y = this.Px(14);

            // Header card + 4 tabs
            var cardTop = new Panel { BackColor = AppTheme.NenTrang, Bounds = new Rectangle(0, y, wTotal, this.Px(108)) };
            cardTop.Paint += VeVienThe(cardTop, 12);

            var btnBack = new FlatButton
            {
                Text = "Quay lại",
                Kieu = KieuNut.Vien,
                BanKinhBo = 8,
                LucideIcon = LucideIconKind.ArrowLeft,
                Bounds = new Rectangle(this.Px(16), this.Px(14), this.Px(112), this.Px(34))
            };
            btnBack.Click += (_, _) => ChaySauSuKien(() => ChuyenCheDo(CheDoManTraCuu.KetQuaLoc));

            string tenText = $"{b.TenBenh} ({b.MaIcd})";
            int wTen = Math.Min(this.Px(410), TextRenderer.MeasureText(tenText, AppTheme.ChuTieuDeMan).Width + this.Px(14));
            var lblTen = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuTieuDeMan,
                ForeColor = AppTheme.TieuDeMau,
                Text = tenText,
                Bounds = new Rectangle(btnBack.Right + this.Px(12), this.Px(12), wTen, this.Px(36)),
                TextAlign = ContentAlignment.MiddleLeft
            };

            string tagText = $"{b.MucDoPhoBien} · {b.TenNhom}";
            int wTag = TextRenderer.MeasureText(tagText, AppTheme.ChuNhoDam).Width + this.Px(24);
            var lblTag = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuNhoDam,
                ForeColor = AppTheme.Chinh,
                BackColor = AppTheme.ChipXanh,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = tagText,
                Bounds = new Rectangle(lblTen.Right + this.Px(8), this.Px(17), wTag, this.Px(26))
            };

            var btnNguonNhanh = new FlatButton
            {
                Text = $"Nguồn chính ({b.NgayTruyCap})",
                Kieu = KieuNut.Nhat,
                BanKinhBo = 8,
                LucideIcon = LucideIconKind.ExternalLink,
                Font = AppTheme.ChuNhoDam,
                Size = new Size(this.Px(198), this.Px(30)),
                Location = new Point(Math.Max(lblTag.Right + this.Px(8), wTotal - this.Px(214)), this.Px(15))
            };
            btnNguonNhanh.Click += (_, _) =>
            {
                string? url = b.DanhSachNguon.FirstOrDefault()?.Url;
                if (!string.IsNullOrEmpty(url)) AppTheme.MoUrlAnToan(this, url);
            };

            var tabs = new TabSwitch("Tổng quan", "Triệu chứng liên quan", "Khi nào nên đi khám", "Nguồn tham khảo")
            {
                CanGiuaTheoChu = false,
                VeDuongKeDay = true,
                Bounds = new Rectangle(this.Px(16), this.Px(58), Math.Min(this.Px(700), wTotal - this.Px(32)), this.Px(44))
            };
            tabs.DatChiSoKhongTruot(_tabMan8);
            tabs.DuocChon += idx => ChaySauSuKien(() =>
            {
                _tabMan8 = idx;
                NapGiaoDienMan8();
            });

            cardTop.Controls.AddRange(new Control[] { btnBack, lblTen, lblTag, btnNguonNhanh, tabs });
            _man8Inner.Controls.Add(cardTop);
            y = cardTop.Bottom + this.Px(12);

            int gap = this.Px(14);
            int wHalf = (wTotal - gap) / 2;

            if (_tabMan8 == 0)
            {
                string ovText = b.TongQuan + "\n• Nguyên nhân phổ biến: " + b.NguyenNhan;
                int hOv = Math.Max(this.Px(118), ChuThoang.DoCao(ovText, AppTheme.ChuDocLon, wTotal - this.Px(36), this.Px(6), this.Px(6)) + this.Px(58));
                var cardOv = TaoCardChiTiet("Tổng quan tham khảo (gợi ý tham khảo)", ovText, wTotal, hOv, AppTheme.ChuDocLon);
                cardOv.Location = new Point(0, y);
                _man8Inner.Controls.Add(cardOv);
                y = cardOv.Bottom + this.Px(12);

                // Tinh chieu cao vung chip Trieu chung de cac o rong thoang khong sat chu
                var flpTc = new FlowLayoutPanel
                {
                    BackColor = AppTheme.NenTrang,
                    WrapContents = true,
                    MaximumSize = new Size(wHalf - this.Px(28), 0),
                    Location = new Point(this.Px(14), this.Px(46))
                };
                foreach (int tcId in b.TrieuChungIds)
                {
                    var tc = _shell.TraCuuService.TimTrieuChungTheoId(tcId);
                    if (tc == null) continue;
                    flpTc.Controls.Add(new ChipTinh(tc.Ten, tc.MucNguyHiem > 0));
                }
                int hFlpTc = Math.Max(this.Px(64), flpTc.GetPreferredSize(new Size(wHalf - this.Px(28), 0)).Height + this.Px(6));
                flpTc.Size = new Size(wHalf - this.Px(28), hFlpTc);

                int hKhamText = ChuThoang.DoCao(b.KhiNaoDiKham, AppTheme.ChuDocLon, wTotal - wHalf - gap - this.Px(38), this.Px(6), this.Px(6)) + this.Px(64);
                int hRowMid = Math.Max(this.Px(138), Math.Max(this.Px(56) + hFlpTc, hKhamText));

                var cardTc = new Panel { BackColor = AppTheme.NenTrang, Bounds = new Rectangle(0, y, wHalf, hRowMid) };
                cardTc.Paint += VeVienThe(cardTc, 12);
                cardTc.Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuTieuDeThe,
                    ForeColor = AppTheme.TieuDeMau,
                    Text = "Triệu chứng liên quan",
                    Bounds = new Rectangle(this.Px(16), this.Px(12), wHalf - this.Px(32), this.Px(26))
                });
                cardTc.Controls.Add(flpTc);

                var cardKham = new Panel { BackColor = AppTheme.NenTrang, Bounds = new Rectangle(wHalf + gap, y, wTotal - wHalf - gap, hRowMid) };
                cardKham.Paint += (_, e) =>
                {
                    if (cardKham.Width < 8 || cardKham.Height < 8) return;
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(cardKham.Parent?.BackColor ?? AppTheme.Nen);
                    var rect = new RectangleF(1.0f, 1.0f, cardKham.Width - 2.5f, cardKham.Height - 2.5f);
                    using var path = AppTheme.DuongBoGoc(rect, cardKham.Px(12));
                    using (var b = new SolidBrush(AppTheme.NenTrang)) g.FillPath(b, path);
                    var st = g.Save();
                    g.SetClip(path, CombineMode.Intersect);
                    using (var bBar = new SolidBrush(AppTheme.Cam))
                        g.FillRectangle(bBar, rect.X, this.Px(12), this.Px(4), cardKham.Height - this.Px(24));
                    g.Restore(st);
                    using (var p = new Pen(Color.FromArgb(216, 226, 238), 1.3f)) g.DrawPath(p, path);
                };
                cardKham.Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuTieuDeThe,
                    ForeColor = AppTheme.CamDam,
                    Text = "Khi nào nên đi khám ngay",
                    Bounds = new Rectangle(this.Px(18), this.Px(12), cardKham.Width - this.Px(34), this.Px(26))
                });
                cardKham.Controls.Add(new DoanChuThoang
                {
                    Font = AppTheme.ChuDocLon,
                    ForeColor = AppTheme.Chu,
                    BackColor = AppTheme.NenTrang,
                    Text = b.KhiNaoDiKham,
                    GianDongPx = this.Px(5),
                    Bounds = new Rectangle(this.Px(18), this.Px(44), cardKham.Width - this.Px(34), hRowMid - this.Px(54))
                });

                _man8Inner.Controls.AddRange(new Control[] { cardTc, cardKham });
                y = cardTc.Bottom + this.Px(12);

                // Thuoc lien quan (chia dong + duong ke phan cach ro rang) + Bac si chuyen khoa (nguon cong khai + CCHN + khoa chat BV)
                int hMedRow = this.Px(60);
                int hBotThuoc = this.Px(58) + Math.Max(1, _thuocBenhDangXem.Count) * hMedRow;
                int hBot = Math.Max(this.Px(312), hBotThuoc);

                var cardThuoc = new TheBoGocPanel { BackColor = AppTheme.NenTrang, Bounds = new Rectangle(0, y, wHalf, hBot) };
                cardThuoc.Paint += VeVienThe(cardThuoc, 12);
                cardThuoc.Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuTieuDeThe,
                    ForeColor = AppTheme.TieuDeMau,
                    Text = "Thuốc liên quan (tham khảo)",
                    Bounds = new Rectangle(this.Px(16), this.Px(12), wHalf - this.Px(32), this.Px(26))
                });

                int yt = this.Px(46);
                if (_thuocBenhDangXem.Count == 0)
                {
                    cardThuoc.Controls.Add(new DoanChuThoang
                    {
                        Font = AppTheme.ChuThuong,
                        ForeColor = AppTheme.ChuPhu,
                        BackColor = AppTheme.NenTrang,
                        Text = "Bệnh lý này cần bác sĩ thăm khám và chỉ định điều trị trực tiếp tại cơ sở y tế — không tự ý dùng thuốc tại nhà.",
                        GianDongPx = this.Px(4),
                        Bounds = new Rectangle(this.Px(16), yt, wHalf - this.Px(32), hBot - yt - this.Px(20))
                    });
                }
                for (int i = 0; i < _thuocBenhDangXem.Count; i++)
                {
                    var med = _thuocBenhDangXem[i];
                    int medId = med.Id;
                    bool isLast = i == _thuocBenhDangXem.Count - 1;

                    var row = new TheBoGocPanel
                    {
                        BackColor = AppTheme.NenTrang,
                        Bounds = new Rectangle(this.Px(12), yt, wHalf - this.Px(24), hMedRow)
                    };
                    if (!isLast)
                    {
                        row.Paint += (_, e) =>
                        {
                            using var pSep = new Pen(AppTheme.Vien, 1.15f);
                            e.Graphics.DrawLine(pSep, row.Px(4), row.Height - 1, row.Width - row.Px(4), row.Height - 1);
                        };
                    }

                    var btnChiTietThuoc = new FlatButton
                    {
                        Text = "Chi tiết",
                        Kieu = KieuNut.Vien,
                        BanKinhBo = 8,
                        Font = AppTheme.ChuNhoDam,
                        Bounds = new Rectangle(row.Width - this.Px(88), (hMedRow - this.Px(32)) / 2, this.Px(84), this.Px(32))
                    };
                    btnChiTietThuoc.Click += (_, _) => ChaySauSuKien(() => MoChiTietThuoc(medId));

                    int wInfoM = Math.Max(this.Px(140), btnChiTietThuoc.Left - this.Px(12));
                    row.Controls.Add(new Label
                    {
                        AutoSize = false,
                        AutoEllipsis = true,
                        UseMnemonic = false,
                        Font = AppTheme.ChuDam,
                        ForeColor = AppTheme.TieuDeMau,
                        BackColor = AppTheme.NenTrang,
                        Text = $"{med.TenThuoc}  ({(med.CanKeDon ? "Kê đơn" : "Không kê đơn")})",
                        Bounds = new Rectangle(this.Px(4), this.Px(6), wInfoM, this.Px(22))
                    });
                    row.Controls.Add(new Label
                    {
                        AutoSize = false,
                        AutoEllipsis = true,
                        UseMnemonic = false,
                        Font = AppTheme.ChuNho,
                        ForeColor = AppTheme.ChuPhu,
                        BackColor = AppTheme.NenTrang,
                        Text = $"Hoạt chất: {med.HoatChat}",
                        Bounds = new Rectangle(this.Px(4), this.Px(29), wInfoM, this.Px(20))
                    });
                    row.Controls.Add(btnChiTietThuoc);
                    cardThuoc.Controls.Add(row);
                    yt += hMedRow;
                }

                int bsIdx = _bacSiBenhDangXem.Count == 0 ? -1 : Math.Clamp(_idxBacSiMan8, 0, _bacSiBenhDangXem.Count - 1);
                var bs = bsIdx >= 0 ? _bacSiBenhDangXem[bsIdx] : null;

                var cardBs = new TheBoGocPanel { BackColor = AppTheme.NenTrang, Bounds = new Rectangle(wHalf + gap, y, wTotal - wHalf - gap, hBot) };
                cardBs.Paint += VeVienThe(cardBs, 12);
                cardBs.Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuTieuDeThe,
                    ForeColor = AppTheme.TieuDeMau,
                    Text = "Bác sĩ chuyên khoa gợi ý",
                    Bounds = new Rectangle(this.Px(16), this.Px(12), cardBs.Width - this.Px(220), this.Px(26))
                });

                if (bs != null)
                {
                    if (_bacSiBenhDangXem.Count > 1)
                    {
                        var btnDoiBs = new FlatButton
                        {
                            Text = $"BS {bsIdx + 1}/{_bacSiBenhDangXem.Count} ▸",
                            Kieu = KieuNut.Vien,
                            BanKinhBo = 6,
                            Font = AppTheme.ChuNhoDam,
                            Bounds = new Rectangle(cardBs.Width - this.Px(204), this.Px(12), this.Px(82), this.Px(24))
                        };
                        btnDoiBs.Click += (_, _) => ChaySauSuKien(() =>
                        {
                            _idxBacSiMan8 = (_idxBacSiMan8 + 1) % _bacSiBenhDangXem.Count;
                            NapGiaoDienMan8();
                        });
                        cardBs.Controls.Add(btnDoiBs);
                    }

                    Color bgBadgeBs = bs.LaBacSiAoHeThong
                        ? (bs.DangRanh ? Color.FromArgb(232, 248, 240) : Color.FromArgb(254, 243, 199))
                        : Color.FromArgb(239, 246, 255);
                    Color fgBadgeBs = bs.LaBacSiAoHeThong
                        ? (bs.DangRanh ? AppTheme.ThanhCong : AppTheme.CamDam)
                        : AppTheme.Chinh;
                    string txtBadgeBs = bs.LaBacSiAoHeThong
                        ? (bs.DangRanh ? "● Rảnh" : "● Bận")
                        : "Danh bạ BV";

                    var badgeBs = new Panel
                    {
                        BackColor = AppTheme.NenTrang,
                        Bounds = new Rectangle(cardBs.Width - this.Px(114), this.Px(12), this.Px(98), this.Px(24))
                    };
                    badgeBs.Paint += (_, e) =>
                    {
                        var g = e.Graphics;
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.Clear(AppTheme.NenTrang);
                        var rb = new RectangleF(0.6f, 0.6f, badgeBs.Width - 1.5f, badgeBs.Height - 1.5f);
                        using var pb = AppTheme.DuongBoGoc(rb, badgeBs.Px(6));
                        using (var bb = new SolidBrush(bgBadgeBs)) g.FillPath(bb, pb);
                        using (var penB = new Pen(Color.FromArgb(60, fgBadgeBs), 1.0f)) g.DrawPath(penB, pb);
                        TextRenderer.DrawText(g, txtBadgeBs, AppTheme.ChuNhoDam, badgeBs.ClientRectangle, fgBadgeBs,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    };
                    cardBs.Controls.Add(badgeBs);

                    cardBs.Controls.Add(new Label
                    {
                        AutoSize = false,
                        AutoEllipsis = true,
                        UseMnemonic = false,
                        Font = AppTheme.ChuDam,
                        ForeColor = AppTheme.TieuDeMau,
                        Text = $"{bs.HoTen} · {bs.ChuyenKhoa}",
                        Bounds = new Rectangle(this.Px(16), this.Px(42), cardBs.Width - this.Px(32), this.Px(23))
                    });

                    cardBs.Controls.Add(new DoanChuThoang
                    {
                        Font = AppTheme.ChuThuong,
                        ForeColor = AppTheme.ChuPhu,
                        BackColor = AppTheme.NenTrang,
                        Text = $"{bs.ChucVu} · {bs.NoiCongTac}",
                        GianDongPx = this.Px(2),
                        Bounds = new Rectangle(this.Px(16), this.Px(68), cardBs.Width - this.Px(32), this.Px(40))
                    });

                    cardBs.Controls.Add(new Label
                    {
                        AutoSize = false,
                        AutoEllipsis = true,
                        UseMnemonic = false,
                        Font = AppTheme.ChuNhoDam,
                        ForeColor = AppTheme.Chu,
                        Text = $"SĐT công khai: {bs.SoDienThoaiCongKhai}  (Đối chiếu: {bs.NgayDoiChieu})",
                        Bounds = new Rectangle(this.Px(16), this.Px(110), cardBs.Width - this.Px(32), this.Px(22))
                    });

                    cardBs.Controls.Add(new Label
                    {
                        AutoSize = false,
                        AutoEllipsis = true,
                        UseMnemonic = false,
                        Font = AppTheme.ChuNho,
                        ForeColor = bs.CoSoCchnCongKhai ? AppTheme.PhuDam : AppTheme.CamDam,
                        Text = $"Số CCHN: {bs.SoCchn}",
                        Bounds = new Rectangle(this.Px(16), this.Px(134), cardBs.Width - this.Px(32), this.Px(22))
                    });

                    LinkLabel lnkHoSoBs;
                    if (bs.LaBacSiAoHeThong)
                    {
                        lnkHoSoBs = new LinkLabel
                        {
                            AutoSize = false,
                            AutoEllipsis = true,
                            UseMnemonic = false,
                            Font = AppTheme.ChuNhoDam,
                            LinkColor = AppTheme.Chinh,
                            ActiveLinkColor = AppTheme.ChinhDam,
                            VisitedLinkColor = AppTheme.Chinh,
                            LinkBehavior = LinkBehavior.HoverUnderline,
                            Text = "Mở trang Bác sĩ & Tư vấn →",
                            Bounds = new Rectangle(this.Px(16), this.Px(158), cardBs.Width - this.Px(32), this.Px(22)),
                            Cursor = Cursors.Hand
                        };
                        lnkHoSoBs.LinkClicked += (_, _) => _shell.MoTrangBacSiTuVan(bs.Id);
                    }
                    else
                    {
                        lnkHoSoBs = TaoLinkLabel(
                            $"Hồ sơ chính thức ({bs.Nguon}) ↗",
                            bs.LinkDatKham,
                            new Rectangle(this.Px(16), this.Px(158), cardBs.Width - this.Px(32), this.Px(22)));
                    }

                    var lnkCchn = TaoLinkLabel(
                        "Tra cứu chứng chỉ hành nghề công khai ↗",
                        bs.LinkTraCuuCchn,
                        new Rectangle(this.Px(16), this.Px(182), cardBs.Width - this.Px(32), this.Px(22)));

                    cardBs.Controls.AddRange(new Control[] { lnkHoSoBs, lnkCchn });

                    var btnCopy = new FlatButton
                    {
                        Text = "Sao chép số",
                        Kieu = KieuNut.Vien,
                        BanKinhBo = 8,
                        Font = AppTheme.ChuNut,
                        Bounds = new Rectangle(this.Px(16), hBot - this.Px(48), this.Px(124), this.Px(36))
                    };
                    btnCopy.Click += (_, _) =>
                    {
                        try { Clipboard.SetText(bs.SoDienThoaiCongKhai); } catch { }
                        HopThoaiThongBao.HienSaoChepThanhCong(FindForm(),
                            "Đã sao chép số liên hệ",
                            $"{bs.NoiCongTac}{Environment.NewLine}{bs.SoDienThoaiCongKhai}");
                    };

                    var btnChat = new FlatButton
                    {
                        Text = bs.HopLeNhanPhieu ? (bs.DangRanh ? "Nhắn tin tư vấn" : "Gửi tin nhắn chờ") : "Khóa nhắn tin",
                        Kieu = bs.HopLeNhanPhieu ? KieuNut.Chinh : KieuNut.Vien,
                        BanKinhBo = 8,
                        Font = AppTheme.ChuNut,
                        LucideIcon = bs.HopLeNhanPhieu ? LucideIconKind.MessageSquare : LucideIconKind.Lock,
                        Bounds = new Rectangle(btnCopy.Right + this.Px(10), hBot - this.Px(48), this.Px(182), this.Px(36))
                    };
                    btnChat.Click += (_, _) =>
                    {
                        if (bs.HopLeNhanPhieu)
                        {
                            HopThoaiXemTruocGuiBacSi.Hien(this, bs, _shell.PhieuKhaoSatGanNhat, _shell.TraCuuService);
                        }
                        else
                        {
                            HopThoaiThongBao.HienKhoaNhanTinBacSi(FindForm(), bs.HoTen, bs.NoiCongTac);
                        }
                    };

                    cardBs.Controls.AddRange(new Control[] { btnCopy, btnChat });
                }
                else
                {
                    cardBs.Controls.Add(new DoanChuThoang
                    {
                        Font = AppTheme.ChuThuong,
                        ForeColor = AppTheme.ChuPhu,
                        BackColor = AppTheme.NenTrang,
                        Text = "Vui lòng liên hệ cơ sở y tế hoặc mục Bác sĩ & Tư vấn để được hỗ trợ chuyên khoa.",
                        GianDongPx = this.Px(4),
                        Bounds = new Rectangle(this.Px(16), this.Px(46), cardBs.Width - this.Px(32), hBot - this.Px(66))
                    });
                }

                _man8Inner.Controls.AddRange(new Control[] { cardThuoc, cardBs });
                y = cardThuoc.Bottom + this.Px(18);
            }
            else if (_tabMan8 == 1)
            {
                string ds = string.Join("\n", b.TrieuChungIds
                    .Select(id => _shell.TraCuuService.TimTrieuChungTheoId(id))
                    .Where(t => t != null)
                    .Select(t => $"• {t!.Ten}: {t.MoTa}{(t.MucNguyHiem > 0 ? $" [Mức cảnh báo {t.MucNguyHiem}]" : "")}"));
                int hCard = Math.Max(this.Px(220), ChuThoang.DoCao(ds, AppTheme.ChuDocLon, wTotal - this.Px(36), this.Px(6), this.Px(6)) + this.Px(74));
                var c = TaoCardChiTiet("Danh sách triệu chứng liên quan", ds, wTotal, hCard, AppTheme.ChuDocLon);
                c.Location = new Point(0, y);
                _man8Inner.Controls.Add(c);
                y = c.Bottom + this.Px(18);
            }
            else if (_tabMan8 == 2)
            {
                string nd = $"• Khi nào nên đi khám ngay:\n{b.KhiNaoDiKham}\n• Biện pháp phòng ngừa tham khảo:\n{b.PhongNgua}";
                int hCard = Math.Max(this.Px(210), ChuThoang.DoCao(nd, AppTheme.ChuDocLon, wTotal - this.Px(36), this.Px(6), this.Px(6)) + this.Px(74));
                var c = TaoCardChiTiet("Dấu hiệu cảnh báo cần đi khám sớm & phòng ngừa", nd, wTotal, hCard, AppTheme.ChuDocLon);
                c.Location = new Point(0, y);
                _man8Inner.Controls.Add(c);
                y = c.Bottom + this.Px(18);
            }
            else
            {
                // Tab Nguon tham khao: sap xep theo thu tu Bo Y te -> Nha thuoc -> Bac si/Benh vien -> Quoc te (uu tien Viet Nam)
                var rawSources = new List<NguonThamKhaoUrl>(b.DanhSachNguon);
                foreach (var med in _thuocBenhDangXem)
                    rawSources.AddRange(med.DanhSachNguon);
                foreach (var bsItem in _bacSiBenhDangXem.Where(x => !x.LaBacSiAoHeThong))
                {
                    rawSources.Add(new($"Hồ sơ {bsItem.HoTen} ({bsItem.NoiCongTac})", bsItem.LinkDatKham, "Bác sĩ"));
                }
                var allSources = TraCuuClientService.SapXepNguonUuTienVietNam(rawSources);

                int rowH = this.Px(54);
                int hCard = this.Px(98) + allSources.Count * rowH + this.Px(16);
                var cardSrc = new TheBoGocPanel { BackColor = AppTheme.NenTrang, Bounds = new Rectangle(0, y, wTotal, hCard) };
                cardSrc.Paint += VeVienThe(cardSrc, 12);

                cardSrc.Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuTieuDeThe,
                    ForeColor = AppTheme.TieuDeMau,
                    Text = $"Nguồn tham khảo y khoa chính thức ({b.NgayTruyCap}) — Ưu tiên nguồn Việt Nam",
                    Bounds = new Rectangle(this.Px(18), this.Px(14), wTotal - this.Px(36), this.Px(26))
                });
                cardSrc.Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuDocLon,
                    ForeColor = AppTheme.ChuPhu,
                    Text = $"Thứ tự sắp xếp: Bộ Y tế / Trong nước · Nhà thuốc · Bác sĩ / Bệnh viện · Quốc tế ({b.ChuyenKhoa}).",
                    Bounds = new Rectangle(this.Px(18), this.Px(42), wTotal - this.Px(36), this.Px(24))
                });

                int ys = this.Px(78);
                for (int i = 0; i < allSources.Count; i++)
                {
                    var src = allSources[i];
                    var row = TaoDongNguonBamDuoc(src, wTotal - this.Px(36), rowH - this.Px(6));
                    row.Location = new Point(this.Px(18), ys);
                    cardSrc.Controls.Add(row);
                    ys += rowH;
                }

                _man8Inner.Controls.Add(cardSrc);
                y = cardSrc.Bottom + this.Px(18);
            }

            _viewMan8.CapNhatKhungCuon(_man8Inner, Math.Max(this.Px(22), (wClient - wTotal) / 2), wTotal, y);
            _man8Inner.ResumeLayout(true);
            _viewMan8.ResumeLayout(true);
        }

        // ==================== MAN 9: CHI TIET THUOC & DOI CHIEU HO SO ====================
        private void TaoViewMan9()
        {
            _viewMan9.Dock = DockStyle.Fill;
            _viewMan9.BackColor = AppTheme.Nen;
            _viewMan9.AutoScroll = true;
            _man9Inner.BackColor = AppTheme.Nen;
            _viewMan9.Controls.Add(_man9Inner);
        }

        private void NapGiaoDienMan9()
        {
            if (IsDisposed || _thuocDangXem == null) return;
            if (InvokeRequired) { BeginInvoke(NapGiaoDienMan9); return; }
            var m = _thuocDangXem;
            _viewMan9.SuspendLayout();
            _man9Inner.SuspendLayout();
            XoaVaHuyCon(_man9Inner);

            int wClient = Math.Max(this.Px(680), _vungNoiDung.ClientSize.Width);
            int wTotal = Math.Clamp(wClient - this.Px(44), this.Px(660), this.Px(1060));
            int y = this.Px(14);

            // Header
            var cardHead = new TheBoGocPanel { BackColor = AppTheme.NenTrang, Bounds = new Rectangle(0, y, wTotal, this.Px(74)) };
            cardHead.Paint += VeVienThe(cardHead, 12);
            var btnBack = new FlatButton
            {
                Text = _benhDangXem != null ? "Quay lại bệnh" : "Quay lại kết quả",
                Kieu = KieuNut.Vien,
                BanKinhBo = 8,
                LucideIcon = LucideIconKind.ArrowLeft,
                Bounds = new Rectangle(this.Px(16), this.Px(20), this.Px(150), this.Px(34))
            };
            btnBack.Click += (_, _) => ChaySauSuKien(() => ChuyenCheDo(_benhDangXem != null ? CheDoManTraCuu.ChiTietBenh : CheDoManTraCuu.KetQuaLoc));

            int wTen = Math.Min(this.Px(270), TextRenderer.MeasureText(m.TenThuoc, AppTheme.ChuTieuDeMan).Width + this.Px(16));
            var lblTen = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuTieuDeMan,
                ForeColor = AppTheme.TieuDeMau,
                Text = m.TenThuoc,
                Bounds = new Rectangle(btnBack.Right + this.Px(12), this.Px(19), wTen, this.Px(36)),
                TextAlign = ContentAlignment.MiddleLeft
            };
            string hoatChatTxt = $"Hoạt chất: {m.HoatChat}";
            int wHc = Math.Min(this.Px(290), TextRenderer.MeasureText(hoatChatTxt, AppTheme.ChuNhoDam).Width + this.Px(20));
            var lblHoatChat = new Label
            {
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                Font = AppTheme.ChuNhoDam,
                ForeColor = AppTheme.Chinh,
                BackColor = AppTheme.ChipXanh,
                Text = hoatChatTxt,
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(lblTen.Right + this.Px(8), this.Px(23), wHc, this.Px(28))
            };
            var btnMoNguonChinh = new FlatButton
            {
                Text = "Mở nguồn gốc ↗",
                Kieu = KieuNut.Nhat,
                BanKinhBo = 8,
                LucideIcon = LucideIconKind.ExternalLink,
                Font = AppTheme.ChuNhoDam,
                Bounds = new Rectangle(Math.Max(lblHoatChat.Right + this.Px(8), wTotal - this.Px(176)), this.Px(20), this.Px(160), this.Px(34))
            };
            btnMoNguonChinh.Click += (_, _) =>
            {
                string? url = m.DanhSachNguon.FirstOrDefault()?.Url;
                if (!string.IsNullOrEmpty(url)) AppTheme.MoUrlAnToan(this, url);
            };
            cardHead.Controls.AddRange(new Control[] { btnBack, lblTen, lblHoatChat, btnMoNguonChinh });
            _man9Inner.Controls.Add(cardHead);
            y = cardHead.Bottom + this.Px(12);

            // 2 the Cong dung & Chong chi dinh trinh bay can doi, KHONG trong khoang trang bat thuong
            int gap = this.Px(14);
            int wHalf = (wTotal - gap) / 2;
            int wRightCard = wTotal - wHalf - gap;

            int hParaL = ChuThoang.DoCao(m.CongDung, AppTheme.ChuDocLon, wHalf - this.Px(36), this.Px(5), 0);
            int hParaR = ChuThoang.DoCao(m.ChongChiDinh, AppTheme.ChuDocLon, wRightCard - this.Px(36), this.Px(5), 0);
            int yMeta = this.Px(50) + Math.Max(hParaL, hParaR) + this.Px(14);

            string metaL2 = $"• Phân loại: {(m.CanKeDon ? "Thuốc kê đơn (theo chỉ định bác sĩ)" : "Thuốc không kê đơn")}";
            string metaR1 = $"• Lưu ý bổ sung: {m.LuuY}";
            string metaR2 = $"• Bệnh nền thận trọng: {m.CanhBaoBenhNen}";
            int hMetaL = this.Px(24) + ChuThoang.DoCao(metaL2, AppTheme.ChuThuong, wHalf - this.Px(36), this.Px(4), 0);
            int hMetaR = ChuThoang.DoCao(metaR1, AppTheme.ChuThuong, wRightCard - this.Px(36), this.Px(4), 0)
                       + this.Px(6)
                       + ChuThoang.DoCao(metaR2, AppTheme.ChuThuong, wRightCard - this.Px(36), this.Px(4), 0);

            int hTwoCards = yMeta + this.Px(12) + Math.Max(hMetaL, hMetaR) + this.Px(16);

            var cardCongDung = TaoTheThuocCoTieuDe(
                "Công dụng tham khảo", m.CongDung,
                new[] { $"• Dạng bào chế phổ biến: {m.DangBaoChe}", metaL2 },
                wHalf, hTwoCards, yMeta);
            cardCongDung.Location = new Point(0, y);

            var cardChongCd = TaoTheThuocCoTieuDe(
                "Lưu ý & Chống chỉ định tham khảo", m.ChongChiDinh,
                new[] { metaR1, metaR2 },
                wRightCard, hTwoCards, yMeta);
            cardChongCd.Location = new Point(wHalf + gap, y);

            _man9Inner.Controls.AddRange(new Control[] { cardCongDung, cardChongCd });
            y = cardCongDung.Bottom + this.Px(12);

            // Dai nguon xac minh thuoc bam mo thang den trang chi tiet chinh thuc (uu tien Nha thuoc / Bo Y te VN truoc)
            var flpNguon = new FlowLayoutPanel
            {
                BackColor = AppTheme.NenTrang,
                WrapContents = true,
                MaximumSize = new Size(wTotal - this.Px(36), 0),
                Location = new Point(this.Px(18), this.Px(40))
            };
            foreach (var src in m.DanhSachNguon)
            {
                var captured = src;
                var btnSrc = new FlatButton
                {
                    Text = $"{src.PhanLoai}: {src.TenHienThi} ↗",
                    Kieu = KieuNut.Nhat,
                    BanKinhBo = 8,
                    Font = AppTheme.ChuNhoDam,
                    Size = new Size(TextRenderer.MeasureText($"{src.PhanLoai}: {src.TenHienThi} ↗", AppTheme.ChuNhoDam).Width + this.Px(26), this.Px(30)),
                    Margin = new Padding(0, 0, this.Px(8), this.Px(6))
                };
                btnSrc.Click += (_, _) => AppTheme.MoUrlAnToan(this, captured.Url);
                flpNguon.Controls.Add(btnSrc);
            }
            int hFlpNguon = Math.Max(this.Px(34), flpNguon.GetPreferredSize(new Size(wTotal - this.Px(36), 0)).Height);
            flpNguon.Size = new Size(wTotal - this.Px(36), hFlpNguon);

            var cardNguonThuoc = new TheBoGocPanel
            {
                BackColor = AppTheme.NenTrang,
                Bounds = new Rectangle(0, y, wTotal, this.Px(48) + hFlpNguon + this.Px(8))
            };
            cardNguonThuoc.Paint += VeVienThe(cardNguonThuoc, 12);
            cardNguonThuoc.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuDam,
                ForeColor = AppTheme.TieuDeMau,
                Text = $"Nguồn thuốc đã đối chiếu ({m.NgayTruyCap}) — Bấm để mở thẳng trang chi tiết thuốc",
                Bounds = new Rectangle(this.Px(18), this.Px(10), wTotal - this.Px(36), this.Px(24))
            });
            cardNguonThuoc.Controls.Add(flpNguon);
            _man9Inner.Controls.Add(cardNguonThuoc);
            y = cardNguonThuoc.Bottom + this.Px(12);

            // Doi chieu voi Ho so cua ban (3 trang thai cu the: Trung / Da khai bao khong trung / Ho so trong)
            bool choPhepThuHoSoMau = ThanhThongBaoHeThong.CheDoDuLieuMauDemo;
            HoSoSucKhoeTomTat hoSoTest = (choPhepThuHoSoMau && _thuHoSoTrongMan9)
                ? HoSoSucKhoeTomTat.TaoTrong()
                : _shell.HoSoHienTai;
            var kqDoiChieu = _shell.TraCuuService.DoiChieuThuocVoiHoSo(m, hoSoTest);

            bool laTrung = kqDoiChieu.Muc == MucDoiChieuDiUng.TrungDiUng;
            bool laKhongTrungNhungCanTheoDoi = kqDoiChieu.Muc == MucDoiChieuDiUng.ChuaGhiNhanTrungTrucTiep;
            Color boxBg = laTrung ? Color.FromArgb(254, 242, 242)
                : (laKhongTrungNhungCanTheoDoi ? Color.FromArgb(255, 251, 235) : Color.FromArgb(241, 245, 249));
            Color boxBorder = laTrung ? Color.FromArgb(220, 38, 38)
                : (laKhongTrungNhungCanTheoDoi ? Color.FromArgb(217, 119, 6) : AppTheme.ChinhNhat);
            Color titleColor = laTrung ? AppTheme.Loi
                : (laKhongTrungNhungCanTheoDoi ? Color.FromArgb(146, 64, 14) : AppTheme.TieuDeMau);

            int wBoxInner = wTotal - this.Px(68);
            string chiTietTongHop =
                $"• Kết quả đối chiếu: {kqDoiChieu.NoiDung}\n" +
                $"• Dữ liệu đã kiểm tra: {string.Join(" | ", kqDoiChieu.ChiTietDaKiemTra)}\n" +
                $"• Phản ứng / Nguy cơ cần biết: {kqDoiChieu.PhanUngHoacRuiRo}\n" +
                $"• Khuyến nghị: {kqDoiChieu.KhuyenNghiHanhDong}";

            int hNdBox = ChuThoang.DoCao(chiTietTongHop, AppTheme.ChuDocLon, wBoxInner, this.Px(5), this.Px(4));
            int hBox = Math.Max(this.Px(150), this.Px(48) + hNdBox + this.Px(16));
            int hDoiChieu = this.Px(74) + hBox + this.Px(16);

            var cardDoiChieu = new TheBoGocPanel { BackColor = AppTheme.NenTrang, Bounds = new Rectangle(0, y, wTotal, hDoiChieu) };
            cardDoiChieu.Paint += VeVienThe(cardDoiChieu, 12);

            int rightTitleLimit = wTotal - this.Px(36);
            if (choPhepThuHoSoMau)
            {
                string txtToggle = _thuHoSoTrongMan9 ? "Dùng hồ sơ mẫu (Dị ứng Penicillin)" : "Thử hồ sơ trống";
                int wToggle = Math.Max(this.Px(170), TextRenderer.MeasureText(txtToggle, AppTheme.ChuNhoDam).Width + this.Px(28));
                var btnToggleHs = new FlatButton
                {
                    Text = txtToggle,
                    Kieu = KieuNut.Vien,
                    BanKinhBo = 8,
                    Bounds = new Rectangle(wTotal - this.Px(18) - wToggle, this.Px(12), wToggle, this.Px(32)),
                    Font = AppTheme.ChuNhoDam
                };
                btnToggleHs.Click += (_, _) => ChaySauSuKien(() =>
                {
                    _thuHoSoTrongMan9 = !_thuHoSoTrongMan9;
                    NapGiaoDienMan9();
                });
                cardDoiChieu.Controls.Add(btnToggleHs);
                rightTitleLimit = Math.Max(this.Px(180), btnToggleHs.Left - this.Px(28));
            }

            cardDoiChieu.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuTieuDeThe,
                ForeColor = AppTheme.TieuDeMau,
                Text = "Đối chiếu chi tiết với hồ sơ của bạn",
                Bounds = new Rectangle(this.Px(18), this.Px(12), rightTitleLimit, this.Px(26))
            });

            cardDoiChieu.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuNho,
                ForeColor = AppTheme.ChuPhu,
                Text = "Hệ thống luôn giữ nguyên tắc y khoa: không hiển thị nhãn \"An toàn\", nêu rõ từng rủi ro hoặc dữ liệu còn thiếu.",
                Bounds = new Rectangle(this.Px(18), this.Px(40), wTotal - this.Px(36), this.Px(20))
            });

            var boxKq = new TheBoGocPanel
            {
                BackColor = AppTheme.NenTrang,
                Bounds = new Rectangle(this.Px(18), this.Px(66), wTotal - this.Px(36), hBox)
            };
            boxKq.Paint += VeBanner(boxKq, boxBg, boxBorder, 1.55f);
            boxKq.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuDam,
                ForeColor = titleColor,
                BackColor = boxBg,
                Text = laTrung ? $"⚠ {kqDoiChieu.TieuDe} ({kqDoiChieu.ChiTietHoSo})" : kqDoiChieu.TieuDe,
                Bounds = new Rectangle(this.Px(16), this.Px(12), boxKq.Width - this.Px(32), this.Px(24))
            });
            boxKq.Controls.Add(new DoanChuThoang
            {
                Font = AppTheme.ChuDocLon,
                ForeColor = laTrung ? AppTheme.Loi : AppTheme.Chu,
                BackColor = boxBg,
                Text = chiTietTongHop,
                GianDongPx = this.Px(5),
                Bounds = new Rectangle(this.Px(16), this.Px(42), boxKq.Width - this.Px(32), hBox - this.Px(52))
            });
            cardDoiChieu.Controls.Add(boxKq);
            _man9Inner.Controls.Add(cardDoiChieu);

            int hTong9 = cardDoiChieu.Bottom + this.Px(20);
            _viewMan9.CapNhatKhungCuon(_man9Inner, Math.Max(this.Px(22), (wClient - wTotal) / 2), wTotal, hTong9);
            _man9Inner.ResumeLayout(true);
            _viewMan9.ResumeLayout(true);
        }

        private Panel TaoTheThuocCoTieuDe(string tieuDe, string doanChinh, string[] mucDuoi, int width, int height, int yDivider)
        {
            var pnl = new TheBoGocPanel { BackColor = AppTheme.NenTrang, Size = new Size(width, height) };
            pnl.Paint += (_, e) =>
            {
                VeVienThe(pnl, 12)(pnl, e);
                using var pLine = new Pen(AppTheme.Vien, 1.15f);
                e.Graphics.DrawLine(pLine, pnl.Px(16), yDivider, width - pnl.Px(16), yDivider);
            };
            pnl.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuTieuDeThe,
                ForeColor = AppTheme.TieuDeMau,
                Text = tieuDe,
                Bounds = new Rectangle(this.Px(16), this.Px(14), width - this.Px(32), this.Px(26))
            });
            pnl.Controls.Add(new DoanChuThoang
            {
                Font = AppTheme.ChuDocLon,
                ForeColor = AppTheme.Chu,
                BackColor = AppTheme.NenTrang,
                Text = doanChinh,
                GianDongPx = this.Px(5),
                Bounds = new Rectangle(this.Px(16), this.Px(46), width - this.Px(32), Math.Max(this.Px(32), yDivider - this.Px(54)))
            });

            int ym = yDivider + this.Px(10);
            foreach (string item in mucDuoi)
            {
                int hItem = ChuThoang.DoCao(item, AppTheme.ChuThuong, width - this.Px(32), this.Px(4), 0) + this.Px(4);
                pnl.Controls.Add(new DoanChuThoang
                {
                    Font = AppTheme.ChuThuong,
                    ForeColor = AppTheme.ChuPhu,
                    BackColor = AppTheme.NenTrang,
                    Text = item,
                    GianDongPx = this.Px(4),
                    Bounds = new Rectangle(this.Px(16), ym, width - this.Px(32), hItem)
                });
                ym += hItem + this.Px(4);
            }
            return pnl;
        }

        private Panel TaoDongNguonBamDuoc(NguonThamKhaoUrl src, int width, int height)
        {
            var row = new TheBoGocPanel { BackColor = Color.FromArgb(248, 250, 252), Size = new Size(width, height) };
            row.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var p = AppTheme.DuongBoGoc(new RectangleF(0.6f, 0.6f, row.Width - 1.5f, row.Height - 1.5f), row.Px(8));
                using (var b = new SolidBrush(Color.FromArgb(248, 250, 252))) g.FillPath(b, p);
                using (var pen = new Pen(AppTheme.Vien, 1.1f)) g.DrawPath(pen, p);
            };

            string pl = src.PhanLoai.ToLowerInvariant();
            (Color fgBadge, Color bgBadge) = pl switch
            {
                var s when s.Contains("bộ y tế") => (Color.FromArgb(29, 78, 216), Color.FromArgb(219, 234, 254)),
                var s when s.Contains("nhà thuốc") => (Color.FromArgb(4, 120, 87), Color.FromArgb(209, 250, 229)),
                var s when s.Contains("bác sĩ") || s.Contains("bệnh viện") => (Color.FromArgb(109, 40, 217), Color.FromArgb(237, 233, 254)),
                _ => (Color.FromArgb(71, 85, 105), Color.FromArgb(226, 232, 240))
            };

            var badge = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuNhoDam,
                ForeColor = fgBadge,
                BackColor = bgBadge,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = src.PhanLoai,
                Bounds = new Rectangle(this.Px(10), (height - this.Px(24)) / 2, this.Px(90), this.Px(24))
            };

            var btnOpen = new FlatButton
            {
                Text = "Mở trang ↗",
                Kieu = KieuNut.Vien,
                BanKinhBo = 7,
                Font = AppTheme.ChuNhoDam,
                Bounds = new Rectangle(width - this.Px(120), (height - this.Px(30)) / 2, this.Px(108), this.Px(30))
            };
            btnOpen.Click += (_, _) => AppTheme.MoUrlAnToan(this, src.Url);

            int xTxt = badge.Right + this.Px(10);
            int wTxt = Math.Max(140, btnOpen.Left - xTxt - this.Px(10));
            var lblTen = new Label
            {
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                Font = AppTheme.ChuDam,
                ForeColor = AppTheme.TieuDeMau,
                BackColor = Color.FromArgb(248, 250, 252),
                Text = src.TenHienThi,
                Bounds = new Rectangle(xTxt, this.Px(4), wTxt, this.Px(20))
            };
            var lnk = TaoLinkLabel(src.Url, src.Url, new Rectangle(xTxt, this.Px(24), wTxt, this.Px(18)));
            lnk.BackColor = Color.FromArgb(248, 250, 252);

            row.Controls.AddRange(new Control[] { badge, lblTen, lnk, btnOpen });
            return row;
        }

        private LinkLabel TaoLinkLabel(string text, string url, Rectangle bounds)
        {
            var lnk = new LinkLabel
            {
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                Font = AppTheme.ChuNhoDam,
                LinkColor = AppTheme.ChinhSang,
                ActiveLinkColor = AppTheme.ChinhDam,
                VisitedLinkColor = AppTheme.Chinh,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Text = text,
                Bounds = bounds,
                Cursor = Cursors.Hand
            };
            lnk.LinkClicked += (_, _) => AppTheme.MoUrlAnToan(this, url);
            return lnk;
        }

        private Panel TaoCardChiTiet(string tieuDe, string noiDung, int width, int height, Font? bodyFont = null)
        {
            var pnl = new TheBoGocPanel { BackColor = AppTheme.NenTrang, Size = new Size(width, height) };
            pnl.Paint += VeVienThe(pnl, 12);
            pnl.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuTieuDeThe,
                ForeColor = AppTheme.TieuDeMau,
                Text = tieuDe,
                Bounds = new Rectangle(this.Px(16), this.Px(14), width - this.Px(32), this.Px(26))
            });
            pnl.Controls.Add(new DoanChuThoang
            {
                Font = bodyFont ?? AppTheme.ChuThuong,
                ForeColor = AppTheme.Chu,
                BackColor = AppTheme.NenTrang,
                Text = noiDung,
                GianDongPx = this.Px(5),
                Bounds = new Rectangle(this.Px(16), this.Px(46), width - this.Px(32), Math.Max(this.Px(40), height - this.Px(58)))
            });
            return pnl;
        }

        // ==================== CANH BAO Y TE & QR NHANH (MAN 10 PREVIEW) ====================
        private void MoHopCanhBaoYTe()
        {
            var tcCaoNhat = _trieuChungChon
                .Select(id => _shell.TraCuuService.TimTrieuChungTheoId(id))
                .Where(t => t != null && t.MucNguyHiem > 0)
                .OrderByDescending(t => t!.MucNguyHiem)
                .FirstOrDefault();

            int muc = tcCaoNhat?.MucNguyHiem ?? Math.Max(1, _mucNguyHiemMan7);
            bool laMuc2 = muc >= 2;
            string tenTc = tcCaoNhat?.Ten ?? "Triệu chứng cần lưu ý";
            string soCuu = string.IsNullOrWhiteSpace(tcCaoNhat?.HuongDanSoCuu)
                ? "Giữ bình tĩnh, nghỉ ngơi ở tư thế thoải mái, theo dõi nhịp thở và đến bệnh viện hoặc cơ sở y tế gần nhất để được thăm khám sớm."
                : tcCaoNhat.HuongDanSoCuu;

            string loiHoi = laMuc2
                ? "Triệu chứng đang ở CẢNH BÁO MỨC 2 (Nguy hiểm cao). Hệ thống khuyến cáo bạn đến ngay khoa cấp cứu hoặc bệnh viện gần nhất." +
                  $"{Environment.NewLine}{Environment.NewLine}" +
                  "Bạn có muốn xem nhanh hướng dẫn sơ cứu theo triệu chứng kèm mã QR 4 thông tin y tế (Nhóm máu, Dị ứng, Bệnh nền, Thuốc đang dùng) để tiện in hoặc xuất trình tại bệnh viện?"
                : "Triệu chứng đang ở CẢNH BÁO MỨC 1 (Tiềm ẩn nguy cơ). Bạn nên theo dõi sát và đến cơ sở y tế hoặc bệnh viện gần nhất để kiểm tra sớm." +
                  $"{Environment.NewLine}{Environment.NewLine}" +
                  "Bạn có muốn xem nhanh hướng dẫn sơ cứu theo triệu chứng và 4 thông tin cấp mã QR y tế để sẵn sàng khi đi khám?";

            bool dongY = HopThoaiThongBao.HoiXacNhan(
                FindForm(),
                laMuc2 ? "Cảnh báo Mức 2 – Nguy hiểm cao" : "Cảnh báo Mức 1 – Tiềm ẩn nguy cơ",
                loiHoi,
                "Xem sơ cứu & QR",
                "Đóng",
                LucideIconKind.TriangleAlert,
                laMuc2 ? AppTheme.Loi : AppTheme.CamDam,
                laMuc2 ? Color.FromArgb(254, 242, 242) : Color.FromArgb(255, 247, 237),
                laMuc2 ? KieuNut.DoSang : KieuNut.Chinh);

            if (!dongY) return;

            HopThoaiCanhBaoYTe.Hien(
                FindForm(),
                muc,
                tenTc,
                soCuu,
                _shell.HoSoHienTai,
                _shell.TraCuuService.LayTrieuChungNguyHiem(),
                tcCaoNhat?.Id);
        }

        // ==================== RESPONSIVE LAYOUT ====================
        private void BoTri()
        {
            if (IsDisposed || _vungNoiDung.ClientSize.Width < 120 || _vungNoiDung.ClientSize.Height < 120) return;

            if (_cheDo == CheDoManTraCuu.ChonTrieuChung) BoTriMan6();
            else if (_cheDo == CheDoManTraCuu.KetQuaLoc) BoTriMan7();
            else if (_cheDo == CheDoManTraCuu.ChiTietBenh) NapGiaoDienMan8();
            else if (_cheDo == CheDoManTraCuu.ChiTietThuoc) NapGiaoDienMan9();
        }

        private void BoTriMan6()
        {
            if (_dangBoTriMan6 || IsDisposed || _vungNoiDung.ClientSize.Width < 120) return;
            _dangBoTriMan6 = true;
            try
            {
                int wClient = Math.Max(this.Px(680), _viewMan6.ClientSize.Width);
                int wTotal = Math.Clamp(wClient - this.Px(44), this.Px(660), this.Px(1060));
                int x = Math.Max(this.Px(22), (wClient - wTotal) / 2);

                int y = this.Px(10);

                int p = this.Px(16);
                _lblTitleMan6.Bounds = new Rectangle(p, this.Px(10), wTotal - p * 2, this.Px(28));

                int yInput = this.Px(44);
                int hInput = this.Px(44);
                int wBtnLoc = this.Px(120);
                int wBtnTim = this.Px(120);
                _btnBoLocMan6.Bounds = new Rectangle(wTotal - p - wBtnLoc, yInput, wBtnLoc, hInput);
                _btnSearchMan6.Bounds = new Rectangle(_btnBoLocMan6.Left - this.Px(8) - wBtnTim, yInput, wBtnTim, hInput);
                _searchBarMan6.Bounds = new Rectangle(p, yInput, Math.Max(this.Px(220), _btnSearchMan6.Left - p - this.Px(10)), hInput);

                int yNext = yInput + hInput;
                if (_lblLoiTimKiemMan6.Visible)
                {
                    _lblLoiTimKiemMan6.TextAlign = ContentAlignment.TopLeft;
                    _lblLoiTimKiemMan6.Bounds = new Rectangle(p, yNext + this.Px(6), wTotal - p * 2, this.Px(34));
                    yNext = _lblLoiTimKiemMan6.Bottom;
                }

                bool coChip = _flpChipMan6.Controls.Count > 0;
                if (coChip)
                {
                    int wFlp = wTotal - p * 2;
                    _flpChipMan6.MaximumSize = new Size(wFlp, 0);
                    _flpChipMan6.Size = new Size(wFlp, this.Px(32));
                    int hChip = Math.Max(this.Px(30), _flpChipMan6.GetPreferredSize(new Size(wFlp, 0)).Height + this.Px(4));
                    _flpChipMan6.Bounds = new Rectangle(p, yNext + this.Px(8), wFlp, hChip);
                    _flpChipMan6.Visible = true;
                    yNext = _flpChipMan6.Bottom;
                }
                else
                {
                    _flpChipMan6.Visible = false;
                }

                int hCard1 = yNext + this.Px(12);
                _cardSearchMan6.Bounds = new Rectangle(0, y, wTotal, hCard1);
                y = _cardSearchMan6.Bottom + this.Px(10);

                _bannerKhaoSatMan6.Visible = !_daTatGoiYKhaoSat && !_shell.CoQuyenQuanTri;
                if (_bannerKhaoSatMan6.Visible)
                {
                    _bannerKhaoSatMan6.Bounds = new Rectangle(0, y, wTotal, this.Px(44));
                    y = _bannerKhaoSatMan6.Bottom + this.Px(10);
                }

                int wAvail = wTotal - p * 2;
                int wHeadL = Math.Max(this.Px(220), wAvail * 48 / 100);
                _lblTrieuChungHead.Bounds = new Rectangle(p, this.Px(12), wHeadL, this.Px(24));
                _lblTrieuChungHint.Bounds = new Rectangle(_lblTrieuChungHead.Right + this.Px(8), this.Px(12),
                    Math.Max(this.Px(140), wTotal - p - _lblTrieuChungHead.Right - this.Px(8)), this.Px(24));

                int yNhom = this.Px(42);
                int gapNhom = this.Px(8);
                int totalCards = _cardsNhom.Count;
                int maxOff = Math.Max(0, totalCards - SoTheNhomHienThi);
                _carouselOffset = Math.Clamp(_carouselOffset, 0, maxOff);
                bool canSlide = totalCards > SoTheNhomHienThi;
                int wNav = canSlide ? this.Px(28) : 0;
                int gapNav = canSlide ? this.Px(6) : 0;
                int xCards = p + wNav + gapNav;
                int wCardsArea = wAvail - (wNav + gapNav) * 2;
                int showCount = Math.Min(SoTheNhomHienThi, Math.Max(1, totalCards));
                int wCardNhom = (wCardsArea - gapNhom * (showCount - 1)) / showCount;
                int hCardNhom = this.Px(92);

                _btnPrevNhom.Visible = canSlide;
                _btnNextNhom.Visible = canSlide;
                if (canSlide)
                {
                    _btnPrevNhom.Enabled = _carouselOffset > 0;
                    _btnNextNhom.Enabled = _carouselOffset < maxOff;
                    _btnPrevNhom.Bounds = new Rectangle(p, yNhom + (hCardNhom - this.Px(40)) / 2, wNav, this.Px(40));
                    _btnNextNhom.Bounds = new Rectangle(wTotal - p - wNav, yNhom + (hCardNhom - this.Px(40)) / 2, wNav, this.Px(40));
                }
                _lblTrieuChungHint.Text = "Có thể kết hợp nhiều nhóm cơ quan";

                for (int i = 0; i < _cardsNhom.Count; i++)
                {
                    bool inWindow = i >= _carouselOffset && i < _carouselOffset + SoTheNhomHienThi;
                    _cardsNhom[i].Visible = inWindow;
                    if (!inWindow) continue;
                    int slot = i - _carouselOffset;
                    int cx = xCards + slot * (wCardNhom + gapNhom);
                    int cw = slot == showCount - 1 ? (xCards + wCardsArea - cx) : wCardNhom;
                    _cardsNhom[i].Bounds = new Rectangle(cx, yNhom, cw, hCardNhom);
                }

                int yTiles = yNhom + hCardNhom + this.Px(12);
                int wTile = (wAvail - this.Px(20)) / 3;
                foreach (var t in _tilesTrieuChung)
                    t.Size = new Size(wTile, this.Px(48));

                int rows = Math.Max(1, (_tilesTrieuChung.Count + 2) / 3);
                int hFlpTc = rows * this.Px(56);
                _flpTrieuChungMan6.Bounds = new Rectangle(p, yTiles, wAvail + this.Px(12), hFlpTc);

                int yAct = _flpTrieuChungMan6.Bottom + this.Px(6);
                _btnTraCuuTrieuChung.Size = new Size(this.Px(216), this.Px(40));
                _btnTraCuuTrieuChung.Location = new Point(wTotal - p - _btnTraCuuTrieuChung.Width, yAct);
                _btnXoaChonMan6.Size = new Size(this.Px(104), this.Px(40));
                _btnXoaChonMan6.Location = new Point(_btnTraCuuTrieuChung.Left - this.Px(8) - _btnXoaChonMan6.Width, yAct);

                int xRightSummary = _btnXoaChonMan6.Visible ? _btnXoaChonMan6.Left : _btnTraCuuTrieuChung.Left;
                int wSum = Math.Max(this.Px(180), xRightSummary - p - this.Px(12));
                int hSum = string.IsNullOrEmpty(_lblChonTomTat.Text)
                    ? this.Px(34)
                    : Math.Max(this.Px(34), TextRenderer.MeasureText(_lblChonTomTat.Text, _lblChonTomTat.Font,
                        new Size(wSum, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + this.Px(8));
                _lblChonTomTat.TextAlign = ContentAlignment.TopLeft;
                _lblChonTomTat.Bounds = new Rectangle(p, yAct + this.Px(4), wSum, hSum);

                int yBottomCard2 = Math.Max(_btnTraCuuTrieuChung.Bottom, _lblChonTomTat.Bottom);
                _cardTrieuChung.Bounds = new Rectangle(0, y, wTotal, yBottomCard2 + this.Px(14));
                int hTong6 = _cardTrieuChung.Bottom + this.Px(14);
                _viewMan6.CapNhatKhungCuon(_man6Inner, x, wTotal, hTong6);
            }
            finally
            {
                _dangBoTriMan6 = false;
            }
        }

        private void BoTriMan7()
        {
            if (_dangBoTriMan7 || IsDisposed || _vungNoiDung.ClientSize.Width < 120) return;
            _dangBoTriMan7 = true;
            try
            {
                int wClient = Math.Max(this.Px(680), _viewMan7.ClientSize.Width);
                int wTotal = Math.Clamp(wClient - this.Px(44), this.Px(660), this.Px(1060));
                int x = Math.Max(this.Px(22), (wClient - wTotal) / 2);

                int y = this.Px(14);
                int p = this.Px(16);

                // Row 1 inside _cardBoLocMan7: Quay lai + Tieu de | Bo loc (KHONG co thanh tim kiem thu 2)
                int yRow1 = this.Px(14);
                int hRow1 = this.Px(40);
                _btnQuayMan6.Size = new Size(this.Px(LaCheDoXemTruoc ? 186 : 166), this.Px(36));
                _btnQuayMan6.Location = new Point(p, yRow1 + this.Px(2));

                _btnBoLocMan7.Size = new Size(this.Px(132), hRow1);
                _btnBoLocMan7.Location = new Point(wTotal - p - _btnBoLocMan7.Width, yRow1);

                int xTitle7 = _btnQuayMan6.Right + this.Px(14);
                _lblTieuDeMan7.Bounds = new Rectangle(xTitle7, yRow1, Math.Max(this.Px(140), _btnBoLocMan7.Left - xTitle7 - this.Px(12)), hRow1);

                // Row 2: Pills co so dem
                int yRow2 = yRow1 + hRow1 + this.Px(12);
                int wInner7 = wTotal - p * 2;
                _flpPills.MaximumSize = new Size(wInner7, 0);
                int hPills = Math.Max(this.Px(34), _flpPills.GetPreferredSize(new Size(wInner7, 0)).Height);
                _flpPills.Bounds = new Rectangle(p, yRow2, wInner7, hPills);

                // Row 3: Active filter chips
                bool coChip = _flpChipMan7.Controls.Count > 0;
                int yBottomCard = _flpPills.Bottom;
                if (coChip)
                {
                    _flpChipMan7.Visible = true;
                    _flpChipMan7.MaximumSize = new Size(wInner7, 0);
                    int hChips = Math.Max(this.Px(30), _flpChipMan7.GetPreferredSize(new Size(wInner7, 0)).Height);
                    _flpChipMan7.Bounds = new Rectangle(p, yRow2 + hPills + this.Px(8), wInner7, hChips);
                    yBottomCard = _flpChipMan7.Bottom;
                }
                else
                {
                    _flpChipMan7.Visible = false;
                }

                _cardBoLocMan7.Bounds = new Rectangle(0, y, wTotal, yBottomCard + this.Px(14));
                y = _cardBoLocMan7.Bottom + this.Px(12);

                if (_pnlDongNghia.Visible)
                {
                    int wTxtDn = Math.Max(this.Px(200), wTotal - this.Px(32));
                    int hTxtDn = TextRenderer.MeasureText(_lblDongNghia.Text, _lblDongNghia.Font,
                        new Size(wTxtDn, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
                    int hBannerDn = Math.Max(this.Px(42), hTxtDn + this.Px(16));
                    _pnlDongNghia.Bounds = new Rectangle(0, y, wTotal, hBannerDn);
                    _lblDongNghia.Bounds = new Rectangle(this.Px(16), this.Px(6), wTxtDn, hBannerDn - this.Px(12));
                    _pnlDongNghia.Invalidate();
                    y = _pnlDongNghia.Bottom + this.Px(10);
                }
                if (_pnlCanhBao115.Visible)
                {
                    _btnGoi115.Size = new Size(this.Px(194), this.Px(36));
                    int wTxtWarn = Math.Max(this.Px(200), wTotal - this.Px(14) - _btnGoi115.Width - this.Px(28));
                    int hTxtWarn = TextRenderer.MeasureText(_lblCanhBao115.Text, _lblCanhBao115.Font,
                        new Size(wTxtWarn, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
                    int hBanner = Math.Max(this.Px(54), hTxtWarn + this.Px(18));
                    _pnlCanhBao115.Bounds = new Rectangle(0, y, wTotal, hBanner);
                    _btnGoi115.Location = new Point(wTotal - this.Px(14) - _btnGoi115.Width, (hBanner - _btnGoi115.Height) / 2);
                    _lblCanhBao115.Bounds = new Rectangle(this.Px(16), this.Px(6), wTxtWarn, hBanner - this.Px(12));
                    _pnlCanhBao115.Invalidate();
                    y = _pnlCanhBao115.Bottom + this.Px(10);
                }
                if (_pnlLocPheu.Visible)
                {
                    int wTxt = Math.Min(this.Px(345), wTotal / 2 - this.Px(22));
                    int wPheuBtns = Math.Max(this.Px(180), wTotal - wTxt - this.Px(44));
                    _flpPheuButtons.MaximumSize = new Size(wPheuBtns, 0);
                    int hBtns = Math.Max(this.Px(32), _flpPheuButtons.GetPreferredSize(new Size(wPheuBtns, 0)).Height);
                    int hPheu = Math.Max(this.Px(50), hBtns + this.Px(18));
                    _pnlLocPheu.Bounds = new Rectangle(0, y, wTotal, hPheu);
                    _pnlLocPheu.Invalidate();
                    // Can giua voi inset 5px de khong bao gio de len duong vien 4 canh cua banner
                    _lblLocPheu.Bounds = new Rectangle(this.Px(16), this.Px(5), wTxt, hPheu - this.Px(10));
                    _flpPheuButtons.Bounds = new Rectangle(_lblLocPheu.Right + this.Px(10), (hPheu - hBtns) / 2, wPheuBtns, hBtns);
                    y = _pnlLocPheu.Bottom + this.Px(10);
                }

                if (_pnlThuocKhop.Visible)
                {
                    int yt = this.Px(14);
                    foreach (Control c in _pnlThuocKhop.Controls)
                    {
                        if ((string?)c.Tag == "HEAD")
                        {
                            c.Bounds = new Rectangle(this.Px(16), yt, wTotal - this.Px(32), this.Px(24));
                            yt += this.Px(32);
                        }
                        else if ((string?)c.Tag == "MEDROW")
                        {
                            int hRowM = this.Px(56);
                            c.Bounds = new Rectangle(this.Px(16), yt, wTotal - this.Px(32), hRowM);
                            int wBtnM = this.Px(176);
                            foreach (Control sub in c.Controls)
                            {
                                if ((string?)sub.Tag == "MEDBTN")
                                    sub.Bounds = new Rectangle(c.Width - this.Px(10) - wBtnM, (hRowM - this.Px(32)) / 2, wBtnM, this.Px(32));
                                else if ((string?)sub.Tag == "T1")
                                    sub.Bounds = new Rectangle(this.Px(12), this.Px(6), Math.Max(140, c.Width - wBtnM - this.Px(30)), this.Px(22));
                                else if ((string?)sub.Tag == "T2")
                                    sub.Bounds = new Rectangle(this.Px(12), this.Px(29), Math.Max(140, c.Width - wBtnM - this.Px(30)), this.Px(20));
                            }
                            yt += hRowM + this.Px(8);
                        }
                    }
                    _pnlThuocKhop.Bounds = new Rectangle(0, y, wTotal, yt + this.Px(6));
                    y = _pnlThuocKhop.Bottom + this.Px(10);
                }

                _pnlRowDem.Bounds = new Rectangle(0, y, wTotal, this.Px(40));
                _btnNhanBacSiMan7.Size = new Size(this.Px(246), this.Px(36));
                _btnNhanBacSiMan7.Location = new Point(wTotal - _btnNhanBacSiMan7.Width, this.Px(2));
                _lblDemKetQua.Bounds = new Rectangle(0, 0, _btnNhanBacSiMan7.Visible ? _btnNhanBacSiMan7.Left - this.Px(12) : wTotal, this.Px(40));
                y = _pnlRowDem.Bottom + this.Px(8);

                int yItem = 0;
                foreach (Control c in _pnlDanhSachKetQua.Controls)
                {
                    int hItem = c is TheKetQuaBenh tqb ? tqb.ChieuCaoKhuyenNghi : (c is FlatButton ? this.Px(38) : this.Px(148));
                    c.Bounds = new Rectangle(0, yItem, wTotal, hItem);
                    yItem += hItem + this.Px(10);
                }
                _pnlDanhSachKetQua.Bounds = new Rectangle(0, y, wTotal, Math.Max(this.Px(120), yItem));

                int hTong7 = _pnlDanhSachKetQua.Bottom + this.Px(16);
                _viewMan7.CapNhatKhungCuon(_man7Inner, x, wTotal, hTong7);
            }
            finally
            {
                _dangBoTriMan7 = false;
            }
        }

        private PaintEventHandler VeVienThe(Control c, int radiusDp) => (_, e) =>
        {
            if (c.Width < 8 || c.Height < 8) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(c.Parent?.BackColor ?? AppTheme.Nen);
            var rect = new RectangleF(1.0f, 1.0f, c.Width - 2.5f, c.Height - 2.5f);
            using var path = AppTheme.DuongBoGoc(rect, c.Px(radiusDp));
            using (var b = new SolidBrush(AppTheme.NenTrang)) g.FillPath(b, path);
            using (var p = new Pen(Color.FromArgb(216, 226, 238), 1.3f)) g.DrawPath(p, path);
        };

        private PaintEventHandler VeBanner(Control c, Color nen, Color vien, float penWidth = 1.5f) => (_, e) =>
        {
            if (c.Width < 8 || c.Height < 8) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(c.Parent?.BackColor ?? AppTheme.Nen);
            float inset = Math.Max(1.2f, penWidth * 0.8f);
            var rect = new RectangleF(inset, inset, c.Width - inset * 2f - 0.8f, c.Height - inset * 2f - 0.8f);
            using var path = AppTheme.DuongBoGoc(rect, c.Px(10));
            using (var b = new SolidBrush(nen)) g.FillPath(b, path);
            using (var p = new Pen(vien, penWidth)) g.DrawPath(p, path);
        };

        private void CuonCarouselDenNhom(string maNhom)
        {
            int idx = _cardsNhom.FindIndex(c => string.Equals(c.Ma, maNhom, StringComparison.OrdinalIgnoreCase));
            if (idx < 0) return;
            if (idx < _carouselOffset)
                _carouselOffset = idx;
            else if (idx >= _carouselOffset + SoTheNhomHienThi)
                _carouselOffset = Math.Min(Math.Max(0, _cardsNhom.Count - SoTheNhomHienThi), idx - SoTheNhomHienThi + 1);
            BoTriMan6();
        }

        // ==================== CAPTURE & STRESS HELPERS ====================
        internal void LuotCarouselVaChonNhomChoCapture(int offset, string maNhom)
        {
            _carouselOffset = Math.Clamp(offset, 0, Math.Max(0, _cardsNhom.Count - SoTheNhomHienThi));
            _nhomDangChonMan6 = maNhom;
            foreach (var c in _cardsNhom)
                c.DangChon = c.Ma == maNhom;
            NapTrieuChungMan6();
            CapNhatChipMan6();
        }
        internal void MoPopoverBoLocChoCapture() => BatTatPopoverBoLoc(_btnBoLocMan6);
        internal void DongPopoverBoLocChoCapture() => _popoverBoLoc.Visible = false;
        internal bool KiemTraBaoLoiRongChoCapture()
        {
            _tuKhoaHienTai = string.Empty;
            _searchBarMan6.Text = string.Empty;
            _trieuChungChon.Clear();
            DatLaiBoLoc();
            CapNhatChipMan6();
            CapNhatNhanNutBoLoc();
            _ = ThucHienTimKiemTuMan6Async();
            return _lblLoiTimKiemMan6.Visible && _cheDo == CheDoManTraCuu.ChonTrieuChung;
        }

        internal void ChonNhieuTrieuChungChoCapture(int[] symptomIds)
        {
            _trieuChungChon.Clear();
            foreach (int id in symptomIds) _trieuChungChon.Add(id);
            NapTrieuChungMan6();
            CapNhatChipMan6();
            CapNhatNhanNutBoLoc();
        }

        internal async Task MoKetQuaChoCaptureAsync(string? keyword, int[]? symptomIds = null, bool tuKhaoSat = false)
        {
            _tuKhoaHienTai = keyword ?? string.Empty;
            _searchBarMan6.Text = _tuKhoaHienTai;
            _trieuChungChon.Clear();
            if (symptomIds != null)
            {
                foreach (int id in symptomIds) _trieuChungChon.Add(id);
            }
            _nhomLocMan7 = null;
            _tuKhaoSatFlag = tuKhaoSat;
            await ThucHienTimKiemVaHienMan7Async();
        }

        internal async Task MoChiTietBenhChoCaptureAsync(int diseaseId, int tabIdx = 0)
        {
            await MoChiTietBenhAsync(diseaseId, tabIdx);
        }

        internal void MoChiTietThuocChoCapture(int medicineId, bool hoSoTrong = false)
        {
            _thuHoSoTrongMan9 = hoSoTrong;
            MoChiTietThuoc(medicineId);
        }

        internal void CuonMan8XuongCuoiChoCapture()
        {
            _viewMan8.PerformLayout();
            Application.DoEvents();
            int maxY = Math.Max(0, _man8Inner.Height - _viewMan8.ClientSize.Height);
            _viewMan8.AutoScrollPosition = new Point(0, maxY);
            _viewMan8.PerformLayout();
            Application.DoEvents();
        }

        internal void CuonMan9XuongCuoiChoCapture()
        {
            _viewMan9.PerformLayout();
            Application.DoEvents();
            int maxY = Math.Max(0, _man9Inner.Height - _viewMan9.ClientSize.Height);
            _viewMan9.AutoScrollPosition = new Point(0, maxY);
            _viewMan9.PerformLayout();
            Application.DoEvents();
        }

        // ==================== SUB-CONTROLS ====================
        private sealed class HopBoLocTraCuu : Panel
        {
            private readonly IReadOnlyList<NhomCoQuanItem> _nhoms;
            private readonly List<(PillBoLocButton Btn, string? Ma)> _nhomBtns = new();
            private readonly List<(PillBoLocButton Btn, KieuSapXepTraCuu Kieu)> _sortBtns = new();
            private readonly OTich _chkDuVua = new() { Text = "Chỉ hiện kết quả mức Đủ & Vừa" };
            private readonly OTich _chkCanhBao = new() { Text = "Chỉ triệu chứng có cảnh báo nguy cơ (Mức 1–2)" };
            private readonly OTich _chkKhongKeDon = new() { Text = "Ưu tiên bệnh có thuốc không kê đơn (OTC)" };
            private readonly OTich _chkBsRanh = new() { Text = "Chỉ hiện bệnh có bác sĩ đang rảnh tư vấn" };
            private readonly FlatButton _btnDatLai = new();
            private readonly FlatButton _btnApDung = new();

            private string? _nhomSel;
            private KieuSapXepTraCuu _sortSel = KieuSapXepTraCuu.MucKhopGiamDan;

            public event Action<string?, KieuSapXepTraCuu, bool, bool, bool, bool>? ApDung;
            public event Action? DatLai;

            public HopBoLocTraCuu(IReadOnlyList<NhomCoQuanItem> nhoms, string tieuDe = "Bộ lọc tra cứu")
            {
                _nhoms = nhoms;
                Width = this.Px(440);
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                int p = this.Px(16);
                int wInner = Width - p * 2;
                int y = this.Px(14);

                Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuTieuDeThe,
                    ForeColor = AppTheme.TieuDeMau,
                    Text = string.IsNullOrWhiteSpace(tieuDe) ? "Bộ lọc tra cứu" : tieuDe,
                    Bounds = new Rectangle(p, y, wInner, this.Px(24))
                });
                y += this.Px(30);

                Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuNhoDam,
                    ForeColor = AppTheme.ChuPhu,
                    Text = "Nhóm cơ quan",
                    Bounds = new Rectangle(p, y, wInner, this.Px(20))
                });
                y += this.Px(24);

                var flpNhom = new FlowLayoutPanel
                {
                    BackColor = AppTheme.NenTrang,
                    MaximumSize = new Size(wInner, 0),
                    Location = new Point(p, y),
                    WrapContents = true
                };
                void AddNhomBtn(string? ma, string text)
                {
                    var btn = new PillBoLocButton(text, false);
                    btn.Click += (_, _) => { _nhomSel = ma; CapNhatTrangThaiNut(); };
                    _nhomBtns.Add((btn, ma));
                    flpNhom.Controls.Add(btn);
                }
                AddNhomBtn(null, "Tất cả");
                foreach (var n in _nhoms) AddNhomBtn(n.Ma, n.Ten);
                int hNhom = Math.Max(this.Px(38), flpNhom.GetPreferredSize(new Size(wInner, 0)).Height + this.Px(2));
                flpNhom.Size = new Size(wInner, hNhom);
                Controls.Add(flpNhom);
                y = flpNhom.Bottom + this.Px(6);

                Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuNhoDam,
                    ForeColor = AppTheme.ChuPhu,
                    Text = "Sắp xếp kết quả (4 tùy chọn)",
                    Bounds = new Rectangle(p, y, wInner, this.Px(20))
                });
                y += this.Px(24);

                var flpSort = new FlowLayoutPanel
                {
                    BackColor = AppTheme.NenTrang,
                    MaximumSize = new Size(wInner, 0),
                    Location = new Point(p, y),
                    WrapContents = true
                };
                void AddSortBtn(KieuSapXepTraCuu kieu, string text)
                {
                    var btn = new PillBoLocButton(text, kieu == KieuSapXepTraCuu.MucKhopGiamDan);
                    btn.Click += (_, _) => { _sortSel = kieu; CapNhatTrangThaiNut(); };
                    _sortBtns.Add((btn, kieu));
                    flpSort.Controls.Add(btn);
                }
                AddSortBtn(KieuSapXepTraCuu.MucKhopGiamDan, "Mức khớp giảm dần");
                AddSortBtn(KieuSapXepTraCuu.PhoBienNhat, "Phổ biến nhất");
                AddSortBtn(KieuSapXepTraCuu.MoiNhat, "Mới nhất");
                AddSortBtn(KieuSapXepTraCuu.TenBenhAZ, "Tên bệnh (A–Z)");
                int hSort = Math.Max(this.Px(38), flpSort.GetPreferredSize(new Size(wInner, 0)).Height + this.Px(2));
                flpSort.Size = new Size(wInner, hSort);
                Controls.Add(flpSort);
                y = flpSort.Bottom + this.Px(6);

                Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuNhoDam,
                    ForeColor = AppTheme.ChuPhu,
                    Text = "Điều kiện lọc bổ sung",
                    Bounds = new Rectangle(p, y, wInner, this.Px(20))
                });
                y += this.Px(24);

                foreach (var chk in new[] { _chkDuVua, _chkCanhBao, _chkKhongKeDon, _chkBsRanh })
                {
                    chk.Font = AppTheme.ChuThuong;
                    chk.ForeColor = AppTheme.Chu;
                    chk.Bounds = new Rectangle(p, y, wInner, this.Px(26));
                    Controls.Add(chk);
                    y += this.Px(28);
                }
                y += this.Px(8);

                _btnDatLai.Text = "Đặt lại";
                _btnDatLai.Kieu = KieuNut.Vien;
                _btnDatLai.BanKinhBo = 8;
                _btnDatLai.Bounds = new Rectangle(p, y, this.Px(116), this.Px(36));
                _btnDatLai.Click += (_, _) => DatLai?.Invoke();

                _btnApDung.Text = "Áp dụng bộ lọc";
                _btnApDung.Kieu = KieuNut.Chinh;
                _btnApDung.BanKinhBo = 8;
                _btnApDung.Bounds = new Rectangle(Width - p - this.Px(168), y, this.Px(168), this.Px(36));
                _btnApDung.Click += (_, _) => ApDung?.Invoke(
                    _nhomSel, _sortSel,
                    _chkDuVua.Checked, _chkCanhBao.Checked,
                    _chkKhongKeDon.Checked, _chkBsRanh.Checked);

                Controls.AddRange(new Control[] { _btnDatLai, _btnApDung });
                Height = _btnApDung.Bottom + this.Px(16);
            }

            public void DongBoTrangThai(string? nhom, KieuSapXepTraCuu sort, bool duVua, bool canhBao, bool khongKeDon, bool bsRanh)
            {
                _nhomSel = nhom;
                _sortSel = sort;
                _chkDuVua.Checked = duVua;
                _chkCanhBao.Checked = canhBao;
                _chkKhongKeDon.Checked = khongKeDon;
                _chkBsRanh.Checked = bsRanh;
                CapNhatTrangThaiNut();
            }

            private void CapNhatTrangThaiNut()
            {
                foreach (var (btn, ma) in _nhomBtns)
                    btn.DatChon(string.Equals(ma, _nhomSel, StringComparison.OrdinalIgnoreCase));
                foreach (var (btn, kieu) in _sortBtns)
                    btn.DatChon(kieu == _sortSel);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    Region?.Dispose();
                }
                base.Dispose(disposing);
            }

            protected override void OnSizeChanged(EventArgs e)
            {
                base.OnSizeChanged(e);
                BoGocHelper.CapNhatRegionBoGoc(this, this.Px(12));
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (Width < 8 || Height < 8) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);
                var rect = new RectangleF(1.0f, 1.0f, Width - 2.5f, Height - 2.5f);
                using var path = AppTheme.DuongBoGoc(rect, this.Px(12));
                using (var b = new SolidBrush(AppTheme.NenTrang)) g.FillPath(b, path);
                using (var p = new Pen(AppTheme.ChinhNhat, 1.5f)) g.DrawPath(p, path);
            }
        }

        private sealed class TheNhomCoQuan : Control
        {
            private readonly NhomCoQuanItem _item;
            private readonly LucideIconKind _icon;
            private readonly Color _mau;
            private readonly Color _bgIcon;
            private bool _dangChon;
            private bool _hover;

            public string Ma => _item.Ma;

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public bool DangChon
            {
                get => _dangChon;
                set { _dangChon = value; Invalidate(); }
            }

            public TheNhomCoQuan(NhomCoQuanItem item, LucideIconKind icon, Color mau, Color bgIcon)
            {
                _item = item;
                _icon = icon;
                _mau = mau;
                _bgIcon = bgIcon;
                Cursor = Cursors.Hand;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (Width < 20 || Height < 20) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.Clear(AppTheme.NenTrang);

                var rect = new RectangleF(0.8f, 0.8f, Width - 2.2f, Height - 2.2f);
                Color nen = _dangChon ? Color.FromArgb(236, 244, 253) : (_hover ? AppTheme.Nen : AppTheme.NenTrang);
                Color vien = _dangChon ? _mau : (_hover ? AppTheme.ChinhSang : Color.FromArgb(203, 213, 225));
                using var path = AppTheme.DuongBoGoc(rect, this.Px(10));
                using (var b = new SolidBrush(nen)) g.FillPath(b, path);
                using (var p = new Pen(vien, _dangChon ? 1.85f : 1.25f)) g.DrawPath(p, path);

                int pad = this.Px(9);
                int dIc = this.Px(32);
                var rIc = new RectangleF(pad, this.Px(14), dIc, dIc);
                using (var bIc = new SolidBrush(_dangChon ? _mau : _bgIcon))
                    g.FillEllipse(bIc, rIc);
                int sz = this.Px(18);
                LucideIcons.Draw(g, _icon, new RectangleF(rIc.X + (dIc - sz) / 2f, rIc.Y + (dIc - sz) / 2f, sz, sz),
                    _dangChon ? Color.White : _mau, 1.95f);

                int xTxt = pad + dIc + this.Px(8);
                int wTxt = Math.Max(40, Width - xTxt - pad);
                var fTitle = TextRenderer.MeasureText(g, _item.Ten, AppTheme.ChuDam, Size.Empty, TextFormatFlags.NoPrefix).Width <= wTxt
                    ? AppTheme.ChuDam
                    : AppTheme.ChuNhoDam;
                TextRenderer.DrawText(g, _item.Ten, fTitle,
                    new Rectangle(xTxt, this.Px(10), wTxt, this.Px(24)),
                    _dangChon ? _mau : AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, _item.MoTaNgan, AppTheme.ChuNho,
                    new Rectangle(xTxt, this.Px(35), wTxt, Height - this.Px(43)),
                    AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class PillBoLocButton : Control
        {
            private bool _chon;
            private bool _hover;

            public PillBoLocButton(string text, bool chon)
            {
                Text = text;
                _chon = chon;
                Font = AppTheme.ChuNhoDam;
                Cursor = Cursors.Hand;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                int w = TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(26);
                Size = new Size(w, this.Px(32));
                Margin = new Padding(0, this.Px(2), this.Px(8), this.Px(6));
            }

            public void DatChon(bool chon)
            {
                if (_chon == chon) return;
                _chon = chon;
                Invalidate();
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (Width < 8 || Height < 8) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                Color nen = _chon ? AppTheme.Chinh : (_hover ? AppTheme.ChipXanh : AppTheme.NenTrang);
                Color vien = _chon ? AppTheme.Chinh : (_hover ? AppTheme.ChinhSang : Color.FromArgb(203, 213, 225));
                var rect = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);
                using var path = AppTheme.DuongBoGoc(rect, this.Px(8));
                using (var b = new SolidBrush(nen)) g.FillPath(b, path);
                using (var p = new Pen(vien, 1.25f)) g.DrawPath(p, path);

                TextRenderer.DrawText(g, Text, Font, ClientRectangle, _chon ? Color.White : AppTheme.Chu,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class ChipDieuKien : Control
        {
            private readonly bool _nguyHiem;
            private readonly bool _mauMint;
            private bool _hover;

            public ChipDieuKien(string text, bool nguyHiem, bool mauMint = false)
            {
                Text = text;
                _nguyHiem = nguyHiem;
                _mauMint = mauMint;
                Font = AppTheme.ChuNhoDam;
                Cursor = Cursors.Hand;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                int w = TextRenderer.MeasureText(text + "  ✕", Font, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(20);
                Size = new Size(w, this.Px(26));
                Margin = new Padding(0, this.Px(2), this.Px(6), this.Px(2));
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (Width < 8 || Height < 8) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                Color nen = _nguyHiem ? Color.FromArgb(254, 226, 226)
                    : (_mauMint ? AppTheme.ChipMint : (_hover ? AppTheme.NenChipHover : AppTheme.ChipXanh));
                Color vien = _nguyHiem ? Color.FromArgb(220, 38, 38)
                    : (_mauMint ? AppTheme.Phu : AppTheme.ChinhNhat);
                Color chu = _nguyHiem ? AppTheme.Loi
                    : (_mauMint ? AppTheme.PhuDam : AppTheme.Chinh);

                var rect = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);
                using var path = AppTheme.DuongBoGoc(rect, this.Px(7));
                using (var b = new SolidBrush(nen)) g.FillPath(b, path);
                using (var p = new Pen(vien, 1.15f)) g.DrawPath(p, path);

                TextRenderer.DrawText(g, Text + "  ✕", Font, ClientRectangle, chu,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class ChipTinh : Control
        {
            private readonly bool _nguyHiem;

            public ChipTinh(string text, bool nguyHiem)
            {
                _nguyHiem = nguyHiem;
                Text = text;
                Font = AppTheme.ChuThuong;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                int w = TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(28);
                Size = new Size(w, this.Px(31));
                Margin = new Padding(0, 0, this.Px(8), this.Px(8));
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (Width < 8 || Height < 8) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                Color nen = _nguyHiem ? Color.FromArgb(254, 226, 226) : AppTheme.ChipXanh;
                Color vien = _nguyHiem ? Color.FromArgb(248, 180, 180) : Color.FromArgb(196, 218, 245);
                Color chu = _nguyHiem ? AppTheme.Loi : AppTheme.Chinh;

                using var path = AppTheme.DuongBoGoc(new RectangleF(0.6f, 0.6f, Width - 1.5f, Height - 1.5f), this.Px(8));
                using (var b = new SolidBrush(nen)) g.FillPath(b, path);
                using (var p = new Pen(vien, 1.1f)) g.DrawPath(p, path);

                TextRenderer.DrawText(g, Text, Font, ClientRectangle, chu,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class TheKetQuaBenh : Panel, HealthClient.UI.INenChoCon
        {
            private readonly KetQuaTraCuuBenh _kq;
            private readonly bool _coTrieuChung;
            private readonly bool _dangLocCanhBao;
            private readonly bool _dangLocBsRanh;
            private readonly bool _dangLocOtc;
            private readonly FlatButton _btnChiTiet = new();
            private readonly ToolTip _tip = new();

            public void VeNenChoCon(Graphics g, Rectangle vung) => g.Clear(AppTheme.NenTrang);

            public event Action? YeuCauXemChiTiet;
            public int ChieuCaoKhuyenNghi => _kq.ThuocKhopTen.Length > 0 ? this.Px(124) : this.Px(104);

            public TheKetQuaBenh(
                KetQuaTraCuuBenh kq,
                bool coTrieuChung,
                bool dangLocCanhBao = false,
                bool dangLocBsRanh = false,
                bool dangLocOtc = false)
            {
                _kq = kq;
                _coTrieuChung = coTrieuChung;
                _dangLocCanhBao = dangLocCanhBao;
                _dangLocBsRanh = dangLocBsRanh;
                _dangLocOtc = dangLocOtc;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                if (coTrieuChung)
                    _tip.SetToolTip(this, kq.ChuThichKhop);

                _btnChiTiet.Text = "Xem chi tiết";
                _btnChiTiet.Kieu = KieuNut.Chinh;
                _btnChiTiet.BanKinhBo = 8;
                _btnChiTiet.Font = AppTheme.ChuNut;
                _btnChiTiet.Click += (_, _) => YeuCauXemChiTiet?.Invoke();
                Controls.Add(_btnChiTiet);

                Resize += (_, _) =>
                {
                    if (Width < 80) return;
                    _btnChiTiet.Size = new Size(this.Px(122), this.Px(36));
                    _btnChiTiet.Location = new Point(Width - this.Px(18) - _btnChiTiet.Width, (Height - _btnChiTiet.Height) / 2);
                };
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) _tip.Dispose();
                base.Dispose(disposing);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (Width < 40 || Height < 40) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.Clear(AppTheme.Nen);

                var rect = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);
                using (var path = AppTheme.DuongBoGoc(rect, this.Px(12)))
                {
                    using (var b = new SolidBrush(AppTheme.NenTrang)) g.FillPath(b, path);
                    using (var p = new Pen(Color.FromArgb(216, 226, 238), 1.3f)) g.DrawPath(p, path);
                }

                int pad = this.Px(18);
                bool hienBadgeTyLeNguyCo = !_coTrieuChung && _dangLocCanhBao && _kq.SoTrieuChungNguyCo > 0;
                bool hienBadgeBsRanh = !_coTrieuChung && !hienBadgeTyLeNguyCo && _dangLocBsRanh && _kq.CoBacSiTuVanRanh;
                bool hienBadgeOtc = !_coTrieuChung && !hienBadgeTyLeNguyCo && !hienBadgeBsRanh && _dangLocOtc && _kq.CoThuocKhongKeDon;
                bool coBadgePhai = _coTrieuChung || hienBadgeTyLeNguyCo || hienBadgeBsRanh || hienBadgeOtc;
                string badgeTxt = _coTrieuChung
                    ? _kq.NhanKhopHienThi
                    : (hienBadgeTyLeNguyCo
                        ? $"Mức {_kq.MucNguyHiemBenhMax} · {_kq.SoTrieuChungNguyCo}/{_kq.TongTrieuChungBenh} TC nguy cơ"
                        : (hienBadgeBsRanh ? "● BS tư vấn đang rảnh" : "Có thuốc không kê đơn (OTC)"));
                int wBadge = coBadgePhai
                    ? Math.Max(this.Px(148), TextRenderer.MeasureText(g, badgeTxt, AppTheme.ChuNhoDam, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(24))
                    : 0;
                int xBadge = _btnChiTiet.Left - this.Px(14) - wBadge;
                int yBadge = (Height - this.Px(28)) / 2;

                if (coBadgePhai)
                {
                    Color nenB, chuB;
                    if (_coTrieuChung)
                    {
                        nenB = _kq.NhanMucDu == "Đủ" ? Color.FromArgb(220, 252, 231)
                            : (_kq.NhanMucDu == "Vừa" ? Color.FromArgb(254, 243, 199) : Color.FromArgb(241, 245, 249));
                        chuB = _kq.NhanMucDu == "Đủ" ? Color.FromArgb(21, 128, 61)
                            : (_kq.NhanMucDu == "Vừa" ? Color.FromArgb(180, 83, 9) : Color.FromArgb(71, 85, 105));
                    }
                    else if (hienBadgeTyLeNguyCo)
                    {
                        bool laM2 = _kq.MucNguyHiemBenhMax >= 2;
                        nenB = laM2 ? Color.FromArgb(254, 226, 226) : Color.FromArgb(255, 237, 213);
                        chuB = laM2 ? AppTheme.Loi : Color.FromArgb(194, 65, 12);
                    }
                    else if (hienBadgeBsRanh)
                    {
                        nenB = Color.FromArgb(220, 252, 231);
                        chuB = Color.FromArgb(21, 128, 61);
                    }
                    else
                    {
                        nenB = AppTheme.ChipXanh;
                        chuB = AppTheme.Chinh;
                    }
                    var rBadge = new RectangleF(xBadge, yBadge, wBadge, this.Px(28));
                    using var pB = AppTheme.DuongBoGoc(rBadge, this.Px(6));
                    using (var bB = new SolidBrush(nenB)) g.FillPath(bB, pB);
                    TextRenderer.DrawText(g, badgeTxt, AppTheme.ChuNhoDam,
                        Rectangle.Round(rBadge), chuB, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }

                int wText = Math.Max(140, (coBadgePhai ? xBadge : _btnChiTiet.Left) - pad - this.Px(14));
                string title = $"{_kq.Benh.TenBenh} (gợi ý tham khảo)";
                int mucCanhBaoHienThi = _coTrieuChung ? _kq.MucNguyHiemMax : (_dangLocCanhBao ? _kq.MucNguyHiemBenhMax : 0);
                if (mucCanhBaoHienThi > 0)
                {
                    bool laMuc2 = mucCanhBaoHienThi >= 2;
                    string warnTxt = _coTrieuChung
                        ? (laMuc2 ? "⚠ Nguy hiểm cao (Mức 2)" : "⚠ Có triệu chứng cần lưu ý")
                        : (laMuc2 ? "⚠ Nguy hiểm cao (Mức 2)" : "⚠ Tiềm ẩn nguy cơ (Mức 1)");
                    int wWarn = TextRenderer.MeasureText(g, warnTxt, AppTheme.ChuNhoDam, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(16);
                    int wTitleMeasured = TextRenderer.MeasureText(g, title, AppTheme.ChuTieuDeThe, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(10);
                    int wTitleBox = Math.Min(wTitleMeasured, Math.Max(this.Px(140), wText - wWarn - this.Px(8)));
                    TextRenderer.DrawText(g, title, AppTheme.ChuTieuDeThe,
                        new Rectangle(pad, this.Px(12), wTitleBox, this.Px(26)),
                        AppTheme.TieuDeMau, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                    int xWarn = pad + wTitleBox + this.Px(8);
                    if (xWarn + wWarn <= pad + wText)
                    {
                        var rWarn = new RectangleF(xWarn, this.Px(14), wWarn, this.Px(22));
                        using var pW = AppTheme.DuongBoGoc(rWarn, this.Px(5));
                        Color wBg = laMuc2 ? Color.FromArgb(254, 226, 226) : Color.FromArgb(255, 237, 213);
                        Color wBd = laMuc2 ? Color.FromArgb(220, 38, 38) : Color.FromArgb(234, 88, 12);
                        Color wFg = laMuc2 ? AppTheme.Loi : Color.FromArgb(194, 65, 12);
                        using (var bW = new SolidBrush(wBg)) g.FillPath(bW, pW);
                        using (var penW = new Pen(wBd, 1f)) g.DrawPath(penW, pW);
                        TextRenderer.DrawText(g, warnTxt, AppTheme.ChuNhoDam,
                            Rectangle.Round(rWarn), wFg,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    }
                }
                else
                {
                    TextRenderer.DrawText(g, title, AppTheme.ChuTieuDeThe,
                        new Rectangle(pad, this.Px(12), wText, this.Px(26)),
                        AppTheme.TieuDeMau, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }

                string sub = $"{_kq.Benh.TenNhom} · {_kq.Benh.MucDoPhoBien} · Chuyên khoa: {_kq.Benh.ChuyenKhoa}";
                TextRenderer.DrawText(g, sub, AppTheme.ChuNhoDam,
                    new Rectangle(pad, this.Px(40), wText, this.Px(20)),
                    AppTheme.Chinh, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, _kq.Benh.TongQuan, AppTheme.ChuThuong,
                    new Rectangle(pad, this.Px(63), wText, this.Px(24)),
                    AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                if (_kq.ThuocKhopTen.Length > 0)
                {
                    TextRenderer.DrawText(g, $"Thuốc liên quan khớp: {string.Join(", ", _kq.ThuocKhopTen)}", AppTheme.ChuNhoDam,
                        new Rectangle(pad, this.Px(90), wText, this.Px(22)),
                        AppTheme.PhuDam, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
        }

        // Banner nhac Khao sat nhanh gon gang o Man 6 (gach chan chu "Khao sat nhanh" bam vao chuyen muc, co nut X tat)
        private sealed class ThanhGoiYKhaoSatMan6 : Control
        {
            private const string TruocLink = "Tra cứu ngay lập tức, hoặc mở ";
            private const string ChuLink = "Khảo sát nhanh";
            private const string SauLink = " (1–2 phút) để gợi ý sát hơn & gửi sẵn cho bác sĩ.";

            private Rectangle _rLink;
            private Rectangle _rClose;
            private bool _hoverLink;
            private bool _hoverClose;

            public event Action? MoKhaoSat;
            public event Action? DaTat;

            public ThanhGoiYKhaoSatMan6()
            {
                BackColor = AppTheme.Nen;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            private void CapNhatVungTuongTac(Graphics g)
            {
                int szIc = this.Px(18);
                int xStart = this.Px(14) + szIc + this.Px(10);
                int szClose = this.Px(26);
                _rClose = new Rectangle(Width - this.Px(10) - szClose, (Height - szClose) / 2, szClose, szClose);

                using var fLink = new Font(AppTheme.ChuDam.FontFamily, AppTheme.ChuDam.Size, FontStyle.Bold | FontStyle.Underline);
                int w1 = TextRenderer.MeasureText(g, TruocLink, AppTheme.ChuThuong, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
                int wLink = TextRenderer.MeasureText(g, ChuLink, fLink, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
                _rLink = new Rectangle(xStart + w1 - this.Px(2), this.Px(4), wLink + this.Px(4), Height - this.Px(8));
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                bool hl = _rLink.Contains(e.Location);
                bool hc = _rClose.Contains(e.Location);
                Cursor = (hl || hc) ? Cursors.Hand : Cursors.Default;
                if (hl != _hoverLink || hc != _hoverClose)
                {
                    _hoverLink = hl;
                    _hoverClose = hc;
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                Cursor = Cursors.Default;
                if (_hoverLink || _hoverClose)
                {
                    _hoverLink = false;
                    _hoverClose = false;
                    Invalidate();
                }
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                if (e.Button != MouseButtons.Left) return;
                if (_rClose.Contains(e.Location)) DaTat?.Invoke();
                else if (_rLink.Contains(e.Location)) MoKhaoSat?.Invoke();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (Width < 40 || Height < 16) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.Clear(AppTheme.Nen);

                Color nen = Color.FromArgb(240, 253, 250);
                Color vien = Color.FromArgb(153, 246, 228);
                var rect = new RectangleF(1.0f, 1.0f, Width - 2.6f, Height - 2.6f);
                using (var path = AppTheme.DuongBoGoc(rect, this.Px(9)))
                {
                    using (var b = new SolidBrush(nen)) g.FillPath(b, path);
                    using (var p = new Pen(vien, 1.25f)) g.DrawPath(p, path);
                }

                CapNhatVungTuongTac(g);

                int szIc = this.Px(18);
                LucideIcons.Draw(g, LucideIconKind.ClipboardList,
                    new RectangleF(this.Px(14), (Height - szIc) / 2f, szIc, szIc), AppTheme.Phu, 2.0f);

                int x = this.Px(14) + szIc + this.Px(10);
                const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                                              TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

                int w1 = TextRenderer.MeasureText(g, TruocLink, AppTheme.ChuThuong, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
                TextRenderer.DrawText(g, TruocLink, AppTheme.ChuThuong,
                    new Rectangle(x, 0, w1 + this.Px(4), Height), AppTheme.ChuPhu, flags);
                x += w1;

                using (var fLink = new Font(AppTheme.ChuDam.FontFamily, AppTheme.ChuDam.Size, FontStyle.Bold | FontStyle.Underline))
                {
                    int w2 = TextRenderer.MeasureText(g, ChuLink, fLink, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
                    Color mauLink = _hoverLink ? AppTheme.Phu : AppTheme.PhuDam;
                    TextRenderer.DrawText(g, ChuLink, fLink,
                        new Rectangle(x, 0, w2 + this.Px(4), Height), mauLink, flags);
                    x += w2;
                }

                int w3 = Math.Max(20, _rClose.Left - x - this.Px(6));
                TextRenderer.DrawText(g, SauLink, AppTheme.ChuThuong,
                    new Rectangle(x, 0, w3, Height), AppTheme.ChuPhu,
                    flags | TextFormatFlags.EndEllipsis);

                if (_hoverClose)
                {
                    using var bClose = new SolidBrush(Color.FromArgb(204, 251, 241));
                    g.FillEllipse(bClose, _rClose);
                }
                int szX = this.Px(13);
                LucideIcons.Draw(g, LucideIconKind.Close,
                    new RectangleF(_rClose.X + (_rClose.Width - szX) / 2f, _rClose.Y + (_rClose.Height - szX) / 2f, szX, szX),
                    _hoverClose ? AppTheme.TieuDeMau : AppTheme.ChuPhu, 1.95f);
            }
        }
    }
}
