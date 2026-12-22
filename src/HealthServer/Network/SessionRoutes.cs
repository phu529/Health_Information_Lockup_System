using System.Net;
using HealthShared;

namespace HealthServer.Network;

internal static class SessionRoutes
{
    public static void Register(RequestRouter router, TcpServer tcpServer)
    {
        // Xem danh sách thiết bị/phiên đang trực tuyến (User xem của mình; SystemAdmin xem được mọi tài khoản).
        router.Register(SessionCommands.ListSessions, (session, req, _) =>
        {
            if (session.UserId is not int userId)
                return Task.FromResult(RequestRouter.Reply(req.Command, ErrorCode.Unauthorized, "Chưa đăng nhập."));

            int targetUserId = userId;
            if (!string.IsNullOrWhiteSpace(req.Payload))
            {
                try
                {
                    var dto = ProtocolHelper.DeserializeData<ListSessionsRequestPayload>(req.Payload);
                    if (dto?.UserId is int requestedUserId && requestedUserId > 0 && requestedUserId != userId)
                    {
                        if (!string.Equals(session.Role, UserRoles.SystemAdmin, StringComparison.OrdinalIgnoreCase))
                        {
                            return Task.FromResult(RequestRouter.Reply(
                                req.Command,
                                ErrorCode.Forbidden,
                                "Chỉ Quản trị viên hệ thống mới được xem danh sách phiên của tài khoản khác."));
                        }

                        targetUserId = requestedUserId;
                    }
                }
                catch
                {
                    return Task.FromResult(RequestRouter.Reply(req.Command, ErrorCode.BadRequest, "Dữ liệu LIST_SESSIONS không hợp lệ."));
                }
            }

            var items = tcpServer.LayPhienTheoUser(targetUserId)
                .Select(p => new SessionInfoPayload(
                    p.Id,
                    p.TenMay,
                    p.HeDieuHanh,
                    (p.DiaChiClient as IPEndPoint)?.Address.ToString() ?? "unknown",
                    DateTime.SpecifyKind(p.ThoiDiemNoiUtc, DateTimeKind.Utc),
                    p.Id == session.Id))
                .ToList();

            return Task.FromResult(RequestRouter.Reply(
                req.Command, ErrorCode.Success, "Lấy danh sách phiên thành công.",
                ProtocolHelper.SerializeData(items)));
        });

        // Đăng xuất thiết bị từ xa: đẩy thông báo FORCED_LOGOUT_NOTICE rồi đóng kết nối socket mục tiêu ngay lập tức.
        router.Register(SessionCommands.ForceLogout, async (session, req, _) =>
        {
            if (session.UserId is not int userId)
                return RequestRouter.Reply(req.Command, ErrorCode.Unauthorized, "Chưa đăng nhập.");

            var dto = ProtocolHelper.DeserializeData<ForceLogoutPayload>(req.Payload);
            if (string.IsNullOrWhiteSpace(dto?.SessionId))
                return RequestRouter.Reply(req.Command, ErrorCode.BadRequest, "Thiếu SessionId.");

            bool isSystemAdmin = string.Equals(session.Role, UserRoles.SystemAdmin, StringComparison.OrdinalIgnoreCase);
            ClientSession? target = isSystemAdmin
                ? tcpServer.TimPhienTheoId(dto.SessionId)
                : tcpServer.LayPhienTheoUser(userId).FirstOrDefault(p => p.Id == dto.SessionId);

            if (target is null)
                return RequestRouter.Reply(req.Command, ErrorCode.NotFound, "Không tìm thấy phiên.");

            await tcpServer.ThuHoiMotPhienAsync(target, dto.LyDo ?? "Bạn đã bị đăng xuất từ một thiết bị khác.");
            return RequestRouter.Reply(req.Command, ErrorCode.Success, "Đã đăng xuất phiên được chọn.");
        });

        // Đăng xuất toàn bộ các thiết bị khác (giữ lại đúng phiên hiện tại đang thao tác).
        router.Register(SessionCommands.ForceLogoutOthers, async (session, req, _) =>
        {
            if (session.UserId is not int userId)
                return RequestRouter.Reply(req.Command, ErrorCode.Unauthorized, "Chưa đăng nhập.");

            var others = tcpServer.LayPhienTheoUser(userId).Where(p => p.Id != session.Id).ToList();
            foreach (var p in others)
                await tcpServer.ThuHoiMotPhienAsync(p, "Tài khoản đã đăng xuất tất cả thiết bị khác.");

            return RequestRouter.Reply(req.Command, ErrorCode.Success, $"Đã đăng xuất {others.Count} phiên khác.");
        });

        // Đăng xuất tài khoản trên phiên hiện tại nhưng vẫn giữ đường ống TCP/TLS để đăng nhập tài khoản khác.
        router.Register(SessionCommands.Logout, async (session, req, _) =>
        {
            int? oldUid = session.UserId;
            string? oldRole = session.Role;
            session.DangXuatPhien();
            if (oldUid is int uid && tcpServer.OnUserSessionEnded is not null)
            {
                try { await tcpServer.OnUserSessionEnded(uid, oldRole, CancellationToken.None).ConfigureAwait(false); } catch { }
            }
            return RequestRouter.Reply(req.Command, ErrorCode.Success, "Đăng xuất thành công.");
        });
    }
}
