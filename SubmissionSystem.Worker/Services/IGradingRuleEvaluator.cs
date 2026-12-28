namespace SubmissionSystem.Worker.Services;

public class GradingOptions
{
    public const string SectionName = "Grading";

    public int SimulatedDelayMs { get; set; } = 1500;
}

public record GradingEvaluationResult(decimal Score, string Comment);

/// <summary>
/// Bộ chấm điểm tự động theo quy tắc giả lập.
/// </summary>
public interface IGradingRuleEvaluator
{
    GradingEvaluationResult Evaluate(string content, string? fileName, decimal maxScore);
}
