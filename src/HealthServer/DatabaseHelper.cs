using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace HealthServer;

internal sealed class DatabaseHelper
{
    private readonly string _connectionString;

    public string ConnectionString => _connectionString;

    public DatabaseHelper()
    {
        using var configuration = new ConfigurationManager();
        configuration.SetBasePath(AppContext.BaseDirectory);
        configuration.AddJsonFile("appsettings.json", optional: false);

        var connectionString = configuration.GetConnectionString("HealthInfoDb");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Thiếu ConnectionStrings:HealthInfoDb trong appsettings.json.");
        }

        _connectionString = connectionString;
    }

    public SqlConnection CreateConnection()
    {
        return new SqlConnection(_connectionString);
    }

    public async Task WriteAuditLogAsync(
        int? userId,
        string action,
        string? tableName,
        string? targetId,
        string? detail,
        string? clientIp,
        bool success = true,
        CancellationToken ct = default)
    {
        string safeAction = string.IsNullOrWhiteSpace(action) ? "UNKNOWN" : action.Trim();
        if (safeAction.Length > 60) safeAction = safeAction[..60];

        string? safeTable = string.IsNullOrWhiteSpace(tableName) ? null : tableName.Trim();
        if (safeTable is { Length: > 128 }) safeTable = safeTable[..128];

        string? safeTarget = string.IsNullOrWhiteSpace(targetId) ? null : targetId.Trim();
        if (safeTarget is { Length: > 128 }) safeTarget = safeTarget[..128];

        string? safeDetail = string.IsNullOrWhiteSpace(detail) ? null : detail.Trim();
        if (safeDetail is { Length: > 2000 }) safeDetail = safeDetail[..2000];

        string? safeIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp.Trim();
        if (safeIp is { Length: > 45 }) safeIp = safeIp[..45];

        const string sql = """
            INSERT INTO dbo.AuditLogs
                (UserID, HanhDong, TenBang, DoiTuongID, ThanhCong, ChiTiet, ClientIP)
            VALUES
                (@UserID, @HanhDong, @TenBang, @DoiTuongID, @ThanhCong, @ChiTiet, @ClientIP);
            """;

        await using var conn = CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId.HasValue && userId.Value > 0 ? userId.Value : DBNull.Value;
        cmd.Parameters.Add("@HanhDong", SqlDbType.NVarChar, 60).Value = safeAction;
        cmd.Parameters.Add("@TenBang", SqlDbType.NVarChar, 128).Value = (object?)safeTable ?? DBNull.Value;
        cmd.Parameters.Add("@DoiTuongID", SqlDbType.NVarChar, 128).Value = (object?)safeTarget ?? DBNull.Value;
        cmd.Parameters.Add("@ThanhCong", SqlDbType.Bit).Value = success;
        cmd.Parameters.Add("@ChiTiet", SqlDbType.NVarChar, 2000).Value = (object?)safeDetail ?? DBNull.Value;
        cmd.Parameters.Add("@ClientIP", SqlDbType.VarChar, 45).Value = (object?)safeIp ?? DBNull.Value;

        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }
}