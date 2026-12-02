using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using HealthClient.Network;
using HealthClient.Services;
using HealthShared;

namespace HealthClient.UIToiGian
{
    // Cua so duy nhat cho man hinh Khoi dau (2 trang thai: chua dang nhap / da dang nhap), Dang nhap, Dang ky.
    internal sealed class FrmVo : Form
    {
        private readonly Panel _noiDung = new();
        private readonly DongCanhBaoTinh _chanTrang = new();
        private readonly System.Windows.Forms.Timer _timerPhatDemo = new() { Interval = 4500 };
        private readonly HeartbeatClient _heartbeat = new();
        private int _buocPhatDemo;
        private bool _dangKeoKichThuoc;

        internal bool DangKeoKichThuoc => _dangKeoKichThuoc;
        private ITrang? _hienTai;
        private int _thuTuTrang;
        private int _tabXacThucCu = -1;
        private string? _idThongBaoChoSauDangNhap;
        private DateTime? _lanBaoDong115GanNhat;

        public bool DaDangNhap { get; private set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool CheDoCapture { get; set; }
        public string? HoTenHienTai { get; private set; }
        public string? TenDangNhapHienTai { get; private set; }
        internal KhoThongBaoHeThong KhoThongBaoHeThong { get; } = new(ThanhThongBaoHeThong.CheDoDuLieuMauDemo);
        internal TraCuuClientService TraCuuService { get; } = new();
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal PhieuKhaoSatNhanh? PhieuKhaoSatGanNhat { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal HoSoSucKhoeTomTat HoSoHienTai { get; set; } = ThanhThongBaoHeThong.CheDoDuLieuMauDemo
            ? HoSoSucKhoeTomTat.TaoMauSandbox()
            : HoSoSucKhoeTomTat.TaoTrong();
        internal TrangKhoiDau? TrangKhoiDauHienTai => _hienTai as TrangKhoiDau;
        internal TrangThongBaoHeThong? TrangThongBaoHienTai => _hienTai as TrangThongBaoHeThong;
        internal TrangTraCuu? TrangTraCuuHienTai => _hienTai as TrangTraCuu;
        internal TrangKhaoSatNhanh? TrangKhaoSatHienTai => _hienTai as TrangKhaoSatNhanh;

        public FrmVo()
        {
            Text = "Hệ thống tra cứu sức khỏe";
            AutoScaleMode = AutoScaleMode.None;
            Font = AppTheme.ChuThuong;
            BackColor = AppTheme.Nen;
            StartPosition = FormStartPosition.CenterScreen;

            Rectangle vung = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
            ClientSize = new Size(
                Math.Min(this.Px(1160), Math.Max(this.Px(920), vung.Width - this.Px(40))),
                Math.Min(this.Px(710), Math.Max(this.Px(610), vung.Height - this.Px(48))));
            MinimumSize = new Size(
                Math.Min(this.Px(880), ClientSize.Width),
                Math.Min(this.Px(595), ClientSize.Height));

            _noiDung.Dock = DockStyle.Fill;
            _noiDung.BackColor = AppTheme.Nen;

            Controls.Add(_noiDung);
            Controls.Add(_chanTrang);

            _timerPhatDemo.Tick += (_, _) =>
            {
                if (IsDisposed || CheDoCapture || !ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
                {
                    _timerPhatDemo.Stop();
                    return;
                }
                KhoThongBaoHeThong.PhatThongBaoQuanTrongMau(_buocPhatDemo++);
                if (_buocPhatDemo == 1)
                    _timerPhatDemo.Interval = 6500;
                else
                    _timerPhatDemo.Stop();
            };

            TcpClientHelper.Shared.ServerPushReceived += OnServerPushReceived;

            HienKhoiDau();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                TcpClientHelper.Shared.ServerPushReceived -= OnServerPushReceived;
                _heartbeat.Dispose();
                _timerPhatDemo.Stop();
                _timerPhatDemo.Dispose();
            }
            base.Dispose(disposing);
        }

        private void OnServerPushReceived(BaseResponse push)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke(new Action(() => XuLyServerPushTrenUi(push)));
            }
            catch
            {
            }
        }

