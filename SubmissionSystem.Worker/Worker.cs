using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SubmissionSystem.Shared.Data;
using SubmissionSystem.Shared.Enums;
using SubmissionSystem.Shared.Events;
using SubmissionSystem.Shared.Messaging;
using SubmissionSystem.Worker.Services;

namespace SubmissionSystem.Worker;

/// <summary>
/// Worker lắng nghe yêu cầu chấm bài từ RabbitMQ, chấm giả lập, lưu SQL Server và phát sự kiện hoàn thành.
/// </summary>
public class Worker(
    IServiceScopeFactory scopeFactory,
    IGradingRuleEvaluator evaluator,
    IOptions<RabbitMqOptions> rabbitMqOptions,
    IOptions<GradingOptions> gradingOptions,
    ILogger<Worker> logger) : BackgroundService
{
    private readonly RabbitMqOptions _rabbitMqOptions = rabbitMqOptions.Value;
    private readonly GradingOptions _gradingOptions = gradingOptions.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunConsumerLoopAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Mất kết nối RabbitMQ ({Host}:{Port}). Thử kết nối lại sau 5 giây...",
                    _rabbitMqOptions.HostName,
                    _rabbitMqOptions.Port);

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }

    private async Task RunConsumerLoopAsync(CancellationToken stoppingToken)
    {
        var factory = _rabbitMqOptions.CreateConnectionFactory();
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: _rabbitMqOptions.GradingRequestQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: _rabbitMqOptions.GradingCompletedQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

        var disconnectedTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.ConnectionShutdownAsync += (_, _) =>
        {
            disconnectedTcs.TrySetResult();
            return Task.CompletedTask;
        };
        channel.ChannelShutdownAsync += (_, _) =>
        {
            disconnectedTcs.TrySetResult();
            return Task.CompletedTask;
        };

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            await HandleMessageAsync(channel, ea, stoppingToken);
        };

        await channel.BasicConsumeAsync(
            queue: _rabbitMqOptions.GradingRequestQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "Grading Worker đang lắng nghe queue '{RequestQueue}' tại {Host}:{Port}.",
            _rabbitMqOptions.GradingRequestQueue,
            _rabbitMqOptions.HostName,
            _rabbitMqOptions.Port);

        using var registration = stoppingToken.Register(() => disconnectedTcs.TrySetCanceled(stoppingToken));
        await disconnectedTcs.Task;
    }

    private async Task HandleMessageAsync(
        IChannel channel,
        BasicDeliverEventArgs ea,
        CancellationToken stoppingToken)
    {
        SubmissionCreatedEvent? request;
        try
        {
            request = JsonSerializer.Deserialize<SubmissionCreatedEvent>(ea.Body.Span);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Payload RabbitMQ không hợp lệ (DeliveryTag={DeliveryTag}). Bỏ qua message.", ea.DeliveryTag);
            await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
            return;
        }

        if (request is null)
        {
            logger.LogWarning("Nhận message rỗng từ RabbitMQ (DeliveryTag={DeliveryTag}).", ea.DeliveryTag);
            await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
            return;
        }

        logger.LogInformation(
            "Nhận yêu cầu chấm Submission {SubmissionId} (AssignmentId={AssignmentId}, StudentId={StudentId}).",
            request.SubmissionId,
            request.AssignmentId,
            request.StudentId);

        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var submission = await db.Submissions
                .Include(s => s.Assignment)
                .FirstOrDefaultAsync(s => s.Id == request.SubmissionId, stoppingToken);

            if (submission is null)
            {
                logger.LogWarning("Không tìm thấy Submission {SubmissionId} trong database. Ack message.", request.SubmissionId);
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                return;
            }

            if (submission.Status == SubmissionStatus.Completed)
            {
                logger.LogInformation("Submission {SubmissionId} đã chấm trước đó. Ack message.", submission.Id);
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                return;
            }

            submission.Status = SubmissionStatus.Grading;
            await db.SaveChangesAsync(stoppingToken);

            if (_gradingOptions.SimulatedDelayMs > 0)
            {
                await Task.Delay(_gradingOptions.SimulatedDelayMs, stoppingToken);
            }

            var maxScore = submission.Assignment?.MaxScore ?? 10m;
            var evaluation = evaluator.Evaluate(submission.Content, submission.FileName, maxScore);
            var gradedAt = DateTime.UtcNow;

            submission.Score = evaluation.Score;
            submission.Comment = evaluation.Comment;
            submission.Status = SubmissionStatus.Completed;
            submission.GradedAt = gradedAt;
            await db.SaveChangesAsync(stoppingToken);

            var completedEvent = new GradingCompletedEvent(
                submission.Id,
                submission.AssignmentId,
                submission.StudentId,
                evaluation.Score,
                evaluation.Comment,
                submission.Status,
                gradedAt);

            var body = JsonSerializer.SerializeToUtf8Bytes(completedEvent);
            var properties = new BasicProperties
            {
                Persistent = true,
                ContentType = "application/json"
            };

            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: _rabbitMqOptions.GradingCompletedQueue,
                mandatory: false,
                basicProperties: properties,
                body: body,
                cancellationToken: stoppingToken);

            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);

            logger.LogInformation(
                "Đã chấm xong Submission {SubmissionId}: Score={Score}, Status={Status} và phát sự kiện lên '{CompletedQueue}'.",
                submission.Id,
                submission.Score,
                submission.Status,
                _rabbitMqOptions.GradingCompletedQueue);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi chấm Submission {SubmissionId}. Đánh dấu Failed.", request.SubmissionId);

            try
            {
                using var errorScope = scopeFactory.CreateScope();
                var errorDb = errorScope.ServiceProvider.GetRequiredService<AppDbContext>();
                var failedSubmission = await errorDb.Submissions.FirstOrDefaultAsync(s => s.Id == request.SubmissionId, CancellationToken.None);
                if (failedSubmission is not null)
                {
                    failedSubmission.Status = SubmissionStatus.Failed;
                    failedSubmission.Comment = "Chấm bài tự động thất bại do lỗi hệ thống.";
                    failedSubmission.GradedAt = DateTime.UtcNow;
                    await errorDb.SaveChangesAsync(CancellationToken.None);
                }
            }
            catch (Exception dbEx)
            {
                logger.LogError(dbEx, "Không thể cập nhật trạng thái Failed cho Submission {SubmissionId}.", request.SubmissionId);
            }

            await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
        }
    }
}
