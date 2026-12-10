using System.Text;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Payment.Api.Features.Shared;

namespace Payment.Api.Infrastructure.Repositories;

/// <summary>
/// Read side of the invoice data (CQRS): Dapper with hand-written SQL returns flat DTOs quickly and supports
/// flexible filtering.
/// </summary>
public sealed class InvoiceReadRepository : IInvoiceReadRepository
{
    private readonly string _conn;
    public InvoiceReadRepository(IConfiguration config)
    {
        _conn = config.GetConnectionString("PaymentDb")
            ?? throw new InvalidOperationException("ConnectionStrings:PaymentDb missing.");
    }

    // Whitelist of filterable and sortable columns. Names from the client are mapped to real column names
    // here and never concatenated into SQL, which prevents SQL injection.
    private static readonly Dictionary<string, string> ColumnMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["invoiceNo"] = "i.InvoiceNo",
        ["amount"] = "i.Amount",
        ["total"] = "i.Total",
        ["status"] = "i.Status",
        ["issuedAt"] = "i.IssuedAt"
    };

    public async Task<PagedResult<InvoiceListItemDto>> SearchAsync(
        Guid? patientId, string? status, DateTime? fromUtc, DateTime? toUtc,
        string? query, Dictionary<string, string>? filters,
        string? sortBy, string sortDir, int page, int size, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        // Cap the page size so one request cannot pull the whole table.
        if (size is < 1 or > 200) size = 20;

        var sb = new StringBuilder("""
            SELECT i.Id, i.InvoiceNo, i.AppointmentId, i.PatientId,
                   i.Amount, i.Tax, i.Total, i.Currency, i.Status,
                   i.IssuedAt, i.DueAt, i.CreatedAt
            FROM Invoices i
            WHERE 1 = 1
            """);
        var p = new DynamicParameters();

        if (patientId is not null) { sb.Append(" AND i.PatientId = @pid"); p.Add("pid", patientId); }
        if (!string.IsNullOrWhiteSpace(status)) { sb.Append(" AND i.Status = @st"); p.Add("st", status); }
        if (fromUtc is not null) { sb.Append(" AND i.IssuedAt >= @from"); p.Add("from", fromUtc); }
        if (toUtc is not null) { sb.Append(" AND i.IssuedAt < @to"); p.Add("to", toUtc); }

        if (!string.IsNullOrWhiteSpace(query))
        {
            sb.Append(" AND i.InvoiceNo LIKE @q");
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
        var sortCol = sortBy is not null && ColumnMap.TryGetValue(sortBy, out var sc) ? sc : "i.IssuedAt";
        var dir = sortDir.Equals("asc", StringComparison.OrdinalIgnoreCase) ? "ASC" : "DESC";
        sb.Append($" ORDER BY {sortCol} {dir} OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY");
        p.Add("skip", (page - 1) * size);
        p.Add("take", size);

        var items = (await conn.QueryAsync<InvoiceListItemDto>(
            new CommandDefinition(sb.ToString(), p, cancellationToken: ct))).ToList();

        return new PagedResult<InvoiceListItemDto>(items, total, page, size);
    }

    public async Task<InvoiceDetailDto?> GetDetailAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT i.Id, i.InvoiceNo, i.AppointmentId, i.PatientId,
                   i.Amount, i.Tax, i.Total, i.Currency, i.Status,
                   i.IssuedAt, i.DueAt, i.CreatedAt, i.UpdatedAt
            FROM Invoices i WHERE i.Id = @id
            """;
        await using var conn = new SqlConnection(_conn);
        var detail = await conn.QueryFirstOrDefaultAsync<InvoiceDetailDto>(
            new CommandDefinition(sql, new { id }, cancellationToken: ct));
        if (detail is null) return null;

        const string paySql = """
            SELECT Id, Gateway, GatewayRef, Amount, Currency, Status,
                   ProcessedAt, FailureReason
            FROM Payments WHERE InvoiceId = @id ORDER BY CreatedAt DESC
            """;
        detail.Payments = (await conn.QueryAsync<PaymentDto>(
            new CommandDefinition(paySql, new { id }, cancellationToken: ct))).ToList();
        return detail;
    }
}