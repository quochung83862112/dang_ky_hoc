using System.Data;
using CourseCapacity.Service.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CourseCapacity.Service.Services;

public class EfCoreCapacityStore : ICapacityStore
{
    private readonly CapacityDbContext _dbContext;

    public EfCoreCapacityStore(CapacityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CapacitySnapshot?> GetAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.CourseCapacities
            .AsNoTracking()
            .Where(x => x.CourseId == courseId)
            .Select(x => new CapacitySnapshot(x.CourseId, x.Capacity, x.RegisteredCount))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CapacitySnapshot>> GetAllAsync(
        IReadOnlyCollection<Guid>? courseIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.CourseCapacities.AsNoTracking();

        if (courseIds is { Count: > 0 })
        {
            query = query.Where(x => courseIds.Contains(x.CourseId));
        }

        return await query
            .Select(x => new CapacitySnapshot(x.CourseId, x.Capacity, x.RegisteredCount))
            .ToListAsync(cancellationToken);
    }

    public async Task<CapacityMutationResult> TryReserveSlotAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE "CourseCapacities"
            SET "RegisteredCount" = "RegisteredCount" + 1
            WHERE "CourseId" = @courseId AND "RegisteredCount" < "Capacity"
            RETURNING "Capacity", "RegisteredCount";
            """;

        var updated = await ExecuteAtomicUpdateAsync(sql, courseId, cancellationToken);
        if (updated is not null)
        {
            return new CapacityMutationResult(
                true,
                CapacityMutationError.None,
                "Slot reserved.",
                updated);
        }

        var current = await GetAsync(courseId, cancellationToken);
        if (current is null)
        {
            return new CapacityMutationResult(
                false,
                CapacityMutationError.CourseNotFound,
                $"Course capacity record not found for course {courseId}.",
                null);
        }

        return new CapacityMutationResult(
            false,
            CapacityMutationError.CourseFull,
            "Course has reached full capacity.",
            current);
    }

    public async Task<CapacityMutationResult> TryReleaseSlotAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE "CourseCapacities"
            SET "RegisteredCount" = "RegisteredCount" - 1
            WHERE "CourseId" = @courseId AND "RegisteredCount" > 0
            RETURNING "Capacity", "RegisteredCount";
            """;

        var updated = await ExecuteAtomicUpdateAsync(sql, courseId, cancellationToken);
        if (updated is not null)
        {
            return new CapacityMutationResult(
                true,
                CapacityMutationError.None,
                "Slot released.",
                updated);
        }

        var current = await GetAsync(courseId, cancellationToken);
        if (current is null)
        {
            return new CapacityMutationResult(
                false,
                CapacityMutationError.CourseNotFound,
                $"Course capacity record not found for course {courseId}.",
                null);
        }

        return new CapacityMutationResult(
            false,
            CapacityMutationError.NoReservedSlots,
            "Course currently has no reserved slots to release.",
            current);
    }

    private async Task<CapacitySnapshot?> ExecuteAtomicUpdateAsync(
        string sql,
        Guid courseId,
        CancellationToken cancellationToken)
    {
        var connection = _dbContext.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;

        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.Parameters.Add(new NpgsqlParameter("courseId", courseId));

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            var capacity = reader.GetInt32(0);
            var registeredCount = reader.GetInt32(1);
            return new CapacitySnapshot(courseId, capacity, registeredCount);
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }
}
