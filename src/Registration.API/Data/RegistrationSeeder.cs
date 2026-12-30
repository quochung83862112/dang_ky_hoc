using Microsoft.EntityFrameworkCore;
using Registration.API.Models;
using Shared.Contracts.SeedData;

namespace Registration.API.Data;

public static class RegistrationSeeder
{
    public static async Task InitializeAndSeedAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<RegistrationDbContext>();

        await dbContext.Database.MigrateAsync(cancellationToken);

        var existingCourseIds = await dbContext.Courses
            .Select(c => c.Id)
            .ToHashSetAsync(cancellationToken);

        var newCourses = SampleCatalog.Courses
            .Where(c => !existingCourseIds.Contains(c.Id))
            .Select(c => new Course
            {
                Id = c.Id,
                CourseCode = c.CourseCode,
                Name = c.Name,
                Credits = c.Credits,
                Description = c.Description,
                IsActive = true
            })
            .ToList();

        if (newCourses.Count > 0)
        {
            await dbContext.Courses.AddRangeAsync(newCourses, cancellationToken);
        }

        var existingStudentIds = await dbContext.Students
            .Select(s => s.Id)
            .ToHashSetAsync(cancellationToken);

        var newStudents = SampleCatalog.Students
            .Where(s => !existingStudentIds.Contains(s.Id))
            .Select(s => new Student
            {
                Id = s.Id,
                StudentCode = s.StudentCode,
                FullName = s.FullName,
                Email = s.Email
            })
            .ToList();

        if (newStudents.Count > 0)
        {
            await dbContext.Students.AddRangeAsync(newStudents, cancellationToken);
        }

        if (newCourses.Count > 0 || newStudents.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
