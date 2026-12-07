using ExamBankSystem.Domain;
using Xunit;

namespace ExamBankSystem.Tests;

public sealed class QuestionAndRefTests
{
    [Fact]
    public void QuestionRef_SameQuestionIdDifferentBank_NoCollision_AndSamePairEquals()
    {
        var r1 = new QuestionRef("BANK1", "Q1");
        var r2 = new QuestionRef("BANK2", "Q1");
        var r1Dup = new QuestionRef("BANK1", "Q1");
        var r1Lower = new QuestionRef("bank1", "Q1");

        Assert.NotEqual(r1, r2);
        Assert.Equal(r1, r1Dup);
        Assert.NotEqual(r1, r1Lower); // StringComparison.Ordinal
        Assert.Equal(3, new HashSet<QuestionRef> { r1, r2, r1Dup, r1Lower }.Count);
    }

    [Fact]
    public void QuestionValidation_RejectsDuplicateOptionId_AndInvalidCorrectCounts()
    {
        var dupOpts = new List<AnswerOption>
        {
            new("A", "Opt 1", true),
            new("A", "Opt 2", false)
        };
        var scq = new SingleChoiceQuestion("Q1", "B1", "Content", dupOpts);
        Assert.Throws<InvalidOperationException>(() => scq.Validate());

        var mcOneCorrect = new MultipleChoiceQuestion("Q2", "B1", "Content", new List<AnswerOption>
        {
            new("A", "One", true),
            new("B", "Two", false),
            new("C", "Three", false)
        });
        Assert.Throws<InvalidOperationException>(() => mcOneCorrect.Validate());

        var mcValid = new MultipleChoiceQuestion("Q3", "B1", "Content", new List<AnswerOption>
        {
            new("A", "One", true),
            new("B", "Two", true),
            new("C", "Three", false)
        });
        mcValid.Validate();
        Assert.False(mcValid.IsCorrect(new[] { "A" }));
        Assert.False(mcValid.IsCorrect(new[] { "A", "B", "C" }));
        Assert.True(mcValid.IsCorrect(new[] { "B", "A" }));
    }
}
