using System.Text.Json.Serialization;

namespace ExamBankSystem.Domain;

public sealed class WrongQuestionEntry : IIdentifiable
{
    [JsonIgnore]
    public string Id => QuestionRef.ToString();
    public QuestionRef QuestionRef { get; }
    public DateTime AddedAt { get; }

    [JsonConstructor]
    public WrongQuestionEntry(QuestionRef questionRef, DateTime addedAt)
    {
        QuestionRef = questionRef ?? throw new ArgumentNullException(nameof(questionRef));
        AddedAt = addedAt;
    }
}
