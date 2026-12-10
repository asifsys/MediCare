using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Notification.Api.Features.Shared;

namespace Notification.Api.Infrastructure.Repositories;

/// <summary>
/// Read side of the notification data (CQRS): Dapper with hand-written SQL returns flat DTOs quickly for the
/// inbox and the unread badge.
/// </summary>
public sealed class NotificationReadRepository : INotificationReadRepository
{
    private readonly string _conn;
    public NotificationReadRepository(IConfiguration config)
    {
        _conn = config.GetConnectionString("NotificationDb")
            ?? throw new InvalidOperationException("ConnectionStrings:NotificationDb missing.");
    }

    public async Task<PagedResult<NotificationDto>> GetForUserAsync(
        Guid userId, bool unreadOnly, int page, int size, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        // Cap the page size so one request cannot pull the whole table.
        if (size is < 1 or > 200) size = 20;

        // The only text added to the SQL is a fixed condition chosen by a boolean, never client text; every
        // value is a parameter.
        var sql = """
            SELECT Id, UserId, Title, Body, Category, DeepLink,
                   IsRead, CreatedAt, ReadAt
            FROM Notifications
            WHERE UserId = @userId
            """ + (unreadOnly ? " AND IsRead = 0" : "") + """
             ORDER BY CreatedAt DESC
            OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY
            """;

        var countSql = """
            SELECT COUNT(1) FROM Notifications
            WHERE UserId = @userId
            """ + (unreadOnly ? " AND IsRead = 0" : "");

        await using var conn = new SqlConnection(_conn);
        var items = (await conn.QueryAsync<NotificationDto>(
            new CommandDefinition(sql, new
            {
                userId,
                skip = (page - 1) * size,
                take = size
            }, cancellationToken: ct))).ToList();

        var total = await conn.ExecuteScalarAsync<int>(
            new CommandDefinition(countSql, new { userId }, cancellationToken: ct));

        return new PagedResult<NotificationDto>(items, total, page, size);
    }

    public async Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct = default)
    {
        const string sql = "SELECT COUNT(1) FROM Notifications WHERE UserId = @userId AND IsRead = 0";
        await using var conn = new SqlConnection(_conn);
        return await conn.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, new { userId }, cancellationToken: ct));
    }
}