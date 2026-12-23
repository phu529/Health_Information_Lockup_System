using HealthServer.Data;
using HealthShared;
using HealthShared.Validation;

namespace HealthServer.Network;

internal static class BaiVietRoutes
{
    public const string ListCommand = "HEALTH_CORNER_LIST";
    public const string UpsertCommand = "HEALTH_CORNER_UPSERT";
    public const string DeleteCommand = "HEALTH_CORNER_DELETE";
    public const string PushCommand = "HEALTH_CORNER_PUSH";

    private sealed record UpsertArticleRequest(
        long ArticleId,
        string? Title,
        string? Category,
        string? Summary,
        string? Content,
        string? Source,
        string? ImagePath,
        string? AuthorName,
        string? AuthorRole,
        DateTime? PublishedAt,
        DateTime? ScheduledAt,
        int Status,
        List<string>? ImagePaths,
        string? AuthorUsername,
        string? ImageSource,
        string? ImageFileName = null,
        string? ImageBase64 = null);

    private sealed record DeleteArticleRequest(
        long ArticleId,
        string? Title = null);

    private sealed record ArticleWireDto(
        long ArticleId,
        string Title,
        string Category,
        string Summary,
        string Content,
        string Source,
        string? ImagePath,
        byte[]? ImageBytes,
        string AuthorName,
        string AuthorRole,
        DateTime? PublishedAt,
        DateTime? ScheduledAt,
        int Status,
        IReadOnlyList<string>? ImagePaths,
        IReadOnlyList<byte[]>? ImageBytesList,
        string AuthorUsername,
        string? ImageSource);

    // Luồng Góc sức khỏe: lấy danh sách bài viết sức khỏe, thêm/sửa và xóa bài viết (kiểm quyền, quota và hẹn giờ đăng).
    public static void Register(
        RequestRouter router,
        BaiVietRepository repository,
        DatabaseHelper dbHelper,
        TcpServer tcpServer)
    {
        router.Register(ListCommand, (session, req, ct) => ListAsync(session, req, repository, ct));
        router.Register(UpsertCommand, (session, req, ct) => UpsertAsync(session, req, repository, dbHelper, tcpServer, ct));
        router.Register(DeleteCommand, (session, req, ct) => DeleteAsync(session, req, repository, dbHelper, tcpServer, ct));
    }

