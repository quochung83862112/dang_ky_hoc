using Microsoft.EntityFrameworkCore;
using Npgsql;
using Registration.API.Data;
using Registration.API.Models;
using Shared.Contracts.DTOs;
using Shared.Contracts.Events;
using RegistrationEntity = Registration.API.Models.Registration;

namespace Registration.API.Services;

public enum OperationErrorKind
{
    None = 0,
    NotFound = 1,
    Conflict = 2,
    Validation = 3,
    UpstreamUnavailable = 4
}

public record OperationResult<T>(
    bool Success,
    T? Value,
    OperationErrorKind ErrorKind,
    string? ErrorMessage)
{
    public static OperationResult<T> Ok(T value) =>
        new(true, value, OperationErrorKind.None, null);

    public static OperationResult<T> Fail(OperationErrorKind kind, string message) =>
        new(false, default, kind, message);
}

public interface IRegistrationService
{
    Task<IReadOnlyList<CourseDto>> GetCoursesAsync(CancellationToken cancellationToken = default);

    Task<CourseDto?> GetCourseByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<OperationResult<RegistrationDto>> RegisterAsync(
        CreateRegistrationRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult<RegistrationDto>> CancelRegistrationAsync(
        Guid registrationId,
        CancellationToken cancellationToken = default);

    Task<OperationResult<IReadOnlyList<RegistrationDto>>> GetStudentRegistrationsAsync(
        Guid studentId,
        bool includeCancelled = false,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentDto>> GetStudentsAsync(CancellationToken cancellationToken = default);
}

public class RegistrationService : IRegistrationService
{
    private readonly RegistrationDbContext _dbContext;
    private readonly ICourseCapacityClient _capacityClient;
    private readonly IRegistrationEventPublisher _eventPublisher;
    private readonly ILogger<RegistrationService> _logger;

    public RegistrationService(
        RegistrationDbContext dbContext,
        ICourseCapacityClient capacityClient,
        IRegistrationEventPublisher eventPublisher,
        ILogger<RegistrationService> logger)
    {
        _dbContext = dbContext;
        _capacityClient = capacityClient;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task<IReadOnlyList<CourseDto>> GetCoursesAsync(CancellationToken cancellationToken = default)
    {
        var courses = await _dbContext.Courses
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.CourseCode)
            .ToListAsync(cancellationToken);

        if (courses.Count == 0)
        {
            return [];
        }

        var courseIds = courses.Select(c => c.Id).ToList();
        var capacities = await _capacityClient.GetAllCapacitiesAsync(courseIds, cancellationToken);

        return courses
            .Select(course =>
            {
                capacities.TryGetValue(course.Id, out var cap);
                return new CourseDto(
                    course.Id,
                    course.CourseCode,
                    course.Name,
                    course.Credits,
                    course.Description,
                    course.IsActive,
                    cap?.Capacity ?? 0,
                    cap?.RegisteredCount ?? 0,
                    cap?.RemainingSlots ?? 0);
            })
            .ToList();
    }

    public async Task<CourseDto?> GetCourseByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var course = await _dbContext.Courses
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (course is null)
        {
            return null;
        }

        var cap = await _capacityClient.CheckCapacityAsync(course.Id, cancellationToken);
        return new CourseDto(
            course.Id,
            course.CourseCode,
            course.Name,
            course.Credits,
            course.Description,
            course.IsActive,
            cap.Found ? cap.Capacity : 0,
            cap.Found ? cap.RegisteredCount : 0,
            cap.Found ? cap.RemainingSlots : 0);
    }

    public async Task<OperationResult<RegistrationDto>> RegisterAsync(
        CreateRegistrationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.StudentId == Guid.Empty || request.CourseId == Guid.Empty)
        {
            return OperationResult<RegistrationDto>.Fail(
                OperationErrorKind.Validation,
                "StudentId and CourseId must be valid non-empty GUIDs.");
        }

        var student = await _dbContext.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.StudentId, cancellationToken);

        if (student is null)
        {
            return OperationResult<RegistrationDto>.Fail(
                OperationErrorKind.NotFound,
                $"Không tìm thấy sinh viên {request.StudentId}.");
        }

