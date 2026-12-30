using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Notification.Service.Hubs;
using Shared.Contracts.Events;

namespace Notification.Service.Services;

public interface IRegistrationNotificationDispatcher
{
    Task DispatchAsync(
        CourseCapacityChangedNotification notification,
        CancellationToken cancellationToken = default);
}

public class SignalRNotificationDispatcher : IRegistrationNotificationDispatcher
{
    private readonly IHubContext<CourseCapacityHub> _hubContext;
    private readonly ILogger<SignalRNotificationDispatcher> _logger;

    public SignalRNotificationDispatcher(
        IHubContext<CourseCapacityHub> hubContext,
        ILogger<SignalRNotificationDispatcher> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task DispatchAsync(
        CourseCapacityChangedNotification notification,
        CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients.All.SendAsync(
            CourseCapacityHub.CapacityUpdatedMethod,
            notification,
            cancellationToken);

        _logger.LogInformation(
            "Broadcasted {Method} for Course {CourseCode}: RemainingSlots={RemainingSlots}/{Capacity}",
            CourseCapacityHub.CapacityUpdatedMethod,
            notification.CourseCode,
            notification.RemainingSlots,
            notification.Capacity);
    }
}

public class RegistrationNotificationHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IRegistrationNotificationDispatcher _dispatcher;

    public RegistrationNotificationHandler(IRegistrationNotificationDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public async Task<bool> HandleMessageAsync(
        ReadOnlyMemory<byte> body,
        CancellationToken cancellationToken = default)
    {
        var registrationEvent = JsonSerializer.Deserialize<RegistrationEvent>(body.Span, JsonOptions);
        if (registrationEvent is null)
        {
            return false;
        }

        var notification = new CourseCapacityChangedNotification(
            registrationEvent.CourseId,
            registrationEvent.CourseCode,
            registrationEvent.CourseName,
            registrationEvent.Capacity,
            registrationEvent.RegisteredCount,
            registrationEvent.RemainingSlots,
            registrationEvent.EventType,
            registrationEvent.RegistrationId,
            registrationEvent.StudentId,
            registrationEvent.StudentCode,
            registrationEvent.StudentName,
            registrationEvent.Status,
            registrationEvent.OccurredAt);

        await _dispatcher.DispatchAsync(notification, cancellationToken);
        return true;
    }
}
