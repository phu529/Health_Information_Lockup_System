using System.Data;
using HealthShared;
using Microsoft.Data.SqlClient;

namespace HealthServer;

internal sealed class AdminContentRepository
{
    // Biến lưu đối tượng hỗ trợ tạo kết nối tới SQL Server
    private readonly DatabaseHelper _database;

    public AdminContentRepository(DatabaseHelper database)
    {
        // Gán đối tượng DatabaseHelper vào biến nội bộ
        _database = database;
    }

    // Hàm lấy danh sách toàn bộ bản ghi của một trong 5 loại nội dung (BENH, TRIEUCHUNG, THUOC, BACSI, FAQ)
    public async Task<List<AdminEntityDto>> ListAsync(string entityType)
    {
        string sql = entityType switch
        {
            "BENH" => "SELECT DiseaseID, TenBenh, MoTa, DieuTriThamKhao FROM dbo.Diseases ORDER BY DiseaseID DESC;",
            "TRIEUCHUNG" => "SELECT SymptomID, TenTrieuChung, MoTa, MucDoPhoBien FROM dbo.Symptoms ORDER BY SymptomID DESC;",
            "THUOC" => "SELECT MedicineID, TenThuoc, CongDung, LieuDungThamKhao FROM dbo.Medicines ORDER BY MedicineID DESC;",
            "BACSI" => "SELECT DoctorID, HoTen, ChuyenKhoa, DonViCongTac FROM dbo.Doctors ORDER BY DoctorID DESC;",
            "FAQ" => "SELECT FaqID, CauHoi, CauTraLoi, DanhMuc FROM dbo.Faqs ORDER BY FaqID DESC;",
            _ => throw new ArgumentException("Đối tượng quản trị không hợp lệ.")
        };

        // Khởi tạo danh sách kết quả trả về
        var list = new List<AdminEntityDto>();
        await using var conn = _database.CreateConnection();    // Tạo kết nối SQL mới
        using var cmd = conn.CreateCommand();                   // Tạo đối tượng thực thi lệnh SQL
        cmd.CommandText = sql;         // Gán câu lệnh SELECT đã chọn ở trên

        // Mở kết nối bất đồng bộ tới SQL Server
        await conn.OpenAsync();

        // Thực thi truy vấn và mở con trỏ đọc từng dòng dữ liệu trả về
        await using var reader = await cmd.ExecuteReaderAsync();

        // Vòng lặp đọc tuần tự từng dòng kết quả
        while (await reader.ReadAsync())
        {
            list.Add(new AdminEntityDto(
                reader.GetInt32(0),     // Cột 0: Khóa chính (ID)
                reader.GetString(1),    // Cột 1: Tên / Tiêu đề / Câu hỏi
                reader.IsDBNull(2) ? null : reader.GetString(2),    // Cột 2: Mô tả / Công dụng / Chuyên khoa / Câu trả lời
                reader.IsDBNull(3) ? null : reader.GetString(3)));  // Cột 3: Thông tin bổ sung
        }
        // Trả danh sách kết quả về cho Handler
        return list;
    }

