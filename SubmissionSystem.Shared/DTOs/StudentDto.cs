namespace SubmissionSystem.Shared.DTOs;

public record StudentDto(
    int Id,
    string StudentCode,
    string FullName,
    string Email);
