using SubmissionSystem.Shared.Enums;

namespace SubmissionSystem.Shared.Events;

/// <summary>
/// Sự kiện phát ra khi sinh viên nộp bài thành công để Worker tiếp nhận chấm điểm.
/// </summary>
public record SubmissionCreatedEvent(
    int SubmissionId,
    int AssignmentId,
    int StudentId,
    string Content,
    DateTime SubmittedAt);

/// <summary>
/// Sự kiện phát ra khi Worker hoàn tất chấm điểm để Notification Service gửi thông báo realtime.
/// </summary>
public record GradingCompletedEvent(
    int SubmissionId,
    int AssignmentId,
    int StudentId,
    decimal Score,
    string Comment,
    SubmissionStatus Status,
    DateTime GradedAt);
