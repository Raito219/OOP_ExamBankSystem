using ExamBankSystem.BusinessLogic.Subsystem1;
using ExamBankSystem.DataAccess;

namespace ExamBankSystem.BusinessLogic.Subsystem2;

public sealed record BankProgressStat(string BankId, string BankName, int AnsweredUniqueCount, int TotalQuestions);

public sealed record StatisticsReport(
    int TotalBankQuestions,
    int TotalUniqueAnswered,
    int TotalWrongAttempts,
    int TotalUnanswered,
    int ExamsTaken,
    int ExamsPassed,
    int CurrentWrongListCount,
    IReadOnlyList<BankProgressStat> PerBankStats);

public interface IStatisticsService
{
    StatisticsReport GetStatistics();
    void ResetStatistics();
}

public sealed class StatisticsService : IStatisticsService
{
    private readonly IProgressStore _progressStore;
    private readonly IQuestionBankService _bankService;

    public StatisticsService(IProgressStore progressStore, IQuestionBankService bankService)
    {
        _progressStore = progressStore ?? throw new ArgumentNullException(nameof(progressStore));
        _bankService = bankService ?? throw new ArgumentNullException(nameof(bankService));
    }

    public StatisticsReport GetStatistics()
    {
        var data = _progressStore.Load();
        var stats = data.Statistics;
        var banks = _bankService.GetAllBanks();

        var perBank = banks.Select(b =>
        {
            int answered = stats.AnsweredByBank.TryGetValue(b.Id, out var set) ? set.Count : 0;
            return new BankProgressStat(b.Id, b.Name, answered, b.Questions.Count);
        }).ToList().AsReadOnly();

        return new StatisticsReport(
            TotalBankQuestions: banks.Sum(b => b.Questions.Count),
            TotalUniqueAnswered: stats.TotalUniqueAnswered,
            TotalWrongAttempts: stats.TotalWrongAttempts,
            TotalUnanswered: stats.TotalUnanswered,
            ExamsTaken: stats.ExamsTaken,
            ExamsPassed: stats.ExamsPassed,
            CurrentWrongListCount: data.WrongQuestions.Count,
            PerBankStats: perBank);
    }

    public void ResetStatistics()
    {
        // D11: Reset số liệu học tập về 0, giữ nguyên ProcessedAttemptIds và KHÔNG xóa WrongQuestions
        _progressStore.ExecuteAtomic(data => data.Statistics.ResetLearningMetrics());
    }
}
