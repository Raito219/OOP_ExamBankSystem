using System.Text.Json.Serialization;

namespace ExamBankSystem.Domain;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(TrueFalseQuestion), "TrueFalse")]
[JsonDerivedType(typeof(SingleChoiceQuestion), "SingleChoice")]
[JsonDerivedType(typeof(MultipleChoiceQuestion), "MultipleChoice")]
public abstract class Question : IIdentifiable
{
    public string Id { get; }
    public string BankId { get; }
    public string Content { get; }
    public string? Explanation { get; }
    public IReadOnlyList<AnswerOption> Options { get; }

    [JsonIgnore]
    public abstract QuestionType Type { get; }

    [JsonIgnore]
    public QuestionRef Ref => new(BankId, Id);

    protected Question(string id, string bankId, string content, IReadOnlyList<AnswerOption> options, string? explanation = null)
    {
        Id = id?.Trim() ?? string.Empty;
        BankId = bankId?.Trim() ?? string.Empty;
        Content = content?.Trim() ?? string.Empty;
        Explanation = string.IsNullOrWhiteSpace(explanation) ? null : explanation.Trim();
        Options = (options ?? Array.Empty<AnswerOption>()).Select(o => o.Clone()).ToList().AsReadOnly();
    }

    public virtual void Validate()
    {
        if (string.IsNullOrWhiteSpace(Id))
            throw new InvalidOperationException("QuestionId không được rỗng.");
        if (string.IsNullOrWhiteSpace(BankId))
            throw new InvalidOperationException("BankId không được rỗng.");
        if (string.IsNullOrWhiteSpace(Content))
            throw new InvalidOperationException("Nội dung câu hỏi không được rỗng.");
        if (Options.Count < 2)
            throw new InvalidOperationException("Câu hỏi phải có ít nhất 2 phương án.");

        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var opt in Options)
        {
            if (string.IsNullOrWhiteSpace(opt.OptionId))
                throw new InvalidOperationException("OptionId không được rỗng.");
            if (string.IsNullOrWhiteSpace(opt.Content))
                throw new InvalidOperationException("Nội dung phương án không được rỗng.");
            if (!seenIds.Add(opt.OptionId))
                throw new InvalidOperationException($"Trùng OptionId '{opt.OptionId}' trong cùng một câu hỏi.");
        }
    }

    public bool HasOption(string optionId) =>
        Options.Any(o => string.Equals(o.OptionId, optionId, StringComparison.Ordinal));

    public virtual bool IsCorrect(IEnumerable<string>? selectedOptionIds)
    {
        if (selectedOptionIds is null) return false;
        var selectedSet = new HashSet<string>(selectedOptionIds, StringComparer.Ordinal);
        if (selectedSet.Count == 0) return false;
        if (selectedSet.Any(id => !HasOption(id))) return false;

        var correctSet = Options.Where(o => o.IsCorrect).Select(o => o.OptionId).ToHashSet(StringComparer.Ordinal);
        return selectedSet.SetEquals(correctSet);
    }

    public abstract Question Clone();
}

public sealed class TrueFalseQuestion : Question
{
    public override QuestionType Type => QuestionType.TrueFalse;

    [JsonConstructor]
    public TrueFalseQuestion(string id, string bankId, string content, IReadOnlyList<AnswerOption> options, string? explanation = null)
        : base(id, bankId, content, options, explanation) { }

    public override void Validate()
    {
        base.Validate();
        if (Options.Count != 2)
            throw new InvalidOperationException("Câu hỏi Đúng/Sai phải có đúng 2 phương án.");
        if (Options.Count(o => o.IsCorrect) != 1)
            throw new InvalidOperationException("Câu hỏi Đúng/Sai phải có đúng 1 đáp án đúng.");

        var contents = Options.Select(o => o.Content.Trim().ToLowerInvariant()).ToHashSet();
        bool isVi = contents.SetEquals(new[] { "đúng", "sai" });
        bool isEn = contents.SetEquals(new[] { "true", "false" });
        if (!isVi && !isEn)
            throw new InvalidOperationException("Câu hỏi Đúng/Sai phải có 2 phương án là Đúng/Sai (hoặc True/False).");
    }

    public override Question Clone() => new TrueFalseQuestion(Id, BankId, Content, Options, Explanation);
}

public sealed class SingleChoiceQuestion : Question
{
    public override QuestionType Type => QuestionType.SingleChoice;

    [JsonConstructor]
    public SingleChoiceQuestion(string id, string bankId, string content, IReadOnlyList<AnswerOption> options, string? explanation = null)
        : base(id, bankId, content, options, explanation) { }

    public override void Validate()
    {
        base.Validate();
        if (Options.Count(o => o.IsCorrect) != 1)
            throw new InvalidOperationException("Câu hỏi một đáp án đúng phải có đúng 1 đáp án đúng.");
    }

    public override Question Clone() => new SingleChoiceQuestion(Id, BankId, Content, Options, Explanation);
}

public sealed class MultipleChoiceQuestion : Question
{
    public override QuestionType Type => QuestionType.MultipleChoice;

    [JsonConstructor]
    public MultipleChoiceQuestion(string id, string bankId, string content, IReadOnlyList<AnswerOption> options, string? explanation = null)
        : base(id, bankId, content, options, explanation) { }

    public override void Validate()
    {
        base.Validate();
        int correctCount = Options.Count(o => o.IsCorrect);
        if (correctCount < 2 || correctCount > Options.Count)
            throw new InvalidOperationException("Câu hỏi nhiều đáp án đúng phải có từ 2 đáp án đúng trở lên và không vượt quá tổng số phương án.");
    }

    public override Question Clone() => new MultipleChoiceQuestion(Id, BankId, Content, Options, Explanation);
}
