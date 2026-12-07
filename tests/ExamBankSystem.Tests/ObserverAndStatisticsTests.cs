using ExamBankSystem.Domain;
using Xunit;

namespace ExamBankSystem.Tests;

public sealed class ObserverAndStatisticsTests
{
    [Fact]
    public void ObserverAndStats_NoDuplicateAttach_IdempotentAttempt_ResetPreservesProcessedIdsAndWrongList_UC2NoStats()
    {
        using var env = new TestEnvironment();
        var bank = env.SeedSingleChoiceBank("B_STAT", 2);
        var exam = env.ExamService.CreateCustomExam(new ExamConfig
        {
            ExamCode = "EX_STAT",
            SelectedQuestions = bank.Questions.Select(q => q.Ref).ToList()
        });

        env.SessionService.Attach(env.StatsObserver);
        env.SessionService.Attach(env.WrongObserver);

        var att = env.SessionService.StartExam(exam.ExamCode);
        env.SessionService.SetAnswer(att.Id, bank.Questions[0].Ref, new[] { "B" });
        var result = env.SessionService.SubmitExam(att.Id);

        var dataSnapshot = env.ProgressStore.Load();
        env.StatsObserver.OnExamCompleted(result, dataSnapshot);
        env.ProgressStore.Save(dataSnapshot);

        env.PracticeService.CheckAnswer(exam.ExamCode, bank.Questions[0].Ref, new[] { "B" });

        var report = env.StatsService.GetStatistics();
        Assert.Equal(1, report.TotalUniqueAnswered);
        Assert.Equal(report.PerBankStats.Sum(b => b.AnsweredUniqueCount), report.TotalUniqueAnswered);
        Assert.Equal(2, report.TotalWrongAttempts);
        Assert.Equal(1, report.TotalUnanswered);
        Assert.Equal(1, report.ExamsTaken);
        Assert.Equal(0, report.ExamsPassed);
        Assert.Equal(2, report.CurrentWrongListCount);

        Assert.False(env.PracticeService.RetryWrongQuestion(bank.Questions[0].Ref, new[] { "B" }));
        Assert.Equal(2, env.PracticeService.GetWrongQuestions().Count);
        Assert.True(env.PracticeService.RetryWrongQuestion(bank.Questions[0].Ref, new[] { "A" }));
        Assert.Single(env.PracticeService.GetWrongQuestions());
        Assert.Equal(2, env.StatsService.GetStatistics().TotalWrongAttempts);

        env.StatsService.ResetStatistics();
        var afterReset = env.StatsService.GetStatistics();
        Assert.Equal(2, afterReset.TotalBankQuestions);
        Assert.Equal(0, afterReset.TotalUniqueAnswered);
        Assert.Equal(0, afterReset.TotalWrongAttempts);
        Assert.Equal(0, afterReset.ExamsTaken);
        Assert.Equal(1, afterReset.CurrentWrongListCount);

        var loaded = env.ProgressStore.Load();
        Assert.Contains(result.AttemptId, loaded.Statistics.ProcessedAttemptIds);
    }
}
