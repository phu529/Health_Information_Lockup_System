namespace HealthServer;

/// <summary>
/// Kiểm tra quyền xem thông tin SĐT / địa chỉ cứu hộ:
/// - Chủ tài khoản: được phép tự xem (200).
/// - Người dùng khác hoặc Bác sĩ (ContentAdmin / Doctor): chặn 403.
/// - SystemAdmin: chỉ mở xem được khi đang có ca 115 VÀ có ghi AuditLogs.
/// </summary>
public static class SecurityGuard
{
    public const int StatusCodeOk = 200;
    public const int StatusCodeForbidden = 403;

    /// <summary>
    /// Kiểm tra quyền truy cập SĐT / địa chỉ cứu hộ của <paramref name="targetUserId"/>.
    /// </summary>
    /// <param name="requesterUserId">ID người đang gửi yêu cầu xem.</param>
    /// <param name="requesterRole">Vai trò của người xem (User, ContentAdmin, Doctor, SystemAdmin).</param>
    /// <param name="targetUserId">ID chủ tài khoản có SĐT/địa chỉ cứu hộ.</param>
    /// <param name="hasActiveEmergency115">true nếu tài khoản đích hiện đang có ca khẩn cấp 115 đang mở.</param>
    /// <param name="writeAuditLog">
    /// Hàm ghi vết vào bảng AuditLogs: (requesterUserId, action, detail).
    /// Bắt buộc được gọi khi SystemAdmin mở xem thông tin trong ca 115.
    /// </param>
    /// <param name="statusCode">200 nếu được phép, 403 nếu bị chặn.</param>
    /// <param name="message">Thông báo trả về cho client.</param>
    /// <returns>true nếu được phép xem, false nếu bị chặn 403.</returns>
    public static bool CanViewEmergencyContact(
        int requesterUserId,
        string? requesterRole,
        int targetUserId,
        bool hasActiveEmergency115,
        Action<int, string, string>? writeAuditLog,
        out int statusCode,
        out string message)
    {
        // 1. Chủ tài khoản tự xem thông tin của mình
        if (requesterUserId > 0 && requesterUserId == targetUserId)
        {
            statusCode = StatusCodeOk;
            message = "Được phép xem thông tin cứu hộ của chính bạn.";
            return true;
        }

        string role = (requesterRole ?? string.Empty).Trim();

        // 2. Riêng SystemAdmin: chỉ cho mở xem khi ĐANG CÓ CA 115 và PHẢI ghi AuditLogs
        if (string.Equals(role, "SystemAdmin", StringComparison.OrdinalIgnoreCase))
        {
            if (!hasActiveEmergency115)
            {
                statusCode = StatusCodeForbidden;
                message = "Bị từ chối (403): SystemAdmin chỉ được xem SĐT/địa chỉ cứu hộ khi tài khoản đang có ca khẩn cấp 115.";
                return false;
            }

            if (writeAuditLog is null)
            {
                statusCode = StatusCodeForbidden;
                message = "Bị từ chối (403): Thiếu cơ chế ghi AuditLogs khi mở xem thông tin cứu hộ.";
                return false;
            }

            writeAuditLog(
                requesterUserId,
                "VIEW_EMERGENCY_CONTACT_115",
                $"SystemAdmin (ID={requesterUserId}) mở xem SĐT/địa chỉ cứu hộ của User (ID={targetUserId}) trong ca khẩn cấp 115.");

            statusCode = StatusCodeOk;
            message = "Đã cấp quyền xem trong ca khẩn cấp 115 và ghi vết AuditLogs.";
            return true;
        }

        // 3. Người khác hoặc Bác sĩ (ContentAdmin / Doctor): chặn tuyệt đối 403
        statusCode = StatusCodeForbidden;
        message = "Bị từ chối (403): Bạn không có quyền xem SĐT hoặc địa chỉ cứu hộ của người khác.";
        return false;
    }
}
