using SubmissionSystem.Shared.Events;

namespace SubmissionSystem.Web.Services;

/// <summary>
/// Service đẩy yêu cầu chấm bài vào hàng đợi RabbitMQ.
/// </summary>
public interface ISubmissionQueuePublisher
{
    Task<bool> PublishGradingRequestAsync(
        SubmissionCreatedEvent message,
        CancellationToken cancellationToken = default);
}
