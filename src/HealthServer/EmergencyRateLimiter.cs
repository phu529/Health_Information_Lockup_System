using System.Collections.Concurrent;

namespace HealthServer;

// Giới hạn tần suất bấm khẩn cấp 115: mỗi người dùng tối đa 1 lần / 60 giây.
// Vượt quá trả mã 429 (TooManyRequests) kèm số giây cần chờ còn lại.
public sealed class EmergencyRateLimiter
{
    public const int StatusCodeTooManyRequests = 429;
    private readonly TimeSpan _cooldown;
    private readonly ConcurrentDictionary<int, DateTime> _lastTriggeredUtc = new();

    public EmergencyRateLimiter(int cooldownSeconds = 60)
    {
        _cooldown = TimeSpan.FromSeconds(cooldownSeconds);
    }

    /// <summary>
    /// Kiểm tra và ghi nhận lượt bấm 115 của người dùng.
    /// </summary>
    /// <param name="userId">ID người dùng bấm khẩn cấp.</param>
    /// <param name="statusCode">200 nếu được phép, 429 nếu vượt giới hạn.</param>
    /// <param name="retryAfterSeconds">Số giây còn lại phải chờ nếu bị chặn.</param>
    /// <param name="message">Thông báo trả về cho client.</param>
    /// <returns>true nếu hợp lệ (được phép gửi 115), false nếu bị chặn 429.</returns>
    public bool TryAcquire(int userId, out int statusCode, out int retryAfterSeconds, out string message)
    {
        DateTime now = DateTime.UtcNow;

        while (true)
        {
            if (_lastTriggeredUtc.TryGetValue(userId, out DateTime lastTime))
            {
                TimeSpan elapsed = now - lastTime;
                if (elapsed < _cooldown)
                {
                    retryAfterSeconds = (int)Math.Ceiling((_cooldown - elapsed).TotalSeconds);
                    statusCode = StatusCodeTooManyRequests;
                    message = $"Bạn đã gửi yêu cầu khẩn cấp 115 quá nhanh. Vui lòng thử lại sau {retryAfterSeconds} giây.";
                    return false;
                }

                if (_lastTriggeredUtc.TryUpdate(userId, now, lastTime))
                {
                    retryAfterSeconds = 0;
                    statusCode = 200;
                    message = "Hợp lệ.";
                    return true;
                }
            }
            else if (_lastTriggeredUtc.TryAdd(userId, now))
            {
                retryAfterSeconds = 0;
                statusCode = 200;
                message = "Hợp lệ.";
                return true;
            }
        }
    }

    // Cho phép reset thủ công (nếu cần dùng khi test).
    public void Reset(int userId) => _lastTriggeredUtc.TryRemove(userId, out _);
}
