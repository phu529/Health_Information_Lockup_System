using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text;
using System.Windows.Forms;
using HealthClient.Network;
using HealthClient.Services;
using HealthShared;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Man 15: Ho so suc khoe ca nhan, Thong tin lien he khan cap (chi quan tri vien xem duoc),
    /// Lich nhac tai kham va The QR y te chuan ISO 18004 (khong chua thong tin dang nhap).
    /// </summary>
    internal sealed class TrangHoSoSucKhoe : UserControl, ITrang, ICoOverlay
    {
        private readonly FrmVo _shell;
        private readonly KhungChucNangTrai _khung;
        private readonly Panel _vungNoiDung;
        private readonly KhungCuonMuot _cuon = new();
        private readonly PanelMuot _noiDungCuon = new();

        private readonly Label _lblTieuDe = new();
        private readonly Label _lblMoTa = new();

        // Cot trai: Card Ho so co ban + Card Lien he khan cap
        private readonly TheBoGocPanel _cardHoSo = new();
        private readonly ONhapBoGoc _txtHoTen = new() { PlaceholderText = "Họ và tên *" };
        private readonly ONhapBoGoc _txtEmail = new() { PlaceholderText = "example@gmail.com" };
        private readonly ONhapBoGoc _txtNgaySinh = new() { PlaceholderText = "dd/MM/yyyy (VD: 12/05/1998)" };
        private readonly OChonBoGoc _cboGioiTinh = new();
        private readonly ONhapSoBoGoc _numChieuCao = new() { MinValue = 50, MaxValue = 250, Decimals = 0, DefaultWhenEmpty = 168, ChoPhepTrong = true, UnitText = "cm", PlaceholderText = "VD: 168" };
        private readonly ONhapSoBoGoc _numCanNang = new() { MinValue = 10, MaxValue = 250, Decimals = 1, DefaultWhenEmpty = 62, ChoPhepTrong = true, UnitText = "kg", PlaceholderText = "VD: 62" };
        private readonly OChonBoGoc _cboNhomMau = new();
        private readonly Label _lblBmi = new();
        private readonly ONhapBoGoc _txtDiUng = new() { PlaceholderText = "VD: Penicillin, hải sản (bỏ trống nếu chưa ghi nhận)" };
        private readonly ONhapBoGoc _txtBenhNen = new() { PlaceholderText = "VD: Viêm dạ dày, tăng huyết áp..." };
        private readonly ONhapBoGoc _txtThuocDangDung = new() { PlaceholderText = "VD: Omeprazol 20mg..." };
        private readonly ONhapBoGoc _txtGhiChu = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, PlaceholderText = "Ghi chú thêm về tình trạng sức khỏe..." };

        private readonly TheBoGocPanel _cardKhanCap = new();
        private readonly ONhapBoGoc _txtSdtNguoiThan = new() { PlaceholderText = "VD: 0901 234 567 (Mẹ)" };
        private readonly ONhapBoGoc _txtLienHeKhanCap = new() { PlaceholderText = "VD: 0908 765 432" };
        private readonly ONhapBoGoc _txtDiaChi = new() { PlaceholderText = "VD: 120 Nguyễn Văn Cừ, Q.5, TP.HCM" };

        private readonly Label _lblTrangThai = new();
        private readonly FlatButton _btnLuuHoSo = new();

        // Cot phai: Card Nhac tai kham + Card The QR y te
        private readonly TheBoGocPanel _cardNhacKham = new();
        private readonly FlatButton _btnThemNhac = new();
        private readonly FlatButton _btnXoaTatCaNhac = new();
        private readonly Panel _pnlDsNhac = new();
        private readonly FlatButton _btnXemThemNhac = new();
        private bool _xemTatCaNhac;

        private readonly TheBoGocPanel _cardQr = new();
        private readonly QrPreviewBox _qrPreview = new();
        private readonly OTich _chkQrNhomMau = new() { Checked = true };
        private readonly OTich _chkQrDiUng = new() { Checked = true };
        private readonly OTich _chkQrBenhNen = new() { Checked = true };
        private readonly OTich _chkQrLienHe = new() { Checked = true };
        private readonly FlatButton _btnTaoQr = new();
        private readonly FlatButton _btnLuuAnhQr = new();

        private readonly bool _cuonToiQr;
        private readonly bool _cuonToiNhacNho;
        private bool _daTuCuon;
        private bool _dangBoTri;

        public IButtonControl? NutMacDinh => _btnLuuHoSo;
        public FormField? OBatDau => null;

        public TrangHoSoSucKhoe(FrmVo shell, bool cuonToiQr = false, bool cuonToiNhacNho = false)
        {
            _shell = shell;
            _cuonToiQr = cuonToiQr;
            _cuonToiNhacNho = cuonToiNhacNho;

            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _khung = new KhungChucNangTrai(_shell, MucMenuTrai.HoSoSucKhoe);
            _vungNoiDung = _khung.NoiDung;

            TaoGiaoDien();

            _vungNoiDung.Controls.Add(_cuon);
            Controls.Add(_khung);

            _shell.KhoNhacTaiKham.ThayDoi += OnKhoNhacThayDoi;
            _vungNoiDung.Resize += (_, _) => BoTri();
            _cuon.Resize += (_, _) => BoTri();
            _cuon.CanBoTriLai += () => { if (!IsDisposed) BoTri(); };

            NapHoSoTuShell();
            CapNhatNoiDungQr();
            TaiDanhSachNhac();
            BoTri();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _shell.KhoNhacTaiKham.ThayDoi -= OnKhoNhacThayDoi;
            base.Dispose(disposing);
        }

        private void OnKhoNhacThayDoi()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(OnKhoNhacThayDoi));
                return;
            }
            TaiDanhSachNhac();
            BoTri();
        }

        public IEnumerable<Control> OverlayHienThi() => _khung.OverlayHienThi();

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi)
                _ = TaiHoSoTuServerAsync();

            if (!_daTuCuon && (_cuonToiQr || _cuonToiNhacNho))
            {
                _daTuCuon = true;
                BeginInvoke(() =>
                {
                    if (IsDisposed) return;
                    int yDich = _cuonToiQr ? _cardQr.Top : _cardNhacKham.Top;
                    _cuon.AutoScrollPosition = new Point(0, Math.Max(0, yDich - this.Px(12)));
                    _cuon.DongBoThanhCuon();
                });
            }
        }

        private void TaoGiaoDien()
        {
            _cuon.Dock = DockStyle.Fill;
            _cuon.BackColor = AppTheme.Nen;
            _noiDungCuon.BackColor = AppTheme.Nen;
            _cuon.Controls.Add(_noiDungCuon);

            _lblTieuDe.AutoSize = false;
            _lblTieuDe.UseMnemonic = false;
            _lblTieuDe.Text = "Hồ sơ sức khỏe & Thẻ QR y tế";
            _lblTieuDe.Font = AppTheme.ChuTieuDeMan;
            _lblTieuDe.ForeColor = AppTheme.TieuDeMau;

            _lblMoTa.AutoSize = false;
            _lblMoTa.UseMnemonic = false;
            _lblMoTa.Text = "Thông tin dùng để đối chiếu thuốc tham khảo, điền sẵn khảo sát nhanh và xuất Thẻ QR cấp cứu.";
            _lblMoTa.Font = AppTheme.ChuPhuRo;
            _lblMoTa.ForeColor = AppTheme.ChuPhu;

            _cboGioiTinh.DatDanhSach(new[] { "Chưa chọn", "Nam", "Nữ", "Khác" }, 0);
            _cboNhomMau.DatDanhSach(new[] { "Chưa có dữ liệu", "O+", "O-", "A+", "A-", "B+", "B-", "AB+", "AB-" }, 0);

            _numChieuCao.ValueChanged += (_, _) => CapNhatBmi();
            _numCanNang.ValueChanged += (_, _) => CapNhatBmi();
            _cboNhomMau.SelectedIndexChanged += (_, _) => CapNhatNoiDungQr();
            _txtDiUng.TextChanged += (_, _) => CapNhatNoiDungQr();
            _txtBenhNen.TextChanged += (_, _) => CapNhatNoiDungQr();
            _txtLienHeKhanCap.TextChanged += (_, _) => CapNhatNoiDungQr();

            _lblBmi.AutoSize = false;
            _lblBmi.UseMnemonic = false;
            _lblBmi.Font = AppTheme.ChuNhoDam;
            _lblBmi.ForeColor = AppTheme.Chinh;
            _lblBmi.TextAlign = ContentAlignment.MiddleLeft;
            _lblBmi.Text = "BMI: Chưa có dữ liệu";

            _cardHoSo.BackColor = AppTheme.NenTrang;
            _cardHoSo.BanKinh = 12;
            _cardHoSo.Controls.AddRange(new Control[]
            {
                _txtHoTen, _txtEmail, _txtNgaySinh, _cboGioiTinh,
                _numChieuCao, _numCanNang, _cboNhomMau, _lblBmi,
                _txtDiUng, _txtBenhNen, _txtThuocDangDung, _txtGhiChu
            });

            _cardKhanCap.BackColor = Color.FromArgb(255, 251, 235);
            _cardKhanCap.MauNen = Color.FromArgb(255, 251, 235);
            _cardKhanCap.MauVien = Color.FromArgb(243, 211, 140);
            _cardKhanCap.BanKinh = 12;
            _cardKhanCap.Controls.AddRange(new Control[]
            {
                _txtSdtNguoiThan, _txtLienHeKhanCap, _txtDiaChi
            });

            _lblTrangThai.AutoSize = false;
            _lblTrangThai.UseMnemonic = false;
            _lblTrangThai.Font = AppTheme.ChuNho;
            _lblTrangThai.ForeColor = AppTheme.ChuPhu;
            _lblTrangThai.TextAlign = ContentAlignment.MiddleLeft;

            _btnLuuHoSo.Text = "Lưu hồ sơ";
            _btnLuuHoSo.Kieu = KieuNut.Chinh;
            _btnLuuHoSo.BanKinhBo = 8;
            _btnLuuHoSo.LucideIcon = LucideIconKind.Check;
            _btnLuuHoSo.Font = AppTheme.ChuNut;
            _btnLuuHoSo.Click += async (_, _) => await LuuHoSoAsync();

            _cardNhacKham.BackColor = AppTheme.NenTrang;
            _cardNhacKham.BanKinh = 12;
            _btnThemNhac.Text = "+ Thêm nhắc nhở";
            _btnThemNhac.Kieu = KieuNut.Chinh;
            _btnThemNhac.BanKinhBo = 7;
            _btnThemNhac.Font = AppTheme.ChuNhoDam;
            _btnThemNhac.Click += (_, _) => _ = MoHopThoaiThemNhacAsync();

            _btnXoaTatCaNhac.Text = "Xóa tất cả";
            _btnXoaTatCaNhac.Kieu = KieuNut.Vien;
            _btnXoaTatCaNhac.BanKinhBo = 7;
            _btnXoaTatCaNhac.Font = AppTheme.ChuNhoDam;
            _btnXoaTatCaNhac.MauChuTuyChinh = Color.FromArgb(220, 38, 38);
            _btnXoaTatCaNhac.Visible = false;
            _btnXoaTatCaNhac.Click += async (_, _) =>
            {
                if (HopThoaiThongBao.HoiXacNhan(
                    FindForm(),
                    "Xóa các lịch nhắc tự tạo?",
                    "Tất cả lịch nhắc tái khám do bạn tự tạo sẽ bị xóa khỏi danh sách; các lịch hẹn do bác sĩ đặt sẽ được giữ nguyên.",
                    "Xóa lịch tự tạo",
                    "Hủy",
                    LucideIconKind.Trash2,
                    AppTheme.Loi,
                    Color.FromArgb(254, 226, 226),
                    KieuNut.DoSang))
                {
                    string uName = _shell.TenDangNhapHienTai ?? string.Empty;
                    bool ketNoiServer = !_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture;
                    if (ketNoiServer)
                    {
                        var tuTao = _shell.KhoNhacTaiKham.LayTheoUser(uName)
                            .Where(x => !KhoNhacTaiKham.LaDoBacSiDat(x.NguonTao))
                            .ToList();
                        if (tuTao.Count == 0)
                        {
                            _xemTatCaNhac = false;
                            _shell.KhoNhacTaiKham.XoaTatCaCuaUser(uName);
                            return;
                        }

                        long firstId = tuTao[0].Id;
                        var (ok0, khongHoTro0, msg0) = await _shell.SupportAdminService.HuyLichNhacServerAsync(firstId, uName);
                        if (IsDisposed) return;
                        if (!ok0)
                        {
                            if (khongHoTro0)
                            {
                                HopThoaiThongBao.HienThongTin(FindForm(), "Chức năng đang hoàn thiện",
                                    msg0, LucideIconKind.Info, "Đã hiểu");
                            }
                            else
                            {
                                HopThoaiThongBao.HienCanhBao(FindForm(), "Không xóa được lịch nhắc", msg0);
                            }
                            return;
                        }

                        _xemTatCaNhac = false;
                        var removedIds = _shell.KhoNhacTaiKham.XoaTatCaCuaUser(uName);
                        foreach (long rid in removedIds)
                        {
                            if (rid != firstId)
                                await _shell.SupportAdminService.HuyLichNhacServerAsync(rid, uName);
                        }
                    }
                    else
                    {
                        _xemTatCaNhac = false;
                        _shell.KhoNhacTaiKham.XoaTatCaCuaUser(uName);
                    }
                }
            };

            _pnlDsNhac.BackColor = AppTheme.NenTrang;

            _btnXemThemNhac.Kieu = KieuNut.Chu;
            _btnXemThemNhac.Font = AppTheme.ChuNhoDam;
            _btnXemThemNhac.BackColor = AppTheme.NenTrang;
            _btnXemThemNhac.Visible = false;
            _btnXemThemNhac.Click += (_, _) =>
            {
                _xemTatCaNhac = !_xemTatCaNhac;
                TaiDanhSachNhac();
                BoTri();
            };

            _cardNhacKham.Controls.AddRange(new Control[] { _btnXoaTatCaNhac, _btnThemNhac, _pnlDsNhac, _btnXemThemNhac });

            _cardQr.BackColor = AppTheme.NenTrang;
            _cardQr.BanKinh = 12;
            _chkQrNhomMau.CheckedChanged += (_, _) => CapNhatNoiDungQr();
            _chkQrDiUng.CheckedChanged += (_, _) => CapNhatNoiDungQr();
            _chkQrBenhNen.CheckedChanged += (_, _) => CapNhatNoiDungQr();
            _chkQrLienHe.CheckedChanged += (_, _) => CapNhatNoiDungQr();

            _btnTaoQr.Text = "Tạo QR";
            _btnTaoQr.Kieu = KieuNut.Vien;
            _btnTaoQr.BanKinhBo = 7;
            _btnTaoQr.LucideIcon = LucideIconKind.QrCode;
            _btnTaoQr.Font = AppTheme.ChuNhoDam;
            _btnTaoQr.Click += (_, _) => TaoVaThongBaoQr();

            _btnLuuAnhQr.Text = "Lưu ảnh PNG";
            _btnLuuAnhQr.Kieu = KieuNut.Vien;
            _btnLuuAnhQr.BanKinhBo = 7;
            _btnLuuAnhQr.Font = AppTheme.ChuNhoDam;
            _btnLuuAnhQr.Click += (_, _) => LuuAnhQrPng();

            _cardQr.Controls.AddRange(new Control[]
            {
                _qrPreview, _chkQrNhomMau, _chkQrDiUng, _chkQrBenhNen, _chkQrLienHe,
                _btnTaoQr, _btnLuuAnhQr
            });

            _noiDungCuon.Controls.AddRange(new Control[]
            {
                _lblTieuDe, _lblMoTa, _cardHoSo, _cardKhanCap, _lblTrangThai, _btnLuuHoSo,
                _cardNhacKham, _cardQr
            });

            GanPaintNhanTrongCard();
        }

        private void GanPaintNhanTrongCard()
        {
            _cardHoSo.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int pad = this.Px(18);
                int w = _cardHoSo.Width - pad * 2;
                int half = (w - this.Px(12)) / 2;

                TextRenderer.DrawText(g, "Hồ sơ sức khỏe cơ bản", AppTheme.ChuTieuDeThe,
                    new Rectangle(pad, this.Px(14), w, this.Px(26)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                VeNhanTrenControl(g, "Họ và tên *", _txtHoTen);
                VeNhanTrenControl(g, "Email", _txtEmail);
                VeNhanTrenControl(g, "Ngày sinh", _txtNgaySinh);
                VeNhanTrenControl(g, "Giới tính", _cboGioiTinh);
                VeNhanTrenControl(g, "Chiều cao (cm)", _numChieuCao);
                VeNhanTrenControl(g, "Cân nặng (kg)", _numCanNang);
                VeNhanTrenControl(g, "Nhóm máu", _cboNhomMau);
                VeNhanTrenControl(g, "Tiền sử dị ứng thuốc / thực phẩm", _txtDiUng);
                VeNhanTrenControl(g, "Bệnh nền (nếu có)", _txtBenhNen);
                VeNhanTrenControl(g, "Thuốc đang sử dụng", _txtThuocDangDung);
                VeNhanTrenControl(g, "Ghi chú sức khỏe khác", _txtGhiChu);
                _ = half;
            };

            _cardKhanCap.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int pad = this.Px(18);
                int w = _cardKhanCap.Width - pad * 2;

                TextRenderer.DrawText(g, "Thông tin liên hệ khẩn cấp", AppTheme.ChuTieuDeThe,
                    new Rectangle(pad, this.Px(14), this.Px(240), this.Px(26)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                int wBadge = this.Px(186);
                int hBadge = this.Px(24);
                var rBadge = new RectangleF(_cardKhanCap.Width - pad - wBadge, this.Px(15), wBadge, hBadge);
                using var pB = AppTheme.DuongBoGoc(rBadge, this.Px(6));
                using (var bB = new SolidBrush(Color.FromArgb(254, 243, 199))) g.FillPath(bB, pB);
                using (var penB = new Pen(Color.FromArgb(245, 158, 11), 1f)) g.DrawPath(penB, pB);
                TextRenderer.DrawText(g, "Chỉ quản trị viên xem được", AppTheme.ChuNhoDam,
                    Rectangle.Round(rBadge), AppTheme.CamDam,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                VeNhanTrenControl(g, "SĐT người thân", _txtSdtNguoiThan);
                VeNhanTrenControl(g, "Liên hệ khẩn cấp", _txtLienHeKhanCap);
                VeNhanTrenControl(g, "Địa chỉ hiện tại", _txtDiaChi);
                _ = w;
            };

            _cardNhacKham.Paint += (_, e) =>
            {
                TextRenderer.DrawText(e.Graphics, "Nhắc tái khám", AppTheme.ChuTieuDeThe,
                    new Rectangle(this.Px(18), this.Px(16), this.Px(180), this.Px(26)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };

            _cardQr.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int pad = this.Px(18);

                TextRenderer.DrawText(g, "Thẻ QR y tế", AppTheme.ChuTieuDeThe,
                    new Rectangle(pad, this.Px(14), this.Px(130), this.Px(26)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                int wBadge = this.Px(198);
                int hBadge = this.Px(24);
                var rBadge = new RectangleF(_cardQr.Width - pad - wBadge, this.Px(15), wBadge, hBadge);
                using var pB = AppTheme.DuongBoGoc(rBadge, this.Px(6));
                using (var bB = new SolidBrush(AppTheme.ChipMint)) g.FillPath(bB, pB);
                TextRenderer.DrawText(g, "Không chứa thông tin đăng nhập", AppTheme.ChuNhoDam,
                    Rectangle.Round(rBadge), AppTheme.PhuDam,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, "Chọn mục đưa vào mã QR:", AppTheme.ChuNhoDam,
                    new Rectangle(_chkQrNhomMau.Left, _qrPreview.Top, Math.Max(140, _cardQr.Width - _chkQrNhomMau.Left - pad), this.Px(22)),
                    AppTheme.Chu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
        }

        private void VeNhanTrenControl(Graphics g, string text, Control ctrl)
        {
            TextRenderer.DrawText(g, text, AppTheme.ChuNhoDam,
                new Rectangle(ctrl.Left, ctrl.Top - this.Px(21), Math.Max(120, ctrl.Width), this.Px(20)),
                AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        private void NapHoSoTuShell()
        {
            var hs = _shell.HoSoHienTai;
            string cachedEmail = CauHinhCucBo.DocEmailNguoiDung(_shell.TenDangNhapHienTai);
            string resolvedEmail = !string.IsNullOrWhiteSpace(hs.Email)
                ? hs.Email.Trim()
                : (!string.IsNullOrWhiteSpace(_shell.EmailHienTai) ? _shell.EmailHienTai! : cachedEmail);

            _txtHoTen.Text = string.IsNullOrWhiteSpace(hs.HoTen) ? (_shell.HoTenHienTai ?? string.Empty) : hs.HoTen;
            _txtEmail.Text = resolvedEmail;

            bool daXoa = CauHinhCucBo.DaXoaHoSoSucKhoe(_shell.TenDangNhapHienTai);
            if (daXoa)
            {
                _txtNgaySinh.Text = string.Empty;
                _cboGioiTinh.SelectedIndex = 0;
                _numChieuCao.NumericValue = null;
                _numCanNang.NumericValue = null;
                _cboNhomMau.SelectedIndex = 0;
                _txtDiUng.Text = string.Empty;
                _txtBenhNen.Text = string.Empty;
                _txtThuocDangDung.Text = string.Empty;
                _txtGhiChu.Text = string.Empty;
                _txtSdtNguoiThan.Text = string.Empty;
                _txtLienHeKhanCap.Text = string.Empty;
                _txtDiaChi.Text = string.Empty;
            }
            else
            {
                _txtNgaySinh.Text = hs.NamSinh.HasValue ? $"01/01/{hs.NamSinh.Value}" : string.Empty;
                _cboGioiTinh.SelectedIndex = ChuyenGioiTinhSangIndex(hs.GioiTinh);
                _numChieuCao.NumericValue = hs.ChieuCaoCm;
                _numCanNang.NumericValue = hs.CanNangKg;
                DatNhomMau(hs.NhomMau);
                _txtDiUng.Text = hs.DiUngThuoc;
                _txtBenhNen.Text = hs.BenhNen;
                _txtThuocDangDung.Text = hs.ThuocDangDung;
                _txtLienHeKhanCap.Text = hs.LienHeKhanCap;

                var kc = KhoHoSoKhanCapUser.LayHoSo(_shell.TenDangNhapHienTai);
                if (kc != null)
                {
                    if (!string.IsNullOrWhiteSpace(kc.SoDienThoaiNguoiThan))
                        _txtSdtNguoiThan.Text = kc.SoDienThoaiNguoiThan;
                    if (!string.IsNullOrWhiteSpace(kc.LienHeKhanCap) && string.IsNullOrWhiteSpace(_txtLienHeKhanCap.Text))
                        _txtLienHeKhanCap.Text = kc.LienHeKhanCap;
                    if (!string.IsNullOrWhiteSpace(kc.DiaChiHienTai))
                        _txtDiaChi.Text = kc.DiaChiHienTai;
                }

                if (ThanhThongBaoHeThong.CheDoDuLieuMauDemo || _shell.CheDoCapture)
                {
                    if (string.IsNullOrWhiteSpace(_txtEmail.Text))
                    {
                        string u = string.IsNullOrWhiteSpace(_shell.TenDangNhapHienTai)
                            ? "nguyenvana"
                            : _shell.TenDangNhapHienTai!.Trim().ToLowerInvariant();
                        _txtEmail.Text = $"{u}@gmail.com";
                    }
                    if (string.IsNullOrWhiteSpace(_txtNgaySinh.Text)) _txtNgaySinh.Text = "12/05/1998";
                    if (string.IsNullOrWhiteSpace(_txtSdtNguoiThan.Text)) _txtSdtNguoiThan.Text = "0901 234 567 (Mẹ)";
                    if (string.IsNullOrWhiteSpace(_txtDiaChi.Text)) _txtDiaChi.Text = "120 Nguyễn Văn Cừ, Q.5, TP.HCM";
                    if (string.IsNullOrWhiteSpace(_txtGhiChu.Text)) _txtGhiChu.Text = "Khám định kỳ 6 tháng/lần.";
                }
            }

            CapNhatBmi();
        }

        private async Task TaiHoSoTuServerAsync()
        {
            _lblTrangThai.Text = "Đang tải hồ sơ từ máy chủ...";
            var kq = await _shell.ProfileHistoryService.LayHoSoAsync();
            if (IsDisposed) return;

            if (kq.ThanhCong && kq.DuLieu != null)
            {
                var p = kq.DuLieu;
                if (!string.IsNullOrWhiteSpace(p.Email))
                {
                    _shell.EmailHienTai = p.Email.Trim();
                    CauHinhCucBo.LuuEmailNguoiDung(_shell.TenDangNhapHienTai, _shell.EmailHienTai);
                }

                _txtHoTen.Text = p.HoTen;
                _txtEmail.Text = p.Email ?? _shell.EmailHienTai ?? string.Empty;

                if (CauHinhCucBo.DaXoaHoSoSucKhoe(_shell.TenDangNhapHienTai))
                {
                    _txtNgaySinh.Text = string.Empty;
                    _cboGioiTinh.SelectedIndex = 0;
                    _numChieuCao.NumericValue = null;
                    _numCanNang.NumericValue = null;
                    _cboNhomMau.SelectedIndex = 0;
                    _txtDiUng.Text = string.Empty;
                    _txtBenhNen.Text = string.Empty;
                    _txtThuocDangDung.Text = string.Empty;
                    _txtGhiChu.Text = string.Empty;
                    _txtSdtNguoiThan.Text = string.Empty;
                    _txtLienHeKhanCap.Text = string.Empty;
                    _txtDiaChi.Text = string.Empty;

                    _shell.HoSoHienTai = HoSoSucKhoeTomTat.TaoTrong(p.HoTen, _txtEmail.Text.Trim());
                    CapNhatBmi();
                    CapNhatNoiDungQr();
                    _lblTrangThai.Text = "Dữ liệu y tế đã được đặt lại trống (giữ nguyên tài khoản, họ tên & email).";

                    bool conDuLieu =
                        p.NgaySinh.HasValue ||
                        !string.IsNullOrWhiteSpace(p.GioiTinh) ||
                        p.ChieuCaoCm.HasValue ||
                        p.CanNangKg.HasValue ||
                        !string.IsNullOrWhiteSpace(p.NhomMau) ||
                        !string.IsNullOrWhiteSpace(p.DiUng) ||
                        !string.IsNullOrWhiteSpace(p.BenhNen) ||
                        !string.IsNullOrWhiteSpace(p.ThuocDangDung) ||
                        !string.IsNullOrWhiteSpace(p.GhiChu) ||
                        !string.IsNullOrWhiteSpace(p.LienHeKhanCap);
                    if (conDuLieu)
                    {
                        _ = _shell.ProfileHistoryService.CapNhatHoSoAsync(new UpdateProfilePayload(
                            p.HoTen,
                            string.IsNullOrWhiteSpace(_txtEmail.Text) ? null : _txtEmail.Text.Trim(),
                            null, null, null, null, null, null, null, null, null, null));
                    }
                    return;
                }

                _txtNgaySinh.Text = p.NgaySinh.HasValue ? p.NgaySinh.Value.ToString("dd/MM/yyyy") : string.Empty;
                _cboGioiTinh.SelectedIndex = ChuyenGioiTinhSangIndex(p.GioiTinh);
                _numChieuCao.NumericValue = p.ChieuCaoCm;
                _numCanNang.NumericValue = p.CanNangKg;
                DatNhomMau(p.NhomMau);
                _txtDiUng.Text = p.DiUng ?? string.Empty;
                _txtBenhNen.Text = p.BenhNen ?? string.Empty;
                _txtThuocDangDung.Text = p.ThuocDangDung ?? string.Empty;
                _txtLienHeKhanCap.Text = p.LienHeKhanCap ?? string.Empty;
                PhanTachGhiChu(p.GhiChu);

                DongBoSangShell();
                CapNhatBmi();
                CapNhatNoiDungQr();
                _lblTrangThai.Text = p.NgayCapNhat.HasValue
                    ? $"Cập nhật gần nhất: {p.NgayCapNhat.Value.ToLocalTime():dd/MM/yyyy HH:mm}"
                    : "Đã tải hồ sơ từ máy chủ.";
            }
            else
            {
                _lblTrangThai.Text = kq.ThongBao;
            }
        }

        private async Task LuuHoSoAsync()
        {
            string hoTen = _txtHoTen.Text.Trim();
            if (string.IsNullOrWhiteSpace(hoTen))
            {
                HopThoaiThongBao.HienCanhBao(FindForm(), "Thiếu thông tin", "Họ và tên không được để trống.");
                _txtHoTen.Focus();
                return;
            }

            DateTime? ngaySinh = null;
            string nsRaw = _txtNgaySinh.Text.Trim();
            if (!string.IsNullOrEmpty(nsRaw))
            {
                if (!DateTime.TryParseExact(nsRaw, new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" },
                    System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime parsed))
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Ngày sinh chưa đúng", "Vui lòng nhập ngày sinh theo định dạng dd/MM/yyyy (VD: 12/05/1998) hoặc để trống.");
                    _txtNgaySinh.Focus();
                    return;
                }
                ngaySinh = parsed;
            }

            string? gioiTinhServer = _cboGioiTinh.SelectedIndex switch
            {
                1 => "Nam",
                2 => "Nu",
                3 => "Khac",
                _ => null
            };
            string? nhomMau = _cboNhomMau.SelectedIndex <= 0 ? null : _cboNhomMau.SelectedText;
            string? ghiChuGop = GopGhiChuVaLienHe();

            _btnLuuHoSo.DangXuLy = true;
            _btnLuuHoSo.Enabled = false;
            try
            {
                if (!_shell.CheDoCapture)
                {
                    var payload = new UpdateProfilePayload(
                        hoTen,
                        string.IsNullOrWhiteSpace(_txtEmail.Text) ? null : _txtEmail.Text.Trim(),
                        ngaySinh,
                        gioiTinhServer,
                        _numChieuCao.NumericValue,
                        _numCanNang.NumericValue,
                        string.IsNullOrWhiteSpace(_txtDiUng.Text) ? null : _txtDiUng.Text.Trim(),
                        string.IsNullOrWhiteSpace(_txtBenhNen.Text) ? null : _txtBenhNen.Text.Trim(),
                        ghiChuGop,
                        nhomMau,
                        string.IsNullOrWhiteSpace(_txtThuocDangDung.Text) ? null : _txtThuocDangDung.Text.Trim(),
                        string.IsNullOrWhiteSpace(_txtLienHeKhanCap.Text) ? null : _txtLienHeKhanCap.Text.Trim());

                    var kq = await _shell.ProfileHistoryService.CapNhatHoSoAsync(payload);
                    if (IsDisposed) return;

                    if (!kq.ThanhCong)
                    {
                        HopThoaiThongBao.HienCanhBao(FindForm(), "Chưa lưu được hồ sơ", kq.ThongBao);
                        return;
                    }
                    _lblTrangThai.Text = "Đã lưu hồ sơ đồng bộ lên máy chủ.";
                }
                else
                {
                    _lblTrangThai.Text = "Đã lưu thay đổi hồ sơ trên phiên hiện tại.";
                }

                DongBoSangShell();
                CapNhatNoiDungQr();
                HopThoaiThongBao.HienThanhCong(FindForm(), "Đã lưu hồ sơ sức khỏe",
                    "Hồ sơ sức khỏe và dữ liệu đối chiếu thuốc / Thẻ QR y tế đã được cập nhật.", "Đã hiểu");
            }
            finally
            {
                if (!IsDisposed)
                {
                    _btnLuuHoSo.DangXuLy = false;
                    _btnLuuHoSo.Enabled = true;
                }
            }
        }

        private void DongBoSangShell()
        {
            CauHinhCucBo.DatDaXoaHoSoSucKhoe(_shell.TenDangNhapHienTai, false);
            _shell.HoSoHienTai.HoTen = _txtHoTen.Text.Trim();
            string emailTrim = _txtEmail.Text.Trim();
            _shell.HoSoHienTai.Email = emailTrim;
            if (!string.IsNullOrWhiteSpace(emailTrim))
            {
                _shell.EmailHienTai = emailTrim;
                CauHinhCucBo.LuuEmailNguoiDung(_shell.TenDangNhapHienTai, emailTrim);
            }
            _shell.HoSoHienTai.GioiTinh = _cboGioiTinh.SelectedIndex <= 0 ? string.Empty : _cboGioiTinh.SelectedText;
            if (DateTime.TryParseExact(_txtNgaySinh.Text.Trim(), new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" },
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime ns))
            {
                _shell.HoSoHienTai.NamSinh = ns.Year;
            }
            else
            {
                _shell.HoSoHienTai.NamSinh = null;
            }
            _shell.HoSoHienTai.ChieuCaoCm = _numChieuCao.NumericValue;
            _shell.HoSoHienTai.CanNangKg = _numCanNang.NumericValue;
            _shell.HoSoHienTai.NhomMau = _cboNhomMau.SelectedIndex <= 0 ? string.Empty : _cboNhomMau.SelectedText;
            _shell.HoSoHienTai.DiUngThuoc = _txtDiUng.Text.Trim();
            _shell.HoSoHienTai.BenhNen = _txtBenhNen.Text.Trim();
            _shell.HoSoHienTai.ThuocDangDung = _txtThuocDangDung.Text.Trim();
            _shell.HoSoHienTai.LienHeKhanCap = _txtLienHeKhanCap.Text.Trim();
            _shell.HoSoHienTai.NguonTuServer = TcpClientHelper.Shared.DangNoi;

            if (!string.IsNullOrWhiteSpace(_shell.TenDangNhapHienTai))
            {
                KhoHoSoKhanCapUser.LuuHoSo(new HoSoKhanCapUserItem(
                    _shell.TenDangNhapHienTai!,
                    _shell.HoSoHienTai.HoTen,
                    _shell.HoSoHienTai.NhomMau,
                    _shell.HoSoHienTai.DiUngThuoc,
                    _shell.HoSoHienTai.BenhNen,
                    _shell.HoSoHienTai.ThuocDangDung,
                    _txtSdtNguoiThan.Text.Trim(),
                    _shell.HoSoHienTai.LienHeKhanCap,
                    _txtDiaChi.Text.Trim(),
                    DateTime.Now));
            }
            _shell.DongBoNhacHoSoSauKhiLuu();
        }

        private string? GopGhiChuVaLienHe()
        {
            var lines = new List<string>();
            if (!string.IsNullOrWhiteSpace(_txtGhiChu.Text))
                lines.Add(_txtGhiChu.Text.Trim());
            if (_cboNhomMau.SelectedIndex > 0 && !string.IsNullOrWhiteSpace(_cboNhomMau.SelectedText))
                lines.Add($"Nhóm máu: {_cboNhomMau.SelectedText.Trim()}");
            if (!string.IsNullOrWhiteSpace(_txtThuocDangDung.Text))
                lines.Add($"Thuốc đang dùng: {_txtThuocDangDung.Text.Trim()}");
            if (!string.IsNullOrWhiteSpace(_txtSdtNguoiThan.Text))
                lines.Add($"SĐT người thân: {_txtSdtNguoiThan.Text.Trim()}");
            if (!string.IsNullOrWhiteSpace(_txtLienHeKhanCap.Text))
                lines.Add($"Liên hệ khẩn cấp: {_txtLienHeKhanCap.Text.Trim()}");
            if (!string.IsNullOrWhiteSpace(_txtDiaChi.Text))
                lines.Add($"Địa chỉ hiện tại: {_txtDiaChi.Text.Trim()}");
            return lines.Count == 0 ? null : string.Join("\n", lines);
        }

        private void PhanTachGhiChu(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                _txtGhiChu.Text = string.Empty;
                return;
            }
            var thuong = new List<string>();
            foreach (string line in raw.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries))
            {
                string s = line.Trim();
                if (s.StartsWith("Nhóm máu:", StringComparison.OrdinalIgnoreCase))
                {
                    if (_cboNhomMau.SelectedIndex <= 0)
                        DatNhomMau(s["Nhóm máu:".Length..].Trim());
                }
                else if (s.StartsWith("Thuốc đang dùng:", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(_txtThuocDangDung.Text))
                        _txtThuocDangDung.Text = s["Thuốc đang dùng:".Length..].Trim();
                }
                else if (s.StartsWith("SĐT người thân:", StringComparison.OrdinalIgnoreCase))
                {
                    _txtSdtNguoiThan.Text = s["SĐT người thân:".Length..].Trim();
                }
                else if (s.StartsWith("Liên hệ khẩn cấp:", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(_txtLienHeKhanCap.Text))
                        _txtLienHeKhanCap.Text = s["Liên hệ khẩn cấp:".Length..].Trim();
                }
                else if (s.StartsWith("Địa chỉ hiện tại:", StringComparison.OrdinalIgnoreCase))
                {
                    _txtDiaChi.Text = s["Địa chỉ hiện tại:".Length..].Trim();
                }
                else
                {
                    thuong.Add(s);
                }
            }
            _txtGhiChu.Text = string.Join(Environment.NewLine, thuong);
        }

        private static int ChuyenGioiTinhSangIndex(string? g)
        {
            if (string.IsNullOrWhiteSpace(g)) return 0;
            if (g.Equals("Nam", StringComparison.OrdinalIgnoreCase)) return 1;
            if (g.Equals("Nu", StringComparison.OrdinalIgnoreCase) || g.Equals("Nữ", StringComparison.OrdinalIgnoreCase)) return 2;
            if (g.Equals("Khac", StringComparison.OrdinalIgnoreCase) || g.Equals("Khác", StringComparison.OrdinalIgnoreCase)) return 3;
            return 0;
        }

        private void DatNhomMau(string? nhomMau)
        {
            if (string.IsNullOrWhiteSpace(nhomMau))
            {
                _cboNhomMau.SelectedIndex = 0;
                return;
            }
            for (int i = 0; i < _cboNhomMau.Items.Count; i++)
            {
                _cboNhomMau.SelectedIndex = i;
                if (string.Equals(_cboNhomMau.SelectedText, nhomMau.Trim(), StringComparison.OrdinalIgnoreCase))
                    return;
            }
            _cboNhomMau.SelectedIndex = 0;
        }

        private void CapNhatBmi()
        {
            if (_numChieuCao.NumericValue is decimal h && _numCanNang.NumericValue is decimal w && h > 0 && w > 0)
            {
                decimal hm = h / 100m;
                decimal bmi = w / (hm * hm);
                string muc = bmi < 18.5m ? "Gầy" : bmi < 25m ? "Bình thường" : bmi < 30m ? "Thừa cân" : "Béo phì";
                _lblBmi.Text = $"BMI: {bmi:0.0} ({muc})";
                _lblBmi.ForeColor = muc == "Bình thường" ? AppTheme.PhuDam : AppTheme.CamDam;
            }
            else
            {
                _lblBmi.Text = "BMI: Chưa có dữ liệu";
                _lblBmi.ForeColor = AppTheme.ChuPhu;
            }
        }

        private static string ChuanHoaQrText(string? value) =>
            string.IsNullOrWhiteSpace(value) ? "Chưa có dữ liệu" : value.Trim();

        private void CapNhatNoiDungQr()
        {
            string nhomMau = _cboNhomMau.SelectedIndex <= 0 ? "Chưa có dữ liệu" : _cboNhomMau.SelectedText;
            string diUng = ChuanHoaQrText(_txtDiUng.Text);
            string benhNen = ChuanHoaQrText(_txtBenhNen.Text);
            string lienHe = ChuanHoaQrText(_txtLienHeKhanCap.Text);

            _chkQrNhomMau.Text = $"Nhóm máu ({nhomMau})";
            _chkQrDiUng.Text = $"Dị ứng thuốc ({diUng})";
            _chkQrBenhNen.Text = $"Bệnh nền ({benhNen})";
            _chkQrLienHe.Text = $"Liên hệ khẩn cấp ({lienHe})";

            var sb = new StringBuilder();
            sb.AppendLine("THE QR Y TE KHAN CAP");
            if (_chkQrNhomMau.Checked) sb.AppendLine($"Nhom mau: {nhomMau}");
            if (_chkQrDiUng.Checked) sb.AppendLine($"Di ung thuoc: {diUng}");
            if (_chkQrBenhNen.Checked) sb.AppendLine($"Benh nen: {benhNen}");
            if (_chkQrLienHe.Checked) sb.AppendLine($"Lien he khan cap: {lienHe}");
            if (!_chkQrNhomMau.Checked && !_chkQrDiUng.Checked && !_chkQrBenhNen.Checked && !_chkQrLienHe.Checked)
                sb.AppendLine("Chua chon muc hien thi");

            _qrPreview.CapNhatNoiDung(sb.ToString().Trim());
        }

        private void TaoVaThongBaoQr()
        {
            CapNhatNoiDungQr();
            if (!_chkQrNhomMau.Checked && !_chkQrDiUng.Checked && !_chkQrBenhNen.Checked && !_chkQrLienHe.Checked)
            {
                HopThoaiThongBao.HienCanhBao(
                    FindForm(),
                    "Chưa chọn thông tin tạo QR",
                    "Vui lòng tích chọn ít nhất một mục để đưa vào mã QR y tế.");
                return;
            }

            HopThoaiThongBao.HienThanhCong(
                FindForm(),
                "Đã tạo Thẻ QR y tế",
                "Mã QR y tế khẩn cấp đã được cập nhật theo các thông tin bạn đã chọn (không chứa thông tin đăng nhập).\nBạn có thể quét trực tiếp hoặc bấm \"Lưu ảnh PNG\" để tải về máy.",
                "Đã hiểu");
        }

        private void LuuAnhQrPng()
        {
            using var sfd = new SaveFileDialog
            {
                Title = "Lưu ảnh Thẻ QR y tế",
                Filter = "Ảnh PNG (*.png)|*.png",
                FileName = $"The_QR_YTe_{DateTime.Now:yyyyMMdd_HHmm}.png"
            };
            if (sfd.ShowDialog(FindForm()) != DialogResult.OK) return;

            try
            {
                using Bitmap bmp = _qrPreview.XuatAnhPng(8);
                bmp.Save(sfd.FileName, ImageFormat.Png);
                HopThoaiThongBao.HienThanhCong(FindForm(), "Đã lưu ảnh Thẻ QR y tế",
                    $"Ảnh mã QR chuẩn đã được lưu tại:\n{sfd.FileName}", "Đã hiểu");
            }
            catch (Exception ex)
            {
                HopThoaiThongBao.HienCanhBao(FindForm(), "Không thể lưu ảnh QR", ex.Message);
            }
        }

        private void TaiDanhSachNhac()
        {
            foreach (Control old in _pnlDsNhac.Controls) old.Dispose();
            _pnlDsNhac.Controls.Clear();

            var ds = _shell.KhoNhacTaiKham.LayTheoUser(_shell.TenDangNhapHienTai);
            _btnXoaTatCaNhac.Visible = ds.Count > 0;
            if (ds.Count <= 3) _xemTatCaNhac = false;
            _btnXemThemNhac.Visible = ds.Count > 3;
            if (ds.Count > 3)
            {
                _btnXemThemNhac.Text = _xemTatCaNhac
                    ? "Thu gọn về 3 lịch gần nhất ↑"
                    : $"Xem thêm ({ds.Count - 3} lịch) →";
            }

            if (ds.Count == 0)
            {
                var empty = new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Text = "Chưa có lịch nhắc tái khám nào. Bấm \"+ Thêm nhắc nhở\" để tạo lịch hẹn.",
                    Font = AppTheme.ChuNho,
                    ForeColor = AppTheme.ChuPhu,
                    BackColor = AppTheme.NenTrang,
                    TextAlign = ContentAlignment.MiddleLeft
                };
                _pnlDsNhac.Controls.Add(empty);
                return;
            }

            var dsHien = _xemTatCaNhac ? ds : ds.Take(3).ToList();
            for (int i = 0; i < dsHien.Count; i++)
            {
                var cur = dsHien[i];
                bool laMoiNhat = i == 0;
                var row = new DongNhacTaiKham(
                    cur,
                    laMoiNhat,
                    onDaKham: async () =>
                    {
                        bool ketNoiServer = !_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture;
                        if (ketNoiServer)
                        {
                            var (ok, khongHoTro, msg) = await _shell.SupportAdminService.DanhDauDaKhamServerAsync(cur.Id, cur.UserTenDangNhap);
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
                        _shell.KhoNhacTaiKham.DanhDauDaKham(cur.Id);
                        _shell.KhoThongBaoCaNhan.DanhDauDaDocTheoReminder(cur.Id);
                    },
                    onDoiGio: async () =>
                    {
                        using var dlg = new HopThoaiThemNhacTaiKham(cur);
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
                            _shell.KiemTraNhacTaiKhamDenHan();
                        }
                    },
                    onToggleTatNhac: () =>
                    {
                        _shell.KhoNhacTaiKham.DatTatNhac(cur.Id, !cur.TatNhac);
                    },
                    onXoa: async () =>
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
                                    HopThoaiThongBao.HienCanhBao(FindForm(), "Không xóa được lịch hẹn", msg);
                                }
                                return;
                            }
                        }
                        _shell.KhoNhacTaiKham.Xoa(cur.Id);
                    });
                _pnlDsNhac.Controls.Add(row);
            }
        }

        private async Task MoHopThoaiThemNhacAsync()
        {
            using var dlg = new HopThoaiThemNhacTaiKham();
            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            {
                string username = _shell.TenDangNhapHienTai ?? string.Empty;
                string hoTen = string.IsNullOrWhiteSpace(_shell.HoTenHienTai) ? username : _shell.HoTenHienTai!;
                bool ketNoiServer = !_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture;
                LichNhacTaiKhamItem? svCreated = null;
                if (ketNoiServer)
                {
                    var (ok, khongHoTro, msg, svRes) = await _shell.SupportAdminService.TaoLichNhacServerAsync(
                        username,
                        hoTen,
                        username,
                        dlg.ThoiGianChon,
                        dlg.TieuDeChon,
                        dlg.DiaDiemChon,
                        "TuTao",
                        string.Empty);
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
                            HopThoaiThongBao.HienCanhBao(FindForm(), "Không tạo được lịch nhắc", msg);
                        }
                        return;
                    }
                    svCreated = svRes;
                }
                var created = _shell.KhoNhacTaiKham.ThemChoUser(
                    username,
                    hoTen,
                    username,
                    dlg.ThoiGianChon,
                    dlg.TieuDeChon,
                    dlg.DiaDiemChon,
                    "TuTao",
                    string.Empty,
                    fixedId: svCreated?.Id);
                _shell.KhoThongBaoCaNhan.Them(
                    username,
                    LoaiThongBaoCaNhan.LichNhacMoi,
                    $"Đã đặt lịch nhắc: {created.TieuDe}",
                    $"Thời gian hẹn: {created.ThoiGian:dd/MM/yyyy HH:mm}\nĐịa điểm: {(string.IsNullOrWhiteSpace(created.DiaDiem) ? "Theo kế hoạch cá nhân" : created.DiaDiem)}",
                    thoiGian: DateTime.Now,
                    reminderId: created.Id);
                if (CauHinhCucBo.DocTuyChonThongBao(username).NhacTaiKham)
                    TrinhPhatAmThanh.PhatThongBao(_shell.CheDoCapture);
                _shell.KiemTraNhacTaiKhamDenHan();
            }
        }

        private void BoTri()
        {
            if (IsDisposed || _dangBoTri || _vungNoiDung.Width < 120) return;
            _dangBoTri = true;
            try
            {
                int wAvail = Math.Max(this.Px(640), _cuon.ClientSize.Width);
                int padX = this.Px(22);
                int wNoiDung = Math.Clamp(wAvail - padX * 2, this.Px(600), this.Px(1060));
                int xNoiDung = Math.Max(padX, (wAvail - wNoiDung) / 2);

                int y = this.Px(14);
                _lblTieuDe.Bounds = new Rectangle(0, y, wNoiDung, this.Px(34));
                y = _lblTieuDe.Bottom + this.Px(2);
                _lblMoTa.Bounds = new Rectangle(0, y, wNoiDung, this.Px(22));
                y = _lblMoTa.Bottom + this.Px(14);

                int gapCol = this.Px(16);
                int wTrai = (int)(wNoiDung * 0.56);
                int wPhai = wNoiDung - wTrai - gapCol;
                int xPhai = wTrai + gapCol;

                // ---- Cot trai: Card Ho so co ban ----
                int pad = this.Px(18);
                int wIn = wTrai - pad * 2;
                int half = (wIn - this.Px(12)) / 2;
                int xHalf2 = pad + half + this.Px(12);
                int hInp = this.Px(38);
                int yCard = this.Px(70);

                _txtHoTen.Bounds = new Rectangle(pad, yCard, half, hInp);
                _txtEmail.Bounds = new Rectangle(xHalf2, yCard, wIn - half - this.Px(12), hInp);
                yCard = _txtHoTen.Bottom + this.Px(30);

                _txtNgaySinh.Bounds = new Rectangle(pad, yCard, half, hInp);
                _cboGioiTinh.Bounds = new Rectangle(xHalf2, yCard, wIn - half - this.Px(12), hInp);
                yCard = _txtNgaySinh.Bottom + this.Px(30);

                int third = (wIn - this.Px(20)) / 3;
                _numChieuCao.Bounds = new Rectangle(pad, yCard, third, hInp);
                _numCanNang.Bounds = new Rectangle(pad + third + this.Px(10), yCard, third, hInp);
                _cboNhomMau.Bounds = new Rectangle(pad + (third + this.Px(10)) * 2, yCard, wIn - (third + this.Px(10)) * 2, hInp);
                yCard = _numChieuCao.Bottom + this.Px(4);

                _lblBmi.Bounds = new Rectangle(pad, yCard, wIn, this.Px(22));
                yCard = _lblBmi.Bottom + this.Px(24);

                _txtDiUng.Bounds = new Rectangle(pad, yCard, wIn, hInp);
                yCard = _txtDiUng.Bottom + this.Px(30);

                _txtBenhNen.Bounds = new Rectangle(pad, yCard, wIn, hInp);
                yCard = _txtBenhNen.Bottom + this.Px(30);

                _txtThuocDangDung.Bounds = new Rectangle(pad, yCard, wIn, hInp);
                yCard = _txtThuocDangDung.Bottom + this.Px(30);

                _txtGhiChu.Bounds = new Rectangle(pad, yCard, wIn, this.Px(68));
                _cardHoSo.Bounds = new Rectangle(0, y, wTrai, _txtGhiChu.Bottom + this.Px(18));

                // ---- Cot trai: Card Lien he khan cap ----
                int yKc = this.Px(70);
                _txtSdtNguoiThan.Bounds = new Rectangle(pad, yKc, wIn, hInp);
                yKc = _txtSdtNguoiThan.Bottom + this.Px(30);
                _txtLienHeKhanCap.Bounds = new Rectangle(pad, yKc, wIn, hInp);
                yKc = _txtLienHeKhanCap.Bottom + this.Px(30);
                _txtDiaChi.Bounds = new Rectangle(pad, yKc, wIn, hInp);
                _cardKhanCap.Bounds = new Rectangle(0, _cardHoSo.Bottom + this.Px(14), wTrai, _txtDiaChi.Bottom + this.Px(18));

                int yNutLuu = _cardKhanCap.Bottom + this.Px(12);
                int wBtnLuu = this.Px(148);
                _btnLuuHoSo.Bounds = new Rectangle(wTrai - wBtnLuu, yNutLuu, wBtnLuu, this.Px(40));
                _lblTrangThai.Bounds = new Rectangle(0, yNutLuu, Math.Max(120, wTrai - wBtnLuu - this.Px(10)), this.Px(40));

                // ---- Cot phai: Card Nhac tai kham ----
                int padR = this.Px(18);
                int wInR = wPhai - padR * 2;
                int yDsNhacTop = this.Px(54);
                if (wPhai < this.Px(440) && _btnXoaTatCaNhac.Visible)
                {
                    _btnThemNhac.Bounds = new Rectangle(wPhai - padR - this.Px(134), this.Px(44), this.Px(134), this.Px(32));
                    _btnXoaTatCaNhac.Bounds = new Rectangle(_btnThemNhac.Left - this.Px(6) - this.Px(84), this.Px(44), this.Px(84), this.Px(32));
                    yDsNhacTop = this.Px(84);
                }
                else
                {
                    _btnThemNhac.Bounds = new Rectangle(wPhai - padR - this.Px(134), this.Px(12), this.Px(134), this.Px(32));
                    _btnXoaTatCaNhac.Bounds = new Rectangle(_btnThemNhac.Left - this.Px(6) - this.Px(84), this.Px(12), this.Px(84), this.Px(32));
                }

                int yNhac = 0;
                foreach (Control c in _pnlDsNhac.Controls)
                {
                    int hRow = c is Label ? this.Px(44) : this.Px(82);
                    c.Bounds = new Rectangle(0, yNhac, wInR, hRow);
                    yNhac += hRow + this.Px(6);
                }
                int hDsNhac = Math.Max(this.Px(54), yNhac);
                _pnlDsNhac.Bounds = new Rectangle(padR, yDsNhacTop, wInR, hDsNhac);
                int yBottomNhac = _pnlDsNhac.Bottom;
                if (_btnXemThemNhac.Visible)
                {
                    _btnXemThemNhac.Bounds = new Rectangle(padR, _pnlDsNhac.Bottom + this.Px(2), wInR, this.Px(28));
                    yBottomNhac = _btnXemThemNhac.Bottom;
                }
                _cardNhacKham.Bounds = new Rectangle(xPhai, y, wPhai, yBottomNhac + this.Px(14));

                // ---- Cot phai: Card The QR y te (60/40 ben trong) ----
                int yQrTop = this.Px(54);
                int szQr = Math.Clamp((int)(wInR * 0.34), this.Px(116), this.Px(150));
                _qrPreview.Bounds = new Rectangle(padR, yQrTop, szQr, szQr);

                int xChk = _qrPreview.Right + this.Px(12);
                int wChk = Math.Max(130, wPhai - padR - xChk);
                int yChk = yQrTop + this.Px(26);
                int hChk = this.Px(26);
                _chkQrNhomMau.Bounds = new Rectangle(xChk, yChk, wChk, hChk);
                _chkQrDiUng.Bounds = new Rectangle(xChk, _chkQrNhomMau.Bottom + this.Px(4), wChk, hChk);
                _chkQrBenhNen.Bounds = new Rectangle(xChk, _chkQrDiUng.Bottom + this.Px(4), wChk, hChk);
                _chkQrLienHe.Bounds = new Rectangle(xChk, _chkQrBenhNen.Bottom + this.Px(4), wChk, hChk);

                int yBtnQr = Math.Max(_qrPreview.Bottom, _chkQrLienHe.Bottom) + this.Px(16);
                int wBtnQr1 = this.Px(116);
                int wBtnQr2 = this.Px(132);
                _btnTaoQr.Bounds = new Rectangle(padR, yBtnQr, wBtnQr1, this.Px(36));
                _btnLuuAnhQr.Bounds = new Rectangle(_btnTaoQr.Right + this.Px(8), yBtnQr, wBtnQr2, this.Px(36));

                _cardQr.Bounds = new Rectangle(xPhai, _cardNhacKham.Bottom + this.Px(14), wPhai, _btnTaoQr.Bottom + this.Px(18));

                int hTong = Math.Max(_btnLuuHoSo.Bottom, _cardQr.Bottom) + this.Px(24);
                _cuon.CapNhatKhungCuon(_noiDungCuon, xNoiDung, wNoiDung, hTong);
            }
            finally
            {
                _dangBoTri = false;
            }
        }

        private sealed class QrPreviewBox : Control
        {
            private bool[,] _matrix = QrCodeChuan.TaoMaTran("THE QR Y TE KHAN CAP");
            private string _lastText = "THE QR Y TE KHAN CAP";
            private Bitmap? _cachedBmp;

            public QrPreviewBox()
            {
                BackColor = Color.White;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                _cachedBmp = XuatAnhPng(6);
            }

            public void CapNhatNoiDung(string text)
            {
                if (string.Equals(_lastText, text, StringComparison.Ordinal)) return;
                _lastText = text;
                _matrix = QrCodeChuan.TaoMaTran(text);
                _cachedBmp?.Dispose();
                _cachedBmp = XuatAnhPng(6);
                Invalidate();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _cachedBmp?.Dispose();
                    _cachedBmp = null;
                }
                base.Dispose(disposing);
            }

            public Bitmap XuatAnhPng(int pxPerModule = 8)
            {
                int n = _matrix.GetLength(0);
                int quiet = 4;
                int size = (n + quiet * 2) * pxPerModule;
                var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
                using var g = Graphics.FromImage(bmp);
                g.Clear(Color.White);
                using var b = new SolidBrush(Color.FromArgb(15, 23, 42));
                for (int r = 0; r < n; r++)
                {
                    for (int c = 0; c < n; c++)
                    {
                        if (_matrix[r, c])
                            g.FillRectangle(b, (c + quiet) * pxPerModule, (r + quiet) * pxPerModule, pxPerModule, pxPerModule);
                    }
                }
                return bmp;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                var rOuter = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);
                using (var p = AppTheme.DuongBoGoc(rOuter, this.Px(10)))
                {
                    using (var b = new SolidBrush(Color.White)) g.FillPath(b, p);
                    using (var pen = new Pen(AppTheme.Vien, 1.2f)) g.DrawPath(pen, p);
                }

                int pad = this.Px(6);
                int avail = Math.Max(20, Math.Min(Width, Height) - pad * 2);
                int ox = (Width - avail) / 2;
                int oy = (Height - avail) / 2;

                if (_cachedBmp != null)
                {
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(_cachedBmp, new Rectangle(ox, oy, avail, avail));
                }
            }
        }

        private sealed class DongNhacTaiKham : Panel, HealthClient.UI.INenChoCon
        {
            private readonly LichNhacTaiKhamItem _item;
            private readonly bool _laMoiNhat;
            private readonly FlatButton _btnDaKham = new();
            private readonly FlatButton _btnDoiGio = new();
            private readonly NutIconNhac _btnChuongNhac;
            private readonly NutIconNhac _btnXoa;
            private readonly ToolTip _tip = new();
            private static readonly Font FontTag = new("Segoe UI", 7.8F, FontStyle.Bold);

            public void VeNenChoCon(Graphics g, Rectangle vung) => g.Clear(AppTheme.Nen);

            public DongNhacTaiKham(
                LichNhacTaiKhamItem item,
                bool laMoiNhat,
                Action onDaKham,
                Action onDoiGio,
                Action onToggleTatNhac,
                Action onXoa)
            {
                _item = item;
                _laMoiNhat = laMoiNhat;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                bool laDoBs = KhoNhacTaiKham.LaDoBacSiDat(item.NguonTao);
                bool daXong = item.DaHoanThanh ||
                    string.Equals(item.TrangThai, "DaKham", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(item.TrangThai, "DaHuy", StringComparison.OrdinalIgnoreCase);

                _btnDaKham.Text = "Đã khám";
                _btnDaKham.Kieu = KieuNut.Vien;
                _btnDaKham.BanKinhBo = 5;
                _btnDaKham.Font = FontTag;
                _btnDaKham.MauChuTuyChinh = Color.FromArgb(15, 118, 110);
                _btnDaKham.Visible = !daXong;
                _btnDaKham.Click += (_, _) => onDaKham();
                Controls.Add(_btnDaKham);

                _btnDoiGio.Text = "Đổi giờ";
                _btnDoiGio.Kieu = KieuNut.Vien;
                _btnDoiGio.BanKinhBo = 5;
                _btnDoiGio.Font = FontTag;
                _btnDoiGio.MauChuTuyChinh = AppTheme.Chinh;
                _btnDoiGio.Visible = !laDoBs && !string.Equals(item.TrangThai, "DaHuy", StringComparison.OrdinalIgnoreCase);
                _btnDoiGio.Click += (_, _) => onDoiGio();
                Controls.Add(_btnDoiGio);

                _btnChuongNhac = new NutIconNhac(laNutXoa: false, dangTat: item.TatNhac);
                _btnChuongNhac.Visible = !daXong;
                _btnChuongNhac.Click += (_, _) => onToggleTatNhac();
                _tip.SetToolTip(_btnChuongNhac, item.TatNhac
                    ? "Đang tắt nhắc riêng — Bấm để bật lại thông báo lịch này"
                    : "Bấm để tắt thông báo riêng cho lịch này");
                Controls.Add(_btnChuongNhac);

                _btnXoa = new NutIconNhac(laNutXoa: true, dangTat: false);
                _btnXoa.Visible = !laDoBs;
                _btnXoa.Click += (_, _) => onXoa();
                _tip.SetToolTip(_btnXoa, "Xóa lịch nhắc này");
                Controls.Add(_btnXoa);

                Resize += (_, _) => BoTriNut();
                BoTriNut();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                    _tip.Dispose();
                base.Dispose(disposing);
            }

            private void BoTriNut()
            {
                int sz = this.Px(26);
                int yTop = this.Px(6);
                _btnXoa.Bounds = new Rectangle(Width - this.Px(10) - sz, yTop, sz, sz);
                int xChuong = _btnXoa.Visible ? _btnXoa.Left - this.Px(4) - sz : Width - this.Px(10) - sz;
                _btnChuongNhac.Bounds = new Rectangle(xChuong, yTop, sz, sz);

                int yBtn = Height - this.Px(30);
                int hBtn = this.Px(23);
                int xRight = Width - this.Px(10);
                if (_btnDoiGio.Visible)
                {
                    int wDoi = this.Px(58);
                    _btnDoiGio.Bounds = new Rectangle(xRight - wDoi, yBtn, wDoi, hBtn);
                    xRight = _btnDoiGio.Left - this.Px(4);
                }
                if (_btnDaKham.Visible)
                {
                    int wKham = this.Px(64);
                    _btnDaKham.Bounds = new Rectangle(xRight - wKham, yBtn, wKham, hBtn);
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                bool laDoBs = KhoNhacTaiKham.LaDoBacSiDat(_item.NguonTao);
                var r = new RectangleF(0.6f, 0.6f, Width - 1.5f, Height - 1.5f);
                using var p = AppTheme.DuongBoGoc(r, this.Px(8));
                using (var b = new SolidBrush(AppTheme.Nen)) g.FillPath(b, p);

                if (_laMoiNhat)
                {
                    var st = g.Save();
                    g.SetClip(p, CombineMode.Intersect);
                    using (var bStrip = new SolidBrush(Color.FromArgb(37, 99, 235)))
                        g.FillRectangle(bStrip, 0f, 0f, Math.Max(3, this.Px(3)), Height);
                    g.Restore(st);
                }

                Color mauVien = _laMoiNhat
                    ? Color.FromArgb(147, 197, 253)
                    : (laDoBs ? Color.FromArgb(153, 246, 228) : AppTheme.Vien);
                using (var pen = new Pen(mauVien, 1.1f)) g.DrawPath(pen, p);

                int xDate = _laMoiNhat ? this.Px(11) : this.Px(8);
                var rDate = new RectangleF(xDate, (Height - this.Px(48)) / 2f, this.Px(54), this.Px(48));
                using var pD = AppTheme.DuongBoGoc(rDate, this.Px(6));
                using (var bD = new SolidBrush(laDoBs ? Color.FromArgb(226, 246, 243) : AppTheme.ChipXanh)) g.FillPath(bD, pD);
                Color mauDate = laDoBs ? Color.FromArgb(15, 118, 110) : AppTheme.Chinh;
                TextRenderer.DrawText(g, _item.ThoiGian.ToString("dd/MM"), AppTheme.ChuNhoDam,
                    new Rectangle((int)rDate.X, (int)rDate.Y + this.Px(4), (int)rDate.Width, this.Px(20)), mauDate,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, _item.ThoiGian.ToString("HH:mm"), AppTheme.ChuNho,
                    new Rectangle((int)rDate.X, (int)rDate.Y + this.Px(24), (int)rDate.Width, this.Px(18)), mauDate,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                int xTxt = (int)rDate.Right + this.Px(10);
                int xRightLimit = (_btnChuongNhac.Visible ? _btnChuongNhac.Left : _btnXoa.Left) - this.Px(6);
                int xTitle = xTxt;
                if (_laMoiNhat)
                {
                    int wMoi = TextRenderer.MeasureText(g, "Mới", FontTag, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(10);
                    var rMoi = new Rectangle(xTxt, this.Px(8), wMoi, this.Px(19));
                    using (var pMoi = AppTheme.DuongBoGoc(rMoi, this.Px(4)))
                    using (var bMoi = new SolidBrush(Color.FromArgb(219, 234, 254))) g.FillPath(bMoi, pMoi);
                    TextRenderer.DrawText(g, "Mới", FontTag, rMoi, Color.FromArgb(29, 78, 216),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    xTitle = rMoi.Right + this.Px(6);
                }

                int wTitle = Math.Max(40, xRightLimit - xTitle);
                TextRenderer.DrawText(g, _item.TieuDe, AppTheme.ChuDam,
                    new Rectangle(xTitle, this.Px(7), wTitle, this.Px(21)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                int wDesc = Math.Max(60, xRightLimit - xTxt);
                string moTa = string.IsNullOrWhiteSpace(_item.DiaDiem) ? "Chưa ghi địa điểm" : _item.DiaDiem;
                if (laDoBs && !string.IsNullOrWhiteSpace(_item.TenBacSi))
                    moTa = $"{moTa} · {_item.TenBacSi}";
                if (_item.TatNhac)
                    moTa = $"{moTa} · Đã tắt nhắc";
                TextRenderer.DrawText(g, moTa, AppTheme.ChuNho,
                    new Rectangle(xTxt, this.Px(27), wDesc, this.Px(19)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                int yTag = Height - this.Px(29);
                int hTag = this.Px(22);

                string nguonText = laDoBs ? "Do BS đặt" : "Tự tạo";
                Color nguonFg = laDoBs ? Color.FromArgb(15, 118, 110) : Color.FromArgb(55, 48, 163);
                Color nguonBg = laDoBs ? Color.FromArgb(226, 246, 243) : Color.FromArgb(238, 242, 255);
                int wNguon = TextRenderer.MeasureText(g, nguonText, FontTag, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(12);
                var rNguon = new Rectangle(xTxt, yTag, wNguon, hTag);
                using (var pNg = AppTheme.DuongBoGoc(rNguon, this.Px(5)))
                using (var bNg = new SolidBrush(nguonBg)) g.FillPath(bNg, pNg);
                TextRenderer.DrawText(g, nguonText, FontTag, rNguon, nguonFg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                double phut = (DateTime.Now - _item.ThoiGian).TotalMinutes;
                string ttText;
                Color ttFg;
                Color ttBg;
                if (string.Equals(_item.TrangThai, "DaHuy", StringComparison.OrdinalIgnoreCase))
                {
                    ttText = "Đã hủy";
                    ttFg = Color.FromArgb(100, 116, 139);
                    ttBg = Color.FromArgb(241, 245, 249);
                }
                else if (_item.DaHoanThanh || string.Equals(_item.TrangThai, "DaKham", StringComparison.OrdinalIgnoreCase))
                {
                    ttText = "Đã khám";
                    ttFg = Color.FromArgb(21, 128, 61);
                    ttBg = Color.FromArgb(220, 252, 231);
                }
                else if (phut > 15)
                {
                    ttText = "Quá giờ hẹn";
                    ttFg = Color.FromArgb(194, 65, 12);
                    ttBg = Color.FromArgb(255, 247, 237);
                }
                else if (phut >= 0)
                {
                    ttText = "Đến giờ khám";
                    ttFg = Color.FromArgb(30, 64, 175);
                    ttBg = Color.FromArgb(239, 246, 255);
                }
                else if ((_item.ThoiGian - DateTime.Now).TotalHours <= 36)
                {
                    ttText = "Sắp tới";
                    ttFg = Color.FromArgb(30, 64, 175);
                    ttBg = Color.FromArgb(239, 246, 255);
                }
                else
                {
                    ttText = "Đã đặt";
                    ttFg = AppTheme.ChuPhu;
                    ttBg = AppTheme.NenHover;
                }

                int xTt = rNguon.Right + this.Px(5);
                int wTt = TextRenderer.MeasureText(g, ttText, FontTag, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(12);
                var rTt = new Rectangle(xTt, yTag, wTt, hTag);
                using (var pTt = AppTheme.DuongBoGoc(rTt, this.Px(5)))
                using (var bTt = new SolidBrush(ttBg)) g.FillPath(bTt, pTt);
                TextRenderer.DrawText(g, ttText, FontTag, rTt, ttFg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }

            private sealed class NutIconNhac : Control
            {
                private readonly bool _laNutXoa;
                private readonly bool _dangTat;
                private bool _hover;

                public NutIconNhac(bool laNutXoa, bool dangTat)
                {
                    _laNutXoa = laNutXoa;
                    _dangTat = dangTat;
                    Cursor = Cursors.Hand;
                    BackColor = AppTheme.Nen;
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
                    g.Clear(Parent?.BackColor ?? AppTheme.Nen);

                    Color bg = _hover
                        ? (_laNutXoa ? Color.FromArgb(254, 226, 226) : Color.FromArgb(239, 246, 255))
                        : Color.Transparent;
                    if (bg != Color.Transparent)
                    {
                        var r = new RectangleF(0.6f, 0.6f, Width - 1.6f, Height - 1.6f);
                        using var path = AppTheme.DuongBoGoc(r, this.Px(6));
                        using var b = new SolidBrush(bg);
                        g.FillPath(b, path);
                    }

                    Color fg = _laNutXoa
                        ? (_hover ? Color.FromArgb(220, 38, 38) : AppTheme.ChuPhu)
                        : (_dangTat ? Color.FromArgb(148, 163, 184) : (_hover ? Color.FromArgb(29, 78, 216) : AppTheme.Chinh));
                    int sz = this.Px(14);
                    var rIc = new RectangleF((Width - sz) / 2f, (Height - sz) / 2f, sz, sz);
                    LucideIcons.Draw(g, _laNutXoa ? LucideIconKind.Close : LucideIconKind.Bell, rIc, fg, 1.9f);

                    if (!_laNutXoa && _dangTat)
                    {
                        using var pen = new Pen(Color.FromArgb(220, 38, 38), 1.8f);
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        g.DrawLine(pen, rIc.Left + this.Px(1), rIc.Bottom - this.Px(1), rIc.Right - this.Px(1), rIc.Top + this.Px(1));
                    }
                }
            }
        }

        private sealed class HopThoaiThemNhacTaiKham : Form
        {
            private readonly ONhapBoGoc _txtTieuDe = new() { PlaceholderText = "VD: Tái khám Nội tổng quát" };
            private readonly ONhapBoGoc _txtDiaDiem = new() { PlaceholderText = "VD: Bệnh viện Chợ Rẫy" };
            private readonly ONhapBoGoc _txtNgay = new() { PlaceholderText = "dd/MM/yyyy" };
            private readonly ONhapBoGoc _txtGio = new() { PlaceholderText = "HH:mm" };
            private readonly FlatButton _btnLuu = new();
            private readonly FlatButton _btnHuy = new();
            private readonly bool _laChinhSua;

            public DateTime ThoiGianChon { get; private set; }
            public string TieuDeChon { get; private set; } = string.Empty;
            public string DiaDiemChon { get; private set; } = string.Empty;

            public HopThoaiThemNhacTaiKham(LichNhacTaiKhamItem? banCu = null)
            {
                _laChinhSua = banCu != null;
                Text = _laChinhSua ? "Đổi lịch nhắc tái khám" : "Thêm nhắc tái khám";
                AutoScaleMode = AutoScaleMode.None;
                FormBorderStyle = FormBorderStyle.None;
                StartPosition = FormStartPosition.CenterParent;
                ShowInTaskbar = false;
                BackColor = AppTheme.NenTrang;
                Font = AppTheme.ChuThuong;
                DoubleBuffered = true;

                int w = this.Px(440);
                int pad = this.Px(24);
                int wIn = w - pad * 2;
                int half = (wIn - this.Px(12)) / 2;

                DateTime macDinh = banCu != null
                    ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(banCu.ThoiGian)
                    : DateTime.Now.Date.AddDays(3).AddHours(8).AddMinutes(30);
                _txtNgay.Text = macDinh.ToString("dd/MM/yyyy");
                _txtGio.Text = macDinh.ToString("HH:mm");
                if (banCu != null)
                {
                    _txtTieuDe.Text = banCu.TieuDe;
                    _txtDiaDiem.Text = banCu.DiaDiem;
                }

                _txtTieuDe.Bounds = new Rectangle(pad, this.Px(82), wIn, this.Px(38));
                _txtDiaDiem.Bounds = new Rectangle(pad, _txtTieuDe.Bottom + this.Px(28), wIn, this.Px(38));
                _txtNgay.Bounds = new Rectangle(pad, _txtDiaDiem.Bottom + this.Px(28), half, this.Px(38));
                _txtGio.Bounds = new Rectangle(pad + half + this.Px(12), _txtDiaDiem.Bottom + this.Px(28), wIn - half - this.Px(12), this.Px(38));

                int yNhanh = _txtNgay.Bottom + this.Px(10);
                int gapNhanh = this.Px(8);
                int wNhanh1 = this.Px(86);
                int wNhanh2 = this.Px(140);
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
                _btnHuy.Bounds = new Rectangle(w - pad - this.Px(216), yBtn, this.Px(96), this.Px(38));
                _btnHuy.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

                _btnLuu.Text = _laChinhSua ? "Cập nhật lịch" : "Lưu lịch nhắc";
                _btnLuu.Kieu = KieuNut.Chinh;
                _btnLuu.BanKinhBo = 6;
                _btnLuu.Bounds = new Rectangle(w - pad - this.Px(112), yBtn, this.Px(112), this.Px(38));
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
                    HopThoaiThongBao.HienCanhBao(this, "Thiếu nội dung", "Vui lòng nhập nội dung lịch nhắc tái khám.");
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
                using (var b = new SolidBrush(AppTheme.Chinh)) g.FillRectangle(b, 0, 0, Width, this.Px(4));
                using (var p = new Pen(AppTheme.VienO, 1.2f)) g.DrawRectangle(p, 0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

                TextRenderer.DrawText(g, _laChinhSua ? "Đổi lịch nhắc tái khám" : "Thêm lịch nhắc tái khám", AppTheme.ChuMucLon,
                    new Rectangle(this.Px(24), this.Px(18), Width - this.Px(48), this.Px(30)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                void Nhan(string t, Control c) =>
                    TextRenderer.DrawText(g, t, AppTheme.ChuNhoDam,
                        new Rectangle(c.Left, c.Top - this.Px(20), c.Width, this.Px(19)), AppTheme.ChuPhu,
                        TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.NoPrefix);

                Nhan("Nội dung nhắc *", _txtTieuDe);
                Nhan("Bệnh viện / Phòng khám", _txtDiaDiem);
                Nhan("Ngày hẹn (dd/MM/yyyy)", _txtNgay);
                Nhan("Giờ nhắc (HH:mm)", _txtGio);
            }
        }
    }
}
