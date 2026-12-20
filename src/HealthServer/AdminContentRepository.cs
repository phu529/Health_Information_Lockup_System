using System.Data;
using System.Globalization;
using System.Text.Json;
using HealthServer.Helpers;
using HealthShared;
using Microsoft.Data.SqlClient;

namespace HealthServer;

internal sealed class AdminContentRepository
{
    private readonly DatabaseHelper _database;

    public AdminContentRepository(DatabaseHelper database)
    {
        _database = database;
    }

    public static string? NormalizeEntityType(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        string norm = TextNormalizer.RemoveDiacritics(raw.Trim()).ToUpperInvariant().Replace(" ", string.Empty);
        return norm switch
        {
            "BENH" or "DISEASE" or "DISEASES" => "BENH",
            "TRIEUCHUNG" or "SYMPTOM" or "SYMPTOMS" => "TRIEUCHUNG",
            "THUOC" or "MEDICINE" or "MEDICINES" => "THUOC",
            "BACSI" or "DOCTOR" or "DOCTORS" => "BACSI",
            "FAQ" or "FAQS" => "FAQ",
            _ => null
        };
    }

    public async Task<List<AdminEntityDto>> ListAsync(string entityType)
    {
        string sql = entityType switch
        {
            "BENH" => "SELECT DiseaseID, TenBenh, TongQuan, CanhBao FROM dbo.Diseases WHERE IsPublished = 1 ORDER BY DiseaseID DESC;",
            "TRIEUCHUNG" => "SELECT SymptomID, TenTrieuChung, MoTa, MucNguyHiem FROM dbo.Symptoms WHERE IsActive = 1 ORDER BY SymptomID DESC;",
            "THUOC" => "SELECT MedicineID, TenThuoc, ChiDinh, ChongChiDinh FROM dbo.Medicines WHERE IsActive = 1 ORDER BY MedicineID DESC;",
            "BACSI" => "SELECT BacSiID, HoTen, ChuyenKhoa, BenhVien FROM dbo.BacSi WHERE IsActive = 1 ORDER BY BacSiID DESC;",
            "FAQ" => "SELECT FaqID, CauHoi, CauTraLoi, DanhMuc FROM dbo.FAQ WHERE IsActive = 1 ORDER BY FaqID DESC;",
            _ => throw new ArgumentException("Đối tượng quản trị không hợp lệ.")
        };

        var list = new List<AdminEntityDto>();
        await using var conn = _database.CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new AdminEntityDto(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3)));
        }
        return list;
    }

    public async Task<int> CreateAsync(string entityType, AdminCrudPayload item, int actorUserId, string? clientIp)
    {
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync();
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

        try
        {
            int newId;
            string ten = item.Ten.Trim();
            string? moTa = string.IsNullOrWhiteSpace(item.MoTa) ? null : item.MoTa.Trim();
            string? boSung = string.IsNullOrWhiteSpace(item.ThongTinBoSung) ? null : item.ThongTinBoSung.Trim();
            string tableName;

            if (entityType == "BENH")
            {
                tableName = "Diseases";
                int categoryId = await ResolveCategoryIdAsync(conn, tx, null).ConfigureAwait(false);
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = """
                    INSERT INTO dbo.Diseases (CategoryID, TenBenh, TongQuan, CanhBao, IsPublished, NguoiCapNhat)
                    OUTPUT INSERTED.DiseaseID
                    VALUES (@CatID, @Ten, @TongQuan, @CanhBao, 1, @UserID);
                    """;
                cmd.Parameters.Add("@CatID", SqlDbType.Int).Value = categoryId;
                cmd.Parameters.Add("@Ten", SqlDbType.NVarChar, 200).Value = Truncate(ten, 200)!;
                cmd.Parameters.Add("@TongQuan", SqlDbType.NVarChar, -1).Value = moTa ?? $"Thông tin tham khảo về {ten}.";
                cmd.Parameters.Add("@CanhBao", SqlDbType.NVarChar, -1).Value = (object?)boSung ?? DBNull.Value;
                cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = actorUserId;
                newId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }
            else if (entityType == "TRIEUCHUNG")
            {
                tableName = "Symptoms";
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = """
                    INSERT INTO dbo.Symptoms (TenTrieuChung, MoTa, MucNguyHiem, IsActive)
                    OUTPUT INSERTED.SymptomID
                    VALUES (@Ten, @MoTa, @Muc, 1);
                    """;
                cmd.Parameters.Add("@Ten", SqlDbType.NVarChar, 200).Value = Truncate(ten, 200)!;
                cmd.Parameters.Add("@MoTa", SqlDbType.NVarChar, -1).Value = (object?)moTa ?? DBNull.Value;
                cmd.Parameters.Add("@Muc", SqlDbType.NVarChar, 30).Value = NormalizeSeverityToDb(boSung);
                newId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }
            else if (entityType == "THUOC")
            {
                tableName = "Medicines";
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = """
                    INSERT INTO dbo.Medicines (TenThuoc, ChiDinh, ChongChiDinh, IsActive)
                    OUTPUT INSERTED.MedicineID
                    VALUES (@Ten, @ChiDinh, @Chong, 1);
                    """;
                cmd.Parameters.Add("@Ten", SqlDbType.NVarChar, 200).Value = Truncate(ten, 200)!;
                cmd.Parameters.Add("@ChiDinh", SqlDbType.NVarChar, -1).Value = (object?)moTa ?? DBNull.Value;
                cmd.Parameters.Add("@Chong", SqlDbType.NVarChar, -1).Value = (object?)boSung ?? DBNull.Value;
                newId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }
            else if (entityType == "BACSI")
            {
                tableName = "BacSi";
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = """
                    INSERT INTO dbo.BacSi (HoTen, ChuyenKhoa, BenhVien, TrangThai, IsActive)
                    OUTPUT INSERTED.BacSiID
                    VALUES (@HoTen, @ChuyenKhoa, @BenhVien, N'Sẵn sàng', 1);
                    """;
                cmd.Parameters.Add("@HoTen", SqlDbType.NVarChar, 100).Value = Truncate(ten, 100)!;
                cmd.Parameters.Add("@ChuyenKhoa", SqlDbType.NVarChar, 150).Value = Truncate(moTa, 150) ?? "Tư vấn chung";
                cmd.Parameters.Add("@BenhVien", SqlDbType.NVarChar, 200).Value = (object?)Truncate(boSung, 200) ?? DBNull.Value;
                newId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }
            else if (entityType == "FAQ")
            {
                tableName = "FAQ";
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = """
                    INSERT INTO dbo.FAQ (CauHoi, CauTraLoi, DanhMuc, IsActive)
                    OUTPUT INSERTED.FaqID
                    VALUES (@CauHoi, @CauTraLoi, @DanhMuc, 1);
                    """;
                cmd.Parameters.Add("@CauHoi", SqlDbType.NVarChar, 500).Value = Truncate(ten, 500)!;
                cmd.Parameters.Add("@CauTraLoi", SqlDbType.NVarChar, -1).Value = moTa ?? string.Empty;
                cmd.Parameters.Add("@DanhMuc", SqlDbType.NVarChar, 100).Value = Truncate(boSung, 100) ?? "Chung";
                newId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }
            else
            {
                throw new ArgumentException("Đối tượng quản trị không hợp lệ.");
            }

            await WriteAuditLogAsync(conn, tx, actorUserId, $"ADMIN_CREATE_{entityType}", tableName, newId.ToString(),
                $"Thêm mới {entityType}: {ten}", clientIp);

            await tx.CommitAsync();
            return newId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> UpdateAsync(string entityType, AdminCrudPayload item, int actorUserId, string? clientIp)
    {
        if (item.Id is null or <= 0) return false;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync();
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

        try
        {
            string ten = item.Ten.Trim();
            string? moTa = string.IsNullOrWhiteSpace(item.MoTa) ? null : item.MoTa.Trim();
            string? boSung = string.IsNullOrWhiteSpace(item.ThongTinBoSung) ? null : item.ThongTinBoSung.Trim();

            (string tableName, string sql) = entityType switch
            {
                "BENH" => ("Diseases", "UPDATE dbo.Diseases SET TenBenh = @Ten, TongQuan = ISNULL(@MoTa, TongQuan), CanhBao = @BoSung, NguoiCapNhat = @UserID, NgayCapNhat = SYSUTCDATETIME() WHERE DiseaseID = @Id AND IsPublished = 1;"),
                "TRIEUCHUNG" => ("Symptoms", "UPDATE dbo.Symptoms SET TenTrieuChung = @Ten, MoTa = @MoTa WHERE SymptomID = @Id AND IsActive = 1;"),
                "THUOC" => ("Medicines", "UPDATE dbo.Medicines SET TenThuoc = @Ten, ChiDinh = @MoTa, ChongChiDinh = @BoSung WHERE MedicineID = @Id AND IsActive = 1;"),
                "BACSI" => ("BacSi", "UPDATE dbo.BacSi SET HoTen = @Ten, ChuyenKhoa = ISNULL(@MoTa, ChuyenKhoa), BenhVien = @BoSung WHERE BacSiID = @Id AND IsActive = 1;"),
                "FAQ" => ("FAQ", "UPDATE dbo.FAQ SET CauHoi = @Ten, CauTraLoi = ISNULL(@MoTa, CauTraLoi), DanhMuc = ISNULL(@BoSung, DanhMuc), NgayCapNhat = SYSUTCDATETIME() WHERE FaqID = @Id AND IsActive = 1;"),
                _ => throw new ArgumentException("Đối tượng quản trị không hợp lệ.")
            };

            int rows;
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = sql;
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id.Value;
                cmd.Parameters.Add("@Ten", SqlDbType.NVarChar, 500).Value = ten;
                cmd.Parameters.Add("@MoTa", SqlDbType.NVarChar, -1).Value = (object?)moTa ?? DBNull.Value;
                cmd.Parameters.Add("@BoSung", SqlDbType.NVarChar, -1).Value = (object?)boSung ?? DBNull.Value;
                cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = actorUserId;
                rows = await cmd.ExecuteNonQueryAsync();
            }

            if (rows != 1)
            {
                await tx.RollbackAsync();
                return false;
            }

            await WriteAuditLogAsync(conn, tx, actorUserId, $"ADMIN_UPDATE_{entityType}", tableName, item.Id.Value.ToString(),
                $"Cập nhật {entityType} ID={item.Id.Value}: {ten}", clientIp);

            await tx.CommitAsync();
            return true;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public Task<bool> DeleteAsync(string entityType, int id, int actorUserId, string? clientIp) =>
        DeleteWithReasonAsync(entityType, id, null, actorUserId, clientIp);

    public async Task<bool> DeleteWithReasonAsync(string entityType, int id, string? lyDo, int actorUserId, string? clientIp)
    {
        if (id <= 0) return false;

        (string tableName, string sql) = entityType switch
        {
            "BENH" => ("Diseases", "UPDATE dbo.Diseases SET IsPublished = 0, NguoiCapNhat = @UserID, NgayCapNhat = SYSUTCDATETIME() WHERE DiseaseID = @Id AND IsPublished = 1;"),
            "TRIEUCHUNG" => ("Symptoms", "UPDATE dbo.Symptoms SET IsActive = 0 WHERE SymptomID = @Id AND IsActive = 1;"),
            "THUOC" => ("Medicines", "UPDATE dbo.Medicines SET IsActive = 0 WHERE MedicineID = @Id AND IsActive = 1;"),
            "BACSI" => ("BacSi", "UPDATE dbo.BacSi SET IsActive = 0 WHERE BacSiID = @Id AND IsActive = 1;"),
            "FAQ" => ("FAQ", "UPDATE dbo.FAQ SET IsActive = 0, NgayCapNhat = SYSUTCDATETIME() WHERE FaqID = @Id AND IsActive = 1;"),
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
                cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = actorUserId;
                rows = await cmd.ExecuteNonQueryAsync();
            }

            if (rows != 1)
            {
                await tx.RollbackAsync();
                return false;
            }

            string detail = string.IsNullOrWhiteSpace(lyDo)
                ? $"Gỡ {entityType} ID={id}"
                : $"Gỡ {entityType} ID={id} · Lý do: {lyDo.Trim()}";
            await WriteAuditLogAsync(conn, tx, actorUserId, $"ADMIN_DELETE_{entityType}", tableName, id.ToString(),
                detail, clientIp);

            await tx.CommitAsync();
            return true;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<(bool Success, ErrorCode Status, string Message, int RecordId, string? ItemTitle)> UpsertFromClientJsonAsync(
        string entityType,
        JsonElement duLieu,
        bool isCreate,
        int actorUserId,
        string? clientIp,
        CancellationToken ct = default)
    {
        if (duLieu.ValueKind != JsonValueKind.Object)
            return (false, ErrorCode.BadRequest, "Dữ liệu nội dung không hợp lệ.", 0, null);

        int existingId = JsonInt(duLieu, "Id");
        if (!isCreate && existingId <= 0)
            return (false, ErrorCode.BadRequest, "Thiếu ID bản ghi cần cập nhật.", 0, null);

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(ct).ConfigureAwait(false);

        try
        {
            int affectedId = existingId;
            string? title = null;
            string tableName;

            switch (entityType)
            {
                case "BENH":
                {
                    tableName = "Diseases";
                    string tenBenh = JsonStr(duLieu, "TenBenh");
                    if (string.IsNullOrWhiteSpace(tenBenh))
                        return (false, ErrorCode.BadRequest, "Tên bệnh không được để trống.", 0, null);
                    title = tenBenh;

                    string tenNhom = JsonStr(duLieu, "TenNhom");
                    string chuyenKhoa = JsonStr(duLieu, "ChuyenKhoa");
                    int categoryId = await ResolveCategoryIdAsync(conn, tx, string.IsNullOrWhiteSpace(tenNhom) ? chuyenKhoa : tenNhom, ct).ConfigureAwait(false);
                    string maIcd = JsonStr(duLieu, "MaIcd");
                    string mucDo = NormalizeMucDoPhoBien(JsonStr(duLieu, "MucDoPhoBien"));
                    string tongQuan = JsonStr(duLieu, "TongQuan");
                    string canhBao = JsonStr(duLieu, "KhiNaoDiKham");
                    string nguon = JsonStr(duLieu, "Nguon");
                    DateTime? ngayTruyCap = ParseOptionalDate(JsonStr(duLieu, "NgayTruyCap"));

                    using var cmd = conn.CreateCommand();
                    cmd.Transaction = tx;
                    if (isCreate)
                    {
                        cmd.CommandText = """
                            INSERT INTO dbo.Diseases
                                (CategoryID, TenBenh, MaICD, TongQuan, CanhBao, MucDoPhoBien, Nguon, NgayTruyCap, IsPublished, NguoiCapNhat)
                            OUTPUT INSERTED.DiseaseID
                            VALUES
                                (@CatID, @TenBenh, @MaICD, @TongQuan, @CanhBao, @MucDo, @Nguon, @NgayTruyCap, 1, @UserID);
                            """;
                    }
                    else
                    {
                        cmd.CommandText = """
                            UPDATE dbo.Diseases
                            SET CategoryID = @CatID,
                                TenBenh = @TenBenh,
                                MaICD = @MaICD,
                                TongQuan = @TongQuan,
                                CanhBao = @CanhBao,
                                MucDoPhoBien = @MucDo,
                                Nguon = @Nguon,
                                NgayTruyCap = @NgayTruyCap,
                                NguoiCapNhat = @UserID,
                                NgayCapNhat = SYSUTCDATETIME()
                            WHERE DiseaseID = @Id AND IsPublished = 1;
                            """;
                        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = existingId;
                    }

                    cmd.Parameters.Add("@CatID", SqlDbType.Int).Value = categoryId;
                    cmd.Parameters.Add("@TenBenh", SqlDbType.NVarChar, 200).Value = Truncate(tenBenh, 200)!;
                    cmd.Parameters.Add("@MaICD", SqlDbType.VarChar, 20).Value = (object?)Truncate(NullIfBlank(maIcd), 20) ?? DBNull.Value;
                    cmd.Parameters.Add("@TongQuan", SqlDbType.NVarChar, -1).Value = string.IsNullOrWhiteSpace(tongQuan) ? $"Thông tin tham khảo về {tenBenh}." : tongQuan;
                    cmd.Parameters.Add("@CanhBao", SqlDbType.NVarChar, -1).Value = (object?)NullIfBlank(canhBao) ?? DBNull.Value;
                    cmd.Parameters.Add("@MucDo", SqlDbType.NVarChar, 30).Value = mucDo;
                    cmd.Parameters.Add("@Nguon", SqlDbType.NVarChar, 1000).Value = (object?)Truncate(NullIfBlank(nguon), 1000) ?? DBNull.Value;
                    cmd.Parameters.Add("@NgayTruyCap", SqlDbType.Date).Value = (object?)ngayTruyCap ?? DBNull.Value;
                    cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = actorUserId;

                    if (isCreate)
                    {
                        affectedId = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false));
                    }
                    else if (await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false) != 1)
                    {
                        await tx.RollbackAsync(ct).ConfigureAwait(false);
                        return (false, ErrorCode.NotFound, "Không tìm thấy bệnh cần cập nhật.", 0, null);
                    }
                    break;
                }
                case "TRIEUCHUNG":
                {
                    tableName = "Symptoms";
                    string ten = JsonStr(duLieu, "Ten");
                    if (string.IsNullOrWhiteSpace(ten))
                        return (false, ErrorCode.BadRequest, "Tên triệu chứng không được để trống.", 0, null);
                    title = ten;

                    string mucDb = MapSeverityIntToDb(JsonInt(duLieu, "MucNguyHiem"));
                    string huongDan = JsonStr(duLieu, "HuongDanSoCuu");
                    string moTa = JsonStr(duLieu, "MoTa");
                    string tuDongNghiaRaw = JsonStr(duLieu, "TuDongNghia");

                    using var cmd = conn.CreateCommand();
                    cmd.Transaction = tx;
                    if (isCreate)
                    {
                        cmd.CommandText = """
                            INSERT INTO dbo.Symptoms (TenTrieuChung, MoTa, MucNguyHiem, HuongDanSoCuu, IsActive)
                            OUTPUT INSERTED.SymptomID
                            VALUES (@Ten, @MoTa, @Muc, @HuongDan, 1);
                            """;
                    }
                    else
                    {
                        cmd.CommandText = """
                            UPDATE dbo.Symptoms
                            SET TenTrieuChung = @Ten,
                                MoTa = @MoTa,
                                MucNguyHiem = @Muc,
                                HuongDanSoCuu = @HuongDan
                            WHERE SymptomID = @Id AND IsActive = 1;
                            """;
                        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = existingId;
                    }

                    cmd.Parameters.Add("@Ten", SqlDbType.NVarChar, 200).Value = Truncate(ten, 200)!;
                    cmd.Parameters.Add("@MoTa", SqlDbType.NVarChar, -1).Value = (object?)NullIfBlank(moTa) ?? DBNull.Value;
                    cmd.Parameters.Add("@Muc", SqlDbType.NVarChar, 30).Value = mucDb;
                    cmd.Parameters.Add("@HuongDan", SqlDbType.NVarChar, -1).Value = (object?)NullIfBlank(huongDan) ?? DBNull.Value;

                    if (isCreate)
                    {
                        affectedId = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false));
                    }
                    else if (await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false) != 1)
                    {
                        await tx.RollbackAsync(ct).ConfigureAwait(false);
                        return (false, ErrorCode.NotFound, "Không tìm thấy triệu chứng cần cập nhật.", 0, null);
                    }

                    if (!string.IsNullOrWhiteSpace(tuDongNghiaRaw))
                        await UpsertSynonymsAsync(conn, tx, ten, tuDongNghiaRaw, ct).ConfigureAwait(false);

                    break;
                }
                case "THUOC":
                {
                    tableName = "Medicines";
                    string tenThuoc = JsonStr(duLieu, "TenThuoc");
                    if (string.IsNullOrWhiteSpace(tenThuoc))
                        return (false, ErrorCode.BadRequest, "Tên thuốc không được để trống.", 0, null);
                    title = tenThuoc;

                    string hoatChat = JsonStr(duLieu, "HoatChat");
                    string dangBaoChe = JsonStr(duLieu, "DangBaoChe");
                    bool canKeDon = JsonBool(duLieu, "CanKeDon", false);
                    string congDung = JsonStr(duLieu, "CongDung");
                    string chongChiDinh = JsonStr(duLieu, "ChongChiDinh");
                    string tuKhoaDiUng = JsonStr(duLieu, "TuKhoaDiUng");
                    string nguon = JsonStr(duLieu, "Nguon");
                    DateTime? ngayTruyCap = ParseOptionalDate(JsonStr(duLieu, "NgayTruyCap"));

                    using var cmd = conn.CreateCommand();
                    cmd.Transaction = tx;
                    if (isCreate)
                    {
                        cmd.CommandText = """
                            INSERT INTO dbo.Medicines
                                (TenThuoc, HoatChat, DangBaoChe, ChiDinh, ChongChiDinh, CanhBao, CanKeDon, Nguon, NgayTruyCap, IsActive)
                            OUTPUT INSERTED.MedicineID
                            VALUES
                                (@Ten, @HoatChat, @DangBaoChe, @ChiDinh, @ChongChiDinh, @CanhBao, @CanKeDon, @Nguon, @NgayTruyCap, 1);
                            """;
                    }
                    else
                    {
                        cmd.CommandText = """
                            UPDATE dbo.Medicines
                            SET TenThuoc = @Ten,
                                HoatChat = @HoatChat,
                                DangBaoChe = @DangBaoChe,
                                ChiDinh = @ChiDinh,
                                ChongChiDinh = @ChongChiDinh,
                                CanhBao = COALESCE(@CanhBao, CanhBao),
                                CanKeDon = @CanKeDon,
                                Nguon = @Nguon,
                                NgayTruyCap = @NgayTruyCap
                            WHERE MedicineID = @Id AND IsActive = 1;
                            """;
                        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = existingId;
                    }

                    cmd.Parameters.Add("@Ten", SqlDbType.NVarChar, 200).Value = Truncate(tenThuoc, 200)!;
                    cmd.Parameters.Add("@HoatChat", SqlDbType.NVarChar, 500).Value = (object?)Truncate(NullIfBlank(hoatChat), 500) ?? DBNull.Value;
                    cmd.Parameters.Add("@DangBaoChe", SqlDbType.NVarChar, 200).Value = (object?)Truncate(NullIfBlank(dangBaoChe), 200) ?? DBNull.Value;
                    cmd.Parameters.Add("@ChiDinh", SqlDbType.NVarChar, -1).Value = (object?)NullIfBlank(congDung) ?? DBNull.Value;
                    cmd.Parameters.Add("@ChongChiDinh", SqlDbType.NVarChar, -1).Value = (object?)NullIfBlank(chongChiDinh) ?? DBNull.Value;
                    cmd.Parameters.Add("@CanhBao", SqlDbType.NVarChar, -1).Value = (object?)NullIfBlank(tuKhoaDiUng) ?? DBNull.Value;
                    cmd.Parameters.Add("@CanKeDon", SqlDbType.Bit).Value = canKeDon;
                    cmd.Parameters.Add("@Nguon", SqlDbType.NVarChar, 1000).Value = (object?)Truncate(NullIfBlank(nguon), 1000) ?? DBNull.Value;
                    cmd.Parameters.Add("@NgayTruyCap", SqlDbType.Date).Value = (object?)ngayTruyCap ?? DBNull.Value;

                    if (isCreate)
                    {
                        affectedId = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false));
                    }
                    else if (await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false) != 1)
                    {
                        await tx.RollbackAsync(ct).ConfigureAwait(false);
                        return (false, ErrorCode.NotFound, "Không tìm thấy thuốc cần cập nhật.", 0, null);
                    }
                    break;
                }
                case "BACSI":
                {
                    tableName = "BacSi";
                    string hoTen = JsonStr(duLieu, "HoTen");
                    string chuyenKhoa = JsonStr(duLieu, "ChuyenKhoa");
                    if (string.IsNullOrWhiteSpace(hoTen) || string.IsNullOrWhiteSpace(chuyenKhoa))
                        return (false, ErrorCode.BadRequest, "Họ tên và chuyên khoa bác sĩ không được để trống.", 0, null);
                    title = hoTen;

                    string noiCongTac = JsonStr(duLieu, "NoiCongTac");
                    string sdt = JsonStr(duLieu, "SdtCongKhai");
                    bool dangRanh = JsonBool(duLieu, "DangRanh", true);
                    string nguon = JsonStr(duLieu, "Nguon");
                    string cchn = JsonStr(duLieu, "SoCchn");
                    string? moTa = string.IsNullOrWhiteSpace(cchn) && string.IsNullOrWhiteSpace(nguon)
                        ? null
                        : string.Join(" | ", new[] { NullIfBlank(cchn), NullIfBlank(nguon) }.Where(x => x != null));

                    using var cmd = conn.CreateCommand();
                    cmd.Transaction = tx;
                    if (isCreate)
                    {
                        cmd.CommandText = """
                            INSERT INTO dbo.BacSi (HoTen, ChuyenKhoa, BenhVien, SoDienThoai, MoTa, TrangThai, IsActive)
                            OUTPUT INSERTED.BacSiID
                            VALUES (@HoTen, @ChuyenKhoa, @BenhVien, @Sdt, @MoTa, @TrangThai, 1);
                            """;
                    }
                    else
                    {
                        cmd.CommandText = """
                            UPDATE dbo.BacSi
                            SET HoTen = @HoTen,
                                ChuyenKhoa = @ChuyenKhoa,
                                BenhVien = @BenhVien,
                                SoDienThoai = @Sdt,
                                MoTa = COALESCE(@MoTa, MoTa),
                                TrangThai = @TrangThai
                            WHERE BacSiID = @Id AND IsActive = 1;
                            """;
                        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = existingId;
                    }

                    cmd.Parameters.Add("@HoTen", SqlDbType.NVarChar, 100).Value = Truncate(hoTen, 100)!;
                    cmd.Parameters.Add("@ChuyenKhoa", SqlDbType.NVarChar, 150).Value = Truncate(chuyenKhoa, 150)!;
                    cmd.Parameters.Add("@BenhVien", SqlDbType.NVarChar, 200).Value = (object?)Truncate(NullIfBlank(noiCongTac), 200) ?? DBNull.Value;
                    cmd.Parameters.Add("@Sdt", SqlDbType.VarChar, 20).Value = (object?)Truncate(NullIfBlank(sdt), 20) ?? DBNull.Value;
                    cmd.Parameters.Add("@MoTa", SqlDbType.NVarChar, -1).Value = (object?)moTa ?? DBNull.Value;
                    cmd.Parameters.Add("@TrangThai", SqlDbType.NVarChar, 30).Value = dangRanh ? "Sẵn sàng" : "Bận";

                    if (isCreate)
                    {
                        affectedId = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false));
                    }
                    else if (await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false) != 1)
                    {
                        await tx.RollbackAsync(ct).ConfigureAwait(false);
                        return (false, ErrorCode.NotFound, "Không tìm thấy bác sĩ cần cập nhật.", 0, null);
                    }
                    break;
                }
                case "FAQ":
                {
                    tableName = "FAQ";
                    string nhom = JsonStr(duLieu, "Nhom");
                    string cauHoi = JsonStr(duLieu, "CauHoi");
                    string cauTraLoi = JsonStr(duLieu, "CauTraLoi");
                    if (string.IsNullOrWhiteSpace(cauHoi) || string.IsNullOrWhiteSpace(cauTraLoi))
                        return (false, ErrorCode.BadRequest, "Câu hỏi và câu trả lời FAQ không được để trống.", 0, null);
                    title = cauHoi;

                    using var cmd = conn.CreateCommand();
                    cmd.Transaction = tx;
                    if (isCreate)
                    {
                        cmd.CommandText = """
                            INSERT INTO dbo.FAQ (DanhMuc, CauHoi, CauTraLoi, IsActive)
                            OUTPUT INSERTED.FaqID
                            VALUES (@DanhMuc, @CauHoi, @CauTraLoi, 1);
                            """;
                    }
                    else
                    {
                        cmd.CommandText = """
                            UPDATE dbo.FAQ
                            SET DanhMuc = @DanhMuc,
                                CauHoi = @CauHoi,
                                CauTraLoi = @CauTraLoi,
                                NgayCapNhat = SYSUTCDATETIME()
                            WHERE FaqID = @Id AND IsActive = 1;
                            """;
                        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = existingId;
                    }

                    cmd.Parameters.Add("@DanhMuc", SqlDbType.NVarChar, 100).Value = Truncate(NullIfBlank(nhom), 100) ?? "Tra cứu";
                    cmd.Parameters.Add("@CauHoi", SqlDbType.NVarChar, 500).Value = Truncate(cauHoi, 500)!;
                    cmd.Parameters.Add("@CauTraLoi", SqlDbType.NVarChar, -1).Value = cauTraLoi.Trim();

                    if (isCreate)
                    {
                        affectedId = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false));
                    }
                    else if (await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false) != 1)
                    {
                        await tx.RollbackAsync(ct).ConfigureAwait(false);
                        return (false, ErrorCode.NotFound, "Không tìm thấy FAQ cần cập nhật.", 0, null);
                    }
                    break;
                }
                default:
                    return (false, ErrorCode.BadRequest, $"Đối tượng '{entityType}' không được hỗ trợ.", 0, null);
            }

            string action = isCreate ? $"ADMIN_CREATE_{entityType}" : $"ADMIN_UPDATE_{entityType}";
            string verb = isCreate ? "Thêm mới" : "Cập nhật";
            await WriteAuditLogAsync(conn, tx, actorUserId, action, tableName, affectedId.ToString(),
                $"{verb} {entityType} ID={affectedId}: {title}", clientIp);

            await tx.CommitAsync(ct).ConfigureAwait(false);
            return (true, ErrorCode.Success, isCreate ? "Thêm mới thành công." : "Cập nhật thành công.", affectedId, title);
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            await tx.RollbackAsync(ct).ConfigureAwait(false);
            return (false, ErrorCode.Conflict, "Tên bản ghi này đã tồn tại trên máy chủ.", 0, null);
        }
        catch
        {
            await tx.RollbackAsync(ct).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<CatalogResponsePayload> GetCatalogAsync(CancellationToken ct = default)
    {
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        var synByTerm = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        using (var synCmd = conn.CreateCommand())
        {
            synCmd.CommandText = """
                SELECT TuKhoaGoc, TuDongNghia
                FROM dbo.TuDongNghia
                WHERE IsActive = 1 AND LoaiDoiTuong IN ('General', 'Symptom');
                """;
            await using var r = await synCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await r.ReadAsync(ct).ConfigureAwait(false))
            {
                string goc = r.GetString(0).Trim();
                string dongNghia = r.GetString(1).Trim();
                if (!synByTerm.TryGetValue(goc, out var list))
                {
                    list = new List<string>();
                    synByTerm[goc] = list;
                }
                if (!list.Contains(dongNghia, StringComparer.OrdinalIgnoreCase))
                    list.Add(dongNghia);
            }
        }

        var symptoms = new List<SymptomDto>();
        using (var symCmd = conn.CreateCommand())
        {
            symCmd.CommandText = """
                SELECT s.SymptomID,
                       s.TenTrieuChung,
                       ISNULL(s.MoTa, N''),
                       ISNULL(s.MucNguyHiem, N'Thấp'),
                       ISNULL(s.HuongDanSoCuu, N''),
                       ISNULL(cat.TenDanhMuc, N'Hô hấp')
                FROM dbo.Symptoms s
                OUTER APPLY (
                    SELECT TOP 1 c.TenDanhMuc
                    FROM dbo.DiseaseSymptoms ds
                    INNER JOIN dbo.Diseases d ON d.DiseaseID = ds.DiseaseID
                    INNER JOIN dbo.Categories c ON c.CategoryID = d.CategoryID
                    WHERE ds.SymptomID = s.SymptomID AND d.IsPublished = 1
                    ORDER BY ds.MucDoLienQuan DESC, d.DiseaseID ASC
                ) cat
                WHERE s.IsActive = 1
                ORDER BY s.SymptomID ASC;
                """;
            await using var r = await symCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await r.ReadAsync(ct).ConfigureAwait(false))
            {
                int id = r.GetInt32(0);
                string ten = r.GetString(1);
                string moTa = r.GetString(2);
                int muc = MapSeverityDbToInt(r.GetString(3));
                string huongDan = r.GetString(4);
                string maNhom = MapCategoryNameToCode(r.GetString(5));
                string[] syns = synByTerm.TryGetValue(ten, out var sl) ? sl.ToArray() : Array.Empty<string>();
                symptoms.Add(new SymptomDto(id, maNhom, ten, moTa, muc, huongDan, syns));
            }
        }

        // Giữ nguyên 7 nhóm cơ quan chuẩn trên Client nếu CSDL mới có 5 nhóm
        return new CatalogResponsePayload(Array.Empty<SpecialtyDto>(), symptoms.ToArray());
    }

    public async Task<string> GetCatalogExtrasJsonAsync(string section, CancellationToken ct = default)
    {
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        if (string.Equals(section, "DoctorsAndFaqs", StringComparison.OrdinalIgnoreCase))
        {
            var doctors = new List<object>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = """
                    SELECT BacSiID, HoTen, ChuyenKhoa, ISNULL(HocVi, N''), ISNULL(BenhVien, N''),
                           ISNULL(SoDienThoai, ''), TrangThai, ISNULL(MoTa, N'')
                    FROM dbo.BacSi
                    WHERE IsActive = 1
                    ORDER BY BacSiID ASC;
                    """;
                await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                while (await r.ReadAsync(ct).ConfigureAwait(false))
                {
                    int id = r.GetInt32(0);
                    string hoTen = r.GetString(1);
                    string trangThai = r.GetString(6);
                    string moTa = r.GetString(7);
                    bool laAo = true;

                    doctors.Add(new
                    {
                        Id = id,
                        HoTen = hoTen,
                        ChuyenKhoa = r.GetString(2),
                        ChucVu = r.GetString(3),
                        NoiCongTac = r.GetString(4),
                        SoDienThoaiCongKhai = r.GetString(5),
                        SoCchn = string.Empty,
                        DangRanh = string.Equals(trangThai, "Sẵn sàng", StringComparison.OrdinalIgnoreCase),
                        NgayDoiChieu = DateTime.Now.ToString("dd/MM/yyyy"),
                        Nguon = moTa,
                        LinkDatKham = string.Empty,
                        LinkTraCuuCchn = string.Empty,
                        IsPublished = true,
                        LaBacSiAoHeThong = laAo,
                        CoSoCchnCongKhai = false
                    });
                }
            }

            var faqs = new List<object>();
            var deletedFaqIds = new List<int>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = """
                    SELECT FaqID, ISNULL(DanhMuc, N'Tra cứu'), CauHoi, CauTraLoi, IsActive
                    FROM dbo.FAQ
                    ORDER BY ThuTu ASC, FaqID ASC;
                    """;
                await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                while (await r.ReadAsync(ct).ConfigureAwait(false))
                {
                    int fid = r.GetInt32(0);
                    if (r.GetBoolean(4))
                    {
                        faqs.Add(new
                        {
                            Id = fid,
                            Nhom = r.GetString(1),
                            CauHoi = r.GetString(2),
                            CauTraLoi = r.GetString(3),
                            DongBoTrangDau = true
                        });
                    }
                    else
                    {
                        deletedFaqIds.Add(fid);
                    }
                }
            }

            return ProtocolHelper.SerializeData(new
            {
                Doctors = doctors,
                Faqs = faqs,
                DeletedFaqIds = deletedFaqIds
            });
        }

        if (string.Equals(section, "Diseases", StringComparison.OrdinalIgnoreCase))
        {
            var symptomMap = new Dictionary<int, List<int>>();
            using (var sCmd = conn.CreateCommand())
            {
                sCmd.CommandText = "SELECT DiseaseID, SymptomID FROM dbo.DiseaseSymptoms;";
                await using var sr = await sCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                while (await sr.ReadAsync(ct).ConfigureAwait(false))
                {
                    int did = sr.GetInt32(0);
                    if (!symptomMap.TryGetValue(did, out var lst))
                    {
                        lst = new List<int>();
                        symptomMap[did] = lst;
                    }
                    lst.Add(sr.GetInt32(1));
                }
            }

            var medicineMap = new Dictionary<int, List<int>>();
            using (var mCmd = conn.CreateCommand())
            {
                mCmd.CommandText = "SELECT DiseaseID, MedicineID FROM dbo.DiseaseMedicines;";
                await using var mr = await mCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                while (await mr.ReadAsync(ct).ConfigureAwait(false))
                {
                    int did = mr.GetInt32(0);
                    if (!medicineMap.TryGetValue(did, out var lst))
                    {
                        lst = new List<int>();
                        medicineMap[did] = lst;
                    }
                    lst.Add(mr.GetInt32(1));
                }
            }

            var diseases = new List<object>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = """
                    SELECT d.DiseaseID, c.TenDanhMuc, d.TenBenh, ISNULL(d.MaICD, ''),
                           d.MucDoPhoBien, d.NgayCapNhat, d.TongQuan,
                           ISNULL(d.NguyenNhan, N''), ISNULL(d.PhongNgua, N''), ISNULL(d.CanhBao, N''),
                           ISNULL(d.Nguon, N''), d.NgayTruyCap
                    FROM dbo.Diseases d
                    INNER JOIN dbo.Categories c ON c.CategoryID = d.CategoryID
                    WHERE d.IsPublished = 1
                    ORDER BY d.DiseaseID ASC;
                    """;
                await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                while (await r.ReadAsync(ct).ConfigureAwait(false))
                {
                    int did = r.GetInt32(0);
                    string tenNhom = r.GetString(1);
                    string mucDo = r.GetString(4);
                    int[] symIds = symptomMap.TryGetValue(did, out var sl) ? sl.ToArray() : Array.Empty<int>();
                    int[] medIds = medicineMap.TryGetValue(did, out var ml) ? ml.ToArray() : Array.Empty<int>();
                    string ngayTruyCap = r.IsDBNull(11)
                        ? DateTime.Now.ToString("dd/MM/yyyy")
                        : r.GetDateTime(11).ToString("dd/MM/yyyy");

                    diseases.Add(new
                    {
                        Id = did,
                        MaNhom = MapCategoryNameToCode(tenNhom),
                        TenNhom = tenNhom,
                        TenBenh = r.GetString(2),
                        MaIcd = r.GetString(3),
                        MucDoPhoBien = mucDo,
                        DiemPhoBien = MapDiemPhoBien(mucDo),
                        NgayCapNhat = r.GetDateTime(5),
                        TongQuan = r.GetString(6),
                        NguyenNhan = r.GetString(7),
                        PhongNgua = r.GetString(8),
                        KhiNaoDiKham = r.GetString(9),
                        SoTrieuChungDu = Math.Clamp(symIds.Length, 1, 5),
                        TrieuChungIds = symIds,
                        ThuocIds = medIds,
                        ChuyenKhoa = tenNhom,
                        Nguon = r.GetString(10),
                        NgayTruyCap = ngayTruyCap
                    });
                }
            }

            return ProtocolHelper.SerializeData(new { Diseases = diseases });
        }

        if (string.Equals(section, "Medicines", StringComparison.OrdinalIgnoreCase))
        {
            var medicines = new List<object>();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT MedicineID, TenThuoc, ISNULL(HoatChat, N''), ISNULL(DangBaoChe, N''),
                       ISNULL(ChiDinh, N''), ISNULL(ChongChiDinh, N''), ISNULL(CanhBao, N''),
                       CanKeDon, ISNULL(Nguon, N''), NgayTruyCap
                FROM dbo.Medicines
                WHERE IsActive = 1
                ORDER BY MedicineID ASC;
                """;
            await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await r.ReadAsync(ct).ConfigureAwait(false))
            {
                string luuY = r.GetString(6);
                string ngayTruyCap = r.IsDBNull(9)
                    ? DateTime.Now.ToString("dd/MM/yyyy")
                    : r.GetDateTime(9).ToString("dd/MM/yyyy");
                string[] diUngKeywords = string.IsNullOrWhiteSpace(luuY)
                    ? Array.Empty<string>()
                    : luuY.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                medicines.Add(new
                {
                    Id = r.GetInt32(0),
                    TenThuoc = r.GetString(1),
                    HoatChat = r.GetString(2),
                    DangBaoChe = r.GetString(3),
                    CongDung = r.GetString(4),
                    ChongChiDinh = r.GetString(5),
                    LuuY = luuY,
                    CanKeDon = r.GetBoolean(7),
                    TuKhoaDiUng = diUngKeywords,
                    Nguon = r.GetString(8),
                    NgayTruyCap = ngayTruyCap
                });
            }

            return ProtocolHelper.SerializeData(new { Medicines = medicines });
        }

        return ProtocolHelper.SerializeData(new { });
    }

    public async Task<SearchResponsePayload> SearchSymptomsAsync(SearchRequestPayload req, CancellationToken ct = default)
    {
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        var synByTerm = await LoadSynonymLookupAsync(conn, ct).ConfigureAwait(false);
        var symptomList = await LoadSymptomsListAsync(conn, synByTerm, ct).ConfigureAwait(false);
        var symptomById = symptomList.ToDictionary(s => s.Id);

        var (symptomIdsByDisease, medicineIdsByDisease) = await LoadDiseaseRelationsAsync(conn, ct).ConfigureAwait(false);
        var medicinesById = (await LoadAllMedicinesAsync(conn, ct).ConfigureAwait(false)).ToDictionary(m => m.Id);
        var doctors = await LoadActiveDoctorsAsync(conn, ct).ConfigureAwait(false);

        string keyword = (req.Keyword ?? string.Empty).Trim();
        string normKeyword = TextNormalizer.RemoveDiacritics(keyword);
        var selectedSymptomIds = new HashSet<int>(req.SymptomIds ?? Array.Empty<int>());

        string? ghiChuDongNghia = null;
        if (!string.IsNullOrWhiteSpace(normKeyword))
        {
            foreach (var sym in symptomList)
            {
                bool matchedSyn = sym.TuDongNghia.Any(s =>
                    string.Equals(TextNormalizer.RemoveDiacritics(s), normKeyword, StringComparison.OrdinalIgnoreCase));
                if (matchedSyn)
                {
                    selectedSymptomIds.Add(sym.Id);
                    if (!TextNormalizer.RemoveDiacritics(sym.Ten).Contains(normKeyword, StringComparison.OrdinalIgnoreCase))
                        ghiChuDongNghia ??= $"Đã gom \"{keyword}\" theo từ đồng nghĩa sang triệu chứng \"{sym.Ten}\".";
                }
            }
        }

        var matchedMedicines = medicinesById.Values
            .Where(m => !string.IsNullOrWhiteSpace(normKeyword) &&
                        (TextNormalizer.RemoveDiacritics(m.TenThuoc).Contains(normKeyword, StringComparison.OrdinalIgnoreCase) ||
                         TextNormalizer.RemoveDiacritics(m.HoatChat).Contains(normKeyword, StringComparison.OrdinalIgnoreCase)))
            .Take(10)
            .ToArray();

        var results = new List<SearchDiseaseItemDto>();
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT d.DiseaseID, c.TenDanhMuc, d.TenBenh, ISNULL(d.MaICD, ''),
                       d.MucDoPhoBien, d.NgayCapNhat, d.TongQuan,
                       ISNULL(d.CanhBao, N''), ISNULL(d.Nguon, N''), d.NgayTruyCap
                FROM dbo.Diseases d
                INNER JOIN dbo.Categories c ON c.CategoryID = d.CategoryID
                WHERE d.IsPublished = 1;
                """;
            await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await r.ReadAsync(ct).ConfigureAwait(false))
            {
                int did = r.GetInt32(0);
                string tenNhom = r.GetString(1);
                string maNhom = MapCategoryNameToCode(tenNhom);

                if (!string.IsNullOrWhiteSpace(req.CategoryCode) &&
                    !string.Equals(maNhom, req.CategoryCode.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string tenBenh = r.GetString(2);
                string maIcd = r.GetString(3);
                string mucDo = r.GetString(4);
                DateTime ngayCapNhat = r.GetDateTime(5);
                string tongQuan = r.GetString(6);
                string canhBao = r.GetString(7);
                string nguon = r.GetString(8);
                string ngayTruyCap = r.IsDBNull(9) ? DateTime.Now.ToString("dd/MM/yyyy") : r.GetDateTime(9).ToString("dd/MM/yyyy");

                int[] symIds = symptomIdsByDisease.TryGetValue(did, out var sl) ? sl.ToArray() : Array.Empty<int>();
                int[] medIds = medicineIdsByDisease.TryGetValue(did, out var ml) ? ml.ToArray() : Array.Empty<int>();

                var relMeds = medIds
                    .Select(id => medicinesById.TryGetValue(id, out var m) ? m : null)
                    .Where(m => m is not null)
                    .Cast<MedicineSummaryDto>()
                    .ToArray();

                bool hasOtc = relMeds.Any(m => !m.CanKeDon);
                if (req.OnlyOtc && !hasOtc) continue;

                bool hasAvailDoc = doctors.Any(d =>
                    d.DangRanh && (TextNormalizer.RemoveDiacritics(d.ChuyenKhoa).Contains(TextNormalizer.RemoveDiacritics(tenNhom), StringComparison.OrdinalIgnoreCase) ||
                                   d.ChuyenKhoa.Contains("chung", StringComparison.OrdinalIgnoreCase)));
                if (req.OnlyAvailableDoctor && !hasAvailDoc) continue;

                string[] medMatchNames = string.IsNullOrWhiteSpace(normKeyword)
                    ? Array.Empty<string>()
                    : relMeds.Where(m =>
                            TextNormalizer.RemoveDiacritics(m.TenThuoc).Contains(normKeyword, StringComparison.OrdinalIgnoreCase) ||
                            TextNormalizer.RemoveDiacritics(m.HoatChat).Contains(normKeyword, StringComparison.OrdinalIgnoreCase))
                        .Select(m => m.TenThuoc)
                        .ToArray();

                var diseaseSymptoms = symIds
                    .Select(id => symptomById.TryGetValue(id, out var s) ? s : null)
                    .Where(s => s is not null)
                    .Cast<SymptomDto>()
                    .ToArray();

                int maxRisk = diseaseSymptoms.Length > 0 ? diseaseSymptoms.Max(s => s.MucNguyHiem) : 0;
                int riskCount = diseaseSymptoms.Count(s => s.MucNguyHiem >= 2);
                if (req.OnlyEmergency && maxRisk < 2) continue;

                int x = symIds.Count(selectedSymptomIds.Contains);
                bool matchKeyword = string.IsNullOrWhiteSpace(normKeyword) ||
                    TextNormalizer.RemoveDiacritics(tenBenh).Contains(normKeyword, StringComparison.OrdinalIgnoreCase) ||
                    TextNormalizer.RemoveDiacritics(maIcd).Contains(normKeyword, StringComparison.OrdinalIgnoreCase) ||
                    TextNormalizer.RemoveDiacritics(tenNhom).Contains(normKeyword, StringComparison.OrdinalIgnoreCase) ||
                    TextNormalizer.RemoveDiacritics(tongQuan).Contains(normKeyword, StringComparison.OrdinalIgnoreCase) ||
                    medMatchNames.Length > 0 ||
                    x > 0 ||
                    diseaseSymptoms.Any(s =>
                        TextNormalizer.RemoveDiacritics(s.Ten).Contains(normKeyword, StringComparison.OrdinalIgnoreCase) ||
                        s.TuDongNghia.Any(syn => TextNormalizer.RemoveDiacritics(syn).Contains(normKeyword, StringComparison.OrdinalIgnoreCase)));

                if (!matchKeyword) continue;

                int y = Math.Clamp(symIds.Length, 1, 5);
                if (selectedSymptomIds.Count > 0 && x == 0 && string.IsNullOrWhiteSpace(normKeyword))
                    continue;

                double tyLe = selectedSymptomIds.Count > 0 ? (double)x / y : (matchKeyword ? 1.0 : 0.0);
                int nhomMuc = tyLe >= 1.0 ? 3 : (tyLe >= 0.5 ? 2 : 1);
                if (req.OnlySufficientOrMedium && nhomMuc < 2) continue;

                string nhanMuc = nhomMuc == 3 ? "Đủ" : (nhomMuc == 2 ? "Vừa" : "Ít");
                int maxMatchedRisk = diseaseSymptoms.Where(s => selectedSymptomIds.Contains(s.Id)).Select(s => s.MucNguyHiem).DefaultIfEmpty(maxRisk).Max();
                double tyLeNguyCo = diseaseSymptoms.Length == 0 ? 0.0 : Math.Round((double)riskCount / diseaseSymptoms.Length, 2);

                results.Add(new SearchDiseaseItemDto(
                    did, maNhom, tenNhom, tenBenh, maIcd, mucDo, MapDiemPhoBien(mucDo),
                    ngayCapNhat, tongQuan, canhBao, y, symIds.Length, symIds, medIds,
                    tenNhom, nguon, ngayTruyCap, x, nhomMuc, Math.Round(tyLe, 2),
                    symIds.Length == 0 ? 0.0 : Math.Round((double)x / symIds.Length, 2),
                    nhanMuc, maxMatchedRisk, maxRisk, riskCount, tyLeNguyCo,
                    medMatchNames, hasAvailDoc, hasOtc));
            }
        }

        IOrderedEnumerable<SearchDiseaseItemDto> ordered = req.SortBy switch
        {
            "PhoBienGiamDan" => results.OrderByDescending(x => x.DiemPhoBien).ThenByDescending(x => x.TyLe),
            "NguyHiemGiamDan" => results.OrderByDescending(x => x.MucNguyHiemBenhMax).ThenByDescending(x => x.TyLe),
            _ => results.OrderByDescending(x => x.TyLe).ThenByDescending(x => x.SoKhop).ThenByDescending(x => x.DiemPhoBien)
        };

        var finalList = ordered.Take(30).ToArray();
        int highestRisk = finalList.Length > 0 ? finalList.Max(x => x.MucNguyHiemMax) : 0;
        int duVuaCount = finalList.Count(x => x.NhomMuc >= 2);

        return new SearchResponsePayload(
            finalList,
            matchedMedicines,
            ghiChuDongNghia,
            symptomList.Take(8).ToArray(),
            highestRisk,
            duVuaCount,
            doctors.FirstOrDefault(d => d.DangRanh) ?? doctors.FirstOrDefault());
    }

    public async Task<GetDetailResponsePayload?> GetDiseaseDetailAsync(int diseaseId, CancellationToken ct = default)
    {
        if (diseaseId <= 0) return null;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        DiseaseDetailDto? detail = null;
        int[] symIds = Array.Empty<int>();
        int[] medIds = Array.Empty<int>();

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT TOP 1
                       d.DiseaseID, c.TenDanhMuc, d.TenBenh, ISNULL(d.MaICD, ''),
                       d.MucDoPhoBien, d.NgayCapNhat, d.TongQuan,
                       ISNULL(d.NguyenNhan, N''), ISNULL(d.PhongNgua, N''), ISNULL(d.CanhBao, N''),
                       ISNULL(d.Nguon, N''), d.NgayTruyCap
                FROM dbo.Diseases d
                INNER JOIN dbo.Categories c ON c.CategoryID = d.CategoryID
                WHERE d.DiseaseID = @Id AND d.IsPublished = 1;
                """;
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = diseaseId;

            await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (!await r.ReadAsync(ct).ConfigureAwait(false))
                return null;

            string tenNhom = r.GetString(1);
            string mucDo = r.GetString(4);
            string nguon = r.GetString(10);
            string ngayTruyCap = r.IsDBNull(11) ? DateTime.Now.ToString("dd/MM/yyyy") : r.GetDateTime(11).ToString("dd/MM/yyyy");

            detail = new DiseaseDetailDto(
                r.GetInt32(0),
                MapCategoryNameToCode(tenNhom),
                tenNhom,
                r.GetString(2),
                r.GetString(3),
                mucDo,
                MapDiemPhoBien(mucDo),
                r.GetDateTime(5),
                r.GetString(6),
                r.GetString(7),
                r.GetString(8),
                r.GetString(9),
                1,
                symIds,
                medIds,
                tenNhom,
                nguon,
                ngayTruyCap,
                BuildRefLinks(nguon));
        }

        var (symptomIdsByDisease, medicineIdsByDisease) = await LoadDiseaseRelationsAsync(conn, ct).ConfigureAwait(false);
        symIds = symptomIdsByDisease.TryGetValue(diseaseId, out var sl) ? sl.ToArray() : Array.Empty<int>();
        medIds = medicineIdsByDisease.TryGetValue(diseaseId, out var ml) ? ml.ToArray() : Array.Empty<int>();
        detail = detail with
        {
            SoTrieuChungDu = Math.Clamp(symIds.Length, 1, 5),
            TrieuChungIds = symIds,
            ThuocIds = medIds
        };

        var allMeds = (await LoadAllMedicinesAsync(conn, ct).ConfigureAwait(false)).ToDictionary(m => m.Id);
        var relMeds = medIds
            .Select(id => allMeds.TryGetValue(id, out var m) ? m : null)
            .Where(m => m is not null)
            .Cast<MedicineSummaryDto>()
            .ToArray();

        var doctors = await LoadActiveDoctorsAsync(conn, ct).ConfigureAwait(false);
        return new GetDetailResponsePayload(detail, relMeds, doctors.ToArray());
    }

    public async Task<MedicineSummaryDto?> GetMedicineDetailAsync(int medicineId, CancellationToken ct = default)
    {
        if (medicineId <= 0) return null;
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        var allMeds = await LoadAllMedicinesAsync(conn, ct).ConfigureAwait(false);
        return allMeds.FirstOrDefault(m => m.Id == medicineId);
    }

    private static async Task<Dictionary<string, List<string>>> LoadSynonymLookupAsync(SqlConnection conn, CancellationToken ct)
    {
        var synByTerm = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        using var synCmd = conn.CreateCommand();
        synCmd.CommandText = """
            SELECT TuKhoaGoc, TuDongNghia
            FROM dbo.TuDongNghia
            WHERE IsActive = 1 AND LoaiDoiTuong IN ('General', 'Symptom');
            """;
        await using var r = await synCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await r.ReadAsync(ct).ConfigureAwait(false))
        {
            string goc = r.GetString(0).Trim();
            string dn = r.GetString(1).Trim();
            if (!synByTerm.TryGetValue(goc, out var list))
            {
                list = new List<string>();
                synByTerm[goc] = list;
            }
            if (!list.Contains(dn, StringComparer.OrdinalIgnoreCase))
                list.Add(dn);
        }
        return synByTerm;
    }

    private static async Task<List<SymptomDto>> LoadSymptomsListAsync(
        SqlConnection conn, Dictionary<string, List<string>> synByTerm, CancellationToken ct)
    {
        var symptoms = new List<SymptomDto>();
        using var symCmd = conn.CreateCommand();
        symCmd.CommandText = """
            SELECT s.SymptomID,
                   s.TenTrieuChung,
                   ISNULL(s.MoTa, N''),
                   ISNULL(s.MucNguyHiem, N'Thấp'),
                   ISNULL(s.HuongDanSoCuu, N''),
                   ISNULL(cat.TenDanhMuc, N'Hô hấp')
            FROM dbo.Symptoms s
            OUTER APPLY (
                SELECT TOP 1 c.TenDanhMuc
                FROM dbo.DiseaseSymptoms ds
                INNER JOIN dbo.Diseases d ON d.DiseaseID = ds.DiseaseID
                INNER JOIN dbo.Categories c ON c.CategoryID = d.CategoryID
                WHERE ds.SymptomID = s.SymptomID AND d.IsPublished = 1
                ORDER BY ds.MucDoLienQuan DESC, d.DiseaseID ASC
            ) cat
            WHERE s.IsActive = 1
            ORDER BY s.SymptomID ASC;
            """;
        await using var r = await symCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await r.ReadAsync(ct).ConfigureAwait(false))
        {
            string ten = r.GetString(1);
            string[] syns = synByTerm.TryGetValue(ten, out var sl) ? sl.ToArray() : Array.Empty<string>();
            symptoms.Add(new SymptomDto(
                r.GetInt32(0),
                MapCategoryNameToCode(r.GetString(5)),
                ten,
                r.GetString(2),
                MapSeverityDbToInt(r.GetString(3)),
                r.GetString(4),
                syns));
        }
        return symptoms;
    }

    private static async Task<(Dictionary<int, List<int>> Symptoms, Dictionary<int, List<int>> Medicines)> LoadDiseaseRelationsAsync(
        SqlConnection conn, CancellationToken ct)
    {
        var symptomMap = new Dictionary<int, List<int>>();
        using (var sCmd = conn.CreateCommand())
        {
            sCmd.CommandText = "SELECT DiseaseID, SymptomID FROM dbo.DiseaseSymptoms;";
            await using var sr = await sCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await sr.ReadAsync(ct).ConfigureAwait(false))
            {
                int did = sr.GetInt32(0);
                if (!symptomMap.TryGetValue(did, out var lst))
                {
                    lst = new List<int>();
                    symptomMap[did] = lst;
                }
                lst.Add(sr.GetInt32(1));
            }
        }

        var medicineMap = new Dictionary<int, List<int>>();
        using (var mCmd = conn.CreateCommand())
        {
            mCmd.CommandText = "SELECT DiseaseID, MedicineID FROM dbo.DiseaseMedicines;";
            await using var mr = await mCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await mr.ReadAsync(ct).ConfigureAwait(false))
            {
                int did = mr.GetInt32(0);
                if (!medicineMap.TryGetValue(did, out var lst))
                {
                    lst = new List<int>();
                    medicineMap[did] = lst;
                }
                lst.Add(mr.GetInt32(1));
            }
        }

        return (symptomMap, medicineMap);
    }

    private static async Task<List<MedicineSummaryDto>> LoadAllMedicinesAsync(SqlConnection conn, CancellationToken ct)
    {
        var medicines = new List<MedicineSummaryDto>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT MedicineID, TenThuoc, ISNULL(HoatChat, N''), ISNULL(DangBaoChe, N''),
                   ISNULL(ChiDinh, N''), ISNULL(ChongChiDinh, N''), ISNULL(CanhBao, N''),
                   CanKeDon, ISNULL(Nguon, N''), NgayTruyCap
            FROM dbo.Medicines
            WHERE IsActive = 1
            ORDER BY MedicineID ASC;
            """;
        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await r.ReadAsync(ct).ConfigureAwait(false))
        {
            string luuY = r.GetString(6);
            string nguon = r.GetString(8);
            string ngayTruyCap = r.IsDBNull(9) ? DateTime.Now.ToString("dd/MM/yyyy") : r.GetDateTime(9).ToString("dd/MM/yyyy");
            string[] diUngKeywords = string.IsNullOrWhiteSpace(luuY)
                ? Array.Empty<string>()
                : luuY.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            medicines.Add(new MedicineSummaryDto(
                r.GetInt32(0),
                r.GetString(1),
                r.GetString(2),
                r.GetString(3),
                r.GetString(4),
                r.GetString(5),
                luuY,
                r.GetBoolean(7),
                diUngKeywords,
                string.Empty,
                string.Empty,
                Array.Empty<string>(),
                nguon,
                ngayTruyCap,
                BuildRefLinks(nguon)));
        }
        return medicines;
    }

    private static async Task<List<DoctorDto>> LoadActiveDoctorsAsync(SqlConnection conn, CancellationToken ct)
    {
        var doctors = new List<DoctorDto>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT BacSiID, HoTen, ChuyenKhoa, ISNULL(HocVi, N''), ISNULL(BenhVien, N''),
                   ISNULL(SoDienThoai, ''), TrangThai, ISNULL(MoTa, N'')
            FROM dbo.BacSi
            WHERE IsActive = 1
            ORDER BY BacSiID ASC;
            """;
        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await r.ReadAsync(ct).ConfigureAwait(false))
        {
            string trangThai = r.GetString(6);
            doctors.Add(new DoctorDto(
                r.GetInt32(0),
                r.GetString(1),
                r.GetString(2),
                r.GetString(3),
                r.GetString(4),
                r.GetString(5),
                string.Empty,
                string.Equals(trangThai, "Sẵn sàng", StringComparison.OrdinalIgnoreCase),
                DateTime.Now.ToString("dd/MM/yyyy"),
                r.GetString(7),
                string.Empty,
                string.Empty,
                true,
                true,
                false,
                null));
        }
        return doctors;
    }

    private static ReferenceLinkDto[] BuildRefLinks(string? rawNguon)
    {
        if (string.IsNullOrWhiteSpace(rawNguon))
            return Array.Empty<ReferenceLinkDto>();

        string trimmed = rawNguon.Trim();
        return trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? new[] { new ReferenceLinkDto("Nguồn tham khảo", trimmed, "Chính thống") }
            : Array.Empty<ReferenceLinkDto>();
    }

    private static async Task<int> ResolveCategoryIdAsync(
        SqlConnection conn, SqlTransaction tx, string? categoryHint, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(categoryHint))
        {
            string hint = categoryHint.Trim();
            using var findCmd = conn.CreateCommand();
            findCmd.Transaction = tx;
            findCmd.CommandText = """
                SELECT TOP 1 CategoryID
                FROM dbo.Categories
                WHERE IsActive = 1
                  AND (TenDanhMuc = @Exact OR TenDanhMuc LIKE @Prefix)
                ORDER BY CASE WHEN TenDanhMuc = @Exact THEN 0 ELSE 1 END, CategoryID ASC;
                """;
            findCmd.Parameters.Add("@Exact", SqlDbType.NVarChar, 150).Value = Truncate(hint, 150)!;
            findCmd.Parameters.Add("@Prefix", SqlDbType.NVarChar, 150).Value = Truncate(hint, 100) + "%";
            object? found = await findCmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
            if (found is not null && found != DBNull.Value)
                return Convert.ToInt32(found);

            using var insertCmd = conn.CreateCommand();
            insertCmd.Transaction = tx;
            insertCmd.CommandText = """
                INSERT INTO dbo.Categories (TenDanhMuc, IsActive)
                OUTPUT INSERTED.CategoryID
                VALUES (@TenDanhMuc, 1);
                """;
            insertCmd.Parameters.Add("@TenDanhMuc", SqlDbType.NVarChar, 150).Value = Truncate(hint, 150)!;
            object? created = await insertCmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
            if (created is not null && created != DBNull.Value)
                return Convert.ToInt32(created);
        }

        using var fallbackCmd = conn.CreateCommand();
        fallbackCmd.Transaction = tx;
        fallbackCmd.CommandText = "SELECT TOP 1 CategoryID FROM dbo.Categories ORDER BY IsActive DESC, CategoryID ASC;";
        object? fallback = await fallbackCmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        if (fallback is not null && fallback != DBNull.Value)
            return Convert.ToInt32(fallback);

        using var seedCmd = conn.CreateCommand();
        seedCmd.Transaction = tx;
        seedCmd.CommandText = "INSERT INTO dbo.Categories (TenDanhMuc, IsActive) OUTPUT INSERTED.CategoryID VALUES (N'Hô hấp', 1);";
        return Convert.ToInt32(await seedCmd.ExecuteScalarAsync(ct).ConfigureAwait(false));
    }

    private static async Task UpsertSynonymsAsync(
        SqlConnection conn, SqlTransaction tx, string tenTrieuChung, string tuDongNghiaRaw, CancellationToken ct)
    {
        string goc = Truncate(tenTrieuChung.Trim(), 200)!;
        foreach (string part in tuDongNghiaRaw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string dn = Truncate(part, 200)!;
            if (string.IsNullOrWhiteSpace(dn)) continue;

            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = """
                IF NOT EXISTS (SELECT 1 FROM dbo.TuDongNghia WHERE TuKhoaGoc = @Goc AND TuDongNghia = @Dn)
                    INSERT INTO dbo.TuDongNghia (TuKhoaGoc, TuDongNghia, LoaiDoiTuong, IsActive)
                    VALUES (@Goc, @Dn, 'Symptom', 1);
                """;
            cmd.Parameters.Add("@Goc", SqlDbType.NVarChar, 200).Value = goc;
            cmd.Parameters.Add("@Dn", SqlDbType.NVarChar, 200).Value = dn;
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
    }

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
        using var auditCmd = conn.CreateCommand();
        auditCmd.Transaction = tx;
        auditCmd.CommandText = """
            INSERT INTO dbo.AuditLogs
                (UserID, HanhDong, TenBang, DoiTuongID, ThanhCong, ChiTiet, ClientIP)
            VALUES
                (@UserID, @HanhDong, @TenBang, @DoiTuongID, 1, @ChiTiet, @ClientIP);
            """;
        auditCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = actorUserId;
        auditCmd.Parameters.Add("@HanhDong", SqlDbType.NVarChar, 60).Value = Truncate(action, 60)!;
        auditCmd.Parameters.Add("@TenBang", SqlDbType.NVarChar, 128).Value = Truncate(tableName, 128)!;
        auditCmd.Parameters.Add("@DoiTuongID", SqlDbType.NVarChar, 128).Value = Truncate(targetId, 128)!;
        auditCmd.Parameters.Add("@ChiTiet", SqlDbType.NVarChar, 2000).Value = Truncate(detail, 2000) ?? string.Empty;
        auditCmd.Parameters.Add("@ClientIP", SqlDbType.VarChar, 45).Value =
            string.IsNullOrWhiteSpace(clientIp) ? DBNull.Value : Truncate(clientIp.Trim(), 45)!;
        await auditCmd.ExecuteNonQueryAsync();
    }

    private static string MapCategoryNameToCode(string? tenDanhMuc)
    {
        string norm = TextNormalizer.RemoveDiacritics(tenDanhMuc ?? string.Empty);
        if (norm.Contains("ho hap", StringComparison.Ordinal)) return "hohap";
        if (norm.Contains("tieu hoa", StringComparison.Ordinal) || norm.Contains("gan mat", StringComparison.Ordinal)) return "tieuhoa";
        if (norm.Contains("da lieu", StringComparison.Ordinal)) return "dalieu";
        if (norm.Contains("tim mach", StringComparison.Ordinal)) return "timmach";
        if (norm.Contains("than kinh", StringComparison.Ordinal) || norm.Contains("dot quy", StringComparison.Ordinal)) return "thankinh";
        if (norm.Contains("co xuong khop", StringComparison.Ordinal)) return "coxuongkhop";
        if (norm.Contains("toan than", StringComparison.Ordinal)) return "toanthan";
        return "hohap";
    }

    private static string NormalizeMucDoPhoBien(string? raw)
    {
        string s = (raw ?? string.Empty).Trim();
        return s switch
        {
            "Chưa xác định" or "Hiếm gặp" or "Ít gặp" or "Thường gặp" or "Rất thường gặp" => s,
            "Trung bình" => "Thường gặp",
            _ => "Thường gặp"
        };
    }

    private static int MapDiemPhoBien(string? mucDo) => mucDo switch
    {
        "Rất thường gặp" => 95,
        "Thường gặp" => 75,
        "Ít gặp" => 45,
        "Hiếm gặp" => 20,
        _ => 50
    };

    private static string NormalizeSeverityToDb(string? raw)
    {
        string s = (raw ?? string.Empty).Trim();
        return s switch
        {
            "Thấp" or "Trung bình" or "Cao" or "Khẩn cấp" => s,
            _ => "Thấp"
        };
    }

    private static string MapSeverityIntToDb(int level) => level switch
    {
        <= 0 => "Thấp",
        1 => "Trung bình",
        2 => "Cao",
        _ => "Khẩn cấp"
    };

    private static int MapSeverityDbToInt(string? dbVal) => (dbVal ?? string.Empty).Trim() switch
    {
        "Trung bình" => 1,
        "Cao" => 2,
        "Khẩn cấp" => 3,
        _ => 0
    };

    private static DateTime? ParseOptionalDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        string[] formats = ["dd/MM/yyyy", "yyyy-MM-dd", "d/M/yyyy", "yyyy/MM/dd"];
        if (DateTime.TryParseExact(raw.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return dt.Date;
        if (DateTime.TryParse(raw.Trim(), CultureInfo.GetCultureInfo("vi-VN"), DateTimeStyles.None, out dt))
            return dt.Date;
        return null;
    }

    private static string JsonStr(JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var p) && p.ValueKind == JsonValueKind.String
            ? (p.GetString()?.Trim() ?? string.Empty)
            : string.Empty;

    private static int JsonInt(JsonElement el, string prop, int fallback = 0) =>
        el.TryGetProperty(prop, out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out int v)
            ? v
            : fallback;

    private static bool JsonBool(JsonElement el, string prop, bool fallback = false) =>
        el.TryGetProperty(prop, out var p)
            ? (p.ValueKind == JsonValueKind.True ? true : p.ValueKind == JsonValueKind.False ? false : fallback)
            : fallback;

    private static string? NullIfBlank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static string? Truncate(string? s, int maxLen)
    {
        if (s is null) return null;
        return s.Length <= maxLen ? s : s[..maxLen];
    }
}
