using Microsoft.EntityFrameworkCore;
using Shared.Contracts.SeedData;
using CourseCapacityEntity = CourseCapacity.Service.Models.CourseCapacity;

namespace CourseCapacity.Service.Data;

public static class CapacitySeeder
{
    public static async Task InitializeAndSeedAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CapacityDbContext>();

        await dbContext.Database.MigrateAsync(cancellationToken);

        var existingIds = await dbContext.CourseCapacities
            .Select(x => x.CourseId)
            .ToHashSetAsync(cancellationToken);

        var newCapacities = SampleCatalog.Courses
            .Where(c => !existingIds.Contains(c.Id))
            .Select(c => new CourseCapacityEntity
            {
                CourseId = c.Id,
                Capacity = c.DefaultCapacity,
                RegisteredCount = 0
            })
            .ToList();

        if (newCapacities.Count > 0)
        {
            await dbContext.CourseCapacities.AddRangeAsync(newCapacities, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
