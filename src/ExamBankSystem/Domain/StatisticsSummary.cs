using System.Text.Json.Serialization;

namespace ExamBankSystem.Domain;

public sealed class StatisticsSummary
{
    [JsonInclude] public Dictionary<string, HashSet<string>> AnsweredByBank { get; private set; } = new(StringComparer.Ordinal);
    [JsonInclude] public int TotalWrongAttempts { get; set; }
    [JsonInclude] public int TotalUnanswered { get; set; }
    [JsonInclude] public int ExamsTaken { get; set; }
    [JsonInclude] public int ExamsPassed { get; set; }
    [JsonInclude] public HashSet<string> ProcessedAttemptIds { get; private set; } = new(StringComparer.Ordinal);

    // D11: Luôn bằng tổng số phần tử duy nhất trong AnsweredByBank
    [JsonIgnore]
    public int TotalUniqueAnswered => AnsweredByBank.Values.Sum(set => set.Count);

    public void RecordAnsweredQuestion(QuestionRef qRef)
    {
        if (!AnsweredByBank.TryGetValue(qRef.BankId, out var set))
        {
            set = new HashSet<string>(StringComparer.Ordinal);
            AnsweredByBank[qRef.BankId] = set;
        }
        set.Add(qRef.QuestionId);
    }

    // D11: Reset chỉ số học tập về 0, GIỮ NGUYÊN ProcessedAttemptIds
    public void ResetLearningMetrics()
    {
        AnsweredByBank.Clear();
        TotalWrongAttempts = 0;
        TotalUnanswered = 0;
        ExamsTaken = 0;
        ExamsPassed = 0;
    }

    public void NormalizeComparers()
    {
        var normalized = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var kv in AnsweredByBank)
            normalized[kv.Key] = new HashSet<string>(kv.Value, StringComparer.Ordinal);
        AnsweredByBank = normalized;
        ProcessedAttemptIds = new HashSet<string>(ProcessedAttemptIds, StringComparer.Ordinal);
    }
}
