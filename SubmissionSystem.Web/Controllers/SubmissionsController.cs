using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubmissionSystem.Shared.Data;
using SubmissionSystem.Shared.DTOs;
using SubmissionSystem.Web.Mappings;

namespace SubmissionSystem.Web.Controllers;

[ApiController]
public class SubmissionsController(AppDbContext db) : ControllerBase
{
    /// <summary>
    /// Tra cứu chi tiết và kết quả của một bài nộp.
    /// </summary>
    [HttpGet("submissions/{id:int}")]
    public async Task<ActionResult<SubmissionResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var submission = await db.Submissions
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(SubmissionMappings.ToResponseExpression)
            .FirstOrDefaultAsync(cancellationToken);

        if (submission is null)
        {
            return NotFound(new { message = $"Không tìm thấy bài nộp với Id = {id}." });
        }

        return Ok(submission);
    }

    /// <summary>
    /// Tra cứu danh sách bài nộp của một sinh viên.
    /// </summary>
    [HttpGet("students/{studentId:int}/submissions")]
    public async Task<ActionResult<IEnumerable<SubmissionResponse>>> GetByStudentId(
        int studentId,
        CancellationToken cancellationToken)
    {
        var studentExists = await db.Students
            .AsNoTracking()
            .AnyAsync(s => s.Id == studentId, cancellationToken);

        if (!studentExists)
        {
            return NotFound(new { message = $"Không tìm thấy sinh viên với Id = {studentId}." });
        }

        var submissions = await db.Submissions
            .AsNoTracking()
            .Where(s => s.StudentId == studentId)
            .OrderByDescending(s => s.SubmittedAt)
            .ThenByDescending(s => s.Id)
            .Select(SubmissionMappings.ToResponseExpression)
            .ToListAsync(cancellationToken);

        return Ok(submissions);
    }
}
