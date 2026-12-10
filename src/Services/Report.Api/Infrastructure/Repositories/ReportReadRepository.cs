using System.Text;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Report.Api.Features.Shared;

namespace Report.Api.Infrastructure.Repositories;

/// <summary>
/// Read side of the report data (CQRS): Dapper with hand-written SQL returns flat DTOs quickly and supports
/// flexible filtering.
/// </summary>
public sealed class ReportReadRepository : IReportReadRepository
{
    private readonly string _conn;
    public ReportReadRepository(IConfiguration config)
    {
        _conn = config.GetConnectionString("ReportDb")
            ?? throw new InvalidOperationException("ConnectionStrings:ReportDb missing.");
    }

    // Whitelist of filterable and sortable columns. Names from the client are mapped to real column names
    // here and never concatenated into SQL, which prevents SQL injection.
    private static readonly Dictionary<string, string> ColumnMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["title"] = "r.Title",
        ["type"] = "r.Type",
        ["doctorId"] = "r.DoctorId",
        ["patientId"] = "r.PatientId",
        ["issuedAt"] = "r.IssuedAt",
        ["isConfidential"] = "r.IsConfidential"
    };

    public async Task<PagedResult<ReportListItemDto>> SearchAsync(
        Guid? patientId, Guid? doctorId, string? type,
        DateTime? fromUtc, DateTime? toUtc, string? query,
        Dictionary<string, string>? filters,
        string? sortBy, string sortDir,
        int page, int size, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        // Cap the page size so one request cannot pull the whole table.
        if (size is < 1 or > 200) size = 20;

        var sb = new StringBuilder("""
            SELECT r.Id, r.PatientId, r.DoctorId, r.AppointmentId,
                   r.Type, r.Title, r.Summary, r.FileName, r.MimeType,
                   r.SizeBytes, r.IsConfidential, r.IssuedAt, r.CreatedAt
            FROM Reports r
            WHERE 1 = 1
            """);
        var p = new DynamicParameters();

        if (patientId is not null) { sb.Append(" AND r.PatientId = @pid"); p.Add("pid", patientId); }
        if (doctorId is not null) { sb.Append(" AND r.DoctorId = @did"); p.Add("did", doctorId); }

        // The type arrives as text; an unknown value is simply ignored instead of causing an error.
        if (!string.IsNullOrWhiteSpace(type) && Enum.TryParse<Domain.ReportType>(type, true, out var t))
        {
            sb.Append(" AND r.Type = @ty");
            p.Add("ty", (int)t);
        }

        if (fromUtc is not null) { sb.Append(" AND r.IssuedAt >= @from"); p.Add("from", fromUtc); }
        if (toUtc is not null) { sb.Append(" AND r.IssuedAt < @to"); p.Add("to", toUtc); }

        if (!string.IsNullOrWhiteSpace(query))
        {
            sb.Append(" AND (r.Title LIKE @q OR r.Summary LIKE @q OR r.FileName LIKE @q)");
            // The search text is passed as a parameter, never pasted into the SQL.
            p.Add("q", $"%{query}%");
        }

        if (filters is { Count: > 0 })
        {
            foreach (var (col, val) in filters)
            {
                if (string.IsNullOrWhiteSpace(val)) continue;
                if (!ColumnMap.TryGetValue(col, out var dbCol)) continue;
                var name = $"f_{col}";
                sb.Append($" AND CAST({dbCol} AS NVARCHAR(400)) LIKE @{name}");
                p.Add(name, $"%{val}%");
            }
        }

        await using var conn = new SqlConnection(_conn);
        var total = await conn.ExecuteScalarAsync<int>(
            new CommandDefinition($"SELECT COUNT(1) FROM ({sb}) x", p, cancellationToken: ct));

        // Unknown sort columns fall back to the issue date (newest first).
        var sortCol = sortBy is not null && ColumnMap.TryGetValue(sortBy, out var sc) ? sc : "r.IssuedAt";
        var dir = sortDir.Equals("asc", StringComparison.OrdinalIgnoreCase) ? "ASC" : "DESC";
        sb.Append($" ORDER BY {sortCol} {dir} OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY");
        p.Add("skip", (page - 1) * size);
        p.Add("take", size);

        var items = (await conn.QueryAsync<ReportListItemDto>(
            new CommandDefinition(sb.ToString(), p, cancellationToken: ct))).ToList();

        return new PagedResult<ReportListItemDto>(items, total, page, size);
    }

    public async Task<ReportDetailDto?> GetDetailAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT r.Id, r.PatientId, r.DoctorId, r.AppointmentId,
                   r.Type, r.Title, r.Summary, r.BlobUrl, r.FileName, r.MimeType,
                   r.SizeBytes, r.IsConfidential,
                   r.IssuedAt, r.CreatedAt, r.UpdatedAt
            FROM Reports r WHERE r.Id = @id
            """;
        await using var conn = new SqlConnection(_conn);
        var detail = await conn.QueryFirstOrDefaultAsync<ReportDetailDto>(
            new CommandDefinition(sql, new { id }, cancellationToken: ct));
        if (detail is null) return null;

        const string presSql = """
            SELECT Id, Medicine, Dosage, Frequency, Duration, Instructions
            FROM Prescriptions WHERE ReportId = @id
            """;
        const string shareSql = """
            SELECT Id, SharedWithUserId, ExpiresAt, CreatedAt
            FROM ReportShares WHERE ReportId = @id
            """;

        detail.Prescriptions = (await conn.QueryAsync<PrescriptionDto>(
            new CommandDefinition(presSql, new { id }, cancellationToken: ct))).ToList();
        detail.Shares = (await conn.QueryAsync<ReportShareDto>(
            new CommandDefinition(shareSql, new { id }, cancellationToken: ct))).ToList();

        return detail;
    }
}