    // Hàm thêm mới một bản ghi vào bảng tương ứng, ghi Audit Log và trả về ID vừa tạo
    public async Task<int> CreateAsync(string entityType, AdminCrudPayload item, int actorUserId, string? clientIp)
    {
        // Chọn tên bảng (để ghi log) và câu lệnh INSERT kèm OUTPUT INSERTED.<ID> để lấy ngay ID tự tăng vừa sinh ra
        (string tableName, string sql) = entityType switch
        {
            "BENH" => ("Diseases", """
                INSERT INTO dbo.Diseases (TenBenh, MoTa, DieuTriThamKhao)
                OUTPUT INSERTED.DiseaseID
                VALUES (@Ten, @MoTa, @BoSung);
                """),
            "TRIEUCHUNG" => ("Symptoms", """
                INSERT INTO dbo.Symptoms (TenTrieuChung, MoTa, MucDoPhoBien)
                OUTPUT INSERTED.SymptomID
                VALUES (@Ten, @MoTa, @BoSung);
                """),
            "THUOC" => ("Medicines", """
                INSERT INTO dbo.Medicines (TenThuoc, CongDung, LieuDungThamKhao)
                OUTPUT INSERTED.MedicineID
                VALUES (@Ten, @MoTa, @BoSung);
                """),
            "BACSI" => ("Doctors", """
                INSERT INTO dbo.Doctors (HoTen, ChuyenKhoa, DonViCongTac)
                OUTPUT INSERTED.DoctorID
                VALUES (@Ten, @MoTa, @BoSung);
                """),
            "FAQ" => ("Faqs", """
                INSERT INTO dbo.Faqs (CauHoi, CauTraLoi, DanhMuc)
                OUTPUT INSERTED.FaqID
                VALUES (@Ten, @MoTa, @BoSung);
                """),
            _ => throw new ArgumentException("Đối tượng quản trị không hợp lệ.")
        };

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync();
        // Bắt đầu một Transaction để đảm bảo: Thêm dữ liệu + Ghi AuditLog phải cùng thành công hoặc cùng hủy
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

        try
        {
            int newId;
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = sql;
                cmd.Parameters.Add("@Ten", SqlDbType.NVarChar, 250).Value = item.Ten.Trim();
                cmd.Parameters.Add("@MoTa", SqlDbType.NVarChar, -1).Value = (object?)item.MoTa?.Trim() ?? DBNull.Value;
                cmd.Parameters.Add("@BoSung", SqlDbType.NVarChar, -1).Value = (object?)item.ThongTinBoSung?.Trim() ?? DBNull.Value;
                newId = (int)(await cmd.ExecuteScalarAsync() ?? 0);
            }

            await WriteAuditLogAsync(conn, tx, actorUserId, $"ADMIN_CREATE_{entityType}", tableName, newId.ToString(),
                $"Thêm mới {entityType}: {item.Ten.Trim()}", clientIp);

            await tx.CommitAsync();
            return newId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // Hàm cập nhật thông tin bản ghi theo ID, trả về true nếu sửa thành công 1 dòng
    public async Task<bool> UpdateAsync(string entityType, AdminCrudPayload item, int actorUserId, string? clientIp)
    {
        if (item.Id is null or <= 0) return false;

        // Chọn tên bảng và câu lệnh UPDATE tương ứng với từng loại đối tượng
        (string tableName, string sql) = entityType switch
        {
            "BENH" => ("Diseases", "UPDATE dbo.Diseases SET TenBenh = @Ten, MoTa = @MoTa, DieuTriThamKhao = @BoSung WHERE DiseaseID = @Id;"),
            "TRIEUCHUNG" => ("Symptoms", "UPDATE dbo.Symptoms SET TenTrieuChung = @Ten, MoTa = @MoTa, MucDoPhoBien = @BoSung WHERE SymptomID = @Id;"),
            "THUOC" => ("Medicines", "UPDATE dbo.Medicines SET TenThuoc = @Ten, CongDung = @MoTa, LieuDungThamKhao = @BoSung WHERE MedicineID = @Id;"),
            "BACSI" => ("Doctors", "UPDATE dbo.Doctors SET HoTen = @Ten, ChuyenKhoa = @MoTa, DonViCongTac = @BoSung WHERE DoctorID = @Id;"),
            "FAQ" => ("Faqs", "UPDATE dbo.Faqs SET CauHoi = @Ten, CauTraLoi = @MoTa, DanhMuc = @BoSung WHERE FaqID = @Id;"),
            _ => throw new ArgumentException("Đối tượng quản trị không hợp lệ.")
        };

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync();
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

        try
        {
            int rows;   // Biến đếm số dòng bị tác động bởi lệnh UPDATE
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = sql;
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id.Value;
                cmd.Parameters.Add("@Ten", SqlDbType.NVarChar, 250).Value = item.Ten.Trim();
                cmd.Parameters.Add("@MoTa", SqlDbType.NVarChar, -1).Value = (object?)item.MoTa?.Trim() ?? DBNull.Value;
                cmd.Parameters.Add("@BoSung", SqlDbType.NVarChar, -1).Value = (object?)item.ThongTinBoSung?.Trim() ?? DBNull.Value;
                // Thực thi lệnh UPDATE và nhận về số dòng được cập nhật
                rows = await cmd.ExecuteNonQueryAsync();
            }

            // Nếu không tìm thấy ID để sửa (rows == 0) hoặc sửa nhầm nhiều hơn 1 dòng thì hủy transaction
            if (rows != 1)
            {
                await tx.RollbackAsync();
                return false;
            }

            await WriteAuditLogAsync(conn, tx, actorUserId, $"ADMIN_UPDATE_{entityType}", tableName, item.Id.Value.ToString(),
                $"Cập nhật {entityType} ID={item.Id.Value}: {item.Ten.Trim()}", clientIp);

            await tx.CommitAsync();
            return true;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // Hàm xóa một bản ghi theo ID, trả về true nếu xóa đúng 1 dòng
    public async Task<bool> DeleteAsync(string entityType, int id, int actorUserId, string? clientIp)
    {
        if (id <= 0) return false;

        // Chọn tên bảng và câu lệnh DELETE tương ứng
        (string tableName, string sql) = entityType switch
        {
            "BENH" => ("Diseases", "DELETE FROM dbo.Diseases WHERE DiseaseID = @Id;"),
            "TRIEUCHUNG" => ("Symptoms", "DELETE FROM dbo.Symptoms WHERE SymptomID = @Id;"),
            "THUOC" => ("Medicines", "DELETE FROM dbo.Medicines WHERE MedicineID = @Id;"),
            "BACSI" => ("Doctors", "DELETE FROM dbo.Doctors WHERE DoctorID = @Id;"),
            "FAQ" => ("Faqs", "DELETE FROM dbo.Faqs WHERE FaqID = @Id;"),
            _ => throw new ArgumentException("Đối tượng quản trị không hợp lệ.")
        };

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync();
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

        try
        {
            int rows;
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = sql;
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                // Thực thi lệnh DELETE và lấy số dòng đã bị xóa
                rows = await cmd.ExecuteNonQueryAsync();
            }

            // Nếu ID không tồn tại (rows == 0) thì rollback và trả về false
            if (rows != 1)
            {
                await tx.RollbackAsync();
                return false;
            }

            await WriteAuditLogAsync(conn, tx, actorUserId, $"ADMIN_DELETE_{entityType}", tableName, id.ToString(),
                $"Xóa {entityType} ID={id}", clientIp);

            await tx.CommitAsync();
            return true;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // Hàm nội bộ dùng chung để chèn một bản ghi nhật ký vào bảng dbo.AuditLogs trong cùng transaction
    private static async Task WriteAuditLogAsync(
        SqlConnection conn,
        SqlTransaction tx,
        int actorUserId,
        string action,
        string tableName,
        string targetId,
        string detail,
        string? clientIp)
    {
        // Tạo lệnh SQL trên kết nối hiện tại
        using var auditCmd = conn.CreateCommand();
        // Câu lệnh INSERT vào bảng AuditLogs (cột ThanhCong cố định là 1)
        auditCmd.Transaction = tx;
        // Câu lệnh INSERT vào bảng AuditLogs (cột ThanhCong cố định là 1)
        auditCmd.CommandText = """
            INSERT INTO dbo.AuditLogs
                (UserID, HanhDong, TenBang, DoiTuongID, ThanhCong, ChiTiet, ClientIP)
            VALUES
                (@UserID, @HanhDong, @TenBang, @DoiTuongID, 1, @ChiTiet, @ClientIP);
            """;
        auditCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = actorUserId;
        auditCmd.Parameters.Add("@HanhDong", SqlDbType.VarChar, 50).Value = action;
        auditCmd.Parameters.Add("@TenBang", SqlDbType.VarChar, 50).Value = tableName;
        auditCmd.Parameters.Add("@DoiTuongID", SqlDbType.NVarChar, 128).Value = targetId;
        auditCmd.Parameters.Add("@ChiTiet", SqlDbType.NVarChar, 500).Value = detail;
        auditCmd.Parameters.Add("@ClientIP", SqlDbType.VarChar, 45).Value =
            string.IsNullOrWhiteSpace(clientIp) ? DBNull.Value : clientIp.Trim();
        // Thực thi chèn dòng log vào SQL Server
        await auditCmd.ExecuteNonQueryAsync();
    }
}