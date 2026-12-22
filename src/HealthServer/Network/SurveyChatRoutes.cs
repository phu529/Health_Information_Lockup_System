using HealthShared;

namespace HealthServer.Network;

internal static class SurveyChatRoutes
{
    public const string ChatReplyCommand = "CHAT_REPLY";
    public const string ChatSyncCommand = "CHAT_SYNC";
    public const string DoctorSpecialtyGetCommand = "DOCTOR_SPECIALTY_GET";

    private sealed record ChatReplyRequest(
        int TargetUserId,
        string? TargetUsername,
        int DoctorId,
        string? NoiDung,
        string? TenBacSiHienThi = null);

    public static void Register(
        RequestRouter router,
        SurveyChatRepository repository,
        TcpServer tcpServer)
    {
        // [VANDAP - CHAT] Cửa nhận các lệnh Tư vấn & Khảo sát (SURVEY_SUBMIT, CHAT_SEND, CHAT_REPLY, CHAT_SYNC, DOCTOR_STATUS).
        router.Register(LookupCommands.SurveySubmit, (s, r, t) => SubmitSurveyAsync(s, r, repository, t));
        router.Register(LookupCommands.SurveyGetLatest, (s, r, t) => GetLatestSurveyAsync(s, r, repository, t));
        router.Register(LookupCommands.ChatSend, (s, r, t) => ChatSendAsync(s, r, repository, tcpServer, t));
        router.Register(ChatReplyCommand, (s, r, t) => ChatReplyAsync(s, r, repository, tcpServer, t));
        router.Register(ChatSyncCommand, (s, r, t) => ChatSyncAsync(s, r, repository, t));
        router.Register(DoctorSpecialtyGetCommand, (s, r, t) => DoctorSpecialtyGetAsync(s, r, repository, t));
        router.Register(SurveyChatCommands.DoctorStatus, (s, r, t) => UpdateDoctorStatusAsync(s, r, repository, tcpServer, t));
    }

    // [VANDAP - CHAT] Chống mất tin khi ngoại tuyến (DeliverPendingMessagesAsync)
    // Luồng: Ngay khi bệnh nhân hoặc bác sĩ đăng nhập lại, tự kéo các tin nhắn đang chờ (DaDoc = 0)
    //        từ SQL đẩy qua socket rồi mới đánh dấu đã giao (tránh mất tin lúc mất mạng).
    public static async Task DeliverPendingMessagesAsync(
        ClientSession session,
        SurveyChatRepository repository,
        CancellationToken ct = default)
    {
        if (session.UserId is not int userId)
            return;

        try
        {
            var pending = await repository.GetPendingMessagesAsync(userId, session.Role, ct).ConfigureAwait(false);
            foreach (var msg in pending)
            {
                var pushFrame = RequestRouter.Reply(
                    LookupCommands.ChatRecv,
                    ErrorCode.Success,
                    "Tin nhắn tư vấn chờ.",
                    ProtocolHelper.SerializeData(msg),
                    requestId: string.Empty);

                string json = ProtocolHelper.SerializeData(pushFrame);
                if (await session.DayTinAsync(json, allowDropOldest: false, ct).ConfigureAwait(false))
                    await repository.MarkMessageDeliveredAsync(msg.TinNhanId, ct).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"{TcpServer.Gio()} [CHAT] Lỗi gửi bù tin chờ: {ex.GetType().Name}");
        }
    }

    private static async Task<BaseResponse> SubmitSurveyAsync(
        ClientSession session,
        BaseRequest request,
        SurveyChatRepository repository,
        CancellationToken ct)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu dữ liệu khảo sát nhanh.");

        var payload = ProtocolHelper.DeserializeData<SurveySubmitPayload>(request.Payload);
        if (payload is null)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Dữ liệu khảo sát không hợp lệ.");

