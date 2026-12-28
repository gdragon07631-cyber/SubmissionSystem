using SubmissionSystem.Shared.Enums;

namespace SubmissionSystem.Shared.DTOs;

public record SubmissionResponse(
    int Id,
    int AssignmentId,
    string AssignmentTitle,
    int StudentId,
    string StudentCode,
    string StudentName,
    string Content,
    string? FileName,
    DateTime SubmittedAt,
    SubmissionStatus Status,
    decimal? Score,
    string? Comment,
    DateTime? GradedAt);
