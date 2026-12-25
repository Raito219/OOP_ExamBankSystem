using System.Text.Json.Serialization;

namespace ExamBankSystem.Domain;

public sealed class AnswerOption
{
    public string OptionId { get; }
    public string Content { get; }
    public bool IsCorrect { get; }

    [JsonConstructor]
    public AnswerOption(string optionId, string content, bool isCorrect)
    {
        if (string.IsNullOrWhiteSpace(optionId))
            throw new ArgumentException("OptionId không được rỗng.", nameof(optionId));
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Nội dung phương án không được rỗng.", nameof(content));

        OptionId = optionId.Trim();
        Content = content.Trim();
        IsCorrect = isCorrect;
    }

    public AnswerOption Clone() => new(OptionId, Content, IsCorrect);
}