        if (string.IsNullOrWhiteSpace(payload.GioiTinh) ||
            payload.NamSinh is < 1900 or > 2100 ||
            string.IsNullOrWhiteSpace(payload.MaNhomCoQuan) ||
            string.IsNullOrWhiteSpace(payload.TenNhomCoQuan) ||
            payload.TrieuChungIds is null || payload.TrieuChungIds.Length == 0 ||
            string.IsNullOrWhiteSpace(payload.ThoiGianKeoDai) ||
            string.IsNullOrWhiteSpace(payload.MucDoKhoChiu))
        {
            return RequestRouter.Reply(
                request.Command,
                ErrorCode.BadRequest,
                "Vui lòng điền đủ 6 trường bắt buộc (giới tính, năm sinh, nhóm cơ quan, triệu chứng, thời gian, mức độ).");
        }

        var result = await repository.SubmitSurveyAsync(userId, payload, ct).ConfigureAwait(false);
        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Đã lưu phiếu khảo sát nhanh thành công.",
            ProtocolHelper.SerializeData(result));
    }

    private static async Task<BaseResponse> GetLatestSurveyAsync(
        ClientSession session,
        BaseRequest request,
        SurveyChatRepository repository,
        CancellationToken ct)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        var latest = await repository.GetLatestSurveyAsync(userId, ct).ConfigureAwait(false);
        if (latest is null)
            return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Người dùng chưa có phiếu khảo sát nào.");

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Lấy phiếu khảo sát mới nhất thành công.",
            ProtocolHelper.SerializeData(latest));
    }

    // [VANDAP - CHAT] Luồng Bệnh nhân gửi tin tư vấn phía Server (ChatSendAsync)
    // Luồng: (1) Kiểm tra bác sĩ Rảnh/Bận -> chặn ngay nếu đang Bận.
    //        (2) Lưu tin nhắn (+ SurveyId) xuống dbo.TinNhan trước khi đẩy qua mạng.
    //        (3) Đẩy realtime tới đúng bác sĩ phụ trách hoặc các bác sĩ online đúng chuyên khoa (không DropOldest).
    private static async Task<BaseResponse> ChatSendAsync(
        ClientSession session,
        BaseRequest request,
        SurveyChatRepository repository,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu nội dung tin nhắn.");

        var payload = ProtocolHelper.DeserializeData<ChatSendPayload>(request.Payload);
        if (payload is null || string.IsNullOrWhiteSpace(payload.NoiDung))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Nội dung tin nhắn không được để trống.");

        var (sendResp, pushPayload, targetUserId, errMsg) = await repository
            .SaveChatMessageAsync(userId, session.Role, payload, ct)
            .ConfigureAwait(false);

        if (sendResp is null || pushPayload is null)
        {
            bool isBusy = !string.IsNullOrWhiteSpace(errMsg) &&
                          errMsg.Contains("đang bận", StringComparison.OrdinalIgnoreCase);
            return RequestRouter.Reply(
                request.Command,
                isBusy ? ErrorCode.Conflict : ErrorCode.BadRequest,
                errMsg ?? "Không thể gửi tin nhắn.");
        }

        var pushFrame = RequestRouter.Reply(
            LookupCommands.ChatRecv,
            ErrorCode.Success,
            "Tin nhắn tư vấn mới.",
            ProtocolHelper.SerializeData(pushPayload),
            requestId: string.Empty);

        string pushJson = ProtocolHelper.SerializeData(pushFrame);

        int pushedCount = 0;
        // [VANDAP - CHAT] Lọc đúng chuyên khoa để đẩy realtime tới bác sĩ trực (hoặc giữ lại gửi bù nếu offline)
        if (pushPayload.LaBenhNhan)
        {
            if (targetUserId is int docUid)
            {
                pushedCount = await tcpServer.DayTinChoUserAsync(docUid, pushJson, allowDropOldest: false, ct).ConfigureAwait(false);
            }
            else
            {
                var docSessions = tcpServer.LayTatCaPhienTheoVaiTro(UserRoles.ContentAdmin);
                foreach (var docSession in docSessions)
                {
                    if (docSession.UserId is not int candidateUid) continue;
                    var (_, docCk, _) = await repository.GetDoctorSpecialtyProfileAsync(candidateUid, ct).ConfigureAwait(false);
                    if (!SurveyChatRepository.CanDoctorAccessSpecialty(docCk, pushPayload.ChuyenKhoa))
                        continue;

                    if (await docSession.DayTinAsync(pushJson, allowDropOldest: false, ct).ConfigureAwait(false))
                        pushedCount++;
                }
            }
        }
        else if (targetUserId is int pid)
        {
            pushedCount = await tcpServer.DayTinChoUserAsync(pid, pushJson, allowDropOldest: false, ct).ConfigureAwait(false);
        }

        // Chỉ đánh dấu đã giao khi đẩy được tới máy nhận; nếu người nhận offline thì giữ lại để DeliverPendingMessagesAsync gửi bù sau.
        if (pushedCount > 0)
            await repository.MarkMessageDeliveredAsync(pushPayload.TinNhanId, ct).ConfigureAwait(false);

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            pushedCount > 0 ? "Đã gửi tin nhắn tư vấn." : "Đã lưu tin nhắn chờ (người nhận hiện ngoại tuyến).",
            ProtocolHelper.SerializeData(sendResp));
    }

    // [VANDAP - CHAT] Luồng Bác sĩ trả lời bệnh nhân phía Server (ChatReplyAsync)
    // Luồng: Kiểm quyền bác sĩ đúng chuyên khoa phụ trách -> lưu phản hồi xuống SQL -> đẩy realtime về đúng bệnh nhân đang chọn.
    private static async Task<BaseResponse> ChatReplyAsync(
        ClientSession session,
        BaseRequest request,
        SurveyChatRepository repository,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        if (session.UserId is not int staffId)
            return ChuaDangNhap(request.Command);

        if (!UserRoles.CanManageContent(session.Role))
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Chỉ bác sĩ hoặc quản trị viên mới được phản hồi tư vấn.");

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu thông tin CHAT_REPLY.");

        ChatReplyRequest? dto = null;
        try { dto = ProtocolHelper.DeserializeData<ChatReplyRequest>(request.Payload); } catch { }
        if (dto is null || string.IsNullOrWhiteSpace(dto.NoiDung))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Nội dung phản hồi tư vấn không được để trống.");

        var (pushPayload, targetUid, errMsg) = await repository
            .SaveDoctorReplyAsync(staffId, session.Role, dto.TargetUserId, dto.TargetUsername, dto.DoctorId, dto.NoiDung, dto.TenBacSiHienThi, ct)
            .ConfigureAwait(false);

        if (pushPayload is null)
        {
            if (!string.IsNullOrWhiteSpace(errMsg) && errMsg.StartsWith("FORBIDDEN:", StringComparison.Ordinal))
            {
                return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, errMsg["FORBIDDEN:".Length..]);
            }
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, errMsg ?? "Không thể lưu phản hồi tư vấn.");
        }

        var pushFrame = RequestRouter.Reply(
            LookupCommands.ChatRecv,
            ErrorCode.Success,
            "Phản hồi tư vấn mới từ bác sĩ.",
            ProtocolHelper.SerializeData(pushPayload),
            requestId: string.Empty);

        int pushedCount = await tcpServer
            .DayTinChoUserAsync(targetUid, ProtocolHelper.SerializeData(pushFrame), allowDropOldest: false, ct)
            .ConfigureAwait(false);

        if (pushedCount > 0)
            await repository.MarkMessageDeliveredAsync(pushPayload.TinNhanId, ct).ConfigureAwait(false);

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            pushedCount > 0 ? "Đã gửi phản hồi tư vấn cho bệnh nhân." : "Đã lưu phản hồi (bệnh nhân hiện ngoại tuyến).",
            ProtocolHelper.SerializeData(new { pushPayload.TinNhanId }));
    }

    private static async Task<BaseResponse> ChatSyncAsync(
        ClientSession session,
        BaseRequest request,
        SurveyChatRepository repository,
        CancellationToken ct)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        bool isStaff = UserRoles.CanManageContent(session.Role);
        var items = await repository.SyncChatMessagesAsync(userId, isStaff, session.Role, ct).ConfigureAwait(false);
        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Đồng bộ hội thoại tư vấn thành công.",
            ProtocolHelper.SerializeData(items));
    }

    private static async Task<BaseResponse> DoctorSpecialtyGetAsync(
        ClientSession session,
        BaseRequest request,
        SurveyChatRepository repository,
        CancellationToken ct)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        if (!UserRoles.CanManageContent(session.Role))
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Chỉ bác sĩ hoặc quản trị viên mới được xem chuyên khoa phụ trách.");

        if (string.Equals(session.Role, UserRoles.SystemAdmin, StringComparison.OrdinalIgnoreCase))
        {
            return RequestRouter.Reply(
                request.Command,
                ErrorCode.Success,
                "Thông tin quyền bác sĩ tổng hệ thống.",
                ProtocolHelper.SerializeData(new { BacSiId = 0, ChuyenKhoa = "Đa khoa", LaBacSiTong = true }));
        }

        var (bacSiId, chuyenKhoa, laBacSiTong) = await repository.GetDoctorSpecialtyProfileAsync(userId, ct).ConfigureAwait(false);
        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Lấy chuyên khoa bác sĩ thành công.",
            ProtocolHelper.SerializeData(new { BacSiId = bacSiId, ChuyenKhoa = chuyenKhoa, LaBacSiTong = laBacSiTong }));
    }

    public static async Task BroadcastDoctorStatusAsync(
        TcpServer tcpServer,
        int doctorId,
        bool dangRanh,
        CancellationToken ct = default)
    {
        if (doctorId <= 0) return;

        var pushPayload = new DoctorStatusPushPayload(doctorId, dangRanh);
        var pushFrame = RequestRouter.Reply(
            SurveyChatCommands.DoctorStatusPush,
            ErrorCode.Success,
            "Cập nhật trạng thái bác sĩ.",
            ProtocolHelper.SerializeData(pushPayload),
            requestId: string.Empty);

        await tcpServer
            .DayTinTatCaDaDangNhapAsync(ProtocolHelper.SerializeData(pushFrame), allowDropOldest: false, ct)
            .ConfigureAwait(false);
    }

    // [VANDAP - CHAT] Cập nhật trạng thái Rảnh/Bận của bác sĩ & phát realtime (UpdateDoctorStatusAsync)
    // Luồng: Lưu DB làm nguồn chuẩn -> phát DOCTOR_STATUS_PUSH đồng loạt tới toàn bộ Client đang kết nối.
    private static async Task<BaseResponse> UpdateDoctorStatusAsync(
        ClientSession session,
        BaseRequest request,
        SurveyChatRepository repository,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        if (session.UserId is not int actorUserId)
            return ChuaDangNhap(request.Command);

        if (!string.Equals(session.Role, "ContentAdmin", StringComparison.OrdinalIgnoreCase))
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Chỉ bác sĩ (ContentAdmin) mới được đổi trạng thái Rảnh/Bận.");

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu trạng thái bác sĩ.");

        var payload = ProtocolHelper.DeserializeData<DoctorStatusRequestPayload>(request.Payload);
        if (payload is null ||
            (!string.Equals(payload.TrangThai, "Ranh", StringComparison.OrdinalIgnoreCase) &&
             !string.Equals(payload.TrangThai, "Ban", StringComparison.OrdinalIgnoreCase)))
        {
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Trạng thái chỉ nhận: Ranh hoặc Ban.");
        }

        var (ok, status, msg, doctorId, dangRanh) = await repository
            .UpdateDoctorStatusAsync(
                actorUserId,
                payload.DoctorId,
                payload.TrangThai,
                uid => tcpServer.CoPhienOnlineTheoUser(uid),
                ct)
            .ConfigureAwait(false);

        if (!ok)
            return RequestRouter.Reply(request.Command, status, msg);

        await BroadcastDoctorStatusAsync(tcpServer, doctorId, dangRanh, ct).ConfigureAwait(false);

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            msg,
            ProtocolHelper.SerializeData(new DoctorStatusPushPayload(doctorId, dangRanh)));
    }

    private static BaseResponse ChuaDangNhap(string command) =>
        RequestRouter.Reply(command, ErrorCode.Unauthorized, "Bạn cần đăng nhập trước khi sử dụng chức năng này.");
}
