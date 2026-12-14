using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubmissionSystem.Shared.Data;
using SubmissionSystem.Shared.DTOs;

namespace SubmissionSystem.Web.Controllers;

[ApiController]
[Route("students")]
public class StudentsController(AppDbContext db) : ControllerBase
{
    /// <summary>
    /// Tra cứu danh sách sinh viên mẫu phục vụ kiểm thử nộp bài.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<StudentDto>>> GetAll(CancellationToken cancellationToken)
    {
        var students = await db.Students
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .Select(s => new StudentDto(s.Id, s.StudentCode, s.FullName, s.Email))
            .ToListAsync(cancellationToken);

        return Ok(students);
    }
}
