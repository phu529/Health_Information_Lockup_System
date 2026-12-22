using System.Collections.Concurrent;
using HealthShared;

namespace HealthServer.Network;

internal static class RealtimePushRoutes
{
    private const int MaxRawChunkBytes = 32 * 1024;          // <= 32 KiB dữ liệu thô / khối
    private const long MaxUploadFileBytes = 5L * 1024 * 1024; // <= 5 MB
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".pdf"
    };

    private sealed class UploadState
    {
        public required int UserId { get; init; }
        public required string FileId { get; init; }
        public string? TenFile { get; init; }
        public long TongByte { get; init; }
        public int SoKhoi { get; init; }
        public required string PhanLoai { get; init; }
        public required string MoTa { get; init; }
        public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;
        public ConcurrentDictionary<int, byte[]> Chunks { get; } = new();
    }

    private const int MaxConcurrentUploadsPerUser = 3;
    private static readonly TimeSpan UploadSessionTtl = TimeSpan.FromMinutes(15);
    private static readonly ConcurrentDictionary<string, UploadState> ActiveUploads = new(StringComparer.Ordinal);

    public const string EmergencyContactViewCommand = "EMERGENCY_CONTACT_VIEW";
    public const string EmergencyListCommand = "EMERGENCY_LIST";
    public const string EmergencyUpdateCommand = "EMERGENCY_UPDATE";
    public const string BroadcastDeleteCommand = "BROADCAST_DELETE";
    public const string BroadcastDeletedPushCommand = "BROADCAST_DELETED_PUSH";
    public const string SupportListCommand = "SUPPORT_LIST";
    public const string SupportUpdateCommand = "SUPPORT_UPDATE";
    public const string SupportAttachmentGetCommand = "SUPPORT_ATTACHMENT_GET";
    public const string SupportPushCommand = "SUPPORT_PUSH";
    public const string SupportUpdatePushCommand = "SUPPORT_UPDATE_PUSH";
    public const string PersonalNoticeListCommand = "PERSONAL_NOTICE_LIST";
    public const string PersonalNoticePushCommand = "PERSONAL_NOTICE_PUSH";

    private sealed record EmergencyContactViewRequest(int TargetUserId = 0);

    private sealed record EmergencyUpdateRequest(
        long AlertId,
        int TargetUserId = 0,
        string? TargetUsername = null,
        bool? DaXuLy = null,
        string? PhanHoiAdmin = null);

    private sealed record BroadcastDeleteRequest(long ThongBaoId);

    private sealed record SupportUpdateRequest(
        long TicketId,
        bool? DaSua = null,
        string? PhanHoiAdmin = null);

    private sealed record SupportAttachmentRequest(long TicketId, int ChunkIndex = 0);

    // Khai báo luồng xử lý chính: Khẩn cấp 115, Broadcast toàn hệ thống, Phiếu hỗ trợ & Tải tệp theo mảnh (Chunked Upload).
    public static void Register(
        RequestRouter router,
        RealtimePushRepository repository,
        TcpServer tcpServer,
        DatabaseHelper dbHelper)
    {
        // Luồng Khẩn cấp 115: nhận cảnh báo khẩn cấp, tra SĐT người thân, xem và cập nhật trạng thái xử lý.
        router.Register(LookupCommands.EmergencyAlert, (s, r, t) => EmergencyAlertAsync(s, r, repository, tcpServer, t));
        router.Register(EmergencyContactViewCommand, (s, r, t) => EmergencyContactViewAsync(s, r, repository, dbHelper, t));
        router.Register(EmergencyListCommand, (s, r, t) => EmergencyListAsync(s, r, repository, t));
        router.Register(EmergencyUpdateCommand, (s, r, t) => EmergencyUpdateAsync(s, r, repository, dbHelper, t));
        // Luồng Thông báo toàn hệ thống (Broadcast) & Xác nhận đã đọc khi trực tuyến hoặc đăng nhập lại.
        router.Register(LookupCommands.BroadcastSend, (s, r, t) => BroadcastSendAsync(s, r, repository, tcpServer, t));
        router.Register(LookupCommands.BroadcastList, (s, r, t) => BroadcastListAsync(r, repository, t));
        router.Register(BroadcastDeleteCommand, (s, r, t) => BroadcastDeleteAsync(s, r, repository, tcpServer, t));
        // Luồng Báo lỗi / Góp ý: liệt kê phiếu hỗ trợ, phản hồi người dùng và tải tệp đính kèm an toàn.
        router.Register(SupportListCommand, (s, r, t) => SupportListAsync(s, r, repository, t));
        router.Register(SupportUpdateCommand, (s, r, t) => SupportUpdateAsync(s, r, repository, tcpServer, t));
        router.Register(SupportAttachmentGetCommand, (s, r, t) => SupportAttachmentGetAsync(s, r, repository, t));
        router.Register(PersonalNoticeListCommand, (s, r, t) => PersonalNoticeListAsync(s, r, repository, t));
        router.Register(RealtimeCommands.FaqList, (s, r, t) => FaqListAsync(r, repository, t));
        // Luồng Tải tệp báo lỗi theo từng mảnh (UPLOAD_BEGIN -> UPLOAD_CHUNK -> UPLOAD_END) chống nghẽn gói TCP.
        router.Register(RealtimeCommands.UploadBegin, (s, r, t) => UploadBeginAsync(s, r));
        router.Register(RealtimeCommands.UploadChunk, (s, r, t) => UploadChunkAsync(s, r));
        router.Register(RealtimeCommands.UploadEnd, (s, r, t) => UploadEndAsync(s, r, repository, tcpServer, t));
    }

    public static async Task DeliverUnreadBroadcastsAsync(
        ClientSession session,
        RealtimePushRepository repository,
        CancellationToken ct = default)
    {
        if (session.UserId is not int userId)
            return;

        try
        {
            var unread = await repository.GetUnreadBroadcastsForUserAsync(userId, ct).ConfigureAwait(false);
            foreach (var item in unread)
            {
                var pushFrame = RequestRouter.Reply(
                    LookupCommands.Broadcast,
                    ErrorCode.Success,
                    item.TieuDe,
                    ProtocolHelper.SerializeData(item),
                    requestId: string.Empty);

                string json = ProtocolHelper.SerializeData(pushFrame);
                if (await session.DayTinAsync(json, allowDropOldest: true, ct).ConfigureAwait(false))
                    await repository.MarkBroadcastDeliveredAsync(item.ThongBaoId, userId, ct).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"{TcpServer.Gio()} [BROADCAST] Lỗi gửi bù khi đăng nhập: {ex.GetType().Name}");
        }
    }

    // [VANDAP - 115] Luồng xử lý Khẩn cấp 115 phía Server (EmergencyAlertAsync)
    // Luồng 3 bước:
    //   1. Chống spam: giới hạn tối đa 1 tín hiệu / 60 giây cho mỗi tài khoản.
    //   2. Lưu vết bảo mật: ghi chi tiết ca cảnh báo xuống SQL và lưu AuditLog.
    //   3. Đẩy ưu tiên cao nhất: gửi EMERGENCY_PUSH bằng hàng đợi Wait (allowDropOldest = false, tuyệt đối không bỏ sót) tới SystemAdmin.
    private static async Task<BaseResponse> EmergencyAlertAsync(
        ClientSession session,
        BaseRequest request,
        RealtimePushRepository repository,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu thông tin cảnh báo khẩn cấp 115.");

        var payload = ProtocolHelper.DeserializeData<EmergencyAlertPayload>(request.Payload);
        if (payload is null || string.IsNullOrWhiteSpace(payload.TrieuChung) || payload.Muc < 1)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Dữ liệu cảnh báo 115 không hợp lệ.");

        if (!repository.TryCheckEmergencyRateLimit(userId, out int retrySeconds))
        {
            return RequestRouter.Reply(
                request.Command,
                ErrorCode.TooManyRequests,
                $"Bạn vừa gửi tín hiệu 115. Vui lòng đợi {retrySeconds} giây trước khi gửi lại.");
        }

        string? clientIp = session.DiaChiClient?.ToString();
        var pushPayload = await repository
            .RecordEmergencyAlertAsync(userId, payload.TrieuChung.Trim(), payload.Muc, clientIp, ct)
            .ConfigureAwait(false);

        var pushFrame = RequestRouter.Reply(
            LookupCommands.EmergencyPush,
            ErrorCode.Success,
            "Cảnh báo khẩn cấp 115 mới.",
            ProtocolHelper.SerializeData(pushPayload),
            requestId: string.Empty);

        // Tuyệt đối KHÔNG dùng DropOldest cho EMERGENCY_PUSH; chỉ đẩy tới SystemAdmin
        await tcpServer
            .DayTinTheoVaiTroAsync(ProtocolHelper.SerializeData(pushFrame), allowDropOldest: false, ct, "SystemAdmin")
            .ConfigureAwait(false);

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Đã phát tín hiệu khẩn cấp 115 tới Quản trị hệ thống.",
            ProtocolHelper.SerializeData(pushPayload));
    }

    private static async Task<BaseResponse> EmergencyContactViewAsync(
        ClientSession session,
        BaseRequest request,
        RealtimePushRepository repository,
        DatabaseHelper dbHelper,
        CancellationToken ct)
    {
        if (session.UserId is not int requesterId)
            return ChuaDangNhap(request.Command);

        int targetUserId = requesterId;
        if (!string.IsNullOrWhiteSpace(request.Payload))
        {
            try
            {
                var dto = ProtocolHelper.DeserializeData<EmergencyContactViewRequest>(request.Payload);
                if (dto is not null && dto.TargetUserId > 0)
                    targetUserId = dto.TargetUserId;
            }
            catch
            {
                return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Dữ liệu EMERGENCY_CONTACT_VIEW không hợp lệ.");
            }
        }

        bool hasActive115 = await repository.HasActiveEmergencyAlertAsync(targetUserId, ct).ConfigureAwait(false);
        (int auditUid, string auditAction, string auditDetail)? pendingAudit = null;

        bool allowed = SecurityGuard.CanViewEmergencyContact(
            requesterId,
            session.Role,
            targetUserId,
            hasActive115,
            (uid, action, detail) => pendingAudit = (uid, action, detail),
            out _,
            out string guardMsg);

        if (!allowed)
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, guardMsg);

        if (pendingAudit is { } audit)
        {
            await dbHelper.WriteAuditLogAsync(
                audit.auditUid,
                audit.auditAction,
                "EmergencyAlerts",
                targetUserId.ToString(),
                audit.auditDetail,
                session.DiaChiClient?.ToString(),
                success: true,
                ct).ConfigureAwait(false);
        }

        var contact = await repository.GetEmergencyContactInfoAsync(targetUserId, ct).ConfigureAwait(false);
        if (contact is null)
            return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy thông tin người dùng.");

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            guardMsg,
            ProtocolHelper.SerializeData(contact));
    }

    private static async Task<BaseResponse> EmergencyListAsync(
        ClientSession session,
        BaseRequest request,
        RealtimePushRepository repository,
        CancellationToken ct)
    {
        if (session.UserId is null)
            return ChuaDangNhap(request.Command);

        if (!string.Equals(session.Role, UserRoles.SystemAdmin, StringComparison.OrdinalIgnoreCase))
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Chỉ Quản trị viên hệ thống mới được xem danh sách ca 115.");

        var alerts = await repository.GetEmergencyAlertsAsync(ct).ConfigureAwait(false);
        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Lấy danh sách cảnh báo 115 thành công.",
            ProtocolHelper.SerializeData(alerts));
    }

    private static async Task<BaseResponse> EmergencyUpdateAsync(
        ClientSession session,
        BaseRequest request,
        RealtimePushRepository repository,
        DatabaseHelper dbHelper,
        CancellationToken ct)
    {
        if (session.UserId is not int adminId)
            return ChuaDangNhap(request.Command);

        if (!string.Equals(session.Role, UserRoles.SystemAdmin, StringComparison.OrdinalIgnoreCase))
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Chỉ Quản trị viên hệ thống mới được cập nhật ca 115.");

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu thông tin EMERGENCY_UPDATE.");

        EmergencyUpdateRequest? dto = null;
        try
        {
            dto = ProtocolHelper.DeserializeData<EmergencyUpdateRequest>(request.Payload);
        }
        catch
        {
        }

        if (dto is null || dto.AlertId <= 0)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "AlertId không hợp lệ.");

        bool updated = await repository
            .UpdateEmergencyAlertAsync(dto.AlertId, dto.DaXuLy, dto.PhanHoiAdmin, ct)
            .ConfigureAwait(false);

        if (!updated)
            return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy ca khẩn cấp 115.");

        string action = string.IsNullOrWhiteSpace(dto.PhanHoiAdmin) ? "EMERGENCY_UPDATE" : "EMERGENCY_REPLY";
        string detail = $"AlertID={dto.AlertId}; Target={dto.TargetUsername ?? dto.TargetUserId.ToString()}; DaXuLy={dto.DaXuLy}; PhanHoi={dto.PhanHoiAdmin}";
        await dbHelper.WriteAuditLogAsync(
            adminId,
            action,
            "EmergencyAlerts",
            dto.AlertId.ToString(),
            detail,
            session.DiaChiClient?.ToString(),
            success: true,
            ct).ConfigureAwait(false);

        return RequestRouter.Reply(request.Command, ErrorCode.Success, "Đã cập nhật trạng thái xử lý ca 115.");
    }

    private static async Task<BaseResponse> BroadcastSendAsync(
        ClientSession session,
        BaseRequest request,
        RealtimePushRepository repository,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        bool isSystemAdmin = string.Equals(session.Role, "SystemAdmin", StringComparison.OrdinalIgnoreCase);
        bool isContentAdmin = string.Equals(session.Role, "ContentAdmin", StringComparison.OrdinalIgnoreCase);
        if (!isSystemAdmin && !isContentAdmin)
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Bạn không có quyền phát thông báo toàn hệ thống.");

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu nội dung thông báo Broadcast.");

        var payload = ProtocolHelper.DeserializeData<BroadcastSendPayload>(request.Payload);
        if (payload is null || string.IsNullOrWhiteSpace(payload.TieuDe) || string.IsNullOrWhiteSpace(payload.NoiDung))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Tiêu đề và nội dung thông báo không được để trống.");

        // [VANDAP - BROADCAST] Bước 1–2: Phân quyền ("BaoTri" chỉ SystemAdmin) & lưu DB trước khi phát
        // Luồng: Ghi bản tin xuống SQL trước khi đẩy qua mạng để người dùng offline đăng nhập lại vẫn nhận bù đầy đủ.
        if (isContentAdmin && string.Equals(payload.Loai?.Trim(), "BaoTri", StringComparison.OrdinalIgnoreCase))
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Chỉ Quản trị hệ thống mới được phát thông báo bảo trì.");

        var item = await repository.SaveBroadcastAsync(userId, payload, ct).ConfigureAwait(false);

        var pushFrame = RequestRouter.Reply(
            LookupCommands.Broadcast,
            ErrorCode.Success,
            item.TieuDe,
            ProtocolHelper.SerializeData(item),
            requestId: string.Empty);

        string pushJson = ProtocolHelper.SerializeData(pushFrame);
        var onlineUserIds = tcpServer.LayDanhSachUserDangOnline();
        // [VANDAP - BROADCAST] Bước 3–4: Phát đồng loạt tới user online (hàng đợi DropOldest 200 tin) & đánh dấu đã nhận
        // Hỏi vặn: "Sao Broadcast cho DropOldest còn Chat/115 thì không?" -> Để giữ nhịp truyền, tránh tin thông báo đẩy nghẽn Chat/115; user mất tin sẽ nhận bù khi đăng nhập lại.
        foreach (int onlineUid in onlineUserIds)
        {
            int pushed = await tcpServer.DayTinChoUserAsync(onlineUid, pushJson, allowDropOldest: true, ct).ConfigureAwait(false);
            if (pushed > 0)
                await repository.MarkBroadcastDeliveredAsync(item.ThongBaoId, onlineUid, ct).ConfigureAwait(false);
        }

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Đã phát thông báo hệ thống thành công.",
            ProtocolHelper.SerializeData(item));
    }

    private static async Task<BaseResponse> BroadcastListAsync(
        BaseRequest request,
        RealtimePushRepository repository,
        CancellationToken ct)
    {
        var items = await repository.GetBroadcastListAsync(ct).ConfigureAwait(false);
        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Lấy danh sách thông báo thành công.",
            ProtocolHelper.SerializeData(items));
    }

    private static async Task<BaseResponse> BroadcastDeleteAsync(
        ClientSession session,
        BaseRequest request,
        RealtimePushRepository repository,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        bool isSystemAdmin = string.Equals(session.Role, UserRoles.SystemAdmin, StringComparison.OrdinalIgnoreCase);
        bool isContentAdmin = string.Equals(session.Role, UserRoles.ContentAdmin, StringComparison.OrdinalIgnoreCase);
        if (!isSystemAdmin && !isContentAdmin)
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Bạn không có quyền gỡ thông báo toàn hệ thống.");

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu thông tin BROADCAST_DELETE.");

        BroadcastDeleteRequest? dto = null;
        try { dto = ProtocolHelper.DeserializeData<BroadcastDeleteRequest>(request.Payload); } catch { }
        if (dto is null || dto.ThongBaoId <= 0 || dto.ThongBaoId > int.MaxValue)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Mã thông báo cần gỡ không hợp lệ.");

        int id = (int)dto.ThongBaoId;
        var (ok, tieuDe, dbLoai) = await repository
            .DeleteBroadcastAsync(id, userId, isSystemAdmin, session.DiaChiClient?.ToString(), ct)
            .ConfigureAwait(false);

        if (!ok)
        {
            if (string.Equals(dbLoai, "FORBIDDEN_MAINTENANCE", StringComparison.Ordinal))
                return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Chỉ Quản trị hệ thống mới được gỡ thông báo bảo trì.");
            return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy thông báo cần gỡ trên máy chủ.");
        }

        var pushFrame = RequestRouter.Reply(
            BroadcastDeletedPushCommand,
            ErrorCode.Success,
            "Thông báo đã bị gỡ khỏi hệ thống.",
            ProtocolHelper.SerializeData(new { ThongBaoId = id, Id = $"srv-{id}", TieuDe = tieuDe }),
            requestId: string.Empty);

        await tcpServer
            .DayTinTatCaDaDangNhapAsync(ProtocolHelper.SerializeData(pushFrame), allowDropOldest: false, ct)
            .ConfigureAwait(false);

        return RequestRouter.Reply(request.Command, ErrorCode.Success, "Đã gỡ thông báo khỏi toàn hệ thống.");
    }

    private static async Task<BaseResponse> SupportListAsync(
        ClientSession session,
        BaseRequest request,
        RealtimePushRepository repository,
        CancellationToken ct)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        bool isStaff = UserRoles.CanManageContent(session.Role);
        var items = await repository.ListSupportTicketsAsync(userId, isStaff, ct).ConfigureAwait(false);
        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Lấy danh sách phản ánh / báo lỗi thành công.",
            ProtocolHelper.SerializeData(items));
    }

    private static async Task<BaseResponse> SupportUpdateAsync(
        ClientSession session,
        BaseRequest request,
        RealtimePushRepository repository,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        if (session.UserId is not int adminId)
            return ChuaDangNhap(request.Command);

        if (!UserRoles.CanManageContent(session.Role))
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Chỉ quản trị viên hoặc bác sĩ mới được cập nhật xử lý báo lỗi.");

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu thông tin SUPPORT_UPDATE.");

        SupportUpdateRequest? dto = null;
        try { dto = ProtocolHelper.DeserializeData<SupportUpdateRequest>(request.Payload); } catch { }
        if (dto is null || dto.TicketId <= 0 || dto.TicketId > int.MaxValue)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Mã báo lỗi không hợp lệ.");

        var (ticket, ownerId, ownerUsername) = await repository
            .UpdateSupportTicketAsync(dto.TicketId, adminId, dto.DaSua, dto.PhanHoiAdmin, session.DiaChiClient?.ToString(), ct)
            .ConfigureAwait(false);

        if (ticket is null)
            return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy phiếu báo lỗi cần cập nhật.");

        var pushTicketFrame = RequestRouter.Reply(
            SupportUpdatePushCommand,
            ErrorCode.Success,
            "Cập nhật phiếu báo lỗi.",
            ProtocolHelper.SerializeData(ticket),
            requestId: string.Empty);
        string ticketJson = ProtocolHelper.SerializeData(pushTicketFrame);
        await tcpServer.DayTinTheoVaiTroAsync(ticketJson, allowDropOldest: false, ct, UserRoles.SystemAdmin, UserRoles.ContentAdmin).ConfigureAwait(false);

        if (ownerId is int uid && uid > 0)
        {
            await tcpServer.DayTinChoUserAsync(uid, ticketJson, allowDropOldest: false, ct).ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(dto.PhanHoiAdmin) && !string.IsNullOrWhiteSpace(ownerUsername))
            {
                var noticeFrame = RequestRouter.Reply(
                    PersonalNoticePushCommand,
                    ErrorCode.Success,
                    "Phản hồi báo lỗi từ quản trị viên.",
                    ProtocolHelper.SerializeData(new
                    {
                        TargetUsername = ownerUsername,
                        Loai = "BaoLoiHoTro",
                        TieuDe = $"Phản hồi báo lỗi #{ticket.Id}",
                        NoiDung = dto.PhanHoiAdmin.Trim(),
                        ThoiGian = DateTime.UtcNow,
                        MaHanhDong = "MO_HO_TRO"
                    }),
                    requestId: string.Empty);
                await tcpServer.DayTinChoUserAsync(uid, ProtocolHelper.SerializeData(noticeFrame), allowDropOldest: false, ct).ConfigureAwait(false);
            }
        }

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Đã cập nhật trạng thái xử lý báo lỗi.",
            ProtocolHelper.SerializeData(ticket));
    }

    private static async Task<BaseResponse> SupportAttachmentGetAsync(
        ClientSession session,
        BaseRequest request,
        RealtimePushRepository repository,
        CancellationToken ct)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu thông tin SUPPORT_ATTACHMENT_GET.");

        SupportAttachmentRequest? dto = null;
        try { dto = ProtocolHelper.DeserializeData<SupportAttachmentRequest>(request.Payload); } catch { }
        if (dto is null || dto.TicketId <= 0 || dto.TicketId > int.MaxValue || dto.ChunkIndex < 0)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Tham số tải tệp đính kèm không hợp lệ.");

        bool isStaff = UserRoles.CanManageContent(session.Role);
        var (found, allowed, tenFile, storedKey) = await repository
            .GetSupportAttachmentMetaAsync(dto.TicketId, userId, isStaff, ct)
            .ConfigureAwait(false);

        if (!found)
            return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy phiếu báo lỗi.");
        if (!allowed)
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Bạn không có quyền tải tệp đính kèm của phiếu này.");
        if (string.IsNullOrWhiteSpace(storedKey))
            return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Phiếu này không có tệp đính kèm trên máy chủ.");

        string safeStored = Path.GetFileName(storedKey);
        string reportsDir = Path.Combine(AppContext.BaseDirectory, "Uploads", "Reports");
        string fullPath = Path.Combine(reportsDir, safeStored);
        if (!File.Exists(fullPath))
            return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Tệp đính kèm không còn tồn tại trên máy chủ.");

        byte[] allBytes = await File.ReadAllBytesAsync(fullPath, ct).ConfigureAwait(false);
        int totalChunks = Math.Max(1, (int)Math.Ceiling(allBytes.Length / (double)MaxRawChunkBytes));
        if (dto.ChunkIndex >= totalChunks)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Chỉ số khối tệp vượt quá tổng số khối.");

        int offset = dto.ChunkIndex * MaxRawChunkBytes;
        int len = Math.Min(MaxRawChunkBytes, allBytes.Length - offset);
        string b64 = len > 0 ? Convert.ToBase64String(allBytes, offset, len) : string.Empty;

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Đã tải khối tệp đính kèm.",
            ProtocolHelper.SerializeData(new
            {
                FileName = string.IsNullOrWhiteSpace(tenFile) ? safeStored : tenFile,
                TotalChunks = totalChunks,
                DataBase64 = b64
            }));
    }

    private static async Task<BaseResponse> PersonalNoticeListAsync(
        ClientSession session,
        BaseRequest request,
        RealtimePushRepository repository,
        CancellationToken ct)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        var items = await repository.ListPersonalNoticesAsync(userId, ct).ConfigureAwait(false);
        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Lấy danh sách thông báo cá nhân thành công.",
            ProtocolHelper.SerializeData(items));
    }

    private static async Task<BaseResponse> FaqListAsync(
        BaseRequest request,
        RealtimePushRepository repository,
        CancellationToken ct)
    {
        string? tuKhoa = null;
        if (!string.IsNullOrWhiteSpace(request.Payload))
        {
            var req = ProtocolHelper.DeserializeData<FaqListRequestPayload>(request.Payload);
            tuKhoa = req?.TuKhoa;
        }

        var faqs = await repository.GetFaqsAsync(tuKhoa, ct).ConfigureAwait(false);
        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Lấy danh sách FAQ thành công.",
            ProtocolHelper.SerializeData(faqs));
    }

    // [VANDAP - BAO LOI] Bước 1/3 chia mảnh phía Server (UploadBeginAsync)
    // Kiểm tra đuôi tệp (.png/.jpg/.jpeg/.pdf), dung lượng <= 5 MB và giới hạn tối đa 3 phiên upload song song/người trước khi cấp phiên tạm.
    private static Task<BaseResponse> UploadBeginAsync(ClientSession session, BaseRequest request)
    {
        if (session.UserId is not int userId)
            return Task.FromResult(ChuaDangNhap(request.Command));

        if (string.IsNullOrWhiteSpace(request.Payload))
            return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu thông tin UPLOAD_BEGIN."));

        var payload = ProtocolHelper.DeserializeData<UploadBeginPayload>(request.Payload);
        if (payload is null || string.IsNullOrWhiteSpace(payload.FileId) || string.IsNullOrWhiteSpace(payload.MoTa))
            return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thông tin báo lỗi hoặc FileId không hợp lệ."));

        if (payload.TongByte < 0 || payload.SoKhoi < 0)
            return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Kích thước hoặc số khối tệp không hợp lệ."));

        if (payload.TongByte > MaxUploadFileBytes)
            return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.PayloadTooLarge, "Tệp đính kèm vượt quá giới hạn tối đa 5 MB."));

        if (payload.TongByte > 0)
        {
            if (string.IsNullOrWhiteSpace(payload.TenFile))
                return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu tên tệp đính kèm."));

            string ext = Path.GetExtension(payload.TenFile.Trim());
            if (!AllowedExtensions.Contains(ext))
                return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Chỉ cho phép tệp .png, .jpg, .jpeg hoặc .pdf."));

            if (payload.SoKhoi <= 0)
                return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Số khối phải lớn hơn 0 khi có tệp đính kèm."));
        }

        SweepExpiredUploads();

        string fileId = payload.FileId.Trim();
        if (!IsSafeFileId(fileId))
            return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "FileId chỉ được gồm chữ cái, số, dấu '-' hoặc '_' (tối đa 64 ký tự)."));

        if (ActiveUploads.TryGetValue(fileId, out var existing) && existing.UserId != userId)
            return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "FileId đang thuộc về một phiên tải tệp khác."));

        int userActiveCount = ActiveUploads.Values.Count(u => u.UserId == userId && !string.Equals(u.FileId, fileId, StringComparison.Ordinal));
        if (userActiveCount >= MaxConcurrentUploadsPerUser)
            return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.TooManyRequests, "Đang có quá nhiều phiên tải tệp chưa hoàn tất. Vui lòng thử lại sau."));

        ActiveUploads[fileId] = new UploadState
        {
            UserId = userId,
            FileId = fileId,
            TenFile = string.IsNullOrWhiteSpace(payload.TenFile) ? null : Path.GetFileName(payload.TenFile.Trim()),
            TongByte = payload.TongByte,
            SoKhoi = payload.SoKhoi,
            PhanLoai = string.IsNullOrWhiteSpace(payload.PhanLoai) ? "Báo lỗi" : payload.PhanLoai.Trim(),
            MoTa = payload.MoTa.Trim()
        };

        return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.Success, "Sẵn sàng nhận khối tệp."));
    }

    // [VANDAP - BAO LOI] Bước 2/3 chia mảnh phía Server (UploadChunkAsync)
    // Giải mã từng mảnh Base64 (tối đa 32 KiB dữ liệu gốc/mảnh) và lưu tạm vào đúng chỉ số ChunkIndex (để tránh vượt trần gói TCP 64 KiB).
    private static Task<BaseResponse> UploadChunkAsync(ClientSession session, BaseRequest request)
    {
        if (session.UserId is not int userId)
            return Task.FromResult(ChuaDangNhap(request.Command));

        if (string.IsNullOrWhiteSpace(request.Payload))
            return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu dữ liệu UPLOAD_CHUNK."));

        var payload = ProtocolHelper.DeserializeData<UploadChunkPayload>(request.Payload);
        if (payload is null || string.IsNullOrWhiteSpace(payload.FileId) || string.IsNullOrWhiteSpace(payload.DuLieuBase64))
            return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Khối dữ liệu không hợp lệ."));

        string fileId = payload.FileId.Trim();
        if (!ActiveUploads.TryGetValue(fileId, out var state) || state.UserId != userId)
            return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy phiên tải tệp."));

        if (payload.ChiSo < 0 || payload.ChiSo >= state.SoKhoi)
            return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Chỉ số khối nằm ngoài phạm vi."));

        byte[] rawChunk;
        try
        {
            rawChunk = Convert.FromBase64String(payload.DuLieuBase64);
        }
        catch (FormatException)
        {
            return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Dữ liệu Base64 không hợp lệ."));
        }

        if (rawChunk.Length > MaxRawChunkBytes)
            return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.PayloadTooLarge, "Mỗi khối dữ liệu thô tối đa 32 KiB."));

        state.Chunks[payload.ChiSo] = rawChunk;
        return Task.FromResult(RequestRouter.Reply(request.Command, ErrorCode.Success, $"Đã nhận khối {payload.ChiSo + 1}/{state.SoKhoi}."));
    }

    private static async Task<BaseResponse> UploadEndAsync(
        ClientSession session,
        BaseRequest request,
        RealtimePushRepository repository,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu FileId UPLOAD_END.");

        var payload = ProtocolHelper.DeserializeData<UploadEndPayload>(request.Payload);
        if (payload is null || string.IsNullOrWhiteSpace(payload.FileId))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "FileId không hợp lệ.");

        string fileId = payload.FileId.Trim();
        // [VANDAP - BAO LOI] Bước 3/3 hoàn tất phía Server (UploadEndAsync)
        // Dùng ActiveUploads.TryRemove nguyên tử để chặn trường hợp bấm đúp gửi 2 lần tạo 2 phiếu trùng, kiểm đủ mảnh & byte rồi ghép tệp lưu Uploads/Reports.
        if (!ActiveUploads.TryGetValue(fileId, out var state) || state.UserId != userId)
            return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy phiên tải tệp.");

        if (!ActiveUploads.TryRemove(new KeyValuePair<string, UploadState>(fileId, state)))
            return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy phiên tải tệp.");

        string? storedFileKey = null;
        if (state.TongByte > 0)
        {
            if (state.Chunks.Count != state.SoKhoi)
                return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Tệp chưa nhận đủ số khối.");

            long actualBytes = 0;
            for (int i = 0; i < state.SoKhoi; i++)
            {
                if (!state.Chunks.TryGetValue(i, out var chunk))
                    return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, $"Thiếu khối dữ liệu thứ {i}.");
                actualBytes += chunk.Length;
            }

            if (actualBytes != state.TongByte)
                return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Tổng dung lượng tệp sau khi ghép không khớp.");

            string reportsDir = Path.Combine(AppContext.BaseDirectory, "Uploads", "Reports");
            Directory.CreateDirectory(reportsDir);
            string safeFileName = $"{DateTime.UtcNow:yyyyMMddHHmmss}_{state.FileId}_{state.TenFile}";
            string savedPath = Path.Combine(reportsDir, safeFileName);
            storedFileKey = safeFileName;

            await using var fs = new FileStream(savedPath, FileMode.Create, FileAccess.Write, FileShare.None);
            for (int i = 0; i < state.SoKhoi; i++)
            {
                byte[] chunk = state.Chunks[i];
                await fs.WriteAsync(chunk, ct).ConfigureAwait(false);
            }
        }

        var ticket = await repository
            .SaveBaoLoiAsync(userId, state.PhanLoai, state.MoTa, state.TenFile, state.TongByte, storedFileKey, ct)
            .ConfigureAwait(false);

        var wireTicket = new RealtimePushRepository.SupportTicketWireItem(
            Id: ticket.Id,
            NguoiGui: ticket.NguoiGui,
            PhanLoai: ticket.PhanLoai,
            MoTa: ticket.MoTa,
            TenTep: ticket.TenTep ?? string.Empty,
            KichThuocText: ticket.KichThuoc,
            ThoiGian: DateTime.SpecifyKind(ticket.ThoiGianGui, DateTimeKind.Utc),
            DaSua: false,
            DuongDanTep: ticket.DuongDanTep,
            PhanHoiAdmin: null,
            ThoiGianPhanHoi: null);

        var pushFrame = RequestRouter.Reply(
            SupportPushCommand,
            ErrorCode.Success,
            "Báo lỗi / góp ý mới.",
            ProtocolHelper.SerializeData(wireTicket),
            requestId: string.Empty);
        await tcpServer
            .DayTinTheoVaiTroAsync(ProtocolHelper.SerializeData(pushFrame), allowDropOldest: false, ct, UserRoles.SystemAdmin)
            .ConfigureAwait(false);

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Đã tiếp nhận báo lỗi / góp ý thành công.",
            ProtocolHelper.SerializeData(wireTicket));
    }

    private static void SweepExpiredUploads()
    {
        DateTime cutoff = DateTime.UtcNow - UploadSessionTtl;
        foreach (var pair in ActiveUploads)
        {
            if (pair.Value.CreatedUtc < cutoff)
                ActiveUploads.TryRemove(pair.Key, out _);
        }
    }

    private static bool IsSafeFileId(string fileId)
    {
        if (string.IsNullOrEmpty(fileId) || fileId.Length > 64)
            return false;

        foreach (char c in fileId)
        {
            bool ok = (c >= '0' && c <= '9') ||
                      (c >= 'A' && c <= 'Z') ||
                      (c >= 'a' && c <= 'z') ||
                      c == '-' || c == '_';
            if (!ok)
                return false;
        }
        return true;
    }

    private static BaseResponse ChuaDangNhap(string command) =>
        RequestRouter.Reply(command, ErrorCode.Unauthorized, "Bạn cần đăng nhập trước khi sử dụng chức năng này.");
}
