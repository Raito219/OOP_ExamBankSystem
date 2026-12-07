using ExamBankSystem.Domain;
using Xunit;

namespace ExamBankSystem.Tests;

public sealed class PassingRateTests
{
    [Theory]
    [InlineData(0.0)]
    [InlineData(-10.0)]
    [InlineData(100.01)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void ValidatePassingRate_InvalidValues_Throws(double rate)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ExamConfig.ValidatePassingRate(rate));
    }

    [Theory]
    [InlineData(0.01)]
    [InlineData(50.0)]
    [InlineData(75.5)]
    [InlineData(100.0)]
    public void ValidatePassingRate_ValidValues_Succeeds(double rate)
    {
        var ex = Record.Exception(() => ExamConfig.ValidatePassingRate(rate));
        Assert.Null(ex);
    }

    [Fact]
    public void SubmitExam_ComparesUnroundedScore_ExactBoundaryAndPrecision()
    {
        using var env = new TestEnvironment();
        var bank = env.SeedSingleChoiceBank("BankRate", 3);

        // 2/3 = 66.666666...% < 66.67% => PHẢI KHÔNG ĐẠT dù hiển thị làm tròn 2 chữ số là 66.67%
        var examFail = env.ExamService.CreateCustomExam(new ExamConfig
        {
            ExamCode = "RATE_FAIL",
            PassingRate = 66.67,
            SelectedQuestions = bank.Questions.Select(q => q.Ref).ToList()
        });
        var attFail = env.SessionService.StartExam(examFail.ExamCode);
        env.SessionService.SetAnswer(attFail.Id, bank.Questions[0].Ref, new[] { "A" });
        env.SessionService.SetAnswer(attFail.Id, bank.Questions[1].Ref, new[] { "A" });
        env.SessionService.SetAnswer(attFail.Id, bank.Questions[2].Ref, new[] { "B" });
        var resFail = env.SessionService.SubmitExam(attFail.Id);
        Assert.False(resFail.IsPassed);
        Assert.Equal(66.67, resFail.PassingRateUsed);

        // Điểm == Ngưỡng (1/2 = 50.0% == 50.0%) => ĐẠT
        var bank2 = env.SeedSingleChoiceBank("BankHalf", 2);
        var examExact = env.ExamService.CreateCustomExam(new ExamConfig
        {
            ExamCode = "RATE_EXACT",
            SelectedQuestions = bank2.Questions.Select(q => q.Ref).ToList()
        });
        var attExact = env.SessionService.StartExam(examExact.ExamCode);
        env.SessionService.SetAnswer(attExact.Id, bank2.Questions[0].Ref, new[] { "A" });
        env.SessionService.SetAnswer(attExact.Id, bank2.Questions[1].Ref, new[] { "B" });
        var resExact = env.SessionService.SubmitExam(attExact.Id);
        Assert.True(resExact.IsPassed);
        Assert.Equal(50.0, resExact.PassingRateUsed);
    }
}
