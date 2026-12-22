using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using HealthClient.Services;
using HealthShared;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace HealthClient.Network;

public sealed record KetQuaKiemTraKetNoi(
    bool ThanhCong,
    string Host,
    int Port,
    long DoTreMs,
    string? GiaoThucTls,
    string? ThumbprintSha256,
    string? TangLoi,
    string ThongBao);

/// <summary>
/// KẾT NỐI TCP CỦA CLIENT TỚI SERVER (Bước 1.3). Toàn bộ là async nên giao diện không bị treo.
///
/// Cách dùng (từ form hoặc service):
///     BaseResponse kq = await TcpClientHelper.Shared.SendAsync("LOGIN", jsonPayload);
///
/// Cách hoạt động:
///   - Giữ MỘT kết nối mở dùng chung cho cả ứng dụng; chưa nối thì tự nối ở lần gửi đầu,
///     bị rớt thì lần gửi sau tự nối lại.
///   - Mỗi yêu cầu được gắn một RequestId. Một vòng lặp nền đọc phản hồi (mỗi dòng LF một phản hồi)
///     rồi ghép đúng phản hồi với đúng yêu cầu theo RequestId, nên nhiều yêu cầu gửi cùng lúc không lẫn nhau.
///   - Mọi lỗi mạng (không nối được, rớt giữa chừng, hết giờ chờ) được ném ra thành ngoại lệ
///     SocketException / IOException / TimeoutException / AuthenticationException để nơi gọi báo cho người dùng.
/// </summary>
public sealed class TcpClientHelper : IDisposable
{
    /// <summary>Đối tượng dùng chung cho cả ứng dụng (một kết nối duy nhất tới Server).</summary>
    public static TcpClientHelper Shared { get; } = new();

    public const string DefaultAzureHost = "healthvault-uit.eastasia.cloudapp.azure.com";
    public const string DefaultAzureThumbprintSha256 = "FC23492C68D9AC3E328D7A946735942640444BDB924DD87403EAD79BDF57642A";

    /// <summary>
    /// Địa chỉ Server. Mặc định kết nối máy chủ Azure (healthvault-uit.eastasia.cloudapp.azure.com:5000).
    /// Thứ tự ưu tiên: --server host[:port] -> biến môi trường HEALTH_SERVER_HOST/PORT -> server.txt cạnh HealthClient.exe -> cấu hình đã lưu -> DefaultAzureHost:5000.
    /// </summary>
    public string Host { get; set; } = DefaultAzureHost;

    public int Port { get; set; } = ProtocolConstants.DefaultTcpPort;

    private string? _hostTuFile;
    private string? _thumbprintTuFile;

    /// <summary>Phát khi địa chỉ/cổng máy chủ thay đổi (qua UI, CLI hoặc UDP Discovery).</summary>
    public event Action? EndpointChanged;

    private TcpClientHelper()
    {
        string? envHost = Environment.GetEnvironmentVariable("HEALTH_SERVER_HOST");
        string? envPortRaw = Environment.GetEnvironmentVariable("HEALTH_SERVER_PORT");
        int envPort = int.TryParse(envPortRaw, out int ep) && ep is >= 1 and <= 65535
            ? ep
            : ProtocolConstants.DefaultTcpPort;

        if (!string.IsNullOrWhiteSpace(envHost) &&
            TryParseHostPort(envHost, out string parsedHost, out int parsedPort, envPort))
        {
            Host = parsedHost;
            Port = parsedPort;
            return;
        }

        if (DocCauHinhServerCanhExe(envPort) is { } fileConfig)
        {
            Host = fileConfig.Host;
            Port = fileConfig.Port;
            _hostTuFile = fileConfig.Host;
            _thumbprintTuFile = fileConfig.Thumbprint;
            return;
        }

        if (CauHinhCucBo.DocDiaChiServer() is { } saved)
        {
            Host = saved.Host;
            Port = saved.Port;
            return;
        }

        Host = DefaultAzureHost;
        Port = envPort;
    }

