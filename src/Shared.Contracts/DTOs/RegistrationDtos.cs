namespace Shared.Contracts.DTOs;

public record CourseDto(
    Guid Id,
    string CourseCode,
    string Name,
    int Credits,
    string? Description,
    bool IsActive,
    int Capacity,
    int RegisteredCount,
    int RemainingSlots);

public record StudentDto(
    Guid Id,
    string StudentCode,
    string FullName,
    string Email);

public record CreateRegistrationRequest(
    Guid StudentId,
    Guid CourseId);

public record RegistrationDto(
    Guid Id,
    Guid StudentId,
    string StudentCode,
    string StudentName,
    Guid CourseId,
    string CourseCode,
    string CourseName,
    int Credits,
    string Status,
    DateTimeOffset RegisteredAt,
    DateTimeOffset? CancelledAt,
    int? Capacity,
    int? RegisteredCount,
    int? RemainingSlots);
