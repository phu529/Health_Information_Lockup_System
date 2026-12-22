using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using HealthShared;
using Microsoft.Extensions.Configuration;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;

namespace HealthServer.Network;

/// <summary>
/// MÁY CHỦ TCP/TLS ĐA KẾT NỐI CỦA HỆ THỐNG.
/// Luồng hoạt động chính:
///   1. StartAsync mở TcpListener trên cổng 5000 và chạy vòng nhận ChayVongNhanAsync.
///   2. Mỗi kết nối Client mới được giao cho một Task PhucVuClientAsync chạy bất đồng bộ độc lập.
///   3. PhucVuClientAsync bọc SslStream (TLS 1.2/1.3), tạo ClientSession lưu vào ConcurrentDictionary _phien,
///      rồi lặp đọc từng khung JSON/LF -> định tuyến qua RequestRouter -> gửi phản hồi qua khóa ghi SemaphoreSlim.
///   4. Các lệnh đẩy tin (Chat, 115, Broadcast) duyệt _phien và đưa vào hàng đợi Channel của từng ClientSession.
/// </summary>
internal sealed class TcpServer
{
    private readonly IPAddress _diaChiNghe;
    private readonly int _cong;
    private readonly RequestRouter _router;
    private readonly TimeSpan _thoiGianImLang;
    private readonly X509Certificate2 _serverCert;

    // Danh sách phiên online an toàn đa luồng (nhiều Task kết nối/ngắt/đẩy tin truy cập đồng thời).
    private readonly ConcurrentDictionary<string, ClientSession> _phien = new();
    private static readonly SearchRequestHandler _searchHandler = new(new HealthRepository());

    public Func<int, string?, CancellationToken, Task>? OnUserSessionEnded { get; set; }

    public TcpServer(RequestRouter router, int? cong = null, IPAddress? diaChiNghe = null, TimeSpan? thoiGianImLang = null)
    {
        using var config = new ConfigurationManager();
        config.SetBasePath(AppContext.BaseDirectory);
        config.AddJsonFile("appsettings.json", optional: true);

        string configuredCertPath = config["Tls:CertPath"] ?? Path.Combine("Certs", "healthserver.pfx");
        string certPath = Path.IsPathRooted(configuredCertPath)
            ? configuredCertPath
            : Path.Combine(AppContext.BaseDirectory, configuredCertPath);
        if (!File.Exists(certPath))
            throw new FileNotFoundException($"Không tìm thấy chứng chỉ TLS tại: {certPath}");

        string certPassword = config["Tls:CertPassword"] ?? string.Empty;
        if (string.IsNullOrWhiteSpace(certPassword))
            certPassword = Environment.GetEnvironmentVariable("HEALTH_TLS_CERT_PASSWORD") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(certPassword))
            certPassword = "HealthServer@2026";

        int configuredPort = ProtocolConstants.DefaultTcpPort;
        if (int.TryParse(config["Server:Port"], out int parsedPort) && parsedPort is >= 1 and <= 65535)
            configuredPort = parsedPort;