    private static (string Host, int Port, string? Thumbprint)? DocCauHinhServerCanhExe(int defaultPort)
    {
        try
        {
            string path = Path.Combine(AppContext.BaseDirectory, "server.txt");
            if (!File.Exists(path)) return null;

            string? host = null;
            int port = defaultPort;
            string? thumbprint = null;

            foreach (string rawLine in File.ReadAllLines(path))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith('#')) continue;

                if (line.StartsWith("thumbprint=", StringComparison.OrdinalIgnoreCase) ||
                    line.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
                {
                    int eq = line.IndexOf('=');
                    string val = line[(eq + 1)..]
                        .Replace(":", string.Empty, StringComparison.Ordinal)
                        .Replace(" ", string.Empty, StringComparison.Ordinal)
                        .Trim();
                    if (val.Length > 0) thumbprint = val;
                    continue;
                }

                if (host is null && TryParseHostPort(line, out string h, out int p, defaultPort))
                {
                    host = h;
                    port = p;
                }
            }

            return host is null ? null : (host, port, thumbprint);
        }
        catch
        {
            return null;
        }
    }

    public static bool TryParseHostPort(
        string? raw,
        out string host,
        out int port,
        int defaultPort = ProtocolConstants.DefaultTcpPort)
    {
        host = string.Empty;
        port = defaultPort is >= 1 and <= 65535 ? defaultPort : ProtocolConstants.DefaultTcpPort;

        if (string.IsNullOrWhiteSpace(raw))
            return false;

        string s = raw.Trim();
        if (s.StartsWith("tcp://", StringComparison.OrdinalIgnoreCase))
            s = s["tcp://".Length..].Trim();

        int slashIdx = s.IndexOf('/');
        if (slashIdx >= 0)
            s = s[..slashIdx].Trim();

        if (s.Length == 0)
            return false;

        if (s.StartsWith('[') && s.IndexOf(']') is int closeIdx && closeIdx > 1)
        {
            string h6 = s[1..closeIdx].Trim();
            string rest = s[(closeIdx + 1)..].Trim();
            if (rest.StartsWith(':') && int.TryParse(rest[1..], out int p6) && p6 is >= 1 and <= 65535)
            {
                host = h6;
                port = p6;
                return host.Length > 0;
            }
            if (rest.Length == 0)
            {
                host = h6;
                return host.Length > 0;
            }
            return false;
        }

        int colonIdx = s.LastIndexOf(':');
        if (colonIdx > 0 && s.IndexOf(':') == colonIdx)
        {
            string portPart = s[(colonIdx + 1)..].Trim();
            if (!int.TryParse(portPart, out int parsedPort) || parsedPort is < 1 or > 65535)
                return false;

            host = s[..colonIdx].Trim();
            port = parsedPort;
            return host.Length > 0;
        }

        host = s;
        return host.Length > 0;
    }

    public void DatDiaChiServer(string host, int port, bool luuCucBo = false)
    {
        if (!TryParseHostPort(host, out string cleanHost, out int parsedPort, port))
            throw new ArgumentException("Địa chỉ máy chủ hoặc cổng không hợp lệ.", nameof(host));

        int cleanPort = parsedPort;
        bool changed = !string.Equals(Host, cleanHost, StringComparison.OrdinalIgnoreCase) || Port != cleanPort;
        Host = cleanHost;
        Port = cleanPort;

        if (luuCucBo)
            CauHinhCucBo.LuuDiaChiServer(cleanHost, cleanPort);

        if (changed)
            NgatKetNoi();

        EndpointChanged?.Invoke();
    }

    /// <summary>
    /// Báo khi kết nối bị mất ngoài ý muốn (Server tắt, rớt mạng). Tham số = lý do.
    /// CHÚ Ý: sự kiện được gọi từ luồng nền. Form muốn cập nhật giao diện phải dùng BeginInvoke.
    /// </summary>
    public event Action<string>? ConnectionLost;

    /// <summary>
    /// Tin Server chủ động đẩy xuống (RequestId rỗng: BROADCAST, NEW_LOGIN_ALERT, FORCED_LOGOUT_NOTICE, EMERGENCY_PUSH, CHAT_RECV).
    /// CHÚ Ý: gọi từ luồng nền; UI phải bọc qua BeginInvoke.
    /// </summary>
    public event Action<BaseResponse>? ServerPushReceived;

    private readonly SemaphoreSlim _khoaUdp = new(1, 1);

    // Một kết nối = socket + luồng + bộ đọc LF + token dừng vòng đọc + bảng yêu cầu đang chờ phản hồi.
    // Bảng chờ nằm TRONG kết nối để kết nối cũ chết không làm hỏng yêu cầu của kết nối mới.
    private sealed record KetNoi(
        TcpClient Client, Stream Luong, LfFrameReader DocLf, CancellationTokenSource DungDoc,
        ConcurrentDictionary<string, TaskCompletionSource<BaseResponse>> DangCho);

    private KetNoi? _ketNoi;
    private readonly SemaphoreSlim _khoaNoi = new(1, 1);   // chỉ một tác vụ được nối tại một thời điểm
    private readonly SemaphoreSlim _khoaGhi = new(1, 1);   // chỉ một tác vụ ghi vào luồng tại một thời điểm
    private bool _daHuy;

    public bool DangNoi => _ketNoi is { Client.Connected: true };

    /// <summary>
    /// Gửi một yêu cầu, chờ phản hồi tương ứng.
    /// payload là chuỗi JSON của đối tượng nghiệp vụ (xem ProtocolHelper.SerializeData), có thể null.
    /// </summary>
    /// <exception cref="TimeoutException">Quá hạn chờ phản hồi.</exception>
    /// <exception cref="IOException">Mất kết nối khi đang gửi/chờ.</exception>
    /// <exception cref="SocketException">Không nối được tới Server.</exception>
    public async Task<BaseResponse> SendAsync(
        string command, string? payload = null,
        CancellationToken token = default, TimeSpan? hanCho = null)
    {
        ObjectDisposedException.ThrowIf(_daHuy, this);

        KetNoi ketNoi = await DamBaoDaNoiAsync(token);

        // Đóng khung yêu cầu: bọc Command, mã RequestId và chuỗi JSON Payload vào đối tượng BaseRequest.
        var yeuCau = new BaseRequest
        {
            Command = command,
            RequestId = Guid.NewGuid().ToString("N")[..12],
            Payload = payload ?? string.Empty
        };

        var cho = new TaskCompletionSource<BaseResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        ketNoi.DangCho[yeuCau.RequestId] = cho;

        try
        {
            // Ghi qua khóa: hai yêu cầu gửi cùng lúc không được trộn byte vào nhau.
            await _khoaGhi.WaitAsync(token);
            try
            {
                // Chuyển toàn bộ BaseRequest thành JSON rồi ghi kèm ký tự xuống dòng (\n) qua luồng TCP/TLS (ketNoi.Luong).
                await LfFraming.WriteAsync(ketNoi.Luong, ProtocolHelper.SerializeData(yeuCau), token);
            }
            catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
            {
                DongKetNoi(ketNoi, "ghi dữ liệu thất bại");
                throw new IOException("Mất kết nối tới Server.", ex);
            }
            finally
            {
                _khoaGhi.Release();
            }

            // Chờ vòng đọc nền trả phản hồi có cùng RequestId, tối đa "hanCho".
            using var gioiHan = CancellationTokenSource.CreateLinkedTokenSource(token);
            gioiHan.CancelAfter(hanCho ?? TimeSpan.FromSeconds(ProtocolConstants.ClientRequestTimeoutSeconds));
            using var dangKy = gioiHan.Token.Register(() => cho.TrySetCanceled(gioiHan.Token));

            try
            {
                return await cho.Task;
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                throw new TimeoutException("Hết thời gian chờ phản hồi từ Server.");
            }
        }
        finally
        {
            ketNoi.DangCho.TryRemove(yeuCau.RequestId, out _);
        }
    }

    /// <summary>Gửi PING, true nếu Server trả PONG kịp hạn. Dùng cho Heartbeat/kiểm tra kết nối.</summary>
    public async Task<bool> PingAsync(TimeSpan? hanCho = null, CancellationToken token = default)
    {
        try
        {
            var kq = await SendAsync(CoreCommands.Ping, null, token, hanCho ?? TimeSpan.FromSeconds(3));
            return kq.Status == ErrorCode.Success;
        }
        catch (Exception ex) when (ex is IOException or SocketException or TimeoutException)
        {
            return false;
        }
    }

    /// <summary>Tự dò địa chỉ IP Server qua UDP cổng 8888 nếu chưa đặt HEALTH_SERVER_HOST hoặc chưa gán Host thủ công.</summary>
    public async Task<bool> ThuDoServerQuaUdpAsync(int timeoutMs = 1200)
    {
        if (Environment.GetEnvironmentVariable("HEALTH_SERVER_HOST") is { Length: > 0 })
            return true;

        if (Port != ProtocolConstants.DefaultTcpPort ||
            (!string.IsNullOrWhiteSpace(Host) &&
             !string.Equals(Host.Trim(), "127.0.0.1", StringComparison.OrdinalIgnoreCase) &&
             !string.Equals(Host.Trim(), "localhost", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        await _khoaUdp.WaitAsync();
        try
        {
            string? ip = await DiscoveryService.DiscoverServerIpAsync(timeoutMs);
            if (!string.IsNullOrWhiteSpace(ip))
            {
                Host = ip.Trim();
                EndpointChanged?.Invoke();
                return true;
            }
            return false;
        }
        catch
        {
            return false;
        }
        finally
        {
            _khoaUdp.Release();
        }
    }

    /// <summary>Đóng kết nối chủ động (gọi khi thoát ứng dụng). Có thể nối lại bằng SendAsync.</summary>
    public void NgatKetNoi()
    {
        if (_ketNoi is { } k) DongKetNoi(k, "ngắt chủ động", baoMat: false);
    }

    public void Dispose()
    {
        _daHuy = true;
        NgatKetNoi();
    }

    // ------------------------------------------------------------------
    // Bên dưới là phần nội bộ
    // ------------------------------------------------------------------

    /// <summary>Có kết nối còn sống thì dùng lại, không thì nối mới.</summary>
    private async Task<KetNoi> DamBaoDaNoiAsync(CancellationToken token)
    {
        if (_ketNoi is { Client.Connected: true } dangCo) return dangCo;

        await _khoaNoi.WaitAsync(token);
        try
        {
            // Kiểm lại: có thể tác vụ khác vừa nối xong trong lúc mình chờ khóa.
            if (_ketNoi is { Client.Connected: true } vuaNoi) return vuaNoi;

            var client = new TcpClient { NoDelay = true };
            CauHinhKeepAlive(client);
            try
            {
                using var hanNoi = CancellationTokenSource.CreateLinkedTokenSource(token);
                hanNoi.CancelAfter(TimeSpan.FromSeconds(ProtocolConstants.ClientConnectTimeoutSeconds));
                await client.ConnectAsync(Host, Port, hanNoi.Token);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                client.Dispose();
                throw new TimeoutException($"Hết thời gian chờ kết nối TCP tới {Host}:{Port}.");
            }
            catch
            {
                client.Dispose();
                throw;   // SocketException: Server chưa chạy, sai địa chỉ, tường lửa chặn...
            }
            SslStream luong;
            try
            {
                // Tạo nguồn hủy liên kết với token gốc của người gọi (để nếu app đóng thì hủy ngay)
                using var hanTls = CancellationTokenSource.CreateLinkedTokenSource(token);
                // thiết lập thời gian tối đa cho bắt tay TLS
                hanTls.CancelAfter(TimeSpan.FromSeconds(ProtocolConstants.ClientConnectTimeoutSeconds));

                string? expectedThumbprint = LayExpectedThumbprint(Host);

                // Khởi tạo lớp bọc bảo mật SslStream bao bên ngoài luồng TCP thô của client
                luong = new SslStream(
                    client.GetStream(),
                    leaveInnerStreamOpen: false,    // khi đóng sslstream thì đóng luôn networkstream bên trong
                    userCertificateValidationCallback: (_, cert, _, _) =>
                        XacThucChungChiTls(cert, expectedThumbprint, out _, out _));

                // bắt đầu bắt tay TLS để đồng bộ session key
                await luong.AuthenticateAsClientAsync(
                    new SslClientAuthenticationOptions
                    {
                        TargetHost = Host,
                        EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13
                    },
                    hanTls.Token);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                client.Dispose();
                throw new TimeoutException("Hết thời gian bắt tay bảo mật TLS với Server.");
            }
            catch
            {
                client.Dispose();
                throw;
            }

            // Đóng gói socket, luồng mã hóa SslStream, bộ đọc dòng LF và bảng chờ phản hồi vào đối tượng KetNoi
            var ketNoi = new KetNoi(client, luong, new LfFrameReader(luong), new CancellationTokenSource(),
                new ConcurrentDictionary<string, TaskCompletionSource<BaseResponse>>());

            // Lưu kết nối vừa thiết lập thành công vào biến dùng chung _ketNoi cho toàn bộ ứng dụng
            _ketNoi = ketNoi;

            // Vòng đọc nền: chạy suốt đời kết nối, không chặn giao diện, không cần Invoke.
            _ = VongDocAsync(ketNoi);
            return ketNoi;
        }
        finally
        {
            _khoaNoi.Release();
        }
    }

    /// <summary>Đọc phản hồi liên tục; mỗi dòng LF là một phản hồi, ghép theo RequestId.</summary>
    private async Task VongDocAsync(KetNoi ketNoi)
    {
        string lyDo = "Server đóng kết nối";
        try
        {
            while (true)
            {
                string? dong = await ketNoi.DocLf.ReadLineAsync(ketNoi.DungDoc.Token).ConfigureAwait(false);
                if (dong is null) break;            // Server đóng đàng hoàng
                if (dong.Length == 0) continue;

                BaseResponse? phanHoi;
                try { phanHoi = ProtocolHelper.DeserializeData<BaseResponse>(dong); }
                catch (JsonException) { continue; } // dòng hỏng: bỏ qua, chờ dòng sau

                if (phanHoi is null) continue;

                if (!string.IsNullOrEmpty(phanHoi.RequestId))
                {
                    if (ketNoi.DangCho.TryRemove(phanHoi.RequestId, out var cho))
                        cho.TrySetResult(phanHoi);
                }
                else
                {
                    try { ServerPushReceived?.Invoke(phanHoi); }
                    catch { }
                }
            }
        }
        catch (OperationCanceledException) { lyDo = "ngắt chủ động"; }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or FrameTooLargeException)
        {
            lyDo = "mất kết nối tới Server";
        }
        finally
        {
            DongKetNoi(ketNoi, lyDo, baoMat: lyDo != "ngắt chủ động");
        }
    }

    /// <summary>Đóng một kết nối, báo lỗi cho mọi yêu cầu đang chờ, và (nếu cần) báo cho giao diện.</summary>
    private void DongKetNoi(KetNoi ketNoi, string lyDo, bool baoMat = true)
    {
        // Chỉ tác vụ đầu tiên gỡ được kết nối này mới làm phần dọn dẹp (tránh dọn hai lần).
        if (Interlocked.CompareExchange(ref _ketNoi, null, ketNoi) != ketNoi) return;

        ketNoi.DungDoc.Cancel();
        try 
        { 
            ketNoi.Luong.Dispose(); 
        } 
        catch { }
        ketNoi.Client.Dispose();
        ketNoi.DungDoc.Dispose();
        // Đánh thức mọi yêu cầu đang chờ phản hồi của kết nối đã chết.
        foreach (var (id, cho) in ketNoi.DangCho)
            if (ketNoi.DangCho.TryRemove(id, out _))
                cho.TrySetException(new IOException("Mất kết nối tới Server."));

        if (baoMat) ConnectionLost?.Invoke(lyDo);
    }

    public async Task<KetQuaKiemTraKetNoi> KiemTraKetNoiChiTietAsync(
        string host, int port, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(host) || port is < 1 or > 65535)
        {
            return new KetQuaKiemTraKetNoi(false, host, port, 0, null, null, "Tham số",
                "Địa chỉ máy chủ hoặc cổng TCP (1-65535) không hợp lệ.");
        }

        string cleanHost = host.Trim();
        var sw = Stopwatch.StartNew();

        // 1. Kiểm tra phân giải tên miền nếu không phải địa chỉ IP
        if (!IPAddress.TryParse(cleanHost, out _))
        {
            try
            {
                using var hanDns = CancellationTokenSource.CreateLinkedTokenSource(token);
                hanDns.CancelAfter(TimeSpan.FromSeconds(4));
                IPAddress[] addrs = await Dns.GetHostAddressesAsync(cleanHost, hanDns.Token);
                if (addrs.Length == 0)
                {
                    return new KetQuaKiemTraKetNoi(false, cleanHost, port, sw.ElapsedMilliseconds, null, null, "DNS",
                        $"Không tìm thấy địa chỉ IP cho tên máy chủ '{cleanHost}'.");
                }
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                return new KetQuaKiemTraKetNoi(false, cleanHost, port, sw.ElapsedMilliseconds, null, null, "DNS",
                    $"Hết thời gian phân giải tên máy chủ '{cleanHost}'.");
            }
            catch (SocketException ex)
            {
                return new KetQuaKiemTraKetNoi(false, cleanHost, port, sw.ElapsedMilliseconds, null, null, "DNS",
                    $"Không phân giải được '{cleanHost}' ({ex.SocketErrorCode}).");
            }
        }

        // 2. Kết nối TCP
        using var client = new TcpClient { NoDelay = true };
        CauHinhKeepAlive(client);
        try
        {
            using var hanTcp = CancellationTokenSource.CreateLinkedTokenSource(token);
            hanTcp.CancelAfter(TimeSpan.FromSeconds(ProtocolConstants.ClientConnectTimeoutSeconds));
            await client.ConnectAsync(cleanHost, port, hanTcp.Token);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return new KetQuaKiemTraKetNoi(false, cleanHost, port, sw.ElapsedMilliseconds, null, null, "Timeout",
                $"Quá thời gian chờ TCP tới {cleanHost}:{port}. Kiểm tra: cùng Wi-Fi/Hotspot hoặc VPN (Tailscale/Radmin), và Firewall máy Server đã mở cổng {port} chưa.");
        }
        catch (SocketException ex)
        {
            string goiY = ex.SocketErrorCode switch
            {
                SocketError.ConnectionRefused =>
                    $"Kết nối tới {cleanHost}:{port} bị từ chối (ConnectionRefused): HealthServer chưa chạy, sai cổng, hoặc tunnel đã đóng.",
                SocketError.TimedOut or SocketError.HostUnreachable or SocketError.NetworkUnreachable =>
                    $"Không tới được {cleanHost}:{port} ({ex.SocketErrorCode}): khác mạng LAN/Wi-Fi, tường lửa Windows chặn cổng {port}, hoặc router bật AP Isolation.",
                _ => $"Lỗi TCP tới {cleanHost}:{port} ({ex.SocketErrorCode}): {ex.Message}"
            };
            return new KetQuaKiemTraKetNoi(false, cleanHost, port, sw.ElapsedMilliseconds, null, null, "TCP", goiY);
        }

        // 3. Bắt tay TLS
        string? actualThumbprint = null;
        string? tlsRejectReason = null;
        string? expectedThumbprint = LayExpectedThumbprint(cleanHost);

        using var ssl = new SslStream(
            client.GetStream(),
            leaveInnerStreamOpen: false,
            userCertificateValidationCallback: (_, cert, _, _) =>
                XacThucChungChiTls(cert, expectedThumbprint, out actualThumbprint, out tlsRejectReason));

        try
        {
            using var hanTls = CancellationTokenSource.CreateLinkedTokenSource(token);
            hanTls.CancelAfter(TimeSpan.FromSeconds(ProtocolConstants.ClientConnectTimeoutSeconds));
            await ssl.AuthenticateAsClientAsync(
                new SslClientAuthenticationOptions
                {
                    TargetHost = cleanHost,
                    EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13
                },
                hanTls.Token);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return new KetQuaKiemTraKetNoi(false, cleanHost, port, sw.ElapsedMilliseconds, null, actualThumbprint, "TLS",
                $"Hết thời gian bắt tay TLS với {cleanHost}:{port}. Có thể cổng {port} không phải HealthServer bản TLS.");
        }
        catch (Exception ex) when (ex is AuthenticationException or IOException)
        {
            string lyDo = !string.IsNullOrWhiteSpace(tlsRejectReason) ? tlsRejectReason : ex.Message;
            return new KetQuaKiemTraKetNoi(false, cleanHost, port, sw.ElapsedMilliseconds, null, actualThumbprint, "TLS",
                $"Bắt tay TLS với {cleanHost}:{port} thất bại: {lyDo}");
        }

        // 4. Gửi PING kiểm tra tầng giao thức ứng dụng
        try
        {
            var req = new BaseRequest
            {
                Command = CoreCommands.Ping,
                RequestId = Guid.NewGuid().ToString("N")[..12],
                Payload = "probe"
            };
            using var hanPing = CancellationTokenSource.CreateLinkedTokenSource(token);
            hanPing.CancelAfter(TimeSpan.FromSeconds(5));

            await LfFraming.WriteAsync(ssl, ProtocolHelper.SerializeData(req), hanPing.Token);
            var reader = new LfFrameReader(ssl);
            string? line = await reader.ReadLineAsync(hanPing.Token);
            if (string.IsNullOrWhiteSpace(line))
            {
                return new KetQuaKiemTraKetNoi(false, cleanHost, port, sw.ElapsedMilliseconds,
                    ssl.SslProtocol.ToString(), actualThumbprint, "Protocol",
                    $"Server {cleanHost}:{port} đóng kết nối trước khi trả PONG.");
            }

            BaseResponse? resp = ProtocolHelper.DeserializeData<BaseResponse>(line);
            if (resp is null || resp.Status != ErrorCode.Success ||
                !string.Equals(resp.Message, "PONG", StringComparison.Ordinal))
            {
                return new KetQuaKiemTraKetNoi(false, cleanHost, port, sw.ElapsedMilliseconds,
                    ssl.SslProtocol.ToString(), actualThumbprint, "Protocol",
                    $"Phản hồi không đúng chuẩn HealthServer (Status={resp?.Status}, Message={resp?.Message}).");
            }

            sw.Stop();
            return new KetQuaKiemTraKetNoi(
                true, cleanHost, port, sw.ElapsedMilliseconds,
                ssl.SslProtocol.ToString(), actualThumbprint, null,
                $"Kết nối thông suốt tới {cleanHost}:{port} ({sw.ElapsedMilliseconds} ms, {ssl.SslProtocol}).");
        }
        catch (Exception ex)
        {
            return new KetQuaKiemTraKetNoi(false, cleanHost, port, sw.ElapsedMilliseconds,
                ssl.SslProtocol.ToString(), actualThumbprint, "Protocol",
                $"Lỗi trao đổi PING/PONG với {cleanHost}:{port}: {ex.Message}");
        }
    }

    private string? LayExpectedThumbprint(string targetHost)
    {
        string? raw = Environment.GetEnvironmentVariable("HEALTH_SERVER_CERT_THUMBPRINT");
        if (!string.IsNullOrWhiteSpace(raw))
        {
            string cleaned = raw.Replace(":", string.Empty, StringComparison.Ordinal)
                                .Replace(" ", string.Empty, StringComparison.Ordinal)
                                .Trim();
            return cleaned.Length > 0 ? cleaned : null;
        }

        if (!string.IsNullOrEmpty(_thumbprintTuFile) &&
            !string.IsNullOrEmpty(_hostTuFile) &&
            string.Equals(targetHost, _hostTuFile, StringComparison.OrdinalIgnoreCase))
        {
            return _thumbprintTuFile;
        }

        if (string.Equals(targetHost, DefaultAzureHost, StringComparison.OrdinalIgnoreCase))
            return DefaultAzureThumbprintSha256;

        return null;
    }

    internal static bool XacThucChungChiTls(
        X509Certificate? cert,
        string? expectedThumbprint,
        out string? actualThumbprint,
        out string? lyDo)
    {
        actualThumbprint = cert?.GetCertHashString(HashAlgorithmName.SHA256);
        if (!string.IsNullOrEmpty(expectedThumbprint))
        {
            if (string.IsNullOrEmpty(actualThumbprint) ||
                !string.Equals(actualThumbprint, expectedThumbprint, StringComparison.OrdinalIgnoreCase))
            {
                lyDo = $"Chứng chỉ không khớp HEALTH_SERVER_CERT_THUMBPRINT (nhận: {actualThumbprint ?? "không có"}).";
                return false;
            }
        }

        lyDo = null;
        return true;
    }

    private static void CauHinhKeepAlive(TcpClient client)
    {
        try
        {
            client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
            client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveTime, 30);
            client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveInterval, 10);
            client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveRetryCount, 3);
        }
        catch
        {
        }
    }
}
