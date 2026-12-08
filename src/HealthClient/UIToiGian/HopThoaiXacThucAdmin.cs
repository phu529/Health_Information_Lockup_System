using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using HealthClient.Network;
using HealthClient.Services;
using HealthShared;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// O nhap 6 chu so dung cho Ma khoa Quan tri vien (PIN an ky tu kiem mat) hoac Email OTP 2FA.
    /// </summary>
    internal sealed class O6SoPin : UserControl
    {
        private static readonly Font FontSo = new("Segoe UI", 16F, FontStyle.Bold);
        private readonly TextBox[] _o = new TextBox[6];
        private bool _dangGan;
        private bool _anKyTu = true;

        public event EventHandler? GiaTriThayDoi;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool AnKyTu
        {
            get => _anKyTu;
            set
            {
                _anKyTu = value;
                foreach (var tb in _o)
                    tb.UseSystemPasswordChar = _anKyTu;
                Invalidate();
            }
        }

        public string Ma => string.Concat(_o.Select(tb => tb.Text));

        public O6SoPin(bool anKyTu = true)
        {
            _anKyTu = anKyTu;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = AppTheme.NenTrang;

            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                var tb = new TextBox
                {
                    BorderStyle = BorderStyle.None,
                    MaxLength = 6,
                    TextAlign = HorizontalAlignment.Center,
                    Font = FontSo,
                    ForeColor = AppTheme.TieuDeMau,
                    BackColor = AppTheme.NenTrang,
                    UseSystemPasswordChar = _anKyTu
                };
                tb.Enter += (_, _) => Invalidate();
                tb.Leave += (_, _) => Invalidate();
                tb.KeyPress += (_, ke) =>
                {
                    if (!char.IsControl(ke.KeyChar) && !char.IsDigit(ke.KeyChar))
                        ke.Handled = true;
                };
                tb.KeyDown += (_, ke) =>
                {
                    if (ke.KeyCode == Keys.Back && tb.TextLength == 0 && idx > 0)
                    {
                        _o[idx - 1].Clear();
                        _o[idx - 1].Focus();
                        ke.Handled = true;
                    }
                    else if (ke.KeyCode == Keys.Left && idx > 0)
                    {
                        _o[idx - 1].Focus();
                        ke.Handled = true;
                    }
                    else if (ke.KeyCode == Keys.Right && idx < 5)
                    {
                        _o[idx + 1].Focus();
                        ke.Handled = true;
                    }
                };
                tb.TextChanged += (_, _) => XuLyThayDoi(idx);
                _o[i] = tb;
                Controls.Add(tb);
            }

            BoTriO();
        }

        public void Xoa() => DatMa(string.Empty);

        public void DatMa(string ma)
        {
            _dangGan = true;
            try
            {
                string digits = new((ma ?? string.Empty).Where(char.IsDigit).Take(6).ToArray());
                for (int i = 0; i < 6; i++)
                    _o[i].Text = i < digits.Length ? digits[i].ToString() : string.Empty;
            }
            finally
            {
                _dangGan = false;
            }
            Invalidate();
            GiaTriThayDoi?.Invoke(this, EventArgs.Empty);
        }

        public new bool Focus()
        {
            int k = Array.FindIndex(_o, tb => tb.TextLength == 0);
            return _o[k >= 0 ? k : 5].Focus();
        }

        private void XuLyThayDoi(int idx)
        {
            if (_dangGan) return;
            _dangGan = true;
            try
            {
                string raw = _o[idx].Text;
                string digits = new(raw.Where(char.IsDigit).ToArray());
                if (digits.Length > 1)
                {
                    for (int k = 0; k < digits.Length && idx + k < 6; k++)
                        _o[idx + k].Text = digits[k].ToString();
                    int next = Math.Min(5, idx + digits.Length);
                    _o[next].Focus();
                }
                else
                {
                    if (raw != digits) _o[idx].Text = digits;
                    if (digits.Length == 1 && idx < 5)
                        _o[idx + 1].Focus();
                }
            }
            finally
            {
                _dangGan = false;
            }
            Invalidate();
            GiaTriThayDoi?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            BoTriO();
        }

        private void BoTriO()
        {
            int gap = this.Px(10);
            int wO = Math.Max(this.Px(34), (Width - gap * 5) / 6);
            int xStart = Math.Max(0, (Width - (wO * 6 + gap * 5)) / 2);
            for (int i = 0; i < 6; i++)
            {
                int x = xStart + i * (wO + gap);
                _o[i].SetBounds(x + this.Px(4), Math.Max(this.Px(4), (Height - _o[i].Height) / 2), Math.Max(10, wO - this.Px(8)), _o[i].Height);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

            int gap = this.Px(10);
            int wO = Math.Max(this.Px(34), (Width - gap * 5) / 6);
            int xStart = Math.Max(0, (Width - (wO * 6 + gap * 5)) / 2);

            for (int i = 0; i < 6; i++)
            {
                int x = xStart + i * (wO + gap);
                var r = new RectangleF(x + 1f, 2f, wO - 2f, Height - 4f);
                bool focus = _o[i].Focused;
                bool coSo = _o[i].TextLength > 0;
                Color vien = focus ? AppTheme.ChinhSang : coSo ? AppTheme.Chinh : AppTheme.VienO;

                using var p = AppTheme.DuongBoGoc(r, this.Px(6));
                using var bg = new SolidBrush(AppTheme.NenTrang);
                using var pen = new Pen(vien, focus ? 2f : 1.35f);
                g.FillPath(bg, p);
                if (focus)
                {
                    using var halo = new Pen(AppTheme.VienOCoFocus, 3f);
                    g.DrawPath(halo, p);
                }
                g.DrawPath(pen, p);
            }
        }
    }

    /// <summary>
    /// Hop thoai Xac thuc 2 lop danh cho Quan tri vien khi vao Cong Quan tri (chi dung Email OTP),
    /// va Quan ly Ma PIN 6 so ben trong Cai dat (yeu cau xac nhan mat khau hien tai).
    /// </summary>
    internal sealed class HopThoaiXacThuc2LopAdmin : Form
    {
        private static readonly Color NavyDam = Color.FromArgb(15, 38, 71);
        private static readonly Color TealBacSiDam = Color.FromArgb(15, 82, 76);
        private const int ThoiHanGuiLaiGiay = 60;
        private const string LenhAdminOtpSend = "ADMIN_OTP_SEND";
        private const string LenhAdminOtpVerify = "ADMIN_OTP_VERIFY";

        private readonly string _username;
        private readonly string _vaiTro;
        private readonly bool _chiTaoHoacDoiPin;
        private readonly bool _xoaPin;
        private readonly Func<string, bool>? _kiemTraMatKhau;
        private readonly bool _laAdminServer;
        private readonly bool? _needBindEmailTuServer;
        private readonly string? _pendingAuthToken;
        private readonly UserProfileHistoryService _profileService = new();
        private readonly System.Windows.Forms.Timer _demNguocOtp = new() { Interval = 1000 };
        private readonly System.Windows.Forms.Timer _timerKeepAlive = new() { Interval = 25_000 };

        private bool _needBindEmail;
        private string _maskedEmail = string.Empty;
        private string? _emailGocTrenServer;
        private bool _daTaiTrangThaiServer;
        private bool _dungLenhAdminOtp;
        private int _buocOtp = 1;
        private int _giayConLai;
        private string _emailDaGuiOtp = string.Empty;

        private readonly Panel _pnlHeader = new();

        // Giao dien Tao / Doi / Xoa ma khoa PIN (chi dung ben trong Cai dat, bat buoc nhap mat khau hien tai)
        private readonly Panel _pnlTaoPin = new();
        private readonly FormField _fMatKhauHienTai = new();
        private readonly FormField _fPin1 = new();
        private readonly FormField _fPin2 = new();
        private readonly Label _lblLoiTaoPin = new();

        // Giao dien Xac thuc 2 lop Email OTP Cong Quan tri: tach ro Lien ket email lan dau vs Da co email co dinh
        private readonly Panel _pnlOtpBuoc1 = new();
        private readonly Label _lblBuoc1 = new();
        private readonly FormField _fEmailOtp = new();
        private readonly Panel _pnlEmailDaLienKet = new();
        private readonly Label _lblEmailCheBuoc1 = new();
        private readonly Panel _pnlHuongDanOtp = new();
        private readonly Label _lblHuongDanOtp = new();
        private readonly Label _lblLoiBuoc1 = new();

        private readonly Panel _pnlOtpBuoc2 = new();
        private readonly Label _lblTieuDeHopMailBuoc2 = new();
        private readonly Label _lblEmailNhanOtp = new();
        private readonly O6SoPin _otpInput = new(anKyTu: false);
        private readonly Label _lblLoiOtp = new();
        private readonly FlatButton _btnGuiLai = new();
        private readonly Label _lblThongBaoGuiLai = new();

        private readonly FlatButton _btnHuy = new();
        private readonly FlatButton _btnXacNhan = new();

        private HopThoaiXacThuc2LopAdmin(
            string username,
            string vaiTro,
            bool chiTaoHoacDoiPin,
            bool xoaPin = false,
            Func<string, bool>? kiemTraMatKhau = null,
            bool laAdminServer = false,
            bool? needBindEmail = null,
            string? maskedEmail = null,
            string? pendingAuthToken = null)
        {
            _username = username;
            _vaiTro = vaiTro;
            _chiTaoHoacDoiPin = chiTaoHoacDoiPin;
            _xoaPin = xoaPin;
            _kiemTraMatKhau = kiemTraMatKhau;
            _laAdminServer = laAdminServer;
            _needBindEmailTuServer = needBindEmail;
            _pendingAuthToken = string.IsNullOrWhiteSpace(pendingAuthToken) ? null : pendingAuthToken.Trim();

            if (needBindEmail.HasValue)
            {
                _needBindEmail = needBindEmail.Value;
                _maskedEmail = maskedEmail?.Trim() ?? string.Empty;
                _daTaiTrangThaiServer = true;
            }
            else if (_laAdminServer)
            {
                _needBindEmail = false;
                _maskedEmail = "Đang kiểm tra email xác thực trên máy chủ...";
                _daTaiTrangThaiServer = false;
            }
            else
            {
                string? emailCucBo = CauHinhCucBo.TimTaiKhoanQuanTri(_username)?.Email;
                _needBindEmail = LaEmailNoiBoKhongGuiDuoc(emailCucBo);
                if (!_needBindEmail)
                    _maskedEmail = CheBotEmail(emailCucBo!);
            }

            Text = _chiTaoHoacDoiPin
                ? (_xoaPin ? "Xóa Mã PIN khóa màn hình" : "Mã PIN 6 số khóa màn hình")
                : (LaBacSi ? "Xác thực 2 lớp — Cổng Bác sĩ" : "Xác thực 2 lớp — Cổng Quản trị");
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = AppTheme.NenTrang;
            Font = AppTheme.ChuThuong;
            ClientSize = _chiTaoHoacDoiPin
                ? new Size(this.Px(490), this.Px(_xoaPin ? 344 : 512))
                : new Size(this.Px(528), this.Px(558));

            _demNguocOtp.Tick += (_, _) =>
            {
                if (!Visible)
                {
                    _demNguocOtp.Stop();
                    return;
                }
                if (_giayConLai > 0) _giayConLai--;
                CapNhatNutGuiLai();
                if (_giayConLai <= 0)
                    _demNguocOtp.Stop();
            };

            _timerKeepAlive.Tick += (_, _) =>
            {
                if (!IsDisposed && _laAdminServer && !_chiTaoHoacDoiPin && TcpClientHelper.Shared.DangNoi)
                    _ = TcpClientHelper.Shared.PingAsync(TimeSpan.FromSeconds(3));
            };

            TaoGiaoDien();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _demNguocOtp.Stop();
                _demNguocOtp.Dispose();
                _timerKeepAlive.Stop();
                _timerKeepAlive.Dispose();
            }
            base.Dispose(disposing);
        }

        private bool LaBacSi =>
            string.Equals(_vaiTro, "ContentAdmin", StringComparison.OrdinalIgnoreCase);

        private static string TenVaiTroHienThi(string vaiTro) =>
            string.Equals(vaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase)
                ? "Quản trị viên hệ thống"
                : string.Equals(vaiTro, "ContentAdmin", StringComparison.OrdinalIgnoreCase)
                    ? "Bác sĩ biên tập y khoa"
                    : vaiTro;

        private static bool LaEmailNoiBoKhongGuiDuoc(string? email)
        {
            if (string.IsNullOrWhiteSpace(email)) return true;
            string clean = email.Trim();
            return clean.EndsWith(".local", StringComparison.OrdinalIgnoreCase)
                || clean.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase)
                || clean.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase);
        }

        private static string CheBotEmail(string email)
        {
            string clean = (email ?? string.Empty).Trim();
            int at = clean.IndexOf('@');
            if (at <= 0 || at >= clean.Length - 1) return clean;
            string local = clean[..at];
            string domain = clean[(at + 1)..];
            string prefix = local.Length switch
            {
                <= 2 => local[..1],
                <= 4 => local[..2],
                _ => local[..3]
            };
            return $"{prefix}***@{domain}";
        }

        private static bool ThuLayThuocTinhJson(JsonElement obj, string name, out JsonElement val)
        {
            if (obj.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty prop in obj.EnumerateObject())
                {
                    if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        val = prop.Value;
                        return true;
                    }
                }
            }
            val = default;
            return false;
        }

        private void TaoGiaoDien()
        {
            _pnlHeader.Bounds = new Rectangle(0, 0, ClientSize.Width, this.Px(74));
            _pnlHeader.BackColor = !_chiTaoHoacDoiPin && LaBacSi ? TealBacSiDam : NavyDam;
            _pnlHeader.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int szIc = this.Px(26);
                Color mauIcon = !_chiTaoHoacDoiPin && LaBacSi
                    ? Color.FromArgb(153, 246, 228)
                    : Color.FromArgb(147, 197, 253);
                LucideIcons.Draw(g, _chiTaoHoacDoiPin ? LucideIconKind.Lock : LucideIconKind.ShieldCheck,
                    new RectangleF(this.Px(22), (_pnlHeader.Height - szIc) / 2f, szIc, szIc), mauIcon, 2.1f);
                string title = !_chiTaoHoacDoiPin
                    ? (LaBacSi ? "Xác thực 2 lớp Cổng Bác sĩ" : "Xác thực 2 lớp Cổng Quản trị")
                    : (_xoaPin ? "Xóa Mã PIN khóa màn hình" : "Thiết lập Mã PIN khóa màn hình");
                string sub = !_chiTaoHoacDoiPin
                    ? $"Tài khoản {_username} ({TenVaiTroHienThi(_vaiTro)}) · Xác thực Email OTP 6 số"
                    : $"Tài khoản {_username} · Yêu cầu nhập đúng mật khẩu hiện tại";
                TextRenderer.DrawText(g, title, AppTheme.ChuTieuDeThe,
                    new Rectangle(this.Px(58), this.Px(14), ClientSize.Width - this.Px(76), this.Px(24)),
                    Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, sub, AppTheme.ChuNho,
                    new Rectangle(this.Px(58), this.Px(39), ClientSize.Width - this.Px(76), this.Px(20)),
                    Color.FromArgb(203, 213, 225), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            Controls.Add(_pnlHeader);

            int pad = this.Px(26);
            int w = ClientSize.Width - pad * 2;
            int yFoot = ClientSize.Height - (_chiTaoHoacDoiPin ? this.Px(56) : this.Px(58));

            if (_chiTaoHoacDoiPin)
            {
                int yPin = _pnlHeader.Bottom + this.Px(14);
                int hPin = yFoot - yPin - this.Px(12);

                _pnlTaoPin.Bounds = new Rectangle(pad, yPin, w, hPin);
                _pnlTaoPin.BackColor = AppTheme.NenTrang;
                var lblHuongDanTao = new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Text = _xoaPin
                        ? "Sau khi xóa mã PIN, hệ thống sẽ tự động đăng xuất khi hết thời gian chờ hoặc khi rời máy."
                        : "Tạo mã PIN 6 chữ số để mở khóa màn hình khi rời máy (không dùng thay Email OTP lúc đăng nhập).",
                    Font = AppTheme.ChuNho,
                    ForeColor = AppTheme.ChuPhu,
                    Bounds = new Rectangle(0, 0, w, this.Px(36))
                };
                _fMatKhauHienTai.ThuGon = true;
                _fMatKhauHienTai.Nhan = "Mật khẩu tài khoản hiện tại";
                _fMatKhauHienTai.BatBuoc = true;
                _fMatKhauHienTai.LaMatKhau = true;
                _fMatKhauHienTai.IconTrai = LucideIconKind.Lock;
                _fMatKhauHienTai.PlaceholderText = "Nhập mật khẩu hiện tại để xác nhận";
                _fMatKhauHienTai.Location = new Point(0, this.Px(40));
                _fMatKhauHienTai.Width = w;

                _fPin1.ThuGon = true;
                _fPin1.Nhan = "Nhập mã PIN mới (6 chữ số)";
                _fPin1.BatBuoc = true;
                _fPin1.LaMatKhau = true;
                _fPin1.MaxLength = 6;
                _fPin1.IconTrai = LucideIconKind.KeyRound;
                _fPin1.PlaceholderText = "Nhập 6 chữ số (VD: 246810)";
                _fPin1.Location = new Point(0, _fMatKhauHienTai.Bottom + this.Px(6));
                _fPin1.Width = w;
                _fPin1.Visible = !_xoaPin;

                _fPin2.ThuGon = true;
                _fPin2.Nhan = "Nhập lại mã PIN mới";
                _fPin2.BatBuoc = true;
                _fPin2.LaMatKhau = true;
                _fPin2.MaxLength = 6;
                _fPin2.IconTrai = LucideIconKind.Lock;
                _fPin2.PlaceholderText = "Nhập lại đúng 6 chữ số ở trên";
                _fPin2.Location = new Point(0, _fPin1.Bottom + this.Px(6));
                _fPin2.Width = w;
                _fPin2.Visible = !_xoaPin;

                _lblLoiTaoPin.AutoSize = false;
                _lblLoiTaoPin.UseMnemonic = false;
                _lblLoiTaoPin.Font = AppTheme.ChuNhoDam;
                _lblLoiTaoPin.ForeColor = AppTheme.Loi;
                _lblLoiTaoPin.TextAlign = ContentAlignment.TopLeft;
                _lblLoiTaoPin.Bounds = new Rectangle(0, (_xoaPin ? _fMatKhauHienTai.Bottom : _fPin2.Bottom) + this.Px(6), w, this.Px(38));

                _pnlTaoPin.Controls.AddRange(new Control[] { lblHuongDanTao, _fMatKhauHienTai, _fPin1, _fPin2, _lblLoiTaoPin });

                _btnHuy.Text = "Hủy";
                _btnHuy.Kieu = KieuNut.Vien;
                _btnHuy.BanKinhBo = 8;
                _btnHuy.Bounds = new Rectangle(pad, yFoot, this.Px(104), this.Px(40));
                _btnHuy.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

                _btnXacNhan.Text = _xoaPin ? "Xác nhận xóa PIN" : "Lưu mã PIN";
                _btnXacNhan.Kieu = _xoaPin ? KieuNut.DoSang : KieuNut.Chinh;
                _btnXacNhan.BanKinhBo = 8;
                _btnXacNhan.Bounds = new Rectangle(ClientSize.Width - pad - this.Px(186), yFoot, this.Px(186), this.Px(40));
                _btnXacNhan.Click += async (_, _) => await XacNhanAsync();

                Controls.AddRange(new Control[] { _pnlTaoPin, _btnHuy, _btnXacNhan });
                AcceptButton = _btnXacNhan;
                CancelButton = _btnHuy;
                Shown += (_, _) => FocusTabHienTai();
                return;
            }

            // Che do Xac thuc 2 lop Email OTP khi dang nhap Cong Quan tri
            int y = _pnlHeader.Bottom + this.Px(16);
            int hBody = yFoot - y - this.Px(12);

            // Buoc 1: Lien ket email lan dau (NeedBindEmail = true) hoac Xac nhan gui OTP toi email co dinh (NeedBindEmail = false)
            _pnlOtpBuoc1.Bounds = new Rectangle(pad, y, w, hBody);
            _pnlOtpBuoc1.BackColor = AppTheme.NenTrang;

            _lblBuoc1.AutoSize = false;
            _lblBuoc1.UseMnemonic = false;
            _lblBuoc1.Font = AppTheme.ChuDam;
            _lblBuoc1.ForeColor = AppTheme.TieuDeMau;
            _lblBuoc1.TextAlign = ContentAlignment.MiddleLeft;
            _lblBuoc1.Bounds = new Rectangle(0, 0, w, this.Px(24));

            _fEmailOtp.ThuGon = false;
            _fEmailOtp.Nhan = "Email xác thực nhận mã OTP";
            _fEmailOtp.BatBuoc = true;
            _fEmailOtp.IconTrai = LucideIconKind.Mail;
            _fEmailOtp.HienNutXoa = true;
            _fEmailOtp.PlaceholderText = "VD: ten@gmail.com hoặc ten@gm.edu.vn";
            _fEmailOtp.MaxLength = 100;
            _fEmailOtp.Location = new Point(0, this.Px(30));
            _fEmailOtp.Width = w;

            _pnlEmailDaLienKet.Bounds = new Rectangle(0, this.Px(34), w, this.Px(76));
            _pnlEmailDaLienKet.BackColor = AppTheme.Nen;
            _pnlEmailDaLienKet.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(0.5f, 0.5f, _pnlEmailDaLienKet.Width - 1.5f, _pnlEmailDaLienKet.Height - 1.5f);
                using var p = AppTheme.DuongBoGoc(r, this.Px(8));
                using var nen = new SolidBrush(AppTheme.Nen);
                using var vien = new Pen(AppTheme.Vien, 1f);
                e.Graphics.FillPath(nen, p);
                e.Graphics.DrawPath(vien, p);

                int dTron = this.Px(36);
                var rTron = new RectangleF(this.Px(14), (_pnlEmailDaLienKet.Height - dTron) / 2f, dTron, dTron);
                using var bgTron = new SolidBrush(AppTheme.NenTrang);
                using var vienTron = new Pen(AppTheme.VienO, 1f);
                e.Graphics.FillEllipse(bgTron, rTron);
                e.Graphics.DrawEllipse(vienTron, rTron);

                int sz = this.Px(17);
                LucideIcons.Draw(e.Graphics, LucideIconKind.Lock,
                    new RectangleF(rTron.X + (dTron - sz) / 2f, rTron.Y + (dTron - sz) / 2f, sz, sz),
                    AppTheme.Chinh, 1.9f);
            };
            _pnlEmailDaLienKet.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuNhoDam,
                ForeColor = AppTheme.Chinh,
                BackColor = AppTheme.Nen,
                Text = "Email xác thực đã liên kết cố định",
                Bounds = new Rectangle(this.Px(62), this.Px(14), w - this.Px(74), this.Px(20))
            });
            _lblEmailCheBuoc1.AutoSize = false;
            _lblEmailCheBuoc1.UseMnemonic = false;
            _lblEmailCheBuoc1.Font = AppTheme.ChuDam;
            _lblEmailCheBuoc1.ForeColor = AppTheme.TieuDeMau;
            _lblEmailCheBuoc1.BackColor = AppTheme.Nen;
            _lblEmailCheBuoc1.Bounds = new Rectangle(this.Px(62), this.Px(36), w - this.Px(74), this.Px(26));
            _pnlEmailDaLienKet.Controls.Add(_lblEmailCheBuoc1);

            _pnlHuongDanOtp.Bounds = new Rectangle(0, _fEmailOtp.Bottom + this.Px(10), w, this.Px(96));
            _pnlHuongDanOtp.BackColor = AppTheme.Nen;
            _pnlHuongDanOtp.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(0.5f, 0.5f, _pnlHuongDanOtp.Width - 1.5f, _pnlHuongDanOtp.Height - 1.5f);
                using var p = AppTheme.DuongBoGoc(r, this.Px(8));
                using var b = new SolidBrush(AppTheme.Nen);
                using var pen = new Pen(AppTheme.Vien, 1f);
                e.Graphics.FillPath(b, p);
                e.Graphics.DrawPath(pen, p);
            };
            _lblHuongDanOtp.AutoSize = false;
            _lblHuongDanOtp.UseMnemonic = false;
            _lblHuongDanOtp.Font = AppTheme.ChuNho;
            _lblHuongDanOtp.ForeColor = AppTheme.ChuPhu;
            _lblHuongDanOtp.BackColor = AppTheme.Nen;
            _lblHuongDanOtp.TextAlign = ContentAlignment.MiddleLeft;
            _lblHuongDanOtp.Bounds = new Rectangle(this.Px(14), this.Px(8), w - this.Px(28), this.Px(80));
            _pnlHuongDanOtp.Controls.Add(_lblHuongDanOtp);

            _lblLoiBuoc1.AutoSize = false;
            _lblLoiBuoc1.UseMnemonic = false;
            _lblLoiBuoc1.Font = AppTheme.ChuNhoDam;
            _lblLoiBuoc1.ForeColor = AppTheme.Loi;
            _lblLoiBuoc1.TextAlign = ContentAlignment.TopLeft;
            _lblLoiBuoc1.Bounds = new Rectangle(0, _pnlHuongDanOtp.Bottom + this.Px(8), w, this.Px(68));

            _pnlOtpBuoc1.Controls.AddRange(new Control[]
            {
                _lblBuoc1, _fEmailOtp, _pnlEmailDaLienKet, _pnlHuongDanOtp, _lblLoiBuoc1
            });
            CapNhatCheDoBuoc1();

            // Buoc 2: Nhap ma OTP 6 chu so + Dan ma + Gui lai + Dem nguoc 60s
            _pnlOtpBuoc2.Bounds = new Rectangle(pad, y, w, hBody);
            _pnlOtpBuoc2.BackColor = AppTheme.NenTrang;

            var hopMail = new Panel
            {
                Bounds = new Rectangle(0, this.Px(2), w, this.Px(112)),
                BackColor = AppTheme.Nen
            };
            hopMail.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(0.5f, 0.5f, hopMail.Width - 1.5f, hopMail.Height - 1.5f);
                using var p = AppTheme.DuongBoGoc(r, this.Px(8));
                using var nen = new SolidBrush(AppTheme.Nen);
                using var vien = new Pen(AppTheme.Vien, 1f);
                e.Graphics.FillPath(nen, p);
                e.Graphics.DrawPath(vien, p);

                int dTron = this.Px(38);
                var rTron = new RectangleF(this.Px(14), (hopMail.Height - dTron) / 2f, dTron, dTron);
                using var bgTron = new SolidBrush(AppTheme.NenTrang);
                using var vienTron = new Pen(AppTheme.VienO, 1f);
                e.Graphics.FillEllipse(bgTron, rTron);
                e.Graphics.DrawEllipse(vienTron, rTron);

                int sz = this.Px(18);
                LucideIcons.Draw(e.Graphics, LucideIconKind.Mail,
                    new RectangleF(rTron.X + (dTron - sz) / 2f, rTron.Y + (dTron - sz) / 2f, sz, sz),
                    AppTheme.Chinh, 1.9f);
            };
            _lblTieuDeHopMailBuoc2.AutoSize = false;
            _lblTieuDeHopMailBuoc2.UseMnemonic = false;
            _lblTieuDeHopMailBuoc2.Font = AppTheme.ChuNhoDam;
            _lblTieuDeHopMailBuoc2.ForeColor = AppTheme.Chinh;
            _lblTieuDeHopMailBuoc2.BackColor = AppTheme.Nen;
            _lblTieuDeHopMailBuoc2.Text = "Bước 2/2: Đã gửi mã OTP tới email";
            _lblTieuDeHopMailBuoc2.Bounds = new Rectangle(this.Px(64), this.Px(8), w - this.Px(76), this.Px(20));
            hopMail.Controls.Add(_lblTieuDeHopMailBuoc2);
            _lblEmailNhanOtp.AutoSize = false;
            _lblEmailNhanOtp.UseMnemonic = false;
            _lblEmailNhanOtp.Font = AppTheme.ChuDam;
            _lblEmailNhanOtp.ForeColor = AppTheme.TieuDeMau;
            _lblEmailNhanOtp.BackColor = AppTheme.Nen;
            _lblEmailNhanOtp.Bounds = new Rectangle(this.Px(64), this.Px(29), w - this.Px(76), this.Px(24));
            hopMail.Controls.Add(_lblEmailNhanOtp);
            hopMail.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuNho,
                ForeColor = AppTheme.ChuPhu,
                BackColor = AppTheme.Nen,
                TextAlign = ContentAlignment.TopLeft,
                Text = "Kiểm tra hộp thư đến hoặc thư rác để lấy mã 6 số (hiệu lực 15 phút).",
                Bounds = new Rectangle(this.Px(64), this.Px(54), w - this.Px(78), this.Px(48))
            });

            int yLblOtp = hopMail.Bottom + this.Px(14);
            var lblOtp = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuNhan,
                ForeColor = AppTheme.TieuDeMau,
                Text = "Mã xác nhận (6 chữ số)",
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(0, yLblOtp, w - this.Px(110), this.Px(26))
            };

            var btnDanMa = new FlatButton
            {
                Kieu = KieuNut.Vien,
                BanKinhBo = 4,
                Text = "Dán mã",
                Font = AppTheme.ChuNhoDam,
                Bounds = new Rectangle(w - this.Px(96), yLblOtp, this.Px(96), this.Px(26))
            };
            btnDanMa.Click += (_, _) =>
            {
                try
                {
                    if (!Clipboard.ContainsText()) return;
                    string clip = new string(Clipboard.GetText().Where(char.IsDigit).Take(6).ToArray());
                    if (clip.Length == 0)
                    {
                        _lblLoiOtp.Text = "Không tìm thấy mã số trong bộ nhớ tạm.";
                        return;
                    }
                    _otpInput.DatMa(clip);
                    _lblLoiOtp.Text = string.Empty;
                }
                catch
                {
                }
            };

            _otpInput.Bounds = new Rectangle(0, lblOtp.Bottom + this.Px(8), w, this.Px(56));
            _otpInput.GiaTriThayDoi += (_, _) =>
            {
                _lblLoiOtp.Text = string.Empty;
                _lblThongBaoGuiLai.Text = string.Empty;
            };

            _lblLoiOtp.AutoSize = false;
            _lblLoiOtp.UseMnemonic = false;
            _lblLoiOtp.Font = AppTheme.ChuNhoDam;
            _lblLoiOtp.ForeColor = AppTheme.Loi;
            _lblLoiOtp.TextAlign = ContentAlignment.TopLeft;
            _lblLoiOtp.Bounds = new Rectangle(0, _otpInput.Bottom + this.Px(8), w, this.Px(36));

            _btnGuiLai.Kieu = KieuNut.Chu;
            _btnGuiLai.CanTrai = true;
            _btnGuiLai.LucideIcon = LucideIconKind.Clock;
            _btnGuiLai.Font = AppTheme.ChuNhoDam;
            _btnGuiLai.Bounds = new Rectangle(0, _lblLoiOtp.Bottom + this.Px(6), this.Px(270), this.Px(28));
            _btnGuiLai.Click += async (_, _) => await GuiLaiOtpAdminAsync();

            _lblThongBaoGuiLai.AutoSize = false;
            _lblThongBaoGuiLai.UseMnemonic = false;
            _lblThongBaoGuiLai.Font = AppTheme.ChuNhoDam;
            _lblThongBaoGuiLai.ForeColor = AppTheme.Loi;
            _lblThongBaoGuiLai.TextAlign = ContentAlignment.TopLeft;
            _lblThongBaoGuiLai.Bounds = new Rectangle(0, _btnGuiLai.Bottom + this.Px(6), w, this.Px(42));

            _pnlOtpBuoc2.Controls.AddRange(new Control[]
            {
                hopMail, lblOtp, btnDanMa, _otpInput, _lblLoiOtp, _btnGuiLai, _lblThongBaoGuiLai
            });

            _btnHuy.Kieu = KieuNut.Vien;
            _btnHuy.BanKinhBo = 8;
            _btnHuy.Click += (_, _) =>
            {
                if (!_chiTaoHoacDoiPin && _buocOtp == 2)
                {
                    ChuyenBuocOtp(1);
                    return;
                }
                DialogResult = DialogResult.Cancel;
                Close();
            };

            _btnXacNhan.Kieu = KieuNut.Chinh;
            _btnXacNhan.BanKinhBo = 8;
            _btnXacNhan.Click += async (_, _) => await XacNhanAsync();

            Controls.AddRange(new Control[] { _pnlOtpBuoc1, _pnlOtpBuoc2, _btnHuy, _btnXacNhan });
            AcceptButton = _btnXacNhan;
            ChuyenBuocOtp(1);
            Shown += (_, _) =>
            {
                FocusTabHienTai();
                if (_laAdminServer && !_chiTaoHoacDoiPin && TcpClientHelper.Shared.DangNoi)
                {
                    _timerKeepAlive.Start();
                    _ = TaiEmailTuServerAsync();
                }
            };
        }

        private void CapNhatCheDoBuoc1()
        {
            if (_laAdminServer && !_daTaiTrangThaiServer)
            {
                _lblBuoc1.Text = "Bước 1/2: Đang kiểm tra email xác thực";
                _fEmailOtp.Visible = false;
                _pnlEmailDaLienKet.Visible = true;
                _lblEmailCheBuoc1.Text = "Đang kiểm tra email xác thực trên máy chủ...";
                _pnlHuongDanOtp.Top = _pnlEmailDaLienKet.Bottom + this.Px(12);
                _lblHuongDanOtp.Text =
                    "Hệ thống đang đối chiếu email xác thực đã khóa trên cơ sở dữ liệu máy chủ...";
                _lblLoiBuoc1.Top = _pnlHuongDanOtp.Bottom + this.Px(8);
                if (_buocOtp == 1)
                {
                    _btnXacNhan.Enabled = false;
                    _btnXacNhan.Text = "Đang kiểm tra...";
                }
                return;
            }

            if (_laAdminServer && _daTaiTrangThaiServer && !_needBindEmail &&
                string.IsNullOrWhiteSpace(_emailGocTrenServer) && string.IsNullOrWhiteSpace(_maskedEmail))
            {
                _lblBuoc1.Text = "Bước 1/2: Không xác minh được email xác thực";
                _fEmailOtp.Visible = false;
                _pnlEmailDaLienKet.Visible = true;
                _lblEmailCheBuoc1.Text = "(Không đọc được email đã khóa trên máy chủ)";
                _pnlHuongDanOtp.Top = _pnlEmailDaLienKet.Bottom + this.Px(12);
                _lblHuongDanOtp.Text =
                    "Vì lý do bảo mật, không cho phép tự nhập email khác khi chưa đối chiếu được trạng thái từ máy chủ.";
                _lblLoiBuoc1.Top = _pnlHuongDanOtp.Bottom + this.Px(8);
                _lblLoiBuoc1.Text = "Không đọc được trạng thái email xác thực từ máy chủ. Vui lòng đóng và đăng nhập lại.";
                if (_buocOtp == 1)
                {
                    _btnXacNhan.Enabled = false;
                    _btnXacNhan.Text = "Gửi mã OTP qua email";
                }
                return;
            }

            if (_needBindEmail)
            {
                _lblBuoc1.Text = "Bước 1/2: Liên kết email xác thực lần đầu";
                _fEmailOtp.Visible = true;
                _fEmailOtp.Enabled = true;
                _pnlEmailDaLienKet.Visible = false;
                _pnlHuongDanOtp.Top = _fEmailOtp.Bottom + this.Px(10);
                _lblHuongDanOtp.Text =
                    "Tài khoản này chưa được liên kết email xác thực. Vui lòng nhập địa chỉ email của bạn để nhận mã OTP 6 chữ số — email sẽ được lưu cố định vào cơ sở dữ liệu sau khi hoàn tất xác minh.";
                _lblLoiBuoc1.Top = _pnlHuongDanOtp.Bottom + this.Px(8);
            }
            else
            {
                _lblBuoc1.Text = "Bước 1/2: Gửi mã OTP tới email đã liên kết";
                _fEmailOtp.Visible = false;
                _pnlEmailDaLienKet.Visible = true;
                _lblEmailCheBuoc1.Text = string.IsNullOrWhiteSpace(_maskedEmail)
                    ? (!string.IsNullOrWhiteSpace(_emailGocTrenServer) ? CheBotEmail(_emailGocTrenServer) : "(Email đã liên kết trên máy chủ)")
                    : _maskedEmail;
                _pnlHuongDanOtp.Top = _pnlEmailDaLienKet.Bottom + this.Px(12);
                _lblHuongDanOtp.Text =
                    "Email xác thực đã được khóa cố định trên máy chủ (muốn đổi cần cập nhật trực tiếp trong cơ sở dữ liệu). Bấm \"Gửi mã OTP qua email\" để nhận mã 6 chữ số (hiệu lực 15 phút).";
                _lblLoiBuoc1.Top = _pnlHuongDanOtp.Bottom + this.Px(8);
            }

            if (_buocOtp == 1)
            {
                _btnXacNhan.Text = "Gửi mã OTP qua email";
                _btnXacNhan.Enabled = true;
            }
        }

        private void ChuyenBuocOtp(int buoc)
        {
            _buocOtp = buoc == 2 ? 2 : 1;
            int pad = this.Px(26);
            int w = ClientSize.Width - pad * 2;
            int yFoot = ClientSize.Height - this.Px(58);

            _pnlOtpBuoc1.Visible = _buocOtp == 1;
            _pnlOtpBuoc2.Visible = _buocOtp == 2;

            if (_buocOtp == 1)
            {
                _btnHuy.Text = "Hủy";
                _btnHuy.Bounds = new Rectangle(pad, yFoot, this.Px(112), this.Px(42));
                _btnXacNhan.Text = "Gửi mã OTP qua email";
                _btnXacNhan.LucideIcon = LucideIconKind.Send;
                _btnXacNhan.MuiTen = false;
                _btnXacNhan.Bounds = new Rectangle(pad + this.Px(122), yFoot, w - this.Px(122), this.Px(42));
                _btnXacNhan.Enabled = true;
                CancelButton = _btnHuy;
            }
            else
            {
                _btnHuy.Text = _needBindEmail ? "Dùng email khác" : "Quay lại";
                _btnHuy.Bounds = new Rectangle(pad, yFoot, this.Px(154), this.Px(42));
                _btnXacNhan.Text = "Xác minh OTP";
                _btnXacNhan.LucideIcon = LucideIconKind.None;
                _btnXacNhan.MuiTen = true;
                _btnXacNhan.Bounds = new Rectangle(pad + this.Px(164), yFoot, w - this.Px(164), this.Px(42));
                _btnXacNhan.Enabled = true;
                CancelButton = null;
            }

            FocusTabHienTai();
        }

        private void CapNhatNutGuiLai()
        {
            if (_giayConLai > 0)
            {
                _btnGuiLai.Enabled = false;
                _btnGuiLai.Text = $"Gửi lại email sau {_giayConLai} giây";
            }
            else
            {
                _btnGuiLai.Enabled = true;
                _btnGuiLai.Text = "Gửi lại email xác nhận";
            }
        }

        private void BatDemNguocGuiLai()
        {
            _giayConLai = ThoiHanGuiLaiGiay;
            CapNhatNutGuiLai();
            if (Visible) _demNguocOtp.Start();
        }

        private async Task TaiEmailTuServerAsync()
        {
            try
            {
                var kq = await _profileService.LayHoSoAsync();
                if (IsDisposed || !IsHandleCreated)
                    return;

                _daTaiTrangThaiServer = true;
                if (!kq.ThanhCong || kq.DuLieu == null)
                {
                    if (!_needBindEmailTuServer.HasValue)
                    {
                        _emailGocTrenServer = null;
                        _maskedEmail = string.Empty;
                        _needBindEmail = false;
                    }
                    CapNhatCheDoBuoc1();
                    return;
                }

                bool laPlaceholder = LaEmailNoiBoKhongGuiDuoc(kq.DuLieu.Email);
                if (!laPlaceholder)
                {
                    _emailGocTrenServer = kq.DuLieu.Email!.Trim();
                    if (!_needBindEmailTuServer.HasValue)
                    {
                        _needBindEmail = false;
                        _maskedEmail = CheBotEmail(_emailGocTrenServer);
                    }
                }
                else
                {
                    _emailGocTrenServer = null;
                    if (!_needBindEmailTuServer.HasValue)
                    {
                        _needBindEmail = true;
                        _maskedEmail = string.Empty;
                    }
                }

                CapNhatCheDoBuoc1();
                if (_buocOtp == 1) FocusTabHienTai();
            }
            catch
            {
                _daTaiTrangThaiServer = true;
                if (!IsDisposed && IsHandleCreated && !_needBindEmailTuServer.HasValue)
                {
                    _emailGocTrenServer = null;
                    _maskedEmail = string.Empty;
                    _needBindEmail = false;
                    CapNhatCheDoBuoc1();
                }
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Enter && _pnlTaoPin.Visible &&
                BoTroNhapLieu.XuLyEnterChuyenO(ActiveControl, new Control[] { _fMatKhauHienTai, _fPin1, _fPin2 }))
            {
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void FocusTabHienTai()
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (_chiTaoHoacDoiPin)
                BeginInvoke(() => _fMatKhauHienTai.Focus());
            else if (_buocOtp == 1)
                BeginInvoke(() => { if (_needBindEmail) _fEmailOtp.Focus(); else _btnXacNhan.Focus(); });
            else
                BeginInvoke(() => _otpInput.Focus());
        }

        private async Task GuiOtpAdminAsync()
        {
            _fEmailOtp.Loi = string.Empty;
            _lblLoiBuoc1.Text = string.Empty;

            if (!_daTaiTrangThaiServer && _laAdminServer && TcpClientHelper.Shared.DangNoi)
                await TaiEmailTuServerAsync();

            string? emailNhap = null;
            if (_needBindEmail)
            {
                string email = _fEmailOtp.Text.Trim();
                if (!CauHinhCucBo.KiemTraEmailHopLe(email, out string loiEmail, choPhepNoiBo: false))
                {
                    _fEmailOtp.Loi = loiEmail;
                    _fEmailOtp.Focus();
                    return;
                }
                emailNhap = email;
            }

            _btnHuy.Enabled = false;
            _btnXacNhan.Enabled = false;
            _btnXacNhan.DangXuLy = true;
            _btnXacNhan.Text = "Đang gửi email...";

            try
            {
                if (!TcpClientHelper.Shared.DangNoi)
                {
                    _lblLoiBuoc1.Text = "Chưa kết nối được tới máy chủ để gửi email OTP. Vui lòng kiểm tra kết nối và thử lại.";
                    return;
                }

                string sendPayload = JsonSerializer.Serialize(new
                {
                    TenDangNhap = _username,
                    NeedBindEmail = _needBindEmail,
                    NewEmail = emailNhap,
                    PendingAuthToken = _pendingAuthToken
                });

                BaseResponse resp = await TcpClientHelper.Shared.SendAsync(
                    LenhAdminOtpSend, sendPayload, CancellationToken.None, TimeSpan.FromSeconds(8));

                if (resp.Status == ErrorCode.Success)
                {
                    _dungLenhAdminOtp = true;
                    string? maskedResp = null;
                    if (!string.IsNullOrWhiteSpace(resp.Payload))
                    {
                        try
                        {
                            using JsonDocument doc = JsonDocument.Parse(resp.Payload);
                            if (ThuLayThuocTinhJson(doc.RootElement, "MaskedEmail", out JsonElement pMask) &&
                                pMask.ValueKind == JsonValueKind.String)
                            {
                                maskedResp = pMask.GetString();
                            }
                        }
                        catch
                        {
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(maskedResp))
                        _maskedEmail = maskedResp!;

                    _emailDaGuiOtp = _needBindEmail ? emailNhap! : (_emailGocTrenServer ?? string.Empty);
                    _lblTieuDeHopMailBuoc2.Text = _needBindEmail
                        ? "Bước 2/2: Nhập mã OTP xác nhận liên kết email"
                        : "Bước 2/2: Đã gửi mã OTP tới email đã liên kết";
                    _lblEmailNhanOtp.Text = _needBindEmail
                        ? emailNhap!
                        : (string.IsNullOrWhiteSpace(_maskedEmail)
                            ? (string.IsNullOrWhiteSpace(_emailDaGuiOtp) ? "Email đã liên kết trên máy chủ" : CheBotEmail(_emailDaGuiOtp))
                            : _maskedEmail);
                    _otpInput.Xoa();
                    _lblLoiOtp.Text = string.Empty;
                    _lblThongBaoGuiLai.Text = string.Empty;
                    BatDemNguocGuiLai();
                    ChuyenBuocOtp(2);
                    return;
                }

                if (resp.Status == ErrorCode.NotFound)
                {
                    if (!_needBindEmail && !string.IsNullOrWhiteSpace(_emailGocTrenServer))
                    {
                        KetQuaXacThuc kq = await AppServices.Auth.GuiOtpQuenMatKhauAsync(_emailGocTrenServer, _username);
                        if (kq.Ma == MaKetQua.ThanhCong)
                        {
                            _dungLenhAdminOtp = false;
                            _emailDaGuiOtp = _emailGocTrenServer;
                            _lblTieuDeHopMailBuoc2.Text = "Bước 2/2: Đã gửi mã OTP tới email đã liên kết";
                            _lblEmailNhanOtp.Text = string.IsNullOrWhiteSpace(_maskedEmail)
                                ? CheBotEmail(_emailGocTrenServer)
                                : _maskedEmail;
                            _otpInput.Xoa();
                            _lblLoiOtp.Text = string.Empty;
                            _lblThongBaoGuiLai.Text = string.Empty;
                            BatDemNguocGuiLai();
                            ChuyenBuocOtp(2);
                            return;
                        }

                        _lblLoiBuoc1.Text = kq.Ma == MaKetQua.LoiKetNoi
                            ? "Không kết nối được tới máy chủ để gửi email OTP. Vui lòng thử lại."
                            : (kq.ThongBao ?? "Không thể gửi mã OTP tới email đã liên kết.");
                        return;
                    }

                    _lblLoiBuoc1.Text =
                        "Tính năng tự liên kết email lần đầu hiện chưa được kích hoạt trên máy chủ. Quản trị viên có thẩm quyền vui lòng cập nhật email xác thực cho tài khoản trong cơ sở dữ liệu rồi đăng nhập lại.";
                    return;
                }

                _lblLoiBuoc1.Text = string.IsNullOrWhiteSpace(resp.Message)
                    ? "Không thể gửi mã OTP lúc này. Vui lòng thử lại."
                    : resp.Message;
            }
            catch (Exception ex) when (ex is SocketException or IOException or TimeoutException)
            {
                _lblLoiBuoc1.Text = "Không kết nối được tới máy chủ để gửi email OTP. Vui lòng kiểm tra kết nối và thử lại.";
            }
            catch
            {
                _lblLoiBuoc1.Text = "Không thể gửi yêu cầu xác thực email lúc này. Vui lòng thử lại.";
            }
            finally
            {
                if (!IsDisposed)
                {
                    _btnXacNhan.DangXuLy = false;
                    bool khoaViThieuEmail = _laAdminServer && !_chiTaoHoacDoiPin && _daTaiTrangThaiServer &&
                        !_needBindEmail && string.IsNullOrWhiteSpace(_emailGocTrenServer) && string.IsNullOrWhiteSpace(_maskedEmail);
                    _btnXacNhan.Enabled = !khoaViThieuEmail;
                    _btnHuy.Enabled = true;
                    if (_buocOtp == 1)
                        _btnXacNhan.Text = "Gửi mã OTP qua email";
                }
            }
        }

        private async Task GuiLaiOtpAdminAsync()
        {
            if (_giayConLai > 0) return;
            _lblLoiOtp.Text = string.Empty;
            _lblThongBaoGuiLai.Text = string.Empty;
            _btnGuiLai.Enabled = false;

            try
            {
                if (_dungLenhAdminOtp)
                {
                    string sendPayload = JsonSerializer.Serialize(new
                    {
                        TenDangNhap = _username,
                        NeedBindEmail = _needBindEmail,
                        NewEmail = _needBindEmail ? _emailDaGuiOtp : null,
                        PendingAuthToken = _pendingAuthToken
                    });

                    BaseResponse resp = await TcpClientHelper.Shared.SendAsync(
                        LenhAdminOtpSend, sendPayload, CancellationToken.None, TimeSpan.FromSeconds(8));

                    if (resp.Status == ErrorCode.Success)
                    {
                        _otpInput.Xoa();
                        BatDemNguocGuiLai();
                        _lblThongBaoGuiLai.ForeColor = AppTheme.PhuDam;
                        _lblThongBaoGuiLai.Text = "Đã gửi lại mã OTP 6 chữ số tới email của bạn.";
                        _otpInput.Focus();
                        return;
                    }

                    _lblThongBaoGuiLai.ForeColor = AppTheme.Loi;
                    _lblThongBaoGuiLai.Text = string.IsNullOrWhiteSpace(resp.Message)
                        ? "Không thể gửi lại mã xác nhận."
                        : resp.Message;
                    CapNhatNutGuiLai();
                    return;
                }

                KetQuaXacThuc kq = await AppServices.Auth.GuiOtpQuenMatKhauAsync(_emailDaGuiOtp, _username);
                if (kq.Ma == MaKetQua.ThanhCong)
                {
                    _otpInput.Xoa();
                    BatDemNguocGuiLai();
                    _lblThongBaoGuiLai.ForeColor = AppTheme.PhuDam;
                    _lblThongBaoGuiLai.Text = "Đã gửi lại mã OTP 6 chữ số tới email của bạn.";
                    _otpInput.Focus();
                    return;
                }

                _lblThongBaoGuiLai.ForeColor = AppTheme.Loi;
                _lblThongBaoGuiLai.Text = kq.Ma == MaKetQua.LoiKetNoi
                    ? "Không kết nối được tới máy chủ. Vui lòng thử lại."
                    : (kq.ThongBao ?? "Không thể gửi lại mã xác nhận.");
                CapNhatNutGuiLai();
            }
            catch (Exception ex) when (ex is SocketException or IOException or TimeoutException)
            {
                _lblThongBaoGuiLai.ForeColor = AppTheme.Loi;
                _lblThongBaoGuiLai.Text = "Không kết nối được tới máy chủ. Vui lòng thử lại.";
                CapNhatNutGuiLai();
            }
            catch
            {
                _lblThongBaoGuiLai.ForeColor = AppTheme.Loi;
                _lblThongBaoGuiLai.Text = "Không thể gửi lại mã xác nhận lúc này.";
                CapNhatNutGuiLai();
            }
        }

        private async Task XacNhanAsync()
        {
            if (!_chiTaoHoacDoiPin)
            {
                if (_buocOtp == 1)
                {
                    await GuiOtpAdminAsync();
                    return;
                }

                _lblLoiOtp.Text = string.Empty;
                _lblThongBaoGuiLai.Text = string.Empty;
                string otp = _otpInput.Ma.Trim();
                if (otp.Length != 6 || !otp.All(char.IsDigit))
                {
                    _lblLoiOtp.Text = "Mã OTP không hợp lệ. Vui lòng nhập đủ 6 chữ số.";
                    _otpInput.Focus();
                    return;
                }

                _btnHuy.Enabled = false;
                _btnXacNhan.Enabled = false;
                _btnXacNhan.DangXuLy = true;
                _btnXacNhan.Text = "Đang xác minh...";

                try
                {
                    if (_dungLenhAdminOtp)
                    {
                        string verifyPayload = JsonSerializer.Serialize(new
                        {
                            TenDangNhap = _username,
                            OtpCode = otp,
                            NeedBindEmail = _needBindEmail,
                            NewEmail = _needBindEmail ? _emailDaGuiOtp : null,
                            PendingAuthToken = _pendingAuthToken
                        });

                        BaseResponse resp = await TcpClientHelper.Shared.SendAsync(
                            LenhAdminOtpVerify, verifyPayload, CancellationToken.None, TimeSpan.FromSeconds(8));

                        if (resp.Status == ErrorCode.Success)
                        {
                            if (_needBindEmail && !string.IsNullOrWhiteSpace(_emailDaGuiOtp))
                            {
                                CauHinhCucBo.CapNhatEmailQuanTri(_username, _emailDaGuiOtp);
                                CauHinhCucBo.LuuEmailNguoiDung(_username, _emailDaGuiOtp);
                            }
                            _demNguocOtp.Stop();
                            DialogResult = DialogResult.OK;
                            Close();
                            return;
                        }

                        _lblLoiOtp.Text = string.IsNullOrWhiteSpace(resp.Message)
                            ? "Mã OTP không đúng hoặc đã hết hạn."
                            : resp.Message;
                        _otpInput.Xoa();
                        _otpInput.Focus();
                        return;
                    }

                    KetQuaXacThuc kq = await AppServices.Auth.XacThucOtpQuenMatKhauAsync(_emailDaGuiOtp, otp);
                    if (kq.Ma == MaKetQua.LoiKetNoi)
                    {
                        _lblThongBaoGuiLai.ForeColor = AppTheme.Loi;
                        _lblThongBaoGuiLai.Text = "Không kết nối được tới máy chủ. Vui lòng thử lại.";
                        return;
                    }
                    if (kq.Ma != MaKetQua.ThanhCong || string.IsNullOrWhiteSpace(kq.ResetToken))
                    {
                        _lblLoiOtp.Text = string.IsNullOrWhiteSpace(kq.ThongBao)
                            ? "Mã OTP không đúng hoặc đã hết hạn."
                            : kq.ThongBao;
                        _otpInput.Xoa();
                        _otpInput.Focus();
                        return;
                    }

                    _demNguocOtp.Stop();
                    DialogResult = DialogResult.OK;
                    Close();
                    return;
                }
                catch (Exception ex) when (ex is SocketException or IOException or TimeoutException)
                {
                    _lblThongBaoGuiLai.ForeColor = AppTheme.Loi;
                    _lblThongBaoGuiLai.Text = "Không kết nối được tới máy chủ. Vui lòng thử lại.";
                    return;
                }
                catch
                {
                    _lblThongBaoGuiLai.ForeColor = AppTheme.Loi;
                    _lblThongBaoGuiLai.Text = "Không thể xác minh mã lúc này. Vui lòng thử lại.";
                    return;
                }
                finally
                {
                    if (!IsDisposed)
                    {
                        _btnXacNhan.DangXuLy = false;
                        _btnXacNhan.Enabled = true;
                        _btnHuy.Enabled = true;
                        _btnXacNhan.Text = "Xác minh OTP";
                    }
                }
            }

            _lblLoiTaoPin.Text = string.Empty;
            string mk = _fMatKhauHienTai.Text;
            if (string.IsNullOrEmpty(mk))
            {
                _lblLoiTaoPin.Text = "Vui lòng nhập mật khẩu hiện tại để xác nhận.";
                _fMatKhauHienTai.Focus();
                return;
            }
            bool mkHopLe = (_kiemTraMatKhau != null && _kiemTraMatKhau(mk))
                        || CauHinhCucBo.XacThucTaiKhoanQuanTri(_username, mk, out _);
            if (!mkHopLe)
            {
                _lblLoiTaoPin.Text = "Mật khẩu tài khoản hiện tại chưa chính xác.";
                _fMatKhauHienTai.Clear();
                _fMatKhauHienTai.Focus();
                return;
            }

            if (_xoaPin)
            {
                CauHinhCucBo.XoaMaPinAdmin(_username);
                DialogResult = DialogResult.OK;
                Close();
                return;
            }

            string p1 = _fPin1.Text.Trim();
            string p2 = _fPin2.Text.Trim();
            if (p1.Length != 6 || !p1.All(char.IsDigit))
            {
                _lblLoiTaoPin.Text = "Mã PIN phải gồm đúng 6 chữ số (0–9).";
                _fPin1.Focus();
                return;
            }
            if (!string.Equals(p1, p2, StringComparison.Ordinal))
            {
                _lblLoiTaoPin.Text = "Mã PIN nhập lại không trùng khớp.";
                _fPin2.Focus();
                return;
            }

            CauHinhCucBo.LuuMaPinAdmin(_username, p1);
            DialogResult = DialogResult.OK;
            Close();
        }

        public static bool HienXacThucDangNhap(
            IWin32Window? owner,
            string username,
            string vaiTro,
            bool cheDoCapture = false,
            bool laAdminServer = false,
            bool? needBindEmail = null,
            string? maskedEmail = null,
            string? pendingAuthToken = null)
        {
            if (cheDoCapture) return true;
            using var dlg = new HopThoaiXacThuc2LopAdmin(
                username, vaiTro, chiTaoHoacDoiPin: false, xoaPin: false, kiemTraMatKhau: null,
                laAdminServer: laAdminServer, needBindEmail: needBindEmail,
                maskedEmail: maskedEmail, pendingAuthToken: pendingAuthToken);
            return dlg.ShowDialog(owner) == DialogResult.OK;
        }

        public static bool HienTaoHoacDoiMaPin(IWin32Window? owner, string username, Func<string, bool>? kiemTraMatKhau = null)
        {
            using var dlg = new HopThoaiXacThuc2LopAdmin(username, "Quản trị viên", chiTaoHoacDoiPin: true, xoaPin: false, kiemTraMatKhau);
            return dlg.ShowDialog(owner) == DialogResult.OK;
        }

        public static bool HienXoaMaPin(IWin32Window? owner, string username, Func<string, bool>? kiemTraMatKhau = null)
        {
            using var dlg = new HopThoaiXacThuc2LopAdmin(username, "Quản trị viên", chiTaoHoacDoiPin: true, xoaPin: true, kiemTraMatKhau);
            return dlg.ShowDialog(owner) == DialogResult.OK;
        }

        internal static void ChupMauChoCapture(string outPath)
        {
            using var dlg = new HopThoaiXacThuc2LopAdmin("admin01", "SystemAdmin", chiTaoHoacDoiPin: false)
            {
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-2400, -2400)
            };
            dlg.Show();
            Application.DoEvents();
            using var bmp = new Bitmap(Math.Max(1, dlg.Width), Math.Max(1, dlg.Height), System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            dlg.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            bmp.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
            dlg.Close();
        }
    }

    /// <summary>
    /// Hop thoai Xac thuc lai (Step-up / Sudo Mode) truoc cac thao tac nhay cam:
    /// Xoa danh muc, Dang xuat cuong buc, Cap/Thu hoi quyen ContentAdmin, Xem/Sao chep thong tin cuu ho 115.
    /// </summary>
    internal sealed class HopThoaiStepUpAdmin : Form
    {
        private readonly string _username;
        private readonly Func<string, bool>? _kiemTraMatKhau;
        private readonly O6SoPin _pin = new(anKyTu: true);
        private readonly FormField _fMatKhau = new();
        private readonly ONhapBoGoc _txtLyDo = new() { PlaceholderText = "Nhập lý do thao tác (tối thiểu 5 ký tự để ghi vết Audit Log)..." };
        private readonly Label _lblLoi = new();
        private readonly FlatButton _btnHuy = new();
        private readonly FlatButton _btnXacNhan = new();

        public string LyDo { get; private set; } = string.Empty;

        private HopThoaiStepUpAdmin(string username, string tieuDe, string moTaRuiRo, Func<string, bool>? kiemTraMatKhau = null)
        {
            _username = username;
            _kiemTraMatKhau = kiemTraMatKhau;
            Text = "Xác thực thao tác nhạy cảm";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = AppTheme.NenTrang;
            Font = AppTheme.ChuThuong;
            ClientSize = new Size(this.Px(496), this.Px(418));

            int pad = this.Px(24);
            int w = ClientSize.Width - pad * 2;

            var pnlBanner = new Panel { Bounds = new Rectangle(pad, this.Px(16), w, this.Px(76)), BackColor = Color.FromArgb(254, 242, 242) };
            pnlBanner.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(0.6f, 0.6f, pnlBanner.Width - 1.5f, pnlBanner.Height - 1.5f);
                using var p = AppTheme.DuongBoGoc(r, this.Px(10));
                using (var b = new SolidBrush(Color.FromArgb(254, 242, 242))) g.FillPath(b, p);
                using (var pen = new Pen(Color.FromArgb(252, 165, 165), 1.2f)) g.DrawPath(pen, p);
                int szIc = this.Px(22);
                LucideIcons.Draw(g, LucideIconKind.TriangleAlert, new RectangleF(this.Px(12), this.Px(12), szIc, szIc), AppTheme.Loi, 2.0f);
                TextRenderer.DrawText(g, tieuDe, AppTheme.ChuDam,
                    new Rectangle(this.Px(42), this.Px(10), pnlBanner.Width - this.Px(54), this.Px(22)),
                    AppTheme.Loi, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, moTaRuiRo, AppTheme.ChuNho,
                    new Rectangle(this.Px(42), this.Px(34), pnlBanner.Width - this.Px(54), this.Px(36)),
                    AppTheme.Chu, TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            };
            Controls.Add(pnlBanner);

            bool daCoPin = CauHinhCucBo.DaCoMaPinAdmin(_username);
            var lblPin = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Text = $"Mã PIN khóa màn hình của {_username} (6 số) *",
                Font = AppTheme.ChuNhoDam,
                ForeColor = AppTheme.TieuDeMau,
                Visible = daCoPin,
                Bounds = new Rectangle(pad, pnlBanner.Bottom + this.Px(14), w, this.Px(22))
            };
            _pin.Visible = daCoPin;
            _pin.Bounds = new Rectangle(pad, lblPin.Bottom + this.Px(6), w, this.Px(56));

            _fMatKhau.ThuGon = true;
            _fMatKhau.Nhan = $"Mật khẩu tài khoản {_username} (chưa thiết lập PIN)";
            _fMatKhau.BatBuoc = true;
            _fMatKhau.LaMatKhau = true;
            _fMatKhau.IconTrai = LucideIconKind.Lock;
            _fMatKhau.PlaceholderText = "Nhập mật khẩu tài khoản quản trị để xác nhận";
            _fMatKhau.Visible = !daCoPin;
            _fMatKhau.Location = new Point(pad, pnlBanner.Bottom + this.Px(14));
            _fMatKhau.Width = w;

            int yLyDo = daCoPin ? _pin.Bottom + this.Px(12) : _fMatKhau.Bottom + this.Px(12);
            var lblLyDo = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Text = "Lý do thao tác (bắt buộc lưu vết Audit Log) *",
                Font = AppTheme.ChuNhoDam,
                ForeColor = AppTheme.TieuDeMau,
                Bounds = new Rectangle(pad, yLyDo, w, this.Px(22))
            };
            _txtLyDo.Bounds = new Rectangle(pad, lblLyDo.Bottom + this.Px(6), w, this.Px(42));

            _lblLoi.AutoSize = false;
            _lblLoi.UseMnemonic = false;
            _lblLoi.Font = AppTheme.ChuNhoDam;
            _lblLoi.ForeColor = AppTheme.Loi;
            _lblLoi.TextAlign = ContentAlignment.TopLeft;
            _lblLoi.Bounds = new Rectangle(pad, _txtLyDo.Bottom + this.Px(6), w, this.Px(38));

            int yFoot = ClientSize.Height - this.Px(56);
            _btnHuy.Text = "Hủy";
            _btnHuy.Kieu = KieuNut.Vien;
            _btnHuy.BanKinhBo = 8;
            _btnHuy.Bounds = new Rectangle(pad, yFoot, this.Px(104), this.Px(40));
            _btnHuy.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            _btnXacNhan.Text = "Xác nhận thực hiện";
            _btnXacNhan.Kieu = KieuNut.DoSang;
            _btnXacNhan.BanKinhBo = 8;
            _btnXacNhan.Bounds = new Rectangle(ClientSize.Width - pad - this.Px(196), yFoot, this.Px(196), this.Px(40));
            _btnXacNhan.Click += (_, _) => XacNhan();

            Controls.AddRange(new Control[] { lblPin, _pin, _fMatKhau, lblLyDo, _txtLyDo, _lblLoi, _btnHuy, _btnXacNhan });
            AcceptButton = _btnXacNhan;
            CancelButton = _btnHuy;
            Shown += (_, _) => { if (daCoPin) _pin.Focus(); else _fMatKhau.Focus(); };
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Enter &&
                BoTroNhapLieu.XuLyEnterChuyenO(ActiveControl, new Control[] { _pin, _fMatKhau, _txtLyDo }))
            {
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void XacNhan()
        {
            if (CauHinhCucBo.DaCoMaPinAdmin(_username))
            {
                string ma = _pin.Ma;
                if (ma.Length != 6)
                {
                    _lblLoi.Text = "Vui lòng nhập đủ 6 chữ số Mã PIN khóa màn hình.";
                    _pin.Focus();
                    return;
                }
                if (!CauHinhCucBo.KiemTraMaPinAdmin(_username, ma))
                {
                    _lblLoi.Text = "Mã PIN không chính xác.";
                    _pin.Xoa();
                    _pin.Focus();
                    return;
                }
            }
            else
            {
                string mk = _fMatKhau.Text;
                if (string.IsNullOrEmpty(mk))
                {
                    _lblLoi.Text = "Vui lòng nhập mật khẩu tài khoản để xác nhận.";
                    _fMatKhau.Focus();
                    return;
                }
                bool hopLe = (_kiemTraMatKhau != null && _kiemTraMatKhau(mk))
                          || CauHinhCucBo.XacThucTaiKhoanQuanTri(_username, mk, out _);
                if (!hopLe)
                {
                    _lblLoi.Text = "Mật khẩu xác nhận không chính xác.";
                    _fMatKhau.Clear();
                    _fMatKhau.Focus();
                    return;
                }
            }

            string lyDo = _txtLyDo.Text.Trim();
            if (lyDo.Length < 5)
            {
                _lblLoi.Text = "Vui lòng nhập lý do rõ ràng (tối thiểu 5 ký tự) để ghi Audit Log.";
                _txtLyDo.Focus();
                return;
            }

            LyDo = lyDo;
            DialogResult = DialogResult.OK;
            Close();
        }

        public static bool XacThucThaoTacNhayCam(
            IWin32Window? owner,
            string? username,
            string tieuDe,
            string moTaRuiRo,
            out string lyDo,
            bool boQuaNeuCapture = false,
            Func<string, bool>? kiemTraMatKhau = null)
        {
            if (boQuaNeuCapture)
            {
                lyDo = "Kiểm thử giao diện tự động";
                return true;
            }
            string user = string.IsNullOrWhiteSpace(username) ? "admin01" : username.Trim();
            using var dlg = new HopThoaiStepUpAdmin(user, tieuDe, moTaRuiRo, kiemTraMatKhau);
            if (dlg.ShowDialog(owner) == DialogResult.OK)
            {
                lyDo = dlg.LyDo;
                return true;
            }
            lyDo = string.Empty;
            return false;
        }
    }

    /// <summary>
    /// Man hinh khoa nhanh phien bang Ma PIN 6 chu so (tuong tu khoa man hinh Zalo, dung cho ca 3 vai tro).
    /// </summary>
    internal sealed class HopThoaiKhoaManHinhAdmin : Form
    {
        private readonly string _username;
        private readonly O6SoPin _pin = new(anKyTu: true);
        private readonly Label _lblLoi = new();
        private readonly FlatButton _btnMo = new();
        private readonly FlatButton _btnDangXuat = new();
        private int _soLanSai;

        private HopThoaiKhoaManHinhAdmin(string username, string hoTen, string vaiTro)
        {
            _username = username;
            Text = "Màn hình đang khóa";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ControlBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = AppTheme.NenTrang;
            Font = AppTheme.ChuThuong;
            ClientSize = new Size(this.Px(456), this.Px(356));

            bool laUser = string.Equals(vaiTro, "User", StringComparison.OrdinalIgnoreCase);
            var pnlTop = new Panel { Bounds = new Rectangle(0, 0, ClientSize.Width, this.Px(92)), BackColor = Color.FromArgb(15, 38, 71) };
            pnlTop.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int sz = this.Px(30);
                LucideIcons.Draw(g, LucideIconKind.Lock, new RectangleF((pnlTop.Width - sz) / 2f, this.Px(14), sz, sz), Color.White, 2.0f);
                string nhanHeader = laUser ? $"Màn hình đang khóa · {hoTen}" : $"Màn hình đang khóa · {hoTen} ({vaiTro})";
                TextRenderer.DrawText(g, nhanHeader, AppTheme.ChuDam,
                    new Rectangle(this.Px(18), this.Px(50), pnlTop.Width - this.Px(36), this.Px(26)),
                    Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            Controls.Add(pnlTop);

            int pad = this.Px(26);
            int w = ClientSize.Width - pad * 2;
            var lblMoi = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Text = "Nhập Mã PIN 6 chữ số để mở lại phiên làm việc (vẫn giữ kết nối máy chủ):",
                Font = AppTheme.ChuThuong,
                ForeColor = AppTheme.Chu,
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(pad, pnlTop.Bottom + this.Px(16), w, this.Px(36))
            };
            _pin.Bounds = new Rectangle(pad, lblMoi.Bottom + this.Px(8), w, this.Px(58));

            _lblLoi.AutoSize = false;
            _lblLoi.UseMnemonic = false;
            _lblLoi.Font = AppTheme.ChuNhoDam;
            _lblLoi.ForeColor = AppTheme.Loi;
            _lblLoi.TextAlign = ContentAlignment.TopCenter;
            _lblLoi.Bounds = new Rectangle(pad, _pin.Bottom + this.Px(6), w, this.Px(38));

            int yFoot = ClientSize.Height - this.Px(58);
            _btnDangXuat.Text = "Đăng xuất tài khoản";
            _btnDangXuat.Kieu = KieuNut.DoSang;
            _btnDangXuat.BanKinhBo = 8;
            _btnDangXuat.Bounds = new Rectangle(pad, yFoot, this.Px(176), this.Px(40));
            _btnDangXuat.Click += (_, _) => { DialogResult = DialogResult.Abort; Close(); };

            _btnMo.Text = "Mở khóa";
            _btnMo.Kieu = KieuNut.Chinh;
            _btnMo.BanKinhBo = 8;
            _btnMo.Bounds = new Rectangle(ClientSize.Width - pad - this.Px(160), yFoot, this.Px(160), this.Px(40));
            _btnMo.Click += (_, _) => ThuMoKhoa();

            Controls.AddRange(new Control[] { lblMoi, _pin, _lblLoi, _btnDangXuat, _btnMo });
            AcceptButton = _btnMo;
            Shown += (_, _) => _pin.Focus();
        }

        private void ThuMoKhoa()
        {
            string ma = _pin.Ma;
            if (ma.Length != 6)
            {
                _lblLoi.Text = "Vui lòng nhập đủ 6 chữ số mã PIN.";
                _pin.Focus();
                return;
            }
            if (!CauHinhCucBo.DaCoMaPinAdmin(_username) || !CauHinhCucBo.KiemTraMaPinAdmin(_username, ma))
            {
                _soLanSai++;
                _pin.Xoa();
                _pin.Focus();
                if (_soLanSai >= 5)
                {
                    HopThoaiThongBao.HienCanhBao(this, "Nhập sai PIN quá 5 lần",
                        "Để bảo vệ tài khoản, phiên hiện tại sẽ được đăng xuất về màn hình Đăng nhập.");
                    DialogResult = DialogResult.Abort;
                    Close();
                    return;
                }
                _lblLoi.Text = $"Mã PIN không đúng (sai {_soLanSai}/5 lần). Quên PIN? Hãy bấm \"Đăng xuất tài khoản\".";
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        public static bool HienKhoaManHinh(Form owner, string username, string hoTen, string vaiTro)
        {
            using var nen = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Bounds = owner.Bounds,
                BackColor = Color.FromArgb(15, 23, 42),
                Opacity = 0.65
            };
            nen.Show(owner);
            try
            {
                using var dlg = new HopThoaiKhoaManHinhAdmin(username, hoTen, vaiTro);
                return dlg.ShowDialog(nen) == DialogResult.OK;
            }
            finally
            {
                nen.Close();
                owner.Activate();
            }
        }
    }

    /// <summary>
    /// Hop thoai Cap tai khoan Quan tri vien moi (chi dung ben trong he thong cho SystemAdmin,
    /// kem Step-up PIN va Audit Log; khong con nhanh test ngoai Cong Dang nhap).
    /// </summary>
    internal sealed class HopThoaiCapTaiKhoanAdmin : Form
    {
        private readonly string _nguoiCap;
        private readonly Panel _pnlHeader = new();
        private readonly Panel _pnlTaoMoi = new();
        private readonly FormField _fHoTen = new() { ThuGon = true };
        private readonly FormField _fTenDangNhap = new() { ThuGon = true };
        private readonly FormField _fEmail = new() { ThuGon = true };
        private readonly Label _lblVaiTro = new()
        {
            AutoSize = false,
            UseMnemonic = false,
            Text = "Vai trò *"
        };
        private readonly NhomNutChonDon _chonVaiTro = new("Bác sĩ / Biên tập y khoa", "Quản trị viên hệ thống");
        private readonly FormField _fMatKhau = new() { ThuGon = true, LaMatKhau = true };
        private readonly FormField _fXacNhanMk = new() { ThuGon = true, LaMatKhau = true };
        private readonly FlatButton _btnTaoMkNgauNhien = new();
        private readonly FlatButton _btnCopyMkMoi = new();
        private readonly Label _lblMkGoiY = new();
        private readonly Label _lblLoiTao = new();

        private readonly FlatButton _btnDong = new();
        private readonly FlatButton _btnTaoTaiKhoan = new();

        public TaiKhoanQuanTriItem? TaiKhoanMoi { get; private set; }
        public string LyDoAudit { get; private set; } = string.Empty;
        internal string MatKhauVuaTao { get; private set; } = string.Empty;

        public HopThoaiCapTaiKhoanAdmin(bool tuCongDangNhap = false, string? nguoiCap = null)
        {
            _ = tuCongDangNhap;
            _nguoiCap = string.IsNullOrWhiteSpace(nguoiCap) ? "SystemAdmin" : nguoiCap.Trim();

            Text = "Cấp tài khoản nhân sự nội bộ";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = AppTheme.NenTrang;
            Font = AppTheme.ChuThuong;
            ClientSize = new Size(this.Px(620), this.Px(542));

            TaoGiaoDien();
        }

        private void TaoGiaoDien()
        {
            _pnlHeader.Bounds = new Rectangle(0, 0, ClientSize.Width, this.Px(68));
            _pnlHeader.BackColor = AppTheme.Chinh;
            _pnlHeader.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int szIc = this.Px(26);
                LucideIcons.Draw(g, LucideIconKind.UserCog,
                    new RectangleF(this.Px(22), (_pnlHeader.Height - szIc) / 2f, szIc, szIc),
                    Color.FromArgb(207, 232, 255), 2.1f);
                TextRenderer.DrawText(g, "Cấp tài khoản nhân sự nội bộ", AppTheme.ChuTieuDeThe,
                    new Rectangle(this.Px(58), this.Px(12), ClientSize.Width - this.Px(76), this.Px(24)),
                    Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, "Tạo mới tài khoản Bác sĩ hoặc Quản trị viên hệ thống", AppTheme.ChuNho,
                    new Rectangle(this.Px(58), this.Px(36), ClientSize.Width - this.Px(76), this.Px(20)),
                    Color.FromArgb(219, 234, 254), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            Controls.Add(_pnlHeader);

            int pad = this.Px(24);
            int w = ClientSize.Width - pad * 2;
            int yBody = _pnlHeader.Bottom + this.Px(10);
            int yFoot = ClientSize.Height - this.Px(56);
            int hBody = Math.Max(this.Px(220), yFoot - yBody - this.Px(8));

            TaoTabTaoMoi(pad, yBody, w, hBody);
            Controls.Add(_pnlTaoMoi);

            _btnDong.Text = "Đóng";
            _btnDong.Kieu = KieuNut.Vien;
            _btnDong.BanKinhBo = 8;
            _btnDong.Bounds = new Rectangle(pad, yFoot, this.Px(108), this.Px(40));
            _btnDong.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            _btnTaoTaiKhoan.Text = "Cấp tài khoản";
            _btnTaoTaiKhoan.Kieu = KieuNut.Chinh;
            _btnTaoTaiKhoan.BanKinhBo = 8;
            _btnTaoTaiKhoan.LucideIcon = LucideIconKind.UserCog;
            _btnTaoTaiKhoan.Bounds = new Rectangle(ClientSize.Width - pad - this.Px(174), yFoot, this.Px(174), this.Px(40));
            _btnTaoTaiKhoan.Click += (_, _) => XuLyTaoTaiKhoan();

            Controls.AddRange(new Control[] { _btnDong, _btnTaoTaiKhoan });
            AcceptButton = _btnTaoTaiKhoan;
            CancelButton = _btnDong;
            Shown += (_, _) => BeginInvoke(() => _fHoTen.Focus());
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Enter &&
                BoTroNhapLieu.XuLyEnterChuyenO(ActiveControl, new Control[] { _fHoTen, _fTenDangNhap, _fEmail, _fMatKhau, _fXacNhanMk }))
            {
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void TaoTabTaoMoi(int pad, int yBody, int w, int hBody)
        {
            _pnlTaoMoi.Bounds = new Rectangle(pad, yBody, w, hBody);
            _pnlTaoMoi.BackColor = AppTheme.NenTrang;

            _fHoTen.Nhan = "Họ và tên *";
            _fHoTen.PlaceholderText = "VD: BS. Nguyễn Văn A";
            _fHoTen.IconTrai = LucideIconKind.User;
            _fHoTen.TextChanged += (_, _) => BoTriTabTaoMoi();

            _fTenDangNhap.Nhan = "Tên đăng nhập *";
            _fTenDangNhap.PlaceholderText = "VD: bs_nguyenvana";
            _fTenDangNhap.MaxLength = 20;
            _fTenDangNhap.IconTrai = LucideIconKind.UserCog;
            _fTenDangNhap.TextChanged += (_, _) => BoTriTabTaoMoi();

            _fEmail.Nhan = "Email nhận thông tin đăng nhập *";
            _fEmail.PlaceholderText = "VD: ten@gmail.com, ten@gm.edu.vn hoặc email công việc";
            _fEmail.IconTrai = LucideIconKind.Mail;
            _fEmail.TextChanged += (_, _) => BoTriTabTaoMoi();

            _lblVaiTro.Font = AppTheme.ChuNhoDam;
            _lblVaiTro.ForeColor = AppTheme.TieuDeMau;
            _chonVaiTro.AccentColor = AppTheme.Chinh;
            _chonVaiTro.AccentBg = AppTheme.ChipXanh;

            _fMatKhau.Nhan = "Mật khẩu *";
            _fMatKhau.PlaceholderText = "8–64 ký tự (chữ + số)";
            _fMatKhau.MaxLength = 64;
            _fMatKhau.IconTrai = LucideIconKind.Lock;
            _fMatKhau.TextChanged += (_, _) => BoTriTabTaoMoi();

            _fXacNhanMk.Nhan = "Nhập lại mật khẩu *";
            _fXacNhanMk.PlaceholderText = "Nhập lại mật khẩu";
            _fXacNhanMk.MaxLength = 64;
            _fXacNhanMk.IconTrai = LucideIconKind.Lock;
            _fXacNhanMk.TextChanged += (_, _) => BoTriTabTaoMoi();

            _btnTaoMkNgauNhien.Text = "Tạo MK ngẫu nhiên";
            _btnTaoMkNgauNhien.Kieu = KieuNut.Vien;
            _btnTaoMkNgauNhien.BanKinhBo = 6;
            _btnTaoMkNgauNhien.Font = AppTheme.ChuNhoDam;
            _btnTaoMkNgauNhien.Click += (_, _) =>
            {
                string mk = TaoMatKhauManh();
                _fMatKhau.Loi = string.Empty;
                _fXacNhanMk.Loi = string.Empty;
                _fMatKhau.Text = mk;
                _fXacNhanMk.Text = mk;
                _lblMkGoiY.Text = $"MK mới: {mk}";
                BoTriTabTaoMoi();
            };

            _btnCopyMkMoi.Text = "Sao chép MK";
            _btnCopyMkMoi.Kieu = KieuNut.Vien;
            _btnCopyMkMoi.BanKinhBo = 6;
            _btnCopyMkMoi.Font = AppTheme.ChuNhoDam;
            _btnCopyMkMoi.Click += (_, _) =>
            {
                if (string.IsNullOrEmpty(_fMatKhau.Text)) return;
                try { Clipboard.SetText(_fMatKhau.Text); } catch { }
                _lblMkGoiY.Text = "Đã sao chép mật khẩu vào bộ nhớ tạm.";
            };

            _lblMkGoiY.AutoSize = false;
            _lblMkGoiY.UseMnemonic = false;
            _lblMkGoiY.Text = "Hệ thống gửi tên ĐN & MK qua email";
            _lblMkGoiY.Font = AppTheme.ChuNho;
            _lblMkGoiY.ForeColor = AppTheme.ChuPhu;
            _lblMkGoiY.TextAlign = ContentAlignment.MiddleLeft;

            _lblLoiTao.AutoSize = false;
            _lblLoiTao.UseMnemonic = false;
            _lblLoiTao.Font = AppTheme.ChuNhoDam;
            _lblLoiTao.ForeColor = AppTheme.Loi;

            _pnlTaoMoi.Controls.AddRange(new Control[]
            {
                _fHoTen, _fTenDangNhap, _fEmail, _lblVaiTro, _chonVaiTro,
                _fMatKhau, _fXacNhanMk, _btnTaoMkNgauNhien, _btnCopyMkMoi, _lblMkGoiY, _lblLoiTao
            });

            BoTriTabTaoMoi();
        }

        private void BoTriTabTaoMoi()
        {
            int w = _pnlTaoMoi.Width;
            if (w <= 40) return;

            int y = 0;
            int gap = this.Px(12);
            int rowGap = this.Px(6);
            int halfW = (w - gap) / 2;

            _fHoTen.Location = new Point(0, y);
            _fHoTen.Width = halfW;
            _fTenDangNhap.Location = new Point(halfW + gap, y);
            _fTenDangNhap.Width = w - halfW - gap;
            y = Math.Max(_fHoTen.Bottom, _fTenDangNhap.Bottom) + rowGap;

            _fEmail.Location = new Point(0, y);
            _fEmail.Width = w;
            y = _fEmail.Bottom + rowGap;

            _lblVaiTro.Bounds = new Rectangle(0, y, w, this.Px(20));
            _chonVaiTro.Bounds = new Rectangle(0, y + this.Px(22), w, this.Px(38));
            y = _chonVaiTro.Bottom + this.Px(8);

            _fMatKhau.Location = new Point(0, y);
            _fMatKhau.Width = halfW;
            _fXacNhanMk.Location = new Point(halfW + gap, y);
            _fXacNhanMk.Width = w - halfW - gap;
            y = Math.Max(_fMatKhau.Bottom, _fXacNhanMk.Bottom) + rowGap;

            _btnTaoMkNgauNhien.Bounds = new Rectangle(0, y, this.Px(148), this.Px(30));
            _btnCopyMkMoi.Bounds = new Rectangle(_btnTaoMkNgauNhien.Right + this.Px(8), y, this.Px(106), this.Px(30));
            _lblMkGoiY.Bounds = new Rectangle(_btnCopyMkMoi.Right + this.Px(10), y, Math.Max(80, w - _btnCopyMkMoi.Right - this.Px(10)), this.Px(30));
            y += this.Px(36);

            _lblLoiTao.Bounds = new Rectangle(0, y, w, this.Px(36));
        }

        private static string TaoMatKhauManh()
        {
            const string letters = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz";
            const string digits = "23456789";
            Span<char> chars = stackalloc char[10];
            for (int i = 0; i < 6; i++)
                chars[i] = letters[RandomNumberGenerator.GetInt32(letters.Length)];
            chars[6] = '@';
            for (int i = 7; i < 10; i++)
                chars[i] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
            return new string(chars);
        }

        private void XuLyTaoTaiKhoan()
        {
            _fHoTen.Loi = string.Empty;
            _fTenDangNhap.Loi = string.Empty;
            _fEmail.Loi = string.Empty;
            _fMatKhau.Loi = string.Empty;
            _fXacNhanMk.Loi = string.Empty;
            _lblLoiTao.Text = string.Empty;

            if (!CauHinhCucBo.KiemTraThongTinTaiKhoanQuanTri(
                _fTenDangNhap.Text,
                _fHoTen.Text,
                _fEmail.Text,
                _fMatKhau.Text,
                out string loiTruong,
                out string truongLoi))
            {
                FormField target = truongLoi switch
                {
                    "HoTen" => _fHoTen,
                    "TenDangNhap" => _fTenDangNhap,
                    "Email" => _fEmail,
                    _ => _fMatKhau
                };
                target.Loi = loiTruong;
                _lblLoiTao.Text = loiTruong;
                BoTriTabTaoMoi();
                target.Focus();
                return;
            }

            string mk1 = _fMatKhau.Text;
            string mk2 = _fXacNhanMk.Text;
            if (string.IsNullOrEmpty(mk2))
            {
                _fXacNhanMk.Loi = "Vui lòng nhập lại mật khẩu xác nhận.";
                _lblLoiTao.Text = "Vui lòng nhập lại mật khẩu xác nhận.";
                BoTriTabTaoMoi();
                _fXacNhanMk.Focus();
                return;
            }
            if (!string.Equals(mk1, mk2, StringComparison.Ordinal))
            {
                _fXacNhanMk.Loi = "Mật khẩu nhập lại không khớp.";
                _lblLoiTao.Text = "Mật khẩu nhập lại không khớp.";
                BoTriTabTaoMoi();
                _fXacNhanMk.Focus();
                return;
            }

            BoTriTabTaoMoi();

            string vaiTro = _chonVaiTro.SelectedIndex == 1 ? "SystemAdmin" : "ContentAdmin";
            string tenVaiTro = _chonVaiTro.SelectedIndex == 1 ? "Quản trị viên hệ thống" : "Bác sĩ / Biên tập y khoa";
            string tenCap = _fTenDangNhap.Text.Trim();
            if (!HopThoaiStepUpAdmin.XacThucThaoTacNhayCam(
                this,
                _nguoiCap,
                $"Cấp tài khoản {tenCap} ({tenVaiTro})?",
                "Tài khoản nội bộ mới sẽ đăng nhập được ngay qua Cổng Quản trị · Bác sĩ (2FA).",
                out string lyDo))
            {
                return;
            }

            if (!CauHinhCucBo.ThemTaiKhoanQuanTri(
                _fTenDangNhap.Text,
                _fHoTen.Text,
                _fEmail.Text,
                vaiTro,
                mk1,
                _nguoiCap,
                out string loi,
                out TaiKhoanQuanTriItem? moi) || moi == null)
            {
                _lblLoiTao.Text = loi;
                return;
            }

            TaiKhoanMoi = moi;
            LyDoAudit = lyDo;
            MatKhauVuaTao = mk1;
            DialogResult = DialogResult.OK;
            Close();
        }

        internal static void ChupMauChoCapture(string outPath, int tabIndex = 0)
        {
            _ = tabIndex;
            using var dlg = new HopThoaiCapTaiKhoanAdmin(tuCongDangNhap: false, nguoiCap: "admin01")
            {
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-2400, -2400)
            };
            dlg.Show();
            Application.DoEvents();
            using var bmp = new Bitmap(Math.Max(1, dlg.Width), Math.Max(1, dlg.Height), System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            dlg.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            bmp.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
            dlg.Close();
        }
    }

    /// <summary>
    /// Hop thoai tao Khoa truy cap 6 so (Passkey cuc bo) gan voi Thiet bi tin cay hien tai.
    /// </summary>
    internal sealed class HopThoaiTaoKhoaTruyCap : Form
    {
        private readonly string _username;
        private readonly string _tenMay;
        private readonly FormField _fTenKhoa = new() { ThuGon = true };
        private readonly Label _lblMa1 = new();
        private readonly O6SoPin _pin1 = new(anKyTu: true);
        private readonly Label _lblMa2 = new();
        private readonly O6SoPin _pin2 = new(anKyTu: true);
        private readonly Label _lblLoi = new();
        private readonly FlatButton _btnHuy = new();
        private readonly FlatButton _btnTao = new();

        public KhoaTruyCapItem? KhoaMoi { get; private set; }

        public HopThoaiTaoKhoaTruyCap(string username, string tenMay)
        {
            _username = username;
            _tenMay = tenMay;

            Text = "Thêm khóa truy cập cho thiết bị tin cậy";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = AppTheme.NenTrang;
            Font = AppTheme.ChuThuong;
            ClientSize = new Size(this.Px(476), this.Px(416));

            TaoGiaoDien();
        }

        private void TaoGiaoDien()
        {
            var pnlHead = new Panel { Bounds = new Rectangle(0, 0, ClientSize.Width, this.Px(68)), BackColor = AppTheme.Chinh };
            pnlHead.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int szIc = this.Px(24);
                LucideIcons.Draw(g, LucideIconKind.KeyRound,
                    new RectangleF(this.Px(20), (pnlHead.Height - szIc) / 2f, szIc, szIc), Color.White, 2.0f);
                TextRenderer.DrawText(g, "Thêm Khóa truy cập (Passkey)", AppTheme.ChuTieuDeThe,
                    new Rectangle(this.Px(54), this.Px(12), ClientSize.Width - this.Px(70), this.Px(24)),
                    Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, $"Thiết bị tin cậy: {_tenMay} · Tài khoản: {_username}", AppTheme.ChuNho,
                    new Rectangle(this.Px(54), this.Px(36), ClientSize.Width - this.Px(70), this.Px(20)),
                    Color.FromArgb(226, 232, 240), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            Controls.Add(pnlHead);

            int pad = this.Px(24);
            int w = ClientSize.Width - pad * 2;
            int y = pnlHead.Bottom + this.Px(14);

            _fTenKhoa.Nhan = "Tên gợi nhớ khóa truy cập *";
            _fTenKhoa.PlaceholderText = "VD: Laptop cá nhân (Windows 11)";
            _fTenKhoa.Text = $"{_tenMay} — Windows";
            _fTenKhoa.MaxLength = 50;
            _fTenKhoa.IconTrai = LucideIconKind.KeyRound;
            _fTenKhoa.Location = new Point(pad, y);
            _fTenKhoa.Width = w;
            y = _fTenKhoa.Bottom + this.Px(10);

            _lblMa1.AutoSize = false;
            _lblMa1.UseMnemonic = false;
            _lblMa1.Text = "Mã khóa truy cập (6 chữ số) *";
            _lblMa1.Font = AppTheme.ChuNhoDam;
            _lblMa1.ForeColor = AppTheme.TieuDeMau;
            _lblMa1.Bounds = new Rectangle(pad, y, w, this.Px(20));
            y = _lblMa1.Bottom + this.Px(4);

            _pin1.Bounds = new Rectangle(pad, y, w, this.Px(54));
            y = _pin1.Bottom + this.Px(10);

            _lblMa2.AutoSize = false;
            _lblMa2.UseMnemonic = false;
            _lblMa2.Text = "Nhập lại mã khóa truy cập *";
            _lblMa2.Font = AppTheme.ChuNhoDam;
            _lblMa2.ForeColor = AppTheme.TieuDeMau;
            _lblMa2.Bounds = new Rectangle(pad, y, w, this.Px(20));
            y = _lblMa2.Bottom + this.Px(4);

            _pin2.Bounds = new Rectangle(pad, y, w, this.Px(54));
            y = _pin2.Bottom + this.Px(8);

            _lblLoi.AutoSize = false;
            _lblLoi.UseMnemonic = false;
            _lblLoi.Font = AppTheme.ChuNhoDam;
            _lblLoi.ForeColor = AppTheme.Loi;
            _lblLoi.TextAlign = ContentAlignment.TopLeft;
            _lblLoi.Bounds = new Rectangle(pad, y, w, this.Px(36));

            int yFoot = ClientSize.Height - this.Px(54);
            _btnHuy.Text = "Hủy";
            _btnHuy.Kieu = KieuNut.Vien;
            _btnHuy.BanKinhBo = 8;
            _btnHuy.Bounds = new Rectangle(pad, yFoot, this.Px(104), this.Px(38));
            _btnHuy.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            _btnTao.Text = "Lưu khóa truy cập";
            _btnTao.Kieu = KieuNut.Chinh;
            _btnTao.BanKinhBo = 8;
            _btnTao.LucideIcon = LucideIconKind.ShieldCheck;
            _btnTao.Bounds = new Rectangle(ClientSize.Width - pad - this.Px(186), yFoot, this.Px(186), this.Px(38));
            _btnTao.Click += (_, _) => Luu();

            Controls.AddRange(new Control[] { _fTenKhoa, _lblMa1, _pin1, _lblMa2, _pin2, _lblLoi, _btnHuy, _btnTao });
            AcceptButton = _btnTao;
            CancelButton = _btnHuy;
            Shown += (_, _) => BeginInvoke(() => _pin1.Focus());
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Enter &&
                BoTroNhapLieu.XuLyEnterChuyenO(ActiveControl, new Control[] { _fTenKhoa, _pin1, _pin2 }))
            {
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Luu()
        {
            _fTenKhoa.Loi = string.Empty;
            _lblLoi.Text = string.Empty;

            string ten = _fTenKhoa.Text.Trim();
            if (ten.Length < 2)
            {
                _fTenKhoa.Loi = "Tên gợi nhớ khóa cần ít nhất 2 ký tự.";
                _lblLoi.Text = _fTenKhoa.Loi;
                _fTenKhoa.Focus();
                return;
            }

            string m1 = _pin1.Ma;
            string m2 = _pin2.Ma;
            if (m1.Length != 6)
            {
                _lblLoi.Text = "Vui lòng nhập đủ 6 chữ số mã khóa truy cập.";
                _pin1.Focus();
                return;
            }
            if (!string.Equals(m1, m2, StringComparison.Ordinal))
            {
                _lblLoi.Text = "Mã khóa nhập lại không trùng khớp.";
                _pin2.Xoa();
                _pin2.Focus();
                return;
            }

            if (!CauHinhCucBo.ThemKhoaTruyCap(_username, ten, _tenMay, m1, out string loi, out var moi) || moi == null)
            {
                _lblLoi.Text = loi;
                return;
            }

            KhoaMoi = moi;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    /// <summary>
    /// Hop thoai kiem tra nhanh Khoa truy cap 6 so tren thiet bi tin cay.
    /// </summary>
    internal sealed class HopThoaiKiemTraKhoaTruyCap : Form
    {
        private readonly string _username;
        private readonly string _tenMay;
        private readonly O6SoPin _pin = new(anKyTu: true);
        private readonly Label _lblLoi = new();
        private readonly FlatButton _btnDong = new();
        private readonly FlatButton _btnKiemTra = new();

        public HopThoaiKiemTraKhoaTruyCap(string username, string tenMay)
        {
            _username = username;
            _tenMay = tenMay;

            Text = "Xác nhận bằng Khóa truy cập";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = AppTheme.NenTrang;
            Font = AppTheme.ChuThuong;
            ClientSize = new Size(this.Px(440), this.Px(274));

            int pad = this.Px(24);
            int w = ClientSize.Width - pad * 2;

            var lblTitle = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Text = "Xác nhận Khóa truy cập trên thiết bị tin cậy",
                Font = AppTheme.ChuTieuDeThe,
                ForeColor = AppTheme.TieuDeMau,
                Bounds = new Rectangle(pad, this.Px(18), w, this.Px(26))
            };
            var lblSub = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Text = $"Nhập mã khóa 6 số đã lưu cho tài khoản {_username} trên máy {_tenMay}:",
                Font = AppTheme.ChuNho,
                ForeColor = AppTheme.ChuPhu,
                Bounds = new Rectangle(pad, lblTitle.Bottom + this.Px(4), w, this.Px(34))
            };

            _pin.Bounds = new Rectangle(pad, lblSub.Bottom + this.Px(8), w, this.Px(56));
            _lblLoi.AutoSize = false;
            _lblLoi.UseMnemonic = false;
            _lblLoi.Font = AppTheme.ChuNhoDam;
            _lblLoi.ForeColor = AppTheme.Loi;
            _lblLoi.TextAlign = ContentAlignment.TopLeft;
            _lblLoi.Bounds = new Rectangle(pad, _pin.Bottom + this.Px(8), w, this.Px(36));

            int yFoot = ClientSize.Height - this.Px(54);
            _btnDong.Text = "Đóng";
            _btnDong.Kieu = KieuNut.Vien;
            _btnDong.BanKinhBo = 8;
            _btnDong.Bounds = new Rectangle(pad, yFoot, this.Px(100), this.Px(38));
            _btnDong.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            _btnKiemTra.Text = "Xác nhận khóa";
            _btnKiemTra.Kieu = KieuNut.Chinh;
            _btnKiemTra.BanKinhBo = 8;
            _btnKiemTra.Bounds = new Rectangle(ClientSize.Width - pad - this.Px(160), yFoot, this.Px(160), this.Px(38));
            _btnKiemTra.Click += (_, _) => XacNhan();

            Controls.AddRange(new Control[] { lblTitle, lblSub, _pin, _lblLoi, _btnDong, _btnKiemTra });
            AcceptButton = _btnKiemTra;
            CancelButton = _btnDong;
            Shown += (_, _) => BeginInvoke(() => _pin.Focus());
        }

        private void XacNhan()
        {
            string ma = _pin.Ma;
            if (ma.Length != 6)
            {
                _lblLoi.Text = "Vui lòng nhập đủ 6 chữ số khóa truy cập.";
                _pin.Focus();
                return;
            }

            if (!CauHinhCucBo.KiemTraKhoaTruyCap(_username, _tenMay, ma))
            {
                _lblLoi.Text = "Khóa truy cập không khớp trên thiết bị này.";
                _pin.Xoa();
                _pin.Focus();
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }
    }

    /// <summary>
    /// Hop thoai cau hinh ket noi nang cao mo bang Ctrl+Shift+N o man Dang nhap (dung khi demo nhieu may).
    /// </summary>
    internal sealed class HopThoaiCauHinhKetNoiNangCao : Form
    {
        private readonly OTich _chkTuDong = new();
        private readonly FlatButton _btnTimTuDong = new();
        private readonly FormField _fHost = new() { ThuGon = true };
        private readonly FormField _fPort = new() { ThuGon = true };
        private readonly Label _lblTrangThai = new();
        private readonly FlatButton _btnDong = new();
        private readonly FlatButton _btnLuu = new();
        private readonly FlatButton _btnKiemTra = new();

        public HopThoaiCauHinhKetNoiNangCao()
        {
            Text = "Cấu hình kết nối nâng cao";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = AppTheme.NenTrang;
            Font = AppTheme.ChuThuong;
            ClientSize = new Size(this.Px(480), this.Px(332));

            TaoGiaoDien();
        }

        private void TaoGiaoDien()
        {
            int pad = this.Px(24);
            int w = ClientSize.Width - pad * 2;
            int y = this.Px(18);

            var lblTitle = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Text = "Cấu hình kết nối nâng cao",
                Font = AppTheme.ChuTieuDeThe,
                ForeColor = AppTheme.TieuDeMau,
                Bounds = new Rectangle(pad, y, w, this.Px(26))
            };
            y = lblTitle.Bottom + this.Px(10);

            int wBtnTim = this.Px(124);
            _btnTimTuDong.Text = "Tìm tự động";
            _btnTimTuDong.Kieu = KieuNut.Vien;
            _btnTimTuDong.BanKinhBo = 8;
            _btnTimTuDong.Font = AppTheme.ChuNhoDam;
            _btnTimTuDong.Bounds = new Rectangle(pad + w - wBtnTim, y, wBtnTim, this.Px(34));
            _btnTimTuDong.Click += async (_, _) => await TimTuDongAsync();

            _chkTuDong.Text = "Tự động tìm máy chủ nội bộ";
            _chkTuDong.Font = AppTheme.ChuThuong;
            _chkTuDong.ForeColor = AppTheme.Chu;
            _chkTuDong.BackColor = AppTheme.NenTrang;
            _chkTuDong.Checked = CauHinhCucBo.TuDongDoServerLan;
            _chkTuDong.Bounds = new Rectangle(pad, y + this.Px(3), w - wBtnTim - this.Px(10), this.Px(28));
            _chkTuDong.CheckedChanged += (_, _) => CauHinhCucBo.TuDongDoServerLan = _chkTuDong.Checked;
            y = _btnTimTuDong.Bottom + this.Px(12);

            int wPort = this.Px(120);
            int wHost = w - wPort - this.Px(12);

            _fHost.Nhan = "Địa chỉ máy chủ *";
            _fHost.PlaceholderText = "VD: 127.0.0.1 hoặc tên miền máy chủ";
            _fHost.Text = string.IsNullOrWhiteSpace(CauHinhCucBo.DiaChiServerThuCong)
                ? TcpClientHelper.Shared.Host
                : CauHinhCucBo.DiaChiServerThuCong;
            _fHost.Location = new Point(pad, y);
            _fHost.Width = wHost;

            _fPort.Nhan = "Cổng kết nối *";
            _fPort.PlaceholderText = "5000";
            _fPort.MaxLength = 5;
            _fPort.Text = (CauHinhCucBo.CongTcpServer > 0 ? CauHinhCucBo.CongTcpServer : TcpClientHelper.Shared.Port).ToString();
            _fPort.Location = new Point(_fHost.Right + this.Px(12), y);
            _fPort.Width = wPort;
            y = Math.Max(_fHost.Bottom, _fPort.Bottom) + this.Px(10);

            _lblTrangThai.AutoSize = false;
            _lblTrangThai.UseMnemonic = false;
            _lblTrangThai.Font = AppTheme.ChuNho;
            _lblTrangThai.ForeColor = AppTheme.ChuPhu;
            _lblTrangThai.Bounds = new Rectangle(pad, y, w, this.Px(36));

            int yFoot = ClientSize.Height - this.Px(54);
            _btnDong.Text = "Đóng";
            _btnDong.Kieu = KieuNut.Vien;
            _btnDong.BanKinhBo = 8;
            _btnDong.Bounds = new Rectangle(pad, yFoot, this.Px(90), this.Px(38));
            _btnDong.Click += (_, _) => Close();

            int wCheck = this.Px(152);
            int wSave = this.Px(134);
            _btnKiemTra.Text = "Kiểm tra kết nối";
            _btnKiemTra.Kieu = KieuNut.Chinh;
            _btnKiemTra.BanKinhBo = 8;
            _btnKiemTra.Font = AppTheme.ChuNhoDam;
            _btnKiemTra.Bounds = new Rectangle(pad + w - wCheck, yFoot, wCheck, this.Px(38));
            _btnKiemTra.Click += async (_, _) => await ApDungAsync(chiKiemTra: true);

            _btnLuu.Text = "Lưu & Áp dụng";
            _btnLuu.Kieu = KieuNut.Vien;
            _btnLuu.BanKinhBo = 8;
            _btnLuu.Font = AppTheme.ChuNhoDam;
            _btnLuu.Bounds = new Rectangle(_btnKiemTra.Left - this.Px(8) - wSave, yFoot, wSave, this.Px(38));
            _btnLuu.Click += async (_, _) => await ApDungAsync(chiKiemTra: false);

            Controls.AddRange(new Control[]
            {
                lblTitle, _chkTuDong, _btnTimTuDong, _fHost, _fPort, _lblTrangThai, _btnDong, _btnLuu, _btnKiemTra
            });
            CancelButton = _btnDong;
        }

        private async Task TimTuDongAsync()
        {
            _btnTimTuDong.Enabled = false;
            _lblTrangThai.ForeColor = AppTheme.ChuPhu;
            _lblTrangThai.Text = "Đang tìm máy chủ trong mạng nội bộ...";
            try
            {
                bool found = await TcpClientHelper.Shared.ThuDoServerQuaUdpAsync(1500);
                if (IsDisposed) return;
                if (found)
                {
                    CauHinhCucBo.DiaChiServerThuCong = TcpClientHelper.Shared.Host;
                    _fHost.Text = TcpClientHelper.Shared.Host;
                    _lblTrangThai.ForeColor = AppTheme.ThanhCong;
                    _lblTrangThai.Text = $"Đã tìm thấy máy chủ nội bộ ({TcpClientHelper.Shared.Host}).";
                }
                else
                {
                    _lblTrangThai.ForeColor = AppTheme.CamDam;
                    _lblTrangThai.Text = "Không tìm thấy máy chủ nội bộ. Bạn có thể nhập tay địa chỉ máy chủ.";
                }
            }
            finally
            {
                if (!IsDisposed) _btnTimTuDong.Enabled = true;
            }
        }

        private async Task ApDungAsync(bool chiKiemTra)
        {
            string host = _fHost.Text.Trim();
            if (string.IsNullOrWhiteSpace(host))
            {
                _lblTrangThai.ForeColor = AppTheme.Loi;
                _lblTrangThai.Text = "Vui lòng nhập địa chỉ máy chủ.";
                _fHost.Focus();
                return;
            }
            if (!int.TryParse(_fPort.Text.Trim(), out int port) || port < 1 || port > 65535)
            {
                _lblTrangThai.ForeColor = AppTheme.Loi;
                _lblTrangThai.Text = "Cổng kết nối phải nằm trong khoảng 1–65535.";
                _fPort.Focus();
                return;
            }

            bool daDoi = !string.Equals(TcpClientHelper.Shared.Host, host, StringComparison.OrdinalIgnoreCase) ||
                         TcpClientHelper.Shared.Port != port;
            CauHinhCucBo.DiaChiServerThuCong = host;
            CauHinhCucBo.CongTcpServer = port;
            TcpClientHelper.Shared.Host = host;
            TcpClientHelper.Shared.Port = port;
            if (daDoi) TcpClientHelper.Shared.NgatKetNoi();

            _btnLuu.Enabled = false;
            _btnKiemTra.Enabled = false;
            _lblTrangThai.ForeColor = AppTheme.ChuPhu;
            _lblTrangThai.Text = chiKiemTra ? "Đang kiểm tra kết nối..." : "Đang áp dụng cấu hình...";
            try
            {
                bool ok = await TcpClientHelper.Shared.PingAsync(TimeSpan.FromSeconds(4));
                if (IsDisposed) return;
                _lblTrangThai.ForeColor = ok ? AppTheme.ThanhCong : AppTheme.Loi;
                _lblTrangThai.Text = ok
                    ? "Kết nối ổn định."
                    : "Không thể kết nối máy chủ. Kiểm tra lại địa chỉ và cổng kết nối.";
            }
            finally
            {
                if (!IsDisposed)
                {
                    _btnLuu.Enabled = true;
                    _btnKiemTra.Enabled = true;
                }
            }
        }
    }
}
