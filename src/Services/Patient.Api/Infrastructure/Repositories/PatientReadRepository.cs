using System.Data;
using System.Text;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Patient.Api.Features.Shared;

namespace Patient.Api.Infrastructure.Repositories;

/// <summary>
/// Read side of the patient data (CQRS): Dapper with hand-written SQL returns flat DTOs quickly and supports
/// flexible search without loading aggregates.
/// </summary>
public sealed class PatientReadRepository : IPatientReadRepository
{
    private readonly string _connectionString;

    public PatientReadRepository(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("PatientDb")
            ?? throw new InvalidOperationException("ConnectionStrings:PatientDb missing.");
    }

    // Whitelist of filterable and sortable columns. Names from the client are mapped to real column names
    // here and never concatenated into SQL, which prevents SQL injection.
    private static readonly Dictionary<string, string> ColumnMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["firstName"] = "p.FirstName",
        ["lastName"] = "p.LastName",
        ["phone"] = "p.Phone",
        ["gender"] = "p.Gender",
        ["bloodGroup"] = "p.BloodGroup",
        ["createdAt"] = "p.CreatedAt"
    };

    public async Task<PagedResult<PatientListItemDto>> SearchAsync(
        string? query,
        Dictionary<string, string>? columnFilters,
        string? sortBy,
        string sortDir,
        int page,
        int size,
        CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        // Cap the page size so one request cannot pull the whole table.
        if (size is < 1 or > 200) size = 20;

        var sb = new StringBuilder("""
            SELECT p.Id, p.UserId, p.FirstName, p.LastName, p.Dob,
                   p.Gender, p.BloodGroup, p.Phone, p.CreatedAt
            FROM Patients p
            WHERE 1 = 1
            """);

        var p = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(query))
        {
            sb.Append("""
                 AND (p.FirstName LIKE @q OR p.LastName LIKE @q
                      OR p.Phone LIKE @q OR p.BloodGroup LIKE @q)
                """);
            // The search text is passed as a parameter, never pasted into the SQL.
            p.Add("q", $"%{query}%");
        }

        if (columnFilters is { Count: > 0 })
        {
            foreach (var (col, value) in columnFilters)
            {
                if (string.IsNullOrWhiteSpace(value)) continue;
                if (!ColumnMap.TryGetValue(col, out var dbCol)) continue;

                var paramName = $"f_{col}";
                sb.Append($" AND {dbCol} LIKE @{paramName}");
                p.Add(paramName, $"%{value}%");
            }
        }

        // Count with the same filters before adding paging, so the UI can show the total number of pages.
        var countSql = "SELECT COUNT(1) FROM (" + sb + ") x";
        var total = await ExecuteScalarAsync<int>(countSql, p, ct);

        // Unknown sort columns fall back to the creation date.
        var sortColumn = sortBy is not null && ColumnMap.TryGetValue(sortBy, out var sc)
            ? sc
            : "p.CreatedAt";
        var direction = sortDir.Equals("desc", StringComparison.OrdinalIgnoreCase) ? "DESC" : "ASC";

        sb.Append($" ORDER BY {sortColumn} {direction} OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY");
        p.Add("skip", (page - 1) * size);
        p.Add("take", size);

        var items = (await QueryAsync<PatientListItemDto>(sb.ToString(), p, ct)).ToList();

        return new PagedResult<PatientListItemDto>(items, total, page, size);
    }

    public async Task<PatientDetailDto?> GetDetailAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT p.Id, p.UserId, p.FirstName, p.LastName, p.Dob,
                   p.Gender, p.BloodGroup, p.Phone, p.Address,
                   p.EmergencyContactName, p.EmergencyContactPhone,
                   p.InsuranceProvider, p.InsuranceNumber,
                   p.CreatedAt, p.UpdatedAt
            FROM Patients p
            WHERE p.Id = @id
            """;

        await using var conn = new SqlConnection(_connectionString);
        var detail = await conn.QueryFirstOrDefaultAsync<PatientDetailDto>(
            new CommandDefinition(sql, new { id }, cancellationToken: ct));

        if (detail is null) return null;

        const string historySql = """
            SELECT Condition, DiagnosedOn, Notes
            FROM MedicalHistories WHERE PatientId = @id ORDER BY DiagnosedOn DESC
            """;
        const string allergySql = """
            SELECT Allergen, Severity, Reaction
            FROM Allergies WHERE PatientId = @id
            """;

        detail.MedicalHistory = (await conn.QueryAsync<MedicalHistoryDto>(
            new CommandDefinition(historySql, new { id }, cancellationToken: ct))).ToList();
        detail.Allergies = (await conn.QueryAsync<AllergyDto>(
            new CommandDefinition(allergySql, new { id }, cancellationToken: ct))).ToList();

        return detail;
    }

    /// <summary>
    /// Two steps: find the profile id for the user account, then reuse the normal detail query.
    /// </summary>
    public async Task<PatientDetailDto?>GetDetailByUserIdAsync(Guid userId, CancellationToken ct = default)
    {
        const string sql = "SELECT Id FROM Patients WHERE UserId = @userId";
        await using var conn = new SqlConnection(_connectionString);
        var id = await conn.QueryFirstOrDefaultAsync<Guid?>(
            new CommandDefinition(sql, new { userId }, cancellationToken: ct));

        return id is null ? null : await GetDetailAsync(id.Value, ct);
    }

    private async Task<int> ExecuteScalarAsync<T>(string sql, object? p, CancellationToken ct)
    {
        await using var conn = new SqlConnection(_connectionString);
        return await conn.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, p, cancellationToken: ct));
    }

    private async Task<IEnumerable<T>> QueryAsync<T>(string sql, object? p, CancellationToken ct)
    {
        await using var conn = new SqlConnection(_connectionString);
        return await conn.QueryAsync<T>(new CommandDefinition(sql, p, cancellationToken: ct));
    }
}