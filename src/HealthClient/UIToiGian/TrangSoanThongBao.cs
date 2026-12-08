using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using HealthClient.Services;
using HealthShared;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Man 16b: Quan tri vien soan va phat Thong bao he thong (Broadcast) qua TCP BROADCAST_SEND.
    /// </summary>
    internal sealed class TrangSoanThongBao : UserControl, ITrang, ICoOverlay
    {
        private readonly FrmVo _shell;
        private readonly KhungChucNangTrai _khung;
        private readonly Panel _vungNoiDung;
        private readonly KhungCuonMuot _cuon = new();
        private readonly PanelMuot _noiDungCuon = new();

        private readonly Label _lblTieuDe = new();
        private readonly TheBoGocPanel _cardSoan = new();
        private readonly List<PillLoaiTin> _pills = new();
        private readonly ONhapBoGoc _txtTieuDe = new() { PlaceholderText = "VD: Cảnh báo sốt xuất huyết tăng mạnh..." };
        private readonly ONhapBoGoc _txtNoiDung = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, PlaceholderText = "Nhập nội dung thông báo gửi tới toàn bộ người dùng..." };
        private readonly FlatButton _btnHuy = new();
        private readonly FlatButton _btnGui = new();
        private readonly FlatButton _btnXemTatCa = new();

        private string _loaiDangChon = "DichBenh";
        private bool _dangBoTri;

        public IButtonControl? NutMacDinh => _btnGui;
        public FormField? OBatDau => null;

        public TrangSoanThongBao(FrmVo shell)
        {
            _shell = shell;
            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _khung = new KhungChucNangTrai(_shell, MucMenuTrai.ThongBaoAdmin);
            _vungNoiDung = _khung.NoiDung;

            TaoGiaoDien();
            _vungNoiDung.Controls.Add(_cuon);
            Controls.Add(_khung);

            _vungNoiDung.Resize += (_, _) => BoTri();
            _cuon.Resize += (_, _) => BoTri();
            BoTri();
        }

        public IEnumerable<Control> OverlayHienThi() => _khung.OverlayHienThi();

        private void TaoGiaoDien()
        {
            _cuon.Dock = DockStyle.Fill;
            _cuon.BackColor = AppTheme.Nen;
            _noiDungCuon.BackColor = AppTheme.Nen;
            _cuon.Controls.Add(_noiDungCuon);

            _lblTieuDe.AutoSize = false;
            _lblTieuDe.UseMnemonic = false;
            _lblTieuDe.Text = _shell.LaSystemAdmin ? "Soạn thông báo hệ thống" : "Soạn thông báo y tế";
            _lblTieuDe.Font = AppTheme.ChuTieuDeMan;
            _lblTieuDe.ForeColor = AppTheme.TieuDeMau;

            _cardSoan.BackColor = AppTheme.NenTrang;
            _cardSoan.BanKinh = 12;
            _cardSoan.Paint += (_, e) =>
            {
                int pad = this.Px(22);
                TextRenderer.DrawText(e.Graphics, "Loại thông báo", AppTheme.ChuNhoDam,
                    new Rectangle(pad, this.Px(18), this.Px(200), this.Px(20)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics, "Tiêu đề *", AppTheme.ChuNhoDam,
                    new Rectangle(pad, _txtTieuDe.Top - this.Px(22), _txtTieuDe.Width, this.Px(20)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics, "Nội dung thông báo *", AppTheme.ChuNhoDam,
                    new Rectangle(pad, _txtNoiDung.Top - this.Px(22), _txtNoiDung.Width, this.Px(20)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.NoPrefix);
            };

            (string Ma, string Nhan)[] loais = _shell.LaSystemAdmin
                ? new[]
                {
                    ("DichBenh", "Dịch bệnh"),
                    ("BacSi", "Bác sĩ"),
                    ("Thuoc", "Thuốc"),
                    ("BaoTri", "Bảo trì")
                }
                : new[]
                {
                    ("DichBenh", "Dịch bệnh"),
                    ("BacSi", "Bác sĩ"),
                    ("Thuoc", "Thuốc")
                };
            foreach (var (ma, nhan) in loais)
            {
                var p = new PillLoaiTin(nhan, ma == _loaiDangChon);
                string maCopy = ma;
                string nhanCopy = nhan;
                p.Click += (_, _) =>
                {
                    _loaiDangChon = maCopy;
                    foreach (var x in _pills) x.DangChon = x.Text == nhanCopy;
                };
                _pills.Add(p);
                _cardSoan.Controls.Add(p);
            }

            _btnHuy.Text = "Xóa trắng";
            _btnHuy.Kieu = KieuNut.Vien;
            _btnHuy.BanKinhBo = 8;
            _btnHuy.Click += (_, _) =>
            {
                _txtTieuDe.Text = string.Empty;
                _txtNoiDung.Text = string.Empty;
            };

            _btnXemTatCa.Text = "Xem lịch sử thông báo →";
            _btnXemTatCa.Kieu = KieuNut.Vien;
            _btnXemTatCa.BanKinhBo = 8;
            _btnXemTatCa.Click += (_, _) => _shell.MoTrangThongBao(
                null,
                "Quay lại Thông báo hệ thống",
                () => _shell.MoTrangSoanThongBao());

            _btnGui.Text = "Gửi cho tất cả người dùng đang online";
            _btnGui.Kieu = KieuNut.Chinh;
            _btnGui.BanKinhBo = 8;
            _btnGui.LucideIcon = LucideIconKind.Send;
            _btnGui.Font = AppTheme.ChuNut;
            _btnGui.Click += async (_, _) => await GuiBroadcastAsync();

            _cardSoan.Controls.AddRange(new Control[]
            {
                _txtTieuDe, _txtNoiDung, _btnXemTatCa, _btnHuy, _btnGui
            });

            _noiDungCuon.Controls.AddRange(new Control[] { _lblTieuDe, _cardSoan });
        }

        private async Task GuiBroadcastAsync()
        {
            if (!_shell.LaCheDoGiaoDienThuan && !SupportAdminClientService.BatLuongSocketGiaiDoan23)
            {
                HopThoaiThongBao.HienThongTin(FindForm(), "Chức năng đang hoàn thiện",
                    SupportAdminClientService.ThongBaoChoHoanThienServer("Phát thông báo toàn hệ thống (Broadcast)", "NV2 Hoàng Anh"),
                    LucideIconKind.Info, "Đã hiểu");
                return;
            }

            string td = _txtTieuDe.Text.Trim();
            string nd = _txtNoiDung.Text.Trim();
            if (string.IsNullOrWhiteSpace(td) || string.IsNullOrWhiteSpace(nd))
            {
                HopThoaiThongBao.HienCanhBao(FindForm(), "Thiếu thông tin", "Vui lòng nhập đầy đủ Tiêu đề * và Nội dung thông báo *.");
                return;
            }

            if (!_shell.LaSystemAdmin && string.Equals(_loaiDangChon, "BaoTri", StringComparison.OrdinalIgnoreCase))
            {
                HopThoaiThongBao.HienCanhBao(FindForm(), "Không đủ quyền", "Chỉ SystemAdmin mới được phát thông báo Bảo trì / Hệ thống.");
                return;
            }

            _btnGui.DangXuLy = true;
            _btnGui.Enabled = false;
            try
            {
                var (ok, msg, dto) = await _shell.SupportAdminService.GuiThongBaoHeThongAsync(
                    _loaiDangChon, td, nd, true, _shell.CheDoCapture);
                if (IsDisposed) return;

                if (!ok)
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Không phát được thông báo", msg);
                    return;
                }

                if (dto != null)
                    _shell.KhoThongBaoHeThong.ThemTuServerPush(dto);

                _txtTieuDe.Text = string.Empty;
                _txtNoiDung.Text = string.Empty;
                HopThoaiThongBao.HienThanhCong(FindForm(), "Đã phát thông báo toàn hệ thống", msg, "Đã hiểu");
            }
            finally
            {
                if (!IsDisposed)
                {
                    _btnGui.DangXuLy = false;
                    _btnGui.Enabled = true;
                }
            }
        }

        private void BoTri()
        {
            if (IsDisposed || _dangBoTri || _vungNoiDung.Width < 120) return;
            _dangBoTri = true;
            try
            {
                int wAvail = Math.Max(this.Px(580), _cuon.ClientSize.Width);
                int padX = this.Px(22);
                int wNoiDung = Math.Clamp(wAvail - padX * 2, this.Px(540), this.Px(960));
                int xNoiDung = Math.Max(padX, (wAvail - wNoiDung) / 2);

                _lblTieuDe.Bounds = new Rectangle(0, this.Px(14), wNoiDung, this.Px(34));

                int padC = this.Px(22);
                int wIn = wNoiDung - padC * 2;
                int xPill = padC;
                int yPill = this.Px(44);
                foreach (var p in _pills)
                {
                    p.Bounds = new Rectangle(xPill, yPill, this.Px(96), this.Px(34));
                    xPill += p.Width + this.Px(10);
                }

                _txtTieuDe.Bounds = new Rectangle(padC, yPill + this.Px(68), wIn, this.Px(40));
                _txtNoiDung.Bounds = new Rectangle(padC, _txtTieuDe.Bottom + this.Px(36), wIn, this.Px(150));

                int yBtn = _txtNoiDung.Bottom + this.Px(18);
                int wNhomPhai = this.Px(98) + this.Px(10) + this.Px(286);
                if (wIn < this.Px(605))
                {
                    _btnGui.Bounds = new Rectangle(wNoiDung - padC - Math.Min(this.Px(286), wIn - this.Px(108)), yBtn, Math.Min(this.Px(286), wIn - this.Px(108)), this.Px(40));
                    _btnHuy.Bounds = new Rectangle(_btnGui.Left - this.Px(10) - this.Px(98), yBtn, this.Px(98), this.Px(40));
                    _btnXemTatCa.Bounds = new Rectangle(padC, yBtn + this.Px(48), Math.Min(this.Px(210), wIn), this.Px(40));
                    _cardSoan.Bounds = new Rectangle(0, _lblTieuDe.Bottom + this.Px(12), wNoiDung, _btnXemTatCa.Bottom + this.Px(22));
                }
                else
                {
                    _btnXemTatCa.Bounds = new Rectangle(padC, yBtn, this.Px(196), this.Px(40));
                    _btnGui.Bounds = new Rectangle(wNoiDung - padC - this.Px(286), yBtn, this.Px(286), this.Px(40));
                    _btnHuy.Bounds = new Rectangle(_btnGui.Left - this.Px(10) - this.Px(98), yBtn, this.Px(98), this.Px(40));
                    _cardSoan.Bounds = new Rectangle(0, _lblTieuDe.Bottom + this.Px(12), wNoiDung, Math.Max(_btnGui.Bottom, _btnXemTatCa.Bottom) + this.Px(22));
                }
                _ = wNhomPhai;
                _cuon.CapNhatKhungCuon(_noiDungCuon, xNoiDung, wNoiDung, _cardSoan.Bottom + this.Px(24));
            }
            finally
            {
                _dangBoTri = false;
            }
        }

        private sealed class PillLoaiTin : Control
        {
            private bool _hover;
            private bool _dangChon;
            [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
            public bool DangChon { get => _dangChon; set { _dangChon = value; Invalidate(); } }

            public PillLoaiTin(string text, bool dangChon)
            {
                Text = text;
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

                var r = new RectangleF(0.6f, 0.6f, Width - 1.5f, Height - 1.5f);
                using var p = AppTheme.DuongBoGoc(r, this.Px(8));
                using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                using (var pen = new Pen(bd, 1.2f)) g.DrawPath(pen, p);
                TextRenderer.DrawText(g, Text, AppTheme.ChuNhoDam, ClientRectangle, fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }
    }
}
