namespace Messaging.Contracts;

public record TaskMessage(
    Guid TaskId,
    string Title,
    string Payload,
    DateTime CreatedAtUtc
);
