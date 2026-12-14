using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubmissionSystem.Shared.Data;
using SubmissionSystem.Shared.DTOs;
using SubmissionSystem.Shared.Entities;
using SubmissionSystem.Shared.Enums;
using SubmissionSystem.Shared.Events;
using SubmissionSystem.Web.Mappings;
using SubmissionSystem.Web.Services;

namespace SubmissionSystem.Web.Controllers;

[ApiController]
[Route("assignments")]
public class AssignmentsController(
    AppDbContext db,
    ISubmissionQueuePublisher publisher) : ControllerBase
{
    /// <summary>
    /// Tra cứu danh sách bài tập.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AssignmentDto>>> GetAll(CancellationToken cancellationToken)
    {
        var assignments = await db.Assignments
            .AsNoTracking()
            .OrderBy(a => a.Id)
            .Select(a => new AssignmentDto(a.Id, a.Title, a.Description, a.MaxScore, a.DueDate))
            .ToListAsync(cancellationToken);

        return Ok(assignments);
    }

    /// <summary>
    /// Sinh viên nộp bài cho một bài tập và tạo submission ở trạng thái Submitted.
    /// </summary>
    [HttpPost("{id:int}/submissions")]
    public async Task<ActionResult<SubmissionResponse>> CreateSubmission(
        int id,
        [FromBody] CreateSubmissionRequest request,
        CancellationToken cancellationToken)
    {
        var assignment = await db.Assignments
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        if (assignment is null)
        {
            return NotFound(new { message = $"Không tìm thấy bài tập với Id = {id}." });
        }

        var student = await db.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.StudentId, cancellationToken);

        if (student is null)
        {
            return NotFound(new { message = $"Không tìm thấy sinh viên với Id = {request.StudentId}." });
        }

        var trimmedContent = request.Content.Trim();
        if (string.IsNullOrEmpty(trimmedContent))
        {
            return BadRequest(new { message = "Nội dung bài nộp không được để trống." });
        }

        var submission = new Submission
        {
            AssignmentId = id,
            StudentId = request.StudentId,
            Content = trimmedContent,
            FileName = string.IsNullOrWhiteSpace(request.FileName) ? null : request.FileName.Trim(),
            SubmittedAt = DateTime.UtcNow,
            Status = SubmissionStatus.Submitted
        };

        db.Submissions.Add(submission);
        await db.SaveChangesAsync(cancellationToken);

        var published = await publisher.PublishGradingRequestAsync(
            new SubmissionCreatedEvent(
                submission.Id,
                submission.AssignmentId,
                submission.StudentId,
                submission.Content,
                submission.SubmittedAt),
            cancellationToken);

        Response.Headers["X-Queue-Status"] = published ? "Published" : "Unavailable";

        var response = await db.Submissions
            .AsNoTracking()
            .Where(s => s.Id == submission.Id)
            .Select(SubmissionMappings.ToResponseExpression)
            .FirstAsync(cancellationToken);

        return CreatedAtAction(
            nameof(SubmissionsController.GetById),
            "Submissions",
            new { id = submission.Id },
            response);
    }
}
