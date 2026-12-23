using SubmissionSystem.Shared.Enums;

namespace SubmissionSystem.Shared.Entities;

/// <summary>
/// Bản ghi bài nộp và kết quả chấm tự động.
/// </summary>
public class Submission
{
    public int Id { get; set; }
    public int AssignmentId { get; set; }
    public Assignment? Assignment { get; set; }

    public int StudentId { get; set; }
    public Student? Student { get; set; }

    public string Content { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    public SubmissionStatus Status { get; set; } = SubmissionStatus.Submitted;
    public decimal? Score { get; set; }
    public string? Comment { get; set; }
    public DateTime? GradedAt { get; set; }
}
