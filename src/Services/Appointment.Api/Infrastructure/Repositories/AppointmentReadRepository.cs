using System.Text;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Appointment.Api.Domain;
using Appointment.Api.Features.Shared;

namespace Appointment.Api.Infrastructure.Repositories;

/// <summary>
/// Read side of the appointment data (CQRS). It uses Dapper with hand-written SQL to return flat DTOs quickly
/// and to support flexible filtering and sorting without loading aggregates.
/// </summary>
public sealed class AppointmentReadRepository : IAppointmentReadRepository
{
    private readonly string _conn;
    public AppointmentReadRepository(IConfiguration config)
    {
        _conn = config.GetConnectionString("AppointmentDb")
            ?? throw new InvalidOperationException("ConnectionStrings:AppointmentDb missing.");
    }

    // Whitelist of filterable and sortable columns. Names from the client are mapped to real column names
    // here and never concatenated into SQL, which prevents SQL injection.
    private static readonly Dictionary<string, string> ColumnMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["appointmentNo"] = "a.AppointmentNo",
        ["doctorName"] = "a.DoctorNameSnapshot",
        ["patientFullName"] = "a.PatientFullName",
        ["scheduledAtUtc"] = "a.ScheduledAtUtc",
        ["status"] = "a.Status",
        ["type"] = "a.Type",
        ["consultationFee"] = "a.ConsultationFee"
    };

    public async Task<PagedResult<AppointmentListItemDto>> SearchAsync(
        Guid? filterPatientId, Guid? filterDoctorId, string? status, string? type,
        DateTime? fromUtc, DateTime? toUtc, string? query,
        Dictionary<string, string>? columnFilters,
        string? sortBy, string sortDir, int page, int size, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        // Cap the page size so one request cannot pull the whole table.
        if (size is < 1 or > 200) size = 20;

        // Build the query step by step: each filter adds a condition and a parameter, so only the filters the
        // user actually chose are applied.
        var sb = new StringBuilder("""
            SELECT a.Id, a.AppointmentNo, a.PatientId,a.PatientFullName, a.DoctorId, a.DoctorNameSnapshot,
                   a.ScheduledAtUtc, a.DurationMinutes, a.Type, a.Status,
                   a.ConsultationFee, a.CreatedAt
            FROM Appointments a
            WHERE 1 = 1
            """);
        var p = new DynamicParameters();

        if (filterPatientId is not null) { sb.Append(" AND a.PatientId = @pid"); p.Add("pid", filterPatientId); }
        if (filterDoctorId is not null) { sb.Append(" AND a.DoctorId = @did"); p.Add("did", filterDoctorId); }
        // Status and Type are stored as numbers; callers send the name ("Confirmed", "Video"). Comparing a name with
        // the number column made SQL Server fail with a conversion error (HTTP 500) whenever a filter was used.
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<AppointmentStatus>(status, true, out var st)) throw new ArgumentException("Unknown status '" + status + "'.");
            sb.Append(" AND a.Status = @st"); p.Add("st", (int)st);
        }
        if (!string.IsNullOrWhiteSpace(type))
        {
            if (!Enum.TryParse<AppointmentType>(type, true, out var ty)) throw new ArgumentException("Unknown type '" + type + "'.");
            sb.Append(" AND a.Type = @ty"); p.Add("ty", (int)ty);
        }
        if (fromUtc is not null) { sb.Append(" AND a.ScheduledAtUtc >= @from"); p.Add("from", fromUtc); }
        if (toUtc is not null) { sb.Append(" AND a.ScheduledAtUtc < @to"); p.Add("to", toUtc); }

        if (!string.IsNullOrWhiteSpace(query))
        {
            sb.Append("""
                 AND (a.AppointmentNo LIKE @q OR a.DoctorNameSnapshot LIKE @q
                      OR a.Reason LIKE @q)
                """);
            // The search text is passed as a parameter, never pasted into the SQL.
            p.Add("q", $"%{query}%");
        }

        if (columnFilters is { Count: > 0 })
        {
            foreach (var (col, val) in columnFilters)
            {
                if (string.IsNullOrWhiteSpace(val)) continue;
                if (!ColumnMap.TryGetValue(col, out var dbCol)) continue;
                var name = $"f_{col}";
                sb.Append($" AND CAST({dbCol} AS NVARCHAR(400)) LIKE @{name}");
                p.Add(name, $"%{val}%");
            }
        }

        // Count with the same filters before adding paging, so the UI can show the total number of pages.
        var total = await ScalarAsync<int>($"SELECT COUNT(1) FROM ({sb}) x", p, ct);

        // Unknown sort columns fall back to the scheduled time (newest first).
        var sortCol = sortBy is not null && ColumnMap.TryGetValue(sortBy, out var sc)
            ? sc : "a.ScheduledAtUtc";
        var dir = sortDir.Equals("asc", StringComparison.OrdinalIgnoreCase) ? "ASC" : "DESC";
        sb.Append($" ORDER BY {sortCol} {dir} OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY");
        p.Add("skip", (page - 1) * size);
        p.Add("take", size);

        var items = (await QueryAsync<AppointmentListItemDto>(sb.ToString(), p, ct)).ToList();
        return new PagedResult<AppointmentListItemDto>(items, total, page, size);
    }

    public async Task<AppointmentDetailDto?> GetDetailAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT a.Id, a.AppointmentNo, a.PatientId, a.PatientFullName, a.DoctorId, a.DoctorNameSnapshot,
                   a.ScheduledAtUtc, a.DurationMinutes, a.Type, a.Status, a.Reason, a.Notes,
                   a.ConsultationFee, a.CreatedAt, a.UpdatedAt
            FROM Appointments a WHERE a.Id = @id
            """;
        await using var conn = new SqlConnection(_conn);
        var detail = await conn.QueryFirstOrDefaultAsync<AppointmentDetailDto>(
            new CommandDefinition(sql, new { id }, cancellationToken: ct));
        if (detail is null) return null;

        const string histSql = """
            SELECT FromStatus, ToStatus, ChangedBy, Note, ChangedAt
            FROM AppointmentstatusHistory WHERE AppointmentId = @id ORDER BY ChangedAt
            """;
        detail.StatusHistory = (await conn.QueryAsync<StatusHistoryDto>(
            new CommandDefinition(histSql, new { id }, cancellationToken: ct))).ToList();
        return detail;
    }

    private async Task<T> ScalarAsync<T>(string sql, object? p, CancellationToken ct)
    {
        await using var c = new SqlConnection(_conn);
        return await c.ExecuteScalarAsync<T>(new CommandDefinition(sql, p, cancellationToken: ct));
    }

    private async Task<IEnumerable<T>> QueryAsync<T>(string sql, object? p, CancellationToken ct)
    {
        await using var c = new SqlConnection(_conn);
        return await c.QueryAsync<T>(new CommandDefinition(sql, p, cancellationToken: ct));
    }
}