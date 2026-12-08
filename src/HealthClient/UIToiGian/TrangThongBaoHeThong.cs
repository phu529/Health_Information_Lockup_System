using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using HealthClient.Network;
using HealthClient.Services;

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
        private readonly bool _coTabCaNhan;
        private readonly string? _tenDangNhap;

        private readonly Panel _dau = new();
        private readonly Logo _logoDau = new();
        private readonly Label _tenDau = new();
        private readonly FlatButton _nutAmThanh = new();
        private readonly FlatButton _nutQuayLai = new();

        private readonly Panel _khungChinh = new();
        private readonly TabSwitch _tabsNguon = new("Thông báo cá nhân", "Thông báo hệ thống");
        private readonly Panel _pnlBoLoc = new();
        private readonly Panel _pnlNoiDung = new();
        private readonly Panel _pnlTrai = new();
        private readonly Panel _pnlDsCuon = new();
        private readonly Panel _pnlPhai = new();
        private readonly Panel _pnlChiTietHead = new();
        private readonly Panel _pnlChiTietCuon = new();
        private readonly DoanChuThoang _lblChiTietNoiDung = new();
        private readonly FlatButton _btnDanhDauDaKham = new();
        private readonly FlatButton _btnDaXemCaNhan = new();
        private readonly FlatButton _btnHanhDongThietLap = new();
        private readonly FlatButton _btnGoThongBaoHeThong = new();

        private readonly List<ChipLoc<LoaiThongBaoHeThong>> _chipLoai = new();
        private readonly List<ChipLoc<LoaiThongBaoCaNhan>> _chipCaNhan = new();
        private readonly NutCheDoNho _nutMoiNhat = new();
        private readonly NutCheDoNho _nutUuTien = new();
        private readonly NutCheDoNho _nutChiChuaDoc = new();
        private readonly Panel _khungTim = new();
        private readonly TextBox _txtTim = new();
        private readonly FlatButton _nutDocHet = new();
        private readonly FlatButton _nutXoaTatCa = new();

        private int _tabDangChon = 1;
        private int _tongHeThongHienThi;
        private int _trangCaNhan = 1;
        private int _trangHeThong = 1;
        private bool _dongBoTrangLanDau;
        private const int SoTinMoiTrang = 8;
        private LoaiThongBaoHeThong? _loaiDangLoc;
        private LoaiThongBaoCaNhan? _loaiCaNhanDangLoc;
        private CheDoSapXepThongBao _cheDo = CheDoSapXepThongBao.MoiNhatTruoc;
        private bool _chiChuaDoc;
        private string? _idDangChon;
        private string? _idCaNhanDangChon;
        private List<DuLieuThongBaoHeThong> _dsLoc = new();
        private List<ThongBaoCaNhanItem> _dsCaNhanLoc = new();
        private readonly ThanhPhanTrang _phanTrang = new() { Visible = false };

        private bool LaTabCaNhan => _coTabCaNhan && _tabDangChon == 0;

        private static readonly Font FontTieuDeTinLon = new("Segoe UI", 14F, FontStyle.Bold);
        private static readonly Font FontBadgeLon = new("Segoe UI", 9.5F, FontStyle.Bold);
        private static readonly Font FontMucDanhSach = new("Segoe UI", 10F, FontStyle.Bold);

        public IButtonControl? NutMacDinh => null;
        public FormField? OBatDau => null;
        internal string? IdDangChon => _idDangChon;

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (!_txtTim.Focused && FindForm()?.ActiveControl is not TextBoxBase && _phanTrang.XuLyPhimDieuHuong(keyData))
                return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private readonly Action? _onQuayLai;
        private readonly string _nhanQuayLai;

        public TrangThongBaoHeThong(
            FrmVo shell,
            KhoThongBaoHeThong kho,
            string hoTen,
            string? tenDangNhap = null,
            string? idChonBanDau = null,
            string? nhanQuayLai = null,
            Action? onQuayLai = null,
            int tabMacDinh = -1)
        {
            _ = hoTen;
            _shell = shell;
            _kho = kho;
            _tenDangNhap = string.IsNullOrWhiteSpace(tenDangNhap) ? _shell.TenDangNhapHienTai : tenDangNhap.Trim();
            _coTabCaNhan = !string.IsNullOrWhiteSpace(_tenDangNhap);
            _onQuayLai = onQuayLai;
            _nhanQuayLai = string.IsNullOrWhiteSpace(nhanQuayLai) ? "Quay về Trang chủ" : nhanQuayLai.Trim();

            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            if (_coTabCaNhan)
            {
                var dsCaNhan = _shell.KhoThongBaoCaNhan.LayTheoUser(_tenDangNhap);
                if (!string.IsNullOrEmpty(idChonBanDau) && dsCaNhan.Any(x => x.Id == idChonBanDau))
                {
                    _tabDangChon = 0;
                    _idCaNhanDangChon = idChonBanDau;
                    _dongBoTrangLanDau = true;
                    _shell.KhoThongBaoCaNhan.DanhDauDaDoc(idChonBanDau);
                }
                else if (tabMacDinh == 0)
                {
                    _tabDangChon = 0;
                    if (!string.IsNullOrEmpty(idChonBanDau))
                    {
                        _idDangChon = idChonBanDau;
                        _dongBoTrangLanDau = true;
                        _kho.DanhDauDaDoc(idChonBanDau);
                    }
                }
                else if (tabMacDinh == 1)
                {
                    _tabDangChon = 1;
                    _idDangChon = idChonBanDau;
                    if (!string.IsNullOrEmpty(idChonBanDau))
                    {
                        _dongBoTrangLanDau = true;
                        _kho.DanhDauDaDoc(idChonBanDau);
                    }
                }
                else if (!string.IsNullOrEmpty(idChonBanDau))
                {
                    _tabDangChon = 1;
                    _idDangChon = idChonBanDau;
                    _dongBoTrangLanDau = true;
                    _kho.DanhDauDaDoc(idChonBanDau);
                }
                else
                {
                    _tabDangChon = _shell.KhoThongBaoCaNhan.DemChuaDoc(_tenDangNhap) > 0 ? 0 : 1;
                }
            }
            else
            {
                _tabDangChon = 1;
                _idDangChon = idChonBanDau;
                if (!string.IsNullOrEmpty(idChonBanDau))
                {
                    _dongBoTrangLanDau = true;
                    _kho.DanhDauDaDoc(idChonBanDau);
                }
            }

            TaoThanhDau();
            TaoKhuVucBoLoc();
            TaoKhuVucHaiCot();

            _tabsNguon.Visible = _coTabCaNhan;
            if (_coTabCaNhan)
            {
                _tabsNguon.DatChiSoKhongTruot(_tabDangChon);
                _tabsNguon.DuocChon += idx =>
                {
                    if (_tabDangChon == idx) return;
                    _tabDangChon = idx;
                    _pnlDsCuon.AutoScrollPosition = Point.Empty;
                    _pnlChiTietCuon.AutoScrollPosition = Point.Empty;
                    _dau.Invalidate();
                    HieuUngChuyen.KhoaVe(_pnlNoiDung, () =>
                    {
                        CapNhatDuLieu();
                        BoTri();
                    });
                };
                _khungChinh.Controls.Add(_tabsNguon);
            }

            _khungChinh.BackColor = AppTheme.Nen;
            _khungChinh.Controls.AddRange(new Control[] { _pnlNoiDung, _pnlBoLoc });

            Controls.Add(_khungChinh);
            Controls.Add(_dau);

            _kho.ThayDoi += OnKhoThayDoi;
            if (_coTabCaNhan)
            {
                _shell.KhoThongBaoCaNhan.ThayDoi += OnKhoCaNhanThayDoi;
                _shell.KhoNhacTaiKham.ThayDoi += OnKhoCaNhanThayDoi;
            }
            CauHinhCucBo.CaiDatAmThanhThayDoi += OnAmThanhThayDoi;
            CauHinhCucBo.TuyChonThongBaoThayDoi += OnKhoCaNhanThayDoi;
            CauHinhCucBo.ThongBaoAnThayDoi += OnKhoThayDoi;
            Resize += (_, _) => BoTri();

            CapNhatDuLieu();
            BoTri();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _kho.ThayDoi -= OnKhoThayDoi;
                if (_coTabCaNhan)
                {
                    _shell.KhoThongBaoCaNhan.ThayDoi -= OnKhoCaNhanThayDoi;
                    _shell.KhoNhacTaiKham.ThayDoi -= OnKhoCaNhanThayDoi;
                }
                CauHinhCucBo.CaiDatAmThanhThayDoi -= OnAmThanhThayDoi;
                CauHinhCucBo.TuyChonThongBaoThayDoi -= OnKhoCaNhanThayDoi;
                CauHinhCucBo.ThongBaoAnThayDoi -= OnKhoThayDoi;
            }
            base.Dispose(disposing);
        }

        private void OnAmThanhThayDoi()
        {
            if (IsDisposed) return;
            if (InvokeRequired) { BeginInvoke(new Action(OnAmThanhThayDoi)); return; }
            CapNhatNutAmThanh();
        }

        private void CapNhatNutAmThanh()
        {
            bool bat = CauHinhCucBo.BatAmThanhThongBao;
            _nutAmThanh.Text = bat ? "Âm thanh: Bật" : "Đang tắt tiếng";
            _nutAmThanh.LucideIcon = bat ? LucideIconKind.Volume2 : LucideIconKind.VolumeX;
            _nutAmThanh.MauChuTuyChinh = bat ? AppTheme.Chinh : AppTheme.ChuPhu;
        }

        private void OnKhoThayDoi()
        {
            if (IsDisposed) return;
            if (InvokeRequired) { BeginInvoke(new Action(OnKhoThayDoi)); return; }
            CapNhatDuLieu();
        }

        private void OnKhoCaNhanThayDoi()
        {
            if (IsDisposed) return;
            if (InvokeRequired) { BeginInvoke(new Action(OnKhoCaNhanThayDoi)); return; }
            CapNhatDuLieu();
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

                string tieuDeTrang = LaTabCaNhan ? "Thông báo cá nhân" : "Thông báo hệ thống";
                TextRenderer.DrawText(e.Graphics, tieuDeTrang, AppTheme.ChuMuc,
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

            _nutAmThanh.Kieu = KieuNut.Vien;
            _nutAmThanh.BanKinhBo = AppTheme.BoGoc;
            _nutAmThanh.Font = AppTheme.ChuNhoDam;
            _nutAmThanh.Size = new Size(this.Px(162), this.Px(40));
            _nutAmThanh.Click += (_, _) =>
            {
                bool moi = !CauHinhCucBo.BatAmThanhThongBao;
                CauHinhCucBo.BatAmThanhThongBao = moi;
                if (moi) TrinhPhatAmThanh.PhatThongBao(_shell.CheDoCapture);
            };
            CapNhatNutAmThanh();

            _nutQuayLai.Text = _nhanQuayLai;
            _nutQuayLai.Kieu = KieuNut.Vien;
            _nutQuayLai.BanKinhBo = AppTheme.BoGoc;
            _nutQuayLai.LucideIcon = LucideIconKind.ArrowLeft;
            _nutQuayLai.Font = AppTheme.ChuNut;
            int wQuayLai = Math.Max(this.Px(188),
                TextRenderer.MeasureText(_nhanQuayLai, AppTheme.ChuNut, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(54));
            _nutQuayLai.Size = new Size(wQuayLai, this.Px(40));
            _nutQuayLai.Click += (_, _) =>
            {
                if (_onQuayLai != null)
                    _onQuayLai();
                else
                    _shell.HienKhoiDau(0);
            };

            _dau.Controls.AddRange(new Control[] { _logoDau, _tenDau, _nutAmThanh, _nutQuayLai });
            _dau.Resize += (_, _) =>
            {
                _nutQuayLai.Location = new Point(_dau.Width - this.Px(28) - _nutQuayLai.Width, (_dau.Height - _nutQuayLai.Height) / 2);
                _nutAmThanh.Location = new Point(_nutQuayLai.Left - this.Px(10) - _nutAmThanh.Width, (_dau.Height - _nutAmThanh.Height) / 2);
            };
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
                (LoaiThongBaoHeThong.DichBenh, "Dịch bệnh", Color.FromArgb(185, 28, 28), Color.FromArgb(254, 226, 226)),
                (LoaiThongBaoHeThong.BaoTri, "Bảo trì", Color.FromArgb(217, 119, 6), Color.FromArgb(255, 247, 237)),
                (LoaiThongBaoHeThong.Thuoc, "Thuốc", Color.FromArgb(217, 119, 6), Color.FromArgb(255, 247, 237)),
                (LoaiThongBaoHeThong.BacSi, "Bác sĩ", Color.FromArgb(15, 118, 110), Color.FromArgb(240, 253, 250))
            };

            foreach (var d in dinhNghia)
            {
                var chip = new ChipLoc<LoaiThongBaoHeThong>(d.Loai, d.Nhan, d.MauNhan, d.MauNen);
                chip.Click += (_, _) =>
                {
                    _loaiDangLoc = chip.Loai;
                    CapNhatDuLieu();
                };
                _chipLoai.Add(chip);
                _pnlBoLoc.Controls.Add(chip);
            }

            var dinhNghiaCaNhan = _shell.LaSystemAdmin
                ? new (LoaiThongBaoCaNhan? Loai, string Nhan, Color MauNhan, Color MauNen)[]
                {
                    (null, "Tất cả", AppTheme.Chinh, AppTheme.ChipXanh),
                    (LoaiThongBaoCaNhan.KhanCap115, "Khẩn cấp 115", Color.FromArgb(185, 28, 28), Color.FromArgb(254, 226, 226)),
                    (LoaiThongBaoCaNhan.BaoLoiHoTro, "Hỗ trợ", Color.FromArgb(29, 78, 216), Color.FromArgb(239, 246, 255)),
                    (LoaiThongBaoCaNhan.BaoMatThietBi, "Bảo mật", Color.FromArgb(146, 64, 14), Color.FromArgb(255, 251, 235))
                }
                : _shell.LaContentAdmin
                    ? new (LoaiThongBaoCaNhan? Loai, string Nhan, Color MauNhan, Color MauNen)[]
                    {
                        (null, "Tất cả", AppTheme.Chinh, AppTheme.ChipXanh),
                        (LoaiThongBaoCaNhan.TinNhanTuVan, "Tư vấn", Color.FromArgb(15, 118, 110), Color.FromArgb(240, 253, 250)),
                        (LoaiThongBaoCaNhan.LichNhacMoi, "Lịch hẹn", Color.FromArgb(55, 48, 163), Color.FromArgb(238, 242, 255)),
                        (LoaiThongBaoCaNhan.DenGioTaiKham, "Đến giờ", Color.FromArgb(30, 64, 175), Color.FromArgb(239, 246, 255)),
                        (LoaiThongBaoCaNhan.BaoMatThietBi, "Bảo mật", Color.FromArgb(146, 64, 14), Color.FromArgb(255, 251, 235))
                    }
                    : new (LoaiThongBaoCaNhan? Loai, string Nhan, Color MauNhan, Color MauNen)[]
                    {
                        (null, "Tất cả", AppTheme.Chinh, AppTheme.ChipXanh),
                        (LoaiThongBaoCaNhan.TinNhanTuVan, "Tư vấn", Color.FromArgb(15, 118, 110), Color.FromArgb(240, 253, 250)),
                        (LoaiThongBaoCaNhan.LichNhacMoi, "Lịch hẹn", Color.FromArgb(55, 48, 163), Color.FromArgb(238, 242, 255)),
                        (LoaiThongBaoCaNhan.DenGioTaiKham, "Đến giờ", Color.FromArgb(30, 64, 175), Color.FromArgb(239, 246, 255)),
                        (LoaiThongBaoCaNhan.HoSoSucKhoe, "Hồ sơ", Color.FromArgb(15, 118, 110), Color.FromArgb(240, 253, 250)),
                        (LoaiThongBaoCaNhan.BaoLoiHoTro, "Hỗ trợ", Color.FromArgb(29, 78, 216), Color.FromArgb(239, 246, 255)),
                        (LoaiThongBaoCaNhan.BaoMatThietBi, "Bảo mật", Color.FromArgb(146, 64, 14), Color.FromArgb(255, 251, 235))
                    };

            foreach (var d in dinhNghiaCaNhan)
            {
                var chip = new ChipLoc<LoaiThongBaoCaNhan>(d.Loai, d.Nhan, d.MauNhan, d.MauNen);
                chip.Visible = false;
                chip.Click += (_, _) =>
                {
                    _loaiCaNhanDangLoc = chip.Loai;
                    CapNhatDuLieu();
                };
                _chipCaNhan.Add(chip);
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
            _nutDocHet.Text = "Đánh dấu đã đọc";
            _nutDocHet.Font = AppTheme.ChuNhoDam;
            _nutDocHet.BackColor = AppTheme.NenTrang;
            _nutDocHet.Click += (_, _) =>
            {
                if (LaTabCaNhan)
                    _shell.KhoThongBaoCaNhan.DanhDauTatCaDaDoc(_tenDangNhap);
                else
                    _kho.DanhDauTatCaDaDoc();
            };

            _nutXoaTatCa.Kieu = KieuNut.Vien;
            _nutXoaTatCa.BanKinhBo = 6;
            _nutXoaTatCa.Text = "Xóa tất cả";
            _nutXoaTatCa.Font = AppTheme.ChuNhoDam;
            _nutXoaTatCa.MauChuTuyChinh = Color.FromArgb(185, 28, 28);
            _nutXoaTatCa.Click += (_, _) =>
            {
                if (LaTabCaNhan)
                {
                    var dsCn = _shell.KhoThongBaoCaNhan.LayTheoUser(_tenDangNhap)
                        .Where(x => CauHinhCucBo.ChoPhepThongBaoLoai(_tenDangNhap, x.Loai.ToString()))
                        .ToList();
                    if (dsCn.Count == 0) return;
                    if (!HopThoaiThongBao.HoiXacNhan(
                        FindForm(),
                        "Xóa tất cả thông báo cá nhân?",
                        $"Bạn có chắc muốn xóa toàn bộ {dsCn.Count} thông báo cá nhân đang có? Thao tác này không thể hoàn tác.",
                        "Xóa tất cả",
                        "Hủy",
                        LucideIconKind.Trash2,
                        AppTheme.Loi,
                        Color.FromArgb(254, 226, 226),
                        KieuNut.DoSang))
                    {
                        return;
                    }
                    _shell.KhoThongBaoCaNhan.XoaTatCaTheoUser(_tenDangNhap);
                    _idCaNhanDangChon = null;
                    CapNhatDuLieu();
                }
                else
                {
                    var dsHt = _kho.Loc(null, false, null, _cheDo)
                        .Where(x => !CauHinhCucBo.DaAnThongBaoHeThong(_tenDangNhap, x.Id) &&
                                    CauHinhCucBo.ChoPhepThongBaoLoai(_tenDangNhap, x.Loai.ToString()))
                        .ToList();
                    if (dsHt.Count == 0) return;
                    if (!HopThoaiThongBao.HoiXacNhan(
                        FindForm(),
                        "Xóa tất cả thông báo hệ thống?",
                        $"Toàn bộ {dsHt.Count} thông báo hệ thống hiện tại sẽ được ẩn khỏi tài khoản của bạn (không ảnh hưởng người dùng khác).",
                        "Xóa tất cả",
                        "Hủy",
                        LucideIconKind.Trash2,
                        AppTheme.Loi,
                        Color.FromArgb(254, 226, 226),
                        KieuNut.DoSang))
                    {
                        return;
                    }
                    CauHinhCucBo.AnTatCaThongBaoHeThong(_tenDangNhap, dsHt.Select(x => x.Id));
                    _idDangChon = null;
                    CapNhatDuLieu();
                }
            };

            _pnlBoLoc.Controls.AddRange(new Control[]
            {
                _nutMoiNhat, _nutUuTien, _nutChiChuaDoc, _khungTim, _nutDocHet, _nutXoaTatCa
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
            _phanTrang.TrangThayDoi += p =>
            {
                if (LaTabCaNhan) _trangCaNhan = p;
                else _trangHeThong = p;
                _pnlDsCuon.AutoScrollPosition = Point.Empty;
                TaiLaiDanhSachThe();
            };
            _pnlTrai.Controls.Add(_pnlDsCuon);
            _pnlTrai.Controls.Add(_phanTrang);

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

            _btnDanhDauDaKham.Text = "Đánh dấu đã khám";
            _btnDanhDauDaKham.Kieu = KieuNut.Chinh;
            _btnDanhDauDaKham.MauNenTuyChinh = Color.FromArgb(15, 118, 110);
            _btnDanhDauDaKham.MauNenHoverTuyChinh = Color.FromArgb(17, 94, 89);
            _btnDanhDauDaKham.BanKinhBo = AppTheme.BoGoc;
            _btnDanhDauDaKham.LucideIcon = LucideIconKind.Check;
            _btnDanhDauDaKham.Font = AppTheme.ChuNhoDam;
            _btnDanhDauDaKham.Visible = false;
            _btnDanhDauDaKham.Click += (_, _) =>
            {
                var cn = TinCaNhanDangChon;
                if (cn?.ReminderId is long rid)
                {
                    _shell.KhoNhacTaiKham.DanhDauDaKham(rid);
                    _shell.KhoThongBaoCaNhan.DanhDauDaDocTheoReminder(rid);
                    if (!_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi)
                    {
                        _ = _shell.SupportAdminService.DanhDauDaKhamServerAsync(rid, _tenDangNhap ?? _shell.TenDangNhapHienTai ?? string.Empty);
                    }
                }
                if (cn != null)
                    _shell.KhoThongBaoCaNhan.DanhDauDaDoc(cn.Id);
                CapNhatDuLieu();
            };

            _btnDaXemCaNhan.Text = "Đã xem";
            _btnDaXemCaNhan.Kieu = KieuNut.Vien;
            _btnDaXemCaNhan.BanKinhBo = AppTheme.BoGoc;
            _btnDaXemCaNhan.LucideIcon = LucideIconKind.Check;
            _btnDaXemCaNhan.Font = AppTheme.ChuNhoDam;
            _btnDaXemCaNhan.Visible = false;
            _btnDaXemCaNhan.Click += (_, _) =>
            {
                var cn = TinCaNhanDangChon;
                if (cn != null)
                {
                    _shell.KhoThongBaoCaNhan.DanhDauDaDoc(cn.Id);
                    CapNhatDuLieu();
                }
            };

            _btnHanhDongThietLap.Text = "Thiết lập ngay";
            _btnHanhDongThietLap.Kieu = KieuNut.Chinh;
            _btnHanhDongThietLap.BanKinhBo = AppTheme.BoGoc;
            _btnHanhDongThietLap.Font = AppTheme.ChuNhoDam;
            _btnHanhDongThietLap.Visible = false;
            _btnHanhDongThietLap.Click += (_, _) =>
            {
                var cn = TinCaNhanDangChon;
                if (cn == null) return;
                _shell.KhoThongBaoCaNhan.DanhDauDaDoc(cn.Id);
                _shell.ThucHienHanhDongThongBao(cn.MaHanhDong);
            };

            _btnGoThongBaoHeThong.Text = "Gỡ thông báo toàn hệ thống";
            _btnGoThongBaoHeThong.Kieu = KieuNut.Vien;
            _btnGoThongBaoHeThong.BanKinhBo = AppTheme.BoGoc;
            _btnGoThongBaoHeThong.LucideIcon = LucideIconKind.Trash2;
            _btnGoThongBaoHeThong.Font = AppTheme.ChuNhoDam;
            _btnGoThongBaoHeThong.MauChuTuyChinh = Color.FromArgb(185, 28, 28);
            _btnGoThongBaoHeThong.Visible = false;
            _btnGoThongBaoHeThong.Click += (_, _) =>
            {
                var tb = TinDangChon;
                if (tb != null && CoQuyenGoThongBao(tb) && !tb.DaBiGo && !_kho.LaDaBiGo(tb.Id))
                    _ = XuLyGoThongBaoHeThongAsync(tb);
            };

            _pnlChiTietCuon.Controls.Add(_btnDanhDauDaKham);
            _pnlChiTietCuon.Controls.Add(_btnDaXemCaNhan);
            _pnlChiTietCuon.Controls.Add(_btnHanhDongThietLap);
            _pnlChiTietCuon.Controls.Add(_btnGoThongBaoHeThong);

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

            int yBoLoc = 0;
            if (_coTabCaNhan)
            {
                int wTab = Math.Min(this.Px(460), _khungChinh.Width);
                int hTab = this.Px(40);
                _tabsNguon.SetBounds(0, 0, wTab, hTab);
                yBoLoc = hTab + this.Px(10);
            }

            int hBoLoc = this.Px(88);
            _pnlBoLoc.SetBounds(0, yBoLoc, _khungChinh.Width, hBoLoc);
            BoTriThanhBoLoc();

            int yCot = yBoLoc + hBoLoc + this.Px(12);
            int hCot = Math.Max(this.Px(160), _khungChinh.Height - yCot);
            _pnlNoiDung.SetBounds(0, yCot, _khungChinh.Width, hCot);

            int gapCot = this.Px(14);
            int wTrai = (int)((_pnlNoiDung.Width - gapCot) * 0.42f);
            _pnlTrai.SetBounds(0, 0, wTrai, hCot);
            CapNhatVungCuonTrai();

            _pnlPhai.SetBounds(wTrai + gapCot, 0, Math.Max(120, _pnlNoiDung.Width - wTrai - gapCot), hCot);

            BoTriDanhSachThe();
            CapNhatKhungChiTiet();
        }

        private void CapNhatVungCuonTrai()
        {
            int wTrai = _pnlTrai.Width;
            int hCot = _pnlTrai.Height;
            bool coPhanTrang = _phanTrang.TongTrang > 1;
            _phanTrang.Visible = coPhanTrang;
            int hFooter = coPhanTrang ? this.Px(46) : 0;
            _pnlDsCuon.SetBounds(this.Px(4), this.Px(4), Math.Max(40, wTrai - this.Px(8)), Math.Max(40, hCot - this.Px(8) - hFooter));
            if (coPhanTrang)
            {
                _phanTrang.SetBounds(this.Px(6), _pnlDsCuon.Bottom + this.Px(4), Math.Max(120, wTrai - this.Px(12)), this.Px(38));
            }
        }

        private void BoTriThanhBoLoc()
        {
            int pad = this.Px(16);
            int yRow1 = this.Px(11);
            int hChip = this.Px(28);
            int x = pad;
            bool laCaNhan = LaTabCaNhan;
            foreach (var chip in _chipLoai)
            {
                chip.Visible = !laCaNhan;
                if (!laCaNhan)
                {
                    int wc = chip.DoRongLyTuong();
                    chip.Bounds = new Rectangle(x, yRow1, wc, hChip);
                    x += wc + this.Px(8);
                }
            }
            foreach (var chip in _chipCaNhan)
            {
                chip.Visible = laCaNhan;
                if (laCaNhan)
                {
                    int wc = chip.DoRongLyTuong();
                    chip.Bounds = new Rectangle(x, yRow1, wc, hChip);
                    x += wc + this.Px(5);
                }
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

            int wXoaTatCa = TextRenderer.MeasureText(_nutXoaTatCa.Text, _nutXoaTatCa.Font, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(22);
            _nutXoaTatCa.Bounds = new Rectangle(_pnlBoLoc.Width - pad - wXoaTatCa, yRow2, wXoaTatCa, hCtrl);

            int wDocHet = TextRenderer.MeasureText(_nutDocHet.Text, _nutDocHet.Font, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(16);
            _nutDocHet.Bounds = new Rectangle(_nutXoaTatCa.Left - this.Px(6) - wDocHet, yRow2, wDocHet, hCtrl);

            int wTim = Math.Max(this.Px(120), _nutDocHet.Left - x2 - this.Px(10));
            _khungTim.Bounds = new Rectangle(x2, yRow2, wTim, hCtrl);
            int hTxt = Math.Min(hCtrl - this.Px(6), _txtTim.PreferredHeight + this.Px(4));
            _txtTim.Bounds = new Rectangle(this.Px(30), (hCtrl - hTxt) / 2 + this.Px(1), Math.Max(40, wTim - this.Px(38)), hTxt);
        }

        private void CapNhatDuLieu()
        {
            if (LaTabCaNhan)
            {
                var tatCaCaNhan = _shell.KhoThongBaoCaNhan.LayTheoUser(_tenDangNhap)
                    .Where(x => CauHinhCucBo.ChoPhepThongBaoLoai(_tenDangNhap, x.Loai.ToString()))
                    .ToList();
                int tongCn = tatCaCaNhan.Count;
                int soLichMoi = tatCaCaNhan.Count(x => x.Loai == LoaiThongBaoCaNhan.LichNhacMoi);
                int soDenGio = tatCaCaNhan.Count(x => x.Loai == LoaiThongBaoCaNhan.DenGioTaiKham);
                int soHoSo = tatCaCaNhan.Count(x => x.Loai == LoaiThongBaoCaNhan.HoSoSucKhoe);
                int soTuVan = tatCaCaNhan.Count(x => x.Loai == LoaiThongBaoCaNhan.TinNhanTuVan);
                int soHoTro = tatCaCaNhan.Count(x => x.Loai == LoaiThongBaoCaNhan.BaoLoiHoTro);
                int so115 = tatCaCaNhan.Count(x => x.Loai == LoaiThongBaoCaNhan.KhanCap115);
                int soBaoMat = tatCaCaNhan.Count(x => x.Loai == LoaiThongBaoCaNhan.BaoMatThietBi);
                int soChuaDocCn = tatCaCaNhan.Count(x => x.ChuaDoc);

                foreach (var chip in _chipCaNhan)
                {
                    int dem = chip.Loai switch
                    {
                        null => tongCn,
                        LoaiThongBaoCaNhan.LichNhacMoi => soLichMoi,
                        LoaiThongBaoCaNhan.DenGioTaiKham => soDenGio,
                        LoaiThongBaoCaNhan.HoSoSucKhoe => soHoSo,
                        LoaiThongBaoCaNhan.TinNhanTuVan => soTuVan,
                        LoaiThongBaoCaNhan.BaoLoiHoTro => soHoTro,
                        LoaiThongBaoCaNhan.KhanCap115 => so115,
                        _ => soBaoMat
                    };
                    chip.DatTrangThai($"{chip.NhanGoc} ({dem})", chip.Loai == _loaiCaNhanDangLoc);
                }

                _nutMoiNhat.DangChon = _cheDo == CheDoSapXepThongBao.MoiNhatTruoc;
                _nutUuTien.DangChon = _cheDo == CheDoSapXepThongBao.UuTienKhanCap;
                _nutChiChuaDoc.Text = $"Chỉ chưa đọc ({soChuaDocCn})";
                _nutChiChuaDoc.DangChon = _chiChuaDoc;
                _nutDocHet.Enabled = soChuaDocCn > 0;
                _nutXoaTatCa.Enabled = tongCn > 0;

                string kw = (_txtTim.Text ?? string.Empty).Trim();
                IEnumerable<ThongBaoCaNhanItem> q = tatCaCaNhan;
                if (_loaiCaNhanDangLoc.HasValue)
                    q = q.Where(x => x.Loai == _loaiCaNhanDangLoc.Value);
                if (_chiChuaDoc)
                    q = q.Where(x => x.ChuaDoc);
                if (!string.IsNullOrEmpty(kw))
                {
                    q = q.Where(x =>
                        x.TieuDe.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.NoiDung.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        (!string.IsNullOrWhiteSpace(x.TenBacSi) && x.TenBacSi.Contains(kw, StringComparison.OrdinalIgnoreCase)));
                }

                _dsCaNhanLoc = (_cheDo == CheDoSapXepThongBao.UuTienKhanCap
                    ? q.OrderByDescending(x => x.Loai == LoaiThongBaoCaNhan.KhanCap115)
                       .ThenByDescending(x => x.Loai == LoaiThongBaoCaNhan.DenGioTaiKham)
                       .ThenByDescending(x => x.QuaGioHen)
                       .ThenByDescending(x => x.Loai == LoaiThongBaoCaNhan.TinNhanTuVan)
                       .ThenByDescending(x => x.ChuaDoc)
                       .ThenByDescending(x => x.ThoiGian)
                    : q.OrderByDescending(x => x.ThoiGian)).ToList();

                if (_dsCaNhanLoc.Count == 0)
                    _idCaNhanDangChon = null;
                else if (_idCaNhanDangChon == null || !_dsCaNhanLoc.Any(x => x.Id == _idCaNhanDangChon))
                    _idCaNhanDangChon = _dsCaNhanLoc[0].Id;

                if (_dongBoTrangLanDau && _idCaNhanDangChon != null)
                {
                    int idxSel = _dsCaNhanLoc.FindIndex(x => x.Id == _idCaNhanDangChon);
                    if (idxSel >= 0) _trangCaNhan = (idxSel / SoTinMoiTrang) + 1;
                    _dongBoTrangLanDau = false;
                }

                TaiLaiDanhSachThe();
                BoTriThanhBoLoc();
                CapNhatKhungChiTiet();
                return;
            }

            var tatCaHeThong = _kho.Loc(null, false, null, _cheDo)
                .Where(x => !CauHinhCucBo.DaAnThongBaoHeThong(_tenDangNhap, x.Id) &&
                            CauHinhCucBo.ChoPhepThongBaoLoai(_tenDangNhap, x.Loai.ToString()))
                .ToList();
            int tong = tatCaHeThong.Count;
            _tongHeThongHienThi = tong;
            int soDich = tatCaHeThong.Count(x => x.Loai == LoaiThongBaoHeThong.DichBenh);
            int soBaoTri = tatCaHeThong.Count(x => x.Loai == LoaiThongBaoHeThong.BaoTri);
            int soThuoc = tatCaHeThong.Count(x => x.Loai == LoaiThongBaoHeThong.Thuoc);
            int soBacSi = tatCaHeThong.Count(x => x.Loai == LoaiThongBaoHeThong.BacSi);
            int soChuaDocHt = tatCaHeThong.Count(x => x.ChuaDoc);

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
            _nutChiChuaDoc.Text = $"Chỉ chưa đọc ({soChuaDocHt})";
            _nutChiChuaDoc.DangChon = _chiChuaDoc;
            _nutDocHet.Enabled = soChuaDocHt > 0;
            _nutXoaTatCa.Enabled = tong > 0;

            _dsLoc = _kho.Loc(_loaiDangLoc, _chiChuaDoc, _txtTim.Text, _cheDo)
                .Where(x => !CauHinhCucBo.DaAnThongBaoHeThong(_tenDangNhap, x.Id) &&
                            CauHinhCucBo.ChoPhepThongBaoLoai(_tenDangNhap, x.Loai.ToString()))
                .ToList();

            if (_dsLoc.Count == 0)
            {
                _idDangChon = null;
            }
            else if (_idDangChon == null || !_dsLoc.Any(x => x.Id == _idDangChon))
            {
                _idDangChon = _dsLoc[0].Id;
            }

            if (_dongBoTrangLanDau && _idDangChon != null)
            {
                int idxSel = _dsLoc.FindIndex(x => x.Id == _idDangChon);
                if (idxSel >= 0) _trangHeThong = (idxSel / SoTinMoiTrang) + 1;
                _dongBoTrangLanDau = false;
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

            if (LaTabCaNhan)
            {
                int tongTrangCn = Math.Max(1, (int)Math.Ceiling(_dsCaNhanLoc.Count / (double)SoTinMoiTrang));
                _trangCaNhan = Math.Clamp(_trangCaNhan, 1, tongTrangCn);
                _phanTrang.CapNhatTrang(_trangCaNhan, tongTrangCn);
                CapNhatVungCuonTrai();

                if (_dsCaNhanLoc.Count == 0)
                {
                    int tongCn = _shell.KhoThongBaoCaNhan.LayTheoUser(_tenDangNhap).Count;
                    var lblRong = new Label
                    {
                        AutoSize = false,
                        UseMnemonic = false,
                        Dock = DockStyle.Fill,
                        BackColor = AppTheme.NenTrang,
                        TextAlign = ContentAlignment.MiddleCenter,
                        Font = AppTheme.ChuThuong,
                        ForeColor = AppTheme.ChuPhu,
                        Text = tongCn == 0
                            ? "Chưa có thông báo cá nhân nào dành cho bạn."
                            : "Không tìm thấy thông báo cá nhân khớp bộ lọc hiện tại."
                    };
                    _pnlDsCuon.Controls.Add(lblRong);
                    _pnlDsCuon.AutoScrollMinSize = Size.Empty;
                    _pnlDsCuon.ResumeLayout(true);
                    return;
                }

                var pageItemsCn = _dsCaNhanLoc.Skip((_trangCaNhan - 1) * SoTinMoiTrang).Take(SoTinMoiTrang).ToList();
                for (int i = 0; i < pageItemsCn.Count; i++)
                {
                    var item = pageItemsCn[i];
                    var mau = LayMauSacCaNhan(item);
                    string? nhanBs = !string.IsNullOrWhiteSpace(item.TenBacSi) ? "Do BS đặt" : null;
                    var the = new TheTinTrongDanhSach(
                        mau.Nhan,
                        mau.MauNhan,
                        mau.MauNen,
                        item.ChuaDoc,
                        item.ThoiGian.ToString("dd/MM HH:mm"),
                        item.TieuDe,
                        item.Id == _idCaNhanDangChon,
                        nhanBs,
                        Color.FromArgb(15, 118, 110),
                        Color.FromArgb(240, 253, 250),
                        onChon: () =>
                        {
                            _idCaNhanDangChon = item.Id;
                            _shell.KhoThongBaoCaNhan.DanhDauDaDoc(item.Id);
                            CapNhatDuLieu();
                        },
                        onXoa: () =>
                        {
                            _shell.KhoThongBaoCaNhan.Xoa(item.Id);
                            if (_idCaNhanDangChon == item.Id) _idCaNhanDangChon = null;
                            CapNhatDuLieu();
                        });
                    _pnlDsCuon.Controls.Add(the);
                }

                _pnlDsCuon.ResumeLayout(false);
                BoTriDanhSachThe();
                return;
            }

            int tongTrangHt = Math.Max(1, (int)Math.Ceiling(_dsLoc.Count / (double)SoTinMoiTrang));
            _trangHeThong = Math.Clamp(_trangHeThong, 1, tongTrangHt);
            _phanTrang.CapNhatTrang(_trangHeThong, tongTrangHt);
            CapNhatVungCuonTrai();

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
                    Text = _tongHeThongHienThi == 0
                        ? "Không có thông báo hệ thống nào hiển thị."
                        : "Không tìm thấy thông báo khớp bộ lọc hiện tại."
                };
                _pnlDsCuon.Controls.Add(lblRong);
                _pnlDsCuon.AutoScrollMinSize = Size.Empty;
                _pnlDsCuon.ResumeLayout(true);
                return;
            }

            var pageItemsHt = _dsLoc.Skip((_trangHeThong - 1) * SoTinMoiTrang).Take(SoTinMoiTrang).ToList();
            for (int i = 0; i < pageItemsHt.Count; i++)
            {
                var item = pageItemsHt[i];
                bool biGo = item.DaBiGo || _kho.LaDaBiGo(item.Id);
                bool daKhoa = biGo && _kho.DaKhoaClick(item.Id);
                bool coQuyenGo = CoQuyenGoThongBao(item) && !biGo;
                var the = new TheTinTrongDanhSach(
                    item.NhanLoai,
                    item.MauNhan,
                    item.MauNen,
                    !biGo && item.ChuaDoc,
                    item.ThoiGian,
                    item.TieuDe,
                    !biGo && item.Id == _idDangChon,
                    nhanPhu: biGo ? "Đã bị gỡ" : null,
                    mauNhanPhu: Color.FromArgb(100, 116, 139),
                    mauNenPhu: Color.FromArgb(241, 245, 249),
                    biGo: biGo,
                    daKhoaClick: daKhoa,
                    onChon: () =>
                    {
                        if (biGo)
                        {
                            if (_kho.DaKhoaClick(item.Id))
                                return;
                            _kho.KhoaClickSauCanhBao(item.Id);
                            HopThoaiThongBao.HienCanhBao(
                                FindForm(),
                                "Thông báo đã bị gỡ",
                                "Thông báo này đã bị quản trị viên gỡ bỏ khỏi hệ thống và không còn khả dụng.");
                            TaiLaiDanhSachThe();
                            return;
                        }
                        _idDangChon = item.Id;
                        _kho.DanhDauDaDoc(item.Id);
                        CapNhatDuLieu();
                    },
                    onXoa: () =>
                    {
                        if (coQuyenGo)
                        {
                            _ = XuLyGoThongBaoHeThongAsync(item);
                            return;
                        }
                        CauHinhCucBo.AnThongBaoHeThong(_tenDangNhap, item.Id);
                        if (_idDangChon == item.Id) _idDangChon = null;
                        CapNhatDuLieu();
                    });
                _pnlDsCuon.Controls.Add(the);
            }

            _pnlDsCuon.ResumeLayout(false);
            BoTriDanhSachThe();
        }

        private void BoTriDanhSachThe()
        {
            int count = _pnlDsCuon.Controls.OfType<TheTinTrongDanhSach>().Count();
            if (count == 0 || _pnlDsCuon.Width < 40) return;

            int pad = this.Px(8);
            int hCard = this.Px(96);
            int gapCard = this.Px(8);
            int tongH = pad * 2 + count * hCard + Math.Max(0, count - 1) * gapCard;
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

        private bool CoQuyenGoThongBao(DuLieuThongBaoHeThong tb) =>
            tb.Id.StartsWith("srv-", StringComparison.OrdinalIgnoreCase) &&
            (_shell.LaSystemAdmin || (_shell.LaContentAdmin && tb.Loai != LoaiThongBaoHeThong.BaoTri));

        private async Task XuLyGoThongBaoHeThongAsync(DuLieuThongBaoHeThong item)
        {
            if (!CoQuyenGoThongBao(item)) return;
            if (!_shell.LaCheDoGiaoDienThuan && !SupportAdminClientService.BatLuongSocketGiaiDoan23)
            {
                HopThoaiThongBao.HienThongTin(FindForm(), "Chức năng đang hoàn thiện",
                    SupportAdminClientService.ThongBaoChoHoanThienServer("Gỡ thông báo toàn hệ thống", "NV2 Hoàng Anh"),
                    LucideIconKind.Info, "Đã hiểu");
                return;
            }
            string rawId = item.Id.StartsWith("srv-", StringComparison.OrdinalIgnoreCase) ? item.Id[4..] : item.Id;
            if (!long.TryParse(rawId, out long tbId) || tbId <= 0)
            {
                CauHinhCucBo.AnThongBaoHeThong(_tenDangNhap, item.Id);
                if (_idDangChon == item.Id) _idDangChon = null;
                CapNhatDuLieu();
                return;
            }

            if (!HopThoaiThongBao.HoiXacNhan(
                FindForm(),
                "Gỡ thông báo toàn hệ thống?",
                $"Bạn có chắc muốn gỡ thông báo \"{item.TieuDe}\" khỏi toàn hệ thống?\nNgười dùng và bác sĩ sẽ nhận trạng thái đã bị gỡ và không thể mở lại.",
                "Gỡ thông báo",
                "Hủy",
                LucideIconKind.Trash2,
                AppTheme.Loi,
                Color.FromArgb(254, 226, 226),
                KieuNut.DoSang))
            {
                return;
            }

            if (!_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi)
            {
                var (ok, msg) = await _shell.SupportAdminService.XoaThongBaoHeThongAsync(tbId);
                if (IsDisposed) return;
                if (!ok)
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Không gỡ được thông báo", msg);
                    return;
                }
            }

            _kho.XoaHoanToan(item.Id);
            if (_idDangChon == item.Id) _idDangChon = null;
            CapNhatDuLieu();
        }

        private DuLieuThongBaoHeThong? TinDangChon =>
            _idDangChon == null ? null : _dsLoc.FirstOrDefault(x => x.Id == _idDangChon);

        private ThongBaoCaNhanItem? TinCaNhanDangChon =>
            _idCaNhanDangChon == null ? null : _dsCaNhanLoc.FirstOrDefault(x => x.Id == _idCaNhanDangChon);

        private static (string Nhan, Color MauNhan, Color MauNen, Color MauVien) LayMauSacCaNhan(ThongBaoCaNhanItem item) =>
            item.Loai switch
            {
                LoaiThongBaoCaNhan.LichNhacMoi => (
                    "Lịch hẹn mới",
                    Color.FromArgb(55, 48, 163),
                    Color.FromArgb(238, 242, 255),
                    Color.FromArgb(129, 140, 248)),
                LoaiThongBaoCaNhan.DenGioTaiKham => (
                    item.QuaGioHen ? "Quá giờ hẹn" : "Đến giờ khám",
                    Color.FromArgb(30, 64, 175),
                    Color.FromArgb(239, 246, 255),
                    Color.FromArgb(37, 99, 235)),
                LoaiThongBaoCaNhan.HoSoSucKhoe => (
                    "Hồ sơ y tế",
                    Color.FromArgb(15, 118, 110),
                    Color.FromArgb(240, 253, 250),
                    Color.FromArgb(45, 212, 191)),
                LoaiThongBaoCaNhan.BaoLoiHoTro => (
                    "Hỗ trợ",
                    Color.FromArgb(29, 78, 216),
                    Color.FromArgb(239, 246, 255),
                    Color.FromArgb(96, 165, 250)),
                LoaiThongBaoCaNhan.TinNhanTuVan => (
                    "Tư vấn BS",
                    Color.FromArgb(15, 118, 110),
                    Color.FromArgb(240, 253, 250),
                    Color.FromArgb(45, 212, 191)),
                LoaiThongBaoCaNhan.KhanCap115 => (
                    "Khẩn cấp 115",
                    Color.FromArgb(185, 28, 28),
                    Color.FromArgb(254, 226, 226),
                    Color.FromArgb(248, 113, 113)),
                _ => (
                    "Bảo mật",
                    Color.FromArgb(146, 64, 14),
                    Color.FromArgb(255, 251, 235),
                    Color.FromArgb(245, 158, 11))
            };

        private void CapNhatKhungChiTiet()
        {
            int wPhai = Math.Max(this.Px(220), _pnlChiTietCuon.ClientSize.Width - this.Px(44));
            _btnDanhDauDaKham.Visible = false;
            _btnDaXemCaNhan.Visible = false;
            _btnHanhDongThietLap.Visible = false;
            _btnGoThongBaoHeThong.Visible = false;

            if (LaTabCaNhan)
            {
                var cn = TinCaNhanDangChon;
                if (cn == null)
                {
                    int tongCn = _shell.KhoThongBaoCaNhan.LayTheoUser(_tenDangNhap).Count;
                    _pnlChiTietHead.Height = this.Px(76);
                    _lblChiTietNoiDung.Text = tongCn == 0
                        ? "Bạn chưa có thông báo cá nhân nào (lịch nhắc tái khám từ bác sĩ, tự đặt lịch hoặc cảnh báo bảo mật)."
                        : "Vui lòng đổi bộ lọc hoặc từ khóa tìm kiếm ở phía trên để xem thông báo cá nhân.";
                }
                else
                {
                    int hTd = ChuThoang.DoCao(cn.TieuDe, FontTieuDeTinLon, Math.Max(140, _pnlPhai.Width - this.Px(52)), this.Px(4), 0);
                    _pnlChiTietHead.Height = this.Px(60) + hTd + this.Px(14);
                    _lblChiTietNoiDung.Text = cn.NoiDung;
                }

                int hNdCn = Math.Max(this.Px(60), _lblChiTietNoiDung.TinhChieuCao(wPhai));
                _lblChiTietNoiDung.Bounds = new Rectangle(this.Px(22), this.Px(16), wPhai, hNdCn + this.Px(14));

                int yNut = _lblChiTietNoiDung.Bottom + this.Px(10);
                int xNut = this.Px(22);
                int hNut = this.Px(36);
                bool coNut = false;

                if (cn?.ReminderId is long rid)
                {
                    var lich = _shell.KhoNhacTaiKham.LayTheoUser(_tenDangNhap).FirstOrDefault(x => x.Id == rid);
                    if (lich != null && lich.TrangThai != "DaHuy")
                    {
                        bool daKham = lich.DaHoanThanh || string.Equals(lich.TrangThai, "DaKham", StringComparison.OrdinalIgnoreCase);
                        _btnDanhDauDaKham.Text = daKham ? "Đã hoàn thành khám" : "Đánh dấu đã khám";
                        _btnDanhDauDaKham.Enabled = !daKham;
                        _btnDanhDauDaKham.Bounds = new Rectangle(xNut, yNut, this.Px(182), hNut);
                        _btnDanhDauDaKham.Visible = true;
                        xNut = _btnDanhDauDaKham.Right + this.Px(10);
                        coNut = true;
                    }
                }

                if (cn != null && string.Equals(cn.MaHanhDong, "TAO_MA_PIN", StringComparison.OrdinalIgnoreCase))
                {
                    _btnHanhDongThietLap.Text = "Tạo mã PIN";
                    _btnHanhDongThietLap.LucideIcon = LucideIconKind.KeyRound;
                    _btnHanhDongThietLap.MauNenTuyChinh = AppTheme.Chinh;
                    _btnHanhDongThietLap.MauNenHoverTuyChinh = AppTheme.ChinhDam;
                    _btnHanhDongThietLap.Bounds = new Rectangle(xNut, yNut, this.Px(144), hNut);
                    _btnHanhDongThietLap.Visible = true;
                    xNut = _btnHanhDongThietLap.Right + this.Px(10);
                    coNut = true;
                }
                else if (cn != null && string.Equals(cn.MaHanhDong, "CAP_NHAT_HO_SO", StringComparison.OrdinalIgnoreCase))
                {
                    _btnHanhDongThietLap.Text = "Cập nhật hồ sơ";
                    _btnHanhDongThietLap.LucideIcon = LucideIconKind.User;
                    _btnHanhDongThietLap.MauNenTuyChinh = Color.FromArgb(15, 118, 110);
                    _btnHanhDongThietLap.MauNenHoverTuyChinh = Color.FromArgb(17, 94, 89);
                    _btnHanhDongThietLap.Bounds = new Rectangle(xNut, yNut, this.Px(168), hNut);
                    _btnHanhDongThietLap.Visible = true;
                    xNut = _btnHanhDongThietLap.Right + this.Px(10);
                    coNut = true;
                }
                else if (cn != null && string.Equals(cn.MaHanhDong, "MO_TRAM_115", StringComparison.OrdinalIgnoreCase))
                {
                    _btnHanhDongThietLap.Text = "Mở Trạm trực 115";
                    _btnHanhDongThietLap.LucideIcon = LucideIconKind.ShieldCheck;
                    _btnHanhDongThietLap.MauNenTuyChinh = AppTheme.Loi;
                    _btnHanhDongThietLap.MauNenHoverTuyChinh = Color.FromArgb(185, 28, 28);
                    _btnHanhDongThietLap.Bounds = new Rectangle(xNut, yNut, this.Px(182), hNut);
                    _btnHanhDongThietLap.Visible = true;
                    xNut = _btnHanhDongThietLap.Right + this.Px(10);
                    coNut = true;
                }
                else if (cn != null && string.Equals(cn.MaHanhDong, "MO_HO_TRO", StringComparison.OrdinalIgnoreCase))
                {
                    _btnHanhDongThietLap.Text = "Mở Hỗ trợ hệ thống";
                    _btnHanhDongThietLap.LucideIcon = LucideIconKind.MessageSquare;
                    _btnHanhDongThietLap.MauNenTuyChinh = AppTheme.Chinh;
                    _btnHanhDongThietLap.MauNenHoverTuyChinh = AppTheme.ChinhDam;
                    _btnHanhDongThietLap.Bounds = new Rectangle(xNut, yNut, this.Px(188), hNut);
                    _btnHanhDongThietLap.Visible = true;
                    xNut = _btnHanhDongThietLap.Right + this.Px(10);
                    coNut = true;
                }
                else if (cn != null && !string.IsNullOrWhiteSpace(cn.MaHanhDong) &&
                         (cn.MaHanhDong.StartsWith("MO_CHAT", StringComparison.OrdinalIgnoreCase)))
                {
                    _btnHanhDongThietLap.Text = "Mở hội thoại";
                    _btnHanhDongThietLap.LucideIcon = LucideIconKind.MessageSquare;
                    _btnHanhDongThietLap.MauNenTuyChinh = Color.FromArgb(15, 118, 110);
                    _btnHanhDongThietLap.MauNenHoverTuyChinh = Color.FromArgb(17, 94, 89);
                    _btnHanhDongThietLap.Bounds = new Rectangle(xNut, yNut, this.Px(152), hNut);
                    _btnHanhDongThietLap.Visible = true;
                    xNut = _btnHanhDongThietLap.Right + this.Px(10);
                    coNut = true;
                }

                if (cn != null && cn.ChuaDoc)
                {
                    _btnDaXemCaNhan.Bounds = new Rectangle(xNut, yNut, this.Px(116), hNut);
                    _btnDaXemCaNhan.Visible = true;
                    coNut = true;
                }

                _pnlChiTietCuon.AutoScrollMinSize = new Size(0, coNut ? yNut + hNut + this.Px(20) : _lblChiTietNoiDung.Bottom + this.Px(16));
                _pnlChiTietHead.Invalidate();
                return;
            }

            var tb = TinDangChon;
            bool tbBiGo = tb != null && (tb.DaBiGo || _kho.LaDaBiGo(tb.Id));
            if (tb == null)
            {
                _pnlChiTietHead.Height = this.Px(76);
                _lblChiTietNoiDung.Text = _kho.TongSo == 0
                    ? "Hệ thống hiện chưa có thông báo nào được phát từ Quản trị viên."
                    : "Vui lòng đổi bộ lọc hoặc từ khóa tìm kiếm ở phía trên để xem nội dung thông báo.";
            }
            else if (tbBiGo)
            {
                int hTd = ChuThoang.DoCao(tb.TieuDe, FontTieuDeTinLon, Math.Max(140, _pnlPhai.Width - this.Px(52)), this.Px(4), 0);
                _pnlChiTietHead.Height = this.Px(60) + hTd + this.Px(14);
                _lblChiTietNoiDung.Text = "Thông báo này đã bị quản trị viên gỡ bỏ khỏi hệ thống và không còn khả dụng.";
            }
            else
            {
                int hTd = ChuThoang.DoCao(tb.TieuDe, FontTieuDeTinLon, Math.Max(140, _pnlPhai.Width - this.Px(52)), this.Px(4), 0);
                _pnlChiTietHead.Height = this.Px(60) + hTd + this.Px(14);
                _lblChiTietNoiDung.Text = tb.NoiDungChiTiet;
            }

            int hNd = Math.Max(this.Px(60), _lblChiTietNoiDung.TinhChieuCao(wPhai));
            _lblChiTietNoiDung.Bounds = new Rectangle(this.Px(22), this.Px(16), wPhai, hNd + this.Px(14));
            if (tb != null && !tbBiGo && CoQuyenGoThongBao(tb))
            {
                int yBtn = _lblChiTietNoiDung.Bottom + this.Px(10);
                int hBtn = this.Px(36);
                _btnGoThongBaoHeThong.Bounds = new Rectangle(this.Px(22), yBtn, this.Px(224), hBtn);
                _btnGoThongBaoHeThong.Visible = true;
                _pnlChiTietCuon.AutoScrollMinSize = new Size(0, yBtn + hBtn + this.Px(20));
            }
            else
            {
                _pnlChiTietCuon.AutoScrollMinSize = new Size(0, _lblChiTietNoiDung.Bottom + this.Px(16));
            }
            _pnlChiTietHead.Invalidate();
        }

        private void VeHeaderChiTiet(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(AppTheme.NenTrang);

            int pad = this.Px(22);
            if (LaTabCaNhan)
            {
                var cn = TinCaNhanDangChon;
                if (cn == null)
                {
                    TextRenderer.DrawText(g, "Không có thông báo cá nhân được chọn", AppTheme.ChuMucLon,
                        new Rectangle(pad, this.Px(20), Math.Max(120, _pnlChiTietHead.Width - pad * 2), this.Px(30)),
                        AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    return;
                }

                var mau = LayMauSacCaNhan(cn);
                using (var bTop = new SolidBrush(mau.MauNhan))
                    g.FillRectangle(bTop, this.Px(4), 0, Math.Max(10, _pnlChiTietHead.Width - this.Px(8)), this.Px(4));

                int yCn = this.Px(18);
                int wBadgeCn = TextRenderer.MeasureText(g, mau.Nhan, FontBadgeLon, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(18);
                var rBadgeCn = new Rectangle(pad, yCn, wBadgeCn, this.Px(25));
                using (var pBd = AppTheme.DuongBoGoc(rBadgeCn, this.Px(5)))
                using (var bBd = new SolidBrush(mau.MauNhan))
                    g.FillPath(bBd, pBd);
                TextRenderer.DrawText(g, mau.Nhan, FontBadgeLon, rBadgeCn, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                int xNextCn = rBadgeCn.Right + this.Px(10);
                if (!string.IsNullOrWhiteSpace(cn.TenBacSi))
                {
                    string bsTag = $"Do BS đặt · {cn.TenBacSi}";
                    int wBs = TextRenderer.MeasureText(g, bsTag, FontBadgeLon, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(14);
                    if (xNextCn + wBs + this.Px(130) > _pnlChiTietHead.Width - pad)
                    {
                        bsTag = "Do BS đặt";
                        wBs = TextRenderer.MeasureText(g, bsTag, FontBadgeLon, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(14);
                    }
                    var rBs = new Rectangle(xNextCn, yCn, wBs, this.Px(25));
                    var mauTeal = Color.FromArgb(15, 118, 110);
                    using (var pBs = AppTheme.DuongBoGoc(rBs, this.Px(5)))
                    {
                        using (var bBs = new SolidBrush(Color.FromArgb(240, 253, 250)))
                            g.FillPath(bBs, pBs);
                        using (var penBs = new Pen(Color.FromArgb(94, 234, 212), 1.2f))
                            g.DrawPath(penBs, pBs);
                    }
                    TextRenderer.DrawText(g, bsTag, FontBadgeLon, rBs, mauTeal,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    xNextCn = rBs.Right + this.Px(10);
                }

                TextRenderer.DrawText(g, $"Lúc {cn.ThoiGian:dd/MM/yyyy HH:mm}", AppTheme.ChuNhoDam,
                    new Rectangle(xNextCn, yCn, Math.Max(80, _pnlChiTietHead.Width - xNextCn - pad), this.Px(25)),
                    AppTheme.ChuPhu, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                int wTitleCn = Math.Max(120, _pnlChiTietHead.Width - pad * 2);
                ChuThoang.Ve(g, cn.TieuDe, FontTieuDeTinLon,
                    new Rectangle(pad, this.Px(56), wTitleCn, _pnlChiTietHead.Height - this.Px(64)),
                    AppTheme.TieuDeMau, this.Px(4), 0);

                using var sepCn = new Pen(AppTheme.Vien, 1.15f);
                g.DrawLine(sepCn, pad, _pnlChiTietHead.Height - 1, _pnlChiTietHead.Width - pad, _pnlChiTietHead.Height - 1);
                return;
            }

            var tb = TinDangChon;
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

        private sealed class ChipLoc<TEnum> : Control where TEnum : struct, Enum
        {
            private bool _hover;
            public TEnum? Loai { get; }
            public string NhanGoc { get; }
            private readonly Color _mauNhan;
            private readonly Color _mauNen;
            private bool _chon;

            public ChipLoc(TEnum? loai, string nhanGoc, Color mauNhan, Color mauNen)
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
            private readonly string _nhanLoai;
            private readonly Color _mauNhan;
            private readonly Color _mauNen;
            private readonly bool _chuaDoc;
            private readonly string _thoiGian;
            private readonly string _tieuDe;
            private readonly bool _dangChon;
            private readonly string? _nhanPhu;
            private readonly Color _mauNhanPhu;
            private readonly Color _mauNenPhu;
            private readonly Action? _onChon;
            private readonly Action? _onXoa;
            private readonly bool _biGo;
            private readonly bool _daKhoaClick;
            private bool _hover;
            private bool _hoverXoa;

            private static readonly Font FontBadge = new("Segoe UI", 8.25F, FontStyle.Bold);
            private static readonly Font FontMoi = new("Segoe UI", 8F, FontStyle.Bold);

            private Rectangle VungNutXoa
            {
                get
                {
                    int sz = this.Px(22);
                    return new Rectangle(Width - this.Px(28), this.Px(8), sz, sz);
                }
            }

            public TheTinTrongDanhSach(
                string nhanLoai,
                Color mauNhan,
                Color mauNen,
                bool chuaDoc,
                string thoiGian,
                string tieuDe,
                bool dangChon,
                string? nhanPhu = null,
                Color? mauNhanPhu = null,
                Color? mauNenPhu = null,
                bool biGo = false,
                bool daKhoaClick = false,
                Action? onChon = null,
                Action? onXoa = null)
            {
                _nhanLoai = nhanLoai;
                _mauNhan = mauNhan;
                _mauNen = mauNen;
                _chuaDoc = chuaDoc;
                _thoiGian = thoiGian;
                _tieuDe = tieuDe;
                _dangChon = dangChon;
                _nhanPhu = nhanPhu;
                _mauNhanPhu = mauNhanPhu ?? Color.FromArgb(15, 118, 110);
                _mauNenPhu = mauNenPhu ?? Color.FromArgb(240, 253, 250);
                _biGo = biGo;
                _daKhoaClick = daKhoaClick;
                _onChon = onChon;
                _onXoa = onXoa;
                Cursor = _daKhoaClick ? Cursors.Default : Cursors.Hand;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; _hoverXoa = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                bool hit = _onXoa != null && VungNutXoa.Contains(e.Location);
                if (hit != _hoverXoa)
                {
                    _hoverXoa = hit;
                    Invalidate();
                }
                base.OnMouseMove(e);
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    if (_onXoa != null && VungNutXoa.Contains(e.Location))
                    {
                        _onXoa();
                        return;
                    }
                    if (_onChon != null)
                    {
                        _onChon();
                        return;
                    }
                }
                base.OnMouseClick(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

                var rect = new RectangleF(0.8f, 0.8f, Width - 2.2f, Height - 2.2f);
                using var path = AppTheme.DuongBoGoc(rect, this.Px(AppTheme.BoGoc));
                Color mauStripHien = _biGo ? Color.FromArgb(148, 163, 184) : _mauNhan;
                Color bg = _biGo
                    ? Color.FromArgb(245, 247, 250)
                    : (_dangChon ? Color.FromArgb(245, _mauNen) : (_hover ? Color.FromArgb(247, 250, 255) : AppTheme.NenTrang));
                Color vien = _biGo
                    ? Color.FromArgb(203, 213, 225)
                    : (_dangChon ? _mauNhan : (_hover ? AppTheme.ChinhSang : Color.FromArgb(196, 210, 226)));

                using (var b = new SolidBrush(bg))
                    g.FillPath(b, path);

                var st = g.Save();
                g.SetClip(path, CombineMode.Intersect);
                using (var bStrip = new SolidBrush(mauStripHien))
                    g.FillRectangle(bStrip, rect.X, this.Px(6), this.Px(4), Height - this.Px(12));
                g.Restore(st);

                using (var p = new Pen(vien, _dangChon && !_biGo ? 1.8f : 1.25f))
                    g.DrawPath(p, path);

                int x = this.Px(13);
                int yTop = this.Px(10);
                int wBadge = TextRenderer.MeasureText(g, _nhanLoai, FontBadge, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(14);
                var rBadge = new Rectangle(x, yTop, wBadge, this.Px(20));
                using (var pBd = AppTheme.DuongBoGoc(rBadge, this.Px(4)))
                using (var bBd = new SolidBrush(mauStripHien))
                    g.FillPath(bBd, pBd);
                TextRenderer.DrawText(g, _nhanLoai, FontBadge, rBadge, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                int xAfter = rBadge.Right + this.Px(6);
                if (!string.IsNullOrWhiteSpace(_nhanPhu))
                {
                    int wPhu = TextRenderer.MeasureText(g, _nhanPhu, FontMoi, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(12);
                    var rPhu = new Rectangle(xAfter, yTop, wPhu, this.Px(20));
                    using (var pPhu = AppTheme.DuongBoGoc(rPhu, this.Px(4)))
                    using (var bPhu = new SolidBrush(_mauNenPhu))
                        g.FillPath(bPhu, pPhu);
                    TextRenderer.DrawText(g, _nhanPhu, FontMoi, rPhu, _mauNhanPhu,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    xAfter = rPhu.Right + this.Px(6);
                }

                if (_chuaDoc)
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

                int rightPad = _onXoa != null ? this.Px(34) : this.Px(10);
                TextRenderer.DrawText(g, _thoiGian, AppTheme.ChuNho,
                    new Rectangle(xAfter, yTop, Math.Max(40, Width - xAfter - rightPad), this.Px(20)),
                    AppTheme.ChuPhu, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                if (_onXoa != null)
                {
                    var rX = VungNutXoa;
                    if (_hoverXoa)
                    {
                        using var pX = AppTheme.DuongBoGoc(rX, this.Px(4));
                        using var bX = new SolidBrush(Color.FromArgb(254, 226, 226));
                        g.FillPath(bX, pX);
                    }
                    float padX = this.Px(6);
                    using var penX = new Pen(_hoverXoa ? Color.FromArgb(220, 38, 38) : Color.FromArgb(148, 163, 184), 1.6f)
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round
                    };
                    g.DrawLine(penX, rX.Left + padX, rX.Top + padX, rX.Right - padX, rX.Bottom - padX);
                    g.DrawLine(penX, rX.Right - padX, rX.Top + padX, rX.Left + padX, rX.Bottom - padX);
                }

                int yTitle = yTop + this.Px(26);
                int wTitle = Math.Max(60, Width - x - this.Px(12));
                ChuThoang.Ve(g, _tieuDe, FontMucDanhSach,
                    new Rectangle(x, yTitle, wTitle, Height - yTitle - this.Px(8)),
                    _biGo ? AppTheme.ChuPhu : Color.FromArgb(15, 23, 42), this.Px(3), 0);
            }
        }
    }
}
