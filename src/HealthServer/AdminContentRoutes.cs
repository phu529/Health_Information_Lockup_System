using System.Text.Json;
using HealthServer.Network;
using HealthShared;

namespace HealthServer;

internal static class AdminContentRoutes
{
    public const string GenericCreateCommand = "ADMIN_CRUD_CREATE";
    public const string GenericUpdateCommand = "ADMIN_CRUD_UPDATE";
    public const string GenericDeleteCommand = "ADMIN_CRUD_DELETE";
    public const string CatalogExtrasGetCommand = "CATALOG_EXTRAS_GET";
    public const string CatalogUpdatedPushCommand = "CATALOG_UPDATED_PUSH";

    public static void Register(
        RequestRouter router,
        AdminContentRepository repo,
        TcpServer? tcpServer = null,
        RealtimePushRepository? pushRepository = null)
    {
        string[] entities = ["BENH", "TRIEUCHUNG", "THUOC", "BACSI", "FAQ"];

        foreach (string entity in entities)
        {
            string capturedEntity = entity;

            router.Register($"ADMIN_CRUD_{capturedEntity}_LIST", (session, req, _) =>
                ExecuteWithRbacAsync(req, session, async (_, _) =>
                {
                    var items = await repo.ListAsync(capturedEntity);
                    return Ok(req.Command, "Tải danh sách thành công.", ProtocolHelper.SerializeData(items));
                }));

            router.Register($"ADMIN_CRUD_{capturedEntity}_CREATE", (session, req, _) =>
                ExecuteWithRbacAsync(req, session, async (userId, ip) =>
                {
                    var dto = ProtocolHelper.DeserializeData<AdminCrudPayload>(req.Payload);
                    if (dto is null || string.IsNullOrWhiteSpace(dto.Ten))
                        return Fail(req.Command, ErrorCode.BadRequest, "Tên đối tượng không được để trống.");

                    int newId = await repo.CreateAsync(capturedEntity, dto, userId, ip);
                    await PushCatalogUpdatedAsync(tcpServer).ConfigureAwait(false);
                    return Ok(req.Command, "Thêm mới thành công.", ProtocolHelper.SerializeData(new { Id = newId, RecordId = newId }));
                }));

            router.Register($"ADMIN_CRUD_{capturedEntity}_UPDATE", (session, req, _) =>
                ExecuteWithRbacAsync(req, session, async (userId, ip) =>
                {
                    var dto = ProtocolHelper.DeserializeData<AdminCrudPayload>(req.Payload);
                    if (dto?.Id is null || string.IsNullOrWhiteSpace(dto.Ten))
                        return Fail(req.Command, ErrorCode.BadRequest, "Thiếu ID hoặc tên cần cập nhật.");

                    bool updated = await repo.UpdateAsync(capturedEntity, dto, userId, ip);
                    if (!updated)
                        return Fail(req.Command, ErrorCode.NotFound, "Không tìm thấy bản ghi cần cập nhật.");

                    await PushCatalogUpdatedAsync(tcpServer).ConfigureAwait(false);
                    return Ok(req.Command, "Cập nhật thành công.");
                }));

            router.Register($"ADMIN_CRUD_{capturedEntity}_DELETE", (session, req, _) =>
                ExecuteWithRbacAsync(req, session, async (userId, ip) =>
                {
                    var dto = ProtocolHelper.DeserializeData<AdminCrudPayload>(req.Payload);
                    if (dto?.Id is null or <= 0)
                        return Fail(req.Command, ErrorCode.BadRequest, "ID cần xóa không hợp lệ.");

                    bool deleted = await repo.DeleteAsync(capturedEntity, dto.Id.Value, userId, ip);
                    if (!deleted)
                        return Fail(req.Command, ErrorCode.NotFound, "Không tìm thấy bản ghi cần xóa.");

                    await PushCatalogUpdatedAsync(tcpServer).ConfigureAwait(false);
                    return Ok(req.Command, "Xóa thành công.");
                }));
        }

        // Lệnh tổng hợp cho giao diện Quản trị nội dung Client (Benh, TrieuChung, Thuoc, BacSi, FAQ)
        router.Register(GenericCreateCommand, (session, req, ct) =>
            ExecuteWithRbacAsync(req, session, (userId, ip) =>
                HandleGenericUpsertAsync(req, repo, tcpServer, pushRepository, isCreate: true, userId, ip, ct)));

        router.Register(GenericUpdateCommand, (session, req, ct) =>
            ExecuteWithRbacAsync(req, session, (userId, ip) =>
                HandleGenericUpsertAsync(req, repo, tcpServer, pushRepository, isCreate: false, userId, ip, ct)));

        router.Register(GenericDeleteCommand, (session, req, ct) =>
            ExecuteWithRbacAsync(req, session, (userId, ip) =>
                HandleGenericDeleteAsync(req, repo, tcpServer, userId, ip, ct)));

        // [VANDAP - TRA CUU] Cửa nhận lệnh Tra cứu phía Server (4 lệnh chính):
        //   - CATALOG_GET:     Tải danh mục chuyên khoa/triệu chứng/thuốc làm bộ đệm offline lúc khởi động.
        //   - SEARCH_SYMPTOMS: Tìm kiếm đa điều kiện (bỏ dấu, đồng nghĩa, chấm điểm Đủ/Vừa/Ít, cảnh báo 115).
        //   - GET_DETAIL:      Tải chi tiết 1 bệnh + thuốc liên quan + bác sĩ gợi ý khi người dùng bấm chọn.
        //   - GET_MEDICINE:    Tải chi tiết 1 thuốc tham khảo (hoạt chất, liều dùng, chống chỉ định/dị ứng).
        router.Register(LookupCommands.CatalogGet, async (_, req, ct) =>
        {
            var payload = await repo.GetCatalogAsync(ct).ConfigureAwait(false);
            return Ok(req.Command, "Lấy danh mục tra cứu thành công.", ProtocolHelper.SerializeData(payload));
        });

        router.Register(CatalogExtrasGetCommand, async (_, req, ct) =>
        {
            string section = "DoctorsAndFaqs";
            if (!string.IsNullOrWhiteSpace(req.Payload))
            {
                try
                {
                    using var doc = JsonDocument.Parse(req.Payload);
                    if (doc.RootElement.TryGetProperty("Section", out var pSec) && pSec.ValueKind == JsonValueKind.String)
                        section = pSec.GetString() ?? section;
                }
                catch
                {
                }
            }

            string payload = await repo.GetCatalogExtrasJsonAsync(section, ct).ConfigureAwait(false);
            return Ok(req.Command, "Lấy dữ liệu mở rộng thành công.", payload);
        });

        // [VANDAP - TRA CUU] Cửa nhận lệnh SEARCH_SYMPTOMS -> gọi AdminContentRepository.SearchSymptomsAsync
        router.Register(LookupCommands.SearchSymptoms, async (_, req, ct) =>
        {
            SearchRequestPayload? query = null;
            if (!string.IsNullOrWhiteSpace(req.Payload))
            {
                try { query = ProtocolHelper.DeserializeData<SearchRequestPayload>(req.Payload); } catch { }
            }
            query ??= new SearchRequestPayload(null);

            var result = await repo.SearchSymptomsAsync(query, ct).ConfigureAwait(false);
            return Ok(req.Command, "Tra cứu từ máy chủ thành công.", ProtocolHelper.SerializeData(result));
        });

        // [VANDAP - TRA CUU] Cửa nhận lệnh GET_DETAIL -> gọi AdminContentRepository.GetDiseaseDetailAsync
        router.Register(LookupCommands.GetDetail, async (_, req, ct) =>
        {
            GetDetailRequestPayload? dto = null;
            if (!string.IsNullOrWhiteSpace(req.Payload))
            {
                try { dto = ProtocolHelper.DeserializeData<GetDetailRequestPayload>(req.Payload); } catch { }
            }
            if (dto is null || dto.DiseaseId <= 0)
                return Fail(req.Command, ErrorCode.BadRequest, "DiseaseId không hợp lệ.");

            var detail = await repo.GetDiseaseDetailAsync(dto.DiseaseId, ct).ConfigureAwait(false);
            return detail is null
                ? Fail(req.Command, ErrorCode.NotFound, "Không tìm thấy thông tin bệnh.")
                : Ok(req.Command, "Lấy chi tiết bệnh thành công.", ProtocolHelper.SerializeData(detail));
        });

        router.Register(LookupCommands.GetMedicine, async (_, req, ct) =>
        {
            GetMedicineRequestPayload? dto = null;
            if (!string.IsNullOrWhiteSpace(req.Payload))
            {
                try { dto = ProtocolHelper.DeserializeData<GetMedicineRequestPayload>(req.Payload); } catch { }
            }
            if (dto is null || dto.MedicineId <= 0)
                return Fail(req.Command, ErrorCode.BadRequest, "MedicineId không hợp lệ.");

            var med = await repo.GetMedicineDetailAsync(dto.MedicineId, ct).ConfigureAwait(false);
            return med is null
                ? Fail(req.Command, ErrorCode.NotFound, "Không tìm thấy thông tin thuốc.")
                : Ok(req.Command, "Lấy thông tin thuốc thành công.", ProtocolHelper.SerializeData(med));
        });
    }

