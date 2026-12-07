using System.Text.Json.Serialization;

namespace ExamBankSystem.Domain;

public sealed class QuestionRef : IEquatable<QuestionRef>
{
    public string BankId { get; }
    public string QuestionId { get; }

    [JsonConstructor]
    public QuestionRef(string bankId, string questionId)
    {
        if (string.IsNullOrWhiteSpace(bankId))
            throw new ArgumentException("BankId không được rỗng.", nameof(bankId));
        if (string.IsNullOrWhiteSpace(questionId))
            throw new ArgumentException("QuestionId không được rỗng.", nameof(questionId));

        BankId = bankId.Trim();
        QuestionId = questionId.Trim();
    }

    public bool Equals(QuestionRef? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        return string.Equals(BankId, other.BankId, StringComparison.Ordinal)
            && string.Equals(QuestionId, other.QuestionId, StringComparison.Ordinal);
    }

    public override bool Equals(object? obj) => Equals(obj as QuestionRef);

    public override int GetHashCode()
    {
        var hc = new HashCode();
        hc.Add(BankId, StringComparer.Ordinal);
        hc.Add(QuestionId, StringComparer.Ordinal);
        return hc.ToHashCode();
    }

    public static bool operator ==(QuestionRef? left, QuestionRef? right) => Equals(left, right);
    public static bool operator !=(QuestionRef? left, QuestionRef? right) => !Equals(left, right);

    public override string ToString() => $"{BankId}::{QuestionId}";
}
