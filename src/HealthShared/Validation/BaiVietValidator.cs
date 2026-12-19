using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace HealthShared.Validation;

/// <summary>
/// Kiểm tra hợp lệ dữ liệu bài viết & ảnh cho mục Góc sức khỏe.
/// </summary>
public sealed partial class BaiVietValidator
{
    public const int StatusCodeOk = 200;
    public const int StatusCodeBadRequest = 400;
    public const int StatusCodePayloadTooLarge = 413;
    public const int StatusCodeTooManyRequests = 429;

    public const int TitleMinLength = 5;
    public const int TitleMaxLength = 200;
    public const int SummaryMaxLength = 300;
    public const int ContentMinLength = 20;
    public const int ContentMaxLength = 4000;
    public const int MaxArticlesPerMinute = 10;
    public const int MaxImageBytes = 2 * 1024 * 1024; // 2 MB

    private static readonly ConcurrentDictionary<int, Queue<DateTime>> _saveHistoryUtc = new();

    // Magic bytes chuẩn
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    // Phát hiện thẻ HTML (<tag>, </tag>, <!-- ... -->)
    [GeneratedRegex(@"<\s*/?\s*[a-zA-Z!][^>]*>", RegexOptions.Compiled)]
    private static partial Regex HtmlTagRegex();

    /// <summary>
    /// Kiểm tra toàn bộ trường văn bản của bài viết (không gồm kiểm tra ảnh & rate limit).
    /// </summary>
    public static bool ValidateArticleContent(
        string? title,
        string? summary,
        string? content,
        string? sourceUrl,
        out int statusCode,
        out string message)
    {
        string t = (title ?? string.Empty).Trim();
        string s = (summary ?? string.Empty).Trim();
        string c = (content ?? string.Empty).Trim();
        string u = (sourceUrl ?? string.Empty).Trim();

        // 1. Tiêu đề: 5 - 200 ký tự
        if (t.Length < TitleMinLength || t.Length > TitleMaxLength)
        {
            statusCode = StatusCodeBadRequest;
            message = $"Tiêu đề phải có độ dài từ {TitleMinLength} đến {TitleMaxLength} ký tự.";
            return false;
        }

        // 2. Tóm tắt: <= 300 ký tự
        if (s.Length > SummaryMaxLength)
        {
            statusCode = StatusCodeBadRequest;
            message = $"Tóm tắt không được vượt quá {SummaryMaxLength} ký tự.";
            return false;
        }

        // 3. Nội dung: 20 - 4000 ký tự
        if (c.Length < ContentMinLength || c.Length > ContentMaxLength)
        {
            statusCode = StatusCodeBadRequest;
            message = $"Nội dung phải có độ dài từ {ContentMinLength} đến {ContentMaxLength} ký tự.";
            return false;
        }

        // 4. Không nhận mã HTML trong tiêu đề, tóm tắt, nội dung
        if (ContainsHtml(t) || ContainsHtml(s) || ContainsHtml(c))
        {
            statusCode = StatusCodeBadRequest;
            message = "Nội dung bài viết không được chứa mã HTML.";
            return false;
        }

        // 5. Link nguồn bắt buộc bắt đầu bằng https://
        if (string.IsNullOrEmpty(u) ||
            !u.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            !Uri.TryCreate(u, UriKind.Absolute, out Uri? uri) ||
            !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            statusCode = StatusCodeBadRequest;
            message = "Link nguồn bắt buộc phải bắt đầu bằng https:// và là đường dẫn hợp lệ.";
            return false;
        }

        statusCode = StatusCodeOk;
        message = "Hợp lệ.";
        return true;
    }

    /// <summary>
    /// Giới hạn mỗi tài khoản lưu tối đa 10 bài / phút. Vượt quá trả 429.
    /// </summary>
    public static bool TryConsumeSaveQuota(int userId, out int statusCode, out string message)
    {
        DateTime now = DateTime.UtcNow;
        DateTime cutoff = now.AddMinutes(-1);

        Queue<DateTime> timestamps = _saveHistoryUtc.GetOrAdd(userId, _ => new Queue<DateTime>());

        lock (timestamps)
        {
            while (timestamps.Count > 0 && timestamps.Peek() <= cutoff)
                timestamps.Dequeue();

            if (timestamps.Count >= MaxArticlesPerMinute)
            {
                statusCode = StatusCodeTooManyRequests;
                message = $"Bạn đã lưu quá giới hạn {MaxArticlesPerMinute} bài/phút. Vui lòng thử lại sau.";
                return false;
            }

            timestamps.Enqueue(now);
        }

        statusCode = StatusCodeOk;
        message = "Hợp lệ.";
        return true;
    }

    /// <summary>
    /// Kiểm tra ảnh tải lên:
    /// - Chỉ nhận đuôi .jpg / .jpeg / .png (400).
    /// - Dung lượng <= 2 MB (vượt trả 413).
    /// - Kiểm tra byte đầu file (magic bytes) đúng định dạng JPG/PNG thật để chặn file .exe đổi đuôi (400).
    /// </summary>
    public static bool ValidateImage(
        string? fileName,
        byte[]? fileBytes,
        out int statusCode,
        out string message)
    {
        if (fileBytes is null || fileBytes.Length == 0)
        {
            statusCode = StatusCodeBadRequest;
            message = "File ảnh không hợp lệ hoặc đang rỗng.";
            return false;
        }

        // Kiểm tra dung lượng <= 2 MB -> vượt trả 413
        if (fileBytes.Length > MaxImageBytes)
        {
            statusCode = StatusCodePayloadTooLarge;
            message = "Dung lượng ảnh vượt quá giới hạn tối đa 2 MB (413).";
            return false;
        }

        string ext = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        bool isJpgExt = ext is ".jpg" or ".jpeg";
        bool isPngExt = ext is ".png";

        if (!isJpgExt && !isPngExt)
        {
            statusCode = StatusCodeBadRequest;
            message = "Chỉ chấp nhận định dạng ảnh JPG hoặc PNG (400).";
            return false;
        }

        // Kiểm tra byte đầu file (magic bytes) đúng định dạng thật
        bool isRealJpg = StartsWith(fileBytes, JpegSignature);
        bool isRealPng = StartsWith(fileBytes, PngSignature);

        if ((isJpgExt && !isRealJpg) || (isPngExt && !isRealPng))
        {
            statusCode = StatusCodeBadRequest;
            message = "File ảnh không đúng định dạng thực tế (phát hiện giả mạo phần mở rộng file).";
            return false;
        }

        statusCode = StatusCodeOk;
        message = "Ảnh hợp lệ.";
        return true;
    }

    /// <summary>
    /// Cho phép reset bộ đếm rate limit khi chạy unit test.
    /// </summary>
    public static void ResetRateLimit(int userId) => _saveHistoryUtc.TryRemove(userId, out _);

    private static bool ContainsHtml(string input) =>
        !string.IsNullOrEmpty(input) && HtmlTagRegex().IsMatch(input);

    private static bool StartsWith(byte[] data, byte[] signature)
    {
        if (data.Length < signature.Length) return false;
        for (int i = 0; i < signature.Length; i++)
        {
            if (data[i] != signature[i]) return false;
        }
        return true;
    }
}
