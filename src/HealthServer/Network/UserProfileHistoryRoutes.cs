using System.Net;
using System.Text.Json;
using HealthShared;
using Microsoft.Data.SqlClient;

namespace HealthServer.Network;

internal static class UserProfileHistoryRoutes
{
    private static readonly HashSet<string> ValidGenders = new(StringComparer.Ordinal)
    {
        "Nam", "Nu", "Khac"
    };

    public static void Register(RequestRouter router, UserRepository repository)
    {
        // Quản lý Hồ sơ sức khỏe cá nhân (BMI, dị ứng, bệnh nền, liên hệ khẩn cấp cho thẻ QR 115) và Lịch sử tra cứu.
        router.Register(UserCommands.GetProfile, (s, r, t) => GetProfileAsync(s, r, repository));
        router.Register(UserCommands.Profile, (s, r, t) => GetProfileAsync(s, r, repository));
        router.Register(UserCommands.UpdateProfile, (s, r, t) => UpdateProfileAsync(s, r, repository));
        router.Register(UserCommands.GetHistory, (s, r, t) => GetHistoryAsync(s, r, repository));
        router.Register(UserCommands.AddHistory, (s, r, t) => AddHistoryAsync(s, r, repository));
        router.Register(UserCommands.ClearHistory, (s, r, t) => ClearHistoryAsync(s, r, repository));
    }

    private static async Task<BaseResponse> GetProfileAsync(
        ClientSession session, BaseRequest request, UserRepository repository)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        var profile = await repository.GetFullProfileAsync(userId);
        if (profile is null)
            return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy hồ sơ người dùng.");

