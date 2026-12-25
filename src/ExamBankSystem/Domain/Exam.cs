using System.Text.Json.Serialization;

namespace ExamBankSystem.Domain;

public sealed class Exam : IIdentifiable, IJsonOnDeserialized
{
    public const double DefaultPassingRate = 50.0;

    [JsonInclude] public string Id { get; private set; } = string.Empty;
    [JsonInclude] public string ExamCode { get; private set; } = string.Empty;
    [JsonInclude] public string Title { get; private set; } = string.Empty;
    // D18: Nếu JSON cũ thiếu PassingRate, giữ nguyên mặc định 50.0
    [JsonInclude] public double PassingRate { get; private set; } = DefaultPassingRate;
    [JsonInclude] public DateTime CreatedAt { get; private set; }
    [JsonInclude] public IReadOnlyList<Question> Questions { get; private set; } = Array.Empty<Question>();

    void IJsonOnDeserialized.OnDeserialized()
    {
        if (string.IsNullOrWhiteSpace(Id)) throw new InvalidOperationException("Id đề thi không hợp lệ.");
        ExamConfig.ValidatePassingRate(PassingRate);
        if (string.IsNullOrWhiteSpace(ExamCode)) throw new InvalidOperationException("Mã đề không hợp lệ.");
        if (Questions.Count == 0) { Questions = Array.Empty<Question>(); return; }
        var validated = new Exam(ExamCode, Questions, PassingRate, Title, Id);
        Questions = validated.Questions;
        ExamCode = validated.ExamCode;
    }

    [JsonConstructor]
    private Exam() { }

    public Exam(string examCode, IEnumerable<Question> questions, double passingRate = DefaultPassingRate, string? title = null, string? id = null)
    {
        if (string.IsNullOrWhiteSpace(examCode))
            throw new ArgumentException("Mã đề không được rỗng.", nameof(examCode));
        ExamConfig.ValidatePassingRate(passingRate);

        var snapshots = (questions ?? throw new ArgumentNullException(nameof(questions)))
            .Select(q => q.Clone())
            .ToList();

        if (snapshots.Count == 0)
            throw new InvalidOperationException("Đề thi phải có ít nhất 1 câu hỏi.");

        var uniqueRefs = new HashSet<QuestionRef>();
        foreach (var q in snapshots)
        {
            q.Validate();
            if (!uniqueRefs.Add(q.Ref))
                throw new InvalidOperationException($"Câu hỏi '{q.Ref}' bị trùng lặp trong đề thi.");
        }

        ExamCode = examCode.Trim();
        Id = string.IsNullOrWhiteSpace(id) ? ExamCode.ToUpperInvariant() : id.Trim();
        Title = string.IsNullOrWhiteSpace(title) ? ExamCode : title.Trim();
        PassingRate = passingRate;
        CreatedAt = DateTime.UtcNow;
        Questions = snapshots.AsReadOnly(); // D04: Snapshot bất biến
    }
}
