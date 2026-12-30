using System.Text.Json;
using Audit.Worker.Data;
using Audit.Worker.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Notification.Service.Services;
using Shared.Contracts.Events;
using Shared.Contracts.SeedData;

namespace Integration.Tests;

public class EventDistributionPipelineTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task RegistrationEvent_IsConsumedByBothNotificationAndAuditHandlers()
    {
        var registrationEvent = new RegistrationEvent(
            EventId: Guid.NewGuid(),
            EventType: RegistrationEventTypes.RegistrationCreated,
            RegistrationId: Guid.NewGuid(),
            StudentId: SampleCatalog.Students[0].Id,
            StudentCode: SampleCatalog.Students[0].StudentCode,
            StudentName: SampleCatalog.Students[0].FullName,
            CourseId: SampleCatalog.Courses[4].Id,
            CourseCode: SampleCatalog.Courses[4].CourseCode,
            CourseName: SampleCatalog.Courses[4].Name,
            Capacity: 2,
            RegisteredCount: 1,
            RemainingSlots: 1,
            Status: "Registered",
            OccurredAt: DateTimeOffset.UtcNow);

        var payload = JsonSerializer.SerializeToUtf8Bytes(registrationEvent, JsonOptions);

        var notificationDispatcher = new CapturingNotificationDispatcher();
        var notificationHandler = new RegistrationNotificationHandler(notificationDispatcher);

        var auditWriter = new CapturingAuditLogWriter();
        var auditHandler = new AuditEventHandler(auditWriter, NullLogger<AuditEventHandler>.Instance);

        var notifOk = await notificationHandler.HandleMessageAsync(payload);
        var auditOk = await auditHandler.HandleMessageAsync(payload);

        Assert.True(notifOk);
        Assert.True(auditOk);

        var notification = Assert.Single(notificationDispatcher.Sent);
        Assert.Equal(registrationEvent.CourseId, notification.CourseId);
        Assert.Equal(1, notification.RemainingSlots);
        Assert.Equal(RegistrationEventTypes.RegistrationCreated, notification.EventType);

        var auditEntry = Assert.Single(auditWriter.Entries);
        Assert.Equal("Registration", auditEntry.EntityType);
        Assert.Equal(registrationEvent.RegistrationId, auditEntry.EntityId);
        Assert.Equal(RegistrationEventTypes.RegistrationCreated, auditEntry.Action);
        Assert.Equal(registrationEvent.StudentId, auditEntry.StudentId);
        Assert.Contains("AI401", auditEntry.DetailsJson);
    }

    [Fact]
    public void SampleCatalog_HasValidUniqueSeedData()
    {
        Assert.True(SampleCatalog.Courses.Count >= 5);
        Assert.True(SampleCatalog.Students.Count >= 3);
        Assert.Equal(SampleCatalog.Courses.Count, SampleCatalog.Courses.Select(c => c.CourseCode).Distinct().Count());
        Assert.Equal(SampleCatalog.Students.Count, SampleCatalog.Students.Select(s => s.StudentCode).Distinct().Count());
        Assert.All(SampleCatalog.Courses, c => Assert.InRange(c.Credits, 1, 10));
    }

    private sealed class CapturingNotificationDispatcher : IRegistrationNotificationDispatcher
    {
        public List<CourseCapacityChangedNotification> Sent { get; } = [];

        public Task DispatchAsync(
            CourseCapacityChangedNotification notification,
            CancellationToken cancellationToken = default)
        {
            Sent.Add(notification);
            return Task.CompletedTask;
        }
    }

    private sealed class CapturingAuditLogWriter : IAuditLogWriter
    {
        public List<AuditLogEntry> Entries { get; } = [];

        public Task WriteAsync(AuditLogEntry entry, CancellationToken cancellationToken = default)
        {
            Entries.Add(entry);
            return Task.CompletedTask;
        }
    }
}
