using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using HealthClient.Network;
using HealthClient.Services;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Chuc nang: Goc suc khoe (dien dan tin tuc & kien thuc suc khoe).
    /// - User: xem bang tin cac bai da dang, tim kiem, loc chu de, luot carousel da anh (< >), doc chi tiet & phong to anh.
    /// - Bac si (ContentAdmin): co them nut "Tao bai viet", tab "Dang hen gio" cho bai cua minh, Sua/Xoa/Dang ngay tren bai cua minh; ten tac gia an danh "Co van y khoa #01...".
    /// - Quan tri vien (SystemAdmin): toan quyen Tao / Sua / Xoa / Dang ngay tren moi bai viet; ten tac gia "Ban bien tap Y te".
    /// </summary>
    internal sealed class TrangGocSucKhoe : UserControl, ITrang, ICoOverlay
    {
        private readonly FrmVo _shell;
        private readonly KhungChucNangTrai _khung;
        private readonly Panel _vungNoiDung;

        private readonly KhungCuonMuot _cuon = new();
        private readonly PanelMuot _noiDungCuon = new();

        // Che do 1: Bang tin (Feed)
        private readonly Label _lblTieuDe = new();
        private readonly Label _lblMoTa = new();
        private readonly FlatButton _btnDangBai = new();
        private readonly TabSwitch _tabsQuanLy = new("Đã đăng", "Đang hẹn giờ");
        private readonly OChonTimKiem _oTim = new();
        private readonly FlatButton _btnLamMoi = new();
        private readonly FlowLayoutPanel _flpChuDe = new();
        private readonly List<ChipChuDe> _chipsChuDe = new();

        private readonly Panel _bannerBaiMoi = new();
        private readonly Label _lblBannerBaiMoi = new();
        private readonly FlatButton _btnXemBaiMoi = new();
        private readonly FlatButton _btnDongBanner = new();
        private HealthCornerArticle? _baiMoiTrongBanner;

        private readonly Panel _pnlFeedCards = new();

        // Che do 2: Doc chi tiet bai viet
        private readonly Panel _pnlDocContainer = new();
        private readonly FlatButton _btnQuayLaiFeed = new();
        private readonly FlatButton _btnDocDangNgay = new();
        private readonly FlatButton _btnDocSua = new();
        private readonly FlatButton _btnDocXoa = new();
        private readonly TheBoGocPanel _cardDocChiTiet = new();
        private HealthCornerArticle? _baiDangDoc;

        private int _tabQuanLyHienTai; // 0 = Da dang, 1 = Dang hen gio
        private string _chuDeDangLoc = "Tất cả";
        private bool _dangBoTri;
        private readonly bool _moSoanBaiNgay;
        private readonly System.Windows.Forms.Timer _timerHenGio = new() { Interval = 10_000 };

        private static readonly Font FontTieuDeBai = new("Segoe UI", 12.5F, FontStyle.Bold);
        private static readonly Font FontTieuDeDocLon = new("Segoe UI", 16.5F, FontStyle.Bold);
        private static readonly Font FontTacGia = new("Segoe UI", 9.75F, FontStyle.Bold);
        private static readonly Font FontTagNho = new("Segoe UI", 8.25F, FontStyle.Bold);
        private static readonly Font FontXemThem = new("Segoe UI", 10.5F, FontStyle.Bold | FontStyle.Underline);

        public IButtonControl? NutMacDinh => null;
        public FormField? OBatDau => null;

        private bool CoQuyenTaoBai => _shell.LaSystemAdmin || _shell.LaContentAdmin;

        private bool CoQuyenQuanLyBai(HealthCornerArticle bai) =>
            _shell.LaSystemAdmin ||
            (_shell.LaContentAdmin &&
             !string.IsNullOrWhiteSpace(_shell.TenDangNhapHienTai) &&
             string.Equals(bai.AuthorUsername, _shell.TenDangNhapHienTai, StringComparison.OrdinalIgnoreCase));

        public TrangGocSucKhoe(FrmVo shell, long? articleIdMacDinh = null, bool moSoanBaiNgay = false)
        {
            _shell = shell;
            _moSoanBaiNgay = moSoanBaiNgay;

            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            if (articleIdMacDinh.HasValue)
            {
                var found = _shell.KhoGocSucKhoe.LayTatCa().FirstOrDefault(x => x.ArticleId == articleIdMacDinh.Value);
                if (found != null && (found.Status == HealthCornerStatus.Published || CoQuyenQuanLyBai(found)))
                    _baiDangDoc = found;
            }

            _khung = new KhungChucNangTrai(_shell, MucMenuTrai.GocSucKhoe);
            _vungNoiDung = _khung.NoiDung;

            TaoGiaoDien();
            Controls.Add(_khung);

            _shell.KhoGocSucKhoe.ThayDoi += OnKhoThayDoi;
            _shell.KhoGocSucKhoe.BaiVietBiGo += OnBaiVietBiGo;
            _vungNoiDung.Resize += (_, _) => BoTri();
            _cuon.Resize += (_, _) => BoTri();

            DungChipsChuDe();
            if (_baiDangDoc != null)
                DungGiaoDienDocChiTiet(_baiDangDoc);
            else
                DungDanhSachBaiViet();
            BoTri();

            if (_moSoanBaiNgay && CoQuyenTaoBai)
            {
                HandleCreated += (_, _) => BeginInvoke(() =>
                {
                    if (!IsDisposed)
                        _ = MoHopThoaiSoanBai(null);
                });
            }

            _timerHenGio.Tick += (_, _) =>
            {
                if (!IsDisposed && !_shell.CheDoCapture &&
                    HealthClient.Network.TcpClientHelper.Shared.DangNoi &&
                    _shell.KhoGocSucKhoe.CoBaiHenGioDenHan)
                {
                    _ = _shell.SupportAdminService.DongBoGocSucKhoeAsync(_shell.KhoGocSucKhoe);
                }
            };
            _timerHenGio.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timerHenGio.Stop();
                _timerHenGio.Dispose();
                _shell.KhoGocSucKhoe.ThayDoi -= OnKhoThayDoi;
                _shell.KhoGocSucKhoe.BaiVietBiGo -= OnBaiVietBiGo;
            }
            base.Dispose(disposing);
        }

        public IEnumerable<Control> OverlayHienThi() => _khung.OverlayHienThi();

        /// <summary>
        /// Ham cho san de ghep luong socket sau nay: nap toan bo danh sach bai viet len feed.
        /// </summary>
        public void NapDanhSachBaiViet(IEnumerable<HealthCornerArticle> danhSach)
        {
            _shell.KhoGocSucKhoe.NapToanBo(danhSach);
        }

        /// <summary>
        /// Ham cho san de ghep luong socket sau nay: chen 1 bai moi len dau feed va hien banner thong bao nhe.
        /// </summary>
        public void ChenBaiVietMoiLenDau(HealthCornerArticle baiMoi, bool hienThongBaoMoi = true)
        {
            _shell.KhoGocSucKhoe.ChenLenDau(baiMoi);
            if (hienThongBaoMoi && baiMoi.Status == HealthCornerStatus.Published)
            {
                _baiMoiTrongBanner = baiMoi;
                _lblBannerBaiMoi.Text = $"Bài viết mới: {baiMoi.Title}";
                _bannerBaiMoi.Visible = true;
                BoTri();
            }
        }

        private void OnKhoThayDoi()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(OnKhoThayDoi));
                return;
            }
            if (_baiDangDoc != null)
            {
                var updated = _shell.KhoGocSucKhoe.LayTatCa().FirstOrDefault(x => x.ArticleId == _baiDangDoc.ArticleId);
                _baiDangDoc = updated;
            }
            DungChipsChuDe();
            if (_baiDangDoc != null)
                DungGiaoDienDocChiTiet(_baiDangDoc);
            else
                DungDanhSachBaiViet();
            BoTri();
        }

        private void OnBaiVietBiGo(long articleId, string title)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action<long, string>(OnBaiVietBiGo), articleId, title);
                return;
            }
            if (_baiMoiTrongBanner != null && _baiMoiTrongBanner.ArticleId == articleId)
            {
                _baiMoiTrongBanner = null;
                _bannerBaiMoi.Visible = false;
            }
            if (_baiDangDoc != null && _baiDangDoc.ArticleId == articleId)
            {
                _baiDangDoc = null;
                _cuon.AutoScrollPosition = Point.Empty;
                DungChipsChuDe();
                DungDanhSachBaiViet();
                BoTri();
                string tenBai = string.IsNullOrWhiteSpace(title) ? "Bài viết này" : $"Bài viết \"{title}\"";
                HopThoaiThongBao.HienCanhBao(
                    FindForm(),
                    "Bài viết đã bị gỡ",
                    $"{tenBai} đã bị quản trị viên gỡ bỏ khỏi Góc sức khỏe.");
            }
        }

        private void TaoGiaoDien()
        {
            _cuon.Dock = DockStyle.Fill;
            _cuon.BackColor = AppTheme.Nen;
            _noiDungCuon.BackColor = AppTheme.Nen;
            _cuon.Controls.Add(_noiDungCuon);
            _vungNoiDung.Controls.Add(_cuon);

            // ---- Header Feed ----
            _lblTieuDe.AutoSize = false;
            _lblTieuDe.UseMnemonic = false;
            _lblTieuDe.Text = "Góc sức khỏe";
            _lblTieuDe.Font = AppTheme.ChuTieuDeMan;
            _lblTieuDe.ForeColor = AppTheme.TieuDeMau;

            _lblMoTa.AutoSize = false;
            _lblMoTa.UseMnemonic = false;
            _lblMoTa.Text = "Cập nhật kiến thức y khoa, phòng bệnh, lịch sử ngành y và tin sức khỏe mỗi ngày.";
            _lblMoTa.Font = AppTheme.ChuThuong;
            _lblMoTa.ForeColor = AppTheme.ChuPhu;

            _btnDangBai.Text = "Tạo bài viết";
            _btnDangBai.Kieu = KieuNut.Chinh;
            _btnDangBai.BanKinhBo = 8;
            _btnDangBai.LucideIcon = LucideIconKind.Plus;
            _btnDangBai.Font = AppTheme.ChuNut;
            _btnDangBai.Visible = CoQuyenTaoBai;
            _btnDangBai.Click += (_, _) => _ = MoHopThoaiSoanBai(null);

            _tabsQuanLy.CanGiuaTheoChu = false;
            _tabsQuanLy.VeDuongKeDay = true;
            _tabsQuanLy.DatChiSoKhongTruot(0);
            _tabsQuanLy.Visible = CoQuyenTaoBai;
            _tabsQuanLy.DuocChon += idx =>
            {
                if (_tabQuanLyHienTai == idx) return;
                _tabQuanLyHienTai = idx;
                _cuon.HuyCuonMuot();
                _cuon.AutoScrollPosition = Point.Empty;
                HieuUngChuyen.KhoaVe(_pnlFeedCards, () =>
                {
                    DungDanhSachBaiViet();
                    BoTri();
                });
            };

            _oTim.PlaceholderText = "Tìm theo tiêu đề, nội dung hoặc nguồn tham khảo...";
            _oTim.BanKinhBo = 8;
            _oTim.TextChanged += (_, _) =>
            {
                DungDanhSachBaiViet();
                BoTri();
            };

            _btnLamMoi.Text = "Làm mới";
            _btnLamMoi.Kieu = KieuNut.Vien;
            _btnLamMoi.BanKinhBo = 8;
            _btnLamMoi.Font = AppTheme.ChuNhoDam;
            _btnLamMoi.Click += (_, _) =>
            {
                _oTim.Text = string.Empty;
                _chuDeDangLoc = "Tất cả";
                DungChipsChuDe();
                DungDanhSachBaiViet();
                BoTri();
            };

            _flpChuDe.BackColor = AppTheme.Nen;
            _flpChuDe.WrapContents = true;
            _flpChuDe.Margin = Padding.Empty;
            _flpChuDe.Padding = Padding.Empty;

            // Banner thong bao bai moi (cho san socket push)
            _bannerBaiMoi.BackColor = AppTheme.ChipMint;
            _bannerBaiMoi.Visible = false;
            _bannerBaiMoi.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(0.8f, 0.8f, _bannerBaiMoi.Width - 2f, _bannerBaiMoi.Height - 2f);
                using var p = AppTheme.DuongBoGoc(r, this.Px(10));
                using (var b = new SolidBrush(Color.FromArgb(240, 253, 250))) g.FillPath(b, p);
                using (var pen = new Pen(Color.FromArgb(45, 212, 191), 1.25f)) g.DrawPath(pen, p);
            };
            _lblBannerBaiMoi.AutoSize = false;
            _lblBannerBaiMoi.AutoEllipsis = true;
            _lblBannerBaiMoi.UseMnemonic = false;
            _lblBannerBaiMoi.Font = AppTheme.ChuNhoDam;
            _lblBannerBaiMoi.ForeColor = Color.FromArgb(15, 118, 110);
            _lblBannerBaiMoi.BackColor = Color.FromArgb(240, 253, 250);
            _lblBannerBaiMoi.TextAlign = ContentAlignment.MiddleLeft;

            _btnXemBaiMoi.Text = "Đọc ngay →";
            _btnXemBaiMoi.Kieu = KieuNut.Chinh;
            _btnXemBaiMoi.MauNenTuyChinh = Color.FromArgb(15, 118, 110);
            _btnXemBaiMoi.MauNenHoverTuyChinh = Color.FromArgb(17, 94, 89);
            _btnXemBaiMoi.BanKinhBo = 6;
            _btnXemBaiMoi.Font = AppTheme.ChuNhoDam;
            _btnXemBaiMoi.Click += (_, _) =>
            {
                if (_baiMoiTrongBanner == null) return;
                if (_shell.KhoGocSucKhoe.DaBiGo(_baiMoiTrongBanner.ArticleId))
                {
                    _bannerBaiMoi.Visible = false;
                    _baiMoiTrongBanner = null;
                    BoTri();
                    HopThoaiThongBao.HienCanhBao(
                        FindForm(),
                        "Bài viết đã bị gỡ",
                        "Bài viết này đã bị quản trị viên gỡ bỏ khỏi Góc sức khỏe.");
                    return;
                }
                _bannerBaiMoi.Visible = false;
                MoChiTietBaiViet(_baiMoiTrongBanner);
            };

            _btnDongBanner.Text = "Ẩn";
            _btnDongBanner.Kieu = KieuNut.Vien;
            _btnDongBanner.BanKinhBo = 6;
            _btnDongBanner.Font = AppTheme.ChuNhoDam;
            _btnDongBanner.Click += (_, _) =>
            {
                _bannerBaiMoi.Visible = false;
                BoTri();
            };
            _bannerBaiMoi.Controls.AddRange(new Control[] { _lblBannerBaiMoi, _btnXemBaiMoi, _btnDongBanner });

            _pnlFeedCards.BackColor = AppTheme.Nen;

            // ---- Doc chi tiet Container ----
            _pnlDocContainer.BackColor = AppTheme.Nen;
            _pnlDocContainer.Visible = false;

            _btnQuayLaiFeed.Text = "← Quay lại Góc sức khỏe";
            _btnQuayLaiFeed.Kieu = KieuNut.Vien;
            _btnQuayLaiFeed.BanKinhBo = 8;
            _btnQuayLaiFeed.Font = AppTheme.ChuNut;
            _btnQuayLaiFeed.Click += (_, _) =>
            {
                _baiDangDoc = null;
                _cuon.AutoScrollPosition = Point.Empty;
                DungDanhSachBaiViet();
                BoTri();
            };

            _btnDocDangNgay.Text = "Đăng ngay";
            _btnDocDangNgay.Kieu = KieuNut.Chinh;
            _btnDocDangNgay.MauNenTuyChinh = Color.FromArgb(15, 118, 110);
            _btnDocDangNgay.MauNenHoverTuyChinh = Color.FromArgb(17, 94, 89);
            _btnDocDangNgay.BanKinhBo = 8;
            _btnDocDangNgay.Font = AppTheme.ChuNhoDam;
            _btnDocDangNgay.Click += (_, _) =>
            {
                if (_baiDangDoc != null) _ = XuLyDangNgay(_baiDangDoc);
            };

            _btnDocSua.Text = "Sửa";
            _btnDocSua.Kieu = KieuNut.Vien;
            _btnDocSua.BanKinhBo = 8;
            _btnDocSua.Font = AppTheme.ChuNhoDam;
            _btnDocSua.Click += (_, _) =>
            {
                if (_baiDangDoc != null) _ = MoHopThoaiSoanBai(_baiDangDoc);
            };

            _btnDocXoa.Text = "Xóa";
            _btnDocXoa.Kieu = KieuNut.DoSang;
            _btnDocXoa.BanKinhBo = 8;
            _btnDocXoa.LucideIcon = LucideIconKind.Trash2;
            _btnDocXoa.Font = AppTheme.ChuNhoDam;
            _btnDocXoa.Click += (_, _) =>
            {
                if (_baiDangDoc != null) _ = XuLyXoaBai(_baiDangDoc);
            };

            _cardDocChiTiet.BackColor = AppTheme.NenTrang;
            _cardDocChiTiet.BanKinh = 12;

            _pnlDocContainer.Controls.AddRange(new Control[]
            {
                _btnQuayLaiFeed, _btnDocDangNgay, _btnDocSua, _btnDocXoa, _cardDocChiTiet
            });

            _noiDungCuon.Controls.AddRange(new Control[]
            {
                _lblTieuDe, _lblMoTa, _btnDangBai, _tabsQuanLy,
                _oTim, _btnLamMoi, _flpChuDe, _bannerBaiMoi, _pnlFeedCards,
                _pnlDocContainer
            });
        }

        private void DungChipsChuDe()
        {
            var chuDes = new List<string> { "Tất cả" };
            chuDes.AddRange(_shell.KhoGocSucKhoe.LayTatCaChuDe());
            if (!chuDes.Any(x => string.Equals(x, _chuDeDangLoc, StringComparison.OrdinalIgnoreCase)))
                _chuDeDangLoc = "Tất cả";

            _flpChuDe.SuspendLayout();
            try
            {
                foreach (var old in _chipsChuDe)
                {
                    _flpChuDe.Controls.Remove(old);
                    old.Dispose();
                }
                _chipsChuDe.Clear();

                foreach (string cd in chuDes)
                {
                    string cdCopy = cd;
                    var chip = new ChipChuDe(cdCopy, string.Equals(cdCopy, _chuDeDangLoc, StringComparison.OrdinalIgnoreCase));
                    chip.Margin = new Padding(0, 0, this.Px(8), this.Px(8));
                    chip.Size = new Size(chip.DoRongLyTuong(), this.Px(30));
                    chip.Click += (_, _) =>
                    {
                        _chuDeDangLoc = cdCopy;
                        foreach (var c in _chipsChuDe)
                            c.DangChon = string.Equals(c.Text, _chuDeDangLoc, StringComparison.OrdinalIgnoreCase);
                        _cuon.AutoScrollPosition = Point.Empty;
                        DungDanhSachBaiViet();
                        BoTri();
                    };
                    _chipsChuDe.Add(chip);
                    _flpChuDe.Controls.Add(chip);
                }
            }
            finally
            {
                _flpChuDe.ResumeLayout(true);
            }
        }

        private List<HealthCornerArticle> LayDanhSachDaLoc()
        {
            var status = (CoQuyenTaoBai && _tabQuanLyHienTai == 1)
                ? HealthCornerStatus.Scheduled
                : HealthCornerStatus.Published;

            IEnumerable<HealthCornerArticle> q = _shell.KhoGocSucKhoe.LayTheoTrangThaiVaQuyen(
                status,
                _shell.LaSystemAdmin,
                _shell.TenDangNhapHienTai);

            if (!string.Equals(_chuDeDangLoc, "Tất cả", StringComparison.OrdinalIgnoreCase))
                q = q.Where(x => string.Equals(x.Category, _chuDeDangLoc, StringComparison.OrdinalIgnoreCase));

            string kw = (_oTim.Text ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(kw))
            {
                q = q.Where(x =>
                    x.Title.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    x.Summary.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    x.Content.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    x.Source.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    x.AuthorName.Contains(kw, StringComparison.OrdinalIgnoreCase));
            }
            return q.ToList();
        }

        private void DungDanhSachBaiViet()
        {
            _pnlFeedCards.SuspendLayout();
            try
            {
                foreach (Control old in _pnlFeedCards.Controls) old.Dispose();
                _pnlFeedCards.Controls.Clear();

                var ds = LayDanhSachDaLoc();
                var dsBiGo = (CoQuyenTaoBai && _tabQuanLyHienTai == 1)
                    ? new List<HealthCornerArticle>()
                    : _shell.KhoGocSucKhoe.LayBaiDaBiGoTrongPhien()
                        .Where(x => !ds.Any(a => a.ArticleId == x.ArticleId))
                        .ToList();

                if (ds.Count == 0 && dsBiGo.Count == 0)
                {
                    bool laTabHenGio = CoQuyenTaoBai && _tabQuanLyHienTai == 1;
                    var empty = new TheBoGocPanel { BackColor = AppTheme.NenTrang, BanKinh = 12, Tag = "EMPTY_FEED" };
                    empty.Paint += (_, e) =>
                    {
                        string title = "Chưa có bài viết phù hợp";
                        string sub = laTabHenGio
                            ? (_shell.LaSystemAdmin
                                ? "Không có bài viết nào đang chờ hẹn giờ theo bộ lọc hiện tại."
                                : "Bạn chưa có bài viết nào đang hẹn giờ đăng theo bộ lọc hiện tại.")
                            : "Thử xóa từ khóa tìm kiếm hoặc chọn lại thẻ \"Tất cả\" để xem toàn bộ bài viết.";
                        TextRenderer.DrawText(e.Graphics, title, AppTheme.ChuMuc,
                            new Rectangle(this.Px(20), this.Px(46), Math.Max(120, empty.Width - this.Px(40)), this.Px(28)),
                            AppTheme.TieuDeMau, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                        TextRenderer.DrawText(e.Graphics, sub, AppTheme.ChuThuong,
                            new Rectangle(this.Px(36), this.Px(82), Math.Max(140, empty.Width - this.Px(72)), this.Px(44)),
                            AppTheme.ChuPhu, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    };
                    _pnlFeedCards.Controls.Add(empty);
                }
                else
                {
                    foreach (var bai in ds)
                    {
                        var cur = bai;
                        bool coQuyen = CoQuyenQuanLyBai(cur);
                        var card = new TheBaiVietGocSucKhoe(
                            cur,
                            coQuyen,
                            onDoc: () => MoChiTietBaiViet(cur),
                            onSua: () => _ = MoHopThoaiSoanBai(cur),
                            onXoa: () => _ = XuLyXoaBai(cur),
                            onDangNgay: () => _ = XuLyDangNgay(cur));
                        _pnlFeedCards.Controls.Add(card);
                    }
                    foreach (var baiGo in dsBiGo)
                    {
                        var curGo = baiGo;
                        bool daKhoa = _shell.KhoGocSucKhoe.DaKhoaThongBaoGo(curGo.ArticleId);
                        TheBaiVietGocSucKhoe? cardRef = null;
                        cardRef = new TheBaiVietGocSucKhoe(
                            curGo,
                            coQuyenSuaXoa: false,
                            onDoc: () =>
                            {
                                if (_shell.KhoGocSucKhoe.DaKhoaThongBaoGo(curGo.ArticleId))
                                    return;
                                _shell.KhoGocSucKhoe.DanhDauDaKhoaThongBaoGo(curGo.ArticleId);
                                cardRef?.KhoaSauCanhBao();
                                HopThoaiThongBao.HienCanhBao(
                                    FindForm(),
                                    "Bài viết đã bị gỡ",
                                    "Bài viết này đã bị quản trị viên gỡ bỏ khỏi Góc sức khỏe và không thể truy cập.");
                            },
                            onSua: () => { },
                            onXoa: () => { },
                            onDangNgay: () => { },
                            daBiGo: true,
                            daKhoaClick: daKhoa);
                        _pnlFeedCards.Controls.Add(cardRef);
                    }
                }
            }
            finally
            {
                _pnlFeedCards.ResumeLayout(false);
            }
        }

        private void MoChiTietBaiViet(HealthCornerArticle bai)
        {
            if (_shell.KhoGocSucKhoe.DaBiGo(bai.ArticleId) ||
                !_shell.KhoGocSucKhoe.LayTatCa().Any(x => x.ArticleId == bai.ArticleId))
            {
                _shell.KhoGocSucKhoe.DanhDauDaKhoaThongBaoGo(bai.ArticleId);
                HopThoaiThongBao.HienCanhBao(
                    FindForm(),
                    "Bài viết đã bị gỡ",
                    "Bài viết này đã bị quản trị viên gỡ bỏ khỏi Góc sức khỏe và không thể truy cập.");
                DungDanhSachBaiViet();
                BoTri();
                return;
            }
            _baiDangDoc = bai;
            _cuon.AutoScrollPosition = Point.Empty;
            DungGiaoDienDocChiTiet(bai);
            BoTri();
        }

        private void DungGiaoDienDocChiTiet(HealthCornerArticle bai)
        {
            bool coQuyen = CoQuyenQuanLyBai(bai);
            _btnDocDangNgay.Visible = coQuyen && bai.Status == HealthCornerStatus.Scheduled;
            _btnDocSua.Visible = coQuyen;
            _btnDocXoa.Visible = coQuyen;

            _cardDocChiTiet.SuspendLayout();
            try
            {
                foreach (Control old in _cardDocChiTiet.Controls) old.Dispose();
                _cardDocChiTiet.Controls.Clear();

                int pad = this.Px(26);
                int wCard = Math.Max(this.Px(520), _pnlDocContainer.Width > 0 ? _pnlDocContainer.Width : this.Px(820));
                int wIn = wCard - pad * 2;
                int y = this.Px(22);

                // Row 1: Category badge + Scheduled badge
                var badges = new FlowLayoutPanel
                {
                    BackColor = AppTheme.NenTrang,
                    WrapContents = true,
                    Bounds = new Rectangle(pad, y, wIn, this.Px(28))
                };
                badges.Controls.Add(TaoNhanPill(bai.Category, AppTheme.Chinh, AppTheme.ChipXanh));
                if (bai.Status == HealthCornerStatus.Scheduled && bai.ScheduledAt.HasValue)
                {
                    badges.Controls.Add(TaoNhanPill(
                        $"Hẹn đăng: {bai.ScheduledAt.Value:dd/MM/yyyy HH:mm}",
                        Color.FromArgb(180, 83, 9),
                        Color.FromArgb(255, 247, 237)));
                }
                _cardDocChiTiet.Controls.Add(badges);
                y = badges.Bottom + this.Px(10);

                // Row 2: Tieu de lon
                int hTd = Math.Max(this.Px(34), ChuThoang.DoCao(bai.Title, FontTieuDeDocLon, wIn, this.Px(5), 0));
                var lblTd = new DoanChuThoang
                {
                    Font = FontTieuDeDocLon,
                    ForeColor = AppTheme.TieuDeMau,
                    BackColor = AppTheme.NenTrang,
                    Text = bai.Title,
                    GianDongPx = this.Px(5),
                    GianDoanPx = 0,
                    Bounds = new Rectangle(pad, y, wIn, hTd)
                };
                _cardDocChiTiet.Controls.Add(lblTd);
                y = lblTd.Bottom + this.Px(12);

                // Row 3: Tac gia an danh & thoi gian
                string thoiGianTxt = bai.Status == HealthCornerStatus.Published
                    ? (bai.PublishedAt.HasValue
                        ? $"Đã đăng: {bai.PublishedAt.Value:dd/MM/yyyy · HH:mm}"
                        : "Bản nháp giao diện cục bộ (chưa gửi máy chủ)")
                    : $"Lịch hẹn dự kiến: {(bai.ScheduledAt ?? DateTime.Now):dd/MM/yyyy · HH:mm}";
                var pnlMeta = new Panel { BackColor = Color.FromArgb(248, 250, 252), Bounds = new Rectangle(pad, y, wIn, this.Px(48)) };
                pnlMeta.Paint += (_, e) =>
                {
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using var p = AppTheme.DuongBoGoc(new RectangleF(0.6f, 0.6f, pnlMeta.Width - 1.8f, pnlMeta.Height - 1.8f), this.Px(8));
                    using (var b = new SolidBrush(Color.FromArgb(248, 250, 252))) g.FillPath(b, p);
                    using (var pen = new Pen(AppTheme.Vien, 1f)) g.DrawPath(pen, p);

                    var rAv = new Rectangle(this.Px(12), this.Px(8), this.Px(32), this.Px(32));
                    bool laBs = bai.AuthorRole.Contains("Bác sĩ", StringComparison.OrdinalIgnoreCase);
                    using (var bAv = new SolidBrush(laBs ? Color.FromArgb(15, 118, 110) : AppTheme.Chinh))
                        g.FillEllipse(bAv, rAv);
                    TextRenderer.DrawText(g, LayChuDau(bai.AuthorName, laBs), FontTagNho, rAv, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                    int xT = rAv.Right + this.Px(10);
                    string roleTag = string.IsNullOrWhiteSpace(bai.AuthorRole) ? "Quản trị viên" : bai.AuthorRole;
                    string metaLine = $"{bai.AuthorName} · {roleTag}   |   {thoiGianTxt}";
                    TextRenderer.DrawText(g, metaLine, AppTheme.ChuNhoDam,
                        new Rectangle(xT, 0, Math.Max(100, pnlMeta.Width - xT - this.Px(12)), pnlMeta.Height),
                        AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                };
                _cardDocChiTiet.Controls.Add(pnlMeta);
                y = pnlMeta.Bottom + this.Px(16);

                // Row 4: Carousel anh minh hoa (neu co)
                var dsAnh = TaiDanhSachAnhBaiViet(bai);
                if (dsAnh.Count > 0)
                {
                    var dau = dsAnh[0].Anh;
                    float ratio = dau.Width / (float)Math.Max(1, dau.Height);
                    int hImg = Math.Clamp((int)MathF.Round(Math.Min(wIn, dau.Width) / Math.Max(0.25f, ratio)), this.Px(200), this.Px(430));
                    var picBox = new KhungAnhBaiViet(dsAnh, bai.ImageSource)
                    {
                        Bounds = new Rectangle(pad, y, wIn, hImg),
                        Cursor = Cursors.Hand
                    };
                    picBox.ClickVaoAnh += idx => HopThoaiPhongToAnh.Hien(FindForm(), bai.Title, bai, idx);
                    _cardDocChiTiet.Controls.Add(picBox);
                    y = picBox.Bottom + this.Px(16);
                }

                // Row 5: Noi dung day du
                string fullNd = string.IsNullOrWhiteSpace(bai.Content) ? bai.Summary : bai.Content;
                int hNd = Math.Max(this.Px(80), ChuThoang.DoCao(fullNd, AppTheme.ChuDoc, wIn, this.Px(7), this.Px(10)) + this.Px(8));
                var lblNd = new DoanChuThoang
                {
                    Font = AppTheme.ChuDoc,
                    ForeColor = AppTheme.Chu,
                    BackColor = AppTheme.NenTrang,
                    Text = fullNd,
                    GianDongPx = this.Px(7),
                    GianDoanPx = this.Px(10),
                    Bounds = new Rectangle(pad, y, wIn, hNd)
                };
                _cardDocChiTiet.Controls.Add(lblNd);
                y = lblNd.Bottom + this.Px(18);

                // Row 6: Nguon tham khao + Luu y y khoa
                if (!string.IsNullOrWhiteSpace(bai.Source))
                {
                    string srcFull = $"Nguồn tham khảo: {bai.Source}";
                    int hSrc = Math.Max(this.Px(24), ChuThoang.DoCao(srcFull, AppTheme.ChuDam, wIn, this.Px(4), 0) + this.Px(4));
                    var lblSrc = new DoanChuThoang
                    {
                        Text = srcFull,
                        Font = AppTheme.ChuDam,
                        ForeColor = AppTheme.TieuDeMau,
                        BackColor = AppTheme.NenTrang,
                        GianDongPx = this.Px(4),
                        GianDoanPx = 0,
                        Bounds = new Rectangle(pad, y, wIn, hSrc)
                    };
                    _cardDocChiTiet.Controls.Add(lblSrc);
                    y = lblSrc.Bottom + this.Px(10);
                }

                string disclaimer = "Lưu ý: Thông tin bài viết chỉ mang tính chất chia sẻ kiến thức và tham khảo y khoa, không thay thế chẩn đoán hoặc chỉ định trực tiếp từ bác sĩ.";
                int hDis = Math.Max(this.Px(38), ChuThoang.DoCao(disclaimer, AppTheme.ChuNho, wIn - this.Px(24), this.Px(4), 0) + this.Px(16));
                var pnlDis = new Panel { BackColor = Color.FromArgb(254, 242, 242), Bounds = new Rectangle(pad, y, wIn, hDis) };
                pnlDis.Paint += (_, e) =>
                {
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using var p = AppTheme.DuongBoGoc(new RectangleF(0.6f, 0.6f, pnlDis.Width - 1.8f, pnlDis.Height - 1.8f), this.Px(8));
                    using (var b = new SolidBrush(Color.FromArgb(254, 242, 242))) g.FillPath(b, p);
                    using (var pen = new Pen(Color.FromArgb(252, 165, 165), 1f)) g.DrawPath(pen, p);
                };
                pnlDis.Controls.Add(new DoanChuThoang
                {
                    Font = AppTheme.ChuNho,
                    ForeColor = Color.FromArgb(153, 27, 27),
                    BackColor = Color.FromArgb(254, 242, 242),
                    Text = disclaimer,
                    GianDongPx = this.Px(4),
                    Bounds = new Rectangle(this.Px(12), this.Px(8), wIn - this.Px(24), hDis - this.Px(16))
                });
                _cardDocChiTiet.Controls.Add(pnlDis);
                _cardDocChiTiet.Height = pnlDis.Bottom + this.Px(22);
            }
            finally
            {
                _cardDocChiTiet.ResumeLayout(true);
            }
        }

        private Label TaoNhanPill(string text, Color fg, Color bg) => new()
        {
            AutoSize = false,
            UseMnemonic = false,
            Text = text,
            Font = FontTagNho,
            ForeColor = fg,
            BackColor = bg,
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(0, 0, this.Px(8), 0),
            Size = new Size(
                TextRenderer.MeasureText(text, FontTagNho, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(16),
                this.Px(24))
        };

        private async Task MoHopThoaiSoanBai(HealthCornerArticle? baiCu)
        {
            if (baiCu != null && !CoQuyenQuanLyBai(baiCu)) return;
            if (baiCu == null && !CoQuyenTaoBai) return;

            var (authorName, authorRole) = KhoGocSucKhoe.LayTenHienThiAnDanh(_shell.TenDangNhapHienTai, _shell.LaSystemAdmin);
            string authorUsername = _shell.TenDangNhapHienTai ?? string.Empty;

            using var dlg = new HopThoaiSoanBaiGocSucKhoe(
                baiCu,
                _shell.KhoGocSucKhoe.LayTatCaChuDe(),
                authorName,
                authorRole,
                authorUsername);
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK || dlg.BaiKetQua == null)
                return;

            var kq = dlg.BaiKetQua;
            bool chiThuCucBo = false;
            bool ketNoiServer = !_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi;

            if (ketNoiServer)
            {
                var guiLen = baiCu == null ? (kq with { ArticleId = 0 }) : kq;
                var (ok, khongHoTro, msg, sv) = await _shell.SupportAdminService.LuuBaiGocSucKhoeAsync(guiLen);
                if (IsDisposed) return;

                if (!ok)
                {
                    if (khongHoTro)
                    {
                        chiThuCucBo = true;
                        if (kq.Status == HealthCornerStatus.Published)
                            kq = kq with { PublishedAt = null };
                    }
                    else
                    {
                        HopThoaiThongBao.HienCanhBao(FindForm(), "Không lưu được bài viết", msg);
                        return;
                    }
                }
                else if (sv != null)
                {
                    kq = kq with
                    {
                        ArticleId = sv.ArticleId,
                        PublishedAt = sv.PublishedAt.HasValue ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(sv.PublishedAt.Value) : kq.PublishedAt,
                        ScheduledAt = sv.ScheduledAt.HasValue ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(sv.ScheduledAt.Value) : kq.ScheduledAt
                    };
                }
            }
            else if (!_shell.LaCheDoGiaoDienThuan)
            {
                chiThuCucBo = true;
                if (kq.Status == HealthCornerStatus.Published)
                    kq = kq with { PublishedAt = null };
            }

            if (baiCu == null)
            {
                if (kq.Status == HealthCornerStatus.Published)
                    ChenBaiVietMoiLenDau(kq, hienThongBaoMoi: false);
                else
                    _shell.KhoGocSucKhoe.Them(kq);
            }
            else if (kq.ArticleId != baiCu.ArticleId)
            {
                _shell.KhoGocSucKhoe.Xoa(baiCu.ArticleId);
                _shell.KhoGocSucKhoe.ChenLenDau(kq);
            }
            else
            {
                _shell.KhoGocSucKhoe.CapNhat(kq);
            }

            if (kq.Status == HealthCornerStatus.Scheduled && CoQuyenTaoBai)
            {
                _tabQuanLyHienTai = 1;
                _tabsQuanLy.DatChiSoKhongTruot(1);
            }
            else if (kq.Status == HealthCornerStatus.Published && CoQuyenTaoBai)
            {
                _tabQuanLyHienTai = 0;
                _tabsQuanLy.DatChiSoKhongTruot(0);
            }

            if (_baiDangDoc != null && baiCu != null && _baiDangDoc.ArticleId == baiCu.ArticleId)
                _baiDangDoc = kq;

            DungChipsChuDe();
            if (_baiDangDoc != null)
                DungGiaoDienDocChiTiet(_baiDangDoc);
            else
                DungDanhSachBaiViet();
            BoTri();

            if (chiThuCucBo)
            {
                HopThoaiThongBao.HienThongTin(FindForm(), "Đã hiển thị thử trên cửa sổ hiện tại",
                    "Bài viết chỉ hiển thị thử trên cửa sổ hiện tại (chưa gửi lên máy chủ nên tài khoản khác không thấy và chưa có cập nhật thời gian thực).",
                    LucideIconKind.Info, "Đã hiểu");
            }
        }

        private async Task XuLyDangNgay(HealthCornerArticle bai)
        {
            if (!CoQuyenQuanLyBai(bai)) return;
            bool ketNoiServer = !_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi;
            bool duKienCucBo = !_shell.LaCheDoGiaoDienThuan && (!ketNoiServer || SupportAdminClientService.DaBietChuaHoTro("HEALTH_CORNER_UPSERT"));
            if (!HopThoaiThongBao.HoiXacNhan(
                FindForm(),
                "Đăng bài viết ngay?",
                duKienCucBo
                    ? $"Bài viết \"{bai.Title}\" sẽ chuyển sang mục Đã đăng để xem thử trên cửa sổ hiện tại (chưa gửi máy chủ)."
                    : $"Bài viết \"{bai.Title}\" sẽ chuyển sang mục Đã đăng để tất cả người dùng và bác sĩ xem ngay.",
                "Đăng ngay",
                "Hủy",
                LucideIconKind.Check,
                Color.FromArgb(15, 118, 110),
                AppTheme.ChipMint,
                KieuNut.Chinh))
            {
                return;
            }

            bool chiThuCucBo = !_shell.LaCheDoGiaoDienThuan && !ketNoiServer;
            HealthCornerArticle? sv = null;
            if (ketNoiServer)
            {
                string nguonHopLe = !string.IsNullOrWhiteSpace(bai.Source) &&
                    bai.Source.Trim().StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                    ? bai.Source.Trim()
                    : "https://moh.gov.vn/";

                var guiLen = bai with
                {
                    Source = nguonHopLe,
                    Status = HealthCornerStatus.Published,
                    PublishedAt = bai.PublishedAt ?? DateTime.Now
                };
                var (ok, khongHoTro, msg, svRes) = await _shell.SupportAdminService.LuuBaiGocSucKhoeAsync(guiLen);
                if (IsDisposed) return;

                if (!ok)
                {
                    if (khongHoTro)
                    {
                        chiThuCucBo = true;
                    }
                    else
                    {
                        HopThoaiThongBao.HienCanhBao(FindForm(), "Không đăng được bài viết", msg);
                        return;
                    }
                }
                else
                {
                    sv = svRes;
                }
            }

            HealthCornerArticle? updated;
            if (chiThuCucBo)
            {
                updated = _shell.KhoGocSucKhoe.DangNgay(bai.ArticleId);
                if (updated != null)
                {
                    updated = updated with { PublishedAt = null };
                    _shell.KhoGocSucKhoe.CapNhat(updated);
                }
            }
            else if (sv != null)
            {
                if (sv.ArticleId != bai.ArticleId)
                    _shell.KhoGocSucKhoe.Xoa(bai.ArticleId);
                _shell.KhoGocSucKhoe.UpsertTuServer(sv);
                updated = sv with
                {
                    PublishedAt = sv.PublishedAt.HasValue ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(sv.PublishedAt.Value) : DateTime.Now,
                    ScheduledAt = sv.ScheduledAt.HasValue ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(sv.ScheduledAt.Value) : null
                };
            }
            else
            {
                updated = _shell.KhoGocSucKhoe.DangNgay(bai.ArticleId);
            }

            if (updated != null)
            {
                if (CoQuyenTaoBai)
                {
                    _tabQuanLyHienTai = 0;
                    _tabsQuanLy.DatChiSoKhongTruot(0);
                }
                if (_baiDangDoc != null && _baiDangDoc.ArticleId == bai.ArticleId)
                    _baiDangDoc = updated;

                if (chiThuCucBo)
                {
                    HopThoaiThongBao.HienThongTin(FindForm(), "Đã cập nhật thử trên cửa sổ hiện tại",
                        "Thao tác chỉ áp dụng thử trên cửa sổ hiện tại (chưa gửi lên máy chủ nên tài khoản khác không thấy và chưa có cập nhật thời gian thực).",
                        LucideIconKind.Info, "Đã hiểu");
                }
            }
        }

        private async Task XuLyXoaBai(HealthCornerArticle bai)
        {
            if (!CoQuyenQuanLyBai(bai)) return;
            bool ketNoiServer = !_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi;
            bool duKienCucBo = !_shell.LaCheDoGiaoDienThuan && (!ketNoiServer || SupportAdminClientService.DaBietChuaHoTro("HEALTH_CORNER_DELETE"));
            if (!HopThoaiThongBao.HoiXacNhan(
                FindForm(),
                "Xóa bài viết?",
                duKienCucBo
                    ? $"Bài viết \"{bai.Title}\" sẽ bị ẩn thử khỏi cửa sổ hiện tại (chưa xóa dữ liệu trên máy chủ)."
                    : $"Bạn có chắc muốn xóa bài viết \"{bai.Title}\"? Thao tác này không thể hoàn tác.",
                "Xóa bài",
                "Hủy",
                LucideIconKind.Trash2,
                AppTheme.Loi,
                Color.FromArgb(254, 226, 226),
                KieuNut.DoSang))
            {
                return;
            }

            bool chiThuCucBo = !_shell.LaCheDoGiaoDienThuan && !ketNoiServer;
            if (ketNoiServer)
            {
                var (ok, khongHoTro, msg) = await _shell.SupportAdminService.XoaBaiGocSucKhoeAsync(bai.ArticleId, bai.Title);
                if (IsDisposed) return;
                if (!ok)
                {
                    if (khongHoTro)
                    {
                        chiThuCucBo = true;
                    }
                    else
                    {
                        HopThoaiThongBao.HienCanhBao(FindForm(), "Không xóa được bài viết", msg);
                        return;
                    }
                }
            }

            _shell.KhoGocSucKhoe.Xoa(bai.ArticleId);
            if (_baiDangDoc != null && _baiDangDoc.ArticleId == bai.ArticleId)
            {
                _baiDangDoc = null;
                DungDanhSachBaiViet();
                BoTri();
            }

            if (chiThuCucBo)
            {
                HopThoaiThongBao.HienThongTin(FindForm(), "Đã ẩn thử trên cửa sổ hiện tại",
                    "Bài viết chỉ bị ẩn thử khỏi cửa sổ hiện tại (chưa xóa dữ liệu trên máy chủ nên tài khoản khác hoặc khi tải lại vẫn còn).",
                    LucideIconKind.Info, "Đã hiểu");
            }
        }

        private void BoTri()
        {
            if (IsDisposed || _dangBoTri || _vungNoiDung.Width < 120) return;
            _dangBoTri = true;
            try
            {
                int wAvail = Math.Max(this.Px(640), _cuon.ClientSize.Width);
                int padX = this.Px(24);
                int wNoiDung = Math.Clamp(wAvail - padX * 2, this.Px(620), this.Px(880));
                int xNoiDung = Math.Max(padX, (wAvail - wNoiDung) / 2);

                bool dangDoc = _baiDangDoc != null;
                _lblTieuDe.Visible = !dangDoc;
                _lblMoTa.Visible = !dangDoc;
                _btnDangBai.Visible = !dangDoc && CoQuyenTaoBai;
                _tabsQuanLy.Visible = !dangDoc && CoQuyenTaoBai;
                _oTim.Visible = !dangDoc;
                _btnLamMoi.Visible = !dangDoc;
                _flpChuDe.Visible = !dangDoc;
                _pnlFeedCards.Visible = !dangDoc;
                _pnlDocContainer.Visible = dangDoc;

                int hTong;
                if (dangDoc)
                {
                    _bannerBaiMoi.Visible = false;
                    _pnlDocContainer.Width = wNoiDung;
                    int yDoc = this.Px(14);
                    _btnQuayLaiFeed.Bounds = new Rectangle(0, yDoc, this.Px(216), this.Px(38));

                    int xR = wNoiDung;
                    if (_btnDocXoa.Visible)
                    {
                        int wX = this.Px(82);
                        _btnDocXoa.Bounds = new Rectangle(xR - wX, yDoc, wX, this.Px(38));
                        xR = _btnDocXoa.Left - this.Px(8);
                    }
                    if (_btnDocSua.Visible)
                    {
                        int wS = this.Px(78);
                        _btnDocSua.Bounds = new Rectangle(xR - wS, yDoc, wS, this.Px(38));
                        xR = _btnDocSua.Left - this.Px(8);
                    }
                    if (_btnDocDangNgay.Visible)
                    {
                        int wDn = this.Px(106);
                        _btnDocDangNgay.Bounds = new Rectangle(xR - wDn, yDoc, wDn, this.Px(38));
                    }

                    DungGiaoDienDocChiTiet(_baiDangDoc!);
                    _cardDocChiTiet.Bounds = new Rectangle(0, _btnQuayLaiFeed.Bottom + this.Px(14), wNoiDung, _cardDocChiTiet.Height);
                    _pnlDocContainer.Bounds = new Rectangle(0, 0, wNoiDung, _cardDocChiTiet.Bottom + this.Px(24));
                    hTong = _pnlDocContainer.Bottom;
                }
                else
                {
                    int y = this.Px(14);
                    if (_btnDangBai.Visible)
                    {
                        int wBtn = this.Px(164);
                        _btnDangBai.Bounds = new Rectangle(wNoiDung - wBtn, y + this.Px(2), wBtn, this.Px(40));
                        _lblTieuDe.Bounds = new Rectangle(0, y, wNoiDung - wBtn - this.Px(14), this.Px(34));
                        _lblMoTa.Bounds = new Rectangle(0, _lblTieuDe.Bottom + this.Px(2), wNoiDung - wBtn - this.Px(14), this.Px(22));
                    }
                    else
                    {
                        _lblTieuDe.Bounds = new Rectangle(0, y, wNoiDung, this.Px(34));
                        _lblMoTa.Bounds = new Rectangle(0, _lblTieuDe.Bottom + this.Px(2), wNoiDung, this.Px(22));
                    }

                    y = _lblMoTa.Bottom + this.Px(10);
                    if (_tabsQuanLy.Visible)
                    {
                        _tabsQuanLy.Bounds = new Rectangle(0, y, Math.Min(this.Px(360), wNoiDung), this.Px(40));
                        y = _tabsQuanLy.Bottom + this.Px(12);
                    }

                    int wRefresh = this.Px(100);
                    _btnLamMoi.Bounds = new Rectangle(wNoiDung - wRefresh, y, wRefresh, this.Px(40));
                    _oTim.Bounds = new Rectangle(0, y, Math.Max(200, _btnLamMoi.Left - this.Px(10)), this.Px(40));
                    y = _oTim.Bottom + this.Px(10);

                    _flpChuDe.Width = wNoiDung;
                    int hChips = Math.Max(this.Px(34), _flpChuDe.GetPreferredSize(new Size(wNoiDung, 0)).Height);
                    _flpChuDe.Bounds = new Rectangle(0, y, wNoiDung, hChips);
                    y = _flpChuDe.Bottom + this.Px(6);

                    if (_bannerBaiMoi.Visible)
                    {
                        _bannerBaiMoi.Bounds = new Rectangle(0, y, wNoiDung, this.Px(44));
                        int wAn = this.Px(56);
                        int wXem = this.Px(96);
                        _btnDongBanner.Bounds = new Rectangle(wNoiDung - this.Px(12) - wAn, this.Px(7), wAn, this.Px(30));
                        _btnXemBaiMoi.Bounds = new Rectangle(_btnDongBanner.Left - this.Px(6) - wXem, this.Px(7), wXem, this.Px(30));
                        _lblBannerBaiMoi.Bounds = new Rectangle(this.Px(14), this.Px(4), Math.Max(120, _btnXemBaiMoi.Left - this.Px(22)), this.Px(36));
                        y = _bannerBaiMoi.Bottom + this.Px(10);
                    }

                    int yCard = 0;
                    foreach (Control c in _pnlFeedCards.Controls)
                    {
                        int hCard;
                        if (c.Tag as string == "EMPTY_FEED")
                            hCard = this.Px(164);
                        else if (c is TheBaiVietGocSucKhoe the)
                            hCard = the.TinhChieuCao(wNoiDung);
                        else
                            hCard = this.Px(180);

                        c.Bounds = new Rectangle(0, yCard, wNoiDung, hCard);
                        yCard += hCard + this.Px(14);
                    }
                    _pnlFeedCards.Bounds = new Rectangle(0, y, wNoiDung, Math.Max(this.Px(180), yCard));
                    hTong = _pnlFeedCards.Bottom + this.Px(18);
                }

                _cuon.CapNhatKhungCuon(_noiDungCuon, xNoiDung, wNoiDung, hTong);
            }
            finally
            {
                _dangBoTri = false;
            }
        }

        internal static (Image? Anh, bool SoHuu) TaiAnhBaiViet(HealthCornerArticle bai)
        {
            var ds = TaiDanhSachAnhBaiViet(bai);
            if (ds.Count == 0) return (null, false);
            for (int i = 1; i < ds.Count; i++)
            {
                if (ds[i].SoHuu) ds[i].Anh.Dispose();
            }
            return ds[0];
        }

        internal static List<(Image Anh, bool SoHuu)> TaiDanhSachAnhBaiViet(HealthCornerArticle bai)
        {
            var ketQua = new List<(Image Anh, bool SoHuu)>();
            try
            {
                if (bai.ImageBytesList != null && bai.ImageBytesList.Count > 0)
                {
                    foreach (var bytes in bai.ImageBytesList)
                    {
                        if (bytes == null || bytes.Length == 0) continue;
                        var item = TaiAnhTuBytes(bytes);
                        if (item.HasValue) ketQua.Add(item.Value);
                    }
                    if (ketQua.Count > 0) return ketQua;
                }

                if (bai.ImagePaths != null && bai.ImagePaths.Count > 0)
                {
                    foreach (var path in bai.ImagePaths)
                    {
                        var item = TaiAnhTuDuongDan(path);
                        if (item.HasValue) ketQua.Add(item.Value);
                    }
                    if (ketQua.Count > 0) return ketQua;
                }

                if (bai.ImageBytes != null && bai.ImageBytes.Length > 0)
                {
                    var item = TaiAnhTuBytes(bai.ImageBytes);
                    if (item.HasValue) ketQua.Add(item.Value);
                }
                else if (!string.IsNullOrWhiteSpace(bai.ImagePath))
                {
                    var item = TaiAnhTuDuongDan(bai.ImagePath);
                    if (item.HasValue) ketQua.Add(item.Value);
                }
            }
            catch
            {
            }
            return ketQua;
        }

        private static (Image Anh, bool SoHuu)? TaiAnhTuBytes(byte[] bytes)
        {
            try
            {
                using var ms = new MemoryStream(bytes);
                using var tmp = Image.FromStream(ms);
                return (new Bitmap(tmp), true);
            }
            catch
            {
                return null;
            }
        }

        private static (Image Anh, bool SoHuu)? TaiAnhTuDuongDan(string? rawPath)
        {
            if (string.IsNullOrWhiteSpace(rawPath)) return null;
            try
            {
                string path = rawPath.Trim();
                if (path.StartsWith("asset:", StringComparison.OrdinalIgnoreCase))
                {
                    string assetName = path["asset:".Length..].Trim();
                    Image? img = TaiNguyenAnh.Lay(assetName);
                    return img != null ? (img, false) : null;
                }
                if (File.Exists(path))
                    return TaiAnhTuBytes(File.ReadAllBytes(path));
            }
            catch
            {
            }
            return null;
        }

        internal static void VeNutMuiTenTron(Graphics g, Rectangle r, bool muiTenTrai, bool hover, bool nenToi)
        {
            if (r.IsEmpty) return;
            Color fill = nenToi
                ? (hover ? Color.FromArgb(245, 255, 255, 255) : Color.FromArgb(215, 226, 232, 240))
                : (hover ? Color.White : Color.FromArgb(236, 255, 255, 255));
            Color border = nenToi
                ? Color.FromArgb(220, 255, 255, 255)
                : (hover ? AppTheme.Chinh : Color.FromArgb(196, 203, 213, 225));
            Color iconFg = hover ? AppTheme.Chinh : Color.FromArgb(30, 41, 59);

            using (var bShadow = new SolidBrush(Color.FromArgb(36, 15, 23, 42)))
                g.FillEllipse(bShadow, r.X + 1, r.Y + 2, r.Width, r.Height);
            using (var b = new SolidBrush(fill))
                g.FillEllipse(b, r);
            using (var p = new Pen(border, hover ? 1.6f : 1.25f))
                g.DrawEllipse(p, r);

            float szIc = r.Width * 0.48f;
            LucideIcons.Draw(
                g,
                muiTenTrai ? LucideIconKind.ChevronLeft : LucideIconKind.ChevronRight,
                new RectangleF(r.X + (r.Width - szIc) / 2f, r.Y + (r.Height - szIc) / 2f, szIc, szIc),
                iconFg,
                2.3f);
        }

        private static void VeDemVaChamAnh(Graphics g, Control host, Rectangle rVung, int idx, int total, bool veCham, bool demBenTrai = false)
        {
            if (total <= 1 || rVung.IsEmpty) return;
            string badge = $"{idx + 1} / {total}";
            int wBd = TextRenderer.MeasureText(g, badge, FontTagNho, Size.Empty, TextFormatFlags.NoPrefix).Width + host.Px(14);
            int xBd = demBenTrai ? rVung.Left + host.Px(16) : rVung.Right - host.Px(10) - wBd;
            int yBd = demBenTrai ? rVung.Top + host.Px(14) : rVung.Top + host.Px(10);
            var rBd = new Rectangle(xBd, yBd, wBd, host.Px(24));
            using (var pBd = AppTheme.DuongBoGoc(rBd, host.Px(12)))
            using (var bBd = new SolidBrush(Color.FromArgb(180, 15, 23, 42)))
                g.FillPath(bBd, pBd);
            TextRenderer.DrawText(g, badge, FontTagNho, rBd, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            if (!veCham) return;
            int dot = host.Px(7);
            int gap = host.Px(6);
            int totalW = total * dot + (total - 1) * gap;
            int xStart = rVung.X + (rVung.Width - totalW) / 2;
            int yDot = rVung.Bottom - host.Px(15);
            for (int i = 0; i < total; i++)
            {
                using var bDot = new SolidBrush(i == idx ? AppTheme.Chinh : Color.FromArgb(165, 255, 255, 255));
                g.FillEllipse(bDot, xStart + i * (dot + gap), yDot, dot, dot);
                if (i != idx)
                {
                    using var pDot = new Pen(Color.FromArgb(120, 15, 23, 42), 0.9f);
                    g.DrawEllipse(pDot, xStart + i * (dot + gap), yDot, dot, dot);
                }
            }
        }

        private static void VeNguonAnh(Graphics g, Control host, Rectangle rVung, string? imageSource, bool coChamGiua, bool dangMoPhongTo = false)
        {
            if (string.IsNullOrWhiteSpace(imageSource) || rVung.IsEmpty) return;
            string txt = $"Nguồn ảnh: {imageSource.Trim()}";
            int padEdge = dangMoPhongTo ? host.Px(16) : host.Px(10);
            int maxW = coChamGiua
                ? Math.Max(host.Px(90), (rVung.Width / 2) - host.Px(38) - padEdge)
                : Math.Max(host.Px(90), rVung.Width - padEdge * 2);
            int wMeasure = TextRenderer.MeasureText(g, txt, FontTagNho, Size.Empty, TextFormatFlags.NoPrefix).Width + host.Px(14);
            int wPill = Math.Min(maxW, wMeasure);
            int hPill = host.Px(22);
            var rPill = new Rectangle(rVung.Left + padEdge, rVung.Bottom - padEdge - hPill, wPill, hPill);
            using (var p = AppTheme.DuongBoGoc(rPill, host.Px(6)))
            using (var b = new SolidBrush(Color.FromArgb(168, 15, 23, 42)))
                g.FillPath(b, p);
            TextRenderer.DrawText(
                g,
                txt,
                FontTagNho,
                new Rectangle(rPill.X + host.Px(6), rPill.Y, Math.Max(20, rPill.Width - host.Px(12)), rPill.Height),
                Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        private static string LayChuDau(string? hoTen, bool laBs)
        {
            if (laBs) return "CV";
            if (string.IsNullOrWhiteSpace(hoTen)) return "YT";
            string[] parts = hoTen.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1)
                return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant();
            return $"{parts[^2][0]}{parts[^1][0]}".ToUpperInvariant();
        }

        private sealed class ChipChuDe : Control
        {
            private bool _hover;
            private bool _dangChon;

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public bool DangChon
            {
                get => _dangChon;
                set { if (_dangChon != value) { _dangChon = value; Invalidate(); } }
            }

            public ChipChuDe(string text, bool dangChon)
            {
                Text = text;
                _dangChon = dangChon;
                Cursor = Cursors.Hand;
                BackColor = AppTheme.Nen;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            public int DoRongLyTuong() =>
                TextRenderer.MeasureText(Text, AppTheme.ChuNhoDam, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(24);

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.Nen);

                Color bg = _dangChon ? AppTheme.Chinh : (_hover ? AppTheme.NenHover : AppTheme.NenTrang);
                Color bd = _dangChon ? AppTheme.Chinh : (_hover ? AppTheme.ChinhSang : AppTheme.VienDam);
                Color fg = _dangChon ? Color.White : AppTheme.Chu;

                var rect = new RectangleF(0.6f, 0.6f, Width - 1.8f, Height - 1.8f);
                using var path = AppTheme.DuongBoGoc(rect, this.Px(14));
                using (var b = new SolidBrush(bg)) g.FillPath(b, path);
                using (var p = new Pen(bd, 1.15f)) g.DrawPath(p, path);

                TextRenderer.DrawText(g, Text, AppTheme.ChuNhoDam, ClientRectangle, fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class KhungAnhBaiViet : Control
        {
            private readonly List<(Image Anh, bool SoHuu)> _dsAnh;
            private readonly string? _imageSource;
            private int _anhIdx;
            private int _hoverNut = -1; // -1 none, 0 prev, 1 next
            private bool _hover;

            public event Action<int>? ClickVaoAnh;

            public KhungAnhBaiViet(List<(Image Anh, bool SoHuu)> dsAnh, string? imageSource = null)
            {
                _dsAnh = dsAnh;
                _imageSource = imageSource;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            private Rectangle RPrev => _dsAnh.Count > 1
                ? new Rectangle(this.Px(12), (Height - this.Px(38)) / 2, this.Px(38), this.Px(38))
                : Rectangle.Empty;

            private Rectangle RNext => _dsAnh.Count > 1
                ? new Rectangle(Width - this.Px(12) - this.Px(38), (Height - this.Px(38)) / 2, this.Px(38), this.Px(38))
                : Rectangle.Empty;

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    foreach (var (anh, soHuu) in _dsAnh)
                    {
                        if (soHuu) anh.Dispose();
                    }
                    _dsAnh.Clear();
                }
                base.Dispose(disposing);
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; _hoverNut = -1; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                int next = RPrev.Contains(e.Location) ? 0 : (RNext.Contains(e.Location) ? 1 : -1);
                if (next != _hoverNut)
                {
                    _hoverNut = next;
                    Invalidate();
                }
                base.OnMouseMove(e);
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left && _dsAnh.Count > 0)
                {
                    if (_dsAnh.Count > 1 && RPrev.Contains(e.Location))
                    {
                        _anhIdx = (_anhIdx - 1 + _dsAnh.Count) % _dsAnh.Count;
                        Invalidate();
                        return;
                    }
                    if (_dsAnh.Count > 1 && RNext.Contains(e.Location))
                    {
                        _anhIdx = (_anhIdx + 1) % _dsAnh.Count;
                        Invalidate();
                        return;
                    }
                    ClickVaoAnh?.Invoke(_anhIdx);
                    return;
                }
                base.OnMouseClick(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                if (_dsAnh.Count == 0) return;
                var anh = _dsAnh[Math.Clamp(_anhIdx, 0, _dsAnh.Count - 1)].Anh;

                var rect = new RectangleF(0.6f, 0.6f, Width - 1.8f, Height - 1.8f);
                using var path = AppTheme.DuongBoGoc(rect, this.Px(10));
                using (var b = new SolidBrush(Color.FromArgb(248, 250, 252))) g.FillPath(b, path);

                var st = g.Save();
                g.SetClip(path, CombineMode.Intersect);

                int pad = this.Px(6);
                int availW = Math.Max(20, Width - pad * 2);
                int availH = Math.Max(20, Height - pad * 2);
                float scale = Math.Min(availW / (float)Math.Max(1, anh.Width), availH / (float)Math.Max(1, anh.Height));
                int dw = Math.Max(1, (int)MathF.Round(anh.Width * scale));
                int dh = Math.Max(1, (int)MathF.Round(anh.Height * scale));
                int dx = (Width - dw) / 2;
                int dy = (Height - dh) / 2;

                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(anh, new Rectangle(dx, dy, dw, dh));

                if (_dsAnh.Count > 1)
                {
                    VeNutMuiTenTron(g, RPrev, muiTenTrai: true, hover: _hoverNut == 0, nenToi: false);
                    VeNutMuiTenTron(g, RNext, muiTenTrai: false, hover: _hoverNut == 1, nenToi: false);
                    VeDemVaChamAnh(g, this, ClientRectangle, _anhIdx, _dsAnh.Count, veCham: true);
                }
                VeNguonAnh(g, this, ClientRectangle, _imageSource, coChamGiua: _dsAnh.Count > 1);

                g.Restore(st);
                using var pen = new Pen(_hover ? AppTheme.ChinhSang : AppTheme.Vien, _hover ? 1.5f : 1.15f);
                g.DrawPath(pen, path);
            }
        }

        private sealed class TheBaiVietGocSucKhoe : Control
        {
            private readonly HealthCornerArticle _bai;
            private readonly bool _coQuyenSuaXoa;
            private readonly bool _daBiGo;
            private bool _daKhoaClick;
            private readonly Action _onDoc;
            private readonly List<(Image Anh, bool SoHuu)> _dsAnh;
            private readonly string _tomTatHienThi;
            private readonly bool _biCatTomTat;
            private int _anhIdx;
            private int _hoverArrow = -1; // -1 none, 0 prev, 1 next
            private bool _hover;
            private bool _hoverXemThem;

            private readonly FlatButton _btnDoc = new();
            private readonly FlatButton _btnDangNgay = new();
            private readonly FlatButton _btnSua = new();
            private readonly FlatButton _btnXoa = new();

            private int _wTinhToan;
            private int _hTitle;
            private int _hSummary;
            private int _hXemThem;
            private int _hImg;
            private int _ySource;
            private int _hSource;
            private int _hTong;
            private readonly string _srcText;
            private Rectangle _rXemThem;
            private Rectangle _rImg;
            private Rectangle _rPrevImg;
            private Rectangle _rNextImg;

            public TheBaiVietGocSucKhoe(
                HealthCornerArticle bai,
                bool coQuyenSuaXoa,
                Action onDoc,
                Action onSua,
                Action onXoa,
                Action onDangNgay,
                bool daBiGo = false,
                bool daKhoaClick = false)
            {
                _bai = bai;
                _coQuyenSuaXoa = coQuyenSuaXoa && !daBiGo;
                _daBiGo = daBiGo;
                _daKhoaClick = daKhoaClick;
                _onDoc = onDoc;
                _dsAnh = _daBiGo ? new List<(Image, bool)>() : TaiDanhSachAnhBaiViet(bai);
                _srcText = _daBiGo
                    ? "Bài viết này đã bị quản trị viên gỡ bỏ khỏi Góc sức khỏe."
                    : (string.IsNullOrWhiteSpace(bai.Source) ? "Kiến thức sức khỏe tổng hợp" : $"Nguồn: {bai.Source}");

                string rawSum = _daBiGo
                    ? "Nội dung không còn khả dụng."
                    : (string.IsNullOrWhiteSpace(bai.Summary) ? bai.Content : bai.Summary);
                rawSum = rawSum.Replace("\r\n", " ").Replace("\n", " ").Trim();
                if (!_daBiGo && rawSum.Length > 175)
                {
                    _tomTatHienThi = rawSum[..175].TrimEnd() + "...";
                    _biCatTomTat = true;
                }
                else
                {
                    _tomTatHienThi = rawSum;
                    _biCatTomTat = !_daBiGo && !string.IsNullOrWhiteSpace(bai.Content) && bai.Content.Length > rawSum.Length + 20;
                }

                BackColor = AppTheme.Nen;
                Cursor = _daKhoaClick ? Cursors.Default : Cursors.Hand;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;

                _btnDoc.Text = _daBiGo ? "Đã bị gỡ" : "Đọc chi tiết";
                _btnDoc.Kieu = KieuNut.Nhat;
                _btnDoc.BanKinhBo = 6;
                _btnDoc.Font = AppTheme.ChuNhoDam;
                _btnDoc.Enabled = !_daKhoaClick;
                _btnDoc.Click += (_, _) =>
                {
                    if (_daBiGo && _daKhoaClick) return;
                    _onDoc();
                };
                Controls.Add(_btnDoc);

                if (_coQuyenSuaXoa)
                {
                    if (_bai.Status == HealthCornerStatus.Scheduled)
                    {
                        _btnDangNgay.Text = "Đăng ngay";
                        _btnDangNgay.Kieu = KieuNut.Chinh;
                        _btnDangNgay.MauNenTuyChinh = Color.FromArgb(15, 118, 110);
                        _btnDangNgay.MauNenHoverTuyChinh = Color.FromArgb(17, 94, 89);
                        _btnDangNgay.BanKinhBo = 6;
                        _btnDangNgay.Font = AppTheme.ChuNhoDam;
                        _btnDangNgay.Click += (_, _) => onDangNgay();
                        Controls.Add(_btnDangNgay);
                    }

                    _btnSua.Text = "Sửa";
                    _btnSua.Kieu = KieuNut.Vien;
                    _btnSua.BanKinhBo = 6;
                    _btnSua.Font = AppTheme.ChuNhoDam;
                    _btnSua.Click += (_, _) => onSua();
                    Controls.Add(_btnSua);

                    _btnXoa.Text = "Xóa";
                    _btnXoa.Kieu = KieuNut.DoSang;
                    _btnXoa.BanKinhBo = 6;
                    _btnXoa.Font = AppTheme.ChuNhoDam;
                    _btnXoa.Click += (_, _) => onXoa();
                    Controls.Add(_btnXoa);
                }

                Resize += (_, _) => BoTriNutFooter();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    foreach (var (anh, soHuu) in _dsAnh)
                    {
                        if (soHuu) anh.Dispose();
                    }
                    _dsAnh.Clear();
                }
                base.Dispose(disposing);
            }

            public int TinhChieuCao(int width)
            {
                if (width <= 0) width = this.Px(760);
                if (_wTinhToan == width && _hTong > 0) return _hTong;
                _wTinhToan = width;

                int pad = this.Px(20);
                int wIn = Math.Max(this.Px(200), width - pad * 2);

                int y = this.Px(64);
                _hTitle = Math.Max(this.Px(26), Math.Min(this.Px(54), ChuThoang.DoCao(_bai.Title, FontTieuDeBai, wIn, this.Px(3), 0)));
                y += _hTitle + this.Px(8);

                _hSummary = Math.Max(this.Px(22), ChuThoang.DoCao(_tomTatHienThi, AppTheme.ChuThuong, wIn, this.Px(4), 0));
                y += _hSummary;

                if (_biCatTomTat)
                {
                    _hXemThem = this.Px(24);
                    int wXem = TextRenderer.MeasureText("Xem thêm", FontXemThem, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(8);
                    _rXemThem = new Rectangle(pad, y + this.Px(4), Math.Min(wIn, wXem), _hXemThem);
                    y = _rXemThem.Bottom + this.Px(10);
                }
                else
                {
                    _hXemThem = 0;
                    _rXemThem = Rectangle.Empty;
                    y += this.Px(12);
                }

                if (_dsAnh.Count > 0)
                {
                    var anh = _dsAnh[0].Anh;
                    float ratio = anh.Width / (float)Math.Max(1, anh.Height);
                    _hImg = Math.Clamp((int)MathF.Round(Math.Min(wIn, anh.Width) / Math.Max(0.25f, ratio)), this.Px(160), this.Px(296));
                    _rImg = new Rectangle(pad, y, wIn, _hImg);
                    int szBtn = this.Px(36);
                    int yBtn = _rImg.Y + (_rImg.Height - szBtn) / 2;
                    if (_dsAnh.Count > 1)
                    {
                        _rPrevImg = new Rectangle(_rImg.X + this.Px(12), yBtn, szBtn, szBtn);
                        _rNextImg = new Rectangle(_rImg.Right - this.Px(12) - szBtn, yBtn, szBtn, szBtn);
                    }
                    else
                    {
                        _rPrevImg = Rectangle.Empty;
                        _rNextImg = Rectangle.Empty;
                    }
                    y += _hImg + this.Px(12);
                }
                else
                {
                    _hImg = 0;
                    _rImg = Rectangle.Empty;
                    _rPrevImg = Rectangle.Empty;
                    _rNextImg = Rectangle.Empty;
                }

                _ySource = y;
                _hSource = Math.Max(this.Px(20), ChuThoang.DoCao(_srcText, AppTheme.ChuNho, wIn, this.Px(3), 0));
                y += _hSource + this.Px(10);

                _hTong = y + this.Px(50);
                return _hTong;
            }

            private void BoTriNutFooter()
            {
                if (Width < 120 || Height < 60) return;
                int pad = this.Px(20);
                int hBtn = this.Px(30);
                int yBtn = Height - this.Px(40);
                int xR = Width - pad;

                int wDoc = this.Px(104);
                _btnDoc.Bounds = new Rectangle(xR - wDoc, yBtn, wDoc, hBtn);
                xR = _btnDoc.Left - this.Px(6);

                if (_coQuyenSuaXoa)
                {
                    int wXoa = this.Px(62);
                    _btnXoa.Bounds = new Rectangle(xR - wXoa, yBtn, wXoa, hBtn);
                    xR = _btnXoa.Left - this.Px(6);

                    int wSua = this.Px(62);
                    _btnSua.Bounds = new Rectangle(xR - wSua, yBtn, wSua, hBtn);
                    xR = _btnSua.Left - this.Px(6);

                    if (_bai.Status == HealthCornerStatus.Scheduled)
                    {
                        int wDn = this.Px(92);
                        _btnDangNgay.Bounds = new Rectangle(xR - wDn, yBtn, wDn, hBtn);
                    }
                }
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; _hoverArrow = -1; _hoverXemThem = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                int next = _dsAnh.Count > 1
                    ? (_rPrevImg.Contains(e.Location) ? 0 : (_rNextImg.Contains(e.Location) ? 1 : -1))
                    : -1;
                bool nextXemThem = _biCatTomTat && _rXemThem.Contains(e.Location);
                if (next != _hoverArrow || nextXemThem != _hoverXemThem)
                {
                    _hoverArrow = next;
                    _hoverXemThem = nextXemThem;
                    Invalidate();
                }
                base.OnMouseMove(e);
            }

            public void KhoaSauCanhBao()
            {
                _daKhoaClick = true;
                _btnDoc.Enabled = false;
                Cursor = Cursors.Default;
                Invalidate();
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    if (_daBiGo && _daKhoaClick)
                        return;
                    if (_dsAnh.Count > 1 && _rPrevImg.Contains(e.Location))
                    {
                        _anhIdx = (_anhIdx - 1 + _dsAnh.Count) % _dsAnh.Count;
                        Invalidate();
                        return;
                    }
                    if (_dsAnh.Count > 1 && _rNextImg.Contains(e.Location))
                    {
                        _anhIdx = (_anhIdx + 1) % _dsAnh.Count;
                        Invalidate();
                        return;
                    }
                    _onDoc();
                    return;
                }
                base.OnMouseClick(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                TinhChieuCao(Width);
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.Nen);

                var rCard = new RectangleF(1.0f, 1.0f, Width - 2.5f, Height - 2.5f);
                using var path = AppTheme.DuongBoGoc(rCard, this.Px(12));
                using (var b = new SolidBrush(_daBiGo ? Color.FromArgb(245, 247, 250) : AppTheme.NenTrang)) g.FillPath(b, path);
                using (var pen = new Pen(_daBiGo ? AppTheme.Vien : (_hover ? AppTheme.ChinhSang : AppTheme.VienO), !_daBiGo && _hover ? 1.5f : 1.25f))
                    g.DrawPath(pen, path);

                int pad = this.Px(20);
                int wIn = Math.Max(this.Px(200), Width - pad * 2);

                // 1) Header: Avatar + Tac gia an danh + Role + Thoi gian + Tag chu de
                bool laBs = _bai.AuthorRole.Contains("Bác sĩ", StringComparison.OrdinalIgnoreCase);
                var rAv = new Rectangle(pad, this.Px(16), this.Px(36), this.Px(36));
                using (var bAv = new SolidBrush(_daBiGo ? Color.FromArgb(148, 163, 184) : (laBs ? Color.FromArgb(15, 118, 110) : AppTheme.Chinh)))
                    g.FillEllipse(bAv, rAv);
                TextRenderer.DrawText(g, LayChuDau(_bai.AuthorName, laBs), FontTagNho, rAv, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                int xRightPill = Width - pad;
                if (_daBiGo)
                {
                    const string goTxt = "Đã bị gỡ";
                    int wGo = TextRenderer.MeasureText(g, goTxt, FontTagNho, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(16);
                    var rGo = new Rectangle(xRightPill - wGo, this.Px(18), wGo, this.Px(24));
                    using (var pGo = AppTheme.DuongBoGoc(rGo, this.Px(6)))
                    using (var bGo = new SolidBrush(Color.FromArgb(254, 226, 226)))
                        g.FillPath(bGo, pGo);
                    TextRenderer.DrawText(g, goTxt, FontTagNho, rGo, Color.FromArgb(185, 28, 28),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    xRightPill = rGo.Left - this.Px(8);
                }
                int wCat = TextRenderer.MeasureText(g, _bai.Category, FontTagNho, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(16);
                var rCat = new Rectangle(xRightPill - wCat, this.Px(18), wCat, this.Px(24));
                using (var pCat = AppTheme.DuongBoGoc(rCat, this.Px(6)))
                using (var bCat = new SolidBrush(_daBiGo ? Color.FromArgb(226, 232, 240) : AppTheme.ChipXanh))
                    g.FillPath(bCat, pCat);
                TextRenderer.DrawText(g, _bai.Category, FontTagNho, rCat, _daBiGo ? Color.FromArgb(100, 116, 139) : AppTheme.Chinh,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                xRightPill = rCat.Left - this.Px(8);

                if (_bai.Status == HealthCornerStatus.Scheduled && _bai.ScheduledAt.HasValue)
                {
                    string henTxt = $"Hẹn đăng: {_bai.ScheduledAt.Value:dd/MM/yyyy HH:mm}";
                    int wHen = TextRenderer.MeasureText(g, henTxt, FontTagNho, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(16);
                    var rHen = new Rectangle(xRightPill - wHen, this.Px(18), wHen, this.Px(24));
                    using (var pHen = AppTheme.DuongBoGoc(rHen, this.Px(6)))
                    using (var bHen = new SolidBrush(Color.FromArgb(255, 247, 237)))
                        g.FillPath(bHen, pHen);
                    TextRenderer.DrawText(g, henTxt, FontTagNho, rHen, Color.FromArgb(180, 83, 9),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    xRightPill = rHen.Left - this.Px(8);
                }

                int xText = rAv.Right + this.Px(10);
                int wAuthorName = TextRenderer.MeasureText(g, _bai.AuthorName, FontTacGia, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(4);
                int maxAuthorW = Math.Max(80, xRightPill - xText);
                TextRenderer.DrawText(g, _bai.AuthorName, FontTacGia,
                    new Rectangle(xText, this.Px(14), Math.Min(wAuthorName, maxAuthorW), this.Px(20)),
                    AppTheme.TieuDeMau, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                string roleTxt = string.IsNullOrWhiteSpace(_bai.AuthorRole) ? "Quản trị viên" : _bai.AuthorRole;
                int xRole = xText + Math.Min(wAuthorName, maxAuthorW) + this.Px(4);
                int wRole = TextRenderer.MeasureText(g, roleTxt, FontTagNho, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(12);
                if (xRole + wRole < xRightPill)
                {
                    var rRole = new Rectangle(xRole, this.Px(15), wRole, this.Px(18));
                    using (var pRole = AppTheme.DuongBoGoc(rRole, this.Px(4)))
                    using (var bRole = new SolidBrush(laBs ? AppTheme.ChipMint : AppTheme.ChipXanh))
                        g.FillPath(bRole, pRole);
                    TextRenderer.DrawText(g, roleTxt, FontTagNho, rRole, laBs ? Color.FromArgb(15, 118, 110) : AppTheme.Chinh,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }

                string timeTxt = _bai.Status == HealthCornerStatus.Published
                    ? (_bai.PublishedAt.HasValue
                        ? _bai.PublishedAt.Value.ToString("dd/MM/yyyy · HH:mm")
                        : "Bản nháp giao diện cục bộ (chưa gửi máy chủ)")
                    : "Đang chờ tới giờ lên sóng";
                TextRenderer.DrawText(g, timeTxt, AppTheme.ChuNho,
                    new Rectangle(xText, this.Px(35), Math.Max(80, xRightPill - xText), this.Px(18)),
                    AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                // 2) Tieu de + Tom tat
                int y = this.Px(64);
                ChuThoang.Ve(g, _bai.Title, FontTieuDeBai, new Rectangle(pad, y, wIn, _hTitle), AppTheme.TieuDeMau, this.Px(3), 0);
                y += _hTitle + this.Px(8);

                ChuThoang.Ve(g, _tomTatHienThi, AppTheme.ChuThuong, new Rectangle(pad, y, wIn, _hSummary), AppTheme.Chu, this.Px(4), 0);
                if (_biCatTomTat && !_rXemThem.IsEmpty)
                {
                    TextRenderer.DrawText(g, "Xem thêm", FontXemThem, _rXemThem,
                        _hoverXemThem ? AppTheme.ChinhSang : AppTheme.Chinh,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }

                // 3) Khung anh Carousel (neu co)
                if (_dsAnh.Count > 0 && _hImg > 0 && _rImg.Width > 20)
                {
                    var anh = _dsAnh[Math.Clamp(_anhIdx, 0, _dsAnh.Count - 1)].Anh;
                    using var pImg = AppTheme.DuongBoGoc(_rImg, this.Px(10));
                    using (var bBg = new SolidBrush(Color.FromArgb(248, 250, 252))) g.FillPath(bBg, pImg);
                    var stImg = g.Save();
                    g.SetClip(pImg, CombineMode.Intersect);

                    int padImg = this.Px(4);
                    int aw = Math.Max(20, _rImg.Width - padImg * 2);
                    int ah = Math.Max(20, _rImg.Height - padImg * 2);
                    float scale = Math.Min(aw / (float)Math.Max(1, anh.Width), ah / (float)Math.Max(1, anh.Height));
                    int dw = Math.Max(1, (int)MathF.Round(anh.Width * scale));
                    int dh = Math.Max(1, (int)MathF.Round(anh.Height * scale));
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(anh, new Rectangle(_rImg.X + (_rImg.Width - dw) / 2, _rImg.Y + (_rImg.Height - dh) / 2, dw, dh));

                    if (_dsAnh.Count > 1)
                    {
                        VeNutMuiTenTron(g, _rPrevImg, muiTenTrai: true, hover: _hoverArrow == 0, nenToi: false);
                        VeNutMuiTenTron(g, _rNextImg, muiTenTrai: false, hover: _hoverArrow == 1, nenToi: false);
                        VeDemVaChamAnh(g, this, _rImg, _anhIdx, _dsAnh.Count, veCham: true);
                    }
                    VeNguonAnh(g, this, _rImg, _bai.ImageSource, coChamGiua: _dsAnh.Count > 1);

                    g.Restore(stImg);
                    using var penImg = new Pen(AppTheme.Vien, 1f);
                    g.DrawPath(penImg, pImg);
                }

                // 4) Nguon tham khao day du phia tren chan the + nut thao tac ben duoi
                int yFootLine = Height - this.Px(50);
                int wSrc = Math.Max(100, Width - pad * 2);
                int hSrc = Math.Max(this.Px(20), Math.Min(yFootLine - _ySource - this.Px(4), _hSource));
                if (hSrc > 0)
                {
                    ChuThoang.Ve(g, _srcText, AppTheme.ChuNho,
                        new Rectangle(pad, _ySource, wSrc, hSrc), AppTheme.ChuPhu, this.Px(3), 0);
                }

                using (var penSep = new Pen(AppTheme.Vien, 1f))
                    g.DrawLine(penSep, pad, yFootLine, Width - pad, yFootLine);
            }
        }

        private sealed class HopThoaiPhongToAnh : Form
        {
            private readonly List<(Image Anh, bool SoHuu)> _dsAnh;
            private readonly CanvasPhongTo _canvas;
            private int _idx;

            private HopThoaiPhongToAnh(string tieuDe, HealthCornerArticle bai, int startIdx, IWin32Window? owner)
            {
                Rectangle workArea = (owner is Control c ? Screen.FromControl(c) : Screen.PrimaryScreen)?.WorkingArea
                    ?? new Rectangle(0, 0, 1280, 720);

                _dsAnh = TaiDanhSachAnhBaiViet(bai);
                _idx = _dsAnh.Count > 0 ? Math.Clamp(startIdx, 0, _dsAnh.Count - 1) : 0;

                Text = tieuDe;
                AutoScaleMode = AutoScaleMode.None;
                StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                KeyPreview = true;
                BackColor = Color.FromArgb(15, 23, 42);

                int chromeH = SystemInformation.CaptionHeight + SystemInformation.FixedFrameBorderSize.Height * 2 + this.Px(36);
                int wDlg = Math.Min(this.Px(920), Math.Max(this.Px(540), workArea.Width - this.Px(56)));
                int hDlg = Math.Min(this.Px(720), Math.Max(this.Px(420), workArea.Height - chromeH));

                _canvas = new CanvasPhongTo(() => _dsAnh.Count > 0 ? _dsAnh[_idx].Anh : null, () => _dsAnh.Count, () => _idx, bai.ImageSource)
                {
                    Dock = DockStyle.Fill
                };
                _canvas.PrevClick += () => ChuyenAnh(-1);
                _canvas.NextClick += () => ChuyenAnh(1);

                var pnlFoot = new Panel
                {
                    Dock = DockStyle.Bottom,
                    Height = this.Px(52),
                    BackColor = Color.FromArgb(30, 41, 59)
                };

                var btnDong = new FlatButton
                {
                    Text = "Đóng",
                    Kieu = KieuNut.Chinh,
                    BanKinhBo = 8,
                    Font = AppTheme.ChuNut,
                    Bounds = new Rectangle(wDlg - this.Px(20) - this.Px(112), this.Px(7), this.Px(112), this.Px(38))
                };
                btnDong.Click += (_, _) => Close();
                pnlFoot.Controls.Add(btnDong);

                Controls.Add(_canvas);
                Controls.Add(pnlFoot);
                ClientSize = new Size(wDlg, hDlg);
                AcceptButton = btnDong;
                CancelButton = btnDong;
                Shown += (_, _) => _canvas.Focus();

                KeyDown += (_, e) =>
                {
                    if (_dsAnh.Count > 1 && e.KeyCode == Keys.Left) { ChuyenAnh(-1); e.Handled = true; }
                    else if (_dsAnh.Count > 1 && e.KeyCode == Keys.Right) { ChuyenAnh(1); e.Handled = true; }
                    else if (e.KeyCode is Keys.Add or Keys.Oemplus) { _canvas.ZoomBy(0.35f); e.Handled = true; }
                    else if (e.KeyCode is Keys.Subtract or Keys.OemMinus) { _canvas.ZoomBy(-0.35f); e.Handled = true; }
                    else if (e.KeyCode is Keys.D0 or Keys.NumPad0) { _canvas.ResetZoom(); e.Handled = true; }
                };
            }

            private void ChuyenAnh(int delta)
            {
                if (_dsAnh.Count <= 1) return;
                _idx = (_idx + delta + _dsAnh.Count) % _dsAnh.Count;
                _canvas.ResetZoom();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    foreach (var (anh, soHuu) in _dsAnh)
                    {
                        if (soHuu) anh.Dispose();
                    }
                    _dsAnh.Clear();
                }
                base.Dispose(disposing);
            }

            public static void Hien(IWin32Window? owner, string tieuDe, HealthCornerArticle bai, int startIdx = 0)
            {
                using var dlg = new HopThoaiPhongToAnh(tieuDe, bai, startIdx, owner);
                if (owner != null) dlg.ShowDialog(owner);
                else dlg.ShowDialog();
            }

            private sealed class CanvasPhongTo : Control
            {
                private readonly Func<Image?> _getImg;
                private readonly Func<int> _getCount;
                private readonly Func<int> _getIdx;
                private readonly string? _imageSource;
                private int _hover = -1; // -1 none, 0 prev, 1 next, 2 zoom+, 3 zoom-, 4 reset
                private float _zoom = 1.0f;
                private float _panX;
                private float _panY;
                private bool _dragging;
                private Point _dragLast;

                public event Action? PrevClick;
                public event Action? NextClick;

                public CanvasPhongTo(Func<Image?> getImg, Func<int> getCount, Func<int> getIdx, string? imageSource)
                {
                    _getImg = getImg;
                    _getCount = getCount;
                    _getIdx = getIdx;
                    _imageSource = imageSource;
                    BackColor = Color.FromArgb(15, 23, 42);
                    Cursor = Cursors.Hand;
                    TabStop = true;
                    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                             ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
                }

                private Rectangle RPrev => _getCount() > 1
                    ? new Rectangle(this.Px(18), (Height - this.Px(46)) / 2, this.Px(46), this.Px(46))
                    : Rectangle.Empty;

                private Rectangle RNext => _getCount() > 1
                    ? new Rectangle(Width - this.Px(18) - this.Px(46), (Height - this.Px(46)) / 2, this.Px(46), this.Px(46))
                    : Rectangle.Empty;

                private int SzZ => this.Px(36);
                private int GapZ => this.Px(8);
                private Rectangle RZoomReset => new(Width - this.Px(16) - SzZ, this.Px(14), SzZ, SzZ);
                private Rectangle RZoomOut => new(RZoomReset.Left - GapZ - SzZ, this.Px(14), SzZ, SzZ);
                private Rectangle RZoomIn => new(RZoomOut.Left - GapZ - SzZ, this.Px(14), SzZ, SzZ);

                public void ZoomBy(float delta)
                {
                    _zoom = Math.Clamp(_zoom + delta, 1.0f, 3.5f);
                    if (_zoom <= 1.01f)
                    {
                        _zoom = 1.0f;
                        _panX = 0f;
                        _panY = 0f;
                    }
                    UpdateCursor();
                    Invalidate();
                }

                public void ResetZoom()
                {
                    _zoom = 1.0f;
                    _panX = 0f;
                    _panY = 0f;
                    _dragging = false;
                    UpdateCursor();
                    Invalidate();
                }

                private void UpdateCursor()
                {
                    if (_hover >= 0) Cursor = Cursors.Hand;
                    else Cursor = _zoom > 1.01f ? Cursors.SizeAll : Cursors.Default;
                }

                private int HitButton(Point pt)
                {
                    if (RZoomIn.Contains(pt)) return 2;
                    if (RZoomOut.Contains(pt)) return 3;
                    if (RZoomReset.Contains(pt)) return 4;
                    if (_getCount() > 1 && RPrev.Contains(pt)) return 0;
                    if (_getCount() > 1 && RNext.Contains(pt)) return 1;
                    return -1;
                }

                protected override void OnMouseLeave(EventArgs e)
                {
                    _hover = -1;
                    _dragging = false;
                    UpdateCursor();
                    Invalidate();
                    base.OnMouseLeave(e);
                }

                protected override void OnMouseDown(MouseEventArgs e)
                {
                    if (!Focused) Focus();
                    if (e.Button == MouseButtons.Left && HitButton(e.Location) < 0 && _zoom > 1.01f)
                    {
                        _dragging = true;
                        _dragLast = e.Location;
                    }
                    base.OnMouseDown(e);
                }

                protected override void OnMouseUp(MouseEventArgs e)
                {
                    if (_dragging) _dragging = false;
                    base.OnMouseUp(e);
                }

                protected override void OnMouseMove(MouseEventArgs e)
                {
                    if (_dragging)
                    {
                        _panX += e.X - _dragLast.X;
                        _panY += e.Y - _dragLast.Y;
                        _dragLast = e.Location;
                        Invalidate();
                        base.OnMouseMove(e);
                        return;
                    }

                    int next = HitButton(e.Location);
                    if (next != _hover)
                    {
                        _hover = next;
                        UpdateCursor();
                        Invalidate();
                    }
                    base.OnMouseMove(e);
                }

                protected override void OnMouseClick(MouseEventArgs e)
                {
                    if (e.Button == MouseButtons.Left)
                    {
                        int btn = HitButton(e.Location);
                        if (btn == 0) { PrevClick?.Invoke(); return; }
                        if (btn == 1) { NextClick?.Invoke(); return; }
                        if (btn == 2) { ZoomBy(0.35f); return; }
                        if (btn == 3) { ZoomBy(-0.35f); return; }
                        if (btn == 4) { ResetZoom(); return; }
                    }
                    base.OnMouseClick(e);
                }

                protected override void OnMouseDoubleClick(MouseEventArgs e)
                {
                    if (e.Button == MouseButtons.Left && HitButton(e.Location) < 0)
                    {
                        if (_zoom > 1.05f) ResetZoom();
                        else { _zoom = 2.0f; UpdateCursor(); Invalidate(); }
                        return;
                    }
                    base.OnMouseDoubleClick(e);
                }

                protected override void OnMouseWheel(MouseEventArgs e)
                {
                    ZoomBy(e.Delta > 0 ? 0.25f : -0.25f);
                    base.OnMouseWheel(e);
                }

                protected override void OnPaint(PaintEventArgs e)
                {
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.FromArgb(15, 23, 42));

                    var anh = _getImg();
                    int total = _getCount();
                    int idx = _getIdx();
                    if (anh != null)
                    {
                        int padH = total > 1 ? this.Px(78) : this.Px(22);
                        int padV = this.Px(24);
                        int aw = Math.Max(40, Width - padH * 2);
                        int ah = Math.Max(40, Height - padV * 2);
                        float baseScale = Math.Min(aw / (float)Math.Max(1, anh.Width), ah / (float)Math.Max(1, anh.Height));
                        float dw = Math.Max(1f, anh.Width * baseScale * _zoom);
                        float dh = Math.Max(1f, anh.Height * baseScale * _zoom);

                        float maxPanX = Math.Max(0f, (dw - Math.Max(40, Width - this.Px(36))) / 2f);
                        float maxPanY = Math.Max(0f, (dh - Math.Max(40, Height - this.Px(32))) / 2f);
                        _panX = Math.Clamp(_panX, -maxPanX, maxPanX);
                        _panY = Math.Clamp(_panY, -maxPanY, maxPanY);

                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(anh, new RectangleF((Width - dw) / 2f + _panX, (Height - dh) / 2f + _panY, dw, dh));
                    }

                    if (total > 1)
                    {
                        VeNutMuiTenTron(g, RPrev, muiTenTrai: true, hover: _hover == 0, nenToi: true);
                        VeNutMuiTenTron(g, RNext, muiTenTrai: false, hover: _hover == 1, nenToi: true);
                        VeDemVaChamAnh(g, this, ClientRectangle, idx, total, veCham: true, demBenTrai: true);
                    }

                    VeNutZoomFacebook(g);
                    VeNguonAnh(g, this, ClientRectangle, _imageSource, coChamGiua: total > 1, dangMoPhongTo: true);
                }

                private void VeNutZoomFacebook(Graphics g)
                {
                    if (_zoom > 1.01f)
                    {
                        string pct = $"{MathF.Round(_zoom * 100f):0}%";
                        int wPct = TextRenderer.MeasureText(g, pct, FontTagNho, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(14);
                        var rPct = new Rectangle(RZoomIn.Left - this.Px(8) - wPct, RZoomIn.Top + this.Px(6), wPct, this.Px(24));
                        using var pPct = AppTheme.DuongBoGoc(rPct, this.Px(12));
                        using var bPct = new SolidBrush(Color.FromArgb(190, 30, 41, 59));
                        g.FillPath(bPct, pPct);
                        TextRenderer.DrawText(g, pct, FontTagNho, rPct, Color.White,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    }

                    VeNutTronKinhLup(g, RZoomIn, loai: 0, hover: _hover == 2, enabled: _zoom < 3.49f);
                    VeNutTronKinhLup(g, RZoomOut, loai: 1, hover: _hover == 3, enabled: _zoom > 1.01f);
                    VeNutTronKinhLup(g, RZoomReset, loai: 2, hover: _hover == 4, enabled: _zoom > 1.01f);
                }

                private static void VeNutTronKinhLup(Graphics g, Rectangle r, int loai, bool hover, bool enabled)
                {
                    if (r.IsEmpty) return;
                    Color bg = hover && enabled ? Color.FromArgb(235, 51, 65, 85) : Color.FromArgb(190, 30, 41, 59);
                    Color bd = hover && enabled ? Color.FromArgb(235, 255, 255, 255) : Color.FromArgb(120, 148, 163, 184);
                    Color fg = enabled ? Color.White : Color.FromArgb(115, 148, 163, 184);

                    using (var b = new SolidBrush(bg)) g.FillEllipse(b, r);
                    using (var p = new Pen(bd, 1.2f)) g.DrawEllipse(p, r);

                    using var pen = new Pen(fg, Math.Max(1.6f, r.Width * 0.055f))
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round,
                        LineJoin = LineJoin.Round
                    };

                    if (loai == 0 || loai == 1)
                    {
                        float d = r.Width * 0.38f;
                        float cx = r.X + r.Width * 0.44f;
                        float cy = r.Y + r.Height * 0.44f;
                        g.DrawEllipse(pen, cx - d / 2f, cy - d / 2f, d, d);
                        float hStart = d * 0.36f;
                        float hEnd = r.Width * 0.27f;
                        g.DrawLine(pen, cx + hStart, cy + hStart, cx + hEnd, cy + hEnd);

                        float plusLen = d * 0.27f;
                        g.DrawLine(pen, cx - plusLen, cy, cx + plusLen, cy);
                        if (loai == 0)
                            g.DrawLine(pen, cx, cy - plusLen, cx, cy + plusLen);
                    }
                    else
                    {
                        float pad = r.Width * 0.28f;
                        float leg = r.Width * 0.14f;
                        float l = r.Left + pad, t = r.Top + pad, ri = r.Right - pad, bo = r.Bottom - pad;
                        g.DrawLines(pen, new[] { new PointF(l, t + leg), new PointF(l, t), new PointF(l + leg, t) });
                        g.DrawLines(pen, new[] { new PointF(ri - leg, t), new PointF(ri, t), new PointF(ri, t + leg) });
                        g.DrawLines(pen, new[] { new PointF(l, bo - leg), new PointF(l, bo), new PointF(l + leg, bo) });
                        g.DrawLines(pen, new[] { new PointF(ri - leg, bo), new PointF(ri, bo), new PointF(ri, bo - leg) });
                    }
                }
            }
        }

        private sealed class HopThoaiSoanBaiGocSucKhoe : Form
        {
            private const long MaxImageBytes = 2L * 1024 * 1024;
            private const int MaxImagesPerPost = 5;

            private sealed class AnhSoanItem
            {
                public Image Anh { get; }
                public bool SoHuu { get; }
                public string Path { get; }
                public byte[]? Bytes { get; }

                public AnhSoanItem(Image anh, bool soHuu, string path, byte[]? bytes)
                {
                    Anh = anh;
                    SoHuu = soHuu;
                    Path = path;
                    Bytes = bytes;
                }
            }

            private readonly HealthCornerArticle? _baiCu;
            private readonly string _authorName;
            private readonly string _authorRole;
            private readonly string _authorUsername;
            private readonly Rectangle _workArea;

            private readonly KhungCuonMuot _cuonBody = new();
            private readonly PanelMuot _pnlInner = new();

            private readonly Label _lblTieuDeInp = new();
            private readonly ONhapBoGoc _txtTieuDe = new() { MaxLength = 200, PlaceholderText = "Nhập tiêu đề bài viết sức khỏe..." };
            private readonly Label _lblChuDeInp = new();
            private readonly Panel _pnlComboWrap = new();
            private readonly ComboBox _cboChuDe = new();
            private readonly Label _lblTomTatInp = new();
            private readonly ONhapBoGoc _txtTomTat = new() { MaxLength = 400, PlaceholderText = "Để trống nếu muốn tự trích ~150 ký tự đầu của nội dung..." };
            private readonly Label _lblNoiDungInp = new();
            private readonly ONhapBoGoc _txtNoiDung = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, MaxLength = 6000, PlaceholderText = "Nhập nội dung chi tiết bài viết (hỗ trợ xuống dòng nhiều đoạn)..." };
            private readonly Label _lblNguonInp = new();
            private readonly ONhapBoGoc _txtNguon = new() { MaxLength = 200, PlaceholderText = "VD: https://www.who.int hoặc https://moh.gov.vn" };

            private readonly Label _lblAnhInp = new();
            private readonly FlatButton _btnChonAnh = new();
            private readonly FlatButton _btnGoAnh = new();
            private readonly Label _lblTenAnh = new();
            private readonly Panel _pnlPreview = new();
            private readonly PictureBox _picPreview = new();
            private readonly FlatButton _btnPrevPreview = new();
            private readonly FlatButton _btnNextPreview = new();
            private readonly Label _lblNguonAnhInp = new();
            private readonly ONhapBoGoc _txtNguonAnh = new() { MaxLength = 120, PlaceholderText = "Nguồn ảnh (tùy chọn, VD: Thông Tin Chính Phủ, ParentLab...)" };
            private readonly List<AnhSoanItem> _anhItems = new();
            private int _previewIdx;

            private readonly Label _lblLichInp = new();
            private readonly RadioButton _rbDangNgay = new();
            private readonly RadioButton _rbHenGio = new();
            private readonly OChonNgayBoGoc _dtNgayHen = new();
            private readonly OChonBoGoc _cboGioHen = new();
            private readonly OChonBoGoc _cboPhutHen = new();
            private readonly Label _lblLoi = new();
            private readonly FlatButton _btnHuy = new();
            private readonly FlatButton _btnLuu = new();
            private bool _dangBoTri;

            public HealthCornerArticle? BaiKetQua { get; private set; }

            public HopThoaiSoanBaiGocSucKhoe(
                HealthCornerArticle? baiCu,
                IReadOnlyList<string> chuDeGoiY,
                string authorName,
                string authorRole,
                string authorUsername)
            {
                _baiCu = baiCu;
                _authorName = authorName;
                _authorRole = authorRole;
                _authorUsername = authorUsername;
                _workArea = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);

                Text = baiCu == null ? "Tạo bài viết Góc sức khỏe" : "Chỉnh sửa bài viết Góc sức khỏe";
                AutoScaleMode = AutoScaleMode.None;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                StartPosition = FormStartPosition.CenterParent;
                BackColor = AppTheme.NenTrang;
                Font = AppTheme.ChuThuong;

                int wDlg = Math.Min(this.Px(700), Math.Max(this.Px(520), _workArea.Width - this.Px(48)));
                int chromeH = SystemInformation.CaptionHeight + SystemInformation.FixedFrameBorderSize.Height * 2 + this.Px(40);
                int maxClientH = Math.Max(this.Px(460), Math.Min(this.Px(720), _workArea.Height - chromeH));
                int hHead = this.Px(64);
                int hFoot = this.Px(58);
                int pad = this.Px(22);

                var pnlHead = new Panel { Dock = DockStyle.Top, Height = hHead, BackColor = AppTheme.Chinh };
                pnlHead.Paint += (_, e) =>
                {
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    int szIc = this.Px(24);
                    LucideIcons.Draw(g, LucideIconKind.BookOpen, new RectangleF(pad, (hHead - szIc) / 2f, szIc, szIc), Color.White, 2.0f);
                    TextRenderer.DrawText(g, Text, AppTheme.ChuTieuDeThe,
                        new Rectangle(pad + this.Px(34), this.Px(10), wDlg - pad * 2 - this.Px(40), this.Px(24)),
                        Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(g, "Soạn nội dung chia sẻ kiến thức sức khỏe, đính kèm tối đa 5 ảnh (≤ 2 MB/ảnh) và hẹn lịch đăng.", AppTheme.ChuNho,
                        new Rectangle(pad + this.Px(34), this.Px(34), wDlg - pad * 2 - this.Px(40), this.Px(20)),
                        Color.FromArgb(219, 234, 254), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                };

                _cuonBody.Dock = DockStyle.Fill;
                _cuonBody.BackColor = AppTheme.NenTrang;
                _pnlInner.BackColor = AppTheme.NenTrang;
                _cuonBody.Controls.Add(_pnlInner);

                void InitLabel(Label lbl, string text)
                {
                    lbl.AutoSize = false;
                    lbl.UseMnemonic = false;
                    lbl.Text = text;
                    lbl.Font = AppTheme.ChuNhoDam;
                    lbl.ForeColor = AppTheme.TieuDeMau;
                    lbl.BackColor = AppTheme.NenTrang;
                    _pnlInner.Controls.Add(lbl);
                }

                InitLabel(_lblTieuDeInp, "Tiêu đề bài viết *");
                _pnlInner.Controls.Add(_txtTieuDe);

                InitLabel(_lblChuDeInp, "Chủ đề / Tag * (chọn có sẵn hoặc tự gõ chủ đề mới)");
                _pnlComboWrap.BackColor = AppTheme.NenTrang;
                _pnlComboWrap.Paint += (_, e) =>
                {
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using var p = AppTheme.DuongBoGoc(new RectangleF(0.8f, 0.8f, _pnlComboWrap.Width - 2f, _pnlComboWrap.Height - 2f), this.Px(8));
                    using var pen = new Pen(_cboChuDe.Focused ? AppTheme.ChinhSang : Color.FromArgb(180, 196, 214), _cboChuDe.Focused ? 1.6f : 1.25f);
                    g.DrawPath(pen, p);
                };
                _cboChuDe.DropDownStyle = ComboBoxStyle.DropDown;
                _cboChuDe.FlatStyle = FlatStyle.Flat;
                _cboChuDe.Font = AppTheme.ChuThuong;
                _cboChuDe.BackColor = AppTheme.NenTrang;
                _cboChuDe.ForeColor = AppTheme.Chu;
                foreach (var cd in chuDeGoiY)
                    _cboChuDe.Items.Add(cd);
                _cboChuDe.GotFocus += (_, _) => _pnlComboWrap.Invalidate();
                _cboChuDe.LostFocus += (_, _) => _pnlComboWrap.Invalidate();
                _pnlComboWrap.Controls.Add(_cboChuDe);
                _pnlInner.Controls.Add(_pnlComboWrap);

                InitLabel(_lblTomTatInp, "Tóm tắt ngắn (tùy chọn)");
                _pnlInner.Controls.Add(_txtTomTat);

                InitLabel(_lblNoiDungInp, "Nội dung bài viết *");
                _pnlInner.Controls.Add(_txtNoiDung);

                InitLabel(_lblNguonInp, "Nguồn tham khảo (https://) *");
                _pnlInner.Controls.Add(_txtNguon);

                // Row anh minh hoa
                InitLabel(_lblAnhInp, $"Ảnh minh họa (tùy chọn · tối đa {MaxImagesPerPost} ảnh, PNG/JPG ≤ 2 MB)");
                _btnChonAnh.Text = "Chọn ảnh";
                _btnChonAnh.Kieu = KieuNut.Vien;
                _btnChonAnh.BanKinhBo = 8;
                _btnChonAnh.LucideIcon = LucideIconKind.Plus;
                _btnChonAnh.Font = AppTheme.ChuNhoDam;
                _btnChonAnh.Click += (_, _) => ChonAnhMinhHoa();

                _btnGoAnh.Text = "Gỡ ảnh";
                _btnGoAnh.Kieu = KieuNut.DoSang;
                _btnGoAnh.BanKinhBo = 8;
                _btnGoAnh.LucideIcon = LucideIconKind.Trash2;
                _btnGoAnh.Font = AppTheme.ChuNhoDam;
                _btnGoAnh.Click += (_, _) => GoAnhDangXem();

                _lblTenAnh.AutoSize = false;
                _lblTenAnh.AutoEllipsis = true;
                _lblTenAnh.UseMnemonic = false;
                _lblTenAnh.Font = AppTheme.ChuNho;
                _lblTenAnh.ForeColor = AppTheme.ChuPhu;
                _lblTenAnh.BackColor = AppTheme.NenTrang;
                _lblTenAnh.TextAlign = ContentAlignment.MiddleLeft;
                _pnlInner.Controls.AddRange(new Control[] { _btnChonAnh, _btnGoAnh, _lblTenAnh });

                // Khung xem truoc anh co vien bo goc + mui ten < > (chi hien khi >= 1 anh)
                _pnlPreview.BackColor = Color.FromArgb(248, 250, 252);
                _pnlPreview.Visible = false;
                _pnlPreview.Paint += (_, e) =>
                {
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using var p = AppTheme.DuongBoGoc(new RectangleF(0.6f, 0.6f, _pnlPreview.Width - 1.8f, _pnlPreview.Height - 1.8f), this.Px(8));
                    using (var b = new SolidBrush(Color.FromArgb(248, 250, 252))) g.FillPath(b, p);
                    using (var pen = new Pen(Color.FromArgb(203, 213, 225), 1.25f)) g.DrawPath(pen, p);
                };
                _picPreview.BackColor = Color.FromArgb(248, 250, 252);
                _picPreview.SizeMode = PictureBoxSizeMode.Zoom;

                _btnPrevPreview.Text = "<";
                _btnPrevPreview.Kieu = KieuNut.Vien;
                _btnPrevPreview.BanKinhBo = 16;
                _btnPrevPreview.Font = AppTheme.ChuNut;
                _btnPrevPreview.Click += (_, _) => ChuyenPreview(-1);

                _btnNextPreview.Text = ">";
                _btnNextPreview.Kieu = KieuNut.Vien;
                _btnNextPreview.BanKinhBo = 16;
                _btnNextPreview.Font = AppTheme.ChuNut;
                _btnNextPreview.Click += (_, _) => ChuyenPreview(1);

                _pnlPreview.Controls.AddRange(new Control[] { _picPreview, _btnPrevPreview, _btnNextPreview });
                _pnlInner.Controls.Add(_pnlPreview);

                InitLabel(_lblNguonAnhInp, "Nguồn ảnh minh họa (tùy chọn)");
                _pnlInner.Controls.Add(_txtNguonAnh);

                // Row lich dang bai + menu chon ngay/gio/phut ro rang
                InitLabel(_lblLichInp, "Lịch đăng bài");
                _rbDangNgay.Text = "Đăng ngay";
                _rbDangNgay.Font = AppTheme.ChuDam;
                _rbDangNgay.ForeColor = AppTheme.Chu;
                _rbDangNgay.BackColor = AppTheme.NenTrang;
                _rbDangNgay.AutoSize = true;

                _rbHenGio.Text = "Hẹn giờ đăng";
                _rbHenGio.Font = AppTheme.ChuDam;
                _rbHenGio.ForeColor = AppTheme.Chu;
                _rbHenGio.BackColor = AppTheme.NenTrang;
                _rbHenGio.AutoSize = true;

                var gios = Enumerable.Range(0, 24).Select(h => $"{h:00} giờ").ToArray();
                var phuts = Enumerable.Range(0, 60).Select(m => $"{m:00} phút").ToArray();
                DateTime macDinhHen = DateTime.Now.AddMinutes(2);
                _cboGioHen.DatDanhSach(gios, Math.Clamp(macDinhHen.Hour, 0, 23));
                _cboPhutHen.DatDanhSach(phuts, Math.Clamp(macDinhHen.Minute, 0, 59));
                _dtNgayHen.Value = macDinhHen.Date;

                void SyncScheduleState()
                {
                    bool hen = _rbHenGio.Checked;
                    _dtNgayHen.Visible = hen;
                    _cboGioHen.Visible = hen;
                    _cboPhutHen.Visible = hen;
                    _btnLuu.Text = hen
                        ? (_baiCu == null ? "Lưu lịch đăng" : "Cập nhật lịch")
                        : (_baiCu == null ? "Tạo bài viết" : "Lưu thay đổi");
                    BoTriForm();
                }
                _rbDangNgay.CheckedChanged += (_, _) => SyncScheduleState();
                _rbHenGio.CheckedChanged += (_, _) => SyncScheduleState();
                _pnlInner.Controls.AddRange(new Control[] { _rbDangNgay, _rbHenGio, _dtNgayHen, _cboGioHen, _cboPhutHen });

                _lblLoi.AutoSize = false;
                _lblLoi.UseMnemonic = false;
                _lblLoi.Font = AppTheme.ChuNhoDam;
                _lblLoi.ForeColor = AppTheme.Loi;
                _lblLoi.BackColor = AppTheme.NenTrang;
                _pnlInner.Controls.Add(_lblLoi);

                // Nap du lieu neu Sua bai
                if (baiCu != null)
                {
                    _txtTieuDe.Text = baiCu.Title;
                    _cboChuDe.Text = baiCu.Category;
                    _txtTomTat.Text = baiCu.Summary;
                    _txtNoiDung.Text = baiCu.Content;
                    _txtNguon.Text = baiCu.Source;
                    _txtNguonAnh.Text = baiCu.ImageSource ?? string.Empty;

                    var anhCuList = TaiDanhSachAnhBaiViet(baiCu);
                    for (int i = 0; i < anhCuList.Count; i++)
                    {
                        string pItem = (baiCu.ImagePaths != null && i < baiCu.ImagePaths.Count)
                            ? baiCu.ImagePaths[i]
                            : (baiCu.ImagePath ?? $"ảnh-{i + 1}");
                        byte[]? bItem = (baiCu.ImageBytesList != null && i < baiCu.ImageBytesList.Count)
                            ? baiCu.ImageBytesList[i]
                            : (i == 0 ? baiCu.ImageBytes : null);
                        _anhItems.Add(new AnhSoanItem(anhCuList[i].Anh, anhCuList[i].SoHuu, pItem, bItem));
                    }

                    if (baiCu.Status == HealthCornerStatus.Scheduled)
                    {
                        _rbHenGio.Checked = true;
                        DateTime dt = (baiCu.ScheduledAt.HasValue && baiCu.ScheduledAt.Value > DateTime.Now)
                            ? baiCu.ScheduledAt.Value
                            : DateTime.Now.AddMinutes(2);
                        _dtNgayHen.Value = dt.Date;
                        _cboGioHen.SelectedIndex = Math.Clamp(dt.Hour, 0, 23);
                        _cboPhutHen.SelectedIndex = Math.Clamp(dt.Minute, 0, 59);
                    }
                    else
                    {
                        _rbDangNgay.Checked = true;
                    }
                }
                else
                {
                    if (_cboChuDe.Items.Count > 0) _cboChuDe.SelectedIndex = 0;
                    _rbDangNgay.Checked = true;
                }

                // Footer co dinh
                var pnlFoot = new Panel { Dock = DockStyle.Bottom, Height = hFoot, BackColor = AppTheme.NenTrang };
                pnlFoot.Paint += (_, e) =>
                {
                    using var p = new Pen(AppTheme.Vien, 1.2f);
                    e.Graphics.DrawLine(p, 0, 0, pnlFoot.Width, 0);
                };

                int wBtnLuu = this.Px(148);
                int wBtnHuy = this.Px(96);
                int yBtn = (hFoot - this.Px(38)) / 2;

                _btnLuu.Kieu = KieuNut.Chinh;
                _btnLuu.BanKinhBo = 8;
                _btnLuu.Font = AppTheme.ChuNut;
                _btnLuu.Bounds = new Rectangle(wDlg - pad - wBtnLuu, yBtn, wBtnLuu, this.Px(38));
                _btnLuu.Click += (_, _) => XuLyXacNhan();

                _btnHuy.Text = "Hủy";
                _btnHuy.Kieu = KieuNut.Vien;
                _btnHuy.BanKinhBo = 8;
                _btnHuy.Font = AppTheme.ChuNut;
                _btnHuy.Bounds = new Rectangle(_btnLuu.Left - this.Px(10) - wBtnHuy, yBtn, wBtnHuy, this.Px(38));
                _btnHuy.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

                SyncScheduleState();
                pnlFoot.Controls.AddRange(new Control[] { _btnHuy, _btnLuu });

                Controls.Add(_cuonBody);
                Controls.Add(pnlHead);
                Controls.Add(pnlFoot);

                ClientSize = new Size(wDlg, maxClientH);
                _cuonBody.Resize += (_, _) => BoTriForm();
                CapNhatTrangThaiAnh();
                BoTriForm();

                AcceptButton = _btnLuu;
                CancelButton = _btnHuy;
                Shown += (_, _) =>
                {
                    _cuonBody.AutoScrollPosition = Point.Empty;
                    int cx = Math.Clamp(Left, _workArea.Left + 8, Math.Max(_workArea.Left + 8, _workArea.Right - Width - 8));
                    int cy = Math.Clamp(Top, _workArea.Top + 8, Math.Max(_workArea.Top + 8, _workArea.Bottom - Height - 8));
                    Location = new Point(cx, cy);
                };
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    foreach (var it in _anhItems)
                    {
                        if (it.SoHuu) it.Anh.Dispose();
                    }
                    _anhItems.Clear();
                }
                base.Dispose(disposing);
            }

            private void BoTriForm()
            {
                if (IsDisposed || _dangBoTri) return;
                _dangBoTri = true;
                try
                {
                    int wBody = Math.Max(this.Px(400), _cuonBody.ClientSize.Width > 0 ? _cuonBody.ClientSize.Width : ClientSize.Width);
                    int pad = this.Px(22);
                    int wScroll = Math.Max(this.Px(340), wBody - pad * 2 - SystemInformation.VerticalScrollBarWidth - this.Px(4));
                    int y = this.Px(14);

                    _lblTieuDeInp.Bounds = new Rectangle(pad, y, wScroll, this.Px(20));
                    y += this.Px(22);
                    _txtTieuDe.Bounds = new Rectangle(pad, y, wScroll, this.Px(38));
                    y = _txtTieuDe.Bottom + this.Px(10);

                    _lblChuDeInp.Bounds = new Rectangle(pad, y, wScroll, this.Px(20));
                    y += this.Px(22);
                    _pnlComboWrap.Bounds = new Rectangle(pad, y, wScroll, this.Px(36));
                    _cboChuDe.Bounds = new Rectangle(this.Px(10), this.Px(5), wScroll - this.Px(20), this.Px(26));
                    y = _pnlComboWrap.Bottom + this.Px(10);

                    _lblTomTatInp.Bounds = new Rectangle(pad, y, wScroll, this.Px(20));
                    y += this.Px(22);
                    _txtTomTat.Bounds = new Rectangle(pad, y, wScroll, this.Px(38));
                    y = _txtTomTat.Bottom + this.Px(10);

                    _lblNoiDungInp.Bounds = new Rectangle(pad, y, wScroll, this.Px(20));
                    y += this.Px(22);
                    _txtNoiDung.Bounds = new Rectangle(pad, y, wScroll, this.Px(120));
                    y = _txtNoiDung.Bottom + this.Px(10);

                    _lblNguonInp.Bounds = new Rectangle(pad, y, wScroll, this.Px(20));
                    y += this.Px(22);
                    _txtNguon.Bounds = new Rectangle(pad, y, wScroll, this.Px(38));
                    y = _txtNguon.Bottom + this.Px(12);

                    // Phan chon anh & xem truoc nam GỌN o giua, KHONG de khoang trong thua khi khong co anh
                    _lblAnhInp.Bounds = new Rectangle(pad, y, wScroll, this.Px(20));
                    y += this.Px(22);
                    _btnChonAnh.Bounds = new Rectangle(pad, y, this.Px(116), this.Px(34));
                    int xLblAnh = _btnChonAnh.Right + this.Px(10);
                    if (_btnGoAnh.Visible)
                    {
                        _btnGoAnh.Bounds = new Rectangle(_btnChonAnh.Right + this.Px(8), y, this.Px(96), this.Px(34));
                        xLblAnh = _btnGoAnh.Right + this.Px(10);
                    }
                    _lblTenAnh.Bounds = new Rectangle(xLblAnh, y, Math.Max(80, pad + wScroll - xLblAnh), this.Px(34));
                    y = _btnChonAnh.Bottom + this.Px(8);

                    if (_anhItems.Count > 0)
                    {
                        _pnlPreview.Visible = true;
                        _lblNguonAnhInp.Visible = true;
                        _txtNguonAnh.Visible = true;
                        _pnlPreview.Bounds = new Rectangle(pad, y, wScroll, this.Px(148));
                        bool nhieuAnh = _anhItems.Count > 1;
                        _btnPrevPreview.Visible = nhieuAnh;
                        _btnNextPreview.Visible = nhieuAnh;
                        if (nhieuAnh)
                        {
                            _btnPrevPreview.Bounds = new Rectangle(this.Px(10), (_pnlPreview.Height - this.Px(32)) / 2, this.Px(32), this.Px(32));
                            _btnNextPreview.Bounds = new Rectangle(_pnlPreview.Width - this.Px(10) - this.Px(32), (_pnlPreview.Height - this.Px(32)) / 2, this.Px(32), this.Px(32));
                            _picPreview.Bounds = new Rectangle(_btnPrevPreview.Right + this.Px(8), this.Px(8), Math.Max(80, _pnlPreview.Width - this.Px(100)), _pnlPreview.Height - this.Px(16));
                        }
                        else
                        {
                            _picPreview.Bounds = new Rectangle(this.Px(10), this.Px(8), _pnlPreview.Width - this.Px(20), _pnlPreview.Height - this.Px(16));
                        }
                        y = _pnlPreview.Bottom + this.Px(10);
                        _lblNguonAnhInp.Bounds = new Rectangle(pad, y, wScroll, this.Px(20));
                        y += this.Px(22);
                        _txtNguonAnh.Bounds = new Rectangle(pad, y, wScroll, this.Px(36));
                        y = _txtNguonAnh.Bottom + this.Px(12);
                    }
                    else
                    {
                        _pnlPreview.Visible = false;
                        _lblNguonAnhInp.Visible = false;
                        _txtNguonAnh.Visible = false;
                        y += this.Px(4);
                    }

                    // Phan lich dang bai ngay duoi phan anh voi menu Ngay / Gio / Phut
                    _lblLichInp.Bounds = new Rectangle(pad, y, wScroll, this.Px(20));
                    y += this.Px(24);
                    _rbDangNgay.Location = new Point(pad, y + this.Px(4));
                    _rbHenGio.Location = new Point(pad + this.Px(124), y + this.Px(4));
                    y += this.Px(32);

                    if (_rbHenGio.Checked)
                    {
                        _dtNgayHen.Bounds = new Rectangle(pad, y, this.Px(158), this.Px(36));
                        _cboGioHen.Bounds = new Rectangle(_dtNgayHen.Right + this.Px(10), y, this.Px(118), this.Px(36));
                        _cboPhutHen.Bounds = new Rectangle(_cboGioHen.Right + this.Px(10), y, this.Px(124), this.Px(36));
                        y += this.Px(44);
                    }

                    _lblLoi.Bounds = new Rectangle(pad, y, wScroll, this.Px(28));
                    int hTong = _lblLoi.Bottom + this.Px(12);

                    _cuonBody.CapNhatKhungCuon(_pnlInner, 0, Math.Max(this.Px(400), wBody - SystemInformation.VerticalScrollBarWidth - this.Px(2)), hTong);
                }
                finally
                {
                    _dangBoTri = false;
                }
            }

            private void CapNhatTrangThaiAnh()
            {
                if (_anhItems.Count == 0)
                {
                    _picPreview.Image = null;
                    _btnGoAnh.Visible = false;
                    _lblTenAnh.Text = "Chưa chọn ảnh minh họa";
                    _previewIdx = 0;
                    return;
                }

                _previewIdx = Math.Clamp(_previewIdx, 0, _anhItems.Count - 1);
                var cur = _anhItems[_previewIdx];
                _picPreview.Image = cur.Anh;
                _btnGoAnh.Visible = true;
                string ten = Path.GetFileName(cur.Path.Replace("asset:", string.Empty));
                _lblTenAnh.Text = _anhItems.Count == 1
                    ? ten
                    : $"{_anhItems.Count} ảnh · Đang xem {_previewIdx + 1}/{_anhItems.Count}: {ten}";
            }

            private void ChuyenPreview(int delta)
            {
                if (_anhItems.Count <= 1) return;
                _previewIdx = (_previewIdx + delta + _anhItems.Count) % _anhItems.Count;
                CapNhatTrangThaiAnh();
            }

            private void ChonAnhMinhHoa()
            {
                _lblLoi.Text = string.Empty;
                using var ofd = new OpenFileDialog
                {
                    Title = "Chọn ảnh minh họa bài viết (PNG/JPG)",
                    Filter = "Ảnh minh họa (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg",
                    Multiselect = true
                };
                if (ofd.ShowDialog(this) != DialogResult.OK) return;

                foreach (string filePath in ofd.FileNames)
                {
                    if (_anhItems.Count >= MaxImagesPerPost)
                    {
                        _lblLoi.Text = $"Chỉ đính kèm tối đa {MaxImagesPerPost} ảnh cho mỗi bài viết.";
                        break;
                    }
                    try
                    {
                        var fi = new FileInfo(filePath);
                        if (!fi.Exists) continue;
                        if (fi.Length > MaxImageBytes)
                        {
                            _lblLoi.Text = $"Ảnh \"{fi.Name}\" vượt quá 2 MB ({SupportAdminClientService.DinhDangKichThuoc(fi.Length)}).";
                            continue;
                        }

                        byte[] bytes = File.ReadAllBytes(fi.FullName);
                        using var ms = new MemoryStream(bytes);
                        using var tmp = Image.FromStream(ms);
                        var cloned = new Bitmap(tmp);
                        _anhItems.Add(new AnhSoanItem(cloned, true, fi.Name, bytes));
                        _previewIdx = _anhItems.Count - 1;
                    }
                    catch (Exception ex)
                    {
                        _lblLoi.Text = $"Không đọc được ảnh: {ex.Message}";
                    }
                }

                CapNhatTrangThaiAnh();
                BoTriForm();
            }

            private void GoAnhDangXem()
            {
                if (_anhItems.Count == 0) return;
                int idx = Math.Clamp(_previewIdx, 0, _anhItems.Count - 1);
                var rm = _anhItems[idx];
                _picPreview.Image = null;
                if (rm.SoHuu) rm.Anh.Dispose();
                _anhItems.RemoveAt(idx);
                _previewIdx = Math.Clamp(idx, 0, Math.Max(0, _anhItems.Count - 1));
                CapNhatTrangThaiAnh();
                BoTriForm();
            }

            private void XuLyXacNhan()
            {
                _lblLoi.Text = string.Empty;
                string tieuDe = _txtTieuDe.Text.Trim();
                string chuDe = (_cboChuDe.Text ?? string.Empty).Trim();
                string noiDung = _txtNoiDung.Text.Trim();
                string tomTat = _txtTomTat.Text.Trim();
                string nguon = _txtNguon.Text.Trim();

                if (string.IsNullOrWhiteSpace(tieuDe))
                {
                    _lblLoi.Text = "Vui lòng nhập tiêu đề bài viết.";
                    _txtTieuDe.Focus();
                    return;
                }
                if (string.IsNullOrWhiteSpace(chuDe))
                {
                    _lblLoi.Text = "Vui lòng chọn hoặc nhập chủ đề bài viết.";
                    _cboChuDe.Focus();
                    return;
                }
                if (string.IsNullOrWhiteSpace(noiDung))
                {
                    _lblLoi.Text = "Vui lòng nhập nội dung bài viết.";
                    _txtNoiDung.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(tomTat))
                {
                    string flat = noiDung.Replace("\r\n", " ").Replace("\n", " ").Trim();
                    tomTat = flat.Length > 150 ? flat[..150].TrimEnd() + "..." : flat;
                }

                if (!HealthShared.Validation.BaiVietValidator.ValidateArticleContent(
                    tieuDe, tomTat, noiDung, nguon, out _, out string loiBaiViet))
                {
                    _lblLoi.Text = loiBaiViet;
                    if (string.IsNullOrWhiteSpace(nguon) || !nguon.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                        _txtNguon.Focus();
                    else if (tieuDe.Length is < HealthShared.Validation.BaiVietValidator.TitleMinLength or > HealthShared.Validation.BaiVietValidator.TitleMaxLength)
                        _txtTieuDe.Focus();
                    else
                        _txtNoiDung.Focus();
                    return;
                }

                bool henGio = _rbHenGio.Checked;
                int gio = Math.Clamp(_cboGioHen.SelectedIndex, 0, 23);
                int phut = Math.Clamp(_cboPhutHen.SelectedIndex, 0, 59);
                DateTime thoiGianHen = _dtNgayHen.Value.Date.AddHours(gio).AddMinutes(phut);
                if (henGio && thoiGianHen <= DateTime.Now)
                {
                    _lblLoi.Text = "Thời gian hẹn đăng phải lớn hơn thời điểm hiện tại.";
                    return;
                }

                var paths = _anhItems.Select(x => x.Path).ToList();
                bool tatCaCoBytes = _anhItems.Count > 0 && _anhItems.All(x => x.Bytes != null && x.Bytes.Length > 0);
                var bytesList = tatCaCoBytes
                    ? _anhItems.Select(x => x.Bytes!).ToList()
                    : null;

                string? firstPath = paths.Count > 0 ? paths[0] : null;
                byte[]? firstBytes = _anhItems.Count > 0 ? _anhItems[0].Bytes : null;
                string rawNguonAnh = _txtNguonAnh.Text.Trim();
                string? imageSource = _anhItems.Count > 0 && !string.IsNullOrWhiteSpace(rawNguonAnh) ? rawNguonAnh : null;

                BaiKetQua = new HealthCornerArticle(
                    _baiCu?.ArticleId ?? 0,
                    tieuDe,
                    chuDe,
                    tomTat,
                    noiDung,
                    nguon,
                    firstPath,
                    firstBytes,
                    _baiCu?.AuthorName ?? _authorName,
                    _baiCu?.AuthorRole ?? _authorRole,
                    henGio ? null : (_baiCu?.Status == HealthCornerStatus.Published && _baiCu.PublishedAt.HasValue ? _baiCu.PublishedAt : DateTime.Now),
                    henGio ? thoiGianHen : null,
                    henGio ? HealthCornerStatus.Scheduled : HealthCornerStatus.Published,
                    paths.Count > 0 ? paths : null,
                    bytesList,
                    string.IsNullOrWhiteSpace(_baiCu?.AuthorUsername) ? _authorUsername : _baiCu!.AuthorUsername,
                    imageSource);

                DialogResult = DialogResult.OK;
                Close();
            }
        }
    }
}
