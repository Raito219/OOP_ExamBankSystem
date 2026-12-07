using ExamBankSystem.Domain;

namespace ExamBankSystem.BusinessLogic.Subsystem2;

public interface IAnswerEventObserver
{
    void OnExamCompleted(ExamResult result, ProgressData progressData);
    void OnQuestionAnswered(QuestionRef questionRef, bool isCorrect, ProgressData progressData);
}

public sealed class WrongQuestionObserver : IAnswerEventObserver
{
    public void OnExamCompleted(ExamResult result, ProgressData progressData)
    {
        foreach (var outcome in result.QuestionOutcomes)
        {
            if (!outcome.IsCorrect)
                AddIfNotExists(outcome.QuestionRef, progressData);
        }
    }

    public void OnQuestionAnswered(QuestionRef questionRef, bool isCorrect, ProgressData progressData)
    {
        if (!isCorrect)
            AddIfNotExists(questionRef, progressData);
    }

    private static void AddIfNotExists(QuestionRef qRef, ProgressData progressData)
    {
        if (!progressData.WrongQuestions.Any(w => w.QuestionRef == qRef))
            progressData.WrongQuestions.Add(new WrongQuestionEntry(qRef, DateTime.UtcNow));
    }
}

public sealed class StatisticsObserver : IAnswerEventObserver
{
    public void OnExamCompleted(ExamResult result, ProgressData progressData)
    {
        var stats = progressData.Statistics;
        // D12: Chống xử lý lặp theo AttemptId
        if (!stats.ProcessedAttemptIds.Add(result.AttemptId))
            return;

        foreach (var outcome in result.QuestionOutcomes)
        {
            if (outcome.WasAnswered)
            {
                stats.RecordAnsweredQuestion(outcome.QuestionRef);
                if (!outcome.IsCorrect)
                    stats.TotalWrongAttempts++;
            }
            else
            {
                // Bỏ trống: tăng TotalUnanswered, KHÔNG tăng TotalWrongAttempts và KHÔNG thêm AnsweredByBank
                stats.TotalUnanswered++;
            }
        }

        stats.ExamsTaken++;
        if (result.IsPassed)
            stats.ExamsPassed++;
    }

    public void OnQuestionAnswered(QuestionRef questionRef, bool isCorrect, ProgressData progressData)
    {
        var stats = progressData.Statistics;
        stats.RecordAnsweredQuestion(questionRef);
        if (!isCorrect)
            stats.TotalWrongAttempts++;
    }
}
