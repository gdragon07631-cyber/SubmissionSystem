using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using SubmissionSystem.Shared.Events;
using SubmissionSystem.Shared.Messaging;

namespace SubmissionSystem.Web.Services;

/// <summary>
/// Triển khai gửi message SubmissionCreatedEvent lên RabbitMQ bằng RabbitMQ.Client 7.x.
/// </summary>
public sealed class RabbitMqSubmissionPublisher(
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqSubmissionPublisher> logger) : ISubmissionQueuePublisher, IAsyncDisposable
{
    private readonly RabbitMqOptions _options = options.Value;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private IConnection? _connection;

    public async Task<bool> PublishGradingRequestAsync(
        SubmissionCreatedEvent message,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var connection = await GetOrCreateConnectionAsync(cancellationToken);
            await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

            await channel.QueueDeclareAsync(
                queue: _options.GradingRequestQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken);

            var body = JsonSerializer.SerializeToUtf8Bytes(message);
            var properties = new BasicProperties
            {
                Persistent = true,
                ContentType = "application/json"
            };

            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: _options.GradingRequestQueue,
                mandatory: false,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);

            logger.LogInformation(
                "Đã gửi yêu cầu chấm Submission {SubmissionId} lên queue '{Queue}'.",
                message.SubmissionId,
                _options.GradingRequestQueue);

            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Không thể gửi yêu cầu chấm Submission {SubmissionId} lên RabbitMQ ({Host}:{Port}).",
                message.SubmissionId,
                _options.HostName,
                _options.Port);

            return false;
        }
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

            var factory = _options.CreateConnectionFactory();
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
