namespace HealthServer;

/// <summary>
/// Kiểm tra quyền cho các thao tác thêm / sửa / xóa bài viết Góc sức khỏe:
/// - Chưa đăng nhập: chặn 401 (Unauthorized).
/// - User thường (hoặc role không hợp lệ): chặn 403 (Forbidden) + bắt buộc ghi AuditLogs.
/// - ContentAdmin / Doctor / SystemAdmin: cho phép (200).
/// </summary>
public static class BaiVietGuard
{
    public const int StatusCodeOk = 200;
    public const int StatusCodeUnauthorized = 401;
    public const int StatusCodeForbidden = 403;

    /// <summary>
    /// Kiểm tra quyền trước khi thực hiện lệnh thêm, sửa hoặc xóa bài viết.
    /// </summary>
    /// <param name="requesterUserId">ID người dùng hiện tại (<= 0 nghĩa là chưa đăng nhập).</param>
    /// <param name="requesterRole">Vai trò hiện tại (User, ContentAdmin, Doctor, SystemAdmin).</param>
    /// <param name="actionName">Tên hành động để ghi vết (ví dụ: CREATE_ARTICLE, UPDATE_ARTICLE, DELETE_ARTICLE).</param>
    /// <param name="writeAuditLog">Hàm ghi AuditLogs: (userId, action, detail).</param>
    /// <param name="statusCode">200 nếu hợp lệ, 401 nếu chưa đăng nhập, 403 nếu bị chặn quyền.</param>
    /// <param name="message">Thông báo trả về cho client.</param>
    /// <returns>true nếu được phép thực hiện, false nếu bị chặn.</returns>
    public static bool CanMutateArticle(
        int requesterUserId,
        string? requesterRole,
        string actionName,
        Action<int, string, string>? writeAuditLog,
        out int statusCode,
        out string message)
    {
        // 1. Chưa đăng nhập -> 401
        if (requesterUserId <= 0 || string.IsNullOrWhiteSpace(requesterRole))
        {
            statusCode = StatusCodeUnauthorized;
            message = "Bị từ chối (401): Bạn cần đăng nhập để thực hiện thao tác với bài viết.";
            return false;
        }

        string role = requesterRole.Trim();

        // 2. Chỉ cho phép Bác sĩ (ContentAdmin / Doctor) hoặc SystemAdmin
        bool isAllowed =
            string.Equals(role, "ContentAdmin", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, "Doctor", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, "SystemAdmin", StringComparison.OrdinalIgnoreCase);

        if (isAllowed)
        {
            statusCode = StatusCodeOk;
            message = "Hợp lệ.";
            return true;
        }

        // 3. User thường (hoặc role khác) -> chặn 403 + ghi AuditLogs
        writeAuditLog?.Invoke(
            requesterUserId,
            "UNAUTHORIZED_ARTICLE_MUTATION",
            $"Từ chối (403): User (ID={requesterUserId}, Role={role}) cố gắng thực hiện '{actionName}' trên mục Góc sức khỏe.");

        statusCode = StatusCodeForbidden;
        message = "Bị từ chối (403): Bạn không có quyền thêm, sửa hoặc xóa bài viết.";
        return false;
    }
}
