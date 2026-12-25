using ExamBankSystem.BusinessLogic.Subsystem1;
using ExamBankSystem.DataAccess;
using ExamBankSystem.Domain;

namespace ExamBankSystem.BusinessLogic.Subsystem2;

public interface IPracticeService
{
    void Attach(IAnswerEventObserver observer);
    void Detach(IAnswerEventObserver observer);
    bool CheckAnswer(string examCode, QuestionRef qRef, IEnumerable<string> selectedOptionIds);
    IReadOnlyList<Question> GetWrongQuestions();
    bool RetryWrongQuestion(QuestionRef qRef, IEnumerable<string> selectedOptionIds);
    void ClearAllWrongQuestions();
}

public sealed class PracticeService : IPracticeService
{
    private readonly IExamService _examService;
    private readonly IQuestionBankService _bankService;
    private readonly IProgressStore _progressStore;
    private readonly List<IAnswerEventObserver> _observers = new();

    public PracticeService(IExamService examService, IQuestionBankService bankService, IProgressStore progressStore)
    {
        _examService = examService ?? throw new ArgumentNullException(nameof(examService));
        _bankService = bankService ?? throw new ArgumentNullException(nameof(bankService));
        _progressStore = progressStore ?? throw new ArgumentNullException(nameof(progressStore));
    }

    public void Attach(IAnswerEventObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        if (!_observers.Contains(observer))
            _observers.Add(observer);
    }

    public void Detach(IAnswerEventObserver observer) => _observers.Remove(observer);

    // UC6: Chấm ngay từng câu, phát OnQuestionAnswered 1 lần/lượt hợp lệ, không tạo ExamResult
    public bool CheckAnswer(string examCode, QuestionRef qRef, IEnumerable<string> selectedOptionIds)
    {
        ArgumentNullException.ThrowIfNull(qRef);
        ArgumentNullException.ThrowIfNull(selectedOptionIds);

        var exam = _examService.FindByCode(examCode)
            ?? throw new KeyNotFoundException($"Không tìm thấy đề thi '{examCode}'.");
        var question = exam.Questions.FirstOrDefault(q => q.Ref == qRef)
            ?? throw new ArgumentException($"Câu hỏi '{qRef}' không thuộc đề thi '{examCode}'.");

        var chosen = selectedOptionIds.Select(id => id.Trim()).Distinct(StringComparer.Ordinal).ToList();
        if (chosen.Count == 0)
            throw new ArgumentException("Vui lòng chọn ít nhất 1 phương án.");
        if (chosen.Any(id => !question.HasOption(id)))
            throw new ArgumentException("Tồn tại phương án không thuộc câu hỏi.");

        bool isCorrect = question.IsCorrect(chosen);

        _progressStore.ExecuteAtomic(data =>
        {
            foreach (var obs in _observers.ToArray())
                obs.OnQuestionAnswered(qRef, isCorrect, data);
        });

        return isCorrect;
    }

    // UC2: Tải nội dung câu sai qua QuestionBankService.GetQuestionById(QuestionRef)
    public IReadOnlyList<Question> GetWrongQuestions()
    {
        var entries = _progressStore.Load().WrongQuestions;
        var list = new List<Question>();
        foreach (var entry in entries)
        {
            var q = _bankService.GetQuestionById(entry.QuestionRef);
            if (q is not null) list.Add(q);
        }
        return list.AsReadOnly();
    }

    // UC2: Đúng -> xóa đúng WrongQuestionEntry; Sai -> giữ nguyên; KHÔNG tăng thống kê (D10, D12)
    public bool RetryWrongQuestion(QuestionRef qRef, IEnumerable<string> selectedOptionIds)
    {
        ArgumentNullException.ThrowIfNull(qRef);
        ArgumentNullException.ThrowIfNull(selectedOptionIds);

        var question = _bankService.GetQuestionById(qRef)
            ?? throw new KeyNotFoundException($"Không tìm thấy câu hỏi '{qRef}' trong ngân hàng đề.");

        var chosen = selectedOptionIds.Select(id => id.Trim()).Distinct(StringComparer.Ordinal).ToList();
        if (chosen.Count == 0 || chosen.Any(id => !question.HasOption(id)))
            throw new ArgumentException("Phương án đã chọn không hợp lệ.");

        return _progressStore.ExecuteAtomic(data =>
        {
            int idx = data.WrongQuestions.FindIndex(w => w.QuestionRef == qRef);
            if (idx < 0)
                throw new KeyNotFoundException($"Câu hỏi '{qRef}' không nằm trong danh sách ôn sai.");

            bool isCorrect = question.IsCorrect(chosen);
            if (isCorrect)
                data.WrongQuestions.RemoveAt(idx);

            return isCorrect;
        });
    }

    public void ClearAllWrongQuestions()
    {
        _progressStore.ExecuteAtomic(data => data.WrongQuestions.Clear());
    }
}
