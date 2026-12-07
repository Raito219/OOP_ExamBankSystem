using ExamBankSystem.Domain;

namespace ExamBankSystem.BusinessLogic.Subsystem1;

public interface IExamCreationStrategy
{
    List<Question> SelectQuestions(IReadOnlyList<QuestionBank> banks, ExamConfig config);
}

public sealed class RandomExamStrategy : IExamCreationStrategy
{
    private readonly Random _random;
    public RandomExamStrategy(Random? random = null) => _random = random ?? Random.Shared;

    public List<Question> SelectQuestions(IReadOnlyList<QuestionBank> banks, ExamConfig config)
    {
        config.ValidateForRandom();

        IEnumerable<QuestionBank> sourceBanks = banks;
        if (config.SourceBankIds is { Count: > 0 })
        {
            var idSet = new HashSet<string>(config.SourceBankIds, StringComparer.Ordinal);
            sourceBanks = banks.Where(b => idSet.Contains(b.Id));
        }

        var pool = sourceBanks.SelectMany(b => b.Questions).ToList();
        var selected = new List<Question>();

        foreach (var (qType, quota) in config.TypeQuotas)
        {
            if (quota == 0) continue;
            var candidates = pool.Where(q => q.Type == qType).ToList();
            if (candidates.Count < quota)
                throw new InvalidOperationException($"Không đủ nguồn câu hỏi loại {qType}: cần {quota}, hiện có {candidates.Count}.");

            Shuffle(candidates);
            selected.AddRange(candidates.Take(quota).Select(q => q.Clone()));
        }

        Shuffle(selected); // UC1: Xáo trộn toàn đề
        return selected;
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}

public sealed class CustomExamStrategy : IExamCreationStrategy
{
    public List<Question> SelectQuestions(IReadOnlyList<QuestionBank> banks, ExamConfig config)
    {
        config.ValidateForCustom();

        var lookup = banks
            .SelectMany(b => b.Questions)
            .ToDictionary(q => q.Ref, q => q);

        var selected = new List<Question>(config.SelectedQuestions.Count);
        foreach (var qRef in config.SelectedQuestions)
        {
            if (!lookup.TryGetValue(qRef, out var question))
                throw new KeyNotFoundException($"Không tìm thấy câu hỏi '{qRef}' trong các ngân hàng đề.");
            selected.Add(question.Clone()); // UC3: Giữ đúng thứ tự chọn
        }

        return selected;
    }
}