        // Mở khóa file .pfx bằng mật khẩu cấu hình (hoặc mặc định từ setup-cert.ps1) và nạp Public/Private Key vào _serverCert
        _serverCert = X509CertificateLoader.LoadPkcs12FromFile(certPath, certPassword);
        _router = router;
        _cong = cong ?? configuredPort;
        _diaChiNghe = diaChiNghe ?? IPAddress.Any;
        _thoiGianImLang = thoiGianImLang ?? TimeSpan.FromSeconds(ProtocolConstants.ServerIdleTimeoutSeconds);
    }

    public int SoPhienDangNoi => _phien.Count;

    public List<int> LayDanhSachUserDangOnline() =>
        _phien.Values
            .Where(p => p.UserId is int)
            .Select(p => p.UserId!.Value)
            .Distinct()
            .ToList();

    public bool CoUserDangOnline(int userId) =>
        _phien.Values.Any(p => p.UserId == userId);

    public bool CoVaiTroDangOnline(params string[] roles) =>
        _phien.Values.Any(p => p.UserId is not null && roles.Any(r => string.Equals(p.Role, r, StringComparison.OrdinalIgnoreCase)));

    /// <summary>Đẩy tin chủ động (Chat/115/Broadcast) tới tất cả phiên đang mở của một UserId.</summary>
    public async Task<int> DayTinChoUserAsync(int userId, string json, bool allowDropOldest = false, CancellationToken token = default)
    {
        int count = 0;
        foreach (var phien in _phien.Values)
        {
            if (phien.UserId == userId && await phien.DayTinAsync(json, allowDropOldest, token).ConfigureAwait(false))
                count++;
        }
        return count;
    }

    /// <summary>Đẩy tin chủ động tới mọi phiên thuộc nhóm vai trò chỉ định (ví dụ: SystemAdmin, ContentAdmin).</summary>
    public async Task<int> DayTinTheoVaiTroAsync(string json, bool allowDropOldest = false, CancellationToken token = default, params string[] roles)
    {
        int count = 0;
        foreach (var phien in _phien.Values)
        {
            if (phien.UserId is not null &&
                roles.Any(r => string.Equals(phien.Role, r, StringComparison.OrdinalIgnoreCase)) &&
                await phien.DayTinAsync(json, allowDropOldest, token).ConfigureAwait(false))
            {
                count++;
            }
        }
        return count;
    }

    public async Task<int> DayTinTatCaDaDangNhapAsync(string json, bool allowDropOldest = false, CancellationToken token = default)
    {
        int count = 0;
        foreach (var phien in _phien.Values)
        {
            if (phien.UserId is not null && await phien.DayTinAsync(json, allowDropOldest, token).ConfigureAwait(false))
                count++;
        }
        return count;
    }

    public List<ClientSession> LayPhienTheoUser(int userId) =>
    _phien.Values.Where(p => p.UserId == userId).ToList();

    public bool CoPhienOnlineTheoUser(int userId) =>
        _phien.Values.Any(p => p.UserId == userId);

    public IReadOnlyList<ClientSession> LayTatCaPhienTheoVaiTro(string role) =>
        _phien.Values
            .Where(p => p.UserId is not null && string.Equals(p.Role, role, StringComparison.OrdinalIgnoreCase))
            .ToList();

    public ClientSession? TimPhienTheoId(string sessionId) =>
        !string.IsNullOrWhiteSpace(sessionId) && _phien.TryGetValue(sessionId, out var phien)
            ? phien
            : null;

    public async Task GuiThongBaoDayAsync(ClientSession phien, string command, object payload)
    {
        var msg = new BaseResponse
        {
            Command = command,
            RequestId = null, // RequestId rỗng để Client nhận diện đây là ServerPushReceived
            Status = ErrorCode.Success,
            Message = string.Empty,
            Payload = ProtocolHelper.SerializeData(payload)
        };
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await phien.GuiAsync(ProtocolHelper.SerializeData(msg), cts.Token);
        }
        catch { }
    }

    public async Task ThuHoiMotPhienAsync(ClientSession phien, string lyDo)
    {
        int? oldUid = phien.UserId;
        string? oldRole = phien.Role;
        await GuiThongBaoDayAsync(phien, SessionCommands.ForcedLogoutNotice, new ForcedLogoutNoticePayload(lyDo));
        phien.DangXuatPhien();
        phien.Dispose();
        if (oldUid is int uid && OnUserSessionEnded is not null)
        {
            try { await OnUserSessionEnded(uid, oldRole, CancellationToken.None).ConfigureAwait(false); } catch { }
        }
    }

    public void ThuHoiPhienTheoUser(int userId)
    {
        foreach (var phien in _phien.Values)
        {
            if (phien.UserId == userId)
            {
                int? oldUid = phien.UserId;
                string? oldRole = phien.Role;
                phien.DangXuatPhien();
                phien.Dispose();
                if (oldUid is int uid && OnUserSessionEnded is not null)
                    _ = OnUserSessionEnded(uid, oldRole, CancellationToken.None);
            }
        }
    }

    public int CongDangNghe { get; private set; }

    internal static string Gio() => DateTime.Now.ToString("HH:mm:ss.fff");

    public Task StartAsync(CancellationToken token)
    {
        var listener = new TcpListener(_diaChiNghe, _cong);
        listener.Start();
        CongDangNghe = ((IPEndPoint)listener.LocalEndpoint).Port;
        Console.WriteLine($"{Gio()} [TCP] Đang nghe tại {listener.LocalEndpoint}");
        return ChayVongNhanAsync(listener, token);
    }

    /// <summary>Vòng nhận kết nối bất đồng bộ: không chặn các Client khác vì mỗi Client chạy trên 1 Task riêng.</summary>
    private async Task ChayVongNhanAsync(TcpListener listener, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                TcpClient client = await listener.AcceptTcpClientAsync(token);

                // Tách tác vụ phục vụ riêng (fire-and-forget) để vòng lặp quay lại nhận ngay kết nối tiếp theo.
                _ = PhucVuClientAsync(client, token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        finally
        {
            listener.Stop();
            foreach (var phien in _phien.Values)
                phien.Dispose();

            Console.WriteLine($"{Gio()} [TCP] Đã dừng.");
        }
    }

    private async Task PhucVuClientAsync(TcpClient client, CancellationToken serverToken)
    {
        // Tắt thuật toán Nagle để gửi gói JSON/chat nhỏ tức thì, kèm KeepAlive phát hiện mất mạng ngầm.
        client.NoDelay = true;
        client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);

        //lấy luồng tcp thô của client và bọc SslStream
        var sslStream = new SslStream(client.GetStream(), leaveInnerStreamOpen: false);
        try
        {
            //tạo bộ đếm thời gian 10s 
            using var handshakeCts = CancellationTokenSource.CreateLinkedTokenSource(serverToken);
            handshakeCts.CancelAfter(TimeSpan.FromSeconds(10));

            //bắt tay bảo mật TLS để đồng bộ session key với client 
            await sslStream.AuthenticateAsServerAsync(
                new SslServerAuthenticationOptions
                {
                    ServerCertificate = _serverCert,        //cung cấp chứng chỉ (chứa public key và private key)
                    ClientCertificateRequired = false,      //không yêu cầu client có chứng chỉ riêng 
                    EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                    CertificateRevocationCheckMode = X509RevocationMode.NoCheck         //không thu hồi chứng chỉ online vì là chứng chỉ từ ký 
                },
                handshakeCts.Token);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"{Gio()} [TLS] Handshake thất bại từ {client.Client.RemoteEndPoint}: {ex.Message}");
            await sslStream.DisposeAsync();     //giải phóng bộ nhớ luồng TLS 
            client.Dispose();
            return;
        }

        //bắt tay thành công: khởi tạo phiên làm việc và truyền luồng đã mã hóa vào
        var phien = new ClientSession(client, sslStream);
        _phien[phien.Id] = phien;
        Console.WriteLine($"{Gio()} [TCP] + {phien.Id} nối từ {phien.DiaChiClient} (đang nối: {_phien.Count})");

        string lyDo = "client đóng kết nối";
        try
        {
            while (!serverToken.IsCancellationRequested)
            {
                string? dong;

                // Gắn timeout im lặng (mặc định 90s) liên kết với token tắt Server: Client treo sẽ tự giải phóng phiên.
                using (var hanCho = CancellationTokenSource.CreateLinkedTokenSource(serverToken))
                {
                    hanCho.CancelAfter(_thoiGianImLang);
                    dong = await phien.DocAsync(hanCho.Token);
                }

                if (dong is null) break;
                if (dong.Length == 0) continue;

                // Nhánh tra cứu nhanh trước bộ định tuyến chính.
                string? searchResponse = await TryHandleSearchAsync(dong);
                if (searchResponse is not null)
                {
                    await phien.GuiAsync(searchResponse, serverToken);
                    continue;
                }

                // Định tuyến theo Command -> xử lý nghiệp vụ -> ghi phản hồi an toàn qua SemaphoreSlim của ClientSession.
                BaseResponse phanHoi = await _router.DispatchAsync(phien, dong, serverToken);
                await phien.GuiAsync(ProtocolHelper.SerializeData(phanHoi), serverToken);
            }

            if (serverToken.IsCancellationRequested) lyDo = "server dừng";
        }
        catch (OperationCanceledException)
        {
            lyDo = serverToken.IsCancellationRequested ? "server dừng" : $"im lặng quá {_thoiGianImLang.TotalSeconds:0} giây";
        }
        catch (FrameTooLargeException)
        {
            lyDo = "gửi thông điệp quá 64 KiB";
            await GuiLoiRoiDongAsync(phien, ErrorCode.PayloadTooLarge, "Thông điệp vượt quá 64 KiB.");
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            lyDo = "mất kết nối (rớt mạng hoặc client tắt đột ngột)";
        }
        catch (Exception ex)
        {
            lyDo = $"lỗi không mong muốn ({ex.GetType().Name})";
        }
        finally
        {
            int? oldUid = phien.UserId;
            string? oldRole = phien.Role;
            _phien.TryRemove(phien.Id, out _);
            phien.Dispose();
            if (oldUid is int uid && OnUserSessionEnded is not null)
                _ = OnUserSessionEnded(uid, oldRole, CancellationToken.None);
            Console.WriteLine($"{Gio()} [TCP] - {phien.Id} rời đi: {lyDo} (đang nối: {_phien.Count})");
        }
    }

    private static async Task<string?> TryHandleSearchAsync(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("Command", out var cmdProp))
            {
                string? cmd = cmdProp.GetString();
                if (cmd is "SEARCH" or "GET_DETAIL")
                {
                    return await _searchHandler.ProcessRequestAsync(json);
                }
            }
        }
        catch
        {
        }
        return null;
    }

    private static async Task GuiLoiRoiDongAsync(ClientSession phien, ErrorCode ma, string thongBao)
    {
        try
        {
            using var hanGui = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            var loi = RequestRouter.Reply(null, ma, thongBao);
            await phien.GuiAsync(ProtocolHelper.SerializeData(loi), hanGui.Token);
        }
        catch
        {
        }
    }
}
