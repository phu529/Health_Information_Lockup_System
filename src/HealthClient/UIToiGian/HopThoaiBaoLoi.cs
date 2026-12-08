using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using HealthClient.Services;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Man 12: Hop thoai Bao loi / Gop y dinh kem tep anh PNG/JPG hoac PDF (<= 5 MB).
    /// Tich hop nut chon phan loai dang pill + bo dem ky tu 0/2000;
    /// gui khoi qua TCP UPLOAD_BEGIN / UPLOAD_CHUNK (<= 32 KiB) / UPLOAD_END.
    /// </summary>
    internal sealed class HopThoaiBaoLoi : Form
    {
        private readonly FrmVo _shell;
        private readonly List<PillPhanLoai> _pills = new();
        private readonly ONhapBoGoc _txtMoTa = new()
        {
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            MaxLength = 2000,
            PlaceholderText = "Mô tả chi tiết lỗi hoặc góp ý của bạn..."
        };
        private readonly Label _lblDemKyTu = new();
        private readonly FlatButton _btnDinhKem = new();
        private readonly TheChipTep _chipTep = new();
        private readonly Label _lblTrangThai = new();
        private readonly FlatButton _btnHuy = new();
        private readonly FlatButton _btnGui = new();

        private string _phanLoai = "Báo lỗi";
        private string? _duongDanTep;
        private string? _tenTepHienThi;
        private string? _kichThuocHienThi;
        private readonly int _yMoTaLabel;

        private HopThoaiBaoLoi(FrmVo shell)
        {
            _shell = shell;

            Text = "Báo lỗi / Góp ý cho quản trị viên";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = AppTheme.NenTrang;
            Font = AppTheme.ChuThuong;
            DoubleBuffered = true;

            int w = this.Px(540);
            int pad = this.Px(26);
            int wIn = w - pad * 2;

            int yPills = this.Px(90);
            int xPill = pad;
            int yPillCur = yPills;
            int maxRight = w - pad;
            bool laBacSi = _shell.LaContentAdmin;
            string[] loais = laBacSi
                ? new[]
                {
                    "Báo lỗi",
                    "Ý tưởng / Góp ý",
                    "Đề xuất bổ sung tính năng",
                    "Khiếu nại nội dung",
                    "Khác"
                }
                : new[]
                {
                    "Báo lỗi",
                    "Ý tưởng / Góp ý",
                    "Khiếu nại nội dung",
                    "Xin cấp quyền Bác sĩ / Quản trị",
                    "Khác"
                };
            foreach (string l in loais)
            {
                var p = new PillPhanLoai(l, l == _phanLoai);
                int wP = p.DoRongLyTuong();
                if (xPill > pad && xPill + wP > maxRight)
                {
                    xPill = pad;
                    yPillCur += this.Px(38);
                }
                p.Bounds = new Rectangle(xPill, yPillCur, wP, this.Px(32));
                string loaiCopy = l;
                p.Click += (_, _) =>
                {
                    _phanLoai = loaiCopy;
                    foreach (var item in _pills) item.DangChon = item.Text == loaiCopy;
                    _txtMoTa.PlaceholderText = string.Equals(loaiCopy, "Xin cấp quyền Bác sĩ / Quản trị", StringComparison.Ordinal)
                        ? "Ghi rõ vai trò, chuyên khoa, nơi công tác, CCHN..."
                        : string.Equals(loaiCopy, "Đề xuất bổ sung tính năng", StringComparison.Ordinal)
                            ? "Mô tả tính năng bạn muốn đề xuất bổ sung..."
                            : "Mô tả chi tiết lỗi hoặc góp ý của bạn...";
                };
                _pills.Add(p);
                Controls.Add(p);
                xPill += wP + this.Px(8);
            }

            if (laBacSi)
            {
                var lblGhiChuVaiTro = new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Text = "Vai trò Bác sĩ: đã ẩn mục xin cấp quyền.",
                    Font = AppTheme.ChuNho,
                    ForeColor = AppTheme.PhuDam,
                    BackColor = AppTheme.NenTrang,
                    Bounds = new Rectangle(pad, yPillCur + this.Px(38), wIn, this.Px(22))
                };
                Controls.Add(lblGhiChuVaiTro);
                _yMoTaLabel = yPillCur + this.Px(64);
            }
            else
            {
                _yMoTaLabel = yPillCur + this.Px(46);
            }
            _lblDemKyTu.AutoSize = false;
            _lblDemKyTu.UseMnemonic = false;
            _lblDemKyTu.Text = "0 / 2000";
            _lblDemKyTu.Font = AppTheme.ChuNho;
            _lblDemKyTu.ForeColor = AppTheme.ChuPhu;
            _lblDemKyTu.TextAlign = ContentAlignment.MiddleRight;
            _lblDemKyTu.Bounds = new Rectangle(w - pad - this.Px(90), _yMoTaLabel, this.Px(90), this.Px(20));

            _txtMoTa.Bounds = new Rectangle(pad, _yMoTaLabel + this.Px(24), wIn, this.Px(120));
            _txtMoTa.TextChanged += (_, _) =>
            {
                _lblDemKyTu.Text = $"{_txtMoTa.Text.Length} / 2000";
                _lblDemKyTu.ForeColor = _txtMoTa.Text.Length >= 1900 ? AppTheme.CamDam : AppTheme.ChuPhu;
            };

            int yFile = _txtMoTa.Bottom + this.Px(14);
            _btnDinhKem.Text = "Đính kèm ảnh / PDF (tối đa 5 MB)";
            _btnDinhKem.Kieu = KieuNut.Vien;
            _btnDinhKem.BanKinhBo = 8;
            _btnDinhKem.Font = AppTheme.ChuNhoDam;
            _btnDinhKem.Bounds = new Rectangle(pad, yFile, this.Px(246), this.Px(36));
            _btnDinhKem.Click += (_, _) => ChonTepDinhKem();

            _chipTep.Bounds = new Rectangle(_btnDinhKem.Right + this.Px(10), yFile, wIn - _btnDinhKem.Width - this.Px(10), this.Px(36));
            _chipTep.Visible = false;
            _chipTep.XoaClick += () =>
            {
                _duongDanTep = null;
                _tenTepHienThi = null;
                _kichThuocHienThi = null;
                _chipTep.Visible = false;
            };

            _lblTrangThai.AutoSize = false;
            _lblTrangThai.UseMnemonic = false;
            _lblTrangThai.Font = AppTheme.ChuNho;
            _lblTrangThai.ForeColor = AppTheme.Loi;
            _lblTrangThai.TextAlign = ContentAlignment.TopLeft;
            _lblTrangThai.Bounds = new Rectangle(pad, _btnDinhKem.Bottom + this.Px(8), wIn, this.Px(40));

            int yBtn = _lblTrangThai.Bottom + this.Px(8);
            _btnGui.Text = "Gửi quản trị viên";
            _btnGui.Kieu = KieuNut.Chinh;
            _btnGui.BanKinhBo = 8;
            _btnGui.LucideIcon = LucideIconKind.Send;
            _btnGui.Font = AppTheme.ChuNut;
            _btnGui.Bounds = new Rectangle(w - pad - this.Px(170), yBtn, this.Px(170), this.Px(40));
            _btnGui.Click += async (_, _) => await GuiAsync();

            _btnHuy.Text = "Hủy";
            _btnHuy.Kieu = KieuNut.Vien;
            _btnHuy.BanKinhBo = 8;
            _btnHuy.Font = AppTheme.ChuNut;
            _btnHuy.Bounds = new Rectangle(_btnGui.Left - this.Px(10) - this.Px(90), yBtn, this.Px(90), this.Px(40));
            _btnHuy.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            ClientSize = new Size(w, _btnGui.Bottom + this.Px(24));
            Controls.AddRange(new Control[]
            {
                _lblDemKyTu, _txtMoTa, _btnDinhKem, _chipTep, _lblTrangThai, _btnHuy, _btnGui
            });
            AcceptButton = _btnGui;
            CancelButton = _btnHuy;
        }

        private void ChonTepDinhKem()
        {
            using var ofd = new OpenFileDialog
            {
                Title = "Chọn ảnh chụp hoặc tài liệu PDF đính kèm",
                Filter = "Ảnh hoặc PDF (*.png;*.jpg;*.jpeg;*.pdf)|*.png;*.jpg;*.jpeg;*.pdf"
            };
            if (ofd.ShowDialog(this) != DialogResult.OK) return;

            var info = new FileInfo(ofd.FileName);
            if (!info.Exists) return;
            if (info.Length > SupportAdminClientService.MaxAttachmentBytes)
            {
                _lblTrangThai.ForeColor = AppTheme.Loi;
                _lblTrangThai.Text = "Tệp vượt quá giới hạn 5 MB.";
                return;
            }

            _duongDanTep = info.FullName;
            _tenTepHienThi = info.Name;
            _kichThuocHienThi = SupportAdminClientService.DinhDangKichThuoc(info.Length);
            _chipTep.CapNhat($"{_tenTepHienThi} ({_kichThuocHienThi})");
            _chipTep.Visible = true;
            _lblTrangThai.Text = string.Empty;
        }

        private async Task GuiAsync()
        {
            if (!_shell.LaCheDoGiaoDienThuan && !SupportAdminClientService.BatLuongSocketGiaiDoan23)
            {
                HopThoaiThongBao.HienThongTin(this, "Chức năng đang hoàn thiện",
                    SupportAdminClientService.ThongBaoChoHoanThienServer("Gửi báo lỗi / góp ý kèm tệp đính kèm", "NV2 Hoàng Anh"),
                    LucideIconKind.Info, "Đã hiểu");
                return;
            }

            string moTa = _txtMoTa.Text.Trim();
            if (string.IsNullOrWhiteSpace(moTa))
            {
                _lblTrangThai.ForeColor = AppTheme.Loi;
                _lblTrangThai.Text = "Vui lòng nhập mô tả chi tiết trước khi gửi.";
                _txtMoTa.Focus();
                return;
            }

            _btnGui.DangXuLy = true;
            _btnGui.Enabled = false;
            _btnHuy.Enabled = false;
            try
            {
                string nguoiGui = _shell.TenDangNhapHienTai ?? _shell.HoTenHienTai ?? "Người dùng";
                var kq = await _shell.SupportAdminService.GuiBaoLoiKemTepAsync(
                    nguoiGui,
                    _phanLoai,
                    moTa,
                    _duongDanTep,
                    _shell.CheDoCapture,
                    pct =>
                    {
                        if (!IsDisposed)
                        {
                            _lblTrangThai.ForeColor = AppTheme.Chinh;
                            _lblTrangThai.Text = $"Đang truyền tệp đính kèm... {pct}%";
                        }
                    });

                if (IsDisposed) return;
                if (!kq.ThanhCong)
                {
                    _lblTrangThai.ForeColor = AppTheme.Loi;
                    _lblTrangThai.Text = kq.ThongBao;
                    return;
                }

                DialogResult = DialogResult.OK;
                Close();
                HopThoaiThongBao.HienThanhCong(_shell, "Đã gửi phản hồi tới quản trị viên", kq.ThongBao, "Đã hiểu");
            }
            finally
            {
                if (!IsDisposed)
                {
                    _btnGui.DangXuLy = false;
                    _btnGui.Enabled = true;
                    _btnHuy.Enabled = true;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            using (var bTop = new SolidBrush(AppTheme.Chinh))
                g.FillRectangle(bTop, 0, 0, Width, this.Px(4));
            using (var pen = new Pen(AppTheme.VienO, 1.2f))
                g.DrawRectangle(pen, 0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

            int pad = this.Px(26);
            TextRenderer.DrawText(g, "Báo lỗi / Góp ý cho quản trị viên", AppTheme.ChuMucLon,
                new Rectangle(pad, this.Px(20), Width - pad * 2, this.Px(30)), AppTheme.TieuDeMau,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, "Phân loại *", AppTheme.ChuNhoDam,
                new Rectangle(pad, this.Px(64), Width - pad * 2, this.Px(20)), AppTheme.ChuPhu,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, "Mô tả chi tiết *", AppTheme.ChuNhoDam,
                new Rectangle(pad, _yMoTaLabel, this.Px(200), this.Px(20)), AppTheme.ChuPhu,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        public static void HienBaoLoi(FrmVo owner)
        {
            using var nenToi = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Bounds = owner.Bounds,
                BackColor = Color.Black,
                Opacity = 0.35
            };
            nenToi.Show(owner);
            try
            {
                using var dlg = new HopThoaiBaoLoi(owner);
                dlg.ShowDialog(nenToi);
            }
            finally
            {
                nenToi.Close();
                owner.Activate();
            }
        }

        internal static void ChupMauChoCapture(FrmVo shell, string outPath)
        {
            using var dlg = new HopThoaiBaoLoi(shell)
            {
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Location = new Point(120, 80)
            };
            dlg._txtMoTa.Text = "Khi tìm từ khóa \"viêm họng\" ở màn Tra cứu, kết quả tải hơi chậm và cần kiểm tra lại.";
            dlg._chipTep.CapNhat("anh_loi.png (412 KB)");
            dlg._chipTep.Visible = true;
            dlg.Show();
            Application.DoEvents();
            using var bmp = new Bitmap(dlg.Width, dlg.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            dlg.DrawToBitmap(bmp, new Rectangle(0, 0, dlg.Width, dlg.Height));
            bmp.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
            dlg.Close();
        }

        private sealed class PillPhanLoai : Control
        {
            private bool _hover;
            private bool _dangChon;
            [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
            public bool DangChon { get => _dangChon; set { _dangChon = value; Invalidate(); } }

            public PillPhanLoai(string text, bool dangChon)
            {
                Text = text;
                _dangChon = dangChon;
                Cursor = Cursors.Hand;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            public int DoRongLyTuong() => TextRenderer.MeasureText(Text, AppTheme.ChuNhoDam).Width + this.Px(22);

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
                using var p = AppTheme.DuongBoGoc(r, this.Px(15));
                using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                using (var pen = new Pen(bd, 1.1f)) g.DrawPath(pen, p);

                TextRenderer.DrawText(g, Text, AppTheme.ChuNhoDam, ClientRectangle, fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class TheChipTep : Control
        {
            private string _text = string.Empty;
            private Rectangle _rClose;
            public event Action? XoaClick;

            public TheChipTep()
            {
                Cursor = Cursors.Hand;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            public void CapNhat(string text)
            {
                _text = text;
                Invalidate();
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button == MouseButtons.Left && _rClose.Contains(e.Location))
                    XoaClick?.Invoke();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                var r = new RectangleF(0.6f, 0.6f, Width - 1.5f, Height - 1.5f);
                using var p = AppTheme.DuongBoGoc(r, this.Px(8));
                using (var b = new SolidBrush(AppTheme.ChipMint)) g.FillPath(b, p);
                using (var pen = new Pen(Color.FromArgb(153, 246, 228), 1f)) g.DrawPath(pen, p);

                int szX = this.Px(22);
                _rClose = new Rectangle(Width - this.Px(8) - szX, (Height - szX) / 2, szX, szX);

                TextRenderer.DrawText(g, _text, AppTheme.ChuNhoDam,
                    new Rectangle(this.Px(10), 0, Math.Max(40, _rClose.Left - this.Px(14)), Height),
                    AppTheme.PhuDam, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, "✕", AppTheme.ChuNhoDam, _rClose, AppTheme.PhuDam,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }
}
