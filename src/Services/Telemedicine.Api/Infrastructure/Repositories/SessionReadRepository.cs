using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Telemedicine.Api.Features.Shared;

namespace Telemedicine.Api.Infrastructure.Repositories;

/// <summary>
/// Read side of the session data (CQRS): Dapper with hand-written SQL returns flat DTOs quickly.
/// </summary>
public sealed class SessionReadRepository : ISessionReadRepository
{
    private readonly string _conn;
    public SessionReadRepository(IConfiguration config)
    {
        _conn = config.GetConnectionString("TelemedDb")
            ?? throw new InvalidOperationException("ConnectionStrings:TelemedDb missing.");
    }

    public async Task<SessionDto?> GetDetailAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, AppointmentId, RoomName, PatientId, DoctorId,
                   Status, Provider, RecordingUrl, RecordingEnabled,
                   CreatedAt, StartedAt, EndedAt
            FROM TelemedSessions WHERE Id = @id
            """;
        await using var c = new SqlConnection(_conn);
        return await c.QueryFirstOrDefaultAsync<SessionDto>(
            new CommandDefinition(sql, new { id }, cancellationToken: ct));
    }

    public async Task<PagedResult<SessionListItemDto>> ListForUserAsync(
        Guid userId, string role, int page, int size, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        // Cap the page size so one request cannot pull the whole table.
        if (size is < 1 or > 200) size = 20;

        // The column name is chosen from two fixed literals, never from client text, so it is safe to place
        // in the SQL. Doctors see sessions where they are the doctor, everyone else where they are the
        // patient.
        var column = role == "Doctor" ? "DoctorId" : "PatientId";
        var sql = $"""
            SELECT Id, AppointmentId, RoomName, PatientId, DoctorId,
                   Status, Provider, CreatedAt, StartedAt, EndedAt
            FROM TelemedSessions
            WHERE {column} = @userId
            ORDER BY CreatedAt DESC
            OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY
            """;
        var countSql = $"SELECT COUNT(1) FROM TelemedSessions WHERE {column} = @userId";

        await using var c = new SqlConnection(_conn);
        var items = (await c.QueryAsync<SessionListItemDto>(
            new CommandDefinition(sql, new { userId, skip = (page - 1) * size, take = size },
                cancellationToken: ct))).ToList();

        var total = await c.ExecuteScalarAsync<int>(
            new CommandDefinition(countSql, new { userId }, cancellationToken: ct));

        return new PagedResult<SessionListItemDto>(items, total, page, size);
    }
}