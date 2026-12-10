using System.Text;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Doctor.Api.Features.Shared;

namespace Doctor.Api.Infrastructure.Repositories;

/// <summary>
/// Read side of the doctor data (CQRS): Dapper with hand-written SQL returns flat DTOs quickly and supports
/// flexible search without loading aggregates.
/// </summary>
public sealed class DoctorReadRepository : IDoctorReadRepository
{
    private readonly string _conn;
    public DoctorReadRepository(IConfiguration config)
    {
        _conn = config.GetConnectionString("DoctorDb")
            ?? throw new InvalidOperationException("ConnectionStrings:DoctorDb missing.");
    }

    // Whitelist of filterable and sortable columns. Names from the client are mapped to real column names
    // here and never concatenated into SQL, which prevents SQL injection.
    private static readonly Dictionary<string, string> ColumnMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["firstName"] = "d.FirstName",
        ["lastName"] = "d.LastName",
        ["licenseNumber"] = "d.LicenseNumber",
        ["consultationFee"] = "d.ConsultationFee",
        ["rating"] = "d.Rating",
        ["isVerified"] = "d.IsVerified"
    };

    /// <summary>
    /// Builds the directory query from the filters the user chose. DISTINCT is needed because the join with
    /// specialties can repeat a doctor.
    /// </summary>
    public async Task<PagedResult<DoctorListItemDto>> SearchAsync(
        string? query, Guid? specialtyId, Dictionary<string, string>? columnFilters,
        string? sortBy, string sortDir, int page, int size, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        // Cap the page size so one request cannot pull the whole table.
        if (size is < 1 or > 200) size = 20;

        var sb = new StringBuilder("""
            SELECT DISTINCT d.Id, d.UserId, d.FirstName, d.LastName, d.LicenseNumber,
                   d.ConsultationFee, d.YearsExperience, d.IsVerified, d.Rating
            FROM Doctors d
            LEFT JOIN DoctorSpecialties ds ON ds.DoctorId = d.Id
            WHERE 1 = 1
            """);
        var p = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(query))
        {
            sb.Append("""
                 AND (d.FirstName LIKE @q OR d.LastName LIKE @q
                      OR d.LicenseNumber LIKE @q OR d.Bio LIKE @q)
                """);
            // The search text is passed as a parameter, never pasted into the SQL.
            p.Add("q", $"%{query}%");
        }

        if (specialtyId is not null)
        {
            sb.Append(" AND ds.SpecialtyId = @sid");
            p.Add("sid", specialtyId);
        }

        if (columnFilters is { Count: > 0 })
        {
            foreach (var (col, val) in columnFilters)
            {
                if (string.IsNullOrWhiteSpace(val)) continue;
                if (!ColumnMap.TryGetValue(col, out var dbCol)) continue;
                var name = $"f_{col}";
                sb.Append($" AND {dbCol} LIKE @{name}");
                p.Add(name, $"%{val}%");
            }
        }

        // Count with the same filters before adding paging, so the UI can show the total number of pages.
        var total = await ExecuteScalarAsync<int>(
            $"SELECT COUNT(1) FROM ({sb}) x", p, ct);

        // Unknown sort columns fall back to rating, so the best-rated doctors appear first.
        var sortCol = sortBy is not null && ColumnMap.TryGetValue(sortBy, out var sc)
            ? sc : "d.Rating";
        var dir = sortDir.Equals("desc", StringComparison.OrdinalIgnoreCase) ? "DESC" : "ASC";
        sb.Append($" ORDER BY {sortCol} {dir} OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY");
        p.Add("skip", (page - 1) * size);
        p.Add("take", size);

        var items = (await QueryAsync<DoctorListItemDto>(sb.ToString(), p, ct)).ToList();
        return new PagedResult<DoctorListItemDto>(items, total, page, size);
    }

    public async Task<DoctorDetailDto?> GetDetailAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT d.Id, d.UserId, d.FirstName, d.LastName, d.LicenseNumber, d.Bio,
                   d.ConsultationFee, d.YearsExperience, d.IsVerified, d.Rating,
                   d.CreatedAt, d.UpdatedAt
            FROM Doctors d WHERE d.Id = @id
            """;
        await using var conn = new SqlConnection(_conn);
        var doc = await conn.QueryFirstOrDefaultAsync<DoctorDetailDto>(new CommandDefinition(sql, new { id }, cancellationToken: ct));
        if (doc is null) return null;

        const string specSql = """
            SELECT s.Id, s.Name, s.Code FROM Specialties s
            INNER JOIN DoctorSpecialties ds ON ds.SpecialtyId = s.Id
            WHERE ds.DoctorId = @id
            """;
        const string slotSql = """
            SELECT Id, DayOfWeek, StartTime, EndTime, SlotMinutes, IsActive
            FROM AvailabilitySlots WHERE DoctorId = @id AND IsActive = 1
            """;

        doc.Specialties = (await conn.QueryAsync<SpecialtyDto>(new CommandDefinition(specSql, new { id }, cancellationToken: ct))).ToList();

        // Only active windows are loaded (the SQL filters on IsActive), so deactivated windows never reach patients.
        doc.Availability = (await conn.QueryAsync<AvailabilitySlotDto>(new CommandDefinition(slotSql, new { id }, cancellationToken: ct))).ToList();
        return doc;
    }
     
    private async Task<int> ExecuteScalarAsync<T>(string sql, object? p, CancellationToken ct)
    {
        await using var c = new SqlConnection(_conn);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition(sql, p, cancellationToken: ct));
    }

    private async Task<IEnumerable<T>> QueryAsync<T>(string sql, object? p, CancellationToken ct)
    {
        await using var c = new SqlConnection(_conn);
        return await c.QueryAsync<T>(new CommandDefinition(sql, p, cancellationToken: ct));
    }
}