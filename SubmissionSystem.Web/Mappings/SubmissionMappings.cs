using System.Linq.Expressions;
using SubmissionSystem.Shared.DTOs;
using SubmissionSystem.Shared.Entities;

namespace SubmissionSystem.Web.Mappings;

/// <summary>
/// Các hàm chuyển đổi từ Entity sang DTO cho Submission API.
/// </summary>
public static class SubmissionMappings
{
    public static Expression<Func<Submission, SubmissionResponse>> ToResponseExpression =>
        s => new SubmissionResponse(
            s.Id,
            s.AssignmentId,
            s.Assignment != null ? s.Assignment.Title : string.Empty,
            s.StudentId,
            s.Student != null ? s.Student.StudentCode : string.Empty,
            s.Student != null ? s.Student.FullName : string.Empty,
            s.Content,
            s.FileName,
            s.SubmittedAt,
            s.Status,
            s.Score,
            s.Comment,
            s.GradedAt);
}
