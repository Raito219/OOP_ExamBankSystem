using System.Text.Json.Serialization;

namespace ExamBankSystem.Domain;

public sealed class QuestionBank : IIdentifiable
{
    public string Id { get; }
    public string Name { get; }
    public DateTime CreatedAt { get; }
    public IReadOnlyList<Question> Questions { get; }

    [JsonConstructor]
    public QuestionBank(string id, string name, DateTime createdAt, IReadOnlyList<Question> questions)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("BankId không được rỗng.", nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Tên ngân hàng đề không được rỗng.", nameof(name));
        if (questions is null || questions.Count == 0)
            throw new ArgumentException("Ngân hàng đề phải có ít nhất 1 câu hỏi.", nameof(questions));

        Id = id.Trim();
        Name = name.Trim();
        CreatedAt = createdAt;
        Questions = questions.ToList().AsReadOnly();
    }
}
