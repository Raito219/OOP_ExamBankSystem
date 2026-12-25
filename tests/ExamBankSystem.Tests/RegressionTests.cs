using ExamBankSystem.Domain;
using ExamBankSystem.DataAccess;
using Xunit;

namespace ExamBankSystem.Tests;

public sealed class RegressionTests
{
    [Fact]
    public void Attempt_AnswersCannotBeMutatedAfterSubmit()
    {
        var attempt = new ExamAttempt("E1");
        var reference = new QuestionRef("B1", "Q1");
        attempt.SetAnswer(reference, new[] { "A" });
        attempt.Submit(DateTime.UtcNow);
        Assert.Throws<NotSupportedException>(() => ((IList<UserAnswer>)attempt.Answers).Clear());
        Assert.Throws<InvalidOperationException>(() => attempt.SetAnswer(reference, new[] { "B" }));
        Assert.Single(attempt.Answers);
    }

    [Fact]
    public void Exam_ReloadedSnapshotIsReadOnly()
    {
        using var env = new TestEnvironment();
        var bank = env.SeedSingleChoiceBank("Snapshot", 1);
        var exam = new Exam("E1", bank.Questions);
        var path = Path.Combine(env.RootDir, "snapshot.json");
        new JsonFileRepository<Exam>(path).Add(exam);
        var loaded = new JsonFileRepository<Exam>(path).FindById(exam.Id)!;
        Assert.Throws<NotSupportedException>(() => ((IList<Question>)loaded.Questions).Clear());
        Assert.Single(loaded.Questions);
    }

    [Theory]
    [InlineData("\"abc\"xyz")]
    [InlineData("ab\"cd")]
    public void Import_MalformedCsvQuotesRejected(string content)
    {
        using var env = new TestEnvironment();
        var path = Path.Combine(env.RootDir, "invalid.csv");
        File.WriteAllText(path, "Content,Options,CorrectOptionIds,Explanation\n" + content + ",A:One|B:Two,A,\n");
        Assert.Throws<FormatException>(() => env.BankService.ImportBank("Invalid", path, FileFormat.Csv, QuestionType.SingleChoice));
        Assert.Empty(env.BankService.GetAllBanks());
    }
}
