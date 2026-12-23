namespace SubmissionSystem.Shared.DTOs;

public record AssignmentDto(
    int Id,
    string Title,
    string Description,
    decimal MaxScore,
    DateTime DueDate);