        var course = await _dbContext.Courses
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken);

        if (course is null)
        {
            return OperationResult<RegistrationDto>.Fail(
                OperationErrorKind.NotFound,
                $"Không tìm thấy lớp học phần {request.CourseId}.");
        }

        if (!course.IsActive)
        {
            return OperationResult<RegistrationDto>.Fail(
                OperationErrorKind.Conflict,
                $"Lớp học phần {course.CourseCode} hiện không mở đăng ký.");
        }

        var alreadyRegistered = await _dbContext.Registrations
            .AnyAsync(
                r => r.StudentId == request.StudentId
                     && r.CourseId == request.CourseId
                     && r.Status == RegistrationStatus.Registered,
                cancellationToken);

        if (alreadyRegistered)
        {
            return OperationResult<RegistrationDto>.Fail(
                OperationErrorKind.Conflict,
                $"Sinh viên {student.StudentCode} đã đăng ký lớp học phần {course.CourseCode} rồi.");
        }

        var capacityCheck = await _capacityClient.CheckCapacityAsync(course.Id, cancellationToken);
        if (!capacityCheck.Found)
        {
            return OperationResult<RegistrationDto>.Fail(
                OperationErrorKind.NotFound,
                $"Không tìm thấy thông tin sức chứa cho lớp {course.CourseCode}.");
        }

        if (!capacityCheck.HasAvailableSlot)
        {
            return OperationResult<RegistrationDto>.Fail(
                OperationErrorKind.Conflict,
                $"Lớp học phần {course.CourseCode} đã đủ chỗ ({capacityCheck.RegisteredCount}/{capacityCheck.Capacity}).");
        }

        var reserveResult = await _capacityClient.ReserveSlotAsync(course.Id, cancellationToken);
        if (!reserveResult.Success)
        {
            if (reserveResult.IsNotFound)
            {
                return OperationResult<RegistrationDto>.Fail(
                    OperationErrorKind.NotFound,
                    reserveResult.Message);
            }

            return OperationResult<RegistrationDto>.Fail(
                OperationErrorKind.Conflict,
                reserveResult.IsCourseFull
                    ? $"Lớp học phần {course.CourseCode} đã đủ chỗ."
                    : reserveResult.Message);
        }

        var now = DateTimeOffset.UtcNow;
        var entity = new RegistrationEntity
        {
            Id = Guid.NewGuid(),
            StudentId = student.Id,
            CourseId = course.Id,
            Status = RegistrationStatus.Registered,
            RegisteredAt = now
        };

        try
        {
            _dbContext.Registrations.Add(entity);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            await CompensateReleaseSlotAsync(course.Id);
            return OperationResult<RegistrationDto>.Fail(
                OperationErrorKind.Conflict,
                $"Sinh viên {student.StudentCode} đã đăng ký lớp học phần {course.CourseCode} rồi.");
        }
        catch
        {
            await CompensateReleaseSlotAsync(course.Id);
            throw;
        }

        var registrationEvent = new RegistrationEvent(
            EventId: Guid.NewGuid(),
            EventType: RegistrationEventTypes.RegistrationCreated,
            RegistrationId: entity.Id,
            StudentId: student.Id,
            StudentCode: student.StudentCode,
            StudentName: student.FullName,
            CourseId: course.Id,
            CourseCode: course.CourseCode,
            CourseName: course.Name,
            Capacity: reserveResult.Capacity,
            RegisteredCount: reserveResult.RegisteredCount,
            RemainingSlots: reserveResult.RemainingSlots,
            Status: RegistrationStatus.Registered.ToString(),
            OccurredAt: now);

        await TryPublishEventAsync(registrationEvent, cancellationToken);

        return OperationResult<RegistrationDto>.Ok(ToDto(
            entity,
            student,
            course,
            reserveResult.Capacity,
            reserveResult.RegisteredCount,
            reserveResult.RemainingSlots));
    }

    public async Task<OperationResult<RegistrationDto>> CancelRegistrationAsync(
        Guid registrationId,
        CancellationToken cancellationToken = default)
    {
        var registration = await _dbContext.Registrations
            .Include(r => r.Student)
            .Include(r => r.Course)
            .FirstOrDefaultAsync(r => r.Id == registrationId, cancellationToken);

        if (registration is null)
        {
            return OperationResult<RegistrationDto>.Fail(
                OperationErrorKind.NotFound,
                $"Không tìm thấy đăng ký {registrationId}.");
        }

        if (registration.Status == RegistrationStatus.Cancelled)
        {
            return OperationResult<RegistrationDto>.Fail(
                OperationErrorKind.Conflict,
                "Đăng ký này đã được hủy trước đó.");
        }

        var now = DateTimeOffset.UtcNow;

        await using var transaction = _dbContext.Database.IsRelational()
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        registration.Status = RegistrationStatus.Cancelled;
        registration.CancelledAt = now;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var releaseResult = await _capacityClient.ReleaseSlotAsync(registration.CourseId, cancellationToken);
        if (!releaseResult.Success)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            else
            {
                registration.Status = RegistrationStatus.Registered;
                registration.CancelledAt = null;
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            return OperationResult<RegistrationDto>.Fail(
                releaseResult.IsNotFound ? OperationErrorKind.NotFound : OperationErrorKind.Conflict,
                releaseResult.Message);
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        var registrationEvent = new RegistrationEvent(
            EventId: Guid.NewGuid(),
            EventType: RegistrationEventTypes.RegistrationCancelled,
            RegistrationId: registration.Id,
            StudentId: registration.StudentId,
            StudentCode: registration.Student.StudentCode,
            StudentName: registration.Student.FullName,
            CourseId: registration.CourseId,
            CourseCode: registration.Course.CourseCode,
            CourseName: registration.Course.Name,
            Capacity: releaseResult.Capacity,
            RegisteredCount: releaseResult.RegisteredCount,
            RemainingSlots: releaseResult.RemainingSlots,
            Status: RegistrationStatus.Cancelled.ToString(),
            OccurredAt: now);

        await TryPublishEventAsync(registrationEvent, cancellationToken);

        return OperationResult<RegistrationDto>.Ok(ToDto(
            registration,
            registration.Student,
            registration.Course,
            releaseResult.Capacity,
            releaseResult.RegisteredCount,
            releaseResult.RemainingSlots));
    }

    public async Task<OperationResult<IReadOnlyList<RegistrationDto>>> GetStudentRegistrationsAsync(
        Guid studentId,
        bool includeCancelled = false,
        CancellationToken cancellationToken = default)
    {
        var studentExists = await _dbContext.Students
            .AsNoTracking()
            .AnyAsync(s => s.Id == studentId, cancellationToken);

        if (!studentExists)
        {
            return OperationResult<IReadOnlyList<RegistrationDto>>.Fail(
                OperationErrorKind.NotFound,
                $"Không tìm thấy sinh viên {studentId}.");
        }

        var query = _dbContext.Registrations
            .AsNoTracking()
            .Include(r => r.Student)
            .Include(r => r.Course)
            .Where(r => r.StudentId == studentId);

        if (!includeCancelled)
        {
            query = query.Where(r => r.Status == RegistrationStatus.Registered);
        }

        var registrations = await query
            .OrderByDescending(r => r.RegisteredAt)
            .ToListAsync(cancellationToken);

        if (registrations.Count == 0)
        {
            return OperationResult<IReadOnlyList<RegistrationDto>>.Ok([]);
        }

        var courseIds = registrations.Select(r => r.CourseId).Distinct().ToList();
        var capacities = await _capacityClient.GetAllCapacitiesAsync(courseIds, cancellationToken);

        var dtos = registrations
            .Select(r =>
            {
                capacities.TryGetValue(r.CourseId, out var cap);
                return ToDto(
                    r,
                    r.Student,
                    r.Course,
                    cap?.Capacity,
                    cap?.RegisteredCount,
                    cap?.RemainingSlots);
            })
            .ToList();

        return OperationResult<IReadOnlyList<RegistrationDto>>.Ok(dtos);
    }

    public async Task<IReadOnlyList<StudentDto>> GetStudentsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Students
            .AsNoTracking()
            .OrderBy(s => s.StudentCode)
            .Select(s => new StudentDto(s.Id, s.StudentCode, s.FullName, s.Email))
            .ToListAsync(cancellationToken);
    }

    private async Task CompensateReleaseSlotAsync(Guid courseId)
    {
        try
        {
            await _capacityClient.ReleaseSlotAsync(courseId, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to compensate ReleaseSlot for Course {CourseId}", courseId);
        }
    }

    private async Task TryPublishEventAsync(
        RegistrationEvent registrationEvent,
        CancellationToken cancellationToken)
    {
        try
        {
            await _eventPublisher.PublishAsync(registrationEvent, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to publish {EventType} for Registration {RegistrationId} to RabbitMQ.",
                registrationEvent.EventType,
                registrationEvent.RegistrationId);
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation;
    }

    private static RegistrationDto ToDto(
        RegistrationEntity registration,
        Student student,
        Course course,
        int? capacity,
        int? registeredCount,
        int? remainingSlots) => new(
            registration.Id,
            registration.StudentId,
            student.StudentCode,
            student.FullName,
            registration.CourseId,
            course.CourseCode,
            course.Name,
            course.Credits,
            registration.Status.ToString(),
            registration.RegisteredAt,
            registration.CancelledAt,
            capacity,
            registeredCount,
            remainingSlots);
}
