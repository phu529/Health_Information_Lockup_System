using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Media;
using System.Security.Cryptography;
using System.Windows.Forms;
using HealthClient.Network;
using HealthClient.Services;
using HealthShared;

namespace HealthClient.UIToiGian
{
    internal interface ICoOverlay
    {
        IEnumerable<Control> OverlayHienThi();
    }

    // Cua so duy nhat cho man hinh Khoi dau (2 trang thai: chua dang nhap / da dang nhap), Dang nhap, Dang ky va Ruot loi.
    internal sealed class FrmVo : Form
    {
        private readonly PanelMuot _noiDung = new();
        private readonly DongCanhBaoTinh _chanTrang = new();
        private readonly System.Windows.Forms.Timer _timerPhatDemo = new() { Interval = 4500 };
        private readonly System.Windows.Forms.Timer _timerKiemTraNhanRoi = new() { Interval = 1000 };
        private readonly HeartbeatClient _heartbeat = new();
        private readonly BoLocHoatDongNguoiDung _boLocHoatDong;
        private int _buocPhatDemo;
        private bool _dangKeoKichThuoc;
        private bool _dangMoDemNguoc;
        private DateTime _hoatDongCuoi = DateTime.Now;
        private DateTime _kiemTraNhacCuoi = DateTime.MinValue;
        private bool _daGhiThongBaoDangNhapPhienNay;
        private bool _daNhacPinPhienNay;
        private bool _daNhacHoSoPhienNay;

        internal bool DangKeoKichThuoc => _dangKeoKichThuoc;
        private ITrang? _hienTai;
        private int _thuTuTrang;
        private int _tabXacThucCu = -1;
        private string? _idThongBaoChoSauDangNhap;
        private DateTime? _lanBaoDong115GanNhat;
        private byte[]? _sessionPwdSalt;
        private byte[]? _sessionPwdHash;

