namespace Shared.Contracts.Events;

public static class RegistrationEventTypes
{
    public const string RegistrationCreated = "RegistrationCreated";
    public const string RegistrationCancelled = "RegistrationCancelled";
}

public static class RabbitMqConstants
{
    public const string ExchangeName = "course-registration.events";
    public const string CreatedRoutingKey = "registration.created";
    public const string CancelledRoutingKey = "registration.cancelled";
    public const string NotificationQueueName = "notification.registration-events";
    public const string AuditQueueName = "audit.registration-events";
}

public class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "admin";
    public string Password { get; set; } = "ChangeThisPassword";
    public string VirtualHost { get; set; } = "/";
    public string ExchangeName { get; set; } = RabbitMqConstants.ExchangeName;
}

public record RegistrationEvent(
    Guid EventId,
    string EventType,
    Guid RegistrationId,
    Guid StudentId,
    string StudentCode,
    string StudentName,
    Guid CourseId,
    string CourseCode,
    string CourseName,
    int Capacity,
    int RegisteredCount,
    int RemainingSlots,
    string Status,
    DateTimeOffset OccurredAt);

public record CourseCapacityChangedNotification(
    Guid CourseId,
    string CourseCode,
    string CourseName,
    int Capacity,
    int RegisteredCount,
    int RemainingSlots,
    string EventType,
    Guid RegistrationId,
    Guid StudentId,
    string StudentCode,
    string StudentName,
    string Status,
    DateTimeOffset OccurredAt);