    private static async Task<BaseResponse> ListAsync(
        ClientSession session,
        BaseRequest request,
        BaiVietRepository repository,
        CancellationToken ct)
    {
        bool includeScheduled = session.UserId.HasValue && UserRoles.CanManageContent(session.Role);
        var (articles, deletedIds) = await repository
            .LayDanhSachHienThiAsync(includeScheduled, session.UserId, maxCount: 30, ct)
            .ConfigureAwait(false);

        var mapped = articles.Select(b => MapToWire(b)).ToList();
        string payload = ProtocolHelper.SerializeData(new { Articles = mapped, DeletedIds = deletedIds });

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Tải danh sách bài viết Góc sức khỏe thành công.",
            payload);
    }

    private static async Task<BaseResponse> UpsertAsync(
        ClientSession session,
        BaseRequest request,
        BaiVietRepository repository,
        DatabaseHelper dbHelper,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu dữ liệu bài viết Góc sức khỏe.");

        UpsertArticleRequest? dto = null;
        try
        {
            dto = ProtocolHelper.DeserializeData<UpsertArticleRequest>(request.Payload);
        }
        catch
        {
        }

        if (dto is null)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Dữ liệu bài viết không hợp lệ.");

        bool isUpdate = dto.ArticleId > 0;
        (int auditUid, string auditAction, string auditDetail)? pendingAudit = null;

        bool canMutate = BaiVietGuard.CanMutateArticle(
            session.UserId ?? 0,
            session.Role,
            isUpdate ? "UPDATE_ARTICLE" : "CREATE_ARTICLE",
            (uid, action, detail) => pendingAudit = (uid, action, detail),
            out int guardCode,
            out string guardMsg);

        if (!canMutate)
        {
            if (pendingAudit is { } audit)
            {
                await dbHelper.WriteAuditLogAsync(
                    audit.auditUid,
                    audit.auditAction,
                    "BaiViet",
                    dto.ArticleId > 0 ? dto.ArticleId.ToString() : null,
                    audit.auditDetail,
                    session.DiaChiClient?.ToString(),
                    success: false,
                    ct).ConfigureAwait(false);
            }

            return RequestRouter.Reply(
                request.Command,
                guardCode == BaiVietGuard.StatusCodeUnauthorized ? ErrorCode.Unauthorized : ErrorCode.Forbidden,
                guardMsg);
        }

        int actorId = session.UserId!.Value;

        if (!BaiVietValidator.ValidateArticleContent(
            dto.Title,
            dto.Summary,
            dto.Content,
            dto.Source,
            out _,
            out string validationMsg))
        {
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, validationMsg);
        }

        // Giới hạn tần suất đăng/sửa bài viết theo tài khoản, kiểm tra nội dung và lịch hẹn giờ đăng bài tự động.
        if (!BaiVietValidator.TryConsumeSaveQuota(actorId, out _, out string quotaMsg))
        {
            return RequestRouter.Reply(request.Command, ErrorCode.TooManyRequests, quotaMsg);
        }

        if (!string.IsNullOrWhiteSpace(dto.ImageBase64))
        {
            byte[] imageBytes;
            try
            {
                imageBytes = Convert.FromBase64String(dto.ImageBase64);
            }
            catch (FormatException)
            {
                return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Dữ liệu ảnh Base64 không hợp lệ.");
            }

            string fileName = string.IsNullOrWhiteSpace(dto.ImageFileName)
                ? (dto.ImagePath ?? "image.jpg")
                : dto.ImageFileName;

            if (!BaiVietValidator.ValidateImage(fileName, imageBytes, out int imgCode, out string imgMsg))
            {
                var errStatus = imgCode == BaiVietValidator.StatusCodePayloadTooLarge
                    ? ErrorCode.PayloadTooLarge
                    : ErrorCode.BadRequest;
                return RequestRouter.Reply(request.Command, errStatus, imgMsg);
            }
        }

        bool isScheduled = dto.Status == 1;
        DateTime? thoiGianDangLocal = isScheduled
            ? NormalizeIncomingToLocal(dto.ScheduledAt ?? DateTime.UtcNow.AddMinutes(5))
            : NormalizeIncomingToLocal(dto.PublishedAt ?? DateTime.UtcNow);

        string? coverPath = !string.IsNullOrWhiteSpace(dto.ImagePath)
            ? dto.ImagePath.Trim()
            : dto.ImagePaths?.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p))?.Trim();
        if (coverPath is { Length: > 500 })
            coverPath = coverPath[..500];

        string category = string.IsNullOrWhiteSpace(dto.Category) ? "Kiến thức y khoa" : dto.Category.Trim();
        if (category.Length > 100) category = category[..100];

        var entity = new BaiVietDto
        {
            BaiVietID = dto.ArticleId > 0 && dto.ArticleId <= int.MaxValue ? (int)dto.ArticleId : 0,
            TieuDe = dto.Title!.Trim(),
            TomTat = string.IsNullOrWhiteSpace(dto.Summary) ? null : dto.Summary.Trim(),
            NoiDung = dto.Content!.Trim(),
            ChuDe = category,
            AnhBiaUrl = coverPath,
            Nguon = dto.Source!.Trim(),
            TacGiaID = actorId,
            TrangThai = isScheduled ? "Chờ đăng" : "Đã đăng",
            ThoiGianDang = thoiGianDangLocal
        };

        int savedId;
        if (entity.BaiVietID > 0)
        {
            int updated = await repository.CapNhatBaiVietAsync(entity, ct).ConfigureAwait(false);
            if (updated == 0)
            {
                savedId = await repository.TaoBaiVietAsync(entity, ct).ConfigureAwait(false);
            }
            else
            {
                savedId = entity.BaiVietID;
            }
        }
        else
        {
            savedId = await repository.TaoBaiVietAsync(entity, ct).ConfigureAwait(false);
        }

        await dbHelper.WriteAuditLogAsync(
            actorId,
            entity.BaiVietID > 0 ? "UPDATE_ARTICLE" : "CREATE_ARTICLE",
            "BaiViet",
            savedId.ToString(),
            $"{entity.TrangThai}: {entity.TieuDe}",
            session.DiaChiClient?.ToString(),
            success: true,
            ct).ConfigureAwait(false);

        var loaded = await repository.LayChiTietAsync(savedId, actorId, ct).ConfigureAwait(false);
        var wire = loaded is not null
            ? MapToWire(loaded, dto.AuthorUsername, dto.AuthorName, dto.AuthorRole)
            : new ArticleWireDto(
                savedId,
                entity.TieuDe,
                category,
                entity.TomTat ?? string.Empty,
                entity.NoiDung,
                entity.Nguon!,
                coverPath,
                null,
                dto.AuthorName ?? "Đội ngũ chuyên môn",
                dto.AuthorRole ?? ResolveDisplayRole(session.Role),
                isScheduled ? null : ToUtc(thoiGianDangLocal),
                isScheduled ? ToUtc(thoiGianDangLocal) : null,
                isScheduled ? 1 : 0,
                coverPath is null ? null : new[] { coverPath },
                null,
                dto.AuthorUsername ?? string.Empty,
                dto.ImageSource);

        try
        {
            var pushFrame = RequestRouter.Reply(
                PushCommand,
                ErrorCode.Success,
                "Cập nhật bài viết Góc sức khỏe.",
                ProtocolHelper.SerializeData(new { Action = "Upsert", Article = wire }),
                requestId: string.Empty);

            await tcpServer
                .DayTinTatCaDaDangNhapAsync(ProtocolHelper.SerializeData(pushFrame), allowDropOldest: true, ct)
                .ConfigureAwait(false);
        }
        catch
        {
        }

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            isScheduled ? "Đã lưu lịch đăng bài viết." : "Đã lưu và đăng bài viết Góc sức khỏe.",
            ProtocolHelper.SerializeData(wire));
    }

    private static async Task<BaseResponse> DeleteAsync(
        ClientSession session,
        BaseRequest request,
        BaiVietRepository repository,
        DatabaseHelper dbHelper,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu mã bài viết cần xóa.");

        DeleteArticleRequest? dto = null;
        try
        {
            dto = ProtocolHelper.DeserializeData<DeleteArticleRequest>(request.Payload);
        }
        catch
        {
        }

        if (dto is null || dto.ArticleId <= 0 || dto.ArticleId > int.MaxValue)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Mã bài viết không hợp lệ.");

        (int auditUid, string auditAction, string auditDetail)? pendingAudit = null;
        bool canMutate = BaiVietGuard.CanMutateArticle(
            session.UserId ?? 0,
            session.Role,
            "DELETE_ARTICLE",
            (uid, action, detail) => pendingAudit = (uid, action, detail),
            out int guardCode,
            out string guardMsg);

        if (!canMutate)
        {
            if (pendingAudit is { } audit)
            {
                await dbHelper.WriteAuditLogAsync(
                    audit.auditUid,
                    audit.auditAction,
                    "BaiViet",
                    dto.ArticleId.ToString(),
                    audit.auditDetail,
                    session.DiaChiClient?.ToString(),
                    success: false,
                    ct).ConfigureAwait(false);
            }

            return RequestRouter.Reply(
                request.Command,
                guardCode == BaiVietGuard.StatusCodeUnauthorized ? ErrorCode.Unauthorized : ErrorCode.Forbidden,
                guardMsg);
        }

        int articleId = (int)dto.ArticleId;
        int affected = await repository.XoaBaiVietAsync(articleId, ct).ConfigureAwait(false);
        if (affected == 0)
            return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy bài viết cần xóa.");

        await dbHelper.WriteAuditLogAsync(
            session.UserId!.Value,
            "DELETE_ARTICLE",
            "BaiViet",
            articleId.ToString(),
            $"Ẩn bài viết Góc sức khỏe #{articleId}: {dto.Title ?? string.Empty}".Trim(),
            session.DiaChiClient?.ToString(),
            success: true,
            ct).ConfigureAwait(false);

        try
        {
            var pushFrame = RequestRouter.Reply(
                PushCommand,
                ErrorCode.Success,
                "Bài viết Góc sức khỏe đã bị gỡ.",
                ProtocolHelper.SerializeData(new { Action = "Delete", ArticleId = dto.ArticleId, Title = dto.Title ?? string.Empty }),
                requestId: string.Empty);

            await tcpServer
                .DayTinTatCaDaDangNhapAsync(ProtocolHelper.SerializeData(pushFrame), allowDropOldest: true, ct)
                .ConfigureAwait(false);
        }
        catch
        {
        }

        return RequestRouter.Reply(request.Command, ErrorCode.Success, "Đã xóa bài viết Góc sức khỏe.");
    }

    private static ArticleWireDto MapToWire(
        BaiVietDto b,
        string? fallbackUsername = null,
        string? fallbackAuthorName = null,
        string? fallbackAuthorRole = null)
    {
        bool isScheduled = string.Equals(b.TrangThai, "Chờ đăng", StringComparison.OrdinalIgnoreCase);
        DateTime? effectiveTime = ToUtc(b.ThoiGianDang ?? b.NgayTao);

        string dbRole = b.AuthorRole ?? string.Empty;
        string displayRole = !string.IsNullOrWhiteSpace(fallbackAuthorRole)
            ? fallbackAuthorRole
            : ResolveDisplayRole(dbRole);

        string displayAuthor = !string.IsNullOrWhiteSpace(fallbackAuthorName)
            ? fallbackAuthorName
            : ResolveDisplayName(b.AuthorName, dbRole);

        return new ArticleWireDto(
            ArticleId: b.BaiVietID,
            Title: b.TieuDe,
            Category: string.IsNullOrWhiteSpace(b.ChuDe) ? "Kiến thức y khoa" : b.ChuDe,
            Summary: b.TomTat ?? string.Empty,
            Content: b.NoiDung,
            Source: b.Nguon ?? string.Empty,
            ImagePath: b.AnhBiaUrl,
            ImageBytes: null,
            AuthorName: displayAuthor,
            AuthorRole: displayRole,
            PublishedAt: isScheduled ? null : effectiveTime,
            ScheduledAt: isScheduled ? effectiveTime : null,
            Status: isScheduled ? 1 : 0,
            ImagePaths: string.IsNullOrWhiteSpace(b.AnhBiaUrl) ? null : new[] { b.AnhBiaUrl },
            ImageBytesList: null,
            AuthorUsername: b.AuthorUsername ?? fallbackUsername ?? string.Empty,
            ImageSource: null);
    }

    private static string ResolveDisplayRole(string? dbRole) =>
        string.Equals(dbRole, "SystemAdmin", StringComparison.OrdinalIgnoreCase)
            ? "Quản trị viên"
            : "Bác sĩ";

    private static string ResolveDisplayName(string? fullName, string? dbRole)
    {
        if (string.Equals(dbRole, "SystemAdmin", StringComparison.OrdinalIgnoreCase))
            return "Ban biên tập Y tế";
        return string.IsNullOrWhiteSpace(fullName) ? "Đội ngũ chuyên môn" : fullName;
    }

    private static DateTime NormalizeIncomingToLocal(DateTime dt) => dt.Kind switch
    {
        DateTimeKind.Local => dt,
        DateTimeKind.Utc => dt.ToLocalTime(),
        _ => DateTime.SpecifyKind(dt, DateTimeKind.Utc).ToLocalTime()
    };

    private static DateTime? ToUtc(DateTime? localFromDb)
    {
        if (!localFromDb.HasValue) return null;
        var dt = localFromDb.Value;
        return dt.Kind switch
        {
            DateTimeKind.Utc => dt,
            DateTimeKind.Local => dt.ToUniversalTime(),
            _ => DateTime.SpecifyKind(dt, DateTimeKind.Local).ToUniversalTime()
        };
    }

    // Kiểm tra định kỳ các bài viết Góc sức khỏe ở trạng thái 'Chờ đăng' đã tới giờ để tự động xuất bản và đẩy realtime.
    public static async Task RunScheduledPublisherLoopAsync(
        BaiVietRepository repository,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        async Task PublishDueAsync()
        {
            try
            {
                var dueList = await repository.LayBaiDenHanAsync(ct).ConfigureAwait(false);
                foreach (var item in dueList)
                {
                    int updated = await repository.DangBaiAsync(item.BaiVietID, ct).ConfigureAwait(false);
                    if (updated <= 0) continue;

                    var loaded = await repository.LayChiTietAsync(item.BaiVietID, null, ct).ConfigureAwait(false);
                    if (loaded is null) continue;

                    var wire = MapToWire(loaded);
                    var pushFrame = RequestRouter.Reply(
                        PushCommand,
                        ErrorCode.Success,
                        "Bài viết Góc sức khỏe hẹn giờ đã được tự động đăng.",
                        ProtocolHelper.SerializeData(new { Action = "Upsert", Article = wire }),
                        requestId: string.Empty);

                    await tcpServer
                        .DayTinTatCaDaDangNhapAsync(ProtocolHelper.SerializeData(pushFrame), allowDropOldest: true, ct)
                        .ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Console.WriteLine($"{TcpServer.Gio()} [GOC SUC KHOE] Lỗi hẹn giờ đăng bài: {ex.GetType().Name}");
            }
        }

        await PublishDueAsync().ConfigureAwait(false);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        try
        {
            while (await timer.WaitForNextTickAsync(ct).ConfigureAwait(false))
            {
                await PublishDueAsync().ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
