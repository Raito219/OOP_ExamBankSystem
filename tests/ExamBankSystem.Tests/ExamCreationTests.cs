using ExamBankSystem.Domain;
using Xunit;

namespace ExamBankSystem.Tests;

public sealed class ExamCreationTests
{
    [Fact]
    public void CreateRandomExam_RejectsQuotaErrors_AndCaseInsensitiveDuplicateCode()
    {
        using var env = new TestEnvironment();
        env.SeedSingleChoiceBank("B1", 2);

        Assert.Throws<ArgumentException>(() => env.ExamService.CreateRandomExam(new ExamConfig
        {
            ExamCode = "E1",
            TotalQuestions = 2,
            TypeQuotas = new() { [QuestionType.SingleChoice] = 1 }
        }));

        Assert.Throws<InvalidOperationException>(() => env.ExamService.CreateRandomExam(new ExamConfig
        {
            ExamCode = "E2",
            TotalQuestions = 5,
            TypeQuotas = new() { [QuestionType.SingleChoice] = 5 }
        }));

        env.ExamService.CreateRandomExam(new ExamConfig
        {
            ExamCode = "  de01 ",
            TotalQuestions = 2,
            TypeQuotas = new() { [QuestionType.SingleChoice] = 2 }
        });
        Assert.Throws<InvalidOperationException>(() => env.ExamService.CreateRandomExam(new ExamConfig
        {
            ExamCode = "DE01",
            TotalQuestions = 1,
            TypeQuotas = new() { [QuestionType.SingleChoice] = 1 }
        }));
    }

    [Fact]
    public void CreateCustomExam_PreservesExactOrder_AndRejectsDuplicatesOrMissingRef()
    {
        using var env = new TestEnvironment();
        var bank = env.SeedSingleChoiceBank("B1", 3);
        var q0 = bank.Questions[0].Ref;
        var q2 = bank.Questions[2].Ref;

        Assert.Throws<ArgumentException>(() => env.ExamService.CreateCustomExam(new ExamConfig
        {
            ExamCode = "C_DUP",
            SelectedQuestions = new() { q0, q0 }
        }));

        Assert.Throws<KeyNotFoundException>(() => env.ExamService.CreateCustomExam(new ExamConfig
        {
            ExamCode = "C_MISS",
            SelectedQuestions = new() { new QuestionRef("NO_BANK", "NO_Q") }
        }));

        var exam = env.ExamService.CreateCustomExam(new ExamConfig
        {
            ExamCode = "C_ORDER",
            SelectedQuestions = new() { q2, q0 }
        });
        Assert.Equal(2, exam.Questions.Count);
        Assert.Equal(q2, exam.Questions[0].Ref);
        Assert.Equal(q0, exam.Questions[1].Ref);
    }
}
