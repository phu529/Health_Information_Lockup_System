using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Man hinh toan trang Thông báo hệ thống (Man 16):
    ///  - Nam sau ben trong luong sau khi an Xem chi tiet -> (hoac sau khi dang nhap tu banner).
    ///  - Ho tro loc theo 5 nhom kem bo dem, tim kiem, sap xep Moi nhat truoc / Uu tien khan cap, Chi chua doc.
    ///  - Co nut Quay ve Trang chu o goc phai thanh tieu de.
    /// </summary>
    internal sealed class TrangThongBaoHeThong : UserControl, ITrang
    {
        private readonly FrmVo _shell;
        private readonly KhoThongBaoHeThong _kho;

        private readonly Panel _dau = new();
        private readonly Logo _logoDau = new();
        private readonly Label _tenDau = new();
        private readonly FlatButton _nutQuayLai = new();

        private readonly Panel _khungChinh = new();
        private readonly Panel _pnlBoLoc = new();
        private readonly Panel _pnlNoiDung = new();
        private readonly Panel _pnlTrai = new();
        private readonly Panel _pnlDsCuon = new();
        private readonly Panel _pnlPhai = new();
        private readonly Panel _pnlChiTietHead = new();
        private readonly Panel _pnlChiTietCuon = new();
        private readonly DoanChuThoang _lblChiTietNoiDung = new();

        private readonly List<ChipLocLoai> _chipLoai = new();
        private readonly NutCheDoNho _nutMoiNhat = new();
        private readonly NutCheDoNho _nutUuTien = new();
        private readonly NutCheDoNho _nutChiChuaDoc = new();
        private readonly Panel _khungTim = new();
        private readonly TextBox _txtTim = new();
        private readonly FlatButton _nutDocHet = new();

        private LoaiThongBaoHeThong? _loaiDangLoc;
        private CheDoSapXepThongBao _cheDo = CheDoSapXepThongBao.MoiNhatTruoc;
        private bool _chiChuaDoc;
        private string? _idDangChon;
        private List<DuLieuThongBaoHeThong> _dsLoc = new();

        private static readonly Font FontTieuDeTinLon = new("Segoe UI", 14F, FontStyle.Bold);
        private static readonly Font FontBadgeLon = new("Segoe UI", 9.5F, FontStyle.Bold);
        private static readonly Font FontMucDanhSach = new("Segoe UI", 10F, FontStyle.Bold);

        public IButtonControl? NutMacDinh => null;
        public FormField? OBatDau => null;
        internal string? IdDangChon => _idDangChon;

        public TrangThongBaoHeThong(
            FrmVo shell,
            KhoThongBaoHeThong kho,
            string hoTen,
            string? tenDangNhap = null,
            string? idChonBanDau = null)
        {
            _ = hoTen;
            _ = tenDangNhap;
            _shell = shell;
            _kho = kho;
            _idDangChon = idChonBanDau;

            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            if (!string.IsNullOrEmpty(idChonBanDau))
                _kho.DanhDauDaDoc(idChonBanDau);

            TaoThanhDau();
            TaoKhuVucBoLoc();
            TaoKhuVucHaiCot();

            _khungChinh.BackColor = AppTheme.Nen;
            _khungChinh.Controls.AddRange(new Control[] { _pnlNoiDung, _pnlBoLoc });

            Controls.Add(_khungChinh);
            Controls.Add(_dau);

            _kho.ThayDoi += OnKhoThayDoi;
            Resize += (_, _) => BoTri();

            CapNhatDuLieu();
            BoTri();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _kho.ThayDoi -= OnKhoThayDoi;
            base.Dispose(disposing);
        }

        private void OnKhoThayDoi()
        {
            if (!IsDisposed) CapNhatDuLieu();
        }

        private void TaoThanhDau()
        {
            _dau.Dock = DockStyle.Top;
            _dau.Height = this.Px(68);
            _dau.BackColor = AppTheme.NenTrang;
            _dau.Paint += (_, e) =>
            {
                using var but = new Pen(AppTheme.Vien);
                e.Graphics.DrawLine(but, 0, _dau.Height - 1, _dau.Width, _dau.Height - 1);

                int xSep = this.Px(304);
                using var penSep = new Pen(AppTheme.VienO, 1.2f);
                e.Graphics.DrawLine(penSep, xSep, this.Px(20), xSep, _dau.Height - this.Px(20));

                TextRenderer.DrawText(e.Graphics, "Thông báo hệ thống", AppTheme.ChuMuc,
                    new Rectangle(xSep + this.Px(16), 0, this.Px(260), _dau.Height),
                    AppTheme.Chinh, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            };

            _logoDau.SetBounds(this.Px(28), this.Px(18), this.Px(32), this.Px(32));
            _logoDau.Click += (_, _) => _shell.HienKhoiDau(0);

            _tenDau.AutoSize = false;
            _tenDau.UseMnemonic = false;
            _tenDau.Text = "Hệ thống tra cứu sức khỏe";
            _tenDau.Font = AppTheme.ChuMuc;
            _tenDau.ForeColor = AppTheme.TieuDeMau;
            _tenDau.BackColor = AppTheme.NenTrang;
            _tenDau.TextAlign = ContentAlignment.MiddleLeft;
            _tenDau.Cursor = Cursors.Hand;
            _tenDau.Bounds = new Rectangle(this.Px(68), 0, this.Px(228), this.Px(66));
            _tenDau.Click += (_, _) => _shell.HienKhoiDau(0);

            _nutQuayLai.Text = "Quay về Trang chủ";
            _nutQuayLai.Kieu = KieuNut.Vien;
            _nutQuayLai.BanKinhBo = AppTheme.BoGoc;
            _nutQuayLai.LucideIcon = LucideIconKind.ArrowLeft;
            _nutQuayLai.Font = AppTheme.ChuNut;
            _nutQuayLai.Size = new Size(this.Px(188), this.Px(40));
            _nutQuayLai.Click += (_, _) => _shell.HienKhoiDau(0);

            _dau.Controls.AddRange(new Control[] { _logoDau, _tenDau, _nutQuayLai });
            _dau.Resize += (_, _) =>
                _nutQuayLai.Location = new Point(_dau.Width - this.Px(28) - _nutQuayLai.Width, (_dau.Height - _nutQuayLai.Height) / 2);
        }

        private void TaoKhuVucBoLoc()
        {
            _pnlBoLoc.BackColor = AppTheme.NenTrang;
            _pnlBoLoc.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = new RectangleF(0.75f, 0.75f, _pnlBoLoc.Width - 2f, _pnlBoLoc.Height - 2f);
                using var path = AppTheme.DuongBoGoc(rect, this.Px(AppTheme.BoGocThe));
                using (var b = new SolidBrush(AppTheme.NenTrang))
                    g.FillPath(b, path);
                using (var p = new Pen(AppTheme.VienO, 1.3f))
                    g.DrawPath(p, path);
            };

            var dinhNghia = new (LoaiThongBaoHeThong? Loai, string Nhan, Color MauNhan, Color MauNen)[]
            {
                (null, "Tất cả", AppTheme.Chinh, AppTheme.ChipXanh),
                (LoaiThongBaoHeThong.DichBenh, "Dịch bệnh", Color.FromArgb(185, 28, 28), Color.FromArgb(253, 232, 232)),
                (LoaiThongBaoHeThong.BaoTri, "Bảo trì", Color.FromArgb(55, 48, 163), Color.FromArgb(238, 240, 255)),
                (LoaiThongBaoHeThong.Thuoc, "Thuốc", Color.FromArgb(4, 120, 87), Color.FromArgb(230, 247, 239)),
                (LoaiThongBaoHeThong.BacSi, "Bác sĩ", Color.FromArgb(180, 83, 9), Color.FromArgb(254, 243, 199))
            };

            foreach (var d in dinhNghia)
            {
                var chip = new ChipLocLoai(d.Loai, d.Nhan, d.MauNhan, d.MauNen);
                chip.Click += (_, _) =>
                {
                    _loaiDangLoc = chip.Loai;
                    CapNhatDuLieu();
                };
                _chipLoai.Add(chip);
                _pnlBoLoc.Controls.Add(chip);
            }

            _nutMoiNhat.Text = "Mới nhất trước";
            _nutMoiNhat.MauNhan = AppTheme.Chinh;
            _nutMoiNhat.DangChon = true;
            _nutMoiNhat.Click += (_, _) =>
            {
                _cheDo = CheDoSapXepThongBao.MoiNhatTruoc;
                CapNhatDuLieu();
            };

            _nutUuTien.Text = "Ưu tiên khẩn cấp";
            _nutUuTien.MauNhan = AppTheme.Chinh;
            _nutUuTien.Click += (_, _) =>
            {
                _cheDo = CheDoSapXepThongBao.UuTienKhanCap;
                CapNhatDuLieu();
            };

            _nutChiChuaDoc.Text = "Chỉ chưa đọc (0)";
            _nutChiChuaDoc.MauNhan = Color.FromArgb(185, 28, 28);
            _nutChiChuaDoc.Click += (_, _) =>
            {
                _chiChuaDoc = !_chiChuaDoc;
                CapNhatDuLieu();
            };

            _khungTim.BackColor = AppTheme.Nen;
            _khungTim.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);
                var rect = new RectangleF(0.6f, 0.6f, _khungTim.Width - 1.8f, _khungTim.Height - 1.8f);
                using var p = AppTheme.DuongBoGoc(rect, this.Px(5));
                using (var b = new SolidBrush(AppTheme.Nen))
                    g.FillPath(b, p);
                using (var pen = new Pen(AppTheme.VienDam, 1.25f))
                    g.DrawPath(pen, p);
                int sz = this.Px(14);
                LucideIcons.Draw(g, LucideIconKind.Search,
                    new RectangleF(this.Px(10), (_khungTim.Height - sz) / 2f, sz, sz), AppTheme.ChuPhu, 1.8f);
            };
            _txtTim.AutoSize = false;
            _txtTim.BorderStyle = BorderStyle.None;
            _txtTim.BackColor = AppTheme.Nen;
            _txtTim.ForeColor = AppTheme.Chu;
            _txtTim.Font = AppTheme.ChuThuong;
            _txtTim.PlaceholderText = "Tìm theo tiêu đề hoặc nội dung...";
            _txtTim.TextChanged += (_, _) => CapNhatDuLieu();
            _khungTim.Controls.Add(_txtTim);

            _nutDocHet.Kieu = KieuNut.Chu;
            _nutDocHet.Text = "Đánh dấu đã đọc hết";
            _nutDocHet.Font = AppTheme.ChuNhoDam;
            _nutDocHet.BackColor = AppTheme.NenTrang;
            _nutDocHet.Click += (_, _) => _kho.DanhDauTatCaDaDoc();

            _pnlBoLoc.Controls.AddRange(new Control[]
            {
                _nutMoiNhat, _nutUuTien, _nutChiChuaDoc, _khungTim, _nutDocHet
            });
        }

        private void TaoKhuVucHaiCot()
        {
            _pnlNoiDung.BackColor = AppTheme.Nen;

            _pnlTrai.BackColor = AppTheme.NenTrang;
            _pnlTrai.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = new RectangleF(0.75f, 0.75f, _pnlTrai.Width - 2f, _pnlTrai.Height - 2f);
                using var p = AppTheme.DuongBoGoc(rect, this.Px(AppTheme.BoGocThe));
                using (var b = new SolidBrush(AppTheme.NenTrang))
                    g.FillPath(b, p);
                using (var pen = new Pen(AppTheme.VienO, 1.3f))
                    g.DrawPath(pen, p);
            };

            _pnlDsCuon.BackColor = AppTheme.NenTrang;
            _pnlDsCuon.AutoScroll = true;
            _pnlTrai.Controls.Add(_pnlDsCuon);

            _pnlPhai.BackColor = AppTheme.NenTrang;
            _pnlPhai.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = new RectangleF(0.75f, 0.75f, _pnlPhai.Width - 2f, _pnlPhai.Height - 2f);
                using var p = AppTheme.DuongBoGoc(rect, this.Px(AppTheme.BoGocThe));
                using (var b = new SolidBrush(AppTheme.NenTrang))
                    g.FillPath(b, p);
                using (var pen = new Pen(AppTheme.VienO, 1.3f))
                    g.DrawPath(pen, p);
            };

            _pnlChiTietHead.Dock = DockStyle.Top;
            _pnlChiTietHead.BackColor = AppTheme.NenTrang;
            _pnlChiTietHead.Paint += VeHeaderChiTiet;

            _pnlChiTietCuon.Dock = DockStyle.Fill;
            _pnlChiTietCuon.BackColor = AppTheme.NenTrang;
            _pnlChiTietCuon.AutoScroll = true;

            _lblChiTietNoiDung.Font = AppTheme.ChuDoc;
            _lblChiTietNoiDung.ForeColor = AppTheme.Chu;
            _lblChiTietNoiDung.BackColor = AppTheme.NenTrang;
            _lblChiTietNoiDung.GianDongPx = this.Px(6);
            _lblChiTietNoiDung.GianDoanPx = this.Px(10);
            _pnlChiTietCuon.Controls.Add(_lblChiTietNoiDung);

            _pnlPhai.Controls.Add(_pnlChiTietCuon);
            _pnlPhai.Controls.Add(_pnlChiTietHead);
            _pnlPhai.Padding = new Padding(this.Px(4));

            _pnlNoiDung.Controls.Add(_pnlTrai);
            _pnlNoiDung.Controls.Add(_pnlPhai);
        }

        private void BoTri()
        {
            int yTop = _dau.Height;
            int hVung = Math.Max(this.Px(260), ClientSize.Height - yTop);
            int padNgang = this.Px(24);
            int wNoiDung = Math.Clamp(ClientSize.Width - padNgang * 2, this.Px(740), this.Px(1200));
            int xNoiDung = Math.Max(padNgang, (ClientSize.Width - wNoiDung) / 2);

            _khungChinh.SetBounds(xNoiDung, yTop + this.Px(14), wNoiDung, Math.Max(this.Px(240), hVung - this.Px(26)));

            int hBoLoc = this.Px(88);
            _pnlBoLoc.SetBounds(0, 0, _khungChinh.Width, hBoLoc);
            BoTriThanhBoLoc();

            int yCot = hBoLoc + this.Px(12);
            int hCot = Math.Max(this.Px(160), _khungChinh.Height - yCot);
            _pnlNoiDung.SetBounds(0, yCot, _khungChinh.Width, hCot);

            int gapCot = this.Px(14);
            int wTrai = (int)((_pnlNoiDung.Width - gapCot) * 0.42f);
            _pnlTrai.SetBounds(0, 0, wTrai, hCot);
            _pnlDsCuon.SetBounds(this.Px(4), this.Px(4), Math.Max(40, wTrai - this.Px(8)), Math.Max(40, hCot - this.Px(8)));

            _pnlPhai.SetBounds(wTrai + gapCot, 0, Math.Max(120, _pnlNoiDung.Width - wTrai - gapCot), hCot);

            BoTriDanhSachThe();
            CapNhatKhungChiTiet();
        }

        private void BoTriThanhBoLoc()
        {
            int pad = this.Px(16);
            int yRow1 = this.Px(11);
            int hChip = this.Px(28);
            int x = pad;
            foreach (var chip in _chipLoai)
            {
                int wc = chip.DoRongLyTuong();
                chip.Bounds = new Rectangle(x, yRow1, wc, hChip);
                x += wc + this.Px(8);
            }

            int yRow2 = this.Px(47);
            int hCtrl = this.Px(30);
            int x2 = pad;

            _nutMoiNhat.Size = new Size(_nutMoiNhat.DoRongLyTuong(), hCtrl);
            _nutMoiNhat.Location = new Point(x2, yRow2);
            x2 = _nutMoiNhat.Right + this.Px(6);

            _nutUuTien.Size = new Size(_nutUuTien.DoRongLyTuong(), hCtrl);
            _nutUuTien.Location = new Point(x2, yRow2);
            x2 = _nutUuTien.Right + this.Px(8);

            _nutChiChuaDoc.Size = new Size(_nutChiChuaDoc.DoRongLyTuong(), hCtrl);
            _nutChiChuaDoc.Location = new Point(x2, yRow2);
            x2 = _nutChiChuaDoc.Right + this.Px(10);

            int wDocHet = TextRenderer.MeasureText(_nutDocHet.Text, _nutDocHet.Font, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(18);
            _nutDocHet.Bounds = new Rectangle(_pnlBoLoc.Width - pad - wDocHet, yRow2, wDocHet, hCtrl);

            int wTim = Math.Max(this.Px(140), _nutDocHet.Left - x2 - this.Px(10));
            _khungTim.Bounds = new Rectangle(x2, yRow2, wTim, hCtrl);
            int hTxt = Math.Min(hCtrl - this.Px(6), _txtTim.PreferredHeight + this.Px(4));
            _txtTim.Bounds = new Rectangle(this.Px(30), (hCtrl - hTxt) / 2 + this.Px(1), Math.Max(40, wTim - this.Px(38)), hTxt);
        }

        private void CapNhatDuLieu()
        {
            int tong = _kho.TongSo;
            int soDich = _kho.DemTheoLoai(LoaiThongBaoHeThong.DichBenh);
            int soBaoTri = _kho.DemTheoLoai(LoaiThongBaoHeThong.BaoTri);
            int soThuoc = _kho.DemTheoLoai(LoaiThongBaoHeThong.Thuoc);
            int soBacSi = _kho.DemTheoLoai(LoaiThongBaoHeThong.BacSi);

            foreach (var chip in _chipLoai)
            {
                int dem = chip.Loai switch
                {
                    null => tong,
                    LoaiThongBaoHeThong.DichBenh => soDich,
                    LoaiThongBaoHeThong.BaoTri => soBaoTri,
                    LoaiThongBaoHeThong.Thuoc => soThuoc,
                    _ => soBacSi
                };
                chip.DatTrangThai($"{chip.NhanGoc} ({dem})", chip.Loai == _loaiDangLoc);
            }

            _nutMoiNhat.DangChon = _cheDo == CheDoSapXepThongBao.MoiNhatTruoc;
            _nutUuTien.DangChon = _cheDo == CheDoSapXepThongBao.UuTienKhanCap;
            _nutChiChuaDoc.Text = $"Chỉ chưa đọc ({_kho.SoChuaDoc})";
            _nutChiChuaDoc.DangChon = _chiChuaDoc;
            _nutDocHet.Enabled = _kho.SoChuaDoc > 0;

            _dsLoc = _kho.Loc(_loaiDangLoc, _chiChuaDoc, _txtTim.Text, _cheDo);

            if (_dsLoc.Count == 0)
            {
                _idDangChon = null;
            }
            else if (_idDangChon == null || !_dsLoc.Any(x => x.Id == _idDangChon))
            {
                _idDangChon = _dsLoc[0].Id;
            }

            TaiLaiDanhSachThe();
            BoTriThanhBoLoc();
            CapNhatKhungChiTiet();
        }

        private void TaiLaiDanhSachThe()
        {
            _pnlDsCuon.SuspendLayout();
            _pnlDsCuon.AutoScrollPosition = Point.Empty;
            while (_pnlDsCuon.Controls.Count > 0)
            {
                var c = _pnlDsCuon.Controls[0];
                _pnlDsCuon.Controls.RemoveAt(0);
                c.Dispose();
            }

            if (_dsLoc.Count == 0)
            {
                var lblRong = new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Dock = DockStyle.Fill,
                    BackColor = AppTheme.NenTrang,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = AppTheme.ChuThuong,
                    ForeColor = AppTheme.ChuPhu,
                    Text = _kho.TongSo == 0
                        ? "Chưa có thông báo nào từ quản trị viên."
                        : "Không tìm thấy thông báo khớp bộ lọc hiện tại."
                };
                _pnlDsCuon.Controls.Add(lblRong);
                _pnlDsCuon.AutoScrollMinSize = Size.Empty;
                _pnlDsCuon.ResumeLayout(true);
                return;
            }

            for (int i = 0; i < _dsLoc.Count; i++)
            {
                var item = _dsLoc[i];
                var the = new TheTinTrongDanhSach(item, item.Id == _idDangChon);
                the.Click += (_, _) =>
                {
                    _idDangChon = item.Id;
                    _kho.DanhDauDaDoc(item.Id);
                    CapNhatDuLieu();
                };
                _pnlDsCuon.Controls.Add(the);
            }

            _pnlDsCuon.ResumeLayout(false);
            BoTriDanhSachThe();
        }

        private void BoTriDanhSachThe()
        {
            if (_dsLoc.Count == 0 || _pnlDsCuon.Width < 40) return;

            int pad = this.Px(8);
            int hCard = this.Px(96);
            int gapCard = this.Px(8);
            int tongH = pad * 2 + _dsLoc.Count * hCard + Math.Max(0, _dsLoc.Count - 1) * gapCard;
            int wCard = Math.Max(this.Px(180), _pnlDsCuon.Width - SystemInformation.VerticalScrollBarWidth - pad * 2 - this.Px(6));
            int y = pad - _pnlDsCuon.VerticalScroll.Value;

            foreach (Control c in _pnlDsCuon.Controls)
            {
                if (c is TheTinTrongDanhSach the)
                {
                    the.Bounds = new Rectangle(pad, y, wCard, hCard);
                    y += hCard + gapCard;
                }
            }
            _pnlDsCuon.AutoScrollMinSize = new Size(0, tongH);
        }

        private DuLieuThongBaoHeThong? TinDangChon =>
            _idDangChon == null ? null : _dsLoc.FirstOrDefault(x => x.Id == _idDangChon);

        private void CapNhatKhungChiTiet()
        {
            var tb = TinDangChon;
            int wPhai = Math.Max(this.Px(220), _pnlChiTietCuon.ClientSize.Width - this.Px(44));

            if (tb == null)
            {
                _pnlChiTietHead.Height = this.Px(76);
                _lblChiTietNoiDung.Text = _kho.TongSo == 0
                    ? "Hệ thống hiện chưa có thông báo nào được phát từ Quản trị viên."
                    : "Vui lòng đổi bộ lọc hoặc từ khóa tìm kiếm ở phía trên để xem nội dung thông báo.";
            }
            else
            {
                int hTd = ChuThoang.DoCao(tb.TieuDe, FontTieuDeTinLon, Math.Max(140, _pnlPhai.Width - this.Px(52)), this.Px(4), 0);
                _pnlChiTietHead.Height = this.Px(60) + hTd + this.Px(14);
                _lblChiTietNoiDung.Text = tb.NoiDungChiTiet;
            }

            int hNd = Math.Max(this.Px(60), _lblChiTietNoiDung.TinhChieuCao(wPhai));
            _lblChiTietNoiDung.Bounds = new Rectangle(this.Px(22), this.Px(16), wPhai, hNd + this.Px(14));
            _pnlChiTietHead.Invalidate();
        }

        private void VeHeaderChiTiet(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(AppTheme.NenTrang);

            var tb = TinDangChon;
            int pad = this.Px(22);
            if (tb == null)
            {
                TextRenderer.DrawText(g, "Không có thông báo được chọn", AppTheme.ChuMucLon,
                    new Rectangle(pad, this.Px(20), Math.Max(120, _pnlChiTietHead.Width - pad * 2), this.Px(30)),
                    AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                return;
            }

            using (var bTop = new SolidBrush(tb.MauNhan))
                g.FillRectangle(bTop, this.Px(4), 0, Math.Max(10, _pnlChiTietHead.Width - this.Px(8)), this.Px(4));

            int y = this.Px(18);
            int wBadge = TextRenderer.MeasureText(g, tb.NhanLoai, FontBadgeLon, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(18);
            var rBadge = new Rectangle(pad, y, wBadge, this.Px(25));
            using (var pBd = AppTheme.DuongBoGoc(rBadge, this.Px(5)))
            using (var bBd = new SolidBrush(tb.MauNhan))
                g.FillPath(bBd, pBd);
            TextRenderer.DrawText(g, tb.NhanLoai, FontBadgeLon, rBadge, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            int xNext = rBadge.Right + this.Px(10);
            if (tb.UuTienCao || tb.Loai == LoaiThongBaoHeThong.DichBenh)
            {
                string uuTien = "Ưu tiên cao";
                int wUu = TextRenderer.MeasureText(g, uuTien, FontBadgeLon, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(14);
                var rUu = new Rectangle(xNext, y, wUu, this.Px(25));
                using (var pUu = AppTheme.DuongBoGoc(rUu, this.Px(5)))
                {
                    using (var bUu = new SolidBrush(tb.MauNen))
                        g.FillPath(bUu, pUu);
                    using (var penUu = new Pen(tb.MauVien, 1.2f))
                        g.DrawPath(penUu, pUu);
                }
                TextRenderer.DrawText(g, uuTien, FontBadgeLon, rUu, tb.MauNhan,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                xNext = rUu.Right + this.Px(10);
            }

            TextRenderer.DrawText(g, $"Phát lúc {tb.ThoiGian}", AppTheme.ChuNhoDam,
                new Rectangle(xNext, y, Math.Max(80, _pnlChiTietHead.Width - xNext - pad), this.Px(25)),
                AppTheme.ChuPhu, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            int wTitle = Math.Max(120, _pnlChiTietHead.Width - pad * 2);
            ChuThoang.Ve(g, tb.TieuDe, FontTieuDeTinLon,
                new Rectangle(pad, this.Px(56), wTitle, _pnlChiTietHead.Height - this.Px(64)),
                AppTheme.TieuDeMau, this.Px(4), 0);

            using var sep = new Pen(AppTheme.Vien, 1.15f);
            g.DrawLine(sep, pad, _pnlChiTietHead.Height - 1, _pnlChiTietHead.Width - pad, _pnlChiTietHead.Height - 1);
        }

        private sealed class ChipLocLoai : Control
        {
            private bool _hover;
            public LoaiThongBaoHeThong? Loai { get; }
            public string NhanGoc { get; }
            private readonly Color _mauNhan;
            private readonly Color _mauNen;
            private bool _chon;

            public ChipLocLoai(LoaiThongBaoHeThong? loai, string nhanGoc, Color mauNhan, Color mauNen)
            {
                Loai = loai;
                NhanGoc = nhanGoc;
                Text = nhanGoc;
                _mauNhan = mauNhan;
                _mauNen = mauNen;
                Font = AppTheme.ChuNhoDam;
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            public void DatTrangThai(string text, bool chon)
            {
                Text = text;
                _chon = chon;
                Invalidate();
            }

            public int DoRongLyTuong() =>
                TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(22);

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

                var rect = new RectangleF(0.6f, 0.6f, Width - 1.8f, Height - 1.8f);
                using var path = AppTheme.DuongBoGoc(rect, this.Px(5));
                Color bg = _chon ? _mauNhan : (_hover ? _mauNen : AppTheme.NenTrang);
                Color fg = _chon ? Color.White : (_hover ? _mauNhan : AppTheme.Chu);
                Color border = _chon ? _mauNhan : (_hover ? _mauNhan : AppTheme.VienDam);

                using (var b = new SolidBrush(bg))
                    g.FillPath(b, path);
                using (var p = new Pen(border, _chon ? 1.5f : 1.2f))
                    g.DrawPath(p, path);

                TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class NutCheDoNho : Control
        {
            private bool _hover;
            private bool _dangChon;

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public Color MauNhan { get; set; } = AppTheme.Chinh;

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public bool DangChon
            {
                get => _dangChon;
                set
                {
                    if (_dangChon == value) return;
                    _dangChon = value;
                    Invalidate();
                }
            }

            public NutCheDoNho()
            {
                Font = AppTheme.ChuNhoDam;
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            public int DoRongLyTuong() =>
                TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(20);

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

                var rect = new RectangleF(0.6f, 0.6f, Width - 1.8f, Height - 1.8f);
                using var path = AppTheme.DuongBoGoc(rect, this.Px(5));
                Color bg = _dangChon ? Color.FromArgb(28, MauNhan) : (_hover ? AppTheme.Nen : AppTheme.NenTrang);
                Color fg = _dangChon ? MauNhan : AppTheme.Chu;
                Color border = _dangChon ? MauNhan : (_hover ? MauNhan : AppTheme.VienDam);

                using (var b = new SolidBrush(bg))
                    g.FillPath(b, path);
                using (var p = new Pen(border, _dangChon ? 1.5f : 1.15f))
                    g.DrawPath(p, path);

                TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class TheTinTrongDanhSach : Control
        {
            private readonly DuLieuThongBaoHeThong _item;
            private readonly bool _dangChon;
            private bool _hover;

            private static readonly Font FontBadge = new("Segoe UI", 8.25F, FontStyle.Bold);
            private static readonly Font FontMoi = new("Segoe UI", 8F, FontStyle.Bold);

            public TheTinTrongDanhSach(DuLieuThongBaoHeThong item, bool dangChon)
            {
                _item = item;
                _dangChon = dangChon;
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

                var rect = new RectangleF(0.8f, 0.8f, Width - 2.2f, Height - 2.2f);
                using var path = AppTheme.DuongBoGoc(rect, this.Px(AppTheme.BoGoc));
                Color bg = _dangChon ? Color.FromArgb(245, _item.MauNen) : (_hover ? Color.FromArgb(247, 250, 255) : AppTheme.NenTrang);
                Color vien = _dangChon ? _item.MauNhan : (_hover ? AppTheme.ChinhSang : Color.FromArgb(196, 210, 226));

                using (var b = new SolidBrush(bg))
                    g.FillPath(b, path);

                var st = g.Save();
                g.SetClip(path, CombineMode.Intersect);
                using (var bStrip = new SolidBrush(_item.MauNhan))
                    g.FillRectangle(bStrip, rect.X, this.Px(6), this.Px(4), Height - this.Px(12));
                g.Restore(st);

                using (var p = new Pen(vien, _dangChon ? 1.8f : 1.25f))
                    g.DrawPath(p, path);

                int x = this.Px(13);
                int yTop = this.Px(10);
                int wBadge = TextRenderer.MeasureText(g, _item.NhanLoai, FontBadge, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(14);
                var rBadge = new Rectangle(x, yTop, wBadge, this.Px(20));
                using (var pBd = AppTheme.DuongBoGoc(rBadge, this.Px(4)))
                using (var bBd = new SolidBrush(_item.MauNhan))
                    g.FillPath(bBd, pBd);
                TextRenderer.DrawText(g, _item.NhanLoai, FontBadge, rBadge, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                int xAfter = rBadge.Right + this.Px(6);
                if (_item.ChuaDoc)
                {
                    int wMoi = TextRenderer.MeasureText(g, "Mới", FontMoi, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(12);
                    var rMoi = new Rectangle(xAfter, yTop, wMoi, this.Px(20));
                    using (var pMoi = AppTheme.DuongBoGoc(rMoi, this.Px(4)))
                    using (var bMoi = new SolidBrush(Color.FromArgb(254, 226, 226)))
                        g.FillPath(bMoi, pMoi);
                    TextRenderer.DrawText(g, "Mới", FontMoi, rMoi, Color.FromArgb(185, 28, 28),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    xAfter = rMoi.Right + this.Px(6);
                }

                TextRenderer.DrawText(g, _item.ThoiGian, AppTheme.ChuNho,
                    new Rectangle(xAfter, yTop, Math.Max(40, Width - xAfter - this.Px(10)), this.Px(20)),
                    AppTheme.ChuPhu, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                int yTitle = yTop + this.Px(26);
                int wTitle = Math.Max(60, Width - x - this.Px(12));
                ChuThoang.Ve(g, _item.TieuDe, FontMucDanhSach,
                    new Rectangle(x, yTitle, wTitle, Height - yTitle - this.Px(8)),
                    Color.FromArgb(15, 23, 42), this.Px(3), 0);
            }
        }
    }
}
