using HealthServer.Network;
using HealthShared;

namespace HealthServer;

internal static class AdminContentRoutes
{
    // Hàm đăng ký toàn bộ các lệnh ADMIN_CRUD_* vào RequestRouter lúc Server khởi động
    public static void Register(RequestRouter router, AdminContentRepository repo)
    {
        // Mảng khai báo 5 loại thực thể y tế được phép quản trị
        string[] entities = ["BENH", "TRIEUCHUNG", "THUOC", "BACSI", "FAQ"];

        // Duyệt qua từng loại thực thể để tự động đăng ký đủ 4 lệnh CRUD
        foreach (string entity in entities)
        {
            string capturedEntity = entity;

            // Đăng ký lệnh XEM DANH SÁCH (ví dụ: ADMIN_CRUD_BENH_LIST)
            router.Register($"ADMIN_CRUD_{capturedEntity}_LIST", (session, req, _) =>

                // Bọc qua lớp kiểm tra đăng nhập và phân quyền trước khi thực thi
                ExecuteWithRbacAsync(req, session, async (_, _) =>
                {
                    // Gọi Repository lấy toàn bộ danh sách bản ghi của thực thể tương ứng từ SQL Server
                    var items = await repo.ListAsync(capturedEntity);

                    // Chuyển danh sách thành chuỗi JSON và trả về phản hồi thành công (Success)
                    return Ok(req.Command, "Tải danh sách thành công.", ProtocolHelper.SerializeData(items));
                }));

            //Đăng ký lệnh THÊM MỚI
            router.Register($"ADMIN_CRUD_{capturedEntity}_CREATE", (session, req, _) =>
                ExecuteWithRbacAsync(req, session, async (userId, ip) =>
                {
                    var dto = ProtocolHelper.DeserializeData<AdminCrudPayload>(req.Payload);
                    if (dto is null || string.IsNullOrWhiteSpace(dto.Ten))
                        return Fail(req.Command, ErrorCode.BadRequest, "Tên đối tượng không được để trống.");

                    int newId = await repo.CreateAsync(capturedEntity, dto, userId, ip);
                    return Ok(req.Command, "Thêm mới thành công.", ProtocolHelper.SerializeData(new { Id = newId }));
                }));

            //Đăng ký lệnh CẬP NHẬT
            router.Register($"ADMIN_CRUD_{capturedEntity}_UPDATE", (session, req, _) =>
                ExecuteWithRbacAsync(req, session, async (userId, ip) =>
                {
                    var dto = ProtocolHelper.DeserializeData<AdminCrudPayload>(req.Payload);
                    if (dto?.Id is null || string.IsNullOrWhiteSpace(dto.Ten))
                        return Fail(req.Command, ErrorCode.BadRequest, "Thiếu ID hoặc tên cần cập nhật.");

                    bool updated = await repo.UpdateAsync(capturedEntity, dto, userId, ip);
                    return updated
                        ? Ok(req.Command, "Cập nhật thành công.")
                        : Fail(req.Command, ErrorCode.NotFound, "Không tìm thấy bản ghi cần cập nhật.");
                }));

            //Đăng ký lệnh XÓA
            router.Register($"ADMIN_CRUD_{capturedEntity}_DELETE", (session, req, _) =>
                ExecuteWithRbacAsync(req, session, async (userId, ip) =>
                {
                    var dto = ProtocolHelper.DeserializeData<AdminCrudPayload>(req.Payload);
                    if (dto?.Id is null or <= 0)
                        return Fail(req.Command, ErrorCode.BadRequest, "ID cần xóa không hợp lệ.");

                    bool deleted = await repo.DeleteAsync(capturedEntity, dto.Id.Value, userId, ip);
                    return deleted
                        ? Ok(req.Command, "Xóa thành công.")
                        : Fail(req.Command, ErrorCode.NotFound, "Không tìm thấy bản ghi cần xóa.");
                }));
        }
    }

    // Hàm dùng chung kiểm tra xác thực và phân quyền RBAC trước khi chạy bất kỳ lệnh Admin nào
    private static async Task<BaseResponse> ExecuteWithRbacAsync(
        BaseRequest req,
        ClientSession? session,
        Func<int, string?, Task<BaseResponse>> action)
    {
        // Kiểm tra phiên kết nối đã đăng nhập chưa
        if (session?.UserId is not int userId)
            return Fail(req.Command, ErrorCode.Unauthorized, "Vui lòng đăng nhập trước khi thực hiện.");

        // Kiểm tra vai trò (Role): chỉ ContentAdmin hoặc SystemAdmin mới được phép; User thường bị chặn với mã Forbidden
        if (!UserRoles.CanManageContent(session.Role))
            return Fail(req.Command, ErrorCode.Forbidden, "FORBIDDEN: Bạn không có quyền quản trị nội dung.");

        // Lấy địa chỉ IP của Client để truyền vào hàm ghi nhật ký Audit Log
        string? clientIp = session.DiaChiClient?.ToString();
        return await action(userId, clientIp);
    }

    // Hàm tiện ích tạo nhanh gói tin phản hồi thành công
    private static BaseResponse Ok(string cmd, string msg, string payload = "") => new()
    {
        Command = cmd,
        Status = ErrorCode.Success,
        Message = msg,
        Payload = payload
    };

    // Hàm tiện ích tạo nhanh gói tin phản hồi lỗi
    private static BaseResponse Fail(string cmd, ErrorCode status, string msg) => new()
    {
        Command = cmd,
        Status = status,
        Message = msg,
        Payload = string.Empty
    };
}