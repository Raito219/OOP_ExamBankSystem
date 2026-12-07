using System.Text.Json.Serialization;

namespace ExamBankSystem.Domain;

public sealed class UserAnswer
{
    public QuestionRef QuestionRef { get; }
    public IReadOnlyList<string> SelectedOptionIds { get; }

    [JsonConstructor]
    public UserAnswer(QuestionRef questionRef, IReadOnlyList<string> selectedOptionIds)
    {
        QuestionRef = questionRef ?? throw new ArgumentNullException(nameof(questionRef));
        SelectedOptionIds = (selectedOptionIds ?? Array.Empty<string>())
            .Distinct(StringComparer.Ordinal)
            .ToList()
            .AsReadOnly();
    }
}

public sealed class ExamAttempt : IIdentifiable
{
    [JsonInclude] public string Id { get; private set; } = string.Empty;
    [JsonInclude] public string ExamCode { get; private set; } = string.Empty;
    [JsonInclude] public DateTime StartedAt { get; private set; }
    [JsonInclude] public DateTime? SubmittedAt { get; private set; }
    [JsonInclude] public AttemptStatus Status { get; private set; }
    [JsonInclude] public List<UserAnswer> Answers { get; private set; } = new();

    [JsonConstructor]
    private ExamAttempt() { }

    public ExamAttempt(string examCode, string? id = null)
    {
        if (string.IsNullOrWhiteSpace(examCode))
            throw new ArgumentException("ExamCode không được rỗng.", nameof(examCode));

        Id = string.IsNullOrWhiteSpace(id) ? $"ATT-{Guid.NewGuid():N}"[..16] : id.Trim();
        ExamCode = examCode.Trim();
        StartedAt = DateTime.UtcNow;
        Status = AttemptStatus.InProgress;
    }

    public void SetAnswer(QuestionRef qRef, IEnumerable<string> selectedOptionIds)
    {
        if (Status != AttemptStatus.InProgress)
            throw new InvalidOperationException($"Không thể cập nhật đáp án khi trạng thái bài làm là {Status}.");

        Answers.RemoveAll(a => a.QuestionRef == qRef);
        var distinct = selectedOptionIds.Distinct(StringComparer.Ordinal).ToList();
        if (distinct.Count > 0)
            Answers.Add(new UserAnswer(qRef, distinct));
    }

    public UserAnswer? GetAnswer(QuestionRef qRef) => Answers.FirstOrDefault(a => a.QuestionRef == qRef);

    public void Submit(DateTime submittedAt)
    {
        if (Status != AttemptStatus.InProgress)
            throw new InvalidOperationException($"Chỉ có thể nộp bài khi đang InProgress (hiện tại: {Status}).");

        Status = AttemptStatus.Submitted;
        SubmittedAt = submittedAt;
    }

    public void Cancel()
    {
        if (Status != AttemptStatus.InProgress)
            throw new InvalidOperationException($"Chỉ có thể hủy bài khi đang InProgress (hiện tại: {Status}).");

        Status = AttemptStatus.Cancelled;
    }
}
