using System.Text.Json;
using Audit.Worker.Data;
using Microsoft.Extensions.DependencyInjection;
using Shared.Contracts.Events;

namespace Audit.Worker.Services;

public interface IAuditLogWriter
{
    Task WriteAsync(AuditLogEntry entry, CancellationToken cancellationToken = default);
}

public class EfCoreAuditLogWriter : IAuditLogWriter
{
    private readonly IServiceScopeFactory _scopeFactory;

    public EfCoreAuditLogWriter(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task WriteAsync(AuditLogEntry entry, CancellationToken cancellationToken = default)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AuditDbContext>();
        dbContext.AuditLogs.Add(entry);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public class AuditEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IAuditLogWriter _writer;
    private readonly ILogger<AuditEventHandler> _logger;

    public AuditEventHandler(
        IAuditLogWriter writer,
        ILogger<AuditEventHandler> logger)
    {
        _writer = writer;
        _logger = logger;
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

        var entry = new AuditLogEntry
        {
            Id = registrationEvent.EventId == Guid.Empty ? Guid.NewGuid() : registrationEvent.EventId,
            EntityType = "Registration",
            EntityId = registrationEvent.RegistrationId,
            Action = registrationEvent.EventType,
            StudentId = registrationEvent.StudentId,
            DetailsJson = JsonSerializer.Serialize(registrationEvent, JsonOptions),
            CreatedAt = registrationEvent.OccurredAt
        };

        await _writer.WriteAsync(entry, cancellationToken);

        _logger.LogInformation(
            "Audited {Action} for Registration {RegistrationId} (Student {StudentCode}, Course {CourseCode}, Remaining={Remaining})",
            entry.Action,
            entry.EntityId,
            registrationEvent.StudentCode,
            registrationEvent.CourseCode,
            registrationEvent.RemainingSlots);

        return true;
    }
}
