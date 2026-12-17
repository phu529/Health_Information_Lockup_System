using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;
using HealthShared;

namespace HealthServer.Network;

/// <summary>
/// MỘT KẾT NỐI CLIENT đang mở tới Server (Bước 1.3 + Bước 2.6/2.7).
/// Giữ socket, bộ đọc LF, khóa ghi và hàng đợi đẩy tin (Channel bounded 200).
/// </summary>
internal sealed class ClientSession : IDisposable
{
    private readonly TcpClient _client;
    private readonly Stream _stream;
    private readonly LfFrameReader _reader;

    // Nhiều tác vụ có thể cùng gửi cho một client (phản hồi + tin đẩy qua hàng đợi).
    // Mọi đường ghi đều đi qua _khoaGhi để không bao giờ trộn byte trên cùng socket.
    private readonly SemaphoreSlim _khoaGhi = new(1, 1);

    // Hàng đợi tin đẩy ưu tiên (CHAT_RECV, EMERGENCY_PUSH, DOCTOR_STATUS_PUSH): tuyệt đối KHÔNG DropOldest.
    private readonly Channel<string> _criticalPushChannel = Channel.CreateBounded<string>(
        new BoundedChannelOptions(200)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true
        });

    // Hàng đợi tin đẩy thông báo (BROADCAST, NEW_LOGIN_ALERT): chỉ dùng DropOldest khi quá tải 200 tin.
    private readonly Channel<string> _broadcastPushChannel = Channel.CreateBounded<string>(
        new BoundedChannelOptions(200)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true
        });

    private readonly CancellationTokenSource _pushCts = new();
    private readonly Task _pushLoopTask;
    private int _disposed;

    /// <summary>Mã ngắn của phiên, dùng làm khóa trong danh sách và ghi log.</summary>
    public string Id { get; } = Guid.NewGuid().ToString("N")[..8];

    public EndPoint? DiaChiClient { get; }
    public DateTime ThoiDiemNoiUtc { get; } = DateTime.UtcNow;

    // ID người dùng đã đăng nhập trên phiên này (null nếu chưa đăng nhập)
    public int? UserId { get; private set; }
    public string Role { get; private set; } = "User";
    public string TenMay { get; private set; } = "Không rõ";
    public string HeDieuHanh { get; private set; } = "Không rõ";

    public ClientSession(TcpClient client, Stream? customStream = null)
    {
        _client = client;
        DiaChiClient = client.Client.RemoteEndPoint;
        _stream = customStream ?? client.GetStream();   // nếu có truyền SslStream thì dùng, không thì dùng luồng TCP thông thường
        _reader = new LfFrameReader(_stream);
        _pushLoopTask = Task.Run(ChayVongDayTinAsync);
    }

    public void GanNguoiDung(int userId, string? role = "User")
    {
        UserId = userId;
        Role = string.IsNullOrWhiteSpace(role) ? "User" : role.Trim();
    }

    public void GanThietBi(string? tenMay, string? heDieuHanh)
    {
        TenMay = string.IsNullOrWhiteSpace(tenMay) ? "Thiết bị không xác định" : tenMay.Trim();
        HeDieuHanh = string.IsNullOrWhiteSpace(heDieuHanh) ? "Không rõ" : heDieuHanh.Trim();
    }

    public void DangXuatPhien() => UserId = null;

    /// <summary>Đọc một thông điệp. null = client đã đóng kết nối đàng hoàng.</summary>
    public Task<string?> DocAsync(CancellationToken token) => _reader.ReadLineAsync(token);

    /// <summary>Gửi một thông điệp JSON (tự thêm LF). An toàn khi nhiều tác vụ cùng gọi.</summary>
    public async Task GuiAsync(string json, CancellationToken token)
    {
        await _khoaGhi.WaitAsync(token);
        try
        {
            await LfFraming.WriteAsync(_stream, json, token);
        }
        finally
        {
            _khoaGhi.Release();   // luôn trả "vé", kể cả khi ghi lỗi
        }
    }

    /// <summary>
    /// Đưa tin chủ động đẩy (CHAT_RECV, EMERGENCY_PUSH, BROADCAST...) vào hàng đợi Channel bounded 200.
    /// Chỉ cho phép DropOldest với BROADCAST/NEW_LOGIN_ALERT (allowDropOldest = true).
    /// </summary>
    public async ValueTask<bool> DayTinAsync(string json, bool allowDropOldest = false, CancellationToken token = default)
    {
        if (Volatile.Read(ref _disposed) == 1)
            return false;

        try
        {
            if (allowDropOldest)
                return _broadcastPushChannel.Writer.TryWrite(json);

            using var linked = CancellationTokenSource.CreateLinkedTokenSource(_pushCts.Token, token);
            await _criticalPushChannel.Writer.WriteAsync(json, linked.Token).ConfigureAwait(false);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private async Task ChayVongDayTinAsync()
    {
        var token = _pushCts.Token;
        Task<bool>? waitCritical = null;
        Task<bool>? waitBroadcast = null;
        bool criticalOpen = true;
        bool broadcastOpen = true;

        try
        {
            while (!token.IsCancellationRequested)
            {
                // Ưu tiên xả hết hàng đợi tin quan trọng (CHAT_RECV / EMERGENCY_PUSH) trước.
                while (_criticalPushChannel.Reader.TryRead(out var criticalJson))
                {
                    await GuiAsync(criticalJson, token).ConfigureAwait(false);
                }

                if (_broadcastPushChannel.Reader.TryRead(out var broadcastJson))
                {
                    await GuiAsync(broadcastJson, token).ConfigureAwait(false);
                    continue;
                }

                if (!criticalOpen && !broadcastOpen)
                    break;

                // Giữ nguyên Task chờ của kênh chưa xong để không gọi trùng WaitToReadAsync trên kênh SingleReader.
                if (criticalOpen)
                    waitCritical ??= _criticalPushChannel.Reader.WaitToReadAsync(token).AsTask();
                if (broadcastOpen)
                    waitBroadcast ??= _broadcastPushChannel.Reader.WaitToReadAsync(token).AsTask();

                if (waitCritical is not null && waitBroadcast is not null)
                    await Task.WhenAny(waitCritical, waitBroadcast).ConfigureAwait(false);
                else if (waitCritical is not null)
                    await waitCritical.ConfigureAwait(false);
                else if (waitBroadcast is not null)
                    await waitBroadcast.ConfigureAwait(false);

                if (waitCritical is { IsCompleted: true })
                {
                    if (waitCritical.IsCompletedSuccessfully && !waitCritical.Result)
                        criticalOpen = false;
                    waitCritical = null;
                }

                if (waitBroadcast is { IsCompleted: true })
                {
                    if (waitBroadcast.IsCompletedSuccessfully && !waitBroadcast.Result)
                        broadcastOpen = false;
                    waitBroadcast = null;
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
            return;

        _criticalPushChannel.Writer.TryComplete();
        _broadcastPushChannel.Writer.TryComplete();
        _pushCts.Cancel();
        _client.Dispose();   // đóng socket, trả lại cho hệ điều hành
        _khoaGhi.Dispose();
        _pushCts.Dispose();
    }
}
