using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text;
using System.Windows.Forms;
using HealthClient.Services;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Man 10: Huong dan so cuu theo trieu chung (hoac so cuu chung) & The QR thong tin y te 4 muc
    /// (Nhom mau, Tien su di ung, Benh nen, Thuoc dang dung — khong kem SDT nguoi than).
    /// Ho tro cuon noi dung + giu co dinh chan trang tren moi kich thuoc man hinh.
    /// </summary>
    internal sealed class HopThoaiCanhBaoYTe : Form
    {
        private readonly int _mucNguyHiemGoc;
        private readonly bool _laCheDo115;
        private readonly string _tenTrieuChungGoc;
        private readonly string _huongDanSoCuuChung;
        private readonly string? _trangThaiBaoDongAdmin;
        private readonly HoSoSucKhoeTomTat _hoSo;
        private readonly IReadOnlyList<TrieuChungItem> _dsTrieuChungNguyHiem;
        private readonly Rectangle _workArea;
        private TheBoGocPanel _cardPrintable = new();
        private QrPreviewPanel? _qrPanel;

        internal sealed class MucChonTinhTrang
        {
            public TrieuChungItem? TrieuChung { get; }
            public string HienThi { get; }

            public MucChonTinhTrang(TrieuChungItem? trieuChung, string hienThi)
            {
                TrieuChung = trieuChung;
                HienThi = hienThi;
            }

            public override string ToString() => HienThi;
        }

        private static string Chuan(string? s) =>
            string.IsNullOrWhiteSpace(s) ? "Chưa có dữ liệu" : s.Trim();

        private static Rectangle LayVungLamViec(IWin32Window? owner, Rectangle? overrideWorkArea = null)
        {
            if (overrideWorkArea.HasValue) return overrideWorkArea.Value;
            if (owner is Control oc)
                return Screen.FromControl(oc).WorkingArea;
            return Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        }

        private HopThoaiCanhBaoYTe(
            int mucNguyHiem,
            string tenTrieuChung,
            string huongDanSoCuu,
            HoSoSucKhoeTomTat hoSo,
            bool laCheDo115 = false,
            string? trangThaiBaoDongAdmin = null,
            IWin32Window? owner = null,
            Rectangle? overrideWorkArea = null,
            IReadOnlyList<TrieuChungItem>? dsTrieuChungNguyHiem = null,
            int? trieuChungMacDinhId = null)
        {
            _mucNguyHiemGoc = Math.Clamp(mucNguyHiem, 1, 2);
            _laCheDo115 = laCheDo115;
            _tenTrieuChungGoc = string.IsNullOrWhiteSpace(tenTrieuChung) ? "Hướng dẫn sơ cứu chung" : tenTrieuChung.Trim();
            _huongDanSoCuuChung = string.IsNullOrWhiteSpace(huongDanSoCuu)
                ? HuongDanKhanCap115
                : huongDanSoCuu.Trim();
            _trangThaiBaoDongAdmin = trangThaiBaoDongAdmin;
            _hoSo = hoSo;
            _dsTrieuChungNguyHiem = dsTrieuChungNguyHiem ?? Array.Empty<TrieuChungItem>();
            _workArea = LayVungLamViec(owner, overrideWorkArea);

            bool laMuc2 = _laCheDo115 || _mucNguyHiemGoc >= 2;
            Text = _laCheDo115
                ? "Hỗ trợ Khẩn cấp 115 – Sơ cứu & Thẻ QR y tế"
                : (laMuc2
                    ? "Cảnh báo Mức 2 (Nguy hiểm cao) – Sơ cứu & Thông tin QR"
                    : "Cảnh báo Mức 1 (Tiềm ẩn nguy cơ) – Sơ cứu & Thông tin QR");
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = AppTheme.Nen;
            Font = AppTheme.ChuThuong;
            DoubleBuffered = true;

            int pad = this.Px(16);
            int wDlg = Math.Min(this.Px(740), Math.Max(this.Px(500), _workArea.Width - this.Px(40)));
            int wContentBase = wDlg - pad * 2;
            int hFooter = this.Px(56);
            int chromeH = SystemInformation.CaptionHeight + SystemInformation.FixedFrameBorderSize.Height * 2 + this.Px(36);
            int ownerCapH = owner is Form ofrm && ofrm.Height > 0 ? Math.Max(this.Px(380), ofrm.Height - chromeH) : int.MaxValue;
            int maxClientH = Math.Max(this.Px(360), Math.Min(Math.Min(this.Px(580), _workArea.Height - chromeH), ownerCapH));

            Color bgAlert = _laCheDo115
                ? Color.FromArgb(220, 38, 38)
                : (laMuc2 ? Color.FromArgb(254, 242, 242) : Color.FromArgb(255, 247, 237));
            Color bdAlert = _laCheDo115
                ? Color.FromArgb(185, 28, 28)
                : (laMuc2 ? Color.FromArgb(220, 38, 38) : Color.FromArgb(234, 88, 12));
            Color fgAlert = _laCheDo115
                ? Color.White
                : (laMuc2 ? AppTheme.Loi : Color.FromArgb(154, 52, 18));
            Color icAlertColor = _laCheDo115 ? Color.White : bdAlert;

            string tieuDeMuc = _laCheDo115
                ? "HÃY DÙNG ĐIỆN THOẠI GỌI NGAY, ĐỪNG CHỜ ADMIN"
                : (laMuc2
                    ? "CẢNH BÁO MỨC 2 – NGUY HIỂM CAO (Khuyến cáo đến ngay bệnh viện gần nhất)"
                    : "CẢNH BÁO MỨC 1 – TIỀM ẨN NGUY CƠ (Nên đến bệnh viện / cơ sở y tế gần nhất kiểm tra)");
            string chiTietMuc = _laCheDo115
                ? "Khi có dấu hiệu nguy hiểm tính mạng (nôn ra máu, đau thắt ngực, khó thở dữ dội, méo miệng/yếu nửa người, bất tỉnh), hãy dùng điện thoại cá nhân gọi ngay 115 và xuất trình mã QR 4 thông tin y tế bên dưới."
                : (laMuc2
                    ? "Dấu hiệu ghi nhận thuộc nhóm nguy cơ nặng, cần được bác sĩ đánh giá trực tiếp tại khoa cấp cứu hoặc bệnh viện gần nhất càng sớm càng tốt. Hệ thống không tự động gọi 115."
                    : "Triệu chứng cần được theo dõi sát diễn tiến và thăm khám sớm tại cơ sở y tế hoặc bệnh viện gần nhất để loại trừ biến chứng nặng.");

            string nhomMau = Chuan(_hoSo.NhomMau);
            string diUng = Chuan(_hoSo.DiUngThuoc);
            string benhNen = Chuan(_hoSo.BenhNen);
            string thuocDangDung = Chuan(_hoSo.ThuocDangDung);
            string qrPayload =
                "THONG TIN Y TE KHAN CAP 115\n" +
                $"1. Nhom mau: {nhomMau}\n" +
                $"2. Tien su di ung: {diUng}\n" +
                $"3. Benh nen: {benhNen}\n" +
                $"4. Thuoc dang dung: {thuocDangDung}";

            TrieuChungItem? tcDangChon = trieuChungMacDinhId.HasValue
                ? _dsTrieuChungNguyHiem.FirstOrDefault(t => t.Id == trieuChungMacDinhId.Value)
                : null;

            string LayTenTieuDeHienTai() =>
                tcDangChon != null ? $"Triệu chứng đang chọn: {tcDangChon.Ten}" : _tenTrieuChungGoc;

            string LayNoiDungSoCuuHienTai() =>
                tcDangChon != null && !string.IsNullOrWhiteSpace(tcDangChon.HuongDanSoCuu)
                    ? tcDangChon.HuongDanSoCuu
                    : _huongDanSoCuuChung;

            string LayNhanMucHienTai() =>
                tcDangChon != null
                    ? (tcDangChon.MucNguyHiem >= 2 ? "Mức 2 · Nguy hiểm cao" : "Mức 1 · Tiềm ẩn nguy cơ")
                    : (_laCheDo115 ? "Sơ cứu chung 115" : (laMuc2 ? "Mức 2 · Nguy hiểm cao" : "Mức 1 · Tiềm ẩn nguy cơ"));

            var bodyScroll = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Nen,
                AutoScroll = true,
                TabStop = false
            };
            bodyScroll.HorizontalScroll.Enabled = false;
            bodyScroll.HorizontalScroll.Visible = false;

            TheBoGocPanel? cardSoCuu = null;
            BadgeMucControl? badgeMucSoCuu = null;
            Label? lblTitleSoCuu = null;
            Label? lblTieuDeTrieuChung = null;
            DoanChuThoang? lblNoiDungSoCuu = null;
            HopChonTrieuChungControl? cboTinhTrang = null;
            TheBoGocPanel? pnlTrangThaiAdmin = null;
            bool dangCapNhatLayout = false;

            int TinhChieuCaoVaBoTri(int wContent)
            {
                dangCapNhatLayout = true;
                try
                {
                    foreach (Control old in bodyScroll.Controls) old.Dispose();
                    bodyScroll.Controls.Clear();
                    _cardPrintable = new TheBoGocPanel();
                    _qrPanel = null;
                    pnlTrangThaiAdmin = null;

                    int y = this.Px(10);

                    // 1) Dai canh bao do phia tren cung
                    int wAlertTxt = wContent - this.Px(64);
                    int hChiTietMuc = ChuThoang.DoCao(chiTietMuc, AppTheme.ChuDoc, wAlertTxt, this.Px(3), 0);
                    int hAlert = Math.Max(this.Px(64), this.Px(32) + hChiTietMuc + this.Px(8));

                    var pnlAlert = new TheBoGocPanel
                    {
                        BackColor = AppTheme.Nen,
                        Bounds = new Rectangle(pad, y, wContent, hAlert)
                    };
                    pnlAlert.Paint += (_, e) =>
                    {
                        var g = e.Graphics;
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        using var path = AppTheme.DuongBoGoc(new RectangleF(1f, 1f, pnlAlert.Width - 2.5f, pnlAlert.Height - 2.5f), this.Px(10));
                        using (var b = new SolidBrush(bgAlert)) g.FillPath(b, path);
                        using (var pen = new Pen(bdAlert, 1.5f)) g.DrawPath(pen, path);

                        int szIc = this.Px(24);
                        LucideIcons.Draw(g, LucideIconKind.TriangleAlert,
                            new RectangleF(this.Px(14), this.Px(14), szIc, szIc), icAlertColor, 2.2f);
                    };
                    pnlAlert.Controls.Add(new Label
                    {
                        AutoSize = false,
                        UseMnemonic = false,
                        Font = AppTheme.ChuDam,
                        ForeColor = fgAlert,
                        BackColor = bgAlert,
                        Text = tieuDeMuc,
                        Bounds = new Rectangle(this.Px(48), this.Px(10), wAlertTxt, this.Px(22))
                    });
                    pnlAlert.Controls.Add(new DoanChuThoang
                    {
                        Font = AppTheme.ChuDoc,
                        ForeColor = fgAlert,
                        BackColor = bgAlert,
                        Text = chiTietMuc,
                        GianDongPx = this.Px(3),
                        Bounds = new Rectangle(this.Px(48), this.Px(33), wAlertTxt, hAlert - this.Px(40))
                    });
                    bodyScroll.Controls.Add(pnlAlert);
                    y = pnlAlert.Bottom + this.Px(8);

                    // 2) Card Huong dan so cuu co chon trieu chung cu the HOAC so cuu chung (ca 2 tinh huong: o mot minh & co nguoi ben canh)
                    bool coBoChon = _dsTrieuChungNguyHiem.Count > 0;
                    int wSoCuuTxt = wContent - this.Px(32);
                    string badgeTxt = LayNhanMucHienTai();
                    badgeMucSoCuu = new BadgeMucControl();
                    bool muc2Band = (tcDangChon?.MucNguyHiem ?? _mucNguyHiemGoc) >= 2 || (_laCheDo115 && tcDangChon == null);
                    badgeMucSoCuu.CapNhat(
                        badgeTxt,
                        muc2Band ? Color.FromArgb(185, 28, 28) : Color.FromArgb(154, 52, 18),
                        muc2Band ? Color.FromArgb(254, 226, 226) : Color.FromArgb(255, 247, 237));
                    int wBadge = badgeMucSoCuu.DoRongLyTuong(this.DpiScale());
                    string ndSoCuu = LayNoiDungSoCuuHienTai();
                    int hSoCuu = ChuThoang.DoCao(ndSoCuu, AppTheme.ChuDoc, wSoCuuTxt, this.Px(4), this.Px(3));

                    int yNoiDungSoCuuStart = coBoChon ? this.Px(100) : this.Px(60);
                    int hCardSoCuu = Math.Max(this.Px(118), yNoiDungSoCuuStart + hSoCuu + this.Px(12));

                    cardSoCuu = new TheBoGocPanel
                    {
                        BackColor = AppTheme.NenTrang,
                        Bounds = new Rectangle(pad, y, wContent, hCardSoCuu)
                    };
                    cardSoCuu.Paint += (_, e) =>
                    {
                        var g = e.Graphics;
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        using var path = AppTheme.DuongBoGoc(new RectangleF(0.8f, 0.8f, cardSoCuu.Width - 2f, cardSoCuu.Height - 2f), this.Px(10));
                        using (var b = new SolidBrush(AppTheme.NenTrang)) g.FillPath(b, path);
                        using (var pen = new Pen(Color.FromArgb(203, 213, 225), 1.3f)) g.DrawPath(pen, path);
                    };
                    lblTitleSoCuu = new Label
                    {
                        AutoSize = false,
                        UseMnemonic = false,
                        Font = AppTheme.ChuTieuDeThe,
                        ForeColor = AppTheme.TieuDeMau,
                        BackColor = AppTheme.NenTrang,
                        Text = _laCheDo115 ? "Hướng dẫn sơ cứu khẩn cấp (trong lúc chờ 115)" : "Hướng dẫn sơ cứu cơ bản (tham khảo)",
                        Bounds = new Rectangle(this.Px(16), this.Px(10), Math.Max(this.Px(160), wContent - wBadge - this.Px(44)), this.Px(26))
                    };
                    cardSoCuu.Controls.Add(lblTitleSoCuu);

                    badgeMucSoCuu.Bounds = new Rectangle(wContent - this.Px(16) - wBadge, this.Px(10), wBadge, this.Px(24));
                    cardSoCuu.Controls.Add(badgeMucSoCuu);
                    badgeMucSoCuu.BringToFront();

                    if (coBoChon)
                    {
                        var lblChon = new Label
                        {
                            AutoSize = false,
                            UseMnemonic = false,
                            Font = AppTheme.ChuNhoDam,
                            ForeColor = AppTheme.ChuPhu,
                            BackColor = AppTheme.NenTrang,
                            Text = "Tình trạng đang gặp:",
                            TextAlign = ContentAlignment.MiddleLeft,
                            Bounds = new Rectangle(this.Px(16), this.Px(40), this.Px(134), this.Px(34))
                        };
                        cardSoCuu.Controls.Add(lblChon);

                        var itemsChon = new List<MucChonTinhTrang>
                        {
                            new(null, "Chưa rõ / Không có trong danh sách — Xem sơ cứu chung")
                        };
                        int selIdx = 0;
                        foreach (var tc in _dsTrieuChungNguyHiem)
                        {
                            int mucHien = Math.Clamp(tc.MucNguyHiem, 1, 2);
                            itemsChon.Add(new MucChonTinhTrang(tc, $"[Mức {mucHien}] {tc.Ten}"));
                            if (tcDangChon != null && tc.Id == tcDangChon.Id)
                                selIdx = itemsChon.Count - 1;
                        }

                        cboTinhTrang = new HopChonTrieuChungControl(itemsChon, selIdx)
                        {
                            Bounds = new Rectangle(this.Px(152), this.Px(39), Math.Max(this.Px(220), wContent - this.Px(168)), this.Px(36))
                        };
                        cboTinhTrang.ChonThayDoi += m =>
                        {
                            if (dangCapNhatLayout) return;
                            tcDangChon = m.TrieuChung;
                            CapNhatNoiDungSoCuuTaiCho(wContent);
                        };
                        cardSoCuu.Controls.Add(cboTinhTrang);

                        lblTieuDeTrieuChung = new Label
                        {
                            AutoSize = false,
                            UseMnemonic = false,
                            Font = AppTheme.ChuDam,
                            ForeColor = _laCheDo115 ? AppTheme.Loi : AppTheme.Chinh,
                            BackColor = AppTheme.NenTrang,
                            Text = LayTenTieuDeHienTai(),
                            Bounds = new Rectangle(this.Px(16), this.Px(78), wSoCuuTxt, this.Px(22))
                        };
                        cardSoCuu.Controls.Add(lblTieuDeTrieuChung);
                    }
                    else
                    {
                        lblTieuDeTrieuChung = new Label
                        {
                            AutoSize = false,
                            UseMnemonic = false,
                            Font = AppTheme.ChuDam,
                            ForeColor = _laCheDo115 ? AppTheme.Loi : AppTheme.Chinh,
                            BackColor = AppTheme.NenTrang,
                            Text = LayTenTieuDeHienTai(),
                            Bounds = new Rectangle(this.Px(16), this.Px(36), wSoCuuTxt, this.Px(22))
                        };
                        cardSoCuu.Controls.Add(lblTieuDeTrieuChung);
                    }

                    lblNoiDungSoCuu = new DoanChuThoang
                    {
                        Font = AppTheme.ChuDoc,
                        ForeColor = AppTheme.Chu,
                        BackColor = AppTheme.NenTrang,
                        Text = ndSoCuu,
                        GianDongPx = this.Px(4),
                        GianDoanPx = this.Px(3),
                        Bounds = new Rectangle(this.Px(16), yNoiDungSoCuuStart, wSoCuuTxt, hCardSoCuu - yNoiDungSoCuuStart - this.Px(10))
                    };
                    cardSoCuu.Controls.Add(lblNoiDungSoCuu);
                    bodyScroll.Controls.Add(cardSoCuu);
                    y = cardSoCuu.Bottom + this.Px(8);

                    // 3) Card 4 thong tin y te & Ma QR chuan ISO 18004 (KHONG co SDT nguoi than)
                    int qrBoxSize = this.Px(124);
                    int hCardQr = this.Px(166);
                    _cardPrintable = new TheBoGocPanel
                    {
                        BackColor = AppTheme.NenTrang,
                        Bounds = new Rectangle(pad, y, wContent, hCardQr)
                    };
                    _cardPrintable.Paint += (_, e) =>
                    {
                        var g = e.Graphics;
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        using var path = AppTheme.DuongBoGoc(new RectangleF(0.8f, 0.8f, _cardPrintable.Width - 2f, _cardPrintable.Height - 2f), this.Px(10));
                        using (var b = new SolidBrush(AppTheme.NenTrang)) g.FillPath(b, path);
                        using (var pen = new Pen(Color.FromArgb(203, 213, 225), 1.3f)) g.DrawPath(pen, path);
                    };

                    _cardPrintable.Controls.Add(new Label
                    {
                        AutoSize = false,
                        UseMnemonic = false,
                        Font = AppTheme.ChuTieuDeThe,
                        ForeColor = AppTheme.TieuDeMau,
                        BackColor = AppTheme.NenTrang,
                        Text = "Thẻ thông tin y tế nhanh & Mã QR (4 mục theo Hồ sơ cá nhân)",
                        Bounds = new Rectangle(this.Px(16), this.Px(8), wContent - this.Px(32), this.Px(24))
                    });

                    _qrPanel = new QrPreviewPanel(qrPayload)
                    {
                        Bounds = new Rectangle(wContent - this.Px(16) - qrBoxSize, this.Px(34), qrBoxSize, qrBoxSize)
                    };
                    _cardPrintable.Controls.Add(_qrPanel);

                    int wTable = _qrPanel.Left - this.Px(30);
                    int wColKey = this.Px(140);
                    int wColVal = Math.Max(this.Px(140), wTable - wColKey - this.Px(10));
                    (string Key, string Val, bool NhanManh)[] qrRows =
                    {
                        ("1. Nhóm máu", nhomMau, nhomMau != "Chưa có dữ liệu"),
                        ("2. Tiền sử dị ứng", diUng, diUng != "Chưa có dữ liệu"),
                        ("3. Bệnh nền", benhNen, benhNen != "Chưa có dữ liệu"),
                        ("4. Thuốc đang dùng", thuocDangDung, thuocDangDung != "Chưa có dữ liệu")
                    };

                    int yRow = this.Px(38);
                    int hRow = this.Px(29);
                    for (int i = 0; i < qrRows.Length; i++)
                    {
                        var (k, v, hasVal) = qrRows[i];
                        Color bgRow = i % 2 == 0 ? Color.FromArgb(248, 250, 252) : AppTheme.NenTrang;
                        var row = new Panel
                        {
                            BackColor = bgRow,
                            Bounds = new Rectangle(this.Px(16), yRow, wTable, hRow - this.Px(2))
                        };
                        row.Controls.Add(new Label
                        {
                            AutoSize = false,
                            UseMnemonic = false,
                            Font = AppTheme.ChuNhoDam,
                            ForeColor = AppTheme.ChuPhu,
                            BackColor = bgRow,
                            Text = k,
                            TextAlign = ContentAlignment.MiddleLeft,
                            Bounds = new Rectangle(this.Px(8), 0, wColKey, row.Height)
                        });
                        row.Controls.Add(new Label
                        {
                            AutoSize = false,
                            AutoEllipsis = true,
                            UseMnemonic = false,
                            Font = hasVal ? AppTheme.ChuDam : AppTheme.ChuThuong,
                            ForeColor = hasVal ? AppTheme.TieuDeMau : AppTheme.ChuMo,
                            BackColor = bgRow,
                            Text = v,
                            TextAlign = ContentAlignment.MiddleLeft,
                            Bounds = new Rectangle(wColKey + this.Px(10), 0, wColVal, row.Height)
                        });
                        _cardPrintable.Controls.Add(row);
                        yRow += hRow;
                    }

                    bodyScroll.Controls.Add(_cardPrintable);
                    y = _cardPrintable.Bottom + this.Px(8);

                    if (_laCheDo115 && !string.IsNullOrWhiteSpace(_trangThaiBaoDongAdmin))
                    {
                        bool laChongSpam = _trangThaiBaoDongAdmin.Contains("Chống spam", StringComparison.OrdinalIgnoreCase);
                        Color bgSt = laChongSpam ? Color.FromArgb(255, 247, 237) : Color.FromArgb(254, 242, 242);
                        Color bdSt = laChongSpam ? Color.FromArgb(234, 88, 12) : Color.FromArgb(220, 38, 38);
                        Color fgSt = laChongSpam ? Color.FromArgb(154, 52, 18) : Color.FromArgb(185, 28, 28);

                        int wStTxt = wContent - this.Px(24);
                        int hStTxt = ChuThoang.DoCao(_trangThaiBaoDongAdmin, AppTheme.ChuNhoDam, wStTxt, this.Px(3), 0);
                        int hSt = Math.Max(this.Px(32), hStTxt + this.Px(12));

                        pnlTrangThaiAdmin = new TheBoGocPanel
                        {
                            BackColor = AppTheme.Nen,
                            Bounds = new Rectangle(pad, y, wContent, hSt)
                        };
                        pnlTrangThaiAdmin.Paint += (_, e) =>
                        {
                            var g = e.Graphics;
                            g.SmoothingMode = SmoothingMode.AntiAlias;
                            using var p = AppTheme.DuongBoGoc(new RectangleF(0.8f, 0.8f, pnlTrangThaiAdmin.Width - 2f, pnlTrangThaiAdmin.Height - 2f), this.Px(8));
                            using (var b = new SolidBrush(bgSt)) g.FillPath(b, p);
                            using (var pen = new Pen(bdSt, 1.2f)) g.DrawPath(pen, p);
                        };
                        pnlTrangThaiAdmin.Controls.Add(new DoanChuThoang
                        {
                            Font = AppTheme.ChuNhoDam,
                            ForeColor = fgSt,
                            BackColor = bgSt,
                            Text = _trangThaiBaoDongAdmin,
                            GianDongPx = this.Px(3),
                            Bounds = new Rectangle(this.Px(12), this.Px(6), wStTxt, hSt - this.Px(12))
                        });
                        bodyScroll.Controls.Add(pnlTrangThaiAdmin);
                        y = pnlTrangThaiAdmin.Bottom + this.Px(8);
                    }

                    return y;
                }
                finally
                {
                    dangCapNhatLayout = false;
                }
            }

            void CapNhatNoiDungSoCuuTaiCho(int wContent)
            {
                if (cardSoCuu == null || badgeMucSoCuu == null || lblTieuDeTrieuChung == null || lblNoiDungSoCuu == null)
                    return;

                SuspendLayout();
                bodyScroll.SuspendLayout();
                cardSoCuu.SuspendLayout();
                try
                {
                    bodyScroll.AutoScrollPosition = Point.Empty;
                    bool coBoChon = _dsTrieuChungNguyHiem.Count > 0;
                    int wSoCuuTxt = wContent - this.Px(32);
                    string badgeTxt = LayNhanMucHienTai();
                    bool muc2Now = (tcDangChon?.MucNguyHiem ?? _mucNguyHiemGoc) >= 2 || (_laCheDo115 && tcDangChon == null);

                    badgeMucSoCuu.CapNhat(
                        badgeTxt,
                        muc2Now ? Color.FromArgb(185, 28, 28) : Color.FromArgb(154, 52, 18),
                        muc2Now ? Color.FromArgb(254, 226, 226) : Color.FromArgb(255, 247, 237));
                    int wBadge = badgeMucSoCuu.DoRongLyTuong(this.DpiScale());
                    if (lblTitleSoCuu != null)
                        lblTitleSoCuu.Width = Math.Max(this.Px(160), wContent - wBadge - this.Px(44));
                    badgeMucSoCuu.Bounds = new Rectangle(wContent - this.Px(16) - wBadge, this.Px(10), wBadge, this.Px(24));
                    badgeMucSoCuu.BringToFront();

                    lblTieuDeTrieuChung.Text = LayTenTieuDeHienTai();
                    string nd = LayNoiDungSoCuuHienTai();
                    int hSoCuu = ChuThoang.DoCao(nd, AppTheme.ChuDoc, wSoCuuTxt, this.Px(4), this.Px(3));
                    int yNd = coBoChon ? this.Px(100) : this.Px(60);
                    int hCardNew = Math.Max(this.Px(118), yNd + hSoCuu + this.Px(12));

                    cardSoCuu.Height = hCardNew;
                    lblNoiDungSoCuu.Text = nd;
                    lblNoiDungSoCuu.Bounds = new Rectangle(this.Px(16), yNd, wSoCuuTxt, hCardNew - yNd - this.Px(10));
                    lblNoiDungSoCuu.Invalidate();

                    int yNext = cardSoCuu.Bottom + this.Px(8);
                    _cardPrintable.Top = yNext;
                    yNext = _cardPrintable.Bottom + this.Px(8);
                    if (pnlTrangThaiAdmin != null)
                    {
                        pnlTrangThaiAdmin.Top = yNext;
                        yNext = pnlTrangThaiAdmin.Bottom + this.Px(8);
                    }

                    int yScrollTotal = yNext + this.Px(8);
                    int availBodyH = Math.Max(this.Px(120), maxClientH - hFooter);
                    bool canCuonMoi = yScrollTotal > availBodyH;
                    bodyScroll.AutoScroll = true;
                    bodyScroll.AutoScrollMinSize = canCuonMoi ? new Size(0, yScrollTotal) : Size.Empty;
                    int newClientH = Math.Min(yNext + hFooter, maxClientH);
                    if (ClientSize.Height != newClientH)
                        ClientSize = new Size(wDlg, newClientH);
                    if (Visible && !(StartPosition == FormStartPosition.Manual && Left < -1000))
                    {
                        int cx = Math.Clamp(Left, _workArea.Left + 8, Math.Max(_workArea.Left + 8, _workArea.Right - Width - 8));
                        int cy = Math.Clamp(Top, _workArea.Top + 8, Math.Max(_workArea.Top + 8, _workArea.Bottom - Height - 8));
                        Location = new Point(cx, cy);
                    }
                }
                finally
                {
                    cardSoCuu.ResumeLayout(true);
                    bodyScroll.ResumeLayout(true);
                    ResumeLayout(true);
                    bodyScroll.PerformLayout();
                }
            }

            // 4) Chan trang co dinh luon hien nut hanh dong tren moi man hinh
            int wHienTai = Math.Max(this.Px(420), wContentBase - SystemInformation.VerticalScrollBarWidth - this.Px(4));
            int hContentIdeal = TinhChieuCaoVaBoTri(wHienTai);
            int idealClientH = hContentIdeal + hFooter;
            int availBodyInit = Math.Max(this.Px(120), maxClientH - hFooter);
            bodyScroll.AutoScroll = true;
            bodyScroll.AutoScrollMinSize = hContentIdeal + this.Px(8) > availBodyInit
                ? new Size(0, hContentIdeal + this.Px(8))
                : Size.Empty;

            var pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = hFooter,
                BackColor = AppTheme.NenTrang
            };
            pnlFooter.Paint += (_, e) =>
            {
                using var pTop = new Pen(AppTheme.Vien, 1.2f);
                e.Graphics.DrawLine(pTop, 0, 0, pnlFooter.Width, 0);
            };

            int hBtn = this.Px(36);
            int yBtn = (hFooter - hBtn) / 2;
            int wBtnDong = this.Px(104);
            int wBtnLuu = this.Px(188);
            int wBtnCopy = this.Px(170);

            var btnDong = new FlatButton
            {
                Text = "Đóng",
                Kieu = KieuNut.Vien,
                BanKinhBo = 8,
                Font = AppTheme.ChuNut,
                Bounds = new Rectangle(wDlg - pad - wBtnDong, yBtn, wBtnDong, hBtn)
            };
            btnDong.Click += (_, _) => Close();

            var btnLuuAnh = new FlatButton
            {
                Text = "Lưu ảnh QR / In nhanh",
                Kieu = KieuNut.Chinh,
                BanKinhBo = 8,
                LucideIcon = LucideIconKind.QrCode,
                Font = AppTheme.ChuNut,
                Bounds = new Rectangle(btnDong.Left - this.Px(10) - wBtnLuu, yBtn, wBtnLuu, hBtn)
            };
            btnLuuAnh.Click += (_, _) => LuuAnhTheQr();

            var btnCopy = new FlatButton
            {
                Text = _laCheDo115 ? "Sao chép 115 & QR" : "Sao chép thông tin",
                Kieu = KieuNut.Nhat,
                BanKinhBo = 8,
                LucideIcon = LucideIconKind.FileText,
                Font = AppTheme.ChuNut,
                Bounds = new Rectangle(btnLuuAnh.Left - this.Px(10) - wBtnCopy, yBtn, wBtnCopy, hBtn)
            };
            btnCopy.Click += (_, _) =>
            {
                string copyText = (_laCheDo115
                        ? $"TỔNG ĐÀI CẤP CỨU Y TẾ: 115\n{LayTenTieuDeHienTai()}\n"
                        : $"CẢNH BÁO MỨC {Math.Clamp(tcDangChon?.MucNguyHiem ?? _mucNguyHiemGoc, 1, 2)}: {LayTenTieuDeHienTai()}\nKhuyến cáo: Đến bệnh viện / cơ sở y tế gần nhất.\n") +
                    $"\nHướng dẫn sơ cứu:\n{LayNoiDungSoCuuHienTai()}\n\n" +
                    $"4 thông tin y tế QR:\n" +
                    $"- Nhóm máu: {nhomMau}\n" +
                    $"- Tiền sử dị ứng: {diUng}\n" +
                    $"- Bệnh nền: {benhNen}\n" +
                    $"- Thuốc đang dùng: {thuocDangDung}";
                try { Clipboard.SetText(copyText); } catch { }
                HopThoaiThongBao.HienSaoChepThanhCong(this, "Đã sao chép thông tin",
                    _laCheDo115
                        ? "Đã sao chép tổng đài 115, hướng dẫn sơ cứu và 4 thông tin y tế QR vào bộ nhớ tạm."
                        : "Đã sao chép hướng dẫn sơ cứu và 4 thông tin y tế QR vào bộ nhớ tạm.");
            };

            pnlFooter.Controls.AddRange(new Control[] { btnCopy, btnLuuAnh, btnDong });
            Controls.Add(bodyScroll);
            Controls.Add(pnlFooter);
            ClientSize = new Size(wDlg, Math.Min(hContentIdeal + hFooter, maxClientH));
            AcceptButton = btnDong;
            CancelButton = btnDong;
            ActiveControl = btnDong;

            void XuLyCuonChuot(object? sender, MouseEventArgs e)
            {
                if (IsDisposed || bodyScroll.IsDisposed) return;
                int maxY = Math.Max(0, bodyScroll.AutoScrollMinSize.Height - bodyScroll.ClientSize.Height);
                if (maxY <= 0) return;

                int curY = -bodyScroll.AutoScrollPosition.Y;
                int deltaPx = (int)MathF.Round((e.Delta / 120f) * this.Px(48));
                if (deltaPx == 0 && e.Delta != 0)
                    deltaPx = e.Delta > 0 ? this.Px(48) : -this.Px(48);
                int nextY = Math.Clamp(curY - deltaPx, 0, maxY);
                if (nextY != curY)
                {
                    bodyScroll.AutoScrollPosition = new Point(0, nextY);
                    if (e is HandledMouseEventArgs hme) hme.Handled = true;
                }
            }

            void GanCuonChuotDeQuy(Control root)
            {
                root.MouseWheel += XuLyCuonChuot;
                foreach (Control child in root.Controls)
                    GanCuonChuotDeQuy(child);
            }

            MouseWheel += XuLyCuonChuot;
            GanCuonChuotDeQuy(bodyScroll);

            Shown += (_, _) =>
            {
                bodyScroll.PerformLayout();
                bodyScroll.AutoScrollPosition = Point.Empty;
                ActiveControl = btnDong;
            };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (StartPosition == FormStartPosition.Manual && Left < -1000) return;
            int x = Math.Clamp(Left, _workArea.Left + 8, Math.Max(_workArea.Left + 8, _workArea.Right - Width - 8));
            int y = Math.Clamp(Top, _workArea.Top + 8, Math.Max(_workArea.Top + 8, _workArea.Bottom - Height - 8));
            Location = new Point(x, y);
        }

        private void LuuAnhTheQr()
        {
            using var sfd = new SaveFileDialog
            {
                Title = "Lưu ảnh Thẻ QR y tế khẩn cấp",
                Filter = "Ảnh PNG (*.png)|*.png",
                FileName = $"The_QR_Y_Te_{DateTime.Now:yyyyMMdd_HHmm}.png"
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                using var bmp = new Bitmap(_cardPrintable.Width, _cardPrintable.Height, PixelFormat.Format32bppArgb);
                _cardPrintable.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                bmp.Save(sfd.FileName, ImageFormat.Png);
                HopThoaiThongBao.HienThanhCong(this, "Đã lưu thẻ QR y tế",
                    $"Ảnh Thẻ QR y tế gồm 4 thông tin đã được lưu để bạn mở nhanh hoặc in khi đến bệnh viện:\n{sfd.FileName}",
                    "Đã hiểu");
            }
            catch (Exception ex)
            {
                HopThoaiThongBao.HienCanhBao(this, "Không thể lưu ảnh QR",
                    $"Không thể ghi tệp ảnh lúc này: {ex.Message}");
            }
        }

        // Khẩn cấp 115: mở hộp thoại cảnh báo đỏ Mức 1/2 kèm hướng dẫn sơ cứu tại chỗ và thẻ QR y tế 4 mục.
        public static void Hien(
            IWin32Window? owner,
            int mucNguyHiem,
            string tenTrieuChung,
            string huongDanSoCuu,
            HoSoSucKhoeTomTat hoSo,
            IReadOnlyList<TrieuChungItem>? dsTrieuChungNguyHiem = null,
            int? trieuChungMacDinhId = null)
        {
            using var dlg = new HopThoaiCanhBaoYTe(
                mucNguyHiem, tenTrieuChung, huongDanSoCuu, hoSo,
                owner: owner,
                dsTrieuChungNguyHiem: dsTrieuChungNguyHiem,
                trieuChungMacDinhId: trieuChungMacDinhId);
            if (owner != null) dlg.ShowDialog(owner);
            else dlg.ShowDialog();
        }

        private const string TieuDeKhanCap115 = "Hướng dẫn sơ cứu khẩn cấp chung (khi chưa rõ triệu chứng cụ thể)";
        private const string HuongDanKhanCap115 =
            "• Nếu đang ở một mình: Bấm gọi ngay 115 bật loa ngoài (nói rõ địa chỉ, triệu chứng). Nếu còn sức hãy mở sẵn chốt cửa chính để đội cứu hộ vào được; ngồi hoặc nằm nghiêng an toàn, bật sẵn Thẻ QR bên dưới và tuyệt đối không tự lái xe.\n" +
            "• Nếu có người bên cạnh: Nhờ người thân gọi ngay 115 ngay lập tức, đỡ người bệnh nằm nghiêng an toàn (nếu lơ mơ/buồn nôn), nới lỏng cổ áo, giữ ấm, không tự ý cho ăn uống/dùng thuốc và đưa Thẻ QR y tế khi đội cấp cứu tới.";

        // Khẩn cấp 115: mở chế độ báo động khẩn cấp 115 + thẻ QR y tế để bệnh nhân phát tín hiệu về Trạm trực Admin.
        public static void HienKhanCap115(
            IWin32Window? owner,
            HoSoSucKhoeTomTat hoSo,
            string? trangThaiBaoDongAdmin = null,
            IReadOnlyList<TrieuChungItem>? dsTrieuChungNguyHiem = null,
            int? trieuChungMacDinhId = null)
        {
            using var dlg = new HopThoaiCanhBaoYTe(
                2, TieuDeKhanCap115, HuongDanKhanCap115, hoSo,
                laCheDo115: true, trangThaiBaoDongAdmin: trangThaiBaoDongAdmin,
                owner: owner,
                dsTrieuChungNguyHiem: dsTrieuChungNguyHiem,
                trieuChungMacDinhId: trieuChungMacDinhId);
            if (owner != null) dlg.ShowDialog(owner);
            else dlg.ShowDialog();
        }

        internal static void ChupKhanCap115ChoCapture(
            HoSoSucKhoeTomTat hoSo,
            string outPath,
            string? trangThaiBaoDongAdmin = null,
            Rectangle? overrideWorkArea = null,
            IReadOnlyList<TrieuChungItem>? dsTrieuChungNguyHiem = null,
            int? trieuChungMacDinhId = null,
            string? outQrRawPngPath = null)
        {
            using var dlg = new HopThoaiCanhBaoYTe(
                2, TieuDeKhanCap115, HuongDanKhanCap115, hoSo,
                laCheDo115: true, trangThaiBaoDongAdmin: trangThaiBaoDongAdmin,
                overrideWorkArea: overrideWorkArea,
                dsTrieuChungNguyHiem: dsTrieuChungNguyHiem,
                trieuChungMacDinhId: trieuChungMacDinhId)
            {
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-2400, 0),
                ShowInTaskbar = false
            };
            dlg.Show();
            Application.DoEvents();
            using var bmp = new Bitmap(dlg.Width, dlg.Height, PixelFormat.Format32bppArgb);
            dlg.DrawToBitmap(bmp, new Rectangle(0, 0, dlg.Width, dlg.Height));
            bmp.Save(outPath, ImageFormat.Png);

            if (!string.IsNullOrWhiteSpace(outQrRawPngPath) && dlg._qrPanel != null)
            {
                using var qrBmp = dlg._qrPanel.XuatAnhQuetChuan(pixelPerModule: 8);
                qrBmp.Save(outQrRawPngPath, ImageFormat.Png);
            }

            Console.WriteLine($"Captured {Path.GetFileName(outPath)}");
            dlg.Close();
        }

        internal static void ChupChoCapture(
            int mucNguyHiem,
            string tenTrieuChung,
            string huongDanSoCuu,
            HoSoSucKhoeTomTat hoSo,
            string outPath)
        {
            using var dlg = new HopThoaiCanhBaoYTe(mucNguyHiem, tenTrieuChung, huongDanSoCuu, hoSo)
            {
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-2400, 0),
                ShowInTaskbar = false
            };
            dlg.Show();
            Application.DoEvents();
            using var bmp = new Bitmap(dlg.Width, dlg.Height, PixelFormat.Format32bppArgb);
            dlg.DrawToBitmap(bmp, new Rectangle(0, 0, dlg.Width, dlg.Height));
            bmp.Save(outPath, ImageFormat.Png);
            Console.WriteLine($"Captured {Path.GetFileName(outPath)}");
            dlg.Close();
        }

        // Pill badge muc do canh bao tu ve bang GDI+ ClearType (font Segoe UI chuan + padding rong deu 2 ben) de KHONG bao gio cat chu 'M'
        private sealed class BadgeMucControl : Control
        {
            private static readonly Font FontBadge = new("Segoe UI", 9.25F, FontStyle.Bold);
            private static readonly StringFormat SfCenter = new(StringFormatFlags.NoWrap)
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.None
            };

            private Color _fg = Color.FromArgb(185, 28, 28);
            private Color _bg = Color.FromArgb(254, 226, 226);

            public BadgeMucControl()
            {
                Font = FontBadge;
                TabStop = false;
                SetStyle(ControlStyles.Selectable, false);
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            public void CapNhat(string text, Color fg, Color bg)
            {
                Text = text;
                _fg = fg;
                _bg = bg;
                Invalidate();
            }

            public int DoRongLyTuong(float? overrideDpiScale = null)
            {
                float s = overrideDpiScale ?? this.DpiScale();
                int wGdi = TextRenderer.MeasureText(Text, FontBadge, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;
                float wGdiPlusNorm = 0f;
                using (var bmp = new Bitmap(8, 8))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    float gScale = g.DpiX > 0 ? g.DpiX / 96f : 1f;
                    wGdiPlusNorm = g.MeasureString(Text, FontBadge, 2000, SfCenter).Width / gScale;
                }
                int wText = Math.Max(wGdi, (int)MathF.Ceiling(wGdiPlusNorm * s));
                return wText + (int)MathF.Round(24f * s);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

                var rect = new RectangleF(0.6f, 0.6f, Math.Max(4f, Width - 1.5f), Math.Max(4f, Height - 1.5f));
                using var path = AppTheme.DuongBoGoc(rect, this.Px(6));
                using (var b = new SolidBrush(_bg)) g.FillPath(b, path);
                using (var p = new Pen(Color.FromArgb(80, _fg), 1.1f)) g.DrawPath(p, path);

                using var brText = new SolidBrush(_fg);
                g.DrawString(Text, FontBadge, brText, new RectangleF(1f, 0f, Math.Max(4f, Width - 2f), Height), SfCenter);
            }
        }

        // Khung chon trieu chung bo goc vien dam + danh sach tha xuong tu ve DoubleBuffered (khong ListBox -> KHONG giat nhay)
        internal sealed class HopChonTrieuChungControl : Control
        {
            private static readonly Font FontMuc = new("Segoe UI", 10.25F, FontStyle.Bold);
            private static readonly Font FontItem = new("Segoe UI", 10.5F, FontStyle.Regular);
            private static readonly Font FontBadgeItem = new("Segoe UI", 8.5F, FontStyle.Bold);

            private readonly List<MucChonTinhTrang> _items;
            private int _selectedIndex;
            private bool _hover;
            private bool _dangMo;
            private long _closedTick;
            private ToolStripDropDown? _drop;

            public event Action<MucChonTinhTrang>? ChonThayDoi;

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _drop?.Dispose();
                    _drop = null;
                }
                base.Dispose(disposing);
            }

            public HopChonTrieuChungControl(List<MucChonTinhTrang> items, int selectedIndex)
            {
                _items = items;
                _selectedIndex = Math.Clamp(selectedIndex, 0, Math.Max(0, items.Count - 1));
                Cursor = Cursors.Hand;
                BackColor = AppTheme.NenTrang;
                TabStop = false;
                SetStyle(ControlStyles.Selectable, false);
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left) return;
                if (Environment.TickCount64 - _closedTick < 220) return;
                if (_dangMo) _drop?.Close();
                else MoDanhSach();
            }

            private void MoDanhSach()
            {
                if (_items.Count == 0) return;

                _drop?.Dispose();
                _drop = null;

                int itemH = this.Px(36);
                int maxRows = Math.Min(_items.Count, 8);
                int wDrop = Math.Max(Width, this.Px(380));
                int hList = maxRows * itemH;

                var listView = new DanhSachCuonMuot(_items, _selectedIndex, itemH, FontItem, FontBadgeItem)
                {
                    Location = new Point(this.Px(2), this.Px(2)),
                    Size = new Size(wDrop - this.Px(4), hList)
                };

                void ChonIdx(int idx)
                {
                    if (idx < 0 || idx >= _items.Count) return;
                    _selectedIndex = idx;
                    Invalidate();
                    _drop?.Close();
                    ChonThayDoi?.Invoke(_items[idx]);
                }

                listView.ItemChosen += ChonIdx;

                var pnlWrap = new Panel
                {
                    BackColor = Color.White,
                    Size = new Size(wDrop, hList + this.Px(4))
                };
                pnlWrap.Paint += (_, pe) =>
                {
                    using var p = new Pen(AppTheme.ChinhSang, 1.5f);
                    pe.Graphics.DrawRectangle(p, 0, 0, pnlWrap.Width - 1, pnlWrap.Height - 1);
                };
                pnlWrap.Controls.Add(listView);

                var host = new ToolStripControlHost(pnlWrap)
                {
                    Margin = Padding.Empty,
                    Padding = Padding.Empty,
                    AutoSize = false,
                    Size = pnlWrap.Size
                };
                _drop = new ToolStripDropDown
                {
                    Padding = Padding.Empty,
                    Margin = Padding.Empty,
                    BackColor = Color.White,
                    DropShadowEnabled = true
                };
                _drop.Items.Add(host);
                _drop.Opened += (_, _) =>
                {
                    listView.CuonToiMuc(_selectedIndex);
                    listView.Focus();
                };
                _drop.Closed += (_, _) =>
                {
                    _dangMo = false;
                    _closedTick = Environment.TickCount64;
                    Invalidate();
                };

                _dangMo = true;
                Invalidate();
                _drop.Show(this, new Point(0, Height + this.Px(3)));
            }

            // Danh sach tu ve 100% DoubleBuffered + MouseWheel + keo thanh cuon muot, KHONG WM_ERASEBKGND chop nhay
            private sealed class DanhSachCuonMuot : Control
            {
                private readonly List<MucChonTinhTrang> _items;
                private readonly int _selectedIndex;
                private readonly int _itemH;
                private readonly Font _fontItem;
                private readonly Font _fontBadge;
                private int _hoverIdx = -1;
                private int _scrollY;
                private bool _draggingThumb;
                private int _dragStartY;
                private int _dragStartScroll;

                public event Action<int>? ItemChosen;

                public DanhSachCuonMuot(
                    List<MucChonTinhTrang> items,
                    int selectedIndex,
                    int itemH,
                    Font fontItem,
                    Font fontBadge)
                {
                    _items = items;
                    _selectedIndex = selectedIndex;
                    _itemH = itemH;
                    _fontItem = fontItem;
                    _fontBadge = fontBadge;
                    BackColor = Color.White;
                    Cursor = Cursors.Hand;
                    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                             ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
                }

                private int MaxScroll => Math.Max(0, _items.Count * _itemH - Height);
                private bool HasScroll => MaxScroll > 0;
                private int TrackW => HasScroll ? this.Px(12) : 0;

                public void CuonToiMuc(int idx)
                {
                    if (!HasScroll) { _scrollY = 0; return; }
                    int top = idx * _itemH;
                    int bot = top + _itemH;
                    if (top < _scrollY) _scrollY = top;
                    else if (bot > _scrollY + Height) _scrollY = bot - Height;
                    _scrollY = Math.Clamp(_scrollY, 0, MaxScroll);
                    Invalidate();
                }

                private Rectangle GetThumbRect()
                {
                    int totalH = _items.Count * _itemH;
                    if (totalH <= Height) return Rectangle.Empty;
                    int trackH = Math.Max(16, Height - this.Px(6));
                    int thumbH = Math.Max(this.Px(28), (int)MathF.Round(trackH * (Height / (float)totalH)));
                    int maxOffset = Math.Max(1, trackH - thumbH);
                    int yThumb = this.Px(3) + (int)MathF.Round((_scrollY / (float)MaxScroll) * maxOffset);
                    return new Rectangle(Width - this.Px(9), yThumb, this.Px(6), thumbH);
                }

                protected override void OnMouseWheel(MouseEventArgs e)
                {
                    base.OnMouseWheel(e);
                    if (!HasScroll) return;
                    int step = Math.Max(1, (int)MathF.Round(_itemH * 1.5f));
                    int next = Math.Clamp(_scrollY - (e.Delta > 0 ? step : -step), 0, MaxScroll);
                    if (next != _scrollY)
                    {
                        _scrollY = next;
                        CapNhatHover(PointToClient(MousePosition));
                        Invalidate();
                    }
                }

                private void CapNhatHover(Point pt)
                {
                    int newHover = (pt.X >= 0 && pt.X < Width - TrackW && pt.Y >= 0 && pt.Y < Height)
                        ? (_scrollY + pt.Y) / _itemH
                        : -1;
                    if (newHover < 0 || newHover >= _items.Count) newHover = -1;
                    if (newHover != _hoverIdx)
                    {
                        int old = _hoverIdx;
                        _hoverIdx = newHover;
                        if (old >= 0) Invalidate(new Rectangle(0, old * _itemH - _scrollY, Width, _itemH));
                        if (newHover >= 0) Invalidate(new Rectangle(0, newHover * _itemH - _scrollY, Width, _itemH));
                    }
                }

                protected override void OnMouseMove(MouseEventArgs e)
                {
                    base.OnMouseMove(e);
                    if (_draggingThumb && HasScroll)
                    {
                        int totalH = _items.Count * _itemH;
                        int trackH = Math.Max(16, Height - this.Px(6));
                        int thumbH = Math.Max(this.Px(28), (int)MathF.Round(trackH * (Height / (float)totalH)));
                        int maxOffset = Math.Max(1, trackH - thumbH);
                        int dy = e.Y - _dragStartY;
                        int next = Math.Clamp(_dragStartScroll + (int)MathF.Round(dy * (MaxScroll / (float)maxOffset)), 0, MaxScroll);
                        if (next != _scrollY)
                        {
                            _scrollY = next;
                            Invalidate();
                        }
                        return;
                    }
                    Cursor = (HasScroll && e.X >= Width - TrackW - this.Px(2)) ? Cursors.Default : Cursors.Hand;
                    CapNhatHover(e.Location);
                }

                protected override void OnMouseLeave(EventArgs e)
                {
                    base.OnMouseLeave(e);
                    if (_hoverIdx != -1)
                    {
                        int old = _hoverIdx;
                        _hoverIdx = -1;
                        Invalidate(new Rectangle(0, old * _itemH - _scrollY, Width, _itemH));
                    }
                }

                protected override void OnMouseDown(MouseEventArgs e)
                {
                    base.OnMouseDown(e);
                    if (e.Button != MouseButtons.Left) return;

                    if (HasScroll && e.X >= Width - TrackW - this.Px(2))
                    {
                        Rectangle thumb = GetThumbRect();
                        if (thumb.Contains(e.Location))
                        {
                            _draggingThumb = true;
                            _dragStartY = e.Y;
                            _dragStartScroll = _scrollY;
                            Capture = true;
                        }
                        else
                        {
                            int trackH = Math.Max(16, Height - this.Px(6));
                            float ratio = Math.Clamp((e.Y - this.Px(3)) / (float)trackH, 0f, 1f);
                            _scrollY = Math.Clamp((int)MathF.Round(ratio * MaxScroll), 0, MaxScroll);
                            Invalidate();
                        }
                        return;
                    }

                    int idx = (_scrollY + e.Y) / _itemH;
                    if (idx >= 0 && idx < _items.Count)
                        ItemChosen?.Invoke(idx);
                }

                protected override void OnMouseUp(MouseEventArgs e)
                {
                    base.OnMouseUp(e);
                    if (_draggingThumb)
                    {
                        _draggingThumb = false;
                        Capture = false;
                    }
                }

                protected override bool IsInputKey(Keys keyData) =>
                    keyData is Keys.Up or Keys.Down or Keys.Enter or Keys.Escape || base.IsInputKey(keyData);

                protected override void OnKeyDown(KeyEventArgs e)
                {
                    base.OnKeyDown(e);
                    if (e.KeyCode == Keys.Down)
                    {
                        int nxt = Math.Min(_items.Count - 1, (_hoverIdx >= 0 ? _hoverIdx : _selectedIndex) + 1);
                        _hoverIdx = nxt;
                        CuonToiMuc(nxt);
                        Invalidate();
                    }
                    else if (e.KeyCode == Keys.Up)
                    {
                        int prv = Math.Max(0, (_hoverIdx >= 0 ? _hoverIdx : _selectedIndex) - 1);
                        _hoverIdx = prv;
                        CuonToiMuc(prv);
                        Invalidate();
                    }
                    else if (e.KeyCode == Keys.Enter)
                    {
                        int pick = _hoverIdx >= 0 ? _hoverIdx : _selectedIndex;
                        if (pick >= 0 && pick < _items.Count) ItemChosen?.Invoke(pick);
                    }
                }

                protected override void OnPaint(PaintEventArgs e)
                {
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(Color.White);

                    int wContent = Width - TrackW;
                    int first = Math.Max(0, _scrollY / _itemH);
                    int last = Math.Min(_items.Count - 1, (_scrollY + Height) / _itemH);

                    for (int i = first; i <= last; i++)
                    {
                        int yRow = i * _itemH - _scrollY;
                        var rRow = new Rectangle(0, yRow, wContent, _itemH);
                        var it = _items[i];
                        bool isSel = i == _selectedIndex;
                        bool isHover = i == _hoverIdx;

                        Color bg = isSel ? Color.FromArgb(230, 240, 253)
                            : (isHover ? Color.FromArgb(241, 246, 253) : Color.White);
                        using (var b = new SolidBrush(bg)) g.FillRectangle(b, rRow);

                        int x = this.Px(10);
                        string badge = it.TrieuChung == null
                            ? (it.HienThi.StartsWith("--", StringComparison.Ordinal) ? "Chọn" : "Chung")
                            : $"Mức {Math.Clamp(it.TrieuChung.MucNguyHiem, 1, 2)}";
                        Color bgB = it.TrieuChung == null ? AppTheme.ChipXanh
                            : (it.TrieuChung.MucNguyHiem >= 2 ? Color.FromArgb(254, 226, 226) : Color.FromArgb(255, 243, 224));
                        Color fgB = it.TrieuChung == null ? AppTheme.Chinh
                            : (it.TrieuChung.MucNguyHiem >= 2 ? Color.FromArgb(185, 28, 28) : Color.FromArgb(180, 83, 9));

                        int wB = this.Px(54);
                        int hB = this.Px(20);
                        var rB = new Rectangle(x, yRow + (_itemH - hB) / 2, wB, hB);
                        using (var pB = AppTheme.DuongBoGoc(rB, this.Px(5)))
                        using (var brB = new SolidBrush(bgB))
                            g.FillPath(brB, pB);
                        TextRenderer.DrawText(g, badge, _fontBadge, rB, fgB,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                        int xTxt = rB.Right + this.Px(10);
                        string label = it.TrieuChung == null
                            ? (string.IsNullOrWhiteSpace(it.HienThi)
                                ? "Chưa rõ / Không thấy triệu chứng — Xem sơ cứu chung"
                                : it.HienThi)
                            : it.TrieuChung.Ten;
                        TextRenderer.DrawText(g, label, _fontItem,
                            new Rectangle(xTxt, yRow, Math.Max(40, wContent - xTxt - this.Px(10)), _itemH),
                            isSel ? AppTheme.Chinh : AppTheme.TieuDeMau,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                        if (i < _items.Count - 1)
                        {
                            using var pLine = new Pen(Color.FromArgb(241, 245, 249), 1f);
                            g.DrawLine(pLine, this.Px(8), rRow.Bottom - 1, wContent - this.Px(8), rRow.Bottom - 1);
                        }
                    }

                    if (HasScroll)
                    {
                        using (var bTrack = new SolidBrush(Color.FromArgb(245, 248, 252)))
                            g.FillRectangle(bTrack, Width - TrackW, 0, TrackW, Height);
                        Rectangle thumb = GetThumbRect();
                        using var pThumb = AppTheme.DuongBoGoc(thumb, this.Px(3));
                        using var bThumb = new SolidBrush(_draggingThumb ? AppTheme.ChinhSang : Color.FromArgb(190, 204, 222));
                        g.FillPath(bThumb, pThumb);
                    }
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

                var rect = new RectangleF(1f, 1f, Width - 2.2f, Height - 2.2f);
                using var path = AppTheme.DuongBoGoc(rect, this.Px(8));
                using (var b = new SolidBrush(Color.White))
                    g.FillPath(b, path);

                Color border = _dangMo ? AppTheme.Chinh : (_hover ? AppTheme.ChinhSang : Color.FromArgb(128, 146, 170));
                float thick = (_dangMo || _hover) ? 2.0f : 1.7f;
                using (var p = new Pen(border, thick))
                    g.DrawPath(p, path);

                int szChevron = this.Px(16);
                var rChev = new RectangleF(Width - this.Px(12) - szChevron, (Height - szChevron) / 2f, szChevron, szChevron);
                LucideIcons.Draw(g, LucideIconKind.ChevronDown, rChev, _dangMo ? AppTheme.Chinh : AppTheme.ChuPhu, 2.1f);

                var selectedItem = _items.Count > 0 ? _items[_selectedIndex] : null;
                string text = selectedItem?.HienThi ?? string.Empty;
                Color fgText = (selectedItem?.TrieuChung == null && text.StartsWith("--", StringComparison.Ordinal))
                    ? AppTheme.ChuPhu
                    : AppTheme.TieuDeMau;
                var rTxt = new Rectangle(this.Px(12), 0, Math.Max(40, (int)rChev.Left - this.Px(18)), Height);
                TextRenderer.DrawText(g, text, FontMuc, rTxt, fgText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        // Ve ma QR chuan ISO/IEC 18004 (den tuyet doi #000000 tren nen trang #FFFFFF kem Quiet Zone >= 4 module)
        private sealed class QrPreviewPanel : Control
        {
            private const int Quiet = 4;
            private readonly bool[,] _modules;
            private readonly int _grid;

            public QrPreviewPanel(string payload)
            {
                BackColor = Color.White;
                TabStop = false;
                SetStyle(ControlStyles.Selectable, false);
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                _modules = QrCodeChuan.TaoMaTran(payload);
                _grid = _modules.GetLength(0);
            }

            public Bitmap XuatAnhQuetChuan(int pixelPerModule = 6)
            {
                int total = _grid + Quiet * 2;
                int px = Math.Max(120, total * Math.Max(3, pixelPerModule));
                int cell = Math.Max(3, px / total);
                int imgSz = cell * total;
                var bmp = new Bitmap(imgSz, imgSz, PixelFormat.Format24bppRgb);
                using var g = Graphics.FromImage(bmp);
                g.Clear(Color.White);
                g.SmoothingMode = SmoothingMode.None;
                using var brush = new SolidBrush(Color.Black);
                for (int y = 0; y < _grid; y++)
                {
                    for (int x = 0; x < _grid; x++)
                    {
                        if (_modules[y, x])
                            g.FillRectangle(brush, (Quiet + x) * cell, (Quiet + y) * cell, cell, cell);
                    }
                }
                return bmp;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.White);

                using (var p = AppTheme.DuongBoGoc(new RectangleF(0.6f, 0.6f, Width - 1.5f, Height - 1.5f), this.Px(8)))
                using (var pen = new Pen(AppTheme.VienO, 1.2f))
                    g.DrawPath(pen, p);

                int pad = this.Px(4);
                int totalGrid = _grid + Quiet * 2;
                int avail = Math.Max(totalGrid, Math.Min(Width, Height) - pad * 2);
                int cell = Math.Max(1, avail / totalGrid);
                int size = cell * totalGrid;
                int ox = (Width - size) / 2 + Quiet * cell;
                int oy = (Height - size) / 2 + Quiet * cell;

                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                using var brush = new SolidBrush(Color.Black);
                for (int y = 0; y < _grid; y++)
                {
                    for (int x = 0; x < _grid; x++)
                    {
                        if (_modules[y, x])
                            g.FillRectangle(brush, ox + x * cell, oy + y * cell, cell, cell);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Man 10b: Hop thoai xac nhan truoc khi mo Khẩn cấp 115 & gui tin hieu bao dong toi Admin (chong spam 60s).
    /// </summary>
    internal sealed class HopThoaiXacNhanKhanCap115 : Form
    {
        private readonly Rectangle _workArea;

        private HopThoaiXacNhanKhanCap115(
            int soGiayChoChongSpam,
            IWin32Window? owner = null,
            IReadOnlyList<TrieuChungItem>? dsTrieuChungNguyHiem = null)
        {
            _workArea = (owner is Control oc ? Screen.FromControl(oc) : Screen.PrimaryScreen)?.WorkingArea
                ?? new Rectangle(0, 0, 1280, 720);

            Text = "Xác nhận Khẩn cấp 115";
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = AppTheme.NenTrang;
            Font = AppTheme.ChuThuong;
            DoubleBuffered = true;

            int pad = this.Px(20);
            int wDlg = Math.Min(this.Px(540), Math.Max(this.Px(400), _workArea.Width - this.Px(40)));
            int wContent = wDlg - pad * 2;
            int y = this.Px(18);

            int dBadge = this.Px(46);
            var pnlHead = new Panel
            {
                BackColor = AppTheme.NenTrang,
                Bounds = new Rectangle(pad, y, wContent, dBadge + this.Px(4))
            };
            pnlHead.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var rB = new Rectangle(0, 0, dBadge, dBadge);
                using (var b = new SolidBrush(Color.FromArgb(254, 226, 226)))
                    g.FillEllipse(b, rB);
                using (var p = new Pen(Color.FromArgb(248, 180, 180), 1.3f))
                    g.DrawEllipse(p, rB);
                int szIc = this.Px(22);
                LucideIcons.Draw(g, LucideIconKind.TriangleAlert,
                    new RectangleF((dBadge - szIc) / 2f, (dBadge - szIc) / 2f, szIc, szIc),
                    AppTheme.Loi, 2.2f);
            };
            pnlHead.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuTieuDeMan,
                ForeColor = AppTheme.Loi,
                BackColor = AppTheme.NenTrang,
                Text = "⚠ CẢNH BÁO KHẨN CẤP",
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(dBadge + this.Px(14), 0, wContent - dBadge - this.Px(14), dBadge)
            });
            Controls.Add(pnlHead);
            y = pnlHead.Bottom + this.Px(12);

            string noiDung =
                "Hệ thống sẽ mở màn hình khẩn cấp, cung cấp mã QR thông tin y tế và gửi tín hiệu đến quản trị viên để hỗ trợ.\n" +
                "(Lưu ý: Hệ thống không tự động gọi 115 thay bạn, vui lòng sử dụng điện thoại cá nhân để gọi).\n" +
                "Bạn có chắc chắn muốn tiếp tục?";

            int hNd = Math.Max(this.Px(92), ChuThoang.DoCao(noiDung, AppTheme.ChuDoc, wContent, this.Px(6), this.Px(6)));
            Controls.Add(new DoanChuThoang
            {
                Font = AppTheme.ChuDoc,
                ForeColor = AppTheme.Chu,
                BackColor = AppTheme.NenTrang,
                Text = noiDung,
                GianDongPx = this.Px(6),
                GianDoanPx = this.Px(6),
                Bounds = new Rectangle(pad, y, wContent, hNd)
            });
            y += hNd + this.Px(12);

            bool coDanhSach = dsTrieuChungNguyHiem is { Count: > 0 };
            Label? lblLoiChon = null;
            if (coDanhSach)
            {
                var lblChonTinhTrang = new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuDam,
                    ForeColor = AppTheme.TieuDeMau,
                    BackColor = AppTheme.NenTrang,
                    Text = "Tình trạng / triệu chứng nguy hiểm đang gặp (*)",
                    Bounds = new Rectangle(pad, y, wContent, this.Px(22))
                };
                Controls.Add(lblChonTinhTrang);
                y = lblChonTinhTrang.Bottom + this.Px(6);

                var itemsChon = new List<HopThoaiCanhBaoYTe.MucChonTinhTrang>
                {
                    new(null, "-- Chọn tình trạng / triệu chứng nguy hiểm đang gặp --")
                };
                foreach (var tc in dsTrieuChungNguyHiem!)
                    itemsChon.Add(new HopThoaiCanhBaoYTe.MucChonTinhTrang(tc, $"[Mức {Math.Clamp(tc.MucNguyHiem, 1, 2)}] {tc.Ten}"));

                var cboTinhTrang = new HopThoaiCanhBaoYTe.HopChonTrieuChungControl(itemsChon, 0)
                {
                    Bounds = new Rectangle(pad, y, wContent, this.Px(38))
                };
                Controls.Add(cboTinhTrang);
                y = cboTinhTrang.Bottom + this.Px(4);

                lblLoiChon = new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuNhoDam,
                    ForeColor = AppTheme.Loi,
                    BackColor = AppTheme.NenTrang,
                    Text = string.Empty,
                    Bounds = new Rectangle(pad, y, wContent, this.Px(22))
                };
                Controls.Add(lblLoiChon);
                y = lblLoiChon.Bottom + this.Px(6);

                cboTinhTrang.ChonThayDoi += m =>
                {
                    TrieuChungChon = m.TrieuChung;
                    if (m.TrieuChung != null && lblLoiChon != null)
                        lblLoiChon.Text = string.Empty;
                };
            }

            if (soGiayChoChongSpam > 0)
            {
                string spamTxt =
                    $"Đang bật chống spam (còn {soGiayChoChongSpam} giây): bạn vẫn có thể bấm [CÓ, TIẾP TỤC] để xem sơ cứu & Thẻ QR, nhưng hệ thống sẽ không gửi thêm báo động trùng tới Admin.";
                int wSp = wContent - this.Px(24);
                int hSp = Math.Max(this.Px(46), ChuThoang.DoCao(spamTxt, AppTheme.ChuNhoDam, wSp, this.Px(4), 0) + this.Px(14));
                var pnlSpam = new TheBoGocPanel
                {
                    BackColor = AppTheme.NenTrang,
                    Bounds = new Rectangle(pad, y, wContent, hSp)
                };
                Color bgAm = Color.FromArgb(255, 247, 237);
                Color bdAm = Color.FromArgb(234, 88, 12);
                pnlSpam.Paint += (_, e) =>
                {
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using var path = AppTheme.DuongBoGoc(new RectangleF(0.8f, 0.8f, pnlSpam.Width - 2f, pnlSpam.Height - 2f), this.Px(8));
                    using (var b = new SolidBrush(bgAm)) g.FillPath(b, path);
                    using (var p = new Pen(bdAm, 1.2f)) g.DrawPath(p, path);
                };
                pnlSpam.Controls.Add(new DoanChuThoang
                {
                    Font = AppTheme.ChuNhoDam,
                    ForeColor = Color.FromArgb(154, 52, 18),
                    BackColor = bgAm,
                    Text = spamTxt,
                    GianDongPx = this.Px(4),
                    Bounds = new Rectangle(this.Px(12), this.Px(7), wSp, hSp - this.Px(14))
                });
                Controls.Add(pnlSpam);
                y = pnlSpam.Bottom + this.Px(14);
            }

            var chkPhatAm115 = new OTich
            {
                Text = "Phát âm thanh còi báo khẩn cấp 115 trên máy của bạn khi tiếp tục (mặc định tắt)",
                Checked = false,
                Font = AppTheme.ChuNhoDam,
                ForeColor = AppTheme.Chu,
                BackColor = AppTheme.NenTrang,
                Bounds = new Rectangle(pad, y, wContent, this.Px(28))
            };
            y = chkPhatAm115.Bottom + this.Px(12);

            int hBtn = this.Px(40);
            int wTiepTuc = this.Px(168);
            int wHuy = this.Px(126);

            var btnTiepTuc = new FlatButton
            {
                Text = "CÓ, TIẾP TỤC",
                Kieu = KieuNut.DoSang,
                BanKinhBo = 8,
                Font = AppTheme.ChuNut,
                Bounds = new Rectangle(pad + wContent - wTiepTuc, y, wTiepTuc, hBtn)
            };
            btnTiepTuc.Click += (_, _) =>
            {
                if (coDanhSach && TrieuChungChon == null)
                {
                    if (lblLoiChon != null)
                        lblLoiChon.Text = "* Bắt buộc chọn tình trạng nguy hiểm tương ứng trước khi gửi báo động 115.";
                    HopThoaiThongBao.HienCanhBao(
                        this,
                        "Chưa chọn tình trạng khẩn cấp",
                        "Vui lòng chọn loại bệnh lý / triệu chứng nguy hiểm tương ứng bạn đang gặp trước khi gửi báo động Khẩn cấp 115 để Quản trị viên biết chính xác tình huống và hỗ trợ kịp thời.");
                    return;
                }
                PhatAmThanh115 = chkPhatAm115.Checked;
                DialogResult = DialogResult.OK;
                Close();
            };

            var btnHuy = new FlatButton
            {
                Text = "HỦY BỎ",
                Kieu = KieuNut.Vien,
                BanKinhBo = 8,
                Font = AppTheme.ChuNut,
                Bounds = new Rectangle(btnTiepTuc.Left - this.Px(12) - wHuy, y, wHuy, hBtn)
            };
            btnHuy.Click += (_, _) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            Controls.AddRange(new Control[] { chkPhatAm115, btnHuy, btnTiepTuc });
            int chromeH115 = SystemInformation.CaptionHeight + SystemInformation.FixedFrameBorderSize.Height * 2 + this.Px(36);
            int ownerCap115 = owner is Form ofrm115 && ofrm115.Height > 0 ? Math.Max(this.Px(300), ofrm115.Height - chromeH115) : int.MaxValue;
            int maxClientH = Math.Max(this.Px(280), Math.Min(_workArea.Height - chromeH115, ownerCap115));
            int idealH = btnTiepTuc.Bottom + this.Px(18);
            if (idealH > maxClientH)
            {
                AutoScroll = true;
                AutoScrollMinSize = new Size(0, idealH);
            }
            ClientSize = new Size(wDlg, Math.Min(idealH, maxClientH));
            AcceptButton = btnTiepTuc;
            CancelButton = btnHuy;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (StartPosition == FormStartPosition.Manual && Left < -1000) return;
            int x = Math.Clamp(Left, _workArea.Left + 8, Math.Max(_workArea.Left + 8, _workArea.Right - Width - 8));
            int y = Math.Clamp(Top, _workArea.Top + 8, Math.Max(_workArea.Top + 8, _workArea.Bottom - Height - 8));
            Location = new Point(x, y);
        }

        public bool PhatAmThanh115 { get; private set; }
        public TrieuChungItem? TrieuChungChon { get; private set; }

        public static bool HienXacNhan(IWin32Window? owner, int soGiayChoChongSpam = 0) =>
            HienXacNhan(owner, soGiayChoChongSpam, null, out _, out _);

        public static bool HienXacNhan(IWin32Window? owner, int soGiayChoChongSpam, out bool phatAmThanh115) =>
            HienXacNhan(owner, soGiayChoChongSpam, null, out phatAmThanh115, out _);

        public static bool HienXacNhan(
            IWin32Window? owner,
            int soGiayChoChongSpam,
            IReadOnlyList<TrieuChungItem>? dsTrieuChungNguyHiem,
            out bool phatAmThanh115,
            out TrieuChungItem? trieuChungChon)
        {
            using var dlg = new HopThoaiXacNhanKhanCap115(soGiayChoChongSpam, owner, dsTrieuChungNguyHiem);
            bool ok = (owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog()) == DialogResult.OK;
            phatAmThanh115 = ok && dlg.PhatAmThanh115;
            trieuChungChon = ok ? dlg.TrieuChungChon : null;
            return ok;
        }

        internal static void ChupChoCapture(int soGiayChoChongSpam, string outPath)
        {
            using var dlg = new HopThoaiXacNhanKhanCap115(soGiayChoChongSpam, null)
            {
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-2400, 0),
                ShowInTaskbar = false
            };
            dlg.Show();
            Application.DoEvents();
            using var bmp = new Bitmap(dlg.Width, dlg.Height, PixelFormat.Format32bppArgb);
            dlg.DrawToBitmap(bmp, new Rectangle(0, 0, dlg.Width, dlg.Height));
            bmp.Save(outPath, ImageFormat.Png);
            Console.WriteLine($"Captured {Path.GetFileName(outPath)}");
            dlg.Close();
        }
    }
}
