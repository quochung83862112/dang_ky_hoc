using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Shared.Contracts.Events;

namespace Registration.API.Services;

public interface IRegistrationEventPublisher
{
    Task PublishAsync(RegistrationEvent registrationEvent, CancellationToken cancellationToken = default);
}

public sealed class RabbitMqRegistrationEventPublisher : IRegistrationEventPublisher, IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqRegistrationEventPublisher> _logger;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private IConnection? _connection;

    public RabbitMqRegistrationEventPublisher(
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqRegistrationEventPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task PublishAsync(
        RegistrationEvent registrationEvent,
        CancellationToken cancellationToken = default)
    {
        var routingKey = registrationEvent.EventType switch
        {
            RegistrationEventTypes.RegistrationCreated => RabbitMqConstants.CreatedRoutingKey,
            RegistrationEventTypes.RegistrationCancelled => RabbitMqConstants.CancelledRoutingKey,
            _ => "registration.updated"
        };

        var payload = JsonSerializer.SerializeToUtf8Bytes(registrationEvent, JsonOptions);

        var connection = await GetOrCreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: _options.ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            MessageId = registrationEvent.EventId.ToString(),
            Type = registrationEvent.EventType,
            Timestamp = new AmqpTimestamp(registrationEvent.OccurredAt.ToUnixTimeSeconds())
        };

        await channel.BasicPublishAsync(
            exchange: _options.ExchangeName,
            routingKey: routingKey,
            mandatory: false,
            basicProperties: properties,
            body: payload,
            cancellationToken: cancellationToken);

        _logger.LogInformation(
            "Published {EventType} for Registration {RegistrationId}, Course {CourseCode}, RemainingSlots={RemainingSlots}",
            registrationEvent.EventType,
            registrationEvent.RegistrationId,
            registrationEvent.CourseCode,
            registrationEvent.RemainingSlots);
    }

    private async Task<IConnection> GetOrCreateConnectionAsync(CancellationToken cancellationToken)
    {
        if (_connection is { IsOpen: true })
        {
            return _connection;
        }

        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            if (_connection is { IsOpen: true })
            {
                return _connection;
            }

            if (_connection is not null)
            {
                await _connection.DisposeAsync();
            }

            var factory = new ConnectionFactory
            {
                HostName = _options.HostName,
                Port = _options.Port,
                UserName = _options.UserName,
                Password = _options.Password,
                VirtualHost = _options.VirtualHost,
                AutomaticRecoveryEnabled = true
            };

            _connection = await factory.CreateConnectionAsync(cancellationToken);
            return _connection;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        _connectionLock.Dispose();
    }
}
