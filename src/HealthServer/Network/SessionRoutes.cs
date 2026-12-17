using System.Net;
using HealthShared;

namespace HealthServer.Network;

internal static class SessionRoutes
{
    public static void Register(RequestRouter router, TcpServer tcpServer)
    {
        router.Register(SessionCommands.ListSessions, (session, req, _) =>
        {
            if (session.UserId is not int userId)
                return Task.FromResult(RequestRouter.Reply(req.Command, ErrorCode.Unauthorized, "Chưa đăng nhập."));

            var items = tcpServer.LayPhienTheoUser(userId)
                .Select(p => new SessionInfoPayload(
                    p.Id,
                    p.TenMay,
                    p.HeDieuHanh,
                    (p.DiaChiClient as IPEndPoint)?.Address.ToString() ?? "unknown",
                    p.ThoiDiemNoiUtc,
                    p.Id == session.Id))
                .ToList();

            return Task.FromResult(RequestRouter.Reply(
                req.Command, ErrorCode.Success, "Lấy danh sách phiên thành công.",
                ProtocolHelper.SerializeData(items)));
        });

        router.Register(SessionCommands.ForceLogout, async (session, req, _) =>
        {
            if (session.UserId is not int userId)
                return RequestRouter.Reply(req.Command, ErrorCode.Unauthorized, "Chưa đăng nhập.");

            var dto = ProtocolHelper.DeserializeData<ForceLogoutPayload>(req.Payload);
            if (string.IsNullOrWhiteSpace(dto?.SessionId))
                return RequestRouter.Reply(req.Command, ErrorCode.BadRequest, "Thiếu SessionId.");

            var target = tcpServer.LayPhienTheoUser(userId).FirstOrDefault(p => p.Id == dto.SessionId);
            if (target is null)
                return RequestRouter.Reply(req.Command, ErrorCode.NotFound, "Không tìm thấy phiên.");

            await tcpServer.ThuHoiMotPhienAsync(target, dto.LyDo ?? "Bạn đã bị đăng xuất từ một thiết bị khác.");
            return RequestRouter.Reply(req.Command, ErrorCode.Success, "Đã đăng xuất phiên được chọn.");
        });

        router.Register(SessionCommands.ForceLogoutOthers, async (session, req, _) =>
        {
            if (session.UserId is not int userId)
                return RequestRouter.Reply(req.Command, ErrorCode.Unauthorized, "Chưa đăng nhập.");

            var others = tcpServer.LayPhienTheoUser(userId).Where(p => p.Id != session.Id).ToList();
            foreach (var p in others)
                await tcpServer.ThuHoiMotPhienAsync(p, "Tài khoản đã đăng xuất tất cả thiết bị khác.");

            return RequestRouter.Reply(req.Command, ErrorCode.Success, $"Đã đăng xuất {others.Count} phiên khác.");
        });

        router.Register(SessionCommands.Logout, (session, req, _) =>
        {
            session.DangXuatPhien();
            return Task.FromResult(RequestRouter.Reply(req.Command, ErrorCode.Success, "Đăng xuất thành công."));
        });
    }
}
