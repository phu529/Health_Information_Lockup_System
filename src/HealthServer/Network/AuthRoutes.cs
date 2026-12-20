using HealthShared;

namespace HealthServer.Network;

internal static class AuthRoutes
{
    public static void Register(
        RequestRouter router,
        AuthRequestHandler handler,
        Func<ClientSession, CancellationToken, Task>? onLoginSuccess = null)
    {
        router.Register(AuthCommands.Login, async (session, request, token) =>
        {
            if (string.IsNullOrWhiteSpace(request.Payload))
                return Thieu(request.Command);

            var loginPayload = ProtocolHelper.DeserializeData<LoginPayload>(request.Payload);
            if (loginPayload is not null && (!string.IsNullOrWhiteSpace(loginPayload.TenMay) || !string.IsNullOrWhiteSpace(loginPayload.HeDieuHanh)))
                session.GanThietBi(loginPayload.TenMay, loginPayload.HeDieuHanh);

            var response = await handler.LoginAsync(loginPayload, session).ConfigureAwait(false);

            if (response.Status == ErrorCode.Success && session.UserId is not null && onLoginSuccess is not null)
                await onLoginSuccess(session, token).ConfigureAwait(false);

            return response;
        });

        router.Register(AuthCommands.Register, (session, request, token) =>
            string.IsNullOrWhiteSpace(request.Payload)
                ? Task.FromResult(Thieu(request.Command))
                : handler.RegisterAsync(ProtocolHelper.DeserializeData<RegisterPayload>(request.Payload)));

        router.Register(AuthCommands.RequestPasswordResetOtp, (session, request, token) =>
            string.IsNullOrWhiteSpace(request.Payload)
                ? Task.FromResult(Thieu(request.Command))
                : handler.RequestPasswordResetOtpAsync(
                    ProtocolHelper.DeserializeData<RequestPasswordResetOtpPayload>(request.Payload), session));

        router.Register(AuthCommands.VerifyPasswordResetOtp, (session, request, token) =>
            string.IsNullOrWhiteSpace(request.Payload)
                ? Task.FromResult(Thieu(request.Command))
                : handler.VerifyPasswordResetOtpAsync(
                    ProtocolHelper.DeserializeData<VerifyPasswordResetOtpPayload>(request.Payload)));

        router.Register(AuthCommands.ResetPasswordWithToken, (session, request, token) =>
            string.IsNullOrWhiteSpace(request.Payload)
                ? Task.FromResult(Thieu(request.Command))
                : handler.ResetPasswordWithTokenAsync(
                    ProtocolHelper.DeserializeData<ResetPasswordWithTokenPayload>(request.Payload), session));

        router.Register(AuthCommands.AdminOtpSend, (session, request, token) =>
        {
            var payload = string.IsNullOrWhiteSpace(request.Payload)
                ? null
                : ProtocolHelper.DeserializeData<AdminOtpSendPayload>(request.Payload);
            return handler.SendAdminOtpAsync(payload, session);
        });

        router.Register(AuthCommands.AdminOtpVerify, async (session, request, token) =>
        {
            if (string.IsNullOrWhiteSpace(request.Payload))
                return Thieu(request.Command);

            var response = await handler.VerifyAdminOtpAsync(
                ProtocolHelper.DeserializeData<AdminOtpVerifyPayload>(request.Payload), session).ConfigureAwait(false);

            if (response.Status == ErrorCode.Success && onLoginSuccess is not null)
                await onLoginSuccess(session, token).ConfigureAwait(false);

            return response;
        });
    }

    private static BaseResponse Thieu(string command) =>
        RequestRouter.Reply(command, ErrorCode.BadRequest, "Yêu cầu xác thực không hợp lệ.");
}
