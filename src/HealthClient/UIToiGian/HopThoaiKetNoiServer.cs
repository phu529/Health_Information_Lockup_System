using System.Drawing;
using System.Windows.Forms;
using HealthClient.Network;
using HealthShared;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Hộp thoại cho phép cấu hình IP/Hostname + cổng Server và kiểm tra từng tầng TCP / TLS / PING ngay trên Client.
    /// </summary>
    internal sealed class HopThoaiKetNoiServer : Form
    {
        private readonly Label _lblTieuDe = new();
        private readonly Label _lblMoTa = new();
        private readonly FormField _fHost = new();
        private readonly FormField _fPort = new();
        private readonly FlatButton _btnDoLan = new();
        private readonly FlatButton _btnMacDinh = new();
        private readonly FlatButton _btnKiemTra = new();
        private readonly Panel _khungKetQua = new();
        private readonly TextBox _txtKetQua = new();
        private readonly FlatButton _btnDong = new();
        private readonly FlatButton _btnLuu = new();

        private readonly CancellationTokenSource _cts = new();

        public HopThoaiKetNoiServer()
        {
            Text = "Cấu hình & Kiểm tra Máy chủ";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = AppTheme.NenTrang;
            Font = AppTheme.ChuThuong;
            ClientSize = new Size(this.Px(548), this.Px(508));

            int pad = this.Px(24);
            int w = ClientSize.Width - pad * 2;

            _lblTieuDe.AutoSize = false;
            _lblTieuDe.UseMnemonic = false;
            _lblTieuDe.Font = AppTheme.ChuMucLon;
            _lblTieuDe.ForeColor = AppTheme.TieuDeMau;
            _lblTieuDe.Text = "Kết nối tới Máy chủ (HealthServer)";
            _lblTieuDe.TextAlign = ContentAlignment.MiddleLeft;
            _lblTieuDe.Bounds = new Rectangle(pad, this.Px(16), w, this.Px(32));

            _lblMoTa.AutoSize = false;
            _lblMoTa.UseMnemonic = false;
            _lblMoTa.Font = AppTheme.ChuNho;
            _lblMoTa.ForeColor = AppTheme.ChuPhu;
            _lblMoTa.Text = "Hỗ trợ IP LAN (cùng Wi-Fi/Hotspot), IP VPN (Tailscale/Radmin) hoặc host:port từ ngrok/Cloudflare.";
            _lblMoTa.TextAlign = ContentAlignment.TopLeft;
            _lblMoTa.Bounds = new Rectangle(pad, _lblTieuDe.Bottom + this.Px(4), w, this.Px(38));

            int wPort = this.Px(118);
            int wHost = w - wPort - this.Px(12);
            int yInput = _lblMoTa.Bottom + this.Px(6);

            _fHost.Nhan = "Địa chỉ IP / Hostname (hoặc host:port)";
            _fHost.IconTrai = LucideIconKind.Monitor;
            _fHost.HienNutXoa = true;
            _fHost.PlaceholderText = "VD: 192.168.1.10 hoặc 0.tcp.ap.ngrok.io:14321";
            _fHost.Text = TcpClientHelper.Shared.Host;
            _fHost.Location = new Point(pad, yInput);
            _fHost.Width = wHost;

            _fPort.Nhan = "Cổng TCP";
            _fPort.PlaceholderText = "5000";
            _fPort.MaxLength = 5;
            _fPort.Text = TcpClientHelper.Shared.Port.ToString();
            _fPort.Location = new Point(_fHost.Right + this.Px(12), yInput);
            _fPort.Width = wPort;

            int yAct = _fHost.Bottom + this.Px(4);
            int wDo = this.Px(134);
            int wMacDinh = this.Px(148);
            int wKiemTra = w - wDo - wMacDinh - this.Px(16);

            _btnDoLan.Text = "Dò LAN (UDP)";
            _btnDoLan.Kieu = KieuNut.Vien;
            _btnDoLan.BanKinhBo = 8;
            _btnDoLan.Font = AppTheme.ChuNhoDam;
            _btnDoLan.Bounds = new Rectangle(pad, yAct, wDo, this.Px(38));
            _btnDoLan.Click += BtnDoLan_Click;

            _btnMacDinh.Text = "Về 127.0.0.1:5000";
            _btnMacDinh.Kieu = KieuNut.Vien;
            _btnMacDinh.BanKinhBo = 8;
            _btnMacDinh.Font = AppTheme.ChuNhoDam;
            _btnMacDinh.Bounds = new Rectangle(_btnDoLan.Right + this.Px(8), yAct, wMacDinh, this.Px(38));
            _btnMacDinh.Click += (_, _) =>
            {
                _fHost.Text = "127.0.0.1";
                _fPort.Text = ProtocolConstants.DefaultTcpPort.ToString();
                _fHost.Loi = string.Empty;
                _fPort.Loi = string.Empty;
                GhiKetQua("Đã đặt lại về máy cục bộ 127.0.0.1:5000. Bấm \"Kiểm tra\" hoặc \"Lưu & Áp dụng\".");
            };

            _btnKiemTra.Text = "Kiểm tra (TCP + TLS + PING)";
            _btnKiemTra.Kieu = KieuNut.Chinh;
            _btnKiemTra.BanKinhBo = 8;
            _btnKiemTra.Font = AppTheme.ChuNhoDam;
            _btnKiemTra.Bounds = new Rectangle(_btnMacDinh.Right + this.Px(8), yAct, wKiemTra, this.Px(38));
            _btnKiemTra.Click += BtnKiemTra_Click;

            int yLog = _btnKiemTra.Bottom + this.Px(14);
            int hLog = this.Px(164);
            _khungKetQua.Bounds = new Rectangle(pad, yLog, w, hLog);
            _khungKetQua.BackColor = AppTheme.Nen;
            _khungKetQua.Padding = new Padding(this.Px(10));
            _khungKetQua.Paint += (_, e) =>
            {
                using var p = new Pen(AppTheme.Vien, 1);
                e.Graphics.DrawRectangle(p, 0, 0, _khungKetQua.Width - 1, _khungKetQua.Height - 1);
            };

            _txtKetQua.Multiline = true;
            _txtKetQua.ReadOnly = true;
            _txtKetQua.BorderStyle = BorderStyle.None;
            _txtKetQua.ScrollBars = ScrollBars.Vertical;
            _txtKetQua.Dock = DockStyle.Fill;
            _txtKetQua.BackColor = AppTheme.Nen;
            _txtKetQua.ForeColor = AppTheme.Chu;
            _txtKetQua.Font = new Font("Consolas", 9.5f);
            _khungKetQua.Controls.Add(_txtKetQua);

            int yBot = _khungKetQua.Bottom + this.Px(14);
            int wLuu = this.Px(168);
            int wDong = this.Px(108);

            _btnLuu.Text = "Lưu & Áp dụng";
            _btnLuu.Kieu = KieuNut.Chinh;
            _btnLuu.BanKinhBo = 10;
            _btnLuu.Font = AppTheme.ChuNut;
            _btnLuu.Bounds = new Rectangle(pad + w - wLuu, yBot, wLuu, this.Px(42));
            _btnLuu.Click += BtnLuu_Click;

            _btnDong.Text = "Đóng";
            _btnDong.Kieu = KieuNut.Vien;
            _btnDong.BanKinhBo = 10;
            _btnDong.Font = AppTheme.ChuNut;
            _btnDong.Bounds = new Rectangle(_btnLuu.Left - this.Px(10) - wDong, yBot, wDong, this.Px(42));
            _btnDong.Click += (_, _) => Close();

            Controls.AddRange(new Control[]
            {
                _lblTieuDe, _lblMoTa, _fHost, _fPort,
                _btnDoLan, _btnMacDinh, _btnKiemTra,
                _khungKetQua, _btnDong, _btnLuu
            });

            AcceptButton = _btnKiemTra;
            CancelButton = _btnDong;

            GhiKetQua(
                $"Đang cấu hình: {TcpClientHelper.Shared.Host}:{TcpClientHelper.Shared.Port}\r\n" +
                "Bấm \"Kiểm tra (TCP + TLS + PING)\" để xác thực kết nối thật và lấy SHA-256 chứng chỉ.");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _cts.Cancel();
                _cts.Dispose();
            }
            base.Dispose(disposing);
        }

        private bool DocVaKiemTraNhap(out string host, out int port)
        {
            _fHost.Loi = string.Empty;
            _fPort.Loi = string.Empty;
            host = string.Empty;
            port = ProtocolConstants.DefaultTcpPort;

            string rawPort = _fPort.Text.Trim();
            int defaultPort = ProtocolConstants.DefaultTcpPort;
            if (rawPort.Length > 0)
            {
                if (!int.TryParse(rawPort, out defaultPort) || defaultPort is < 1 or > 65535)
                {
                    _fPort.Loi = "Cổng 1-65535.";
                    _fPort.Focus();
                    return false;
                }
            }

            if (!TcpClientHelper.TryParseHostPort(_fHost.Text, out host, out port, defaultPort))
            {
                _fHost.Loi = "Nhập IP, tên miền hoặc host:port hợp lệ.";
                _fHost.Focus();
                return false;
            }

            // Đồng bộ lại vào 2 ô để người dùng nhìn rõ host và port đã tách
            _fHost.Text = host;
            _fPort.Text = port.ToString();
            return true;
        }

        private void DatDangXuLy(bool dangXuLy)
        {
            _btnDoLan.Enabled = !dangXuLy;
            _btnMacDinh.Enabled = !dangXuLy;
            _btnKiemTra.Enabled = !dangXuLy;
            _btnLuu.Enabled = !dangXuLy;
            _btnKiemTra.Text = dangXuLy ? "Đang kiểm tra..." : "Kiểm tra (TCP + TLS + PING)";
        }

        private async void BtnDoLan_Click(object? sender, EventArgs e)
        {
            DatDangXuLy(true);
            GhiKetQua("Đang gửi UDP Discovery tới cổng 8888 trên các card mạng LAN...");
            try
            {
                string? ip = await DiscoveryService.DiscoverServerIpAsync(2200);
                if (IsDisposed) return;

                if (!string.IsNullOrWhiteSpace(ip))
                {
                    _fHost.Text = ip;
                    if (string.IsNullOrWhiteSpace(_fPort.Text))
                        _fPort.Text = ProtocolConstants.DefaultTcpPort.ToString();
                    GhiKetQua(
                        $"[TÌM THẤY LAN] Máy chủ phản hồi từ IP: {ip}\r\n" +
                        "Bấm \"Kiểm tra (TCP + TLS + PING)\" hoặc \"Lưu & Áp dụng\".");
                }
                else
                {
                    GhiKetQua(
                        "[KHÔNG THẤY UDP 8888]\r\n" +
                        "- Nếu 2 máy khác Wi-Fi/mạng: UDP Broadcast không đi qua router -> dùng Tailscale/Radmin hoặc ngrok và nhập IP/host:port thủ công.\r\n" +
                        "- Nếu cùng Wi-Fi/Hotspot: kiểm tra HealthServer đã mở Firewall UDP 8888 và TCP 5000 chưa.");
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed) GhiKetQua($"Lỗi dò LAN: {ex.Message}");
            }
            finally
            {
                if (!IsDisposed) DatDangXuLy(false);
            }
        }

        private async void BtnKiemTra_Click(object? sender, EventArgs e)
        {
            if (!DocVaKiemTraNhap(out string host, out int port))
                return;

            DatDangXuLy(true);
            GhiKetQua($"Đang kiểm tra TCP -> TLS 1.2/1.3 -> PING tới {host}:{port}...");
            try
            {
                KetQuaKiemTraKetNoi kq = await TcpClientHelper.Shared.KiemTraKetNoiChiTietAsync(host, port, _cts.Token);
                if (IsDisposed) return;

                if (kq.ThanhCong)
                {
                    GhiKetQua(
                        $"[ĐẠT] {kq.ThongBao}\r\n" +
                        $"Giao thức TLS : {kq.GiaoThucTls}\r\n" +
                        $"Cert SHA-256  : {kq.ThumbprintSha256 ?? "(không rõ)"}\r\n" +
                        $"Độ trễ tổng   : {kq.DoTreMs} ms\r\n" +
                        "Bấm \"Lưu & Áp dụng\" để dùng máy chủ này cho Đăng nhập/Đăng ký.");
                }
                else
                {
                    GhiKetQua(
                        $"[LỖI TẦNG {kq.TangLoi}] {kq.ThongBao}\r\n\r\n" +
                        "Lệnh kiểm tra nhanh trên PowerShell máy Client:\r\n" +
                        $"  Test-NetConnection -ComputerName {host} -Port {port}");
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                if (!IsDisposed) GhiKetQua($"[LỖI] {ex.Message}");
            }
            finally
            {
                if (!IsDisposed) DatDangXuLy(false);
            }
        }

        private void BtnLuu_Click(object? sender, EventArgs e)
        {
            if (!DocVaKiemTraNhap(out string host, out int port))
                return;

            TcpClientHelper.Shared.DatDiaChiServer(host, port, luuCucBo: true);
            DialogResult = DialogResult.OK;
            Close();
        }

        private void GhiKetQua(string noiDung)
        {
            _txtKetQua.Text = noiDung;
        }
    }
}