        public bool DaDangNhap { get; private set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool CheDoCapture { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool CheDoXemTruocGiaoDien { get; set; }
        internal bool LaCheDoGiaoDienThuan => CheDoCapture || CheDoXemTruocGiaoDien;
        public string? HoTenHienTai { get; private set; }
        public string? TenDangNhapHienTai { get; private set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal string? EmailHienTai { get; set; }
        public string VaiTroHienTai { get; private set; } = "User";
        public int UserIdHienTai { get; private set; }
        public bool DaXacThucCongQuanTri { get; private set; }
        public bool LaContentAdmin => DaXacThucCongQuanTri && string.Equals(VaiTroHienTai, "ContentAdmin", StringComparison.OrdinalIgnoreCase);
        public bool LaSystemAdmin => DaXacThucCongQuanTri && string.Equals(VaiTroHienTai, "SystemAdmin", StringComparison.OrdinalIgnoreCase);
        public bool CoQuyenQuanTri => LaContentAdmin || LaSystemAdmin;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ChiPhienNay { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SoPhutTuDangXuat
        {
            get => CauHinhCucBo.DocSoPhutTuDangXuat();
            set => CauHinhCucBo.LuuSoPhutTuDangXuat(value);
        }

        internal NewLoginAlertPayload? CanhBaoDangNhapMoi { get; private set; }
        public event Action<NewLoginAlertPayload?>? CanhBaoDangNhapMoiThayDoi;
        internal event Action<bool>? TrangThaiBacSiServerThayDoi;
        internal event Action? CatalogServerThayDoi;

        internal KhoThongBaoHeThong KhoThongBaoHeThong { get; } = new(ThanhThongBaoHeThong.CheDoDuLieuMauDemo);
        internal KhoThongBaoCaNhan KhoThongBaoCaNhan { get; } = new(ThanhThongBaoHeThong.CheDoDuLieuMauDemo);
        internal TraCuuClientService TraCuuService { get; } = new();
        internal UserProfileHistoryService ProfileHistoryService { get; } = new();
        internal SessionClientService SessionService { get; } = new();
        internal KhoNhacTaiKham KhoNhacTaiKham { get; } = new(ThanhThongBaoHeThong.CheDoDuLieuMauDemo);
        internal KhoTramTruc115 KhoTramTruc115 { get; } = new(ThanhThongBaoHeThong.CheDoDuLieuMauDemo);
        internal KhoBaoLoiHoTro KhoBaoLoiHoTro { get; } = new(ThanhThongBaoHeThong.CheDoDuLieuMauDemo);
        internal KhoFaqHeThong KhoFaqHeThong { get; } = new();
        internal KhoChatBacSi KhoChatBacSi { get; } = new(ThanhThongBaoHeThong.CheDoDuLieuMauDemo);
        internal KhoGocSucKhoe KhoGocSucKhoe { get; } = new();
        internal SupportAdminClientService SupportAdminService { get; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal PhieuKhaoSatNhanh? PhieuKhaoSatGanNhat { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal HoSoSucKhoeTomTat HoSoHienTai { get; set; } = ThanhThongBaoHeThong.CheDoDuLieuMauDemo
            ? HoSoSucKhoeTomTat.TaoMauXemTruoc()
            : HoSoSucKhoeTomTat.TaoTrong();
        internal TrangKhoiDau? TrangKhoiDauHienTai => _hienTai as TrangKhoiDau;
        internal TrangThongBaoHeThong? TrangThongBaoHienTai => _hienTai as TrangThongBaoHeThong;
        internal TrangTraCuu? TrangTraCuuHienTai => _hienTai as TrangTraCuu;
        internal TrangKhaoSatNhanh? TrangKhaoSatHienTai => _hienTai as TrangKhaoSatNhanh;

        internal IEnumerable<Control> OverlayHienThiHienTai()
        {
            if (_hienTai is TrangKhoiDau kd) return kd.OverlayHienThi();
            if (_hienTai is TrangTraCuu tc) return tc.OverlayHienThi();
            if (_hienTai is TrangKhaoSatNhanh ks) return ks.OverlayHienThi();
            if (_hienTai is ICoOverlay ov) return ov.OverlayHienThi();
            return Array.Empty<Control>();
        }

        public FrmVo()
        {
            SupportAdminService = new SupportAdminClientService(KhoBaoLoiHoTro);
            _boLocHoatDong = new BoLocHoatDongNguoiDung(() => _hoatDongCuoi = DateTime.Now);

            Text = "Hệ thống tra cứu sức khỏe";
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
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
            typeof(Control).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(_noiDung, true);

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

            _timerKiemTraNhanRoi.Tick += (_, _) => KiemTraNhanRoiVaNhacLich();
            _timerKiemTraNhanRoi.Start();
            Application.AddMessageFilter(_boLocHoatDong);

            TcpClientHelper.Shared.ServerPushReceived += OnServerPushReceived;
            KhoThongBaoHeThong.CoTinMoi += OnThongBaoHeThongMoi;
            AppTheme.GiaoDienThayDoi += OnGiaoDienThayDoi;
            CauHinhCucBo.MaPinThayDoi += OnMaPinThayDoi;

            HienKhoiDau();
        }

        private void OnThongBaoHeThongMoi(DuLieuThongBaoHeThong tin)
        {
            if (IsDisposed || CheDoCapture || !DaDangNhap) return;
            if (CauHinhCucBo.ChoPhepThongBaoLoai(TenDangNhapHienTai, tin.Loai.ToString()))
                TrinhPhatAmThanh.PhatThongBao(CheDoCapture);
        }

        private void OnMaPinThayDoi(string username)
        {
            if (IsDisposed || string.IsNullOrWhiteSpace(username)) return;
            if (CauHinhCucBo.DaCoMaPinAdmin(username))
                KhoThongBaoCaNhan.XoaTheoMaHanhDong(username, "TAO_MA_PIN");
        }

        private void OnGiaoDienThayDoi()
        {
            if (IsDisposed || !IsHandleCreated) return;
            CapNhatNenDeQuy(this);
            Invalidate(true);
            Update();
        }

        private static void CapNhatNenDeQuy(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is TheBoGocPanel card)
                {
                    if (card.MauNen.R >= 245 && card.MauNen.G >= 242 && card.MauNen.B >= 235)
                        card.MauNen = AppTheme.NenTrang;
                    if (card.MauVien.R >= 100)
                        card.MauVien = AppTheme.Vien;
                }
                else if (c is UserControl || c is KhungCuonMuot || c is PanelMuot ||
                         (c is Panel && c is not HealthClient.UI.INenChoCon))
                {
                    Color bc = c.BackColor;
                    if (bc != Color.Transparent && bc.R >= 230 && bc.G >= 230 && bc.B >= 225)
                    {
                        c.BackColor = (bc.R >= 252 && bc.G >= 250 && bc.B >= 244)
                            ? AppTheme.NenTrang
                            : AppTheme.Nen;
                    }
                }
                if (c.HasChildren)
                    CapNhatNenDeQuy(c);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Application.RemoveMessageFilter(_boLocHoatDong);
                TcpClientHelper.Shared.ServerPushReceived -= OnServerPushReceived;
                KhoThongBaoHeThong.CoTinMoi -= OnThongBaoHeThongMoi;
                AppTheme.GiaoDienThayDoi -= OnGiaoDienThayDoi;
                CauHinhCucBo.MaPinThayDoi -= OnMaPinThayDoi;
                _heartbeat.Dispose();
                _timerPhatDemo.Stop();
                _timerPhatDemo.Dispose();
                _timerKiemTraNhanRoi.Stop();
                _timerKiemTraNhanRoi.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DaDangNhap && !CheDoCapture && ChiPhienNay)
            {
                CauHinhCucBo.XoaThongTinPhienTam();
                TcpClientHelper.Shared.NgatKetNoi();
            }
            base.OnFormClosing(e);
        }

        public void XoaCanhBaoDangNhapMoi()
        {
            CanhBaoDangNhapMoi = null;
            CanhBaoDangNhapMoiThayDoi?.Invoke(null);
        }

        internal void DatCanhBaoDangNhapMoiMauChoCapture(NewLoginAlertPayload? alert)
        {
            CanhBaoDangNhapMoi = alert;
            CanhBaoDangNhapMoiThayDoi?.Invoke(alert);
        }

        public void DatLaiBoDemNhanRoi() => _hoatDongCuoi = DateTime.Now;

        internal void KiemTraNhacTaiKhamDenHan()
        {
            if (IsDisposed || !DaDangNhap || CheDoCapture || CoQuyenQuanTri || string.IsNullOrWhiteSpace(TenDangNhapHienTai))
                return;

            KhoNhacTaiKham.DongBoNeuCoThayDoiTuBenNgoai();
            KhoThongBaoCaNhan.DongBoNeuCoThayDoiTuBenNgoai();

            if (!CauHinhCucBo.DocTuyChonThongBao(TenDangNhapHienTai).NhacTaiKham)
                return;

            DateTime now = DateTime.Now;
            var denHan = KhoNhacTaiKham.LayNhacCanThongBaoTheoUser(TenDangNhapHienTai, now);
            if (denHan.Count == 0) return;

            TrinhPhatAmThanh.PhatThongBao(CheDoCapture);
            foreach (var (n, quaGio) in denHan)
            {
                string nguon = KhoNhacTaiKham.LaDoBacSiDat(n.NguonTao) && !string.IsNullOrWhiteSpace(n.TenBacSi)
                    ? $" (do {n.TenBacSi} đặt)"
                    : string.Empty;
                string tieuDe = quaGio
                    ? $"Đã quá giờ lịch tái khám: {n.TieuDe}"
                    : $"Đã đến giờ tái khám: {n.TieuDe}";
                string noiDung = quaGio
                    ? $"Đã quá giờ lịch tái khám: {n.TieuDe} (hẹn lúc {n.ThoiGian:HH:mm dd/MM}) — {n.DiaDiem}{nguon}. Vui lòng kiểm tra và cập nhật trạng thái lịch hẹn."
                    : $"Đã đến giờ tái khám: {n.TieuDe} — {n.DiaDiem} (lúc {n.ThoiGian:HH:mm dd/MM}){nguon}. Vui lòng chuẩn bị sổ khám và thẻ QR y tế.";

                KhoThongBaoCaNhan.Them(
                    TenDangNhapHienTai!,
                    LoaiThongBaoCaNhan.DenGioTaiKham,
                    tieuDe,
                    noiDung,
                    n.TenBacSi,
                    now,
                    n.Id,
                    quaGio);
            }
        }

        private static bool HoSoThieuThongTinChinh(HoSoSucKhoeTomTat? hs, HoSoKhanCapUserItem? kc)
        {
            static bool CoGiaTri(string? s) =>
                !string.IsNullOrWhiteSpace(s) &&
                !string.Equals(s.Trim(), "Chưa có dữ liệu", StringComparison.OrdinalIgnoreCase);

            bool coNhomMau = CoGiaTri(hs?.NhomMau) || CoGiaTri(kc?.NhomMau);
            bool coDiUng = CoGiaTri(hs?.DiUngThuoc) || CoGiaTri(kc?.DiUng);
            bool coBenhNen = CoGiaTri(hs?.BenhNen) || CoGiaTri(kc?.BenhNen);
            return !coNhomMau && !coDiUng && !coBenhNen;
        }

        internal void KiemTraNhacThietLapSauDangNhap(bool kiemTraHoSo = true)
        {
            if (IsDisposed || !DaDangNhap || CheDoCapture || string.IsNullOrWhiteSpace(TenDangNhapHienTai))
                return;

            string user = TenDangNhapHienTai!;
            bool coThongBaoMoi = false;

            // 1. Nhac tao ma PIN 6 so cho ca 3 vai tro (User, ContentAdmin, SystemAdmin)
            if (CauHinhCucBo.DaCoMaPinAdmin(user))
            {
                KhoThongBaoCaNhan.XoaTheoMaHanhDong(user, "TAO_MA_PIN");
            }
            else if (!_daNhacPinPhienNay)
            {
                _daNhacPinPhienNay = true;
                if (!KhoThongBaoCaNhan.CoMaHanhDong(user, "TAO_MA_PIN"))
                {
                    KhoThongBaoCaNhan.Them(
                        user,
                        LoaiThongBaoCaNhan.BaoMatThietBi,
                        "Thiết lập mã PIN 6 số bảo vệ tài khoản",
                        "Hãy thiết lập mã PIN 6 số để bảo vệ màn hình khi rời máy và mở khóa nhanh không làm gián đoạn phiên làm việc.",
                        null,
                        DateTime.Now,
                        null,
                        false,
                        "TAO_MA_PIN");
                    coThongBaoMoi = true;
                }
            }

            // 2. Nhac khai bao Ho so suc khoe (chi danh rieng cho User)
            if (kiemTraHoSo && !CoQuyenQuanTri)
            {
                var kc = KhoHoSoKhanCapUser.LayHoSo(user);
                if (!HoSoThieuThongTinChinh(HoSoHienTai, kc))
                {
                    KhoThongBaoCaNhan.XoaTheoMaHanhDong(user, "CAP_NHAT_HO_SO");
                }
                else if (!_daNhacHoSoPhienNay)
                {
                    _daNhacHoSoPhienNay = true;
                    if (!KhoThongBaoCaNhan.CoMaHanhDong(user, "CAP_NHAT_HO_SO"))
                    {
                        KhoThongBaoCaNhan.Them(
                            user,
                            LoaiThongBaoCaNhan.HoSoSucKhoe,
                            "Cập nhật hồ sơ sức khỏe cá nhân",
                            "Cập nhật hồ sơ sức khỏe để đối chiếu dị ứng thuốc và tạo thẻ QR cấp cứu khi cần hỗ trợ y tế.",
                            null,
                            DateTime.Now,
                            null,
                            false,
                            "CAP_NHAT_HO_SO");
                        coThongBaoMoi = true;
                    }
                }
            }

            if (coThongBaoMoi)
                TrinhPhatAmThanh.PhatThongBao(CheDoCapture);
        }

        internal void DongBoNhacHoSoSauKhiLuu()
        {
            if (IsDisposed || !DaDangNhap || CoQuyenQuanTri || string.IsNullOrWhiteSpace(TenDangNhapHienTai))
                return;
            var kc = KhoHoSoKhanCapUser.LayHoSo(TenDangNhapHienTai);
            if (!HoSoThieuThongTinChinh(HoSoHienTai, kc))
                KhoThongBaoCaNhan.XoaTheoMaHanhDong(TenDangNhapHienTai, "CAP_NHAT_HO_SO");
        }

        internal void GhiNhanSuKienBaoMatCucBo(string tieuDe, string noiDung)
        {
            if (IsDisposed || !DaDangNhap || CheDoCapture || string.IsNullOrWhiteSpace(TenDangNhapHienTai))
                return;
            if (!CauHinhCucBo.DocTuyChonThongBao(TenDangNhapHienTai).CanhBaoBaoMat)
                return;
            KhoThongBaoCaNhan.Them(
                TenDangNhapHienTai!,
                LoaiThongBaoCaNhan.BaoMatThietBi,
                tieuDe,
                noiDung,
                null,
                DateTime.Now);
            TrinhPhatAmThanh.PhatThongBao(CheDoCapture);
        }

        private void KiemTraNhanRoiVaNhacLich()
        {
            if (IsDisposed || !DaDangNhap || CheDoCapture || !Visible) return;

            DateTime now = DateTime.Now;
            if ((LaCheDoGiaoDienThuan ||
                 SupportAdminClientService.DaBietCoHoTro("REMINDER_LIST") ||
                 SupportAdminClientService.DaBietCoHoTro("REMINDER_CREATE")) &&
                (now - _kiemTraNhacCuoi).TotalSeconds >= 5)
            {
                _kiemTraNhacCuoi = now;
                KiemTraNhacTaiKhamDenHan();
            }

            if (_dangMoDemNguoc) return;
            if ((now - _hoatDongCuoi).TotalMinutes >= Math.Max(1, SoPhutTuDangXuat))
            {
                _dangMoDemNguoc = true;
                try
                {
                    bool khoaBangPin = !string.IsNullOrWhiteSpace(TenDangNhapHienTai) &&
                                       CauHinhCucBo.DaCoMaPinAdmin(TenDangNhapHienTai) &&
                                       CauHinhCucBo.DocKhoaManHinhKhiHetGio(TenDangNhapHienTai, VaiTroHienTai);
                    bool tiepTuc = HopThoaiDemNguocDangXuat.HienDemNguoc(this, SoPhutTuDangXuat, khoaBangPin);
                    if (IsDisposed) return;
                    if (tiepTuc)
                    {
                        _hoatDongCuoi = DateTime.Now;
                    }
                    else if (khoaBangPin)
                    {
                        KhoaManHinhBangPin();
                    }
                    else
                    {
                        DangXuat(guiLenServer: true);
                        HienDangNhap("Phiên đã tự đăng xuất do không hoạt động.");
                    }
                }
                finally
                {
                    _dangMoDemNguoc = false;
                }
            }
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
                    {
                        KhoThongBaoHeThong.ThemTuServerPush(item);
                        if (CauHinhCucBo.ChoPhepThongBaoLoai(TenDangNhapHienTai, item.Loai))
                            TrinhPhatAmThanh.PhatThongBao(CheDoCapture);
                    }
                }
                catch { }
            }
            else if (string.Equals(push.Command, "BROADCAST_DELETED_PUSH", StringComparison.OrdinalIgnoreCase) &&
                     !string.IsNullOrWhiteSpace(push.Payload))
            {
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(push.Payload);
                    var root = doc.RootElement;
                    long tbId = root.TryGetProperty("ThongBaoId", out var pTb) && pTb.TryGetInt64(out var parsedId) ? parsedId : 0;
                    string idStr = root.TryGetProperty("Id", out var pId) ? (pId.GetString() ?? string.Empty) : string.Empty;
                    if (string.IsNullOrWhiteSpace(idStr) && tbId > 0) idStr = $"srv-{tbId}";
                    string tieuDe = root.TryGetProperty("TieuDe", out var pTd) ? (pTd.GetString() ?? string.Empty) : string.Empty;
                    KhoThongBaoHeThong.DanhDauDaBiGo(idStr, tieuDe);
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
                        if (!CauHinhCucBo.DocTuyChonThongBao(TenDangNhapHienTai).CanhBaoBaoMat)
                            return;
                        CanhBaoDangNhapMoi = alert;
                        CanhBaoDangNhapMoiThayDoi?.Invoke(alert);
                        DateTime local = UserProfileHistoryService.ChuanHoaGioDiaPhuong(alert.ThoiGian);
                        KhoThongBaoCaNhan.Them(
                            TenDangNhapHienTai ?? string.Empty,
                            LoaiThongBaoCaNhan.BaoMatThietBi,
                            $"Phát hiện đăng nhập mới từ {alert.TenMay} ({alert.DiaChiIP})",
                            $"Tài khoản của bạn vừa đăng nhập trên thiết bị {alert.TenMay} (IP: {alert.DiaChiIP}) lúc {local:HH:mm:ss dd/MM/yyyy}. Nếu không phải bạn, hãy vào Cài đặt → Thiết bị đăng nhập hoặc đổi mật khẩu qua OTP ngay.",
                            null,
                            DateTime.Now);
                        TrinhPhatAmThanh.PhatThongBao(CheDoCapture);
                    }
                }
                catch { }
            }
            else if (string.Equals(push.Command, LookupCommands.EmergencyPush, StringComparison.OrdinalIgnoreCase) &&
                     !string.IsNullOrWhiteSpace(push.Payload))
            {
                try
                {
                    var ep = ProtocolHelper.DeserializeData<EmergencyPushPayload>(push.Payload);
                    if (ep != null)
                    {
                        KhoTramTruc115.ThemTuPush(ep);
                        if (LaSystemAdmin)
                        {
                            if (!string.IsNullOrWhiteSpace(TenDangNhapHienTai))
                            {
                                KhoThongBaoCaNhan.Them(
                                    TenDangNhapHienTai,
                                    LoaiThongBaoCaNhan.KhanCap115,
                                    $"BÁO ĐỘNG KHẨN CẤP 115 từ {ep.HoTen} (@{ep.TenDangNhap})",
                                    $"Triệu chứng: {ep.TrieuChung} (Mức {ep.Muc}) · Mở Trạm trực 115 để xử lý ngay.",
                                    thoiGian: UserProfileHistoryService.ChuanHoaGioDiaPhuong(ep.ThoiGian),
                                    maHanhDong: "MO_TRAM_115",
                                    fixedId: $"pn-emer-new-{ep.AlertId}");
                            }
                            if (!CheDoCapture)
                                TrinhPhatAmThanh.PhatCanhBao115(CheDoCapture);
                        }
                    }
                }
                catch { }
            }
            else if (string.Equals(push.Command, LookupCommands.ChatRecv, StringComparison.OrdinalIgnoreCase) &&
                     !string.IsNullOrWhiteSpace(push.Payload))
            {
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(push.Payload);
                    var root = doc.RootElement;
                    long? msgId = root.TryGetProperty("TinNhanId", out var pId) && pId.ValueKind == System.Text.Json.JsonValueKind.Number
                        ? pId.GetInt64()
                        : null;
                    int docId = root.TryGetProperty("DoctorId", out var pDoc) ? pDoc.GetInt32() : 99;
                    string ck = root.TryGetProperty("ChuyenKhoa", out var pCk) ? (pCk.GetString() ?? "Tư vấn chung") : "Tư vấn chung";
                    int uid = root.TryGetProperty("UserId", out var pUid) && pUid.ValueKind == System.Text.Json.JsonValueKind.Number ? pUid.GetInt32() : 0;
                    string uname = root.TryGetProperty("TenDangNhap", out var pUn) ? (pUn.GetString() ?? string.Empty) : string.Empty;
                    string hoTen = root.TryGetProperty("HoTen", out var pHt) ? (pHt.GetString() ?? uname) : uname;
                    string sender = root.TryGetProperty("NguoiGui", out var pSender) ? (pSender.GetString() ?? "Bác sĩ tư vấn") : "Bác sĩ tư vấn";
                    string content = root.TryGetProperty("NoiDung", out var pNd) ? (pNd.GetString() ?? string.Empty) : string.Empty;
                    bool laBenhNhan = root.TryGetProperty("LaBenhNhan", out var pBn) && pBn.GetBoolean();
                    DateTime tg = root.TryGetProperty("ThoiGian", out var pTg) && pTg.TryGetDateTime(out var dt) ? dt : DateTime.Now;
                    PhieuKhaoSatNhanh? phieu = null;
                    if (root.TryGetProperty("PhieuKhaoSat", out var pKs) && pKs.ValueKind == System.Text.Json.JsonValueKind.Object)
                    {
                        var dto = ProtocolHelper.DeserializeData<QuickSurveyDto>(pKs.GetRawText());
                        if (dto != null) phieu = SupportAdminClientService.ChuyenQuickSurvey(dto);
                    }

                    if (!string.IsNullOrWhiteSpace(content))
                    {
                        KhoChatBacSi.ThemHoacCapNhatTinServer(
                            msgId, docId, ck, uid, uname, hoTen, sender, laBenhNhan, content, tg, false, phieu);

                        if (!laBenhNhan && !LaContentAdmin && !LaSystemAdmin)
                        {
                            string uTarget = string.IsNullOrWhiteSpace(uname) ? (TenDangNhapHienTai ?? string.Empty) : uname;
                            if (!string.IsNullOrWhiteSpace(uTarget) &&
                                string.Equals(uTarget, TenDangNhapHienTai, StringComparison.OrdinalIgnoreCase))
                            {
                                KhoThongBaoCaNhan.Them(
                                    uTarget,
                                    LoaiThongBaoCaNhan.TinNhanTuVan,
                                    $"Phản hồi tư vấn từ {sender}",
                                    content,
                                    tenBacSi: sender,
                                    thoiGian: UserProfileHistoryService.ChuanHoaGioDiaPhuong(tg),
                                    maHanhDong: $"MO_CHAT_USER:{docId}",
                                    fixedId: msgId.HasValue ? $"pn-chat-rep-{msgId.Value}" : null);
                            }
                        }
                        else if (laBenhNhan && LaContentAdmin && !string.IsNullOrWhiteSpace(TenDangNhapHienTai))
                        {
                            if (CauHinhCucBo.DocTuyChonThongBao(TenDangNhapHienTai).TinNhanTuVanMoi)
                            {
                                KhoThongBaoCaNhan.Them(
                                    TenDangNhapHienTai,
                                    LoaiThongBaoCaNhan.TinNhanTuVan,
                                    $"Tin nhắn tư vấn mới từ {hoTen}",
                                    $"Chuyên khoa {ck}: {content}",
                                    thoiGian: UserProfileHistoryService.ChuanHoaGioDiaPhuong(tg),
                                    maHanhDong: $"MO_CHAT:{uname}:{docId}",
                                    fixedId: msgId.HasValue ? $"pn-chat-in-{msgId.Value}" : null);
                            }
                        }

                        bool phatChuong = (!laBenhNhan && !LaContentAdmin) ||
                                          (laBenhNhan && (LaContentAdmin || LaSystemAdmin) && CauHinhCucBo.DocTuyChonThongBao(TenDangNhapHienTai).TinNhanTuVanMoi);
                        if (phatChuong)
                            TrinhPhatAmThanh.PhatThongBao(CheDoCapture);
                    }
                }
                catch { }
            }
            else if (string.Equals(push.Command, "DOCTOR_STATUS_PUSH", StringComparison.OrdinalIgnoreCase) &&
                     !string.IsNullOrWhiteSpace(push.Payload))
            {
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(push.Payload);
                    int doctorId = doc.RootElement.TryGetProperty("DoctorId", out var pDid) &&
                                   pDid.ValueKind == System.Text.Json.JsonValueKind.Number
                        ? pDid.GetInt32()
                        : 0;
                    bool dangRanh = !doc.RootElement.TryGetProperty("DangRanh", out var pDr) || pDr.GetBoolean();
                    TraCuuService.CapNhatTrangThaiBacSiHeThong(dangRanh, doctorId);
                    KhoChatBacSi.TrangThaiBacSiCuaToiRanh = doctorId <= 0
                        ? dangRanh
                        : TraCuuService.LayTatCaBacSi().Any(b => b.LaBacSiAoHeThong && b.DangRanh);
                    TrangThaiBacSiServerThayDoi?.Invoke(dangRanh);
                }
                catch { }
            }
            else if (string.Equals(push.Command, "REMINDER_PUSH", StringComparison.OrdinalIgnoreCase) &&
                     !string.IsNullOrWhiteSpace(push.Payload))
            {
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(push.Payload);
                    var root = doc.RootElement;
                    string action = root.TryGetProperty("Action", out var pAct) ? (pAct.GetString() ?? "Create") : "Create";
                    if (root.TryGetProperty("Item", out var pItem) && pItem.ValueKind == System.Text.Json.JsonValueKind.Object)
                    {
                        var item = System.Text.Json.JsonSerializer.Deserialize<LichNhacTaiKhamItem>(pItem.GetRawText());
                        if (item != null)
                        {
                            KhoNhacTaiKham.ApDungPushTuServer(action, item);
                            bool laLichBsDat = KhoNhacTaiKham.LaDoBacSiDat(item.NguonTao);
                            bool laSuKienThongBaoBs = string.Equals(action, "Create", StringComparison.OrdinalIgnoreCase)
                                || string.Equals(action, "Update", StringComparison.OrdinalIgnoreCase)
                                || string.Equals(action, "Cancel", StringComparison.OrdinalIgnoreCase);
                            if (laLichBsDat && laSuKienThongBaoBs &&
                                string.Equals(item.UserTenDangNhap, TenDangNhapHienTai, StringComparison.OrdinalIgnoreCase) &&
                                !string.Equals(item.CreatedByUsername, TenDangNhapHienTai, StringComparison.OrdinalIgnoreCase))
                            {
                                string tenBs = string.IsNullOrWhiteSpace(item.TenBacSi) ? "Bác sĩ tư vấn" : item.TenBacSi;
                                string diaDiem = string.IsNullOrWhiteSpace(item.DiaDiem) ? "Theo lịch hẹn phòng khám" : item.DiaDiem;
                                DateTime tgLocal = UserProfileHistoryService.ChuanHoaGioDiaPhuong(item.ThoiGian);
                                string tieuDe = action switch
                                {
                                    "Cancel" => $"Bác sĩ đã hủy lịch tái khám: {item.TieuDe}",
                                    "Update" => $"Bác sĩ đổi giờ tái khám: {item.TieuDe}",
                                    _ => $"Bác sĩ đặt lịch tái khám: {item.TieuDe}"
                                };
                                string noiDung = string.Equals(action, "Cancel", StringComparison.OrdinalIgnoreCase)
                                    ? $"Bác sĩ phụ trách: {tenBs}\nLịch hẹn vào {tgLocal:dd/MM/yyyy HH:mm} tại {diaDiem} đã được hủy."
                                    : $"Bác sĩ phụ trách: {tenBs}\nThời gian hẹn: {tgLocal:dd/MM/yyyy HH:mm}\nĐịa điểm: {diaDiem}";
                                KhoThongBaoCaNhan.Them(
                                    item.UserTenDangNhap,
                                    LoaiThongBaoCaNhan.LichNhacMoi,
                                    tieuDe,
                                    noiDung,
                                    tenBacSi: tenBs,
                                    thoiGian: DateTime.Now,
                                    reminderId: item.Id);
                                TrinhPhatAmThanh.PhatThongBao(CheDoCapture);
                            }
                        }
                    }
                }
                catch { }
            }
            else if ((string.Equals(push.Command, "SUPPORT_PUSH", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(push.Command, "SUPPORT_UPDATE_PUSH", StringComparison.OrdinalIgnoreCase)) &&
                     !string.IsNullOrWhiteSpace(push.Payload))
            {
                try
                {
                    var ticket = System.Text.Json.JsonSerializer.Deserialize<BaoLoiHoTroItem>(push.Payload);
                    if (ticket != null)
                    {
                        KhoBaoLoiHoTro.ThemHoacCapNhatTuServer(ticket);
                        if (string.Equals(push.Command, "SUPPORT_PUSH", StringComparison.OrdinalIgnoreCase) &&
                            LaSystemAdmin && !string.IsNullOrWhiteSpace(TenDangNhapHienTai))
                        {
                            var prefs = CauHinhCucBo.DocTuyChonThongBao(TenDangNhapHienTai);
                            bool laCapQuyen = ticket.PhanLoai.Contains("quyền", StringComparison.OrdinalIgnoreCase);
                            bool choPhep = laCapQuyen ? prefs.YeuCauCapQuyenMoi : prefs.BaoLoiHoTroMoi;
                            if (choPhep)
                            {
                                KhoThongBaoCaNhan.Them(
                                    TenDangNhapHienTai,
                                    LoaiThongBaoCaNhan.BaoLoiHoTro,
                                    $"Báo lỗi / Góp ý mới từ @{ticket.NguoiGui}",
                                    $"{ticket.PhanLoai}: {ticket.MoTa}",
                                    thoiGian: UserProfileHistoryService.ChuanHoaGioDiaPhuong(ticket.ThoiGian),
                                    maHanhDong: "MO_HO_TRO",
                                    fixedId: $"pn-supp-new-{ticket.Id}");
                                if (!CheDoCapture)
                                    TrinhPhatAmThanh.PhatThongBao(CheDoCapture);
                            }
                        }
                    }
                }
                catch { }
            }
            else if (string.Equals(push.Command, "EMERGENCY_UPDATE_PUSH", StringComparison.OrdinalIgnoreCase) &&
                     !string.IsNullOrWhiteSpace(push.Payload))
            {
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(push.Payload);
                    var root = doc.RootElement;
                    long alertId = root.TryGetProperty("AlertId", out var pId) ? pId.GetInt64() : 0;
                    bool daXuLy = root.TryGetProperty("DaXuLy", out var pXl) && pXl.GetBoolean();
                    string? phanHoi = root.TryGetProperty("PhanHoiAdmin", out var pPh) ? pPh.GetString() : null;
                    DateTime? tgPhanHoi = root.TryGetProperty("ThoiGianPhanHoi", out var pTg) && pTg.TryGetDateTime(out var dt)
                        ? dt
                        : null;
                    if (alertId > 0)
                        KhoTramTruc115.ApDungCapNhatServer(alertId, daXuLy, phanHoi, tgPhanHoi);
                }
                catch { }
            }
            else if (string.Equals(push.Command, "PERSONAL_NOTICE_PUSH", StringComparison.OrdinalIgnoreCase) &&
                     !string.IsNullOrWhiteSpace(push.Payload))
            {
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(push.Payload);
                    var root = doc.RootElement;
                    string targetUser = root.TryGetProperty("TargetUsername", out var pTu) ? (pTu.GetString() ?? string.Empty) : string.Empty;
                    if (string.IsNullOrWhiteSpace(TenDangNhapHienTai) ||
                        !string.Equals(targetUser, TenDangNhapHienTai, StringComparison.OrdinalIgnoreCase))
                        return;
                    string loaiStr = root.TryGetProperty("Loai", out var pLo) ? (pLo.GetString() ?? "HoSoSucKhoe") : "HoSoSucKhoe";
                    if (!Enum.TryParse<LoaiThongBaoCaNhan>(loaiStr, true, out var loai))
                        loai = LoaiThongBaoCaNhan.HoSoSucKhoe;
                    string tieuDe = root.TryGetProperty("TieuDe", out var pTd) ? (pTd.GetString() ?? "Thông báo cá nhân") : "Thông báo cá nhân";
                    string noiDung = root.TryGetProperty("NoiDung", out var pNd) ? (pNd.GetString() ?? string.Empty) : string.Empty;
                    string? tenBs = root.TryGetProperty("TenBacSi", out var pBs) ? pBs.GetString() : null;
                    string? maAct = root.TryGetProperty("MaHanhDong", out var pAct) ? pAct.GetString() : null;
                    DateTime tg = root.TryGetProperty("ThoiGian", out var pTg) && pTg.TryGetDateTime(out var dt)
                        ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(dt)
                        : DateTime.Now;
                    long? remId = root.TryGetProperty("ReminderId", out var pRid) && pRid.ValueKind == System.Text.Json.JsonValueKind.Number
                        ? pRid.GetInt64()
                        : null;
                    if (!string.IsNullOrWhiteSpace(tieuDe))
                    {
                        KhoThongBaoCaNhan.Them(targetUser, loai, tieuDe, noiDung, tenBs, tg, remId, maHanhDong: maAct);
                        TrinhPhatAmThanh.PhatThongBao(CheDoCapture);
                    }
                }
                catch { }
            }
            else if (string.Equals(push.Command, "HEALTH_CORNER_PUSH", StringComparison.OrdinalIgnoreCase) &&
                     !string.IsNullOrWhiteSpace(push.Payload))
            {
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(push.Payload);
                    var root = doc.RootElement;
                    string action = root.TryGetProperty("Action", out var pAct) ? (pAct.GetString() ?? string.Empty) : string.Empty;
                    if (string.Equals(action, "Delete", StringComparison.OrdinalIgnoreCase))
                    {
                        long artId = root.TryGetProperty("ArticleId", out var pId) ? pId.GetInt64() : 0;
                        string title = root.TryGetProperty("Title", out var pTitle) ? (pTitle.GetString() ?? string.Empty) : string.Empty;
                        if (artId > 0) KhoGocSucKhoe.DanhDauDaBiGoTuServer(artId, title);
                        if (!string.IsNullOrWhiteSpace(title))
                            KhoThongBaoHeThong.DanhDauDaBiGoTheoTieuDe($"Bài viết mới Góc sức khỏe: {title}");
                    }
                    else if (root.TryGetProperty("Article", out var pArt) && pArt.ValueKind == System.Text.Json.JsonValueKind.Object)
                    {
                        var art = System.Text.Json.JsonSerializer.Deserialize<HealthCornerArticle>(pArt.GetRawText());
                        if (art != null) KhoGocSucKhoe.UpsertTuServer(art);
                    }
                }
                catch { }
            }
            else if (string.Equals(push.Command, "CATALOG_UPDATED_PUSH", StringComparison.OrdinalIgnoreCase))
            {
                _ = Task.Run(async () =>
                {
                    bool ok = await TraCuuService.NapDanhMucTuServerAsync(KhoFaqHeThong);
                    if (ok && !IsDisposed && IsHandleCreated)
                        BeginInvoke(new Action(() => CatalogServerThayDoi?.Invoke()));
                });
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
                    bool laHaCap = lyDo.Contains("hạ cấp", StringComparison.OrdinalIgnoreCase);
                    string tieuDe = laHaCap ? "Tài khoản đã bị hạ cấp" : "Phiên đăng nhập đã kết thúc";
                    DangXuat(guiLenServer: false, moDangNhap: true);
                    HopThoaiThongBao.HienCanhBao(this, tieuDe, lyDo);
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
            var dsNguyHiem = TraCuuService.LayTrieuChungNguyHiem();
            int giayConLai = _lanBaoDong115GanNhat.HasValue
                ? Math.Max(0, 60 - (int)(DateTime.Now - _lanBaoDong115GanNhat.Value).TotalSeconds)
                : 0;

            if (!HopThoaiXacNhanKhanCap115.HienXacNhan(this, giayConLai, dsNguyHiem, out bool phatAm115, out TrieuChungItem? tcChon))
                return;

            if (phatAm115 && !CheDoCapture)
                TrinhPhatAmThanh.PhatThuCanhBao115();

            string tenTrieuChungGui = tcChon != null ? tcChon.Ten : "Khẩn cấp 115";
            int mucGui = tcChon != null ? Math.Clamp(tcChon.MucNguyHiem, 1, 2) : 2;

            string statusText;
            if (!LaCheDoGiaoDienThuan && !CheDoCapture)
            {
                var (ok, statusCode, msg, _) = await TraCuuService.GuiCanhBaoKhanCapAsync(tenTrieuChungGui, mucGui);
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
                else if (statusCode == ErrorCode.NotFound)
                {
                    statusText = "• Chế độ hiển thị giao diện sơ cứu & Thẻ QR y tế (luồng gửi tín hiệu báo động 115 tới Trạm trực Quản trị chưa kết nối máy chủ).";
                }
                else if (statusCode == ErrorCode.Unauthorized)
                {
                    statusText = "• Phiên làm việc với máy chủ đang gián đoạn — bạn vẫn xem đầy đủ hướng dẫn sơ cứu & Thẻ QR bình thường.";
                }
                else
                {
                    statusText = $"• Đã mở màn hình khẩn cấp cục bộ ({msg}).";
                }
            }
            else if (!LaCheDoGiaoDienThuan && !CheDoCapture)
            {
                statusText = "• Chế độ hiển thị giao diện sơ cứu & Thẻ QR y tế (chưa kết nối tới máy chủ).";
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
                dsNguyHiem,
                tcChon?.Id);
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

        public void MoTrangThongBao(string? idThongBao = null, string? nhanQuayLai = null, Action? onQuayLai = null, int tabMacDinh = -1)
        {
            _tabXacThucCu = -1;
            Chuyen(new TrangThongBaoHeThong(
                this,
                KhoThongBaoHeThong,
                HoTenHienTai ?? "Người dùng",
                TenDangNhapHienTai,
                idThongBao,
                nhanQuayLai,
                onQuayLai,
                tabMacDinh), 3);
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

        public void MoTrangLichSu(int tabMacDinh = 0)
        {
            _tabXacThucCu = -1;
            Chuyen(new TrangLichSu(this, tabMacDinh), 6);
        }

        public void MoTrangHoSoSucKhoe(bool cuonToiQr = false, bool cuonToiNhacNho = false)
        {
            _tabXacThucCu = -1;
            HoSoHienTai.HoTen = HoTenHienTai ?? HoSoHienTai.HoTen;
            Chuyen(new TrangHoSoSucKhoe(this, cuonToiQr, cuonToiNhacNho), 7);
        }

        public void MoTrangBacSiTuVan(int? doctorId = null, string? benhNhanUsername = null)
        {
            _tabXacThucCu = -1;
            HoSoHienTai.HoTen = HoTenHienTai ?? HoSoHienTai.HoTen;
            Chuyen(new TrangBacSiTuVan(this, doctorId, benhNhanUsername), 8);
        }

        public void ThucHienHanhDongThongBao(string? ma)
        {
            if (string.IsNullOrWhiteSpace(ma)) return;
            if (string.Equals(ma, "TAO_MA_PIN", StringComparison.OrdinalIgnoreCase))
            {
                MoTrangCaiDat(1);
                return;
            }
            if (string.Equals(ma, "CAP_NHAT_HO_SO", StringComparison.OrdinalIgnoreCase))
            {
                MoTrangHoSoSucKhoe();
                return;
            }
            if (string.Equals(ma, "MO_TRAM_115", StringComparison.OrdinalIgnoreCase))
            {
                MoTrangTramTruc115HoTro(0);
                return;
            }
            if (string.Equals(ma, "MO_HO_TRO", StringComparison.OrdinalIgnoreCase))
            {
                MoTrangTramTruc115HoTro(1);
                return;
            }
            if (ma.StartsWith("MO_CHAT:", StringComparison.OrdinalIgnoreCase))
            {
                var parts = ma.Split(':', StringSplitOptions.RemoveEmptyEntries);
                string? uname = parts.Length > 1 ? parts[1] : null;
                int? did = parts.Length > 2 && int.TryParse(parts[2], out int d) ? d : null;
                MoTrangBacSiTuVan(did, uname);
                return;
            }
            if (ma.StartsWith("MO_CHAT_USER:", StringComparison.OrdinalIgnoreCase))
            {
                string rawId = ma["MO_CHAT_USER:".Length..];
                int? did = int.TryParse(rawId, out int d) ? d : null;
                MoTrangBacSiTuVan(did);
            }
        }

        public void MoTrangCaiDat(int tabMacDinh = 0)
        {
            _tabXacThucCu = -1;
            Chuyen(new TrangCaiDat(this, tabMacDinh), 9);
        }

        public void MoTrangQuanTriNoiDung(int tabMacDinh = 0)
        {
            if (!CoQuyenQuanTri)
            {
                HopThoaiThongBao.HienCanhBao(this, "Không có quyền truy cập", "Chức năng Quản trị nội dung chỉ dành cho ContentAdmin hoặc SystemAdmin.");
                return;
            }
            _tabXacThucCu = -1;
            Chuyen(new TrangQuanTriNoiDung(this, tabMacDinh), 10);
        }

        public void MoTrangSoanThongBao()
        {
            if (!CoQuyenQuanTri)
            {
                HopThoaiThongBao.HienCanhBao(this, "Không có quyền truy cập", "Chức năng phát thông báo hệ thống chỉ dành cho ContentAdmin hoặc SystemAdmin.");
                return;
            }
            _tabXacThucCu = -1;
            Chuyen(new TrangSoanThongBao(this), 11);
        }

        public void MoTrangPhienToanHeThong(int subTabChiTiet = 0)
        {
            if (!LaSystemAdmin)
            {
                HopThoaiThongBao.HienCanhBao(this, "Không có quyền truy cập", "Chức năng Phiên toàn hệ thống chỉ dành cho SystemAdmin.");
                return;
            }
            _tabXacThucCu = -1;
            Chuyen(new TrangPhienToanHeThong(this, 0, subTabChiTiet), 12);
        }

        public void MoTrangTramTruc115HoTro(int tabMacDinh = 0)
        {
            if (!LaSystemAdmin)
            {
                HopThoaiThongBao.HienCanhBao(this, "Không có quyền truy cập", "Chức năng Trạm trực 115 & Hỗ trợ chỉ dành cho SystemAdmin.");
                return;
            }
            _tabXacThucCu = -1;
            Chuyen(new TrangTramTruc115HoTro(this, tabMacDinh), 13);
        }

        public void MoTrangGocSucKhoe(long? articleId = null, bool moSoanBai = false)
        {
            _tabXacThucCu = -1;
            Chuyen(new TrangGocSucKhoe(this, articleId, moSoanBai), 14);
        }

        public void MoHopThoaiBaoLoi()
        {
            HopThoaiBaoLoi.HienBaoLoi(this);
        }

        public void MoTrangChu(string hoTen, string? tenDangNhap = null, string? vaiTro = null, int userId = 0, bool tuCongQuanTri = false)
        {
            SupportAdminClientService.XoaBoDemLenhServer();
            DaDangNhap = true;
            HoTenHienTai = string.IsNullOrWhiteSpace(hoTen) ? "Người dùng" : hoTen.Trim();
            TenDangNhapHienTai = string.IsNullOrWhiteSpace(tenDangNhap) ? HoTenHienTai : tenDangNhap.Trim();
            VaiTroHienTai = string.IsNullOrWhiteSpace(vaiTro) ? "User" : vaiTro.Trim();
            bool laVaiTroAdmin = string.Equals(VaiTroHienTai, "ContentAdmin", StringComparison.OrdinalIgnoreCase)
                              || string.Equals(VaiTroHienTai, "SystemAdmin", StringComparison.OrdinalIgnoreCase);
            DaXacThucCongQuanTri = tuCongQuanTri && laVaiTroAdmin;
            if (DaXacThucCongQuanTri)
            {
                ChiPhienNay = true;
                if (SoPhutTuDangXuat > 15)
                    SoPhutTuDangXuat = 15;
            }
            UserIdHienTai = userId;
            _hoatDongCuoi = DateTime.Now;
            CanhBaoDangNhapMoi = null;
            SessionService.GhiNhanPhienDangNhapHienTai(Environment.MachineName, Environment.OSVersion.ToString());

            string cachedEmail = CauHinhCucBo.DocEmailNguoiDung(TenDangNhapHienTai);
            if (!string.IsNullOrWhiteSpace(cachedEmail))
                EmailHienTai = cachedEmail;

            bool daXoaHoSo = CauHinhCucBo.DaXoaHoSoSucKhoe(TenDangNhapHienTai);
            HoSoHienTai = (!CheDoCapture && (!ThanhThongBaoHeThong.CheDoDuLieuMauDemo || daXoaHoSo))
                ? HoSoSucKhoeTomTat.TaoTrong(HoTenHienTai, EmailHienTai)
                : HoSoHienTai;
            HoSoHienTai.HoTen = HoTenHienTai;
            if (!string.IsNullOrWhiteSpace(EmailHienTai))
                HoSoHienTai.Email = EmailHienTai;
            _tabXacThucCu = -1;
            if (LaCheDoGiaoDienThuan)
            {
                KiemTraNhacTaiKhamDenHan();
                if (!CheDoCapture && !_daGhiThongBaoDangNhapPhienNay)
                {
                    _daGhiThongBaoDangNhapPhienNay = true;
                    DateTime nowLogin = DateTime.Now;
                    GhiNhanSuKienBaoMatCucBo(
                        $"Phiên đăng nhập mới trên {Environment.MachineName} lúc {nowLogin:HH:mm}",
                        $"Tài khoản @{TenDangNhapHienTai} vừa bắt đầu phiên làm việc trên thiết bị {Environment.MachineName} lúc {nowLogin:HH:mm:ss dd/MM/yyyy}.");
                }
            }
            KiemTraNhacThietLapSauDangNhap(kiemTraHoSo: !TcpClientHelper.Shared.DangNoi);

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
                var catTask = TraCuuService.NapDanhMucTuServerAsync(KhoFaqHeThong);
                var tbTask = TraCuuService.TaiThongBaoHeThongAsync();

                var extraTasks = new List<Task>
                {
                    SupportAdminService.DongBoChatTuServerAsync(KhoChatBacSi),
                    SupportAdminService.TaiLichNhacServerAsync(KhoNhacTaiKham, TenDangNhapHienTai, LaContentAdmin || LaSystemAdmin),
                    SupportAdminService.DongBoGocSucKhoeAsync(KhoGocSucKhoe),
                    SupportAdminService.DongBoThongBaoCaNhanAsync(KhoThongBaoCaNhan, TenDangNhapHienTai)
                };
                if (LaSystemAdmin)
                {
                    extraTasks.Add(SupportAdminService.DongBoTramTruc115Async(KhoTramTruc115));
                    extraTasks.Add(SupportAdminService.DongBoBaoLoiAsync());
                }

                await Task.WhenAll(hsTask, catTask, tbTask);
                if (IsDisposed) return;

                var hs = await hsTask;
                var tb = await tbTask;

                void CapNhatUi()
                {
                    if (IsDisposed) return;
                    if (hs.NguonTuServer)
                    {
                        if (!string.IsNullOrWhiteSpace(hs.Email))
                        {
                            EmailHienTai = hs.Email.Trim();
                            CauHinhCucBo.LuuEmailNguoiDung(TenDangNhapHienTai, EmailHienTai);
                        }

                        if (CauHinhCucBo.DaXoaHoSoSucKhoe(TenDangNhapHienTai))
                        {
                            string tenGiu = string.IsNullOrWhiteSpace(hs.HoTen) ? (HoTenHienTai ?? "Người dùng") : hs.HoTen;
                            string? mailGiu = string.IsNullOrWhiteSpace(hs.Email) ? EmailHienTai : hs.Email.Trim();
                            HoSoHienTai = HoSoSucKhoeTomTat.TaoTrong(tenGiu, mailGiu);

                            bool serverConDuLieuYTe =
                                hs.NamSinh.HasValue ||
                                !string.IsNullOrWhiteSpace(hs.GioiTinh) ||
                                hs.ChieuCaoCm.HasValue ||
                                hs.CanNangKg.HasValue ||
                                !string.IsNullOrWhiteSpace(hs.NhomMau) ||
                                !string.IsNullOrWhiteSpace(hs.DiUngThuoc) ||
                                !string.IsNullOrWhiteSpace(hs.BenhNen) ||
                                !string.IsNullOrWhiteSpace(hs.ThuocDangDung) ||
                                !string.IsNullOrWhiteSpace(hs.LienHeKhanCap);
                            if (serverConDuLieuYTe && !CheDoCapture && TcpClientHelper.Shared.DangNoi)
                            {
                                _ = ProfileHistoryService.CapNhatHoSoAsync(new UpdateProfilePayload(
                                    tenGiu,
                                    mailGiu,
                                    null, null, null, null, null, null, null, null, null, null));
                            }
                        }
                        else
                        {
                            HoSoHienTai = hs;
                        }
                    }
                    if (tb != null && !ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
                        KhoThongBaoHeThong.NapTuServer(tb);
                    KiemTraNhacThietLapSauDangNhap(kiemTraHoSo: true);
                }

                if (IsHandleCreated) BeginInvoke(new Action(CapNhatUi));
                else CapNhatUi();

                await Task.WhenAll(extraTasks);
                if (!IsDisposed && SupportAdminClientService.DaBietCoHoTro("REMINDER_LIST"))
                {
                    if (IsHandleCreated) BeginInvoke(new Action(KiemTraNhacTaiKhamDenHan));
                    else KiemTraNhacTaiKhamDenHan();
                }
            }
            catch
            {
                if (!IsDisposed && LaCheDoGiaoDienThuan)
                {
                    if (IsHandleCreated) BeginInvoke(new Action(() => KiemTraNhacThietLapSauDangNhap(kiemTraHoSo: true)));
                    else KiemTraNhacThietLapSauDangNhap(kiemTraHoSo: true);
                }
            }
        }

        public void DangXuat(bool guiLenServer = true, bool moDangNhap = false)
        {
            _heartbeat.Stop();
            SupportAdminClientService.XoaBoDemLenhServer();
            SessionService.GhiNhanDangXuatHienTai();
            if (guiLenServer)
                _ = AppServices.Auth.DangXuatAsync();

            DaDangNhap = false;
            HoTenHienTai = null;
            TenDangNhapHienTai = null;
            EmailHienTai = null;
            VaiTroHienTai = "User";
            UserIdHienTai = 0;
            DaXacThucCongQuanTri = false;
            ChiPhienNay = false;
            _sessionPwdSalt = null;
            _sessionPwdHash = null;
            CanhBaoDangNhapMoi = null;
            _daGhiThongBaoDangNhapPhienNay = false;
            _daNhacPinPhienNay = false;
            _daNhacHoSoPhienNay = false;
            _tabXacThucCu = -1;
            _idThongBaoChoSauDangNhap = null;
            _lanBaoDong115GanNhat = null;
            PhieuKhaoSatGanNhat = null;
            TraCuuService.XoaLichSuCucBo();
            HoSoHienTai = ThanhThongBaoHeThong.CheDoDuLieuMauDemo
                ? HoSoSucKhoeTomTat.TaoMauXemTruoc()
                : HoSoSucKhoeTomTat.TaoTrong();
            if (moDangNhap)
                HienDangNhap();
            else
                Chuyen(new TrangKhoiDau(this, 0, daDangNhap: false), 0);
        }

        public void GhiNhanMatKhauPhien(string matKhau)
        {
            if (string.IsNullOrEmpty(matKhau))
            {
                _sessionPwdSalt = null;
                _sessionPwdHash = null;
                return;
            }
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(matKhau, salt, 100_000, HashAlgorithmName.SHA256, 32);
            _sessionPwdSalt = salt;
            _sessionPwdHash = hash;
        }

        public bool KiemTraMatKhauHienTai(string matKhau)
        {
            if (string.IsNullOrEmpty(matKhau)) return false;
            if (_sessionPwdSalt != null && _sessionPwdHash != null)
            {
                byte[] actual = Rfc2898DeriveBytes.Pbkdf2(matKhau, _sessionPwdSalt, 100_000, HashAlgorithmName.SHA256, 32);
                if (CryptographicOperations.FixedTimeEquals(actual, _sessionPwdHash))
                    return true;
            }
            return CoQuyenQuanTri &&
                   !string.IsNullOrWhiteSpace(TenDangNhapHienTai) &&
                   CauHinhCucBo.XacThucTaiKhoanQuanTri(TenDangNhapHienTai, matKhau, out _);
        }

        public void KhoaManHinhBangPin()
        {
            if (string.IsNullOrWhiteSpace(TenDangNhapHienTai)) return;
            if (!CauHinhCucBo.DaCoMaPinAdmin(TenDangNhapHienTai))
            {
                HopThoaiThongBao.HienCanhBao(this, "Chưa thiết lập Mã PIN 6 số",
                    "Vui lòng vào Cài đặt → Tự khóa & Mã PIN để tạo Mã PIN 6 số trước khi khóa màn hình.");
                return;
            }
            bool truocDo = _dangMoDemNguoc;
            _dangMoDemNguoc = true;
            try
            {
                if (!HopThoaiKhoaManHinhAdmin.HienKhoaManHinh(this, TenDangNhapHienTai, HoTenHienTai ?? TenDangNhapHienTai, VaiTroHienTai))
                {
                    DangXuat(guiLenServer: true);
                    HienDangNhap(CoQuyenQuanTri
                        ? "Bạn đã đăng xuất khỏi Cổng Quản trị viên."
                        : "Bạn đã đăng xuất khỏi phiên làm việc.");
                }
                else
                {
                    DatLaiBoDemNhanRoi();
                }
            }
            finally
            {
                _dangMoDemNguoc = truocDo;
            }
        }

        public void KhoaManHinhQuanTri()
        {
            KhoaManHinhBangPin();
        }

        internal void MoTrangChuNgayChoCapture(string hoTen, string? tenDangNhap = null, string? vaiTro = null, int userId = 0, bool? tuCongQuanTri = null)
        {
            DaDangNhap = true;
            HoTenHienTai = string.IsNullOrWhiteSpace(hoTen) ? "Người dùng" : hoTen.Trim();
            TenDangNhapHienTai = string.IsNullOrWhiteSpace(tenDangNhap) ? HoTenHienTai : tenDangNhap.Trim();
            VaiTroHienTai = string.IsNullOrWhiteSpace(vaiTro) ? "User" : vaiTro.Trim();
            bool laVaiTroAdmin = string.Equals(VaiTroHienTai, "ContentAdmin", StringComparison.OrdinalIgnoreCase)
                              || string.Equals(VaiTroHienTai, "SystemAdmin", StringComparison.OrdinalIgnoreCase);
            DaXacThucCongQuanTri = (tuCongQuanTri ?? laVaiTroAdmin) && laVaiTroAdmin;
            if (DaXacThucCongQuanTri) ChiPhienNay = true;
            UserIdHienTai = userId;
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
                trang.Bounds = _noiDung.ClientRectangle;
                trang.Dock = DockStyle.Fill;
                _noiDung.Controls.Add(trang);
                if (cu != null)
                {
                    _noiDung.Controls.Remove(cu);
                    if (IsHandleCreated)
                        BeginInvoke(() => { if (!cu.IsDisposed) cu.Dispose(); });
                    else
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
            if (!LaCheDoGiaoDienThuan && !ThanhThongBaoHeThong.CheDoDuLieuMauDemo && !DaDangNhap)
                _ = KhoiDongKetNoiTruocDangNhapAsync();
        }

        private async Task KhoiDongKetNoiTruocDangNhapAsync()
        {
            try
            {
                bool discovered = await TcpClientHelper.Shared.ThuDoServerQuaUdpAsync(900);
                if (!discovered && string.IsNullOrWhiteSpace(TcpClientHelper.Shared.Host))
                    TcpClientHelper.Shared.Host = "127.0.0.1";
                if (IsDisposed || DaDangNhap) return;

                List<BroadcastItemDto>? tb = null;
                for (int attempt = 0; attempt < 3 && tb == null && !IsDisposed && !DaDangNhap; attempt++)
                {
                    if (attempt > 0)
                        await Task.Delay(attempt == 1 ? 450 : 900);
                    tb = await TraCuuService.TaiThongBaoHeThongAsync();
                    if (SupportAdminClientService.DaBietChuaHoTro(LookupCommands.BroadcastList))
                        break;
                }
                if (IsDisposed || DaDangNhap) return;

                if (tb != null && !ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
                {
                    void ApDung()
                    {
                        if (!IsDisposed && !DaDangNhap)
                        {
                            KhoThongBaoHeThong.NapTuServer(tb);
                            TrangKhoiDauHienTai?.LamMoiThongBaoSauDongBo();
                        }
                    }
                    if (IsHandleCreated) BeginInvoke(new Action(ApDung));
                    else ApDung();
                }

                if (TcpClientHelper.Shared.DangNoi)
                    _heartbeat.Start();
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

        private FormWindowState _lastWindowState = FormWindowState.Normal;

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (WindowState != _lastWindowState)
            {
                _lastWindowState = WindowState;
                if (WindowState != FormWindowState.Minimized && !IsDisposed && IsHandleCreated && _hienTai is Control c)
                    BeginInvoke(() => DongBoCuonChoTrang(c));
            }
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
                    c.Invalidate(false);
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

        private sealed class BoLocHoatDongNguoiDung : IMessageFilter
        {
            private readonly Action _onActivity;

            public BoLocHoatDongNguoiDung(Action onActivity) => _onActivity = onActivity;

            public bool PreFilterMessage(ref Message m)
            {
                const int WM_MOUSEMOVE = 0x0200;
                const int WM_LBUTTONDOWN = 0x0201;
                const int WM_RBUTTONDOWN = 0x0204;
                const int WM_MOUSEWHEEL = 0x020A;
                const int WM_KEYDOWN = 0x0100;

                if (m.Msg is WM_MOUSEMOVE or WM_LBUTTONDOWN or WM_RBUTTONDOWN or WM_MOUSEWHEEL or WM_KEYDOWN)
                    _onActivity();

                return false;
            }
        }
    }
}
