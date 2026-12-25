using ExamBankSystem.Domain;
using Xunit;

namespace ExamBankSystem.Tests;

public sealed class ExamSessionTests
{
    [Fact]
    public void ExamLifecycle_ChangeAnswer_UnansweredCountsWrong_NoDoubleSubmit_AndCancelRules()
    {
        using var env = new TestEnvironment();
        var bank = env.SeedSingleChoiceBank("B1", 2);
        var exam = env.ExamService.CreateCustomExam(new ExamConfig
        {
            ExamCode = "EX_LIFE",
            SelectedQuestions = bank.Questions.Select(q => q.Ref).ToList()
        });

        var att = env.SessionService.StartExam(exam.ExamCode);

        Assert.Throws<ArgumentException>(() =>
            env.SessionService.SetAnswer(att.Id, bank.Questions[0].Ref, new[] { "Z" }));

        env.SessionService.SetAnswer(att.Id, bank.Questions[0].Ref, new[] { "B" });
        env.SessionService.SetAnswer(att.Id, bank.Questions[0].Ref, new[] { "A" });

        var res = env.SessionService.SubmitExam(att.Id);
        Assert.Equal(1, res.CorrectCount);
        Assert.Equal(2, res.TotalCount);
        Assert.False(res.QuestionOutcomes[1].WasAnswered);
        Assert.False(res.QuestionOutcomes[1].IsCorrect);
        Assert.Single(res.WrongQuestionRefs);
        Assert.Equal(bank.Questions[1].Ref, res.WrongQuestionRefs[0]);

        Assert.Throws<InvalidOperationException>(() => env.SessionService.SubmitExam(att.Id));
        Assert.Throws<InvalidOperationException>(() => env.SessionService.CancelExam(att.Id));

        var att2 = env.SessionService.StartExam(exam.ExamCode);
        env.SessionService.CancelExam(att2.Id);
        Assert.Equal(AttemptStatus.Cancelled, env.SessionService.GetAttemptById(att2.Id)!.Status);
        Assert.Single(env.SessionService.GetAllResults());
    }
}
