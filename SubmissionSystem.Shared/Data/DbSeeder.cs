using Microsoft.EntityFrameworkCore;
using SubmissionSystem.Shared.Entities;

namespace SubmissionSystem.Shared.Data;

/// <summary>
/// Khởi tạo dữ liệu mẫu ban đầu cho sinh viên và bài tập.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        if (!await db.Students.AnyAsync(cancellationToken))
        {
            var now = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
            db.Students.AddRange(
                new Student
                {
                    StudentCode = "SV001",
                    FullName = "Nguyễn Văn An",
                    Email = "an.nv@student.edu.vn",
                    CreatedAt = now
                },
                new Student
                {
                    StudentCode = "SV002",
                    FullName = "Trần Thị Bình",
                    Email = "binh.tt@student.edu.vn",
                    CreatedAt = now
                },
                new Student
                {
                    StudentCode = "SV003",
                    FullName = "Lê Hoàng Cường",
                    Email = "cuong.lh@student.edu.vn",
                    CreatedAt = now
                });
        }

        if (!await db.Assignments.AnyAsync(cancellationToken))
        {
            var baseDate = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
            db.Assignments.AddRange(
                new Assignment
                {
                    Title = "Bài tập 1: Xây dựng REST API nộp bài",
                    Description = "Thiết kế các endpoint tra cứu bài tập, nộp bài và xem kết quả chấm.",
                    MaxScore = 10m,
                    DueDate = baseDate.AddDays(14),
                    CreatedAt = baseDate
                },
                new Assignment
                {
                    Title = "Bài tập 2: Hàng đợi RabbitMQ & Grading Worker",
                    Description = "Đưa yêu cầu chấm vào RabbitMQ và xử lý chấm tự động giả lập ở Worker.",
                    MaxScore = 10m,
                    DueDate = baseDate.AddDays(21),
                    CreatedAt = baseDate
                },
                new Assignment
                {
                    Title = "Bài tập 3: Thông báo Realtime với SignalR",
                    Description = "Phát sự kiện chấm xong từ Worker qua RabbitMQ đến Notification Service.",
                    MaxScore = 10m,
                    DueDate = baseDate.AddDays(28),
                    CreatedAt = baseDate
                });
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