    private static async Task<BaseResponse> HandleGenericUpsertAsync(
        BaseRequest req,
        AdminContentRepository repo,
        TcpServer? tcpServer,
        RealtimePushRepository? pushRepository,
        bool isCreate,
        int userId,
        string? ip,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Payload))
            return Fail(req.Command, ErrorCode.BadRequest, "Thiếu dữ liệu quản trị nội dung.");

        try
        {
            using var doc = JsonDocument.Parse(req.Payload);
            var root = doc.RootElement;
            string? rawType = root.TryGetProperty("DoiTuong", out var pDt) ? pDt.GetString() : null;
            string? entityType = AdminContentRepository.NormalizeEntityType(rawType);
            if (entityType is null)
                return Fail(req.Command, ErrorCode.BadRequest, "Loại đối tượng quản trị không hợp lệ.");

            if (!root.TryGetProperty("DuLieu", out var duLieu) || duLieu.ValueKind != JsonValueKind.Object)
                return Fail(req.Command, ErrorCode.BadRequest, "Thiếu dữ liệu đối tượng cần lưu.");

            bool phatThongBao = root.TryGetProperty("PhatThongBao", out var pTb) && pTb.ValueKind == JsonValueKind.True;

            var (ok, status, msg, recordId, itemTitle) = await repo
                .UpsertFromClientJsonAsync(entityType, duLieu, isCreate, userId, ip, ct)
                .ConfigureAwait(false);

            if (!ok)
                return Fail(req.Command, status, msg);

            await PushCatalogUpdatedAsync(tcpServer, ct).ConfigureAwait(false);

            if (phatThongBao && pushRepository is not null && tcpServer is not null && !string.IsNullOrWhiteSpace(itemTitle))
            {
                var broadcast = await pushRepository.SaveBroadcastAsync(
                    userId,
                    new BroadcastSendPayload(
                        "DichBenh",
                        $"Cập nhật danh mục y khoa: {itemTitle}",
                        $"Quản trị nội dung vừa {(isCreate ? "bổ sung" : "cập nhật")} mục \"{itemTitle}\" trên hệ thống.",
                        false),
                    ct).ConfigureAwait(false);

                var pushFrame = RequestRouter.Reply(
                    LookupCommands.Broadcast,
                    ErrorCode.Success,
                    broadcast.TieuDe,
                    ProtocolHelper.SerializeData(broadcast),
                    requestId: string.Empty);

                string pushJson = ProtocolHelper.SerializeData(pushFrame);
                foreach (int uid in tcpServer.LayDanhSachUserDangOnline())
                {
                    if (await tcpServer.DayTinChoUserAsync(uid, pushJson, allowDropOldest: true, ct).ConfigureAwait(false) > 0)
                        await pushRepository.MarkBroadcastDeliveredAsync(broadcast.ThongBaoId, uid, ct).ConfigureAwait(false);
                }
            }

            return Ok(req.Command, msg, ProtocolHelper.SerializeData(new { Id = recordId, RecordId = recordId }));
        }
        catch (JsonException)
        {
            return Fail(req.Command, ErrorCode.BadRequest, "Dữ liệu JSON không hợp lệ.");
        }
    }

    private static async Task<BaseResponse> HandleGenericDeleteAsync(
        BaseRequest req,
        AdminContentRepository repo,
        TcpServer? tcpServer,
        int userId,
        string? ip,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Payload))
            return Fail(req.Command, ErrorCode.BadRequest, "Thiếu thông tin xóa nội dung.");

        try
        {
            using var doc = JsonDocument.Parse(req.Payload);
            var root = doc.RootElement;
            string? rawType = root.TryGetProperty("DoiTuong", out var pDt) ? pDt.GetString() : null;
            string? entityType = AdminContentRepository.NormalizeEntityType(rawType);
            if (entityType is null)
                return Fail(req.Command, ErrorCode.BadRequest, "Loại đối tượng quản trị không hợp lệ.");

            if (!root.TryGetProperty("DuLieu", out var duLieu) || duLieu.ValueKind != JsonValueKind.Object)
                return Fail(req.Command, ErrorCode.BadRequest, "Thiếu ID bản ghi cần xóa.");

            int id = duLieu.TryGetProperty("Id", out var pId) && pId.TryGetInt32(out int parsed) ? parsed : 0;
            if (id <= 0)
                return Fail(req.Command, ErrorCode.BadRequest, "ID bản ghi cần xóa không hợp lệ.");

            string? lyDo = duLieu.TryGetProperty("LyDo", out var pLd) && pLd.ValueKind == JsonValueKind.String
                ? pLd.GetString()
                : null;

            bool deleted = await repo.DeleteWithReasonAsync(entityType, id, lyDo, userId, ip).ConfigureAwait(false);
            if (!deleted)
                return Fail(req.Command, ErrorCode.NotFound, "Không tìm thấy bản ghi cần gỡ khỏi danh mục.");

            await PushCatalogUpdatedAsync(tcpServer, ct).ConfigureAwait(false);
            return Ok(req.Command, "Đã gỡ mục khỏi danh mục y khoa trên máy chủ.");
        }
        catch (JsonException)
        {
            return Fail(req.Command, ErrorCode.BadRequest, "Dữ liệu JSON không hợp lệ.");
        }
    }

    private static async Task PushCatalogUpdatedAsync(TcpServer? tcpServer, CancellationToken ct = default)
    {
        if (tcpServer is null) return;
        var pushFrame = RequestRouter.Reply(
            CatalogUpdatedPushCommand,
            ErrorCode.Success,
            "Danh mục y khoa vừa được cập nhật.",
            "{}",
            requestId: string.Empty);

        await tcpServer
            .DayTinTatCaDaDangNhapAsync(ProtocolHelper.SerializeData(pushFrame), allowDropOldest: true, ct)
            .ConfigureAwait(false);
    }

    private static async Task<BaseResponse> ExecuteWithRbacAsync(
        BaseRequest req,
        ClientSession? session,
        Func<int, string?, Task<BaseResponse>> action)
    {
        if (session?.UserId is not int userId)
            return Fail(req.Command, ErrorCode.Unauthorized, "Vui lòng đăng nhập trước khi thực hiện.");

        if (!UserRoles.CanManageContent(session.Role))
            return Fail(req.Command, ErrorCode.Forbidden, "FORBIDDEN: Bạn không có quyền quản trị nội dung.");

        string? clientIp = session.DiaChiClient?.ToString();
        return await action(userId, clientIp);
    }

    private static BaseResponse Ok(string cmd, string msg, string payload = "") => new()
    {
        Command = cmd,
        Status = ErrorCode.Success,
        Message = msg,
        Payload = payload
    };

    private static BaseResponse Fail(string cmd, ErrorCode status, string msg) => new()
    {
        Command = cmd,
        Status = status,
        Message = msg,
        Payload = string.Empty
    };
}
