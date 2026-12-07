using ExamBankSystem.BusinessLogic.Subsystem1;
using ExamBankSystem.DataAccess;
using ExamBankSystem.Domain;

namespace ExamBankSystem.BusinessLogic.Subsystem2;

public interface IExamSessionService
{
    void Attach(IAnswerEventObserver observer);
    void Detach(IAnswerEventObserver observer);
    ExamAttempt StartExam(string examCode);
    void SetAnswer(string attemptId, QuestionRef qRef, IEnumerable<string> selectedOptionIds);
    ExamResult SubmitExam(string attemptId);
    void CancelExam(string attemptId);
    ExamAttempt? GetAttemptById(string attemptId);
    IReadOnlyList<ExamResult> GetAllResults();
}

public sealed class ExamSessionService : IExamSessionService
{
    private readonly IExamService _examService;
    private readonly IProgressStore _progressStore;
    private readonly List<IAnswerEventObserver> _observers = new();

    public ExamSessionService(IExamService examService, IProgressStore progressStore)
    {
        _examService = examService ?? throw new ArgumentNullException(nameof(examService));
        _progressStore = progressStore ?? throw new ArgumentNullException(nameof(progressStore));
    }

    public void Attach(IAnswerEventObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        if (!_observers.Contains(observer)) // D12: Chống đăng ký Observer trùng
            _observers.Add(observer);
    }

    public void Detach(IAnswerEventObserver observer) => _observers.Remove(observer);

    public ExamAttempt StartExam(string examCode)
    {
        var exam = _examService.FindByCode(examCode)
            ?? throw new KeyNotFoundException($"Không tìm thấy đề thi mã '{examCode}'.");
        if (exam.Questions.Count == 0)
            throw new InvalidOperationException("Đề thi không có câu hỏi nào.");

        return _progressStore.ExecuteAtomic(data =>
        {
            var attempt = new ExamAttempt(exam.ExamCode);
            data.Attempts.Add(attempt);
            return attempt;
        });
    }

    public void SetAnswer(string attemptId, QuestionRef qRef, IEnumerable<string> selectedOptionIds)
    {
        ArgumentNullException.ThrowIfNull(qRef);
        ArgumentNullException.ThrowIfNull(selectedOptionIds);

        _progressStore.ExecuteAtomic(data =>
        {
            var attempt = data.Attempts.FirstOrDefault(a => string.Equals(a.Id, attemptId, StringComparison.Ordinal))
                ?? throw new KeyNotFoundException($"Không tìm thấy lượt thi '{attemptId}'.");

            if (attempt.Status != AttemptStatus.InProgress)
                throw new InvalidOperationException($"Chỉ được trả lời khi bài làm đang InProgress (hiện tại: {attempt.Status}).");

            var exam = _examService.FindByCode(attempt.ExamCode)
                ?? throw new KeyNotFoundException($"Không tìm thấy đề thi '{attempt.ExamCode}'.");

            var question = exam.Questions.FirstOrDefault(q => q.Ref == qRef)
                ?? throw new ArgumentException($"Câu hỏi '{qRef}' không thuộc đề thi '{exam.ExamCode}'.");

            var chosen = selectedOptionIds.Select(id => id.Trim()).ToList();
            foreach (var optId in chosen)
            {
                if (!question.HasOption(optId))
                    throw new ArgumentException($"OptionId '{optId}' không thuộc câu hỏi '{qRef}'.");
            }

            attempt.SetAnswer(qRef, chosen);
        });
    }

    public ExamResult SubmitExam(string attemptId)
    {
        return _progressStore.ExecuteAtomic(data =>
        {
            var attempt = data.Attempts.FirstOrDefault(a => string.Equals(a.Id, attemptId, StringComparison.Ordinal))
                ?? throw new KeyNotFoundException($"Không tìm thấy lượt thi '{attemptId}'.");

            if (attempt.Status != AttemptStatus.InProgress)
                throw new InvalidOperationException($"Bài làm đã ở trạng thái {attempt.Status}, không thể nộp lại.");

            var exam = _examService.FindByCode(attempt.ExamCode)
                ?? throw new KeyNotFoundException($"Không tìm thấy đề thi '{attempt.ExamCode}'.");

            int totalCount = exam.Questions.Count;
            if (totalCount <= 0)
                throw new InvalidOperationException("Không thể nộp bài khi TotalCount == 0.");

            var outcomes = new List<QuestionOutcome>(totalCount);
            int correctCount = 0;

            foreach (var question in exam.Questions)
            {
                var userAns = attempt.GetAnswer(question.Ref);
                bool wasAnswered = userAns is not null && userAns.SelectedOptionIds.Count > 0;
                bool isCorrect = wasAnswered && question.IsCorrect(userAns!.SelectedOptionIds);
                if (isCorrect) correctCount++;

                outcomes.Add(new QuestionOutcome(
                    question.Ref,
                    wasAnswered ? userAns!.SelectedOptionIds : Array.Empty<string>(),
                    wasAnswered,
                    isCorrect));
            }

            // D09: Nơi duy nhất tính điểm % và xét IsPassed trên giá trị chưa làm tròn
            double rawScore = correctCount * 100.0 / totalCount;
            bool isPassed = rawScore >= exam.PassingRate;
            DateTime now = DateTime.UtcNow;

            attempt.Submit(now);
            var result = new ExamResult(
                attempt.Id,
                exam.ExamCode,
                correctCount,
                totalCount,
                rawScore,
                exam.PassingRate,
                isPassed,
                now,
                outcomes);

            data.Results.Add(result);

            foreach (var obs in _observers.ToArray())
                obs.OnExamCompleted(result, data);

            return result;
        });
    }

    public void CancelExam(string attemptId)
    {
        _progressStore.ExecuteAtomic(data =>
        {
            var attempt = data.Attempts.FirstOrDefault(a => string.Equals(a.Id, attemptId, StringComparison.Ordinal))
                ?? throw new KeyNotFoundException($"Không tìm thấy lượt thi '{attemptId}'.");

            attempt.Cancel(); // Không tạo kết quả, không phát sự kiện Observer
        });
    }

    public ExamAttempt? GetAttemptById(string attemptId) =>
        _progressStore.Load().Attempts.FirstOrDefault(a => string.Equals(a.Id, attemptId, StringComparison.Ordinal));

    public IReadOnlyList<ExamResult> GetAllResults() => _progressStore.Load().Results.AsReadOnly();
}