        private void XuLyServerPushTrenUi(BaseResponse push)
        {
            if (IsDisposed) return;

            if (string.Equals(push.Command, LookupCommands.Broadcast, StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(push.Payload))
            {
                try
                {
                    var item = ProtocolHelper.DeserializeData<BroadcastItemDto>(push.Payload);
                    if (item != null)
                        KhoThongBaoHeThong.ThemTuServerPush(item);
                }
                catch { }
            }
            else if (string.Equals(push.Command, SessionCommands.NewLoginAlert, StringComparison.OrdinalIgnoreCase) &&
                     !string.IsNullOrWhiteSpace(push.Payload))
            {
                try
                {
                    var alert = ProtocolHelper.DeserializeData<NewLoginAlertPayload>(push.Payload);
                    if (alert != null)
                    {
                        DateTime local = alert.ThoiGian.Kind == DateTimeKind.Utc ? alert.ThoiGian.ToLocalTime() : alert.ThoiGian;
                        KhoThongBaoHeThong.ThemTuServerPush(new BroadcastItemDto(
                            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                            "BaoTri",
                            $"Phát hiện đăng nhập mới từ {alert.TenMay} ({alert.DiaChiIP})",
                            $"Tài khoản của bạn vừa đăng nhập trên thiết bị {alert.TenMay} (IP: {alert.DiaChiIP}) lúc {local:HH:mm:ss dd/MM/yyyy}. Nếu không phải bạn, hãy đổi mật khẩu qua OTP ngay.",
                            true,
                            alert.ThoiGian));
                    }
                }
                catch { }
            }
            else if (string.Equals(push.Command, SessionCommands.ForcedLogoutNotice, StringComparison.OrdinalIgnoreCase))
            {
                string lyDo = "Phiên đăng nhập đã kết thúc từ thiết bị khác hoặc vừa đổi mật khẩu.";
                if (!string.IsNullOrWhiteSpace(push.Payload))
                {
                    try
                    {
                        var notice = ProtocolHelper.DeserializeData<ForcedLogoutNoticePayload>(push.Payload);
                        if (!string.IsNullOrWhiteSpace(notice?.LyDo))
                            lyDo = notice.LyDo;
                    }
                    catch { }
                }

                if (DaDangNhap)
                {
                    DangXuat(guiLenServer: false);
                    HopThoaiThongBao.HienCanhBao(this, "Phiên đăng nhập đã kết thúc", lyDo);
                }
            }
        }

        internal void PhatTinAdminThuNghiem()
        {
            if (IsDisposed) return;
            KhoThongBaoHeThong.PhatThongBaoQuanTrongMau(_buocPhatDemo++);
        }

        public async void MoHopThoaiKhanCap115()
        {
            HoSoHienTai.HoTen = HoTenHienTai ?? HoSoHienTai.HoTen;
            int giayConLai = _lanBaoDong115GanNhat.HasValue
                ? Math.Max(0, 60 - (int)(DateTime.Now - _lanBaoDong115GanNhat.Value).TotalSeconds)
                : 0;

            if (!HopThoaiXacNhanKhanCap115.HienXacNhan(this, giayConLai))
                return;

            string statusText;
            if (!CheDoCapture && TcpClientHelper.Shared.DangNoi)
            {
                var (ok, statusCode, msg, _) = await TraCuuService.GuiCanhBaoKhanCapAsync("Khẩn cấp 115", 2);
                if (IsDisposed) return;
                if (ok)
                {
                    _lanBaoDong115GanNhat = DateTime.Now;
                    statusText = $"• {msg} (lúc {_lanBaoDong115GanNhat.Value:HH:mm:ss}).";
                }
                else if (statusCode == ErrorCode.TooManyRequests)
                {
                    statusText = $"• {msg} Bạn vẫn có thể xem sơ cứu & Thẻ QR bình thường.";
                }
                else
                {
                    statusText = $"• Đã mở màn hình khẩn cấp cục bộ ({msg}).";
                }
            }
            else if (giayConLai == 0)
            {
                _lanBaoDong115GanNhat = DateTime.Now;
                statusText = $"• Đã gửi tín hiệu báo động đến quản trị viên lúc {_lanBaoDong115GanNhat.Value:HH:mm:ss} (Chống gửi lặp: tối đa 1 tín hiệu / 60 giây).";
            }
            else
            {
                statusText = $"• Chống spam: đã gửi tín hiệu báo động trước đó lúc {_lanBaoDong115GanNhat!.Value:HH:mm:ss} — bỏ qua gửi lặp (còn {giayConLai}s). Bạn vẫn có thể xem sơ cứu & Thẻ QR bình thường.";
            }

            if (IsDisposed) return;
            HopThoaiCanhBaoYTe.HienKhanCap115(
                this,
                HoSoHienTai,
                statusText,
                TraCuuService.LayTrieuChungNguyHiem());
        }

        public void HienKhoiDau(int tab = 0)
        {
            _tabXacThucCu = -1;
            _idThongBaoChoSauDangNhap = null;
            if (_hienTai is TrangKhoiDau kd)
            {
                kd.ChonTab(tab);
                AcceptButton = kd.NutMacDinh;
                kd.OBatDau?.Focus();
                return;
            }
            Chuyen(new TrangKhoiDau(this, tab, DaDangNhap, HoTenHienTai, TenDangNhapHienTai), 0);
        }

        public void HienDangNhap(string? nhacNho = null, string? tenGoiY = null)
        {
            int tabTruoc = _tabXacThucCu == 1 ? 1 : -1;
            _tabXacThucCu = 0;
            Chuyen(new TrangDangNhap(this, nhacNho, tenGoiY, tabTruoc), 1);
        }

        public void HienDangNhapDeXemThongBao(string idThongBao, string? nhacNho = null)
        {
            _idThongBaoChoSauDangNhap = idThongBao;
            HienDangNhap(nhacNho ?? "Vui lòng đăng nhập để xem chi tiết thông báo từ quản trị viên.");
        }

        public void HienDangKy()
        {
            int tabTruoc = _tabXacThucCu == 0 ? 0 : -1;
            _tabXacThucCu = 1;
            Chuyen(new TrangDangKy(this, tabTruoc), 2);
        }

        public void MoTrangThongBao(string? idThongBao = null)
        {
            _tabXacThucCu = -1;
            Chuyen(new TrangThongBaoHeThong(
                this,
                KhoThongBaoHeThong,
                HoTenHienTai ?? "Người dùng",
                TenDangNhapHienTai,
                idThongBao), 3);
        }

        public void MoTrangTraCuu(
            string? tuKhoa = null,
            string? nhomCoQuan = null,
            PhieuKhaoSatNhanh? tuKhaoSat = null)
        {
            _tabXacThucCu = -1;
            if (tuKhaoSat != null)
                PhieuKhaoSatGanNhat = tuKhaoSat;
            HoSoHienTai.HoTen = HoTenHienTai ?? HoSoHienTai.HoTen;
            Chuyen(new TrangTraCuu(this, tuKhoa, nhomCoQuan, tuKhaoSat), 4);
        }

        public void MoTrangKhaoSatNhanh()
        {
            _tabXacThucCu = -1;
            HoSoHienTai.HoTen = HoTenHienTai ?? HoSoHienTai.HoTen;
            Chuyen(new TrangKhaoSatNhanh(this), 5);
        }

        public void MoTrangChu(string hoTen, string? tenDangNhap = null)
        {
            DaDangNhap = true;
            HoTenHienTai = string.IsNullOrWhiteSpace(hoTen) ? "Người dùng" : hoTen.Trim();
            TenDangNhapHienTai = string.IsNullOrWhiteSpace(tenDangNhap) ? HoTenHienTai : tenDangNhap.Trim();
            HoSoHienTai = (!CheDoCapture && !ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
                ? HoSoSucKhoeTomTat.TaoTrong(HoTenHienTai)
                : HoSoHienTai;
            HoSoHienTai.HoTen = HoTenHienTai;
            _tabXacThucCu = -1;

            if (!CheDoCapture && TcpClientHelper.Shared.DangNoi)
            {
                _heartbeat.Start();
                _ = DongBoDuLieuSauDangNhapAsync();
            }

            if (!string.IsNullOrEmpty(_idThongBaoChoSauDangNhap))
            {
                string idCanMo = _idThongBaoChoSauDangNhap;
                _idThongBaoChoSauDangNhap = null;
                MoTrangThongBao(idCanMo);
                return;
            }

            Chuyen(new TrangKhoiDau(this, 0, daDangNhap: true, HoTenHienTai, TenDangNhapHienTai), 0);
        }

        private async Task DongBoDuLieuSauDangNhapAsync()
        {
            try
            {
                var hsTask = TraCuuService.LayHoSoDeDienSanAsync(HoSoSucKhoeTomTat.TaoTrong(HoTenHienTai));
                var catTask = TraCuuService.NapDanhMucTuServerAsync();
                var tbTask = TraCuuService.TaiThongBaoHeThongAsync();

                await Task.WhenAll(hsTask, catTask, tbTask);
                if (IsDisposed) return;

                var hs = await hsTask;
                var tb = await tbTask;

                void CapNhatUi()
                {
                    if (IsDisposed) return;
                    if (hs.NguonTuServer)
                        HoSoHienTai = hs;
                    if (tb != null && !ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
                        KhoThongBaoHeThong.NapTuServer(tb);
                }

                if (IsHandleCreated) BeginInvoke(new Action(CapNhatUi));
                else CapNhatUi();
            }
            catch
            {
            }
        }

        public void DangXuat(bool guiLenServer = true)
        {
            _heartbeat.Stop();
            if (guiLenServer)
                _ = AppServices.Auth.DangXuatAsync();

            DaDangNhap = false;
            HoTenHienTai = null;
            TenDangNhapHienTai = null;
            _tabXacThucCu = -1;
            _idThongBaoChoSauDangNhap = null;
            _lanBaoDong115GanNhat = null;
            PhieuKhaoSatGanNhat = null;
            HoSoHienTai = ThanhThongBaoHeThong.CheDoDuLieuMauDemo
                ? HoSoSucKhoeTomTat.TaoMauSandbox()
                : HoSoSucKhoeTomTat.TaoTrong();
            Chuyen(new TrangKhoiDau(this, 0, daDangNhap: false), 0);
        }

        internal void MoTrangChuNgayChoCapture(string hoTen, string? tenDangNhap = null)
        {
            DaDangNhap = true;
            HoTenHienTai = string.IsNullOrWhiteSpace(hoTen) ? "Người dùng" : hoTen.Trim();
            TenDangNhapHienTai = string.IsNullOrWhiteSpace(tenDangNhap) ? HoTenHienTai : tenDangNhap.Trim();
            _tabXacThucCu = -1;

            if (!string.IsNullOrEmpty(_idThongBaoChoSauDangNhap))
            {
                string idCanMo = _idThongBaoChoSauDangNhap;
                _idThongBaoChoSauDangNhap = null;
                ChuyenNgayChoCapture(
                    new TrangThongBaoHeThong(this, KhoThongBaoHeThong, HoTenHienTai, TenDangNhapHienTai, idCanMo),
                    3);
                return;
            }

            ChuyenNgayChoCapture(new TrangKhoiDau(this, 0, daDangNhap: true, HoTenHienTai, TenDangNhapHienTai), 0);
        }

        internal void ChuyenNgayChoCapture(UserControl trang, int thuTuMoi)
        {
            _thuTuTrang = thuTuMoi;
            Control? cu = _noiDung.Controls.Count > 0 ? _noiDung.Controls[0] : null;
            trang.Dock = DockStyle.Fill;
            _noiDung.Controls.Add(trang);
            if (cu != null)
            {
                _noiDung.Controls.Remove(cu);
                cu.Dispose();
            }
            _hienTai = trang as ITrang;
            (trang as TrangXacThuc)?.HoanTatChuyenMan();
            AcceptButton = _hienTai?.NutMacDinh;
            Application.DoEvents();
        }

        private void Chuyen(UserControl trang, int thuTuMoi)
        {
            if (IsHandleCreated && InvokeRequired)
                BeginInvoke(new Action(() => ChuyenNgay(trang, thuTuMoi)));
            else
                ChuyenNgay(trang, thuTuMoi);
        }

        private void ChuyenNgay(UserControl trang, int thuTuMoi)
        {
            if (IsDisposed)
            {
                trang.Dispose();
                return;
            }

            int huong = thuTuMoi >= _thuTuTrang ? 1 : -1;
            _thuTuTrang = thuTuMoi;

            void Doi()
            {
                Control? cu = _noiDung.Controls.Count > 0 ? _noiDung.Controls[0] : null;
                trang.Dock = DockStyle.Fill;
                _noiDung.Controls.Add(trang);
                if (cu != null)
                {
                    _noiDung.Controls.Remove(cu);
                    cu.Dispose();
                }
            }

            if (_noiDung.Controls.Count == 0 || !Visible)
            {
                Doi();
                DongBoCuonChoTrang(trang);
                (trang as TrangXacThuc)?.HoanTatChuyenMan();
            }
            else
            {
                HieuUngChuyen.Chay(
                    _noiDung,
                    Doi,
                    huong,
                    khiXong: () => (trang as TrangXacThuc)?.HoanTatChuyenMan(),
                    khiTruocVe: () => DongBoCuonChoTrang(trang));
            }

            _hienTai = trang as ITrang;
            AcceptButton = _hienTai?.NutMacDinh;
            _hienTai?.OBatDau?.Focus();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _hienTai?.OBatDau?.Focus();
            if (ThanhThongBaoHeThong.CheDoDuLieuMauDemo && !CheDoCapture && !_timerPhatDemo.Enabled && _buocPhatDemo == 0)
                _timerPhatDemo.Start();
            if (!CheDoCapture && !ThanhThongBaoHeThong.CheDoDuLieuMauDemo && TcpClientHelper.Shared.DangNoi)
                _ = DongBoThongBaoKhiMoAppAsync();
        }

        private async Task DongBoThongBaoKhiMoAppAsync()
        {
            try
            {
                var tb = await TraCuuService.TaiThongBaoHeThongAsync();
                if (IsDisposed || tb is null) return;
                void ApDung()
                {
                    if (!IsDisposed) KhoThongBaoHeThong.NapTuServer(tb);
                }
                if (IsHandleCreated) BeginInvoke(new Action(ApDung));
                else ApDung();
            }
            catch
            {
            }
        }

        protected override void OnResizeBegin(EventArgs e)
        {
            _dangKeoKichThuoc = true;
            base.OnResizeBegin(e);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (!_dangKeoKichThuoc && !IsDisposed && IsHandleCreated && _hienTai is Control c)
                BeginInvoke(() => DongBoCuonChoTrang(c));
        }

        protected override void OnResizeEnd(EventArgs e)
        {
            _dangKeoKichThuoc = false;
            base.OnResizeEnd(e);
            if (!IsDisposed && IsHandleCreated && _hienTai is Control c)
            {
                BeginInvoke(() =>
                {
                    DongBoCuonChoTrang(c);
                    c.Invalidate(true);
                });
            }
        }

        private static void DongBoCuonChoTrang(Control? root)
        {
            if (root == null || root.IsDisposed) return;
            if (root is KhungCuonMuot km && km.Visible && km.IsHandleCreated)
                km.DongBoThanhCuon();
            foreach (Control child in root.Controls)
                DongBoCuonChoTrang(child);
        }

        // Canh bao y khoa dang TINH (khong nhap nhay, khong vien hong).
        private sealed class DongCanhBaoTinh : Control
        {
            private const string NoiDung =
                "Thông tin chỉ mang tính tham khảo, không thể thay thế chẩn đoán của bác sĩ, " +
                "nếu vấn đề của bạn quan trọng hãy đến các bệnh viện gần nhất.";

            private const TextFormatFlags CoChu =
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

            private bool _dangDo;

            public DongCanhBaoTinh()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                SetStyle(ControlStyles.Selectable, false);
                TabStop = false;
                Dock = DockStyle.Bottom;
                Height = 40;
                BackColor = AppTheme.NenTrang;
                Font = AppTheme.ChuCanhBao;
                AccessibleRole = AccessibleRole.Alert;
                AccessibleName = "Cảnh báo y khoa";
            }

            private void CapNhatCao()
            {
                if (_dangDo || Width <= 0) return;
                int szIc = this.Px(16);
                int wChu = Math.Max(this.Px(140), Width - this.Px(64) - szIc);
                Size sz = TextRenderer.MeasureText(NoiDung, Font, new Size(wChu, int.MaxValue), CoChu);
                int caoMoi = Math.Max(this.Px(40), sz.Height + this.Px(16));
                if (Height != caoMoi)
                {
                    _dangDo = true;
                    try { Height = caoMoi; }
                    finally { _dangDo = false; }
                }
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                CapNhatCao();
            }

            protected override void OnResize(EventArgs e)
            {
                base.OnResize(e);
                CapNhatCao();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(BackColor);

                using (var duongTren = new Pen(AppTheme.Vien, 1f))
                    g.DrawLine(duongTren, 0, 0, Width, 0);

                Color mauChu = AppTheme.CanhBaoDo1;
                int szIc = this.Px(16);
                int gapIc = this.Px(8);
                int wToiDa = Math.Max(this.Px(140), Width - this.Px(48) - szIc - gapIc);
                Size sz = TextRenderer.MeasureText(g, NoiDung, Font, new Size(wToiDa, int.MaxValue), CoChu);

                int wBlock = Math.Min(wToiDa, sz.Width);
                int tong = szIc + gapIc + wBlock;
                int xBlock = Math.Max(this.Px(16), (Width - tong) / 2);
                int yBlock = this.Px(4);
                int hBlock = Height - this.Px(8);

                LucideIcons.Draw(g, LucideIconKind.TriangleAlert,
                    new RectangleF(xBlock, yBlock + (hBlock - szIc) / 2f, szIc, szIc), mauChu, 1.9f);

                var vungChu = new Rectangle(xBlock + szIc + gapIc, yBlock, wBlock + this.Px(4), hBlock);
                TextRenderer.DrawText(g, NoiDung, Font, vungChu, mauChu, CoChu);
            }
        }
    }
}
