namespace SubmissionSystem.Worker.Services;

/// <summary>
/// Quy tắc chấm tự động giả lập dựa trên độ dài nội dung, từ khóa kỹ thuật và tệp đính kèm.
/// </summary>
public class SimulatedGradingEvaluator : IGradingRuleEvaluator
{
    private static readonly string[] TechnicalKeywords =
    [
        "api", "http", "async", "await", "class", "public", "return",
        "rabbitmq", "worker", "signalr", "database", "select", "controller", "service"
    ];

    public GradingEvaluationResult Evaluate(string content, string? fileName, decimal maxScore)
    {
        var normalized = content.Trim();
        var lower = normalized.ToLowerInvariant();
        var effectiveMax = maxScore > 0 ? maxScore : 10m;

        if (normalized.Length < 10)
        {
            var lowScore = Math.Round(effectiveMax * 0.35m, 2);
            return new GradingEvaluationResult(
                lowScore,
                "Bài nộp quá ngắn, chưa đủ nội dung đánh giá. Cần trình bày chi tiết hơn.");
        }

        // Quy tắc giả lập theo thang 10 rồi quy đổi theo MaxScore
        decimal basePoints = normalized.Length switch
        {
            >= 120 => 6.5m,
            >= 50 => 5.5m,
            >= 20 => 4.5m,
            _ => 3.5m
        };

        var matchedKeywords = TechnicalKeywords.Count(k => lower.Contains(k, StringComparison.Ordinal));
        var keywordBonus = Math.Min(2.5m, matchedKeywords * 0.5m);
        var fileBonus = string.IsNullOrWhiteSpace(fileName) ? 0m : 1.0m;

        var totalTenScale = Math.Min(10m, basePoints + keywordBonus + fileBonus);
        var finalScore = Math.Round(totalTenScale / 10m * effectiveMax, 2);

        var tierComment = totalTenScale switch
        {
            >= 8.5m => "Bài làm tốt, nội dung đầy đủ và có thuật ngữ/cấu trúc rõ ràng.",
            >= 7.0m => "Bài làm đạt yêu cầu, nội dung rõ ràng.",
            >= 5.0m => "Bài làm đạt mức cơ bản, nên bổ sung thêm chi tiết triển khai hoặc tệp đính kèm.",
            _ => "Bài làm còn sơ sài, cần bổ sung thêm nội dung giải pháp."
        };

        var details = $"[AutoGrader] Độ dài: {normalized.Length} ký tự, từ khóa phù hợp: {matchedKeywords}"
            + (string.IsNullOrWhiteSpace(fileName) ? "." : $", tệp: {fileName}.")
            + $" {tierComment}";

        return new GradingEvaluationResult(finalScore, details);
    }
}
