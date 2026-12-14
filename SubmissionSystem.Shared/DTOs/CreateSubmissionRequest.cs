using System.ComponentModel.DataAnnotations;

namespace SubmissionSystem.Shared.DTOs;

public class CreateSubmissionRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "StudentId phải lớn hơn 0.")]
    public int StudentId { get; set; }

    [Required(ErrorMessage = "Nội dung bài nộp không được để trống.")]
    [MinLength(1, ErrorMessage = "Nội dung bài nộp không được để trống.")]
    [MaxLength(10000, ErrorMessage = "Nội dung bài nộp tối đa 10000 ký tự.")]
    public string Content { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? FileName { get; set; }
}