        var (nhomMau, thuocDangDung, _, lienHeKhanCap, _) = RealtimePushRepository.ParseEmergencyGhiChu(profile.GhiChu);
        var payload = new UserProfilePayload(
            profile.UserId,
            profile.TenDangNhap,
            profile.HoTen,
            profile.Email,
            profile.NgaySinh,
            profile.GioiTinh,
            profile.ChieuCaoCm,
            profile.CanNangKg,
            profile.DiUng,
            profile.BenhNen,
            profile.GhiChu,
            null,
            nhomMau,
            thuocDangDung,
            lienHeKhanCap);

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Lấy thông tin hồ sơ thành công.",
            JsonSerializer.Serialize(payload));
    }

    private static async Task<BaseResponse> UpdateProfileAsync(
        ClientSession session, BaseRequest request, UserRepository repository)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu dữ liệu cập nhật hồ sơ.");

        var data = ProtocolHelper.DeserializeData<UpdateProfilePayload>(request.Payload);
        if (data is null)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Dữ liệu hồ sơ không hợp lệ.");

        string fullName = data.HoTen?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 100)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Họ tên phải từ 1 đến 100 ký tự.");

        string? email = string.IsNullOrWhiteSpace(data.Email) ? null : data.Email.Trim();
        if (email is not null && email.Length > 254)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Email tối đa 254 ký tự.");

        string? gender = string.IsNullOrWhiteSpace(data.GioiTinh) ? null : data.GioiTinh.Trim();
        if (gender is not null && !ValidGenders.Contains(gender))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Giới tính chỉ nhận: Nam, Nu, Khac.");

        if (data.ChieuCaoCm is <= 0 or > 300)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Chiều cao phải lớn hơn 0 và tối đa 300 cm.");

        if (data.CanNangKg is <= 0 or > 700)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Cân nặng phải lớn hơn 0 và tối đa 700 kg.");

        try
        {
            string? mergedGhiChu = BuildMergedProfileNotes(data);
            bool updated = await repository.UpsertFullProfileAsync(
                userId,
                fullName,
                email,
                data.NgaySinh,
                gender,
                data.ChieuCaoCm,
                data.CanNangKg,
                TrimOrNull(data.DiUng, 2000),
                TrimOrNull(data.BenhNen, 2000),
                TrimOrNull(mergedGhiChu, 2000));

            if (!updated)
                return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy tài khoản để cập nhật.");

            var latestProfile = await repository.GetFullProfileAsync(userId);
            if (latestProfile is null)
                return RequestRouter.Reply(request.Command, ErrorCode.Success, "Cập nhật hồ sơ thành công.", string.Empty);

            var (nhomMau, thuocDangDung, _, lienHeKhanCap, _) = RealtimePushRepository.ParseEmergencyGhiChu(latestProfile.GhiChu);
            var latestPayload = new UserProfilePayload(
                latestProfile.UserId,
                latestProfile.TenDangNhap,
                latestProfile.HoTen,
                latestProfile.Email,
                latestProfile.NgaySinh,
                latestProfile.GioiTinh,
                latestProfile.ChieuCaoCm,
                latestProfile.CanNangKg,
                latestProfile.DiUng,
                latestProfile.BenhNen,
                latestProfile.GhiChu,
                null,
                nhomMau ?? TrimOrNull(data.NhomMau, 20),
                thuocDangDung ?? TrimOrNull(data.ThuocDangDung, 500),
                lienHeKhanCap ?? TrimOrNull(data.LienHeKhanCap, 500));

            return RequestRouter.Reply(
                request.Command,
                ErrorCode.Success,
                "Cập nhật hồ sơ thành công.",
                JsonSerializer.Serialize(latestPayload));
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return RequestRouter.Reply(request.Command, ErrorCode.Conflict, "Email này đã được sử dụng bởi tài khoản khác.");
        }
    }

    private static async Task<BaseResponse> GetHistoryAsync(
        ClientSession session, BaseRequest request, UserRepository repository)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        int limit = 50;
        if (!string.IsNullOrWhiteSpace(request.Payload))
        {
            var query = ProtocolHelper.DeserializeData<GetHistoryPayload>(request.Payload);
            if (query?.Limit is int requestedLimit)
                limit = requestedLimit;
        }

        var history = await repository.GetSearchHistoryAsync(userId, limit);
        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Lấy lịch sử tra cứu thành công.",
            JsonSerializer.Serialize(history));
    }

    private static async Task<BaseResponse> AddHistoryAsync(
        ClientSession session, BaseRequest request, UserRepository repository)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu dữ liệu lịch sử tra cứu.");

        var item = ProtocolHelper.DeserializeData<AddHistoryPayload>(request.Payload);
        string keyword = item?.TuKhoa?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(keyword))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Từ khóa tra cứu không được để trống.");

        if (keyword.Length > 500)
            keyword = keyword[..500];

        string? clientIp = (session.DiaChiClient as IPEndPoint)?.Address.ToString();
        long newId = await repository.AddSearchHistoryAsync(
            userId, keyword, item?.DiseaseId, item?.SoKetQua ?? 0, clientIp);

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Đã lưu lịch sử tra cứu.",
            JsonSerializer.Serialize(new { SearchHistoryId = newId }));
    }

    private static async Task<BaseResponse> ClearHistoryAsync(
        ClientSession session, BaseRequest request, UserRepository repository)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        int deletedCount = await repository.ClearSearchHistoryAsync(userId);
        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            $"Đã xóa {deletedCount} mục lịch sử tra cứu.");
    }

    private static string? BuildMergedProfileNotes(UpdateProfilePayload data)
    {
        var lines = new List<string>();
        bool hasNhomMau = false;
        bool hasThuoc = false;
        bool hasLienHe = false;

        if (!string.IsNullOrWhiteSpace(data.GhiChu))
        {
            foreach (string rawLine in data.GhiChu.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = rawLine.Trim();
                if (string.IsNullOrEmpty(line)) continue;
                if (line.StartsWith("Nhóm máu:", StringComparison.OrdinalIgnoreCase)) hasNhomMau = true;
                if (line.StartsWith("Thuốc đang dùng:", StringComparison.OrdinalIgnoreCase)) hasThuoc = true;
                if (line.StartsWith("Liên hệ khẩn cấp:", StringComparison.OrdinalIgnoreCase)) hasLienHe = true;
                lines.Add(line);
            }
        }

        if (!hasNhomMau && !string.IsNullOrWhiteSpace(data.NhomMau))
            lines.Add($"Nhóm máu: {data.NhomMau.Trim()}");
        if (!hasThuoc && !string.IsNullOrWhiteSpace(data.ThuocDangDung))
            lines.Add($"Thuốc đang dùng: {data.ThuocDangDung.Trim()}");
        if (!hasLienHe && !string.IsNullOrWhiteSpace(data.LienHeKhanCap))
            lines.Add($"Liên hệ khẩn cấp: {data.LienHeKhanCap.Trim()}");

        return lines.Count == 0 ? null : string.Join("\n", lines);
    }

    private static BaseResponse ChuaDangNhap(string command) =>
        RequestRouter.Reply(command, ErrorCode.Unauthorized, "Bạn cần đăng nhập để thực hiện chức năng này.");

    private static string? TrimOrNull(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        string trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}