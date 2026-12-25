using System.Text.Json.Serialization;

namespace ExamBankSystem.Domain;

public sealed class QuestionOutcome
{
    public QuestionRef QuestionRef { get; }
    public IReadOnlyList<string> SelectedOptionIds { get; }
    public bool WasAnswered { get; }
    public bool IsCorrect { get; }

    [JsonConstructor]
    public QuestionOutcome(QuestionRef questionRef, IReadOnlyList<string> selectedOptionIds, bool wasAnswered, bool isCorrect)
    {
        QuestionRef = questionRef ?? throw new ArgumentNullException(nameof(questionRef));
        SelectedOptionIds = (selectedOptionIds ?? Array.Empty<string>()).ToList().AsReadOnly();
        WasAnswered = wasAnswered;
        IsCorrect = isCorrect;
    }
}

public sealed class ExamResult : IIdentifiable, IJsonOnDeserialized
{
    [JsonInclude] public string Id { get; private set; } = string.Empty;
    [JsonInclude] public string AttemptId { get; private set; } = string.Empty;
    [JsonInclude] public string ExamCode { get; private set; } = string.Empty;
    [JsonInclude] public int CorrectCount { get; private set; }
    [JsonInclude] public int TotalCount { get; private set; }
    [JsonInclude] public double ScorePercentage { get; private set; }
    // D18: Tương thích ngược JSON cũ -> null nếu thiếu
    [JsonInclude] public double? PassingRateUsed { get; private set; }
    [JsonInclude] public bool IsPassed { get; private set; }
    [JsonInclude] public DateTime GradedAt { get; private set; }
    [JsonInclude] public IReadOnlyList<QuestionOutcome> QuestionOutcomes { get; private set; } = Array.Empty<QuestionOutcome>();

    // D05: Thuộc tính dẫn xuất chỉ đọc, không lưu nguồn dữ liệu thứ hai độc lập
    [JsonIgnore]
    public IReadOnlyList<QuestionRef> WrongQuestionRefs =>
        QuestionOutcomes.Where(o => !o.IsCorrect).Select(o => o.QuestionRef).ToList().AsReadOnly();

    void IJsonOnDeserialized.OnDeserialized()
    {
        QuestionOutcomes = QuestionOutcomes.ToList().AsReadOnly();
    }

    [JsonConstructor]
    private ExamResult() { }

    public ExamResult(
        string attemptId,
        string examCode,
        int correctCount,
        int totalCount,
        double scorePercentage,
        double passingRateUsed,
        bool isPassed,
        DateTime gradedAt,
        IReadOnlyList<QuestionOutcome> outcomes,
        string? id = null)
    {
        ArgumentNullException.ThrowIfNull(outcomes);
        ExamConfig.ValidatePassingRate(passingRateUsed);
        if (string.IsNullOrWhiteSpace(attemptId) || string.IsNullOrWhiteSpace(examCode)
            || totalCount <= 0 || correctCount < 0 || correctCount > totalCount
            || outcomes.Count != totalCount || outcomes.Count(o => o.IsCorrect) != correctCount
            || outcomes.Select(o => o.QuestionRef).Distinct().Count() != totalCount
            || outcomes.Any(o => o.WasAnswered != (o.SelectedOptionIds.Count > 0) || (o.IsCorrect && !o.WasAnswered))
            || scorePercentage != correctCount * 100.0 / totalCount || isPassed != (scorePercentage >= passingRateUsed))
            throw new ArgumentException("Kết quả thi không nhất quán.");
        Id = string.IsNullOrWhiteSpace(id) ? $"RES-{Guid.NewGuid():N}" : id.Trim();
        AttemptId = attemptId;
        ExamCode = examCode;
        CorrectCount = correctCount;
        TotalCount = totalCount;
        ScorePercentage = scorePercentage;
        PassingRateUsed = passingRateUsed;
        IsPassed = isPassed;
        GradedAt = gradedAt;
        QuestionOutcomes = outcomes.ToList().AsReadOnly();
    }
}